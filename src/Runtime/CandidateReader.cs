using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;

namespace AchillesCosmos.Runtime;

// All coordinates crossing the Windows boundary are physical screen pixels.
internal readonly record struct Host(nint Foreground, nint Frame, nint Core, Rect Bounds);
internal sealed record Candidate(Host Host, Rect Panel, Rect Focus, string Word, double Scale, Rect Composition);

internal sealed class CandidateReader
{
    private nint lastCore;
    private int lastPid;
    private readonly CacheRequest cache = new() { TreeScope = TreeScope.Element | TreeScope.Children,
        TreeFilter = Automation.RawViewCondition };
    private static readonly PropertyCondition Menu = new PropertyCondition(AutomationElement.AutomationIdProperty,"IME_Candidate_Window");
    private static readonly PropertyCondition Panel = new PropertyCondition(AutomationElement.AutomationIdProperty,"TEMPLATE_PART_CandidatePanel");

    public CandidateReader()
    {
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.HasKeyboardFocusProperty);
        cache.Add(AutomationElement.ControlTypeProperty);
        cache.Add(SelectionItemPattern.IsSelectedProperty);
        cache.Add(AutomationElement.IsOffscreenProperty);
    }

    // EnumWindows omits some immersive surfaces. A hidden frame can remain WS_VISIBLE.
    public Host? Locate() => Locate(0);
    internal Host? Locate(nint onlyWindow)
    {
        var fg = GetForegroundWindow();
        if (!Allowed(fg,onlyWindow) || !IsChinese(fg)) return null;
        nint frame = 0;
        for (int i=0; i<64; i++)
        {
            frame = FindWindowEx(0,frame,"ApplicationFrameWindow",null);
            if (frame==0) break;
            if (!IsShown(frame) || !GetWindowRect(frame, out var r) || r.Right<=r.Left || r.Bottom<=r.Top) continue;
            var core = FindWindowEx(frame,0,"Windows.UI.Core.CoreWindow",null);
            if (core == 0 || !IsWindowVisible(core)) continue;
            GetWindowThreadProcessId(core, out var pid);
            if (lastCore != core || lastPid != pid)
            {
                try
                {
                    using var p = Process.GetProcessById(pid);
                    if (!p.ProcessName.Equals("TextInputHost",StringComparison.OrdinalIgnoreCase)) continue;
                }
                // A different app's frame can close or be inaccessible. Keep looking.
                catch(Exception e) when(e is ArgumentException or InvalidOperationException or Win32Exception) { continue; }
                lastCore = core;
                lastPid = pid;
            }
            return new Host(fg, frame, core, r.ToRect());
        }
        return null;
    }

    internal static bool Allowed(nint foreground,nint onlyWindow) =>
        foreground!=0 && (onlyWindow==0 || foreground==onlyWindow);

    // Never walk the desktop or inspect a focused application. Query only the IME menu
    // within TextInputHost, which also hosts unrelated UI such as clipboard history.
    public Candidate? Query(Host h, bool showWord) => Query(h,showWord,out _);

    // A missing menu is a definite exit. Once it exists its children can be replaced
    // asynchronously during a page change. The caller may bridge that gap briefly.
    internal Candidate? Query(Host h,bool showWord,out bool updating,Func<bool>? stillActive=null,long expires=long.MaxValue)
    {
        updating=false;
        if(GetForegroundWindow()!=h.Foreground || stillActive?.Invoke()==false) return null;
        var core = AutomationElement.FromHandle(h.Core);
        var menu = core.FindFirst(TreeScope.Children, Menu);
        if (menu == null) return null;
        AutomationElement? panel;
        using (cache.Activate()) panel = menu.FindFirst(TreeScope.Children, Panel);
        // TextInputHost can keep a visible outer frame after hiding the list.
        // Respect explicit dismissal before granting a rebuild grace period.
        if (panel?.Cached.IsOffscreen==true) return null;
        updating=true;
        if (panel == null || panel.CachedChildren is not { Count: > 0 } items) return null;
        var bounds = panel.Cached.BoundingRectangle;
        var dpi = GetDpiForWindow(h.Core);
        var scale = dpi>0 ? dpi/96d : 1;
        if (bounds.IsEmpty || bounds.Width<24 || bounds.Height<12 || bounds.Height>100*scale ||
            !h.Bounds.Contains(bounds)) return null;
        var focus = Rect.Empty;
        var word = string.Empty;
        bool hasItems = false;
        foreach (AutomationElement el in items)
        {
            var item = el.Cached;
            if (item.ControlType != ControlType.ListItem || item.IsOffscreen) continue;
            var box = item.BoundingRectangle;
            if (box.IsEmpty || !bounds.IntersectsWith(box)) continue;
            var clipped=Rect.Intersect(bounds,box);
            if(!(clipped.Width>0 && clipped.Height>0))continue;
            hasItems = true;
            if (!item.HasKeyboardFocus && el.GetCachedPropertyValue(SelectionItemPattern.IsSelectedProperty, true) is not true) continue;
            focus = clipped;
            // Name is deliberately outside the cache. Only the selected item is read,
            // and a late UIA result from a deactivated skin cannot initiate the read.
            if (showWord && Current(h) && stillActive?.Invoke()!=false && Environment.TickCount64<expires)
            {
                try
                {
                    if(el.Current.Name is {Length: >0 and <=128} name) word=name;
                }
                // A disappearing item must not take down an otherwise valid panel.
                catch (Exception e) when (e is ElementNotAvailableException or COMException or InvalidOperationException) { }
            }
            break;
        }
        if(!hasItems)return null;
        updating=false;
        if(stillActive?.Invoke()==false || GetForegroundWindow()!=h.Foreground)return null;
        return new Candidate(h, bounds, focus, word, scale, CompositionBounds(h.Foreground,bounds));
    }

    // Only window geometry, never composition text. Win32 edit controls may have
    // a separate MSCTF composition popup; other apps can expose a caret instead.
    static Rect CompositionBounds(nint foreground, Rect panel)
    {
        var thread=GetWindowThreadProcessId(foreground,out int pid);
        nint popup=0;
        for(int i=0;i<16;i++)
        {
            popup=FindWindowEx(0,popup,"MSCTFIME Composition",null);
            if(popup==0)break;
            GetWindowThreadProcessId(popup,out var owner);
            if(owner==pid && IsWindowVisible(popup) && GetWindowRect(popup,out var r)
                && r.Right>r.Left && r.Bottom>r.Top && Math.Abs(r.Top-panel.Top)<250) return r.ToRect();
        }
        var gui=new ThreadInfo{Size=Marshal.SizeOf<ThreadInfo>()};
        if(GetGUIThreadInfo(thread,ref gui) && gui.Caret!=0 && gui.Box.Bottom>gui.Box.Top)
        {
            var b=gui.Box;
            MapWindowPoints(gui.Caret,0,ref b,2);
            if(b.Right>=b.Left && b.Bottom>b.Top && Math.Abs(b.Top-panel.Top)<250)
                return b.ToRect();
        }
        return Rect.Empty;
    }
    [StructLayout(LayoutKind.Sequential)] private struct ThreadInfo
    {
        public int Size,Flags;
        public nint Active,Focus,Capture,MenuOwner,MoveSize,Caret;
        public NativeRect Box;
    }
    [DllImport("user32")] static extern bool GetGUIThreadInfo(uint thread,ref ThreadInfo info);
    [DllImport("user32")] static extern int MapWindowPoints(nint from,nint to,ref NativeRect rect,int count);
    public static bool Current(Host h) => VisibleBounds(h)==h.Bounds;

    private static Rect VisibleBounds(Host h) =>
        GetForegroundWindow()==h.Foreground && IsChinese(h.Foreground) && IsWindowVisible(h.Core) &&
        GetParent(h.Core)==h.Frame && IsShown(h.Frame) &&
        GetWindowRect(h.Frame, out var r) && r.Right>r.Left && r.Bottom>r.Top ? r.ToRect() : Rect.Empty;

    // Width and position can change one frame before UIA publishes new children.
    // Preserve measured chrome insets for that brief interval, never a stale word.
    public static Candidate? Reflow(Candidate c) => Reflow(c,VisibleBounds(c.Host));

    internal static Candidate? Reflow(Candidate c,Rect r)
    {
        if(r.IsEmpty || r.Height!=c.Host.Bounds.Height) return null;
        if(r==c.Host.Bounds) return c;
        var old=c.Host.Bounds;
        double w=c.Panel.Width+r.Width-old.Width;
        if(w<24) return null;
        var panel=new Rect(c.Panel.X+r.X-old.X,c.Panel.Y+r.Y-old.Y,w,c.Panel.Height);
        return c with {Host=c.Host with {Bounds=r},Panel=panel,Focus=Rect.Empty,Word=""};
    }

    static bool IsChinese(nint fg) => fg!=0 && ((long)GetKeyboardLayout(GetWindowThreadProcessId(fg,out _))&0xffff)==0x0804;
    static bool IsShown(nint hwnd) => IsWindowVisible(hwnd) && DwmGetWindowAttribute(hwnd,14,out int cloaked,4)==0 && cloaked==0;
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect
    {
        public int Left,Top,Right,Bottom;
        public Rect ToRect()=>new(Left,Top,Right-Left,Bottom-Top);
    }
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern nint GetParent(nint hwnd);
    [DllImport("user32")] static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint h, out int pid);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern nint FindWindowEx(nint parent,nint prev,string cls,string? title);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern uint GetDpiForWindow(nint h);
    [DllImport("user32")] static extern bool GetWindowRect(nint h,out NativeRect r);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(nint h,int attribute,out int value,int size);
}
