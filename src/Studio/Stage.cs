using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace AchillesCosmos;

public sealed partial class Stage:FrameworkElement
{
    internal static readonly string[][] Samples=[
        ["星河","星合","星核","星禾","星","行"],
        ["春","纯","唇","醇","椿"],
        ["春江潮水连海平","春江","纯净","春","纯","醇","唇","椿","莼"]
    ];
    private Artwork? design;
    private Brush scene=Brushes.AliceBlue;
    private static readonly Brush Matte=CreateMatte(Color.FromRgb(255,249,237));
    private static readonly Brush NightMatte=CreateMatte(Color.FromRgb(7,15,36));
    private static Brush CreateMatte(Color color)
    {
        var matte=new LinearGradientBrush{StartPoint=new Point(.5,0),EndPoint=new Point(.5,1)};
        matte.GradientStops.Add(new GradientStop(color with {A=24},0));
        matte.GradientStops.Add(new GradientStop(color with {A=165},.48));
        matte.GradientStops.Add(new GradientStop(color with {A=18},1));
        matte.Freeze();
        return matte;
    }
    private readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(46)};
    private readonly Stopwatch clock=new();
    private Rect artBounds,partnerBounds;
    private double zoom=1;
    public int Backdrop,Sample,Index;
    public double Magnify=1;
    public bool Dark, Playing=true;
    internal event Action<string,Action<Skin>>? Edit;
    internal event Action? IndexChanged;
    public event Action? Released;
    private readonly Typeface font=new("Microsoft YaHei UI");

    public Stage()
    {
        Loaded+=(_,_)=>Run();
        Unloaded+=(_,_)=>{clock.Stop();timer.Stop();};
        IsVisibleChanged+=(_,_)=>Run();
        timer.Tick+=(_,_)=>InvalidateVisual();
    }
    public bool Suspended {get;set;}
    public void Run()
    {
        bool animate=Playing && !Suspended && IsVisible && design?.HasMotion==true && SystemParameters.ClientAreaAnimation;
        if(animate){clock.Start();timer.Start();} else {timer.Stop();clock.Stop();}
        InvalidateVisual();
    }
    public void Update(Skin skin)
    {
        if(!ReferenceEquals(design?.Style.Background,skin.Background))
        {
            var image=SkinStore.Decode(skin.Background);
            scene=image==null ? Brushes.AliceBlue : new ImageBrush(image){Stretch=Stretch.UniformToFill};
            scene.Freeze();
        }
        if(design?.Style!=skin) design=new Artwork(skin);
        Run();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(design==null||ActualWidth<20||ActualHeight<20)return;
        var bg=new Rect(0,0,ActualWidth,ActualHeight+14);
        if(Backdrop==0 && design.HasScene)
        {
            dc.PushClip(new RectangleGeometry(bg,13,13));
            dc.DrawDrawing(design.Poster(bg));
            dc.Pop();
        }
        else dc.DrawRoundedRectangle(Backdrop switch {1=>Brushes.WhiteSmoke,2=>new SolidColorBrush(Color.FromRgb(30,34,45)),_=>scene},null,bg,13,13);
        if(Backdrop==0 && Artwork.IsCut(design.Style.Pattern) && !design.HasScene)
            dc.DrawRoundedRectangle(design.Style.Pattern=="NightRail"?NightMatte:Matte,null,bg,13,13);
        if(EditingScene && Backdrop==0 && design.HasMontage)DrawHandle(dc,bg);
        var words=Samples[Sample];
        var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var boxes=new Rect[words.Length];
        double x=6;
        for(int i=0;i<words.Length;i++)
        {
            double w=32+words[i].Length*16;
            boxes[i]=new Rect(x,5,w,27);
            x+=Math.Max(64,w+4);
        }
        var row=new Size(x+73,37);
        var layout=design.Arrange(row,false);
        var ext=layout.Extent;
        // Keep the view fixed while dragging, including when the artwork moves past the row.
        if(!IsMouseCaptured) zoom=Magnify*Math.Min(1,Math.Min((ActualWidth-34)/ext.Width,(ActualHeight-24)/ext.Height));
        if(zoom<=0)return;
        // On illustrated stages seat the preview below the skyline like a VN
        // dialogue box. Keep it centered on the plain inspection backgrounds.
        double anchor=Backdrop==0 && design.HasScene ? .86 : .46;
        if(!IsMouseCaptured) origin=new((ActualWidth-ext.Width*zoom)/2-ext.Left*zoom,
            (ActualHeight-ext.Height*zoom)*anchor-ext.Top*zoom);
        dc.PushTransform(new MatrixTransform(zoom,0,0,zoom,origin.X,origin.Y));
        design.Draw(dc,layout,row,boxes[Index],words[Index],clock.Elapsed.TotalSeconds*design.Style.Speed,dpi);
        Rect Map(Rect p)=>p.IsEmpty?Rect.Empty:new Rect(origin.X+zoom*p.X,origin.Y+zoom*p.Y,p.Width*zoom,p.Height*zoom);
        artBounds=Map(layout.ArtBounds);
        partnerBounds=Map(layout.Companion);
        panelBounds=Map(new Rect(new Point(),row));
        hitBoxes=Array.ConvertAll(boxes,Map);
        if(!layout.ArtBounds.IsEmpty && drag==Part.Primary) Outline(dc,layout.ArtBounds);
        if(!layout.Companion.IsEmpty && drag==Part.Secondary) Outline(dc,layout.Companion);
        dc.DrawRoundedRectangle(new SolidColorBrush(Artwork.ColorOf(Dark?"#29292B":"#FAFAFA")),null,new Rect(new Point(),row),5,5);
        var ink=Dark?Brushes.WhiteSmoke:Brushes.Black;
        for(int i=0;i<boxes.Length;i++)
        {
            var b=boxes[i];
            if(i==Index)
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(Artwork.ColorOf(Dark?"#3E3E42":"#EEEEEE")),null,b,5,5);
                dc.DrawRoundedRectangle(Brushes.DodgerBlue,null,new Rect(b.X,b.Y+5,3,17),2,2);
            }
            dc.PushOpacity(.7);
            Text(dc,(i+1).ToString(),b.Left+9,14,ink,dpi);
            dc.Pop();
            Text(dc,words[i],b.Left+23,15,ink,dpi);
        }
        Text(dc,"◂   ▸   ﹀",x+5,15,ink,dpi);
        dc.Pop();
    }
    private Point origin;
    private void Text(DrawingContext dc,string value,double x,double fs,Brush ink,double dpi)
    {
        var t=new FormattedText(value,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,font,fs,ink,dpi);
        dc.DrawText(t,new Point(x,(37-t.Height)/2));
    }
}
