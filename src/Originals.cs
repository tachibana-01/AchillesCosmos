using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

// The public gallery is entirely drawn here. Only the encoded strings survive
// generation; exports carry the same pixels even on machines without the studio.
internal static partial class Originals
{
    private static readonly Lazy<Skin[]> Gallery=new(Build);

    public static List<Skin> Create()
    {
        var result=new List<Skin>();
        foreach(var item in Gallery.Value)result.Add(item with {});
        return result;
    }

    private static Skin[] Build()
    {
        var basis=new Skin
        {
            Credit="AchillesCosmos · 原创矢量插画", BackgroundOpacity=1, Detail=.82,
            ArtSize=162, FontSize=16, Padding=5, Ribbon=40, Radius=13, Speed=.6, Bold=true
        };
        return
        [
            basis with
            {
                Name="星海鲸眠", Pattern="Nova", StartColor="#19174A", EndColor="#246BAB",
                AccentColor="#64F1FF", TextColor="#F2F9FF", SceneHorizon=.31,
                Background=Draw(1200,720,Celestial), Decoration=Draw(480,400,Whale)
            },
            basis with
            {
                Name="霞照千羽", Pattern="Meadow", StartColor="#602442", EndColor="#EB8365",
                AccentColor="#FFB95C", TextColor="#FFF3D2", SceneHorizon=.41, Side="Left", Radius=7,
                Background=Draw(1200,720,Sunset), Decoration=Draw(480,420,Crane)
            },
            basis with
            {
                Name="月台来信", Pattern="NightRail", StartColor="#073337", EndColor="#207673",
                AccentColor="#FFE194", TextColor="#FFF1C8", SceneHorizon=.41, Radius=10,
                Background=Draw(1200,720,Moonlight), Decoration=Draw(480,420,Engine)
            }
        ];
    }

    private static string Draw(int width,int height,Action<Canvas> paint)
    {
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())paint(new Canvas(dc));
        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var buffer=new MemoryStream();
        encoder.Save(buffer);
        return Convert.ToBase64String(buffer.GetBuffer(),0,(int)buffer.Length);
    }

    // All path data, palettes and seeded point distributions are local. The
    // drawing helpers use 1200 × 720 landscape and 480-wide portrait coordinates.
    private sealed class Canvas(DrawingContext dc)
    {
        private readonly Dictionary<string,Brush> paints=new();
        private static Color ColorOf(string hex)
        {
            uint v=uint.Parse(hex,System.Globalization.NumberStyles.HexNumber);
            return Color.FromArgb(hex.Length==6?(byte)255:(byte)(v>>24),(byte)(v>>16),(byte)(v>>8),(byte)v);
        }

        // A slash-separated palette makes a vertical blend, or a radial halo
        // when prefixed with '*'. Eight digits specify alpha first.
        private Brush Fill(string palette)
        {
            if(paints.TryGetValue(palette,out var result))return result;
            if(!palette.Contains('/'))result=new SolidColorBrush(ColorOf(palette));
            else
            {
                bool halo=palette[0]=='*';
                var colors=palette[(halo?1:0)..].Split('/');
                GradientBrush blend=halo ? new RadialGradientBrush() :
                    new LinearGradientBrush {StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
                for(int i=0;i<colors.Length;i++)
                    blend.GradientStops.Add(new GradientStop(ColorOf(colors[i]),(double)i/(colors.Length-1)));
                result=blend;
            }
            result.Freeze();
            return paints[palette]=result;
        }
        private Pen Pen(string color,double size)=>new(Fill(color),size)
            {LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        public void Box(string color,double x,double y,double w,double h,double r=0) =>
            dc.DrawRoundedRectangle(Fill(color),null,new Rect(x,y,w,h),r,r);
        public void Oval(string color,double x,double y,double a,double b) =>
            dc.DrawEllipse(Fill(color),null,new Point(x,y),a,b);
        public void Dot(string color,double x,double y,double radius)=>Oval(color,x,y,radius,radius);
        public void Ring(string color,double size,double x,double y,double a,double b) =>
            dc.DrawEllipse(null,Pen(color,size),new Point(x,y),a,b);
        public void Line(string color,double size,double x,double y,double x2,double y2) =>
            dc.DrawLine(Pen(color,size),new Point(x,y),new Point(x2,y2));
        public void Shape(string color,string path,string? edge=null,double size=1) =>
            dc.DrawGeometry(Fill(color),edge==null?null:Pen(edge,size),Geometry.Parse(path));
        public void Trace(string color,double size,string path) =>
            dc.DrawGeometry(null,Pen(color,size),Geometry.Parse(path));
        public void Push(double x,double y,double scale=1,double angle=0)
        {
            var m=Matrix.Identity;
            m.Scale(scale,scale);
            m.Rotate(angle);
            m.Translate(x,y);
            dc.PushTransform(new MatrixTransform(m));
        }
        public void Pop()=>dc.Pop();
        public void Spark(string color,double x,double y,double r)
        {
            Push(x,y,r*.1);
            Shape(color,"M0 -12 Q1 -1 9 0 Q1 1 0 12 Q-1 1 -9 0 Q-1 -1 0 -12Z");
            Pop();
        }
        public void Stars(int seed,int n,double height)
        {
            var rand=new Random(seed);
            for(int i=0;i<n;i++)
            {
                double x=1200*rand.NextDouble(),y=height*rand.NextDouble();
                Dot(i%7==0?"FFE09D":i%3==0?"98CCFFF7":"77FFFFFF",x,y,.5+rand.NextDouble()*1.6);
                if(i%19!=0)continue;
                Dot("*92F6FBFF/22F6FBFF/00F6FBFF",x,y,19);
                Spark(i%2==0?"FFF4C4":"FFFFFF",x,y,rand.Next(4,11));
            }
        }
    }
}
