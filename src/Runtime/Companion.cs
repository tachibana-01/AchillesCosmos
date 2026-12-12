using System;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace AchillesCosmos.Runtime;

internal sealed class Companion : IDisposable
{
    // Age is measured from the start of the query. A stalled provider cannot make
    // old text look fresh simply by returning after a focus change or a timeout.
    internal sealed record Observation(Candidate Item,long Expires);
    internal sealed class Request
    {
        internal const int Lifetime=220;
        private const int RebuildWindow=65;
        private readonly object gate=new();
        private volatile Observation? latest;
        private volatile bool closed;
        public Observation? Latest => latest;
        public bool ReadWord { get; }
        public nint OnlyWindow { get; }
        public Func<bool> StillActive { get; }
        public Request(bool readWord,nint onlyWindow)
        {
            ReadWord=readWord;
            OnlyWindow=onlyWindow;
            StillActive=()=>!closed;
        }

        // Only an empty -> populated transition needs a dispatcher wake-up. Do not
        // queue the candidate itself, even when the UI thread is temporarily busy.
        public bool Publish(Candidate? item,Host? rebuilding,long started,long now)
        {
            lock(gate)
            {
                if(closed)return false;
                var prior=latest;
                if(item!=null && CandidateReader.Allowed(item.Host.Foreground,OnlyWindow) && now<started+Lifetime)
                {
                    if(!ReadWord && item.Word.Length!=0)item=item with { Word="" };
                    latest=new(item,started+Lifetime);
                    return prior==null;
                }
                if(prior==null)return false;
                // Bridge only a brief UIA rebuild on the same windows. Never reuse
                // the word or marker, and never extend the deadline by retrying.
                var old=prior.Item.Host;
                if(rebuilding is Host h && old.Foreground==h.Foreground &&
                    old.Core==h.Core && old.Frame==h.Frame)
                {
                    long until=Math.Min(prior.Expires,started+RebuildWindow);
                    if(now<until)
                    {
                        latest=new(prior.Item with { Word="",Focus=Rect.Empty },until);
                        return false;
                    }
                }
                latest=null;
                return false;
            }
        }

        // A resize can reverse before UIA has refreshed the selection. Replace the
        // old sample too, so returning to its width cannot resurrect the old word.
        public Observation? TrackMotion(Observation prior,Candidate moved,long now)
        {
            lock(gate)
            {
                if(!ReferenceEquals(latest,prior))return null;
                return latest=new(moved,Math.Min(prior.Expires,now+RebuildWindow));
            }
        }

        // If the MTA already published a replacement, leave the clock running.
        public bool Forget(Observation value)
        {
            lock(gate)
            {
                if(ReferenceEquals(latest,value))latest=null;
                return latest==null;
            }
        }
        public void Close()
        {
            lock(gate) { closed=true; latest=null; }
        }
    }
    private volatile Request? active;
    private volatile bool stopping;
    private int queued;
    private readonly AutoResetEvent changed = new(false);
    private readonly Surface surface = new();
    private readonly DispatcherTimer frameClock;
    private readonly Thread thread;
    private readonly Stopwatch timer=Stopwatch.StartNew();
    private Artwork? artwork;
    private Candidate? shown;
    private long lastDraw;
    public event Action<bool>? FollowingChanged;
    public event Action? PaintFailed;
    public bool Enabled => active!=null;

    public Companion()
    {
        frameClock=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(15)};
        frameClock.Tick+=Paint;
        thread = new Thread(Read){IsBackground=true,Name="AchillesCosmos.IME"};
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }

    // For a draft preview the caller supplies its top-level HWND and restores the
    // applied skin on blur. The window restriction also gates discovery on the MTA.
    public void Set(Skin? skin,nint onlyWindow=0)
    {
        if(stopping)return;
        active?.Close();
        active=null;
        frameClock.Stop();
        Clear();
        artwork=skin==null?null:new Artwork(skin);
        active=skin==null?null:new Request(Artwork.ShowsWord(skin),onlyWindow);
        changed.Set();
    }
    private void Read()
    {
        CandidateReader? reader=null;
        while(!stopping)
        {
            var request=active;
            if(request==null) { changed.WaitOne();continue; }
            long started=Environment.TickCount64;
            Candidate? item=null;
            Host? host=null;
            bool updating=false;
            try
            {
                reader??=new CandidateReader();
                host=reader.Locate(request.OnlyWindow);
                if(host is Host h)
                    item=reader.Query(h,request.ReadWord,out updating,request.StillActive,started+Request.Lifetime);
            }
            // The host can disappear or be replaced between any two UIA calls.
            catch(Exception e) when (e is not OutOfMemoryException) { updating=true; }
            if(request.Publish(item,updating?host:null,started,Environment.TickCount64) &&
                !stopping && !frameClock.Dispatcher.HasShutdownStarted && Interlocked.Exchange(ref queued,1)==0)
                frameClock.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(Wake));
            changed.WaitOne(item!=null || request.Latest!=null ? 21 : 40);
        }
    }

    private void Wake()
    {
        Interlocked.Exchange(ref queued,0);
        if(stopping || active?.Latest==null)return;
        frameClock.Start();
        Paint(null,EventArgs.Empty);
    }

    private void Clear()
    {
        surface.Hide();
        if(shown==null) return;
        shown=null;
        FollowingChanged?.Invoke(false);
    }

    private void Paint(object? sender,EventArgs e)
    {
        var request=active;
        if (artwork==null || request?.Latest is not {} data)
        {
            frameClock.Stop();
            Clear();
            return;
        }
        long now=Environment.TickCount64;
        if(now>=data.Expires || CandidateReader.Reflow(data.Item) is not {} item)
        {
            if(request.Forget(data))frameClock.Stop();
            Clear();
            return;
        }
        if(item.Host.Bounds!=data.Item.Host.Bounds)
        {
            if(request.TrackMotion(data,item,now) is not {} bridge)return;
            data=bridge;
        }
        var speed=SystemParameters.ClientAreaAnimation && artwork.HasMotion ? artwork.Style.Speed : 0;
        if (shown==item && (speed==0 || timer.ElapsedMilliseconds-lastDraw<40)) return;
        try
        {
            if(!surface.Present(artwork,item,timer.Elapsed.TotalSeconds*speed,data.Expires))
            {
                if(request.Forget(data))frameClock.Stop();
                Clear();
                return;
            }
            var first=shown==null;
            shown=item;
            lastDraw=timer.ElapsedMilliseconds;
            if(first) FollowingChanged?.Invoke(true);
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            Set(null);
            PaintFailed?.Invoke();
        }
    }

    public void Dispose()
    {
        if(stopping)return;
        frameClock.Stop();
        active?.Close();
        active=null;
        stopping=true;
        changed.Set();
        if(thread.Join(300))changed.Dispose();
        surface.Dispose();
        shown=null;
    }
}
