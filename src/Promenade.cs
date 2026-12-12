using System;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

internal sealed partial class Artwork
{
    private static readonly Brush Leaves=Solid("#14555A"), SeaGlass=Solid("#54BFC6");
    private static readonly Brush LeafInk=Solid("#247867"), Sapling=Solid("#8FD9AB"), Lime=Solid("#CEE574");
    private static readonly Brush Twig=Solid("#186574"), SunTea=Solid("#FFAF41"), Peach=Solid("#F6BF96");
    private static readonly Brush Crimson=Solid("#BB1844"), Scarlet=Solid("#F14435");
    private static readonly Geometry Maple=Path("M0 7 L-8 8 -6 5 -14 0 -8 0 -11 -8 -4 -4 0 -15 3 -4 10 -9 8 -1 14 -2 8 4 10 6 1 7 3 14 1 14 Z");
    private static readonly Geometry BlackRibbon=Path("M0 4 C-11 1 -12 -10 -12 -14 Q-2 -13 0 -1 Q2 -12 12 -14 C11 -7 9 0 0 4 Z");
    private static readonly Geometry Trunk=Path("M-2 0 L-1 -15 -7 -23 -14 -26 -6 -24 -2 -20 -5 -35 -2 -35 0 -24 8 -34 3 -23 11 -26 7 -23 1 -18 2 0 Z");
    private static readonly Geometry Cord=Path("M-108 7 C-78 1 -67 29 -42 21 C-22 14 -30 2 -39 9 C-47 17 -22 31 -6 22 C-2 20 -2 15 -6 14 C-13 12 -14 19 -9 25");

    private static void MapleBrooch(DrawingContext dc)
    {
        dc.DrawEllipse(Paper,new Pen(Leaves,1),new Point(),14.6,14.6);
        dc.DrawGeometry(Midnight,null,BlackRibbon);
        dc.PushTransform(new TranslateTransform(0,4));
        dc.PushTransform(new ScaleTransform(.77,.77));
        dc.DrawGeometry(Crimson,null,Maple);
        Stroke(dc,Paper,.9,-4,-4,4,4);
        Stroke(dc,Paper,.9,4,-4,-4,4);
        dc.Pop();dc.Pop();
    }

    private static void ParkTree(DrawingContext dc,double x,double k,bool reflected,Brush bark,Brush crown)
    {
        dc.PushTransform(new MatrixTransform(reflected?-k:k,0,0,k,x,34));
        dc.DrawGeometry(bark,null,Trunk);
        dc.DrawEllipse(crown,null,new Point(-6,-32),12,8);
        dc.DrawEllipse(crown,null,new Point(5,-30),10,6);
        dc.DrawEllipse(crown,null,new Point(13,-33),9,6);
        dc.DrawEllipse(crown,null,new Point(-15,-29),8,4);
        dc.DrawEllipse(crown,null,new Point(),10,3);
        dc.Pop();
    }

    private static void Park(DrawingContext dc,double w)
    {
        dc.DrawRectangle(Gradient("#ABEFE9","#FFF9CC",86),null,new Rect(0,0,w,40));
        dc.DrawEllipse(Pearl,null,new Point(w*.57,12),9,9);
        dc.DrawRectangle(Gradient("#E4EDA6","#93D59A",90),null,new Rect(0,23,w,18));
        var rand=new Random(907);
        for(double x=0;x<w+12;x+=13)
        {
            double y=15+rand.NextDouble()*5;
            Stroke(dc,Sapling,1.25,x,y,x,29);
            dc.DrawEllipse(rand.Next(3)==0?Lime:Sapling,null,new Point(x,y-4),10,7);
        }
        dc.DrawRectangle(Paper,null,new Rect(0,28,w,12));
        for(double x=-24;x<w+25;x+=24)
        {
            dc.DrawGeometry(Peach,null,Polygon(new(x,34),new(x+12,29),new(x+24,34),new(x+12,39)));
            dc.DrawGeometry(Peach,null,Polygon(new(x,34),new(x+12,39),new(x,44),new(x-12,39)));
        }
        for(int i=0;i<2;i++)
        {
            bool right=i==1;
            int sign=right?-1:1;
            double end=right?w:0;
            for(double d=w*.41;d>=0;d-=36)
                ParkTree(dc,end+sign*d,.81+.05*Math.Cos(d),right,LeafInk,Lime);
            for(double d=w*.32;d>=0;d-=77)
                ParkTree(dc,end+sign*d,1.07,right,Leaves,LeafInk);
        }
        for(int i=0;i<w*.11;i++)
        {
            double x=rand.NextDouble()*w, y=rand.NextDouble()*10;
            dc.PushTransform(new MatrixTransform(.47,0,0,.47,x,y-3));
            dc.PushTransform(new RotateTransform(rand.Next(-55,56)));
            dc.DrawGeometry(i%3==0?Lime:Leaves,null,Maple);
            dc.Pop();dc.Pop();
        }
        // Bench and glass in the foreground.
        if(w>200)
        {
            dc.PushTransform(new TranslateTransform(w*.49,32));
            foreach(int x in new[]{-15,15})
            {
                Stroke(dc,Leaves,2,x,3,x,-12);
                Stroke(dc,Leaves,1.5,x,-4,x+(x<0?-5:5),-4);
            }
            foreach(int y in new[]{-11,-7,-2}) Stroke(dc,Leaves,2.8,-18,y,18,y);
            dc.DrawGeometry(SunTea,new Pen(Paper,.85),Polygon(new(4,-14),new(12,-14),new(11,-4),new(5,-4)));
            Stroke(dc,Crimson,1,8,-11,11,-18);
            Stroke(dc,Pearl,1.45,4,-14,12,-14);
            dc.DrawEllipse(Pearl,null,new Point(7,-7),1,1);
            dc.Pop();
        }

        RibbonKnot(dc,w);
    }

    // The twin trim loosens into a small knot at the end of the ribbon.
    private static void RibbonKnot(DrawingContext dc,double w)
    {
        if(w>245)
        {
            dc.PushTransform(new TranslateTransform(w-49,0));
            dc.DrawGeometry(null,new Pen(Paper,3.3),Cord);
            dc.DrawGeometry(null,new Pen(Crimson,1.8),Cord);
            dc.PushTransform(new MatrixTransform(.73,0,0,-.73,-9,30));
            dc.DrawGeometry(Crimson,new Pen(Paper,1.3),Maple);
            dc.Pop();dc.Pop();
        }
    }

    private static void FloatingLeaves(DrawingContext dc,Rect b,double t,int count=5)
    {
        for(int i=0;i<count;i++)
        {
            var u=((count==5?.22:1d/count)*i+t*.027)%1;
            double x=b.Right+11-(b.Width+22)*u;
            double y=b.Y+b.Height*(.43+.24*Math.Sin(t*1.18+3.7*i));
            double k=.4+.07*(i%3);
            dc.PushTransform(new MatrixTransform(k,0,0,k,x,y));
            dc.PushTransform(new RotateTransform(37*Math.Sin(i+t)+i*63));
            dc.DrawGeometry(i%2==0?Scarlet:Crimson,null,Maple);
            dc.Pop();dc.Pop();
        }
        for(int i=0;i<13;i++)
        {
            double x=b.Left+b.Width*((.618*i+.13)%1);
            double y=b.Top+b.Height*(.41+.29*Math.Cos(i+t*.65));
            double r=1.4+.76*Math.Sin(t+i);
            dc.DrawEllipse(Pearl,null,new Point(x,y),r,r);
        }
    }
}
