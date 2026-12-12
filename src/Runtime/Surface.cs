using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Screen = System.Windows.Forms.Screen;

namespace AchillesCosmos.Runtime;

// A single per-pixel-alpha native popup. UpdateLayeredWindow commits location,
// dimensions and artwork together; there is no separate empty resize frame.
internal sealed class Surface : IDisposable
{
    private readonly nint hwnd;
    private nint memoryDc, dib, bits, previous;
    private RenderTargetBitmap? target;
    private bool visible;
    public Surface()
    {
        const uint noActivate=0x08000000, layered=0x80000, transparent=0x20, tool=0x80, topmost=8;
        hwnd=CreateWindowEx(noActivate|layered|transparent|tool|topmost,"STATIC","AchillesCosmos.Surface",
            0x80000000,0,0,1,1,0,0,0,0);
        if(hwnd==0)throw new Win32Exception();
    }

    public bool Present(Artwork theme,Candidate item,double phase) => Present(theme,item,phase,long.MaxValue);

    internal bool Present(Artwork theme,Candidate item,double phase,long expires)
    {
        var r=item.Panel;
        double d=item.Scale;
        var work=Screen.FromPoint(new((int)(r.Left+r.Width/2),(int)(r.Top+r.Height/2))).WorkingArea;
        var area=new Rect((work.Left-r.X)/d,(work.Top-r.Y)/d,work.Width/d,work.Height/d);
        var size=new Size(r.Width/d,r.Height/d);
        var focus=item.Focus.IsEmpty ? Rect.Empty : new Rect((item.Focus.X-r.X)/d,(item.Focus.Y-r.Y)/d,item.Focus.Width/d,item.Focus.Height/d);
        var comp=item.Composition;
        bool above=!comp.IsEmpty && comp.Top+comp.Height*.5>r.Top+r.Height*.5;
        var layout=theme.Arrange(size,above,area,comp.IsEmpty);
        var extent=layout.Extent;
        var left=(int)Math.Floor(r.X+extent.X*d);
        var top=(int)Math.Floor(r.Y+extent.Y*d);
        var width=(int)Math.Ceiling(r.X+extent.Right*d)-left;
        var height=(int)Math.Ceiling(r.Y+extent.Bottom*d)-top;
        if ((long)width*height>8_000_000 || width<=0 || height<=0) return false;
        EnsureBuffer(width,height);
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var dc=visual.RenderOpen())
        {
            dc.PushTransform(new MatrixTransform(d,0,0,d,r.X-left,r.Y-top));
            // Reserve the composing line even if the imported sticker is deliberately offset.
            if(!comp.IsEmpty)
            {
                var writing=new Rect((comp.Left-r.X)/d-1,(comp.Top-r.Y)/d,comp.Width/d+2,comp.Height/d);
                // For caret-only hosts reserve nearby text on both sides of the caret.
                if(comp.Width<6*d)writing.Inflate(130,0);
                dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(extent),new RectangleGeometry(writing)));
            }
            theme.Draw(dc,layout,size,focus,item.Word,phase,d);
            if(!comp.IsEmpty) dc.Pop();
            dc.Pop();
        }
        target!.Clear();
        target.Render(visual);
        target.CopyPixels(Int32Rect.Empty,bits,width*height*4,width*4);
        var origin=new Pair(0,0);
        var dest=new Pair(left,top);
        var dims=new Pair(width,height);
        var blend=new Blend{Alpha=255,Format=1};
        if(!CandidateReader.Current(item.Host) || Environment.TickCount64>=expires) return false;
        if(!UpdateLayeredWindow(hwnd,0,ref dest,ref dims,memoryDc,ref origin,0,ref blend,2))
            throw new Win32Exception();
        if(!visible)
        {
            // SWP_NOACTIVATE | SHOWWINDOW | NOSIZE | NOMOVE
            visible=SetWindowPos(hwnd,-1,0,0,0,0,0x53);
        }
        return visible;
    }

    public void Hide()
    {
        if(visible) ShowWindow(hwnd,0);
        visible=false;
        FreeBuffer();
    }

    private void EnsureBuffer(int width,int height)
    {
        if (target?.PixelWidth==width && target.PixelHeight==height) return;
        FreeBuffer();
        var header=new Header { Size=40, Width=width, Height=-height, Planes=1, Bpp=32 };
        try
        {
            memoryDc=CreateCompatibleDC(0);
            if(memoryDc==0)throw new Win32Exception();
            dib=CreateDIBSection(memoryDc,ref header,0,out bits,0,0);
            if(dib==0 || bits==0)throw new Win32Exception();
            var old=SelectObject(memoryDc,dib);
            if(old==0 || old==-1)throw new Win32Exception();
            previous=old;
            target=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        }
        catch
        {
            // Also free partial allocations if no RenderTargetBitmap was created.
            FreeBuffer();
            throw;
        }
    }

    private void FreeBuffer()
    {
        if(previous!=0) SelectObject(memoryDc,previous);
        if(dib!=0) DeleteObject(dib);
        if(memoryDc!=0) DeleteDC(memoryDc);
        previous=dib=bits=memoryDc=0;
        target=null;
    }

    public void Dispose() { Hide(); DestroyWindow(hwnd); }

    [StructLayout(LayoutKind.Sequential)] struct Pair(int x,int y) { public int X=x,Y=y; }
    [StructLayout(LayoutKind.Sequential,Size=40)] struct Header {public int Size,Width,Height; public short Planes,Bpp;}
    [StructLayout(LayoutKind.Sequential)] struct Blend { public byte Operation,Flags,Alpha,Format; }
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)] static extern nint CreateWindowEx(uint ex,string cls,string title,uint style,int x,int y,int w,int h,nint parent,nint menu,nint instance,nint param);
    [DllImport("user32")] static extern bool DestroyWindow(nint h);
    [DllImport("user32")] static extern bool ShowWindow(nint h,int command);
    [DllImport("user32")] static extern bool SetWindowPos(nint h,nint z,int x,int y,int w,int height,int flags);
    [DllImport("user32",SetLastError=true)] static extern bool UpdateLayeredWindow(nint h,nint screen,ref Pair pos,ref Pair size,nint dc,ref Pair source,int key,ref Blend alpha,int flags);
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] static extern bool DeleteDC(nint dc);
    [DllImport("gdi32")] static extern nint CreateDIBSection(nint dc,ref Header info,uint usage,out nint bits,nint section,uint offset);
    [DllImport("gdi32")] static extern nint SelectObject(nint dc,nint obj);
    [DllImport("gdi32")] static extern bool DeleteObject(nint obj);
}
