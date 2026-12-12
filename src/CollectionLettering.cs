using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace AchillesCosmos;

internal sealed partial class Artwork
{
    private static readonly Geometry CloudCurl=Path("M-12 5 C-22 4 -20 -5 -13 -5 C-11 -12 -3 -12 0 -8 C7 -15 14 -9 13 -4 C21 -4 22 5 12 5 Z");
    private static readonly Geometry Purl=Path("M-17 2 C-6 6 -5 -2 0 -2 C7 -2 4 5 -1 2 M4 5 C14 4 9 -1 16 -2");
    private static readonly Geometry Pennant=Path("M-10 -16 L10 -16 L10 24 L0 17 L-10 24 Z");
    private static readonly Geometry PawPad=Path("M-6 2 Q-1 -5 4 0 C11 6 6 8 2 7 C-2 5 -3 8 -6 6 Q-8 5 -6 2");
    private static readonly Geometry Gem=Path("M0 -15 Q2 -3 14 0 Q2 2 0 15 Q-2 3 -14 0 Q-2 -2 0 -15Z");
    private static readonly Brush PearlGlass=Solid("#EEFAFCFF"), RedLeather=Solid("#ED491820"), VioletGlass=Solid("#E516133E");
    private static readonly Brush Seal=Gradient("#C04B28","#710F26",83);

    // A dragged portrait can sit in the middle of the strip. Use the largest
    // clear interval instead of assuming a portrait only obstructs one edge.
    internal static (double Left,double Right) LabelSpan(Layout layout,double width,double y,double height)
    {
        double margin=Math.Clamp((width-24)/2,1,9);
        double cursor=margin,end=width-margin,left=margin,right=margin;
        void Skip(Rect bounds)
        {
            if(bounds.IsEmpty || bounds.Bottom<=y-height/2 || bounds.Top>=y+height/2 ||
                bounds.Right+3<=cursor || bounds.Left-3>=end)return;
            if(bounds.Left-3-cursor>right-left)(left,right)=(cursor,bounds.Left-3);
            cursor=Math.Max(cursor,bounds.Right+3);
        }
        var first=layout.ArtBounds;
        var second=layout.Companion;
        if(first.Left>second.Left)(first,second)=(second,first);
        Skip(first);
        Skip(second);
        if(end-cursor>right-left)(left,right)=(cursor,end);
        return (left,right);
    }

    private void Lettering(DrawingContext dc,Layout layout,Size native,string word,double phase,double dpi)
    {
        if(layout.Ribbon<12)return;
        var h=layout.Ribbon;
        var y=layout.Above ? layout.Frame.Top+s.Padding*.62+h/2 : layout.Frame.Bottom-s.Padding*.62-h/2;
        var f=layout.Frame;
        var (left,right)=LabelSpan(layout,native.Width,y,h);
        var art=layout.ArtBounds;
        bool leftArt=!art.IsEmpty ? art.Left+art.Width/2<native.Width/2 : s.Side=="Left";
        if(s.Ornament && h>=22 && right-left>=105 && (leftArt?right>=native.Width-9:left<=9))
        {
            var inset=paperCut?19:13;
            double x=layout.Companion.IsEmpty ? (leftArt?f.Right-inset:f.Left+inset) :
                (leftArt?native.Width-inset:inset);
            dc.PushTransform(new TranslateTransform(x,y));
            double scale=Math.Min(1,h/32);
            dc.PushTransform(new ScaleTransform(scale,scale));
            if(paperCut)CutPaperEmblem(dc);
            else if(s.Pattern=="Folio")Bookmark(dc,layout.Above);
            else if(s.Pattern=="Scale")CloudJewel(dc,layout.Above,phase);
            else Comet(dc,phase);
            dc.Pop();
            dc.Pop();
            double reserve=layout.Companion.IsEmpty?30*scale:inset+17*scale-8;
            if(leftArt)right-=reserve;else left+=reserve;
        }
        double available=right-left;
        if(available<16)return;
        var fs=Math.Min(s.FontSize,h*.69);
        bool show=s.ShowWord && !string.IsNullOrWhiteSpace(word);
        bool caption=s.Caption.Length>0 && (!show || available>146) && h>=18;
        // Keep the landscape open in the middle of the paper-cut panoramas.
        var wordRight=paperCut ? leftArt : s.Pattern=="Folio";
        if(caption)
        {
            double span=Tag(dc,s.Caption,wordRight?left:right,y,Math.Min(fs*.77,14),h,
                show?Math.Min(available*.4,228):available,wordRight?0:1,false,dpi);
            if(wordRight)left+=span+8;else right-=span+8;
        }
        if(!show || right-left<16)return;
        // Measure before clamping the center. A seam close to an edge must
        // not force a long selection into a tiny symmetric space.
        double? center=null;
        if(HasMontage && !caption)
        {
            double stripHeight=h+s.Padding;
            var strip=new Rect(f.Left,layout.Above?f.Top:native.Height,f.Width,stripHeight);
            var (top,bottom)=Seam(strip,false);
            center=top.X+(bottom.X-top.X)*(y-strip.Top)/stripHeight;
        }
        else if((s.Pattern=="Prism" || (s.Pattern=="Cosmos" && !caption)) && right-left>156)center=native.Width/2;
        double limit=Math.Min((right-left)*(center==null && native.Width>300?.7:1),370);
        bool alignRight=center==null && wordRight;
        Tag(dc,word,alignRight?right:left,y,fs,h,limit,alignRight?1:0,true,dpi,center,right);
    }

    private double Tag(DrawingContext dc,string value,double x,double y,double fs,double height,
        double limit,double anchor,bool word,double dpi,double? center=null,double right=0)
    {
        bool icon=word && limit>80 && height>=26 && !paperCut;
        double pad=height<20 ? 4 : s.Pattern is "Prism" or "Nova" or "Neon" or "Cosmos"?14:10;
        double extra=icon?20:0;
        pad=Math.Min(pad,Math.Max(3,(limit-extra-fs*2)*.5));
        double textWidth=limit-2*pad-extra;
        if(textWidth<9)return 0;
        fs=Math.Min(fs,textWidth);
        var ft=new FormattedText(value,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,type,
            fs,ink,dpi){MaxTextWidth=textWidth,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
        double w=Math.Min(limit,ft.Width+2*pad+extra);
        double h=Math.Min(height-2,Math.Max(ft.Height+3,word?height*.72:height*.62));
        double origin=center is double mid ? Math.Clamp(mid-w/2,x,Math.Max(x,right-w)) : x-anchor*w;
        var b=new Rect(origin,y-h/2,w,h);
        if(Skin.IsAtmosphere(s.Pattern))AtmosphereTag(dc,b,pad);
        switch(s.Pattern)
        {
            case "NightRail":
                var ticket=Geometry.Combine(CutCorners(b,2),new GeometryGroup{Children={
                    new EllipseGeometry(new Point(b.Left,y),3,3),
                    new EllipseGeometry(new Point(b.Right,y),3,3)}},GeometryCombineMode.Exclude,null);
                dc.DrawGeometry(Midnight,new Pen(TicketGold,1.1),ticket);
                if(pad>=9)
                {
                    var dots=new Pen(TicketGold,.75){DashStyle=DashStyles.Dash};
                    foreach(double vx in new[]{b.Left+6,b.Right-6})
                        dc.DrawLine(dots,new Point(vx,b.Top+1),new Point(vx,b.Bottom-1));
                }
                break;
            case "Promenade":
                dc.DrawRoundedRectangle(Pearl,new Pen(Leaves,1.1),b,h/2,h/2);
                break;
            case "Meadow":
                dc.DrawGeometry(Coffee,new Pen(Paper,1),CutCorners(b,4));
                break;
            case "Peaks":
                dc.DrawRoundedRectangle(Paper,new Pen(BlueInk,1),b,h/2,h/2);
                break;
            case "Nova":
                double inset=Math.Min(pad,7);
                var tab=Polygon(new(b.Left+inset,b.Top),b.TopRight,new(b.Right-inset,b.Bottom),b.BottomLeft);
                dc.DrawGeometry(NightInk,new Pen(accent,1.3),tab);
                break;
            case "Scale":
                dc.DrawRoundedRectangle(PearlGlass,new Pen(Jade,.95),b,h/2,h/2);
                if(word && icon)
                {
                    double px=b.Left+pad+6;
                    dc.DrawEllipse(Ice,new Pen(accent,1),new Point(px,y),6,6);
                    Star(dc,accent,px,y,4.6,0);
                    dc.DrawEllipse(Pearl,null,new Point(px+1.7,y-2.7),1.5,1.5);
                }
                break;
            case "Folio":
                var label=CutCorners(b,Math.Min(h/4,4));
                dc.DrawGeometry(RedLeather,new Pen(accent,.98),label);
                if(word && icon)Sun(dc,b.Left+pad+6,y,7.8,accent);
                break;
            case "Prism":
                double k=Math.Min(pad,Math.Min(9,h/3));
                var shape=Polygon(new Point(b.Left+k,b.Top),b.TopRight,new Point(b.Right-k,b.Bottom),b.BottomLeft);
                dc.DrawGeometry(VioletGlass,new Pen(word?Spectrum:accent,1),shape);
                if(word && icon)
                {
                    dc.PushTransform(new TranslateTransform(b.Left+pad+6,y));
                    dc.PushTransform(new ScaleTransform(.77,.77));
                    Paw(dc);
                    dc.Pop();dc.Pop();
                }
                break;
        }
        dc.PushClip(new RectangleGeometry(b));
        dc.DrawText(ft,new Point(b.X+pad+extra,y-ft.Height*.5));
        dc.Pop();
        return w;
    }
    private static Geometry CutCorners(Rect b,double k)=>Polygon(
        new(b.Left+k,b.Top),new(b.Right-k,b.Top),new(b.Right,b.Top+k),new(b.Right,b.Bottom-k),
        new(b.Right-k,b.Bottom),new(b.Left+k,b.Bottom),new(b.Left,b.Bottom-k),new(b.Left,b.Top+k));

    private static void CloudJewel(DrawingContext dc,bool above,double t)
    {
        double sign=above?-1:1;
        Stroke(dc,Brass,1,0,0,0,sign*26);
        dc.DrawEllipse(Pearl,new Pen(Brass,.9),new Point(0,sign*13),2.7,2.7);
        dc.DrawGeometry(Gradient("#EAFAFF","#998EE1",33),new Pen(Jade,.95),
            Polygon(new(0,sign*17),new(4,sign*23),new(0,sign*31),new(-4,sign*23)));
        dc.DrawGeometry(PearlGlass,new Pen(Jade,1),CloudCurl);
        dc.DrawGeometry(null,new Pen(Brass,1.2),Purl);
        Star(dc,Brass,7,-8,4+Math.Cos(t*1.9),0);
        Star(dc,Pearl,-3,9,3,0);
    }

    private static void Bookmark(DrawingContext dc,bool above)
    {
        dc.PushTransform(new ScaleTransform(1,above?-1:1));
        dc.DrawGeometry(Claret,new Pen(Gold,1),Pennant);
        Stroke(dc,Brass,.7,-7,-14,-7,18);
        Stroke(dc,Brass,.7,7,-14,7,18);
        dc.DrawEllipse(Seal,new Pen(Brass,1.3),new Point(),14.7,14.7);
        dc.DrawEllipse(null,new Pen(Gold,.7),new Point(),12.5,12.5);
        Sun(dc,0,0,11,Gold);
        dc.Pop();
    }
    private static void Paw(DrawingContext dc)
    {
        dc.DrawGeometry(Magenta,null,PawPad);
        for(int i=0;i<4;i++)
            dc.DrawEllipse(i<2?Magenta:Ice,null,new Point(-7.5+i*5,i is 0 or 3?-2:-6),2,2.7);
    }
    private static void Comet(DrawingContext dc,double t)
    {
        dc.DrawEllipse(Indigo,new Pen(Spectrum,1.45),new Point(),13,13);
        dc.PushTransform(new RotateTransform(-28));
        dc.DrawEllipse(null,new Pen(Iridescent,1.6),new Point(),20,5);
        dc.Pop();
        dc.DrawGeometry(Iridescent,new Pen(Pearl,.9),Gem);
        Star(dc,Pearl,0,0,5.8+Math.Cos(1.7*t),0);
        Star(dc,Magenta,-13,-10,3.8,0);
        Star(dc,Ice,9,12,3.4,0);
    }
}
