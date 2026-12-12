using System;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

// Keep the train silhouette part of the stationary plate as the menu resizes.
internal sealed partial class Artwork
{
    private static readonly Brush Midnight=Solid("#0F1128"), TicketGold=Solid("#FFD77E"), Cab=Solid("#090B1F");
    private static readonly Brush TailLamp=Solid("#FF3D59"), FarRange=Solid("#232B61");
    private static readonly Brush LowRange=Solid("#161F46"), PaleStar=Solid("#AFF2FF");
    private static readonly Geometry RailHills=Path("M0 19 L41 12 65 15 96 10 109 14 124 13 170 24 224 20 260 13 302 17 341 7 373 16 408 13 450 22 450 40 0 40 Z");
    private static readonly Geometry Pier=Path("M0 0 L38 0 38 13 34 13 C34 -1 4 -1 4 13 L0 13 Z");
    private static readonly Geometry CabFront=Path("M0 0 L8 0 Q13 1 16 9 L16 12 0 12 Z");

    private static void RailwayClock(DrawingContext dc)
    {
        dc.DrawEllipse(Midnight,new Pen(TicketGold,1.4),new Point(),13,13);
        for(int n=0;n<12;n++)
        {
            dc.PushTransform(new RotateTransform(30*n));
            Stroke(dc,TicketGold,1,0,-11,0,n%3==0?-8:-10);
            dc.Pop();
        }
        Stroke(dc,TicketGold,1.5,0,0,-5,-3);
        Stroke(dc,PaleStar,1.3,0,0,6,-5);
        dc.DrawEllipse(TailLamp,null,new Point(),1.7,1.7);
    }

    private static void Railway(DrawingContext dc,double w)
    {
        var sky=new LinearGradientBrush();
        sky.StartPoint=new Point(0,.25);
        sky.EndPoint=new Point(1,.29);
        sky.GradientStops.Add(new GradientStop(ColorOf("#241537"),0));
        sky.GradientStops.Add(new GradientStop(ColorOf("#4A336C"),.21));
        sky.GradientStops.Add(new GradientStop(ColorOf("#222953"),.42));
        sky.GradientStops.Add(new GradientStop(ColorOf("#13739D"),.69));
        sky.GradientStops.Add(new GradientStop(ColorOf("#0E1D45"),1));
        dc.DrawRectangle(sky,null,new Rect(0,0,w,40));
        var rand=new Random(143);
        for(int i=0;i<w*.35;i++)
        {
            double x=w*rand.NextDouble(),y=rand.NextDouble()*26,r=.3+rand.NextDouble()*.46;
            dc.DrawEllipse(i%5==0?TicketGold:Snow,null,new Point(x,y),r,r);
        }
        dc.PushTransform(new ScaleTransform(w/450,1));
        dc.DrawGeometry(FarRange,null,RailHills);
        dc.PushTransform(new MatrixTransform(-1,0,0,1,450,7));
        dc.DrawGeometry(LowRange,null,RailHills);
        dc.Pop();dc.Pop();

        dc.DrawRectangle(Gradient("#223064","#6093B4",90),null,new Rect(0,29,w,12));
        for(double x=0;x<w;x+=38)
        {
            dc.PushTransform(new TranslateTransform(x,28));
            dc.DrawGeometry(Cab,null,Pier);
            dc.Pop();
        }
        Stroke(dc,Cab,2,0,28,w,28);
        Stroke(dc,TicketGold,.55,0,27,w,27);

        Train(dc,w,rand);
        foreach(double x in new[]{w*.175,w*.83})
        {
            Stroke(dc,Cab,1.5,x,6,x,28);
            Stroke(dc,Cab,1,x-5,9,x+9,9);
            Stroke(dc,Cab,1,x,14,x+8,9);
        }
        Hairpin(dc,w);
    }

    private static void Train(DrawingContext dc,double w,Random rand)
    {
        // Repeat whole carriages. Very short rows get one lit carriage plus the cab.
        int count=Math.Clamp((int)(w*.55/51),1,10);
        double step=Math.Clamp((w-22)/count,26,53);
        double origin=(w-step*count-15)*.55;
        for(int i=0;i<count;i++)
        {
            double x=origin+i*step;
            dc.DrawRoundedRectangle(Cab,null,new Rect(x,15,step-.9,12),2,2);
            dc.DrawRectangle(Cab,null,new Rect(x+step*.22,13.8,step*.24,2));
            for(double off=4;off<step-5;off+=6)
                dc.DrawRoundedRectangle(rand.Next(5)==0?Brass:TicketGold,null,new Rect(x+off,18,4.2,4.4),.6,.6);
            Stroke(dc,Brass,.7,x+1,24,x+step-1,24);
            dc.DrawEllipse(FarRange,null,new Point(x+5,26),1.5,1.5);
            dc.DrawEllipse(FarRange,null,new Point(x+step-5,26),1.5,1.5);
        }
        dc.DrawEllipse(TailLamp,null,new Point(origin+1,23),1.6,1.6);
        double head=origin+count*step-1;
        dc.PushTransform(new TranslateTransform(head,15));
        dc.DrawGeometry(Cab,null,CabFront);
        dc.DrawGeometry(PaleStar,null,Polygon(new(4,2),new(10,2),new(13,7),new(4,7)));
        dc.DrawEllipse(Pearl,null,new Point(15,9),1.6,1.6);
        dc.Pop();
    }

    // Three linked four-point stars, decreasing in size along the track.
    private static void Hairpin(DrawingContext dc,double w,bool outline=false)
    {
        if(w>280)
        {
            double x=w*.86;
            if(outline)
            {
                Stroke(dc,Midnight,2.5,x,16,x+31,16);
                for(int i=0;i<3;i++) Star(dc,Midnight,x+i*14,16,9-1.6*i,0);
            }
            Stroke(dc,PaleStar,.8,x,16,x+31,16);
            for(int i=0;i<3;i++) Star(dc,i==1?TicketGold:Snow,x+i*14,16,7-1.6*i,0);
        }
    }

    private static void Starlight(DrawingContext dc,Rect b,double t)
    {
        for(int j=0;j<7;j++)
        {
            double x=b.X+b.Width*((.173+j*.382)%1), y=b.Y+b.Height*(.15+.16*(j%2));
            Star(dc,j%2==0?PaleStar:TicketGold,x,y,2+.95*Math.Sin(t*1.75+j*4.8),0);
        }
        double u=(t*.048)%1,px=b.Left-50+(b.Width+100)*u,py=b.Top+b.Height*(.43-.4*u);
        dc.PushOpacity(.78);
        dc.DrawGeometry(PaleStar,null,Polygon(new(px,py),new(px-48,py+5),new(px-3,py-1)));
        dc.Pop();
        Star(dc,Pearl,px,py,3.8,0);
    }
}
