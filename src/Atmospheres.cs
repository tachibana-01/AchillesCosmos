using System;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

internal sealed partial class Artwork
{
    private static readonly Brush Graphite=Solid("#050B18"),TerminalBlack=Solid("#010E08"),
        NeonBlack=Solid("#090E14"),CosmosBlack=Solid("#0B1027"), Mint=Solid("#D9FFEB"),
        ArcBlue=Solid("#0CFFFF"), SignalRed=Solid("#FF3348"), WhiteGold=Solid("#FFE5AB");
    private static readonly Brush Tail=Gradient("#00B7E1FF","#DDFFF0D2",0);
    private static readonly Brush RedChoice=Gradient("#FF5A4D","#AB0012",90),
        BlueChoice=Gradient("#6DBAFF","#0744D4",90);
    private static readonly Geometry Voltage=Path("M0 -12 H10 L2 -2 H9 L-8 14 -3 3 H-10 Z"),
        PathBadge=Path("M-9 -14 H14 V8 L8 14 H-14 V-9 Z"),
        Compass=Path("M0 -13 L2 -2 10 0 2 2 0 13 -2 2 -10 0 -2 -2 Z");

    // Glyphs are strokes on a tiny grid. Cache complete trails so that a frame
    // only translates one drawing per stream, even when the candidate row grows.
    private static readonly Lazy<DrawingGroup[]> Rain=new(BuildRain);
    private static DrawingGroup[] BuildRain()
    {
        Geometry[] marks=[
            Path("M-3 -3 H3 L1 0 M0 -1 V1 L-2 4"),Path("M-3 0 L3 -4 M0 -2 V4"),
            Path("M0 -4 V-2 M-3 0 V-2 H3 V0 L0 4"),Path("M-3 -2 H3 L2 3 H0 M-1 -4 V1 L-3 4"),
            Path("M-3 -2 H3 V3 H-3"),Path("M-3 -3 H3 M-3 0 H3 M0 0 V2 L-2 4"),
            Path("M-2 -4 H1 L2 -3 V3 H-2 Z M-2 2 L2 -3"),Path("M-2 -2 L0 -4 V3 M-2 3 H2"),
            Path("M-3 -3 H2 V3 H-2 V0 H2"),Path("M-3 -3 H2 L0 1 -3 4 M0 1 L3 4"),
            Path("M0 -4 V4 M0 -1 L3 1"),Path("M-3 -3 H3 L-2 4"),
            Path("M-3 -3 L-1 -1 M-3 3 L1 1 3 -3"),Path("M-3 -3 L0 -1 M-3 0 L0 2 M-3 4 L3 -3"),
            Path("M-3 -3 H3 V3 H-3 Z"),Path("M-3 -2 H3 M-3 1 H3 M-1 -4 L1 4")
        ];
        Brush[] colors=[Mint,Solid("#64FF9A"),Solid("#08D863"),Solid("#9B02C257"),Solid("#5500C944")];
        var glow=new RadialGradientBrush(ColorOf("#CA00FF55"),ColorOf("#0000FF55"));
        var trails=new DrawingGroup[13];
        for(int i=0;i<trails.Length;i++)
        {
            var trail=new DrawingGroup();
            using(var ctx=trail.Open())
            {
                ctx.DrawEllipse(glow,null,new Point(0,-2),9,12);
                for(int j=0;j<colors.Length;j++)
                {
                    ctx.PushTransform(new MatrixTransform(-1,0,0,1,0,-10*j));
                    ctx.DrawGeometry(null,new Pen(colors[j],j==0?1.35:1),marks[(i*7+j*5+i*j)%marks.Length]);
                    ctx.Pop();
                }
            }
            trail.Freeze();
            trails[i]=trail;
        }
        return trails;
    }

    // Cached along with the scenic crop. Keep fine details near the outer edges
    // so they remain visible even on a very long or very short native row.
    private void AtmospherePlate(DrawingContext dc,Rect frame,Rect band)
    {
        dc.PushClip(new RectangleGeometry(band));
        double l=band.Left,r=band.Right,w=band.Width,h=band.Height,y=band.Bottom;
        if(s.Pattern=="Terminal")
        {
            // Fade the brightest background characters behind the falling foreground.
            dc.DrawRectangle(Solid("#35000603"),null,band);
            Stroke(dc,Solid("#6701CB62"),.75,l,y-1.5,r,y-1.5);
        }
        else if(s.Pattern=="Neon")
        {
            // Dark sill, segmented cyan inlay and high-visibility industrial markings.
            double x=l+w*.42;
            dc.DrawGeometry(NeonBlack,null,Polygon(new(l,y-7),new(x-21,y-7),new(x-16,y-2),
                new(r-87,y-2),new(r-82,y-7),new(r,y-7),new(r,y),new(l,y)));
            Stroke(dc,ArcBlue,1.6,l+w*.09,y-5,l+w*.24,y-5);
            Stroke(dc,SignalRed,2,r-77,y-4,r-61,y-4);
            for(int i=0;i<6;i++)
            {
                double u=x-10+i*7;
                dc.DrawGeometry(NeonBlack,null,Polygon(new(u,y-3),new(u+5,y-9),new(u+9,y-9),new(u+4,y-3)));
            }
            for(int i=0;i<14;i++)
            {
                double u=r-49+i*3;
                dc.DrawRectangle(accent,null,new Rect(u,y-6,i%3==0?2:1,5));
            }
        }
        else
        {
            // A brass celestial chart with two elliptical orbits.
            var goldLine=Solid("#82FFDC94");
            dc.DrawEllipse(null,new Pen(goldLine,.75),new Point(l+w*.5,y+h*.87),w*.47,h*1.35);
            dc.DrawEllipse(null,new Pen(goldLine,.55),new Point(l+w*.55,y+h*.76),w*.38,h*1.04);
            for(int i=0;i<=60;i++)
            {
                double x=l+w*i/60;
                Stroke(dc,goldLine,.65,x,y-1,x,y-(i%10==0?7:i%5==0?5:3));
            }
        }
        dc.Pop();
        // The top rail is intentionally shallow. All geometry remains clipped
        // both to the rounded panel and to the hole for the native candidate row.
        if(s.Padding<3)return;
        double top=frame.Top+s.Padding*.5;
        if(s.Pattern=="Terminal")
        {
            Stroke(dc,accent,.65,frame.Left+6,top,frame.Right-6,top);
        }
        else if(s.Pattern=="Neon")
        {
            dc.DrawRectangle(accent,null,new Rect(frame.Left,frame.Top,frame.Width,s.Padding));
            double end=frame.Left+frame.Width*.38;
            Stroke(dc,NeonBlack,2,frame.Left,top,end,top);
            Stroke(dc,ArcBlue,1.7,end-36,top,end,top);
            for(int i=1;i<=4;i++)Stroke(dc,NeonBlack,2,end+6*i,top+1.5,end+6*i+3,top-1.5);
            Stroke(dc,NeonBlack,1,frame.Right-frame.Width*.19,top,frame.Right-15,top);
        }
        else Stroke(dc,WhiteGold,.6,frame.Left+11,top,frame.Right-11,top);
    }

    private void AtmosphereMotion(DrawingContext dc,Rect b,double t)
    {
        if(s.Pattern=="Terminal")
        {
            var trails=Rain.Value;
            double travel=b.Height+63;
            for(int i=0;i*22+7<b.Width;i++)
            {
                double x=b.Left+9+22*i+6*Math.Sin(31.2*i);
                double speed=25+((i*13)%33);
                double offset=t*speed+(i*.618+.13)*travel;
                double y=b.Top-8+offset%travel;
                int shape=(int)((i+Math.Floor(offset/travel))%trails.Length);
                dc.PushTransform(new TranslateTransform(x,y));
                dc.DrawDrawing(trails[shape]);
                dc.Pop();
            }
        }
        else if(s.Pattern=="Neon")
        {
            // Small interrupted pulses, no full-width flashes across the candidate text.
            double x=b.Left-75+(b.Width+120)*((t*.29+.36)%1);
            double y=b.Bottom-3;
            Stroke(dc,ArcBlue,2,x,y,x+47,y);
            Stroke(dc,ArcBlue,2,x+52,y-2,x+63,y-2);
            Stroke(dc,SignalRed,1.5,x+46,y-1,x+57,y-1);
            for(int i=0;i<4;i++)
            {
                double u=(t*.79+i*.284)%1;
                if(u>.29)continue;
                double a=b.Left+b.Width*(.17+i*.187)+Math.Floor(u*22)*3;
                double v=b.Top+b.Height*(.21+(i%3)*.22);
                Stroke(dc,NeonBlack,1,a,v,a+17,v);
                Stroke(dc,ArcBlue,2,a+4,v-2,a+24,v-2);
                Stroke(dc,SignalRed,1,a+20,v+2,a+29,v+2);
            }
        }
        else
        {
            for(int i=0;i<16;i++)
            {
                double x=b.Left+b.Width*((i*.618+.03)%1), y=b.Y+b.Height*(.09+.8*((i*.375+.1)%1));
                double k=(1+Math.Sin(i*7.4+t*1.6))*.5;
                Star(dc,i%3==0?accent:Pearl,x,y,1+3.1*k,.14);
            }
            // Leave a long pause between shooting stars.
            double u=(t*.14+.083)%1;
            if(u<.27)
            {
                double x=b.Left+(b.Width+92)*u/.27;
                double y=b.Y+b.Height*(.16+u*2.5);
                dc.DrawGeometry(Tail,null,Polygon(new(x-82,y-12),new(x,y-1),new(x,y+1)));
                Star(dc,WhiteGold,x,y,3.6,.07);
            }
        }
    }

    private void AtmosphereEmblem(DrawingContext dc)
    {
        switch(s.Pattern)
        {
            case "Terminal":
                dc.PushTransform(new RotateTransform(-36));
                for(int i=0;i<2;i++)
                {
                    double y=i==0?-6:6;
                    dc.DrawRoundedRectangle(i==0?RedChoice:BlueChoice,new Pen(TerminalBlack,1.4),
                        new Rect(-10,y-4.5,20,9),4.5,4.5);
                    Stroke(dc,TerminalBlack,.85,0,y-4,0,y+4);
                    Stroke(dc,Pearl,1,-6,y-2,-2,y-2);
                    Stroke(dc,Pearl,.75,2,y-2,5,y-2);
                }
                dc.Pop();
                break;
            case "Neon":
                dc.DrawGeometry(NeonBlack,new Pen(accent,1),PathBadge);
                dc.PushTransform(new TranslateTransform(1.7,1));
                dc.DrawGeometry(ArcBlue,null,Voltage);
                dc.Pop();
                dc.DrawGeometry(accent,null,Voltage);
                break;
            case "Cosmos":
                dc.DrawEllipse(CosmosBlack,new Pen(accent,1),new Point(),11,11);
                dc.DrawGeometry(WhiteGold,null,Compass);
                Star(dc,accent,10,-9,3.5,0);
                break;
        }
    }

    private void AtmosphereTag(DrawingContext dc,Rect b,double pad)
    {
        double x=b.Left,r=b.Right,y=b.Top,z=b.Bottom;
        if(s.Pattern=="Terminal")
        {
            dc.DrawRectangle(TerminalBlack,null,b);
            foreach(double u in new[]{x,r})
            {
                double dx=(u==x?1:-1)*Math.Min(6,pad);
                Stroke(dc,accent,1.5,u,y,u,z);
                Stroke(dc,accent,1.5,u,y,u+dx,y);
                Stroke(dc,accent,1.5,u,z,u+dx,z);
            }
        }
        else if(s.Pattern=="Neon")
        {
            double inset=Math.Min(8,pad);
            var path=Polygon(new(x+inset,y),new(r,y),new(r,z-inset),new(r-inset,z),new(x,z),new(x,y+inset));
            dc.PushTransform(new TranslateTransform(1.8,1.8));
            dc.DrawGeometry(ArcBlue,null,path);
            dc.Pop();
            dc.DrawGeometry(NeonBlack,new Pen(accent,1.2),path);
            Stroke(dc,SignalRed,2,x,y+inset,x,z);
            if(pad>=10)Stroke(dc,ArcBlue,1.7,r-5,y+3,r-5,y+7);
        }
        else
        {
            dc.DrawRoundedRectangle(CosmosBlack,new Pen(accent,.9),b,b.Height*.5,b.Height*.5);
            if(pad>10)
            {
                Star(dc,WhiteGold,x+7,y+b.Height/2,3.3,0);
                Star(dc,WhiteGold,r-7,y+b.Height/2,3.3,0);
            }
        }
    }
}
