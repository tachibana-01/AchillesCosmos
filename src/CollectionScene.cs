using System;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

// Each themed border has two layers. The scenic strip, metalwork and repeat patterns
// are cached per panel size. Only the glints, trails and selection need live updates.
internal sealed partial class Artwork
{
    private static readonly Brush Pearl=Solid("#FFFEFA"), Ice=Solid("#BBE7FA"), Jade=Solid("#658AC5");
    private static readonly Brush Brass=Solid("#D99B46"), Gold=Solid("#FFE5A2"), Claret=Solid("#501A20");
    private static readonly Brush Lilac=Solid("#D6B8FF"), Magenta=Solid("#FE80DB"), Indigo=Solid("#19183F");
    private static readonly Brush Spectrum=Gradient("#72F9FF","#FE85EF",24);
    private static readonly Brush Iridescent=Gradient("#FFB0E6","#62F9FF",80);

    private static SolidColorBrush Solid(string color)
    {
        var b=new SolidColorBrush(ColorOf(color));
        b.Freeze();
        return b;
    }
    private static LinearGradientBrush Gradient(string a,string b,double angle)
    {
        var brush=new LinearGradientBrush(ColorOf(a),ColorOf(b),angle);
        brush.Freeze();
        return brush;
    }
    private static Geometry Path(string data)
    {
        var g=Geometry.Parse(data);
        g.Freeze();
        return g;
    }
    private static void Stroke(DrawingContext dc, Brush b,double thickness,double x,double y,double x2,double y2)
        =>dc.DrawLine(new Pen(b,thickness),new Point(x,y),new Point(x2,y2));

    private (Rect Frame,Rect Strip,bool Reverse) painted;
    private DrawingGroup? plate;

    private void Scene(DrawingContext dc,Layout layout,Size native,double phase)
    {
        // The edge layout leaves just the frame padding below the native row.
        // Don't squeeze a fragment of a face into that border.
        if(HasScene && layout.Ribbon==0)return;
        Rect f=layout.Frame;
        double h=layout.Ribbon+s.Padding;
        Rect strip=new(f.Left,layout.Above?f.Top:native.Height,f.Width,h);
        // Keep the ornaments beside the portrait when it swaps sides.
        bool reverse=s.Pattern is "NightRail" or "Promenade" && !layout.ArtBounds.IsEmpty &&
            layout.ArtBounds.X+layout.ArtBounds.Width*.5<native.Width*.5;
        if(plate==null || painted!=(f,strip,reverse))
        {
            var layer=new DrawingGroup();
            using(var ctx=layer.Open()) PaintPlate(ctx,f,strip,reverse);
            layer.Freeze();
            painted=(f,strip,reverse);
            plate=layer;
        }
        dc.DrawDrawing(plate);
        if(layout.Ribbon<18 || s.Detail==0)return;
        dc.PushClip(new RectangleGeometry(strip));
        dc.PushOpacity(s.Detail);
        if(paperCut) CutPaperDetail(dc,strip,phase);
        else switch(s.Pattern)
        {
            case "Scale": Streamers(dc,strip,phase);break;
            case "Folio": Candlelight(dc,strip,phase);break;
            case "Prism": Meteors(dc,strip,phase);break;
        }
        dc.Pop();
        dc.Pop();
    }

    private void PaintPlate(DrawingContext dc,Rect f,Rect band,bool reverse)
    {
        // Use a wider cut of the source for panoramic strips so that the horizon
        // stays readable even as Microsoft Pinyin changes its number of items.
        if(wallpaper!=null && s.BackgroundOpacity>0)
        {
            dc.PushOpacity(s.BackgroundOpacity);
            if(HasMontage) PaintMontage(dc,band,false);
            else
            {
                var brush=new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill};
                if(HasScene)brush=ScenicCrop(wallpaper,band,s.SceneHorizon!.Value);
                else if(!paperCut)
                {
                    var fraction=Math.Clamp(4*band.Height/band.Width,.22,.85);
                    brush.Stretch=Stretch.Fill;
                    brush.Viewbox=new Rect(0,.5-fraction*.5,1,fraction);
                }
                dc.DrawRectangle(brush,null,band);
            }
            dc.Pop();
        }
        if(s.Detail<=0)return;
        if(Skin.IsAtmosphere(s.Pattern))
        {
            dc.PushOpacity(s.Detail);
            AtmospherePlate(dc,f,band);
            dc.Pop();
            return;
        }
        if(paperCut)
        {
            if(band.Height>=18)
            {
                if(reverse)dc.PushTransform(new ScaleTransform(-1,1,band.Left+band.Width*.5,0));
                if(HasScene) SceneTrim(dc,band);
                else Panorama(dc,band);
                if(reverse)dc.Pop();
            }
            return;
        }
        dc.PushOpacity(s.Detail);
        var edge=f;
        edge.Inflate(-1.6,-1.6);
        double r=Math.Max(0,s.Radius-1.6);
        switch(s.Pattern)
        {
            case "Scale":
                dc.DrawRoundedRectangle(null,new Pen(Pearl,1.3),edge,r,r);
                var scales=new DrawingGroup();
                using(var tile=scales.Open())
                {
                    var arc=Path("M0 0 Q8 13 16 0 M-8 6 Q0 19 8 6 Q16 19 24 6 M0 -12 Q8 1 16 -12");
                    tile.DrawGeometry(null,new Pen(Pearl,.9),arc);
                }
                dc.PushOpacity(.57);
                var scaleBrush=new DrawingBrush(scales) {TileMode=TileMode.Tile,
                    ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,16,12),
                    ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,16,12)};
                dc.DrawRectangle(scaleBrush,null,f);
                dc.Pop();
                break;
            case "Folio":
                dc.DrawRoundedRectangle(null,new Pen(Brass,1),edge,r,r);
                edge.Inflate(-2,-2);
                dc.DrawRoundedRectangle(null,new Pen(Gold,.65),edge,Math.Max(0,r-2),Math.Max(0,r-2));
                dc.PushOpacity(.7);
                for(double x=f.Left+9; x<f.Right-9; x+=8)
                {
                    Stroke(dc,Gold,.65,x-1.5,f.Top+2.5,x+1.5,f.Top+2.5);
                    Stroke(dc,Gold,.65,x-1.5,f.Bottom-2.5,x+1.5,f.Bottom-2.5);
                }
                dc.Pop();
                for(int i=0;i<4;i++)
                {
                    dc.PushTransform(new MatrixTransform(i%2==0?1:-1,0,0,i<2?1:-1,
                        i%2==0?f.Left:f.Right,i<2?f.Top:f.Bottom));
                    dc.DrawGeometry(Brass,new Pen(Gold,.65),Path("M3 24 L3 7 Q3 3 7 3 L24 3 L17 6 L10 6 L6 10 L6 17 Z"));
                    dc.DrawEllipse(Claret,new Pen(Gold,.6),new Point(5,5),1.6,1.6);
                    dc.Pop();
                }
                break;
            case "Prism":
                dc.DrawRoundedRectangle(null,new Pen(Spectrum,1.7),edge,r,r);
                for(double x=f.Left+17; x<f.Right-10; x+=24)
                {
                    Stroke(dc,Magenta,1,x,f.Top+3.5,x+5,f.Top+3.5);
                    Stroke(dc,Ice,1,x+6,f.Top+3.5,x+9,f.Top+3.5);
                }
                var random=new Random(1103);
                for(int i=0;i<band.Width*.16;i++)
                {
                    double x=band.Left+random.NextDouble()*band.Width,y=band.Top+random.NextDouble()*band.Height;
                    if(i%8==0)Star(dc,i%3==0?Magenta:Ice,x,y,2.7,0);
                    else dc.DrawEllipse(i%2==0?Lilac:Pearl,null,new Point(x,y),.65,.65);
                }
                dc.PushOpacity(.45);
                dc.PushClip(new RectangleGeometry(band));
                for(int i=0;i<3;i++)
                {
                    dc.PushTransform(new RotateTransform(-7+i*3,band.Left+band.Width*.55,band.Top+band.Height/2));
                    dc.DrawEllipse(null,new Pen(i==2?Magenta:Ice,.75),
                        new Point(band.Left+band.Width*.55,band.Top+band.Height/2),band.Width*.32,band.Height*(.25+i*.08));
                    dc.Pop();
                }
                dc.Pop();
                dc.Pop();
                break;
        }
        dc.Pop();
    }

    // Only the foreground highlights belong over a detailed illustration.
    // Their end of the strip follows the portrait, without mirroring user art.
    private void SceneTrim(DrawingContext dc,Rect band)
    {
        double scale=band.Height/40;
        double width=band.Width/scale;
        dc.PushClip(new RectangleGeometry(band));
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,band.X,band.Y));
        dc.PushOpacity(s.Detail);
        if(s.Pattern=="NightRail")
        {
            Hairpin(dc,width,true);
            if(HasMontage && width>300 && s.Ornament)
            {
                dc.PushTransform(new MatrixTransform(.7,0,0,.7,0,16));
                Train(dc,width*.5/.7,new Random(143));
                dc.Pop();
            }
        }
        if(s.Pattern=="Promenade") RibbonKnot(dc,width);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void Streamers(DrawingContext dc,Rect b,double t)
    {
        for(int i=0;i<3;i++)
        {
            var g=new StreamGeometry();
            double mid=b.Top+b.Height*.58;
            double Y(double x)=>mid+Math.Sin(x/68+t*.52+i*.4)*b.Height*.2+(i-1)*3;
            using(var p=g.Open())
            {
                p.BeginFigure(new Point(b.Left,Y(b.Left)),false,false);
                for(double x=b.Left+5;x<=b.Right+5;x+=5) p.LineTo(new Point(x,Y(x)),true,true);
            }
            dc.PushOpacity(i==1?.8:.55);
            dc.DrawGeometry(null,new Pen(i switch{0=>Ice,1=>Pearl,_=>Brass},i==1?1.6:.85),g);
            dc.Pop();
            for(int j=0;j<4;j++)
            {
                double x=b.Left+b.Width*((t*.026+i*.149+j*.25)%1);
                if(i==1)Star(dc,Pearl,x,Y(x),5,0);
                else dc.DrawEllipse(Pearl,new Pen(Jade,.55),new Point(x,Y(x)),1.8,1.8);
            }
        }
    }

    private static void Candlelight(DrawingContext dc,Rect b,double t)
    {
        for(int i=0;i<28;i++)
        {
            double y=b.Bottom-(.5+.41*Math.Sin(i*1.43+t*.61))*b.Height;
            var x=b.Left+b.Width*((i*.618)%1)+3*Math.Cos(i+t);
            dc.PushOpacity(.52+.46*Math.Sin(i*2.2+t*2));
            if(i%5==0) Star(dc,Gold,x,y,3.7,.04);
            else dc.DrawEllipse(Gold,null,new Point(x,y),1,1);
            dc.Pop();
        }
        var x0=b.Left+b.Width*.5;
        double center=b.Top+b.Height*.5;
        dc.PushTransform(new TranslateTransform(x0,center));
        dc.PushTransform(new ScaleTransform(.94+.035*Math.Cos(t),.94+.035*Math.Cos(t)));
        Sun(dc,0,0,Math.Min(b.Height*.34,13),Gold);
        dc.Pop();
        dc.Pop();
    }

    private static void Meteors(DrawingContext dc,Rect b,double t)
    {
        for(int i=0;i<3;i++)
        {
            double progress=(t*.132+i*.333)%1;
            double x=b.Right-b.Width*progress;
            double y=b.Top+(.13+progress*.7)*b.Height;
            var color=i==0?Ice:Magenta;
            dc.PushOpacity(.74);
            dc.DrawGeometry(color,null,Polygon(new(x,y),new(x+66,y-9),new(x+6,y+.6)));
            dc.Pop();
            Star(dc,Pearl,x,y,3.7,.1);
        }
    }
    private static Geometry Polygon(params Point[] points)
    {
        var shape=new StreamGeometry();
        using var pen=shape.Open();
        pen.BeginFigure(points[0],true,true);
        pen.PolyLineTo(points.AsSpan(1).ToArray(),true,false);
        return shape;
    }

    private static void Sun(DrawingContext dc,double x,double y,double outer,Brush color)
    {
        var rays=new StreamGeometry();
        using(var path=rays.Open())
        {
            for(int i=0;i<32;i++)
            {
                double a=i*Math.PI/16;
                double r=outer*(i%2==1?.46:i%4==0?1:.78);
                var point=new Point(x+r*Math.Cos(a),y+r*Math.Sin(a));
                if(i==0)path.BeginFigure(point,true,true);
                else path.LineTo(point,true,false);
            }
        }
        dc.DrawGeometry(color,null,rays);
        dc.DrawEllipse(Claret,new Pen(Brass,.6),new Point(x,y),outer*.33,outer*.33);
        dc.DrawEllipse(color,null,new Point(x,y),outer*.2,outer*.2);
    }
}
