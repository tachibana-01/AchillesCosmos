using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

// The native candidate rectangle is the origin. Nothing is painted inside it.
internal readonly record struct Layout(Rect Frame, Rect Art, Rect ArtBounds, Rect Companion, Rect Extent, bool Above,double Ribbon);
internal sealed partial class Artwork
{
    private readonly Skin s;
    private readonly BitmapSource? sticker, companion, wallpaper;
    private readonly Brush background, accent, ink;
    private readonly bool illustrated, paperCut;
    private readonly Typeface type;
    public Skin Style => s;
    internal bool HasScene => paperCut && wallpaper!=null && s.SceneHorizon.HasValue;
    private readonly BitmapSource? mainScene;
    internal bool HasMontage => mainScene!=null;
    internal static bool IsCut(string pattern) => Skin.IsAtmosphere(pattern) || pattern is "Peaks" or "Meadow" or "Nova" or "NightRail" or "Promenade";
    private static bool IsIllustrated(string pattern) => IsCut(pattern) || pattern is "Scale" or "Folio" or "Prism";
    public static bool ShowsWord(Skin skin) => skin.ShowWord && skin.Ribbon >= (IsIllustrated(skin.Pattern) ? 18 : 12);
    public bool HasMotion => s.Speed>0 && (illustrated
        ? (s.Ribbon>=18 && s.Detail>0) || (s.Ribbon>=22 && s.Ornament && s.Pattern is "Scale" or "Prism")
        : (s.Detail>0 && s.Pattern!="None") || s.Ribbon>=12);

    public Artwork(Skin skin)
    {
        s = skin with {};
        illustrated=IsIllustrated(s.Pattern);
        paperCut=IsCut(s.Pattern);
        if(s.ArtOpacity>0)sticker=Thumbnail(SkinStore.Decode(s.Decoration));
        if(s.CompanionOpacity>0)companion=Thumbnail(SkinStore.Decode(s.CompanionImage));
        bool useStrip=paperCut && s.SceneHorizon.HasValue && s.Background.Length>0 && s.RibbonBackground.Length>0;
        wallpaper = SkinStore.Decode(useStrip?s.RibbonBackground:s.Background);
        if(useStrip && s.SplitScene)mainScene=SkinStore.Decode(s.Background);
        background = new LinearGradientBrush(ColorOf(s.StartColor),ColorOf(s.EndColor),12);
        accent = new SolidColorBrush(ColorOf(s.AccentColor));
        ink = new SolidColorBrush(ColorOf(s.TextColor));
        type = new Typeface(new FontFamily(s.FontFamily), FontStyles.Normal,
            s.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
    }

    public static Color ColorOf(string value) => (Color)ColorConverter.ConvertFromString(value);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource,BitmapSource> smallImages=new();
    internal static BitmapSource? Thumbnail(BitmapSource? src,int limit=420)
    {
        if(src==null || Math.Max(src.PixelWidth,src.PixelHeight)<=limit)return src;
        return smallImages.GetValue(src, source =>
        {
            double k=(double)limit/Math.Max(source.PixelWidth,source.PixelHeight);
            var pic=new TransformedBitmap(source,new ScaleTransform(k,k));
            pic.Freeze();
            return pic;
        });
    }

    public Layout Arrange(Size native, bool above, Rect? available = null, bool uncertain=false)
    {
        var p = s.Padding;
        double ribbon=s.Ribbon;
        if(available is Rect bounds)
        {
            double room=above ? -bounds.Top : bounds.Bottom-native.Height;
            // An unreported caret near the taskbar might be above or below the list.
            if(uncertain && room<96) ribbon=0;
            ribbon=Math.Clamp(room-p-3,0,ribbon);
        }
        if(illustrated && ribbon<18)ribbon=0;
        var f = new Rect(-p, -p-(above?ribbon:0), native.Width+p*2, native.Height+p*2+ribbon);
        var extent = f;
        extent.Inflate(7,8);
        var art = Rect.Empty;
        var artBounds = Rect.Empty;
        if (sticker!=null && s.ArtSize>0)
        {
            // Size describes the longest side. Anchor the rotated image to the native
            // row using its actual footprint, even for a tall portrait or a landscape.
            double scale=s.ArtSize/Math.Max(sticker.PixelWidth,sticker.PixelHeight);
            double w=sticker.PixelWidth*scale,h=sticker.PixelHeight*scale;
            double radians = s.Rotation * Math.PI/180;
            double cos=Math.Abs(Math.Cos(radians)),sin=Math.Abs(Math.Sin(radians));
            double halfX=(w*cos+h*sin)*.5,halfY=(w*sin+h*cos)*.5;
            double rx=halfX+4,ry=halfY+4;
            double offset=illustrated ? halfX+1 : halfX*.94;
            double cx = (s.Side=="Right" ? native.Width+offset : -offset) + s.ArtX;
            double cy = native.Height/2 + (above?-1:1)*ribbon*.38 + s.ArtY;
            bool fits=true;
            if (available is Rect space)
            {
                // Keep intentional overlap in the editor. At a screen edge, avoid
                // introducing a new overlap just to fit an offset portrait on screen.
                double requestedX=cx;
                bool clearsVertically=cy+halfY<=0 || cy-halfY>=native.Height;
                bool fullSize=space.Width>=2*rx && space.Height>=2*ry;
                if(fullSize)
                {
                    cx=Math.Clamp(cx,space.Left+rx,Math.Max(space.Left+rx,space.Right-rx));
                    cy=Math.Clamp(cy,space.Top+ry,Math.Max(space.Top+ry,space.Bottom-ry));
                }
                if(!fullSize || ((cx!=requestedX || clearsVertically) && cx+halfX>4 && cx-halfX<native.Width-4 &&
                    cy+halfY>0 && cy-halfY<native.Height))
                {
                    var vertical=above?-space.Top:space.Bottom-native.Height;
                    if(fullSize && -space.Left>=rx+offset)cx=-offset;
                    else if(fullSize && space.Right-native.Width>=rx+offset)cx=native.Width+offset;
                    else if(fullSize && vertical>=2*ry)cy=above?-ry:native.Height+ry;
                    else
                    {
                        // A wide list close to the taskbar can leave no full-size slot.
                        // Use the wider margin, or omit the portrait if even half size
                        // would be cut through by the composition or the native list.
                        double left=-space.Left,right=space.Right-native.Width;
                        double k=Math.Min(1,Math.Min((Math.Max(left,right)-5)/(2*halfX),(space.Height-8)/(2*halfY)));
                        fits=k>=.5;
                        if(fits)
                        {
                            w*=k; h*=k; halfX*=k; halfY*=k;
                            rx=halfX+4; ry=halfY+4;
                            cx=left>right ? -halfX-1 : native.Width+halfX+1;
                            cy=Math.Clamp(cy,space.Top+ry,Math.Max(space.Top+ry,space.Bottom-ry));
                        }
                    }
                }
            }
            if(fits)
            {
                art = new Rect(cx-w/2,cy-h/2,w,h);
                artBounds=new Rect(cx-halfX,cy-halfY,2*halfX,2*halfY);
                extent.Union(new Rect(cx-rx,cy-ry,2*rx,2*ry));
            }
            // Continue the ribbon under an attached sticker, keeping the face clear.
            if(fits && s.ArtX==0 && s.ArtY==0 && (cx > native.Width || cx < 0))
            {
                double wing=illustrated ? Math.Min(halfX*.72,44) : Math.Min(halfX*.4,22);
                // Wide objects leave transparent space above the lenses or hood.
                // Tuck only a short section of the border underneath them.
                if(s.Pattern is "Terminal" or "Neon" && halfX>halfY*1.35)
                    wing=Math.Min(wing,12);
                f=new Rect(cx<0?f.X-wing:f.X,f.Y,f.Width+wing,f.Height);
                var padded=f;
                padded.Inflate(7,8);
                extent.Union(padded);
            }
        }
        // The second portrait is optional. A monitor edge may have forced the main
        // one across the row. Never stack portraits or shrink the native list.
        var other=Rect.Empty;
        if(companion!=null && s.CompanionSize>0)
        {
            double k=s.CompanionSize/Math.Max(companion.PixelWidth,companion.PixelHeight);
            double w=companion.PixelWidth*k,h=companion.PixelHeight*k;
            bool onLeft=s.Side=="Right";
            bool moved=s.CompanionX!=0 || s.CompanionY!=0;
            double top=(native.Height-h)/2+(above?-1:1)*ribbon*.38+s.CompanionY;
            var target=new Rect((onLeft?-1-w:native.Width+1)+s.CompanionX,top,w,h);
            var row=new Rect(new Point(0,0),native);
            bool protectRow=!target.IntersectsWith(row);
            if(available is Rect room)
            {
                if(room.Height>=h+8)target.Y=Math.Clamp(target.Y,room.Top+4,Math.Max(room.Top+4,room.Bottom-h-4));
                if(moved && room.Width>=w+8)
                {
                    protectRow|=target.Left<room.Left+4 || target.Right>room.Right-4;
                    target.X=Math.Clamp(target.X,room.Left+4,Math.Max(room.Left+4,room.Right-w-4));
                }
            }
            // Stop a drag just short of the primary, but let it go above or
            // below. With no manual offset retain the original edge fallback.
            if(moved && !artBounds.IsEmpty)
            {
                var avoid=artBounds;
                avoid.Inflate(4,4);
                if(target.IntersectsWith(avoid))
                    target.X=target.Left+w/2<artBounds.Left+artBounds.Width/2
                        ? artBounds.Left-w-5 : artBounds.Right+5;
            }
            if(protectRow && target.IntersectsWith(row))
                target.Y=above?-h-4:native.Height+4;
            var safe=target;
            safe.Inflate(4,4);
            if((available==null || available.Value.Contains(safe)) && !safe.IntersectsWith(artBounds))
            {
                other=target;
                if(!moved)
                {
                    double wing=Math.Min(w*.32,38);
                    if(onLeft)f.Union(new Point(-p-wing,f.Top));
                    else f.Union(new Point(native.Width+p+wing,f.Top));
                }
                extent.Union(safe);
            }
        }
        if(illustrated && s.Ornament && ribbon>=22)
        {
            var ornament=f;
            ornament.Inflate(14,13);
            extent.Union(ornament);
        }
        return new(f,art,artBounds,other,extent,above,ribbon);
    }

    public void Draw(DrawingContext dc, Layout layout, Size native, Rect focus, string word,
        double phase, double pixelScale)
    {
        if(!HasMotion)phase=0;
        var f = layout.Frame;
        var inner = new Rect(new Point(0,0),native);
        var cutout = new RectangleGeometry(inner);
        var clip = new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(layout.Extent),cutout);
        dc.PushClip(clip);
        dc.PushOpacity(s.Opacity);
        double radius = Math.Min(s.Radius,f.Height/2);
        for (int i=1;i<=5;i++)
        {
            var r=f;
            r.Inflate(i,i);
            r.Offset(0,2);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(13-2*i),14,17,34)),null,r,radius+i,radius+i);
        }
        dc.DrawRoundedRectangle(background,null,f,radius,radius);
        dc.PushClip(new RectangleGeometry(f,radius,radius));
        if(illustrated) Scene(dc,layout,native,phase);
        else if (wallpaper!=null && s.BackgroundOpacity>0)
        {
            dc.PushOpacity(s.BackgroundOpacity);
            dc.DrawRectangle(new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill},null,f);
            dc.Pop();
        }
        if(!illustrated) Texture(dc,f,phase);
        dc.Pop();
        dc.PushOpacity(.68);
        dc.DrawRoundedRectangle(null,new Pen(accent,1.1),f,radius,radius);
        dc.Pop();
        if(s.Pattern=="Promenade" && s.Detail>0)
        {
            dc.PushOpacity(s.Detail);
            var innerLine=f;
            innerLine.Inflate(-1.6,-1.6);
            dc.DrawRoundedRectangle(null,new Pen(SeaGlass,1),innerLine,Math.Max(0,radius-1.6),Math.Max(0,radius-1.6));
            dc.Pop();
        }
        if (s.Marker && !focus.IsEmpty)
        {
            double x = focus.X + focus.Width/2;
            double y = layout.Above ? -1.7 : native.Height+1.7;
            var w = Math.Max(3,Math.Min(focus.Width-4,60));
            if(paperCut)
                dc.DrawRoundedRectangle(Skin.IsAtmosphere(s.Pattern)?Graphite:s.Pattern=="Peaks"?Paper:Coffee,null,new Rect(x-w/2-1,y-2.5,w+2,5),2,2);
            dc.DrawRoundedRectangle(accent,null,new Rect(x-w/2,y-1.5,w,3),1.5,1.5);
            if(s.Pattern=="NightRail" && layout.Ribbon>=18)
            {
                // Place a station at each selection without extending into the native list.
                dc.DrawEllipse(TicketGold,new Pen(Midnight,1),new Point(x,layout.Above?-4:native.Height+4),3.3,3.3);
                dc.DrawEllipse(Midnight,null,new Point(x,layout.Above?-4:native.Height+4),1.35,1.35);
            }
        }
        if(illustrated) Lettering(dc,layout,native,word,phase,pixelScale);
        else if (layout.Ribbon>=12)
        {
            var y = layout.Above ? f.Y+s.Padding*.65+layout.Ribbon*.5 : f.Bottom-s.Padding*.65-layout.Ribbon*.5;
            var (l,r)=LabelSpan(layout,native.Width,y,layout.Ribbon);
            if (r-l>=16)
            {
                double fs = Math.Min(s.FontSize,layout.Ribbon*.76);
                bool show = s.ShowWord && !string.IsNullOrWhiteSpace(word);
                if ((show || s.Caption.Length>0) && r-l>=60)
                {
                    Star(dc,accent,l+4,y,5,phase*.12);
                    l+=18;
                }
                if (show)
                    l+=Label(dc, word, l,y, fs, s.Caption.Length==0 || r-l<70 ? r-l : (r-l)*.54,ink,pixelScale,false)+12;
                if (s.Caption.Length>0 && r-l>12)
                    r-=Label(dc,s.Caption,r,y,show ? Math.Max(9,fs*.72) : fs,r-l,show ? accent : ink,pixelScale,true)+12;
                if(r>l+12)
                {
                    dc.PushOpacity(.4);
                    dc.DrawLine(new Pen(accent,.7),new Point(l,y),new Point(r,y));
                    dc.Pop();
                    Star(dc,accent,l+(r-l)*(.5+.39*Math.Sin(phase*.56)),y,3.8,0);
                }
            }
        }
        if(companion!=null && !layout.Companion.IsEmpty)
        {
            var other=layout.Companion;
            if(s.CompanionOpacity<1)dc.PushOpacity(s.CompanionOpacity);
            bool flipX=s.CompanionFlip ^ s.CompanionInverted;
            bool flipY=s.CompanionInverted;
            if(flipX || flipY)
                dc.PushTransform(new ScaleTransform(flipX?-1:1,flipY?-1:1,other.X+other.Width/2,other.Y+other.Height/2));
            dc.DrawImage(companion,other);
            if(flipX || flipY)dc.Pop();
            if(s.CompanionOpacity<1)dc.Pop();
        }
        if (sticker!=null && !layout.Art.IsEmpty)
        {
            var a=layout.Art;
            if(s.ArtOpacity<1)dc.PushOpacity(s.ArtOpacity);
            dc.PushTransform(new TranslateTransform(a.X+a.Width/2, a.Y+a.Height/2));
            dc.PushTransform(new RotateTransform(s.Rotation));
            var relocated=s.Side=="Right" ? s.ArtX>=-native.Width && layout.ArtBounds.Right<5
                : s.ArtX<=native.Width && layout.ArtBounds.Left>native.Width-5;
            bool mirror=s.Flip ^ relocated;
            if(mirror)dc.PushTransform(new ScaleTransform(-1,1));
            dc.DrawImage(sticker,new Rect(-a.Width/2,-a.Height/2,a.Width,a.Height));
            if(mirror)dc.Pop();
            dc.Pop();
            dc.Pop();
            if(s.ArtOpacity<1)dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }

    private double Label(DrawingContext dc,string text,double x,double y,double fs,double max,Brush brush,double dpi,bool right)
    {
        var ft=new FormattedText(text,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,type,Math.Min(fs,max),brush,dpi)
            { MaxTextWidth=Math.Max(1,max),MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis };
        dc.PushClip(new RectangleGeometry(new Rect(right?x-max:x,y-ft.Height/2,max,ft.Height)));
        dc.DrawText(ft,new Point(right?x-ft.Width:x,y-ft.Height/2));
        dc.Pop();
        return Math.Min(ft.Width,max);
    }

    private void Texture(DrawingContext dc,Rect f,double phase)
    {
        if (s.Pattern=="None") return;
        dc.PushOpacity(s.Detail*(s.Pattern=="Stars"?.65:.26));
        if (s.Pattern=="Stars")
        {
            var random=new Random(37);
            for(int i=0; i<f.Width*f.Height/260; i++)
            {
                double x=f.Left+random.NextDouble()*f.Width,y=f.Top+random.NextDouble()*f.Height;
                double pulse=.75+.25*Math.Sin(i+phase*2);
                if(i%7==0) Star(dc,accent,x,y,3.4*pulse,0);
                else dc.DrawEllipse(i%2==0?accent:ink,null,new Point(x,y),pulse,pulse);
            }
        }
        else if(s.Pattern=="Waves")
        {
            for(int i=0;i<6;i++)
            {
                var g=new StreamGeometry();
                using(var c=g.Open())
                {
                    for(int x=0;x<=f.Width+4;x+=4)
                    {
                        var p=new Point(f.Left+x,f.Bottom-i*5-8+6*Math.Sin(x/32d+phase*.6+i*.28));
                        if (x==0) c.BeginFigure(p,false,false); else c.LineTo(p,true,true);
                    }
                }
                dc.DrawGeometry(null,new Pen(accent,1.1),g);
            }
        }
        else
        {
            var line = new Pen(accent,.8);
            for(double x=f.Left-24+(phase*5)%16; x<f.Right; x+=16)
                dc.DrawLine(line,new Point(x,f.Top),new Point(x,f.Bottom));
            for(double y=f.Top;y<f.Bottom;y+=16)
                dc.DrawLine(line,new Point(f.Left,y),new Point(f.Right,y));
        }
        dc.Pop();
    }

    internal static void Star(DrawingContext dc,Brush brush,double x,double y,double radius,double rotation)
    {
        var g=new StreamGeometry();
        using(var c=g.Open())
        for(int i=0;i<8;i++)
        {
            double theta=i*Math.PI/4+rotation;
            double distance=(i%2==0?1:.3)*radius;
            var p=new Point(x+Math.Cos(theta)*distance,y+Math.Sin(theta)*distance);
            if (i==0)c.BeginFigure(p,true,true); else c.LineTo(p,false,false);
        }
        dc.DrawGeometry(brush,null,g);
    }
}
