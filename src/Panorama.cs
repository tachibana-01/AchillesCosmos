using System;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

internal sealed partial class Artwork
{
    // Compose in units of strip height. Mountains and hills can span a long panel,
    // but flowers, moons and the planet always keep their original proportions.
    // Everything here is static and goes into the cached plate, not the frame loop.
    private void Panorama(DrawingContext dc,Rect band)
    {
        double scale=band.Height/40, width=band.Width/scale;
        dc.PushClip(new RectangleGeometry(band));
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,band.X,band.Y));
        dc.PushOpacity(s.Detail);
        switch(s.Pattern)
        {
            case "Meadow": Meadow(dc,width); break;
            case "Peaks": Peaks(dc,width); break;
            case "Nova": SkyCity(dc,width); break;
            case "NightRail": Railway(dc,width); break;
            case "Promenade": Park(dc,width); break;
        }
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static readonly Brush Rust=Solid("#B3461C"), Marigold=Solid("#EC7328"), Sunset=Solid("#F65311");
    private static readonly Brush Snow=Solid("#FFF4E6"), Dusk=Solid("#5F79CE"), Pine=Solid("#263C76");
    private static readonly Brush Violet=Solid("#6745C1"), Orchid=Solid("#AC429C");
    private static readonly Geometry HillBack=Path("M0 32 Q82 11 159 28 Q193 35 262 26 Q350 13 450 31 L450 42 L0 42 Z");
    private static readonly Geometry HillNear=Path("M0 36 Q76 39 142 28 Q200 23 269 36 Q356 22 450 34 L450 42 L0 42 Z");
    private static readonly Geometry Blade=Path("M0 0 Q3 -14 20 -16 Q7 -11 0 0 Z M1 0 Q-4 -16 -11 -17 Q-3 -8 1 0 Z");
    private static readonly Geometry Bloom=Path("M0 0 C-2 -3 -4 -9 -2 -12 L0 -11 2 -12 C4 -10 3 -4 0 0 Z");
    private static readonly Geometry Stalk=Path("M0 0 Q-2 14 2 34 M0 18 Q-8 15 -8 10 Q-2 12 0 18 M0 22 Q3 15 10 15 Q7 20 0 22");

    private void Meadow(DrawingContext dc,double w)
    {
        dc.DrawRectangle(Gradient("#FFE8C8","#FFDDA8",90),null,new Rect(0,0,w,40));
        dc.DrawEllipse(Sunset,null,new Point(w*.54,21),16,16);
        dc.PushTransform(new ScaleTransform(w/450,1));
        dc.DrawGeometry(Rust,null,HillBack);
        dc.DrawGeometry(Marigold,null,HillNear);
        dc.Pop();
        var rand=new Random(314);
        for(int i=0;i<w/8;i++)
        {
            double x=rand.NextDouble()*w;
            double k=.31+rand.NextDouble()*.63;
            dc.PushTransform(new MatrixTransform(k,0,0,k,x,41));
            dc.DrawGeometry(i%4==0?Rust:Coffee,null,Blade);
            dc.Pop();
        }
        void Cosmos(double x,double y,double size,double tilt,Brush ink)
        {
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new RotateTransform(tilt));
            dc.DrawGeometry(ink,new Pen(ink,.9),Stalk);
            dc.PushTransform(new ScaleTransform(size,size*.76));
            for(int j=0;j<8;j++)
            {
                dc.PushTransform(new RotateTransform(45*j));
                dc.DrawGeometry(ink,null,Bloom);
                dc.Pop();
            }
            dc.DrawEllipse(Paper,new Pen(ink,1),new Point(),2.8,2.8);
            dc.Pop();dc.Pop();dc.Pop();
        }
        Cosmos(w*.19,22,.68,22,Rust);
        Cosmos(w*.28,16,1.34,-17,Coffee);
        Cosmos(w*.33,27,.69,24,Coffee);
        Cosmos(w*.72,24,.71,-24,Rust);
        if(w>370)
        {
            Cosmos(w*.13,14,.94,-17,Coffee);
            Cosmos(w*.79,14,1.17,18,Coffee);
        }
    }

    private static readonly Geometry Ridge=Path("M0 26 L42 11 63 19 100 9 131 22 209 29 256 14 271 16 311 6 357 17 374 12 412 24 450 12 450 40 0 40 Z");
    private static readonly Geometry Summit=Path("M-85 30 L-35 11 -26 13 0 0 20 10 30 9 66 29 Z");
    private static readonly Geometry SnowCap=Path("M-44 20 L0 0 20 10 30 9 48 19 28 12 23 15 5 5 11 12 -2 6 -20 17 -14 9 Z");
    private static readonly Geometry River=Path("M0 27 Q135 22 208 28 Q287 31 331 23 L454 40 L342 40 Q265 29 160 34 Q60 38 0 36 Z");
    private static readonly Geometry Swallow=Path("M-6 -4 Q-2 -4 0 0 Q3 -3 7 -2 Q2 -1 0 3 Q-2 -2 -6 -4 Z");
    private static readonly Geometry Fir=Path("M0 0 L-4 7 -2 7 -7 14 -4 13 -10 21 10 21 4 13 7 14 2 7 4 7 Z");
    private void Peaks(DrawingContext dc,double w)
    {
        dc.DrawRectangle(Gradient("#3B5BC0","#97A4E0",90),null,new Rect(0,0,w,40));
        dc.DrawEllipse(Snow,null,new Point(w*.43,18),12,12);
        dc.PushTransform(new ScaleTransform(w/450,1));
        dc.DrawGeometry(Haze,null,Ridge);
        dc.DrawGeometry(Snow,null,River);
        dc.Pop();
        void Mountain(double f,double top,double k)
        {
            dc.PushTransform(new MatrixTransform(k,0,0,k,f*w,top));
            dc.DrawGeometry(Dusk,null,Summit);
            dc.DrawGeometry(Snow,null,SnowCap);
            dc.Pop();
        }
        Mountain(.25,10,.88);
        Mountain(.78,6,1.1);
        Mountain(.68,15,.8);
        Mountain(.93,15,1.25);
        dc.DrawGeometry(Pine,null,Polygon(new(0,27),new(w*.13,32),new(w*.33,41),new(0,41)));
        dc.DrawGeometry(Pine,null,Polygon(new(w,19),new(w*.81,25),new(w*.56,41),new(w,41)));
        for(int i=0;i<4;i++)
        {
            double k=.58+.14*(i%3);
            dc.PushTransform(new MatrixTransform(k,0,0,k,w*.52+i*12,14+4*Math.Cos(i*1.35)));
            dc.DrawGeometry(BlueInk,null,Swallow);
            dc.Pop();
        }
        var rand=new Random(80);
        for(int i=0;i<w/8;i++)
        {
            double u=rand.NextDouble();
            double k=.2+rand.NextDouble()*.91;
            dc.PushTransform(new MatrixTransform(k,0,0,k,(i%2==0?1-u*.22:u*.23)*w,42-21*k));
            dc.DrawGeometry(BlueInk,null,Fir);
            dc.Pop();
        }
    }

    private void SkyCity(DrawingContext dc,double w)
    {
        dc.DrawRectangle(Gradient("#482DA3","#8155D3",87),null,new Rect(0,0,w,40));
        var rand=new Random(94);
        for(int i=0;i<w/7;i++)
        {
            var point=new Point(rand.NextDouble()*w,rand.NextDouble()*30);
            dc.DrawEllipse(i%4==0?Butter:Snow,null,point,.6,.6);
        }
        double cx=w*.61,cy=18;
        dc.PushTransform(new TranslateTransform(cx,cy));
        dc.PushTransform(new RotateTransform(-13));
        var ring=new Pen(accent,2.4);
        dc.DrawEllipse(null,ring,new Point(),30,4.4);
        dc.DrawEllipse(Paper,null,new Point(),13.5,13.5);
        dc.PushClip(new RectangleGeometry(new Rect(-34,0,68,8)));
        dc.DrawEllipse(null,ring,new Point(),30,4.4);
        dc.Pop();
        dc.Pop();dc.Pop();
        if(w>310)
        {
            double x=w*.32;
            dc.DrawGeometry(accent,null,Polygon(new(x-50,3),new(x,12),new(x,15)));
            dc.DrawEllipse(Paper,null,new Point(x,13.5),2,2);
        }
        for(int layer=0;layer<2;layer++)
        {
            double x=-4;
            while(x<w)
            {
                double width=6+rand.NextDouble()*13;
                double horizon=layer==0?33:41;
                double y=horizon-rand.NextDouble()*(5+Math.Min(1,Math.Abs(x/w-.61)*5)*10);
                var color=layer==0?(rand.Next(4)==0?Orchid:accent):NightInk;
                dc.DrawRectangle(color,null,new Rect(x,y,width+.5,42-y));
                if(rand.Next(3)==1)Stroke(dc,color,1,x+4,y,x+4,y-4);
                if(width>9 && y<37)
                    dc.DrawRectangle(Paper,null,new Rect(x+2,y+2,3,1.6));
                x+=width;
            }
        }
        double tower=w*.8;
        dc.DrawGeometry(NightInk,null,Polygon(new(tower,4),new(tower+6,41),new(tower-6,41)));
        dc.DrawEllipse(NightInk,null,new Point(tower,17),8,2);
        Stroke(dc,Butter,1,tower-5,17,tower+5,17);
    }
}
