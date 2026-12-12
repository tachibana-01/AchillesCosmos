using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

// Use the same frozen brushes as Artwork.Tag, including the translucent labels.
internal sealed partial class Artwork
{
    internal static Color? WordPlate(string pattern)
    {
        Brush? fill=pattern switch
        {
            "Terminal"=>TerminalBlack, "Neon"=>NeonBlack, "Cosmos"=>CosmosBlack,
            "NightRail"=>Midnight, "Promenade"=>Pearl, "Meadow"=>Coffee,
            "Peaks"=>Paper, "Nova"=>NightInk, "Scale"=>PearlGlass,
            "Folio"=>RedLeather, "Prism"=>VioletGlass, _=>null
        };
        return (fill as SolidColorBrush)?.Color;
    }
}

internal static class Palette
{
    private static double Luminance(Color c)
    {
        static double Linear(double x)=>x<=.04045 ? x/12.92 : Math.Pow((x+.055)/1.055,2.4);
        return .2126*Linear(c.R/255d)+.7152*Linear(c.G/255d)+.0722*Linear(c.B/255d);
    }

    private static Color Mix(Color a,Color b,double t)
    {
        byte Channel(byte x,byte y)=>(byte)Math.Round(x+(y-x)*t);
        return Color.FromRgb(Channel(a.R,b.R),Channel(a.G,b.G),Channel(a.B,b.B));
    }

    // Approximate the least contrast over the gradient. Details and moving
    // highlights vary with the row width and can't be predicted in the editor.
    private static (double Low,double High) Ground(Skin s,Color? plate)
    {
        if(plate is {A:255} solid)
        {
            double y=Luminance(solid);
            return (y,y);
        }
        var start=Artwork.ColorOf(s.StartColor);
        var end=Artwork.ColorOf(s.EndColor);
        double low=1,high=0;
        for(int i=0;i<=8;i++)
        {
            var color=Mix(start,end,i/8d);
            if(plate is Color glass) color=Mix(color,glass,glass.A/255d);
            double y=Luminance(color);
            low=Math.Min(y,low);
            high=Math.Max(y,high);
        }
        return (low,high);
    }

    public static double? Contrast(Skin s)
    {
        var plate=Artwork.WordPlate(s.Pattern);
        if(s.Opacity<1 || (plate?.A!=255 && s.Background.Length>0 && s.BackgroundOpacity>0))return null;
        var (low,high)=Ground(s,plate);
        double ink=Luminance(Artwork.ColorOf(s.TextColor));
        double bg=Math.Clamp(ink,low,high);
        return (Math.Max(ink,bg)+.05)/(Math.Min(ink,bg)+.05);
    }

    public static string ReadableInk(Skin s)
    {
        var (low,high)=Ground(s,Artwork.WordPlate(s.Pattern));
        double black=(low+.05)/.05,white=1.05/(high+.05);
        if(black>=white)return black>=7 ? "#141729" : "#000000";
        return white>=7 ? "#FFFAF1" : "#FFFFFF";
    }

    public static void FromImage(Skin s)
    {
        foreach(var encoded in new[]{s.Decoration,s.Background,s.CompanionImage})
        {
            if(SkinStore.Decode(encoded) is not BitmapSource image || !Sample(image,out var tone,out var highlight))
                continue;
            var plate=Artwork.WordPlate(s.Pattern);
            bool light=Luminance(plate??tone)>.36;
            var anchor=light ? Color.FromRgb(255,249,239) : Color.FromRgb(13,16,38);
            var ink=light ? Color.FromRgb(26,28,59) : Color.FromRgb(255,239,201);
            s.StartColor=Hex(Mix(tone,anchor,.82));
            s.EndColor=Hex(Mix(tone,anchor,.52));
            double y=Luminance(highlight);
            s.AccentColor=Hex(Mix(highlight,ink,.15+.45*(light ? y : 1-y)));
            s.TextColor=ReadableInk(s);
            return;
        }
    }

    private static string Hex(Color c)=>$"#{c.R:X2}{c.G:X2}{c.B:X2}";

    // Group nearby hues so shaded clothing counts as one color. Give neutrals
    // their own bin and favor a contrasting hue for the trim.
    private static bool Sample(BitmapSource image,out Color tone,out Color highlight)
    {
        var bins=new (long Weight,long R,long G,long B)[25];
        int width=image.PixelWidth,height=image.PixelHeight;
        int dx=(width+127)/128,dy=(height+127)/128;
        var row=new byte[4*width];
        // SkinStore supplies Pbgra32. The channels are already alpha weighted.
        for(int y=dy/2;y<height;y+=dy)
        {
            image.CopyPixels(new Int32Rect(0,y,width,1),row,row.Length,0);
            for(int x=dx/2;x<width;x+=dx)
            {
                int i=4*x,a=row[i+3];
                if(a==0)continue;
                byte r=row[i+2],g=row[i+1],b=row[i];
                int span=Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b));
                int bin=span<a*.09 ? 24 : (int)Math.Round(System.Drawing.Color.FromArgb(r,g,b).GetHue()/15)%24;
                ref var sample=ref bins[bin];
                sample.Weight+=a;
                sample.R+=r;
                sample.G+=g;
                sample.B+=b;
            }
        }
        Color Pick(int primary,out int chosen)
        {
            double best=0;
            chosen=-1;
            Color result=default;
            for(int i=0;i<bins.Length;i++)
            {
                var bin=bins[i];
                if(bin.Weight==0)continue;
                byte Channel(long sum)=>(byte)Math.Min(255,255*sum/bin.Weight);
                var c=Color.FromRgb(Channel(bin.R),Channel(bin.G),Channel(bin.B));
                int chroma=Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B));
                double score=Math.Sqrt(bin.Weight)*(chroma+30);
                if(primary is >=0 and <24 && i<24)
                {
                    int distance=Math.Abs(primary-i);
                    score*=1+.35*Math.Min(distance,24-distance);
                }
                if(score>best){best=score;chosen=i;result=c;}
            }
            return result;
        }
        tone=Pick(-1,out int primary);
        highlight=Pick(primary,out _);
        return primary>=0;
    }
}
