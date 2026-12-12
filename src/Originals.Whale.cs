using System;

namespace AchillesCosmos;

internal static partial class Originals
{
    private static void Celestial(Canvas c)
    {
        c.Box("0D0E37/272061/51459D/B474BC/FFAFBE",0,0,1200,720);
        c.Oval("*89624CE9/002C43CD",680,190,680,400);
        c.Shape("0064FFFD/9564FFFD","M-20 90 C273 392 580 105 787 -15 L1200 -25 C835 49 434 556 -20 204Z");
        c.Shape("0051ACFF/8060F7F4","M0 158 Q212 387 671 148 Q251 412 0 217Z");
        c.Trace("885CFFFA",2,"M-1 195 Q262 413 711 131");
        c.Stars(23092,440,470);
        // Satin ice rings cross in front of the planet only on the lower arc.
        c.Push(810,210,1,-19);
        c.Ring("70FFF6DD",3,0,0,267,38);
        c.Ring("9765F7FF",11,0,0,242,31);
        c.Dot("*90BC8AFF/00CE91FF",0,0,234);
        c.Dot("FFE1B2/FFADB8/B072C5/5443AA/372878",0,0,121);
        c.Shape("60FFF4DF","M-120 -10 Q0 28 120 -10 L118 -25 Q-4 13 -118 -26Z");
        c.Shape("65FF9FB7","M-115 36 Q4 69 115 36 L111 48 Q0 84 -111 48Z");
        c.Trace("6BFFE1CD",3,"M-107 -54 Q-2 -29 105 -57 M-101 65 Q0 94 100 66");
        c.Trace("FFE7BB",4,"M-114 -38 A120 120 0 0 1 72 -96");
        c.Trace("AC9BFFFF",12,"M-242 0 A242 31 0 0 0 242 0");
        c.Trace("FFF3C8",3,"M-267 0 A267 38 0 0 0 267 0");
        c.Trace("A7FFFFFF",2,"M-286 0 A286 43 0 0 0 286 0");
        c.Spark("FFF9C6",-205,24,17);
        c.Pop();
        c.Dot("C6FDFD/4A57CE",1041,117,18);
        c.Dot("FFE2A6/D576B5",578,308,25);
        c.Push(312,99,1,-22);
        c.Shape("5189EFFF","M0 0 L207 -2 14 9Z");
        c.Shape("F9FFF5","M0 0 L231 -2 0 3Z");
        c.Spark("FFFEEE",0,0,13);
        c.Pop();
        c.Trace("84DCF4FF",1.3,"M49 82 L108 112 183 92 223 154 255 143 330 195");
        foreach(var (x,y) in new[]{(49,82),(108,112),(183,92),(223,154),(255,143),(330,195)})
        {
            c.Dot("*D3A1FFFA/4584FBFF/00FFFFFF",x,y,18);
            c.Spark("FFEBC2",x,y,9);
        }
        var rand=new Random(29);
        for(int i=0;i<4;i++)
        {
            string cloud=i switch{0=>"EAA8C8",1=>"AA8EDB",2=>"6655B1",_=>"363981"};
            for(double x=0;x<1270;x+=rand.Next(22,68))
            {
                double r=rand.Next(27,90),y=390+55*i+115*Math.Sin(x*Math.PI/1200)+rand.Next(25);
                c.Oval(i==0?"FFD3CA":cloud,x,y-3,r,r*.73);
                c.Oval(cloud,x,y,r,r*.73);
                c.Box(cloud,x-r,y,2*r,240);
            }
        }
        c.Box("B18CE5/446DD2/112366",0,514,1200,206);
        c.Oval("*A4F6B6EF/00ED97E3",671,535,410,104);
        for(int i=0;i<220;i++)
        {
            double y=rand.Next(515,720),x=rand.Next(1200);
            c.Box(Math.Abs(x-673)<165?"82FFEED6":"608DF2FA",x,y,rand.Next(4,65),rand.Next(1,4),2);
        }
        c.Shape("171C52","M0 425 L65 448 111 524 194 534 277 614 401 640 520 722 H0Z M1200 435 L1108 524 994 547 955 582 896 628 741 720 H1200Z");
        // A solitary sail catches the light reflected in the inlet.
        c.Shape("272560","M494 581 H570 L556 594 H505Z");
        c.Shape("FFEBC8/F7A9C1","M533 493 L531 575 H482 Q518 546 533 493Z M539 521 L564 575 H539Z");
        c.Dot("FFEDB0",534,491,4);
    }

    private static void Whale(Canvas c)
    {
        const string shell="DFFBFF",night="142157";
        const string body="M34 224 C12 122 99 68 183 95 C265 114 309 233 365 164 C317 162 291 111 303 63 Q370 63 391 125 Q406 74 462 84 Q458 146 414 166 C410 274 302 342 184 338 Q52 336 34 224Z";
        c.Shape("819FFF/2045A1","M173 273 Q158 362 97 353 Q81 330 118 274Z",shell,9);
        c.Shape("73F6FF/5289F2/3846BD/272379",body,shell,14);
        c.Trace(night,4,body);
        c.Shape("ABCEFFFF","M50 175 Q79 78 187 110 Q101 96 50 175Z M312 77 Q361 85 376 132 Q333 124 312 77Z M410 128 Q425 94 452 94 Q433 123 410 128Z");
        c.Shape("FFFEEC/A6E4FF","M45 251 Q84 299 165 248 C249 224 292 303 386 230 C322 357 87 370 45 251Z");
        c.Trace("C775BBEB",3,"M92 283 Q125 320 178 325 M134 269 Q170 308 205 319 M173 261 Q209 296 231 301");
        c.Trace(night,7,"M67 202 Q86 224 108 198 M43 237 Q62 268 94 250");
        c.Oval("FFAFC9",118,225,19,10);
        c.Trace("FFECF2",3,"M109 226 L114 221 M120 226 L125 221");
        c.Shape("587FED/383CB0","M191 248 C168 331 240 389 285 366 Q279 296 224 262",shell,8);
        c.Trace(night,4,"M191 248 C168 331 240 389 285 366 Q279 296 224 262");
        c.Shape("A440F6FF","M197 275 Q214 349 274 362 Q199 354 197 275Z");
        c.Trace("9FFBFEFF",2,"M170 164 L205 191 247 181 276 220 325 228");
        foreach(var (x,y,r) in new[]{(170,164,12),(205,191,5),(247,181,9),(276,220,5),(325,228,11)})
        {
            c.Dot("*A5FFFFAE/00FFE878",x,y,r*2.7);
            c.Spark("FFF4B5",x,y,r);
        }
        c.Trace(shell,8,"M111 88 C116 34 63 45 68 74 M130 82 C142 30 208 14 212 53");
        c.Dot("58E9FE",65,71,12);
        c.Dot("8EEFFF",214,57,15);
        c.Dot(shell,174,57,6);
        foreach(var (x,y,r) in new[]{(267,73,16),(407,260,15),(437,208,8),(37,120,9)})
        {
            c.Dot("8A91EFFF",x,y,r);
            c.Ring(shell,3,x,y,r,r);
            c.Dot("FFFFFF",x-r*.3,y-r*.45,r*.25);
        }
        c.Spark("FFE591",356,308,24);
        c.Spark("FFFCC3",375,47,17);
        c.Spark("FFDE86",57,313,12);
    }
}
