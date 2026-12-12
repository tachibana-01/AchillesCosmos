using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

internal static partial class Originals
{
    private const int TermWidth=1200,TermHeight=720;
    private const string TermKana="ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿﾀﾁﾂﾃﾄﾅﾆﾇﾈﾉﾊﾋﾌﾍﾎﾏﾐﾑﾒﾓﾔﾕﾖﾗﾘﾙﾚﾛﾜﾝ";
    private const string TermDigits="01345678920101014293678015";
    private const string TermSymbols="+:*=/<>";

    // Resolve each character separately. A Windows installation without the
    // Japanese supplemental fonts can also use full-width CJK glyphs.
    private static List<Geometry> TermOutlines()
    {
        var fonts=new List<GlyphTypeface>();
        foreach(string name in new[]{"MS Gothic","Yu Gothic UI","Meiryo","Microsoft YaHei UI","SimSun","Malgun Gothic","Consolas","Segoe UI"})
        {
            var type=new Typeface(new FontFamily(name),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
            if(type.TryGetGlyphTypeface(out var face))fonts.Add(face);
        }
        var glyphs=new List<Geometry>();
        var known=new Dictionary<char,Geometry>();
        foreach(char ch in TermKana+TermDigits+TermSymbols)
        {
            if(known.TryGetValue(ch,out var prior)){glyphs.Add(prior);continue;}
            Geometry? shape=null;
            foreach(char value in ch.ToString()+ch.ToString().Normalize(NormalizationForm.FormKC))
            {
                foreach(var font in fonts)
                {
                    if(!font.CharacterToGlyphMap.TryGetValue(value,out var index) || index==0)continue;
                    var outline=font.GetGlyphOutline(index,100,100);
                    if(outline.Bounds.Width<1 || outline.Bounds.Height<1)continue;
                    shape=outline;
                    break;
                }
                if(shape!=null)break;
            }
            if(shape!=null){known[ch]=shape;glyphs.Add(shape);}
        }
        return glyphs;
    }

    // One WPF rasterization per depth, then a few thousand cheap alpha stamps.
    // Each character has its own cell. Mirroring never reverses an actual text run.
    private sealed class TermSheet
    {
        private readonly int width,height,count;
        private readonly byte[] ink;
        public TermSheet(List<Geometry> glyphs,int width,int height)
        {
            this.width=width;
            this.height=height;
            count=glyphs.Count;
            var page=new DrawingVisual();
            var weight=new Pen(Brushes.White,.74){LineJoin=PenLineJoin.Round};
            using(var draw=page.RenderOpen())
            for(int i=0;i<count;i++)
            {
                var shape=glyphs[i];
                var box=shape.Bounds;
                double sx=Math.Min((width-1)/box.Width,width/32d);
                double sy=Math.Min((height-1)/box.Height,height/62d);
                var origin=new Point((i+.5)*width+sx*(box.X+box.Width*.5),height*.5-sy*(box.Y+box.Height*.5));
                draw.PushTransform(new MatrixTransform(-sx,0,0,sy,origin.X,origin.Y));
                draw.DrawGeometry(Brushes.White,weight,shape);
                draw.Pop();
            }
            int stride=count*width;
            var bitmap=new RenderTargetBitmap(stride,height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(page);
            var pixels=new int[stride*height];
            bitmap.CopyPixels(pixels,stride*4,0);
            ink=new byte[pixels.Length];
            for(int i=0;i<ink.Length;i++)ink[i]=(byte)(pixels[i]>>>24);
        }

        public void Stamp(float[] plane,Random random,int x,int center,double light)
        {
            int glyph=random.Next(count);
            float energy=(float)(light/255);
            x-=width/2;
            int y=center-height/2;
            for(int j=Math.Max(0,-y);j<height && y+j<TermHeight;j++)
            {
                int row=(y+j)*TermWidth+x;
                int source=(j*count+glyph)*width;
                for(int i=Math.Max(0,-x);i<width && x+i<TermWidth;i++)
                    plane[row+i]+=ink[source+i]*energy;
            }
        }
    }

    private static readonly Lazy<TermSheet[]> TermType=new(()=>
    {
        var glyphs=TermOutlines();
        return [new(glyphs,5,8),new(glyphs,8,13),new(glyphs,11,17),new(glyphs,14,21),new(glyphs,23,34)];
    });

    private static void TermFall(float[] plane,Random r,int planeIndex,int x,int head,int pitch,int count,double energy)
    {
        var glyphs=TermType.Value[planeIndex];
        double flare=r.NextDouble()<.47 ? 7.8 : 3.7;
        double decay=.76+.91*r.NextDouble();
        // Irregular islands of brighter phosphor linger behind the leading glyph.
        double pulse=1;
        for(int i=0;i<count;i++)
        {
            int y=head-pitch*i;
            if(y<-pitch)break;
            if(i>1 && r.Next(5)==0)pulse=.2+1.03*r.NextDouble();
            if(i>2 && r.Next(14)==0)continue;
            double envelope=Math.Pow(1-i/(double)count,decay);
            double brightness=i==0?flare:i==1?1.42:pulse*(.40+r.NextDouble()*.86);
            if(i>3 && r.Next(33)==0)brightness*=2.4;
            if(y<TermHeight+pitch)glyphs.Stamp(plane,r,x,y,energy*envelope*brightness);
        }
    }

    // Keep focal strands separate. Darker, finer columns may pass behind them.
    private static readonly (int X,int Head,int Count,double Power)[] TermFront=[
        (74,422,18,1.16),(145,223,14,1.42),(222,559,19,.68),(298,343,13,1.38),
        (363,658,27,.51),(451,267,16,.87),(536,507,14,1.2),(619,332,27,1.44),
        (698,748,20,.8),(760,200,19,.73),(823,394,18,1.2),(924,572,29,.74),
        (997,292,23,1.38),(1053,627,12,1.2),(1132,472,23,.87)
    ];

    private static void TermDepth(float[] plane,Random r,int layer,int spacing,int pitch,double power)
    {
        for(int x=spacing/2;x<TermWidth;x+=spacing)
        {
            // Bands recede into dark gaps instead of filling a uniform grid.
            double field=.50+.22*Math.Cos(x*.026-2)+.17*Math.Sin(x*.066+layer)+.11*Math.Sin(x*.011);
            if(r.NextDouble()>.37+.58*field)continue;
            int y=r.Next(-120,220);
            double exposure=power*(.16+.91*field)*(.45+r.NextDouble());
            if(layer>0)
                foreach(var front in TermFront)
                    if(Math.Abs(x-front.X)<16)exposure*=layer==2?.12:.66;
            while(y<TermHeight+pitch*18)
            {
                int n=r.Next(9,34);
                TermFall(plane,r,layer,x,y,pitch,n,exposure*(.45+r.NextDouble()));
                y+=pitch*(n+r.Next(4,19));
            }
        }
    }

    // A separable box filter repeated twice approximates an out-of-focus lens.
    // Radiance is accumulated before the highlight rolloff, so overlapping
    // strokes and the brightest heads bloom into one another.
    private static void TermBlur(float[] data,float[] scratch,int w,int h,int radius)
    {
        float factor=1f/(radius*2+1);
        for(int y=0;y<h;y++)
        {
            int row=y*w;
            double sum=0;
            for(int x=-radius;x<w;x++)
            {
                if(x+radius<w)sum+=data[row+x+radius];
                if(x>radius)sum-=data[row+x-radius-1];
                if(x>=0)scratch[row+x]=(float)sum*factor;
            }
        }
        for(int x=0;x<w;x++)
        {
            double sum=0;
            for(int y=-radius;y<h;y++)
            {
                if(y+radius<h)sum+=scratch[(y+radius)*w+x];
                if(y>radius)sum-=scratch[(y-radius-1)*w+x];
                if(y>=0)data[y*w+x]=(float)sum*factor;
            }
        }
    }

    private static int[] TermExposure(float[] sharp,float[] soft,float[] scratch,float[] halo)
    {
        const int w=TermWidth,h=TermHeight;
        for(int i=0;i<sharp.Length;i++)halo[i]=sharp[i]+soft[i];
        TermBlur(halo,scratch,w,h,2);
        TermBlur(halo,scratch,w,h,2);
        const int sw=w/4,sh=h/4;
        var glow=new float[sw*sh];
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)glow[(y/4)*sw+x/4]+=halo[y*w+x]/16;
        TermBlur(glow,scratch,sw,sh,3);
        TermBlur(glow,scratch,sw,sh,3);

        var film=new int[4096];
        for(int i=0;i<film.Length;i++)
        {
            double value=i/512d;
            int red=(int)(255*(1-Math.Exp(-.125*value*value)));
            int green=(int)(255*(1-Math.Exp(-1.63*value)));
            int blue=(int)(255*(1-Math.Exp(-.50*value-.05*value*value)));
            film[i]=(red<<16)|(green<<8)|blue;
        }
        var pixels=new int[w*h];
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int i=y*w+x,near=(y/4)*sw+x/4;
            int dx=x/4+1<sw?1:0,dy=y/4+1<sh?sw:0;
            float u=(x%4)*.25f,v=(y%4)*.25f;
            float far=(glow[near]*(1-u)+glow[near+dx]*u)*(1-v)+
                (glow[near+dy]*(1-u)+glow[near+dy+dx]*u)*v;
            // A vertical flare ties successive characters together while the
            // in-focus strokes remain sharp. The last pixels fade to true black.
            float trail=y>=6 && y<h-6 ? halo[i-6*w]+halo[i+6*w] : 0;
            float value=sharp[i]+soft[i]+halo[i]*.51f+trail*.135f+far*.61f;
            float edge=Math.Min(1,Math.Min(x,w-x-1)/52f)*Math.Min(1,Math.Min(y,h-y-1)/28f);
            pixels[i]=film[Math.Clamp((int)(value*512*edge),0,film.Length-1)];
        }
        return pixels;
    }

    private static void MatrixScreen(Canvas c)
    {
        const int w=TermWidth,h=TermHeight;
        var random=new Random(320017);
        var sharp=new float[w*h];
        var soft=new float[w*h];
        var scratch=new float[w*h];
        TermDepth(soft,random,0,8,10,.28);
        TermDepth(soft,random,1,13,16,.52);
        TermBlur(soft,scratch,w,h,1);
        TermDepth(sharp,random,2,17,20,.9);
        foreach(var (x,y,n,power) in TermFront)
            TermFall(sharp,random,3,x,y,25,n,power);
        var foreground=new float[w*h];
        foreach(var (x,y,n) in new[]{(28,198,9),(184,695,10),(422,764,14),(711,173,7),(883,618,13),(1163,336,14)})
            TermFall(foreground,random,4,x,y,40,n,.38);
        TermBlur(foreground,scratch,w,h,3);
        TermBlur(foreground,scratch,w,h,2);
        for(int i=0;i<soft.Length;i++)soft[i]+=foreground[i];
        var frame=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,TermExposure(sharp,soft,scratch,foreground),w*4);
        frame.Freeze();
        c.Context.DrawImage(frame,new Rect(0,0,w,h));
    }
}
