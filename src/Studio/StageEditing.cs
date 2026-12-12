using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

public sealed partial class Stage
{
    internal enum Part { None, Primary, Secondary, Split, Left, Right }
    internal bool EditingScene {get;set;}
    internal event Action<bool>? PickCharacter;
    private Rect panelBounds;
    private Rect[] hitBoxes=[];
    private Point start;
    private Skin? anchor;
    private Artwork? initialArt;
    private Part drag;
    private Rect PosterBox=>new(0,0,ActualWidth,ActualHeight+14);

    private static void Outline(DrawingContext dc,Rect bounds)
    {
        bounds.Inflate(3,3);
        dc.DrawRoundedRectangle(null,new Pen(Brushes.White,3),bounds,7,7);
        dc.DrawRoundedRectangle(null,new Pen(Brushes.MediumSlateBlue,1.5),bounds,7,7);
    }
    private void DrawHandle(DrawingContext dc,Rect box)
    {
        var (a,b)=design!.Seam(box,true);
        var center=a+(b-a)*.32;
        dc.DrawEllipse(Brushes.White,new Pen(Brushes.SlateBlue,1.4),center,12,12);
        var pen=new Pen(Brushes.DarkSlateBlue,1.6);
        foreach(int sign in new[]{-1,1})
        {
            var tip=center+new Vector(sign*6,0);
            dc.DrawLine(pen,tip,center+new Vector(sign*3,-3));
            dc.DrawLine(pen,tip,center+new Vector(sign*3,3));
        }
    }
    internal Part PartAt(Point p)
    {
        if(design==null || panelBounds.Contains(p))return Part.None;
        if(artBounds.Contains(p))return Part.Primary;
        if(partnerBounds.Contains(p))return Part.Secondary;
        if(!EditingScene || Backdrop!=0 || !design.HasScene)return Part.None;
        if(!design.HasMontage)return design.Style.RibbonBackground.Length==0 ? Part.Left : Part.Right;
        var (a,b)=design.Seam(PosterBox,true);
        double dx=p.X-(a.X+(b.X-a.X)*p.Y/PosterBox.Height);
        return Math.Abs(dx)<14?Part.Split:dx<0?Part.Left:Part.Right;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if(design==null)return;
        Focus();
        start=e.GetPosition(this);
        int hit=Array.FindIndex(hitBoxes,b=>b.Contains(start));
        if(hit>=0){ Index=hit;IndexChanged?.Invoke();InvalidateVisual();e.Handled=true;return; }
        if(panelBounds.Contains(start))
        {
            double right=(panelBounds.Right-start.X)/zoom;
            if(right<75 && right>25)Step(right>49?-1:1);
            return;
        }
        drag=PartAt(start);
        if(drag==Part.None)return;
        anchor=design.Style;
        if(!CaptureMouse()){drag=Part.None;anchor=null;return;}
        initialArt=design;
        e.Handled=true;
        InvalidateVisual();
    }
    internal static void Move(Skin s,Skin original,Part part,Vector d,Size canvas,double scale,Artwork? image=null)
    {
        if(part is Part.Primary or Part.Secondary)
        {
            var v=d/scale;
            bool second=part==Part.Secondary;
            double x=Math.Clamp(Math.Round((second?original.CompanionX:original.ArtX)+v.X),-200,200);
            double y=Math.Clamp(Math.Round((second?original.CompanionY:original.ArtY)+v.Y),-100,100);
            if(second){s.CompanionX=x;s.CompanionY=y;}else{s.ArtX=x;s.ArtY=y;}
            return;
        }
        var art=image??new Artwork(original);
        if(part==Part.Split)
        {
            s.SceneSplit=Math.Abs(d.X)<.5?original.SceneSplit:Math.Round(Math.Clamp(art.SeamPosition(true)+d.X/canvas.Width,.2,.8),3);
            return;
        }
        bool right=part==Part.Right;
        double width=canvas.Width;
        if(art.HasMontage)
        {
            var (a,b)=art.Seam(new Rect(canvas),true);
            width=right?width-Math.Max(0,Math.Min(a.X,b.X)):Math.Min(width,Math.Max(a.X,b.X));
        }
        var bmp=SkinStore.Decode(right || !art.HasMontage ? original.Background:original.RibbonBackground);
        if(bmp==null)return;
        double scaleToFill=Math.Max(width/bmp.PixelWidth,canvas.Height/bmp.PixelHeight)*(right?original.MainZoom:original.SceneZoom);
        double sx=bmp.PixelWidth*scaleToFill,sy=bmp.PixelHeight*scaleToFill;
        double x0=right?original.MainFocus??.5:original.SceneFocus??(original.Pattern=="Promenade" && art.HasMontage?.425:.5);
        double y0=right ? original.MainHorizon??(art.HasMontage?original.SceneHorizon:null)??.5 : original.SceneHorizon??.5;
        static double Pan(double value,double amount,double visible)
        {
            double edge=Math.Min(.5,visible*.5);
            if(edge>=.5 || Math.Abs(amount)<.0001)return value;
            return Math.Round(Math.Clamp(Math.Clamp(value,edge,1-edge)-amount,edge,1-edge),4);
        }
        var focus=Pan(x0,d.X/sx,width/sx);
        var height=Pan(y0,d.Y/sy,canvas.Height/sy);
        if(right)
        {
            s.MainFocus=focus==x0 ? original.MainFocus : focus;
            s.MainHorizon=height==y0 ? original.MainHorizon : height;
        }
        else
        {
            s.SceneFocus=focus==x0 ? original.SceneFocus : focus;
            s.SceneHorizon=height;
            if(art.HasMontage && original.MainHorizon==null)s.MainHorizon=height==y0?null:y0;
        }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p=e.GetPosition(this);
        var part=IsMouseCaptured?drag:PartAt(p);
        Cursor=part switch
        {
            Part.Split=>Cursors.SizeWE, Part.None=>panelBounds.Contains(p)?Cursors.Hand:Cursors.Arrow,
            _=>Cursors.SizeAll
        };
        if(!IsMouseCaptured || anchor is not {} initial || zoom<=0)return;
        var delta=p-start;
        if(delta.Length<1 && design?.Style==initial)return;
        Edit?.Invoke("画布"+drag,s=>Move(s,initial,drag,delta,PosterBox.Size,zoom,initialArt));
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        var part=drag;
        drag=Part.None;
        anchor=null;
        initialArt=null;
        if(part is Part.Primary or Part.Secondary)PickCharacter?.Invoke(part==Part.Secondary);
        if(part!=Part.None)Released?.Invoke();
        InvalidateVisual();
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        var part=PartAt(e.GetPosition(this));
        if(part==Part.None || part==Part.Split || IsMouseCaptured)return;
        int sign=Math.Sign(e.Delta);
        Edit?.Invoke("缩放"+part,s=>
        {
            if(part==Part.Primary)s.ArtSize=Math.Clamp(s.ArtSize+sign*4,1,180);
            if(part==Part.Secondary)s.CompanionSize=Math.Clamp(s.CompanionSize+sign*4,1,180);
            if(part==Part.Left)s.SceneZoom=Math.Clamp(Math.Round(s.SceneZoom+sign*.1,2),1,3);
            if(part==Part.Right)s.MainZoom=Math.Clamp(Math.Round(s.MainZoom+sign*.1,2),1,3);
        });
        e.Handled=true;
    }
    private void Step(int offset)
    {
        int n=Samples[Sample].Length;
        Index=(Index+offset+n)%n;
        IndexChanged?.Invoke();
        InvalidateVisual();
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(e.Key is Key.Left or Key.Right)
        {
            Step(e.Key==Key.Left?-1:1);
            e.Handled=true;
        }
        else base.OnKeyDown(e);
    }

    // Export an independent render of the sample, never a screen grab or trial text.
    internal void SavePreview(Stream output)
    {
        if(design==null)throw new InvalidOperationException("请先选择皮肤。");
        var picture=new Stage {Playing=false,Backdrop=Backdrop,Dark=Dark,Sample=Sample,Index=Index};
        picture.Update(design.Style);
        var size=new Size(920,518);
        picture.Measure(size);picture.Arrange(new Rect(size));picture.UpdateLayout();
        var bitmap=new RenderTargetBitmap(1840,1036,192,192,PixelFormats.Pbgra32);
        bitmap.Render(picture);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(output);
    }
}
