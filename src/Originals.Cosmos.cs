using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static System.MathF;

namespace AchillesCosmos;

internal static partial class Originals
{
    // A small periodic lattice shared by the dust, cloud belts and moons.
    private static readonly float[] AstroGrain=AstroLattice();
    private static float[] AstroLattice()
    {
        var r=new Random(13771);
        var table=new float[256*256];
        for(int i=0;i<table.Length;i++)table[i]=2*r.NextSingle()-1;
        return table;
    }

    // Gallery construction runs once, so optimize the inner loops on first use.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float AstroNoise(float x,float y)
    {
        int i=(int)Floor(x),j=(int)Floor(y);
        x-=i;y-=j;
        x*=x*(3-2*x);y*=y*(3-2*y);
        int u=i&255,v=(i+1)&255,a=(j&255)<<8,b=((j+1)&255)<<8;
        return (AstroGrain[a+u]*(1-x)+AstroGrain[a+v]*x)*(1-y)
              +(AstroGrain[b+u]*(1-x)+AstroGrain[b+v]*x)*y;
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static float AstroCloud(float x,float y)
    {
        float sum=0,gain=1;
        for(int i=0;i<6;i++)
        {
            sum+=AstroNoise(x,y)*gain;
            (x,y)=(1.71f*x+1.18f*y+6.3f,1.71f*y-1.18f*x);
            gain*=.62f;
        }
        return sum;
    }

    private static float AstroSat(float v)=>Math.Clamp(v,0,1);
    private static float AstroBell(float v)=>Exp(-v*v);
    private static void AstroPaint(Canvas c,int width,int height,Vector3[] light,byte[]? alpha=null)
    {
        static byte Channel(float v)=>(byte)(v<172?Max(0,v):255-83*Exp((172-v)/83));
        var pixels=new byte[light.Length*4];
        for(int i=0;i<light.Length;i++)
        {
            var p=light[i];
            byte r=Channel(p.X),g=Channel(p.Y),b=Channel(p.Z);
            pixels[i*4]=b;pixels[i*4+1]=g;pixels[i*4+2]=r;
            pixels[i*4+3]=alpha==null?(byte)255:Math.Max(alpha[i],Math.Max(b,Math.Max(g,r)));
        }
        var image=BitmapSource.Create(width,height,96,96,PixelFormats.Pbgra32,null,pixels,width*4);
        image.Freeze();
        c.Context.DrawImage(image,new Rect(0,0,width,height));
    }

    private static void DeepField(Canvas c)
    {
        const int width=1200,height=720;
        var light=new Vector3[width*height];
        Parallel.For(0,height,y=>
        {
            for(int x=0;x<width;x++)
            {
                float dx=x-596,dy=y-280;
                float u=.912f*dx-.41f*dy,v=.41f*dx+.912f*dy;
                // An inclined spiral, with the turbulent layers sharing the
                // same large-scale warp but different dust and emission fronts.
                float p=AstroCloud(u*.006f,v*.009f),q=AstroCloud(v*.007f+31,u*.006f);
                float a=u+39*p,b=(v+26*q)*2.35f;
                float r=Sqrt(a*a+b*b);
                float phase=Atan2(b,a)+2.42f*Log(1+r/107)+p*.13f;
                float dust=AstroCloud(a*.026f,b*.016f);
                float wisps=AstroCloud(a*.062f+27,b*.054f);
                float arm=Cos(phase*2+.33f*dust+.4f);
                float second=Cos(phase*4+.5f*dust-.95f);
                float structure=AstroSat(.47f+.39f*arm+.19f*second+.15f*dust+.08f*wisps);
                float opacity=AstroSat(.22f+.55f*Sin(phase*2+.56f*dust+.21f*wisps)+.29f*dust);
                float filaments=Exp(.42f*dust+.25f*wisps);
                float fall=Exp(-r*.00187f);
                float gas=(.07f+structure*structure)*fall*filaments;
                float hue=AstroSat(.52f+.55f*q+.33f*p+.12f*wisps);
                var cold=Vector3.Lerp(new(33,109,222),new(159,67,181),hue);
                var color=new Vector3(4,6,20)+new Vector3(12,13,49)*AstroBell(v/370)
                    +new Vector3(31,21,60)*fall*Exp(.34f*p);
                color+=cold*gas*1.42f;
                color+=new Vector3(239,134,24)*fall*structure*AstroSat(dust+.78f*p+.17f);
                float core=Sqrt(u*u+v*v*2.55f);
                color+=new Vector3(252,143,29)*Exp(-core/137);
                color*=1-opacity*.88f*AstroSat(core/135);
                color+=new Vector3(202,145,83)*Exp(-core/51);
                color+=new Vector3(375,327,222)*AstroBell(core/27);
                color+=new Vector3(154,102,50)*AstroBell(v/2.5f)*AstroBell(u/126);
                light[y*width+x]=color;
            }
        });
        var rng=new Random(84005);
        Vector3 Tint()=>rng.Next(5) switch
        {
            0=>new(1,.65f,.32f),1=>new(.58f,.77f,1),2=>new(1,.84f,.62f),_=>new(.86f,.91f,1)
        };
        // Resolved stars collect along the same logarithmic arms.
        for(int i=0;i<66000;i++)
        {
            float x,y;
            if(i<15000){x=width*rng.NextSingle();y=height*rng.NextSingle();}
            else
            {
                float r=rng.NextSingle()*915;
                float t=-2.42f*Log(1+r/107)+(i%2)*PI-.2f+(rng.NextSingle()+rng.NextSingle()-1)*1.65f;
                float a=r*Cos(t),b=.425f*r*Sin(t)+(rng.NextSingle()-.5f)*92;
                x=596+.912f*a+.41f*b;y=280-.41f*a+.912f*b;
            }
            float f=rng.NextSingle();
            AstroStar(light,width,x,y,.48f+.45f*f,Tint()*(9+Pow(f,6)*99),2);
        }
        for(int i=0;i<255;i++)
        {
            float r=rng.NextSingle();
            AstroStar(light,width,width*rng.NextSingle(),height*rng.NextSingle(),.7f+.8f*r,Tint()*(130+240*r),10);
        }
        foreach(var (x,y,r) in new[]{(134,119,2f),(332,226,1.4f),(931,318,2.3f),(1037,96,1.5f),
                (389,474,2.2f),(785,435,1.6f),(77,557,1.6f),(1125,526,1.7f),(653,87,1.3f)})
            AstroStar(light,width,x,y,r,Tint()*760,55);
        AstroPaint(c,width,height,light);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void AstroStar(Vector3[] light,int width,float x,float y,float radius,Vector3 tint,int reach)
    {
        for(int j=Math.Max(0,(int)y-reach);j<=Math.Min(light.Length/width-1,(int)y+reach);j++)
        for(int i=Math.Max(0,(int)x-reach);i<=Math.Min(width-1,(int)x+reach);i++)
        {
            float u=(i-x)/radius,v=(j-y)/radius,d=u*u+v*v;
            float amount=Exp(-d);
            if(reach>2)amount+=.082f*Exp(-d*.065f);
            if(reach>10)
            {
                amount+=.041f*Exp(-d*.008f);
                amount+=.21f*Exp(-d*.007f)*(AstroBell(u*4)+AstroBell(v*3));
            }
            light[j*width+i]+=tint*amount;
        }
    }

    private static void Orrery(Canvas c)
    {
        const int width=512,height=480;
        var light=new Vector3[width*height];
        var alpha=new byte[light.Length];
        Parallel.For(0,height,y=>
        {
            for(int x=0;x<width;x++)
            {
                Vector3 color=default;
                float strength=0;
                for(int i=0;i<4;i++)
                {
                    float dx=x-256+(i%2)*.5f,dy=y-235+(i/2)*.5f;
                    var p=AstroPlanet(.883f*dx-.4695f*dy,.4695f*dx+.883f*dy);
                    if(dx< -111 && dy< -62)p=AstroMoon(p,(dx+158)/21,(dy+119)/21,new(164,196,255));
                    if(dx>110 && dy>48)p=AstroMoon(p,(dx-166)/28,(dy-99)/28,new(254,195,125));
                    color+=new Vector3(p.X,p.Y,p.Z);
                    strength+=p.W;
                }
                light[y*width+x]=color*.25f;
                alpha[y*width+x]=(byte)(strength*63.75f);
            }
        });
        AstroStar(light,width,76,320,2.1f,new(580,421,195),36);
        AstroStar(light,width,440,110,1.8f,new(362,571,760),39);
        AstroPaint(c,width,height,light,alpha);
    }

    private static Vector4 AstroMoon(Vector4 behind,float x,float y,Vector3 tint)
    {
        float d=x*x+y*y;
        if(d>1)return behind;
        float z=Sqrt(1-d);
        float sun=AstroSat(-.9f*x-.24f*y+.29f*z);
        float rock=1+.22f*AstroCloud(x*4,y*4+z);
        var color=new Vector3(22,30,62)+tint*(rock*Sqrt(sun)+.48f*Exp(-7*z));
        return new(color,1);
    }

    private static float AstroRing(float dist)
    {
        if(dist<146 || dist>249)return 0;
        return dist<160?.28f:dist<199?.94f:dist<206?.055f:dist<228?.83f:dist<231?.09f:dist<239?.6f:.18f;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static Vector4 AstroPlanet(float x,float y)
    {
        float r=Sqrt(x*x+y*y),d=r/136;
        float lit=AstroSat(.5f-(.75f*x+.57f*y)/265);
        var warm=new Vector3(255,194,112);
        var blue=new Vector3(81,126,253);
        var edge=Vector3.Lerp(blue,warm,lit);
        var color=edge*(.42f*AstroBell((r-136)/6)+.17f*AstroBell((r-136)/28));
        float alpha=0;
        if(d<=1)
        {
            float u=x/136,v=y/136,z=Sqrt(Max(0,1-u*u-v*v));
            float lat=v*.952f-z*.306f;
            float curl=AstroNoise(6*u,lat*12)+.45f*AstroNoise(19*u,lat*28);
            float belt=lat+.009f*curl+.003f*AstroNoise(x*.22f,y*.22f);
            float cloud=AstroNoise(belt*16,14)+.54f*AstroNoise(belt*55,22)+.24f*AstroNoise(belt*118,4);
            float day=AstroSat(-.75f*u-.57f*v+.33f*z);
            if(lat>0 && day>0)
            {
                // Intersect the sun ray with the tilted ring plane.
                float t=lat/(.952f*.57f+.306f*.33f);
                float rx=u-t*.75f,ry=(v-t*.57f)/.306f;
                day*=1-.83f*AstroRing(136*Sqrt(rx*rx+ry*ry));
            }
            var surface=Vector3.Lerp(new(183,77,31),new(255,226,166),AstroSat(.6f+.55f*cloud));
            surface=Vector3.Lerp(surface,new(80,119,183),AstroSat(-lat*2-1.13f)*.79f);
            color=new Vector3(9,9,28)+surface*(1.26f*Pow(day,.66f)+.028f);
            color+=blue*(.16f+.068f*cloud)*AstroSat(1-3*day);
            color+=edge*Exp(-z*5)*.94f;
            alpha=1;
        }
        float dist=Sqrt(x*x+y*y/(.306f*.306f));
        if((y>0 || d>=1) && dist>146 && dist<249)
        {
            float lines=AstroNoise(2*dist,41)*.19f+AstroNoise(.26f*dist,11)*.25f;
            float ring=AstroRing(dist);
            ring=AstroSat(ring*(1+lines));
            var hue=Vector3.Lerp(new(112,153,252),new(255,208,128),AstroSat(.48f+.5f*Sin(dist*.102f+2)));
            float dot=(-x*.75f-y*.57f+y*3.11f*.33f);
            float shadow=dot>=0?1:AstroSat((Sqrt(Max(0,dist*dist-dot*dot))-125)/20);
            var reflected=hue*(.3f+shadow*(1.04f+lines));
            color=Vector3.Lerp(color,reflected,ring);
            alpha=alpha+(1-alpha)*ring;
        }
        return new(color,alpha);
    }
}
