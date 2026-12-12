using System;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

internal sealed partial class Artwork
{
    private static readonly Brush Coffee=Solid("#2D1C18"), Paper=Solid("#FFF0D9");
    private static readonly Brush BlueInk=Solid("#18274E"), NightInk=Solid("#23183F");
    private static readonly Brush Butter=Solid("#FFCF67"), Haze=Solid("#C6C4EF");
    private static readonly Geometry Petal=Path("M0 0 Q-4 -5 0 -10 Q4 -5 0 0 Z");
    private static readonly Geometry Flower=Daisy();
    private static readonly Geometry Puff=Path("M-9 8 C-22 9 -22 -6 -12 -5 C-11 -14 3 -15 6 -9 C15 -12 18 -5 16 -2 C24 1 18 10 11 8 Q7 13 2 9 Q-4 13 -9 8 Z");
    private static readonly Geometry Smile=Path("M-2 1 Q0 4 2 1");
    private static readonly Geometry Wisps=Path("M-27 1 Q-22 -1 -12 -1 Q-9 -5 -3 -3 Q2 -10 9 -3 Q17 -4 19 -1 L30 0 Z");

    private static Geometry Daisy()
    {
        var group=new GeometryGroup();
        for(int i=0;i<12;i++)
        {
            var shape=Petal.Clone();
            shape.Transform=new TransformGroup{Children={new TranslateTransform(0,-3),new RotateTransform(i*30)}};
            group.Children.Add(shape);
        }
        group.Freeze();
        return group;
    }

    // A single flat emblem at the outside end of the strip. Its profile repeats
    // the daisy, cloud or star on the corresponding portrait.
    private void CutPaperEmblem(DrawingContext dc)
    {
        if(Skin.IsAtmosphere(s.Pattern)){ AtmosphereEmblem(dc);return; }
        switch(s.Pattern)
        {
            case "NightRail": RailwayClock(dc);break;
            case "Promenade": MapleBrooch(dc);break;
            case "Meadow":
                dc.DrawEllipse(Coffee,null,new Point(),15,15);
                dc.DrawGeometry(Paper,null,Flower);
                dc.DrawEllipse(accent,null,new Point(),3,3);
                break;
            case "Peaks":
                dc.PushTransform(new ScaleTransform(.84,.84));
                dc.DrawGeometry(Paper,new Pen(BlueInk,1.6),Puff);
                dc.DrawEllipse(BlueInk,null,new Point(-4,-2),1.15,1.75);
                dc.DrawEllipse(BlueInk,null,new Point(4,-2),1.15,1.75);
                dc.DrawGeometry(null,new Pen(BlueInk,1.15),Smile);
                dc.Pop();
                break;
            case "Nova":
                dc.DrawGeometry(Butter,new Pen(NightInk,2),Gem);
                Star(dc,accent,0,0,6,0);
                Star(dc,Paper,10,-9,4,0);
                break;
        }
    }

    private void CutPaperDetail(DrawingContext dc,Rect b,double t)
    {
        if(Skin.IsAtmosphere(s.Pattern)){ AtmosphereMotion(dc,b,t);return; }
        switch(s.Pattern)
        {
            case "NightRail": Starlight(dc,b,t);break;
            case "Promenade":
                if(HasMontage && rightStrip!=null)
                {
                    double x=Math.Max(b.Left,rightStrip.Bounds.Left);
                    dc.PushClip(rightStrip);
                    FloatingLeaves(dc,new Rect(x,b.Top,b.Right-x,b.Height),t,3);
                    dc.Pop();
                }
                else FloatingLeaves(dc,b,t);
                break;
            case "Meadow":
                for(int i=0;i<8;i++)
                {
                    var u=(i*.382+t*.032)%1;
                    double x=b.Left-12+(b.Width+24)*u;
                    double y=b.Top+b.Height*(.51+.29*Math.Sin(i*7.4+t*1.2));
                    dc.PushTransform(new TranslateTransform(x,y));
                    dc.PushTransform(new RotateTransform(64+Math.Sin(t+i*5)*44));
                    var k=.6+(i%3)*.22;
                    dc.PushTransform(new ScaleTransform(k,k));
                    dc.DrawGeometry(i%3==0?accent:Paper,null,Petal);
                    dc.Pop();dc.Pop();dc.Pop();
                }
                break;
            case "Peaks":
                for(int i=0;i<4;i++)
                {
                    var u=(i*.27+t*.017)%1;
                    double x=b.Right+32-(b.Width+64)*u;
                    double y=b.Top+b.Height*(.25+.17*i)+2*Math.Sin(t+i);
                    dc.PushTransform(new TranslateTransform(x,y));
                    dc.PushOpacity(.86);
                    dc.DrawGeometry(i==1?Haze:Paper,null,Wisps);
                    dc.Pop();dc.Pop();
                }
                break;
            case "Nova":
                for(int i=0;i<12;i++)
                {
                    double x=b.Left+b.Width*(i*.618%1);
                    double y=b.Top+b.Height*(.15+.62*(i*.37%1));
                    var k=.5+.5*Math.Sin(i*1.7+t*1.65);
                    Star(dc,i%4==1?Butter:Paper,x,y,1+3*k,0);
                }
                break;
        }
    }
}
