using System;

namespace AchillesCosmos;

internal static partial class Originals
{
    private static void Moonlight(Canvas c)
    {
        const string ink="062534",lake="083747";
        c.Box("081B36/105063/29958C/A0D0AB/FFEABA",0,0,1200,720);
        c.Stars(2322,270,355);
        c.Dot("*ACFFEEAD/00F2ECA4",415,200,290);
        c.Dot("FFFCDA/FFE6A0",415,200,104);
        c.Ring("6AFFE5AE",1.5,415,200,125,125);
        c.Ring("4DFFE5AE",1,415,200,132,132);
        c.Shape("64DEEED5","M93 235 Q158 226 192 225 Q217 190 252 213 Q280 176 338 218 L521 227 253 238Z M609 119 Q722 105 739 107 Q751 87 774 96 Q804 71 836 95 Q889 98 970 117Z");
        c.Shape("34757D/92CCAD","M0 388 L120 224 198 283 258 264 394 347 491 297 585 187 650 236 721 152 911 321 1070 215 1200 252 V580 H0Z");
        c.Shape("73B7B0","M721 152 L649 313 651 240 690 188Z M585 187 L527 316 491 297Z");
        c.Shape("124659/307572","M0 138 Q205 302 349 419 L530 337 614 387 762 314 871 322 1010 189 1200 283 V550 H0Z");
        c.Shape("136263/143049","M0 449 H1200 V720 H0Z");
        var rand=new Random(130);
        for(int i=0;i<186;i++)
        {
            int x=rand.Next(1200),y=rand.Next(449,720);
            c.Box(Math.Abs(x-436)<86?"9CFFE994":"4069C6BC",x,y,rand.Next(5,68),2);
        }
        // Viaduct masonry and repeating arches. Lights are reflected below each pier.
        for(int x=-40;x<1200;x+=155)
        {
            c.Push(x,333);
            c.Shape(ink,"M0 0 H156 V174 H144 V89 A66 66 0 0 0 12 89 V174 H0Z");
            c.Trace("28656C",4,"M4 159 V89 A74 74 0 0 1 152 89 V159");
            c.Box(lake,-20,148,40,18,2);
            c.Box(ink,-27,162,54,10,3);
            c.Oval("*B1FFCA67/00FCE383",0,21,29,29);
            c.Box("FFF1A8",-3,17,6,9,2);
            c.Oval("*57FFDC6F/00FFE198",0,208,30,47);
            c.Pop();
        }
        c.Box(ink,0,322,1200,17);
        c.Box("D6AF5D",0,326,1200,3);
        for(int n=0;n<4;n++)
        {
            c.Push(377+145*n,273);
            c.Box(ink,0,0,142,49,6);
            c.Box("143D50",27,-6,50,7);
            c.Box("D78847",3,35,137,3);
            for(int j=0;j<8;j++)
            {
                int x=7+16*j;
                c.Box(j==5?"B4683F":"FFF5A6/FFAA54",x,10,11,17,2);
                c.Dot("*47FFE380/00FEF894",x+6,18,20);
            }
            c.Pop();
        }
        c.Shape(ink,"M385 273 H363 Q350 270 320 303 L320 322 H385Z");
        c.Shape("FFE392","M368 281 H358 L338 298 H368Z");
        c.Dot("*DBFFDE79/00FFBC78",321,311,91);
        c.Dot("FFFBC1",321,311,6);
        for(int i=0;i<7;i++)
        {
            int x=i*199-44;
            c.Box(ink,x,198,6,125);
            c.Box(ink,x-10,211,31,4);
            c.Push(x,214);
            c.Trace(ink,2,"M0 0 Q95 21 199 0");
            c.Pop();
        }
        c.Shape("061C2D","M0 328 L97 374 263 556 327 608 630 720 H0Z M1200 332 L978 444 862 586 698 720 H1200Z");
        for(int i=0;i<72;i++)
        {
            int offset=rand.Next(285);
            c.Push(i%2==0?offset:1200-offset,404+.86*offset+rand.Next(80),.35+rand.NextDouble()*1.4);
            c.Shape(i%3==0?"073C42":"051F2C","M0 -228 L-25 -156 -10 -164 -47 -109 -23 -117 -57 -63 -27 -75 -67 -12 -5 -24 -5 0 5 0 5 -24 67 -12 27 -75 57 -63 23 -117 47 -109 10 -164 25 -156Z");
            c.Pop();
        }
        for(int i=0;i<54;i++)
        {
            int x=rand.Next(1200),y=rand.Next(365,720);
            c.Dot("*98DFEC56/22F7DB63/00F7DB63",x,y,19);
            c.Dot("FCF495",x,y,rand.Next(1,4));
        }
    }

    private static void Engine(Canvas c)
    {
        const string navy="07253A",cream="FFF1BF",brass="FFC25C",red="C94739";
        // The plume trails behind a toy locomotive, arcing into tiny starlight.
        c.Shape("FFFFE8/B5F7E7","M144 132 Q92 84 144 72 C136 29 203 3 230 43 Q261 18 287 49 C322 18 366 58 339 87 Q315 105 281 87 Q238 112 217 89 Q209 110 174 106 L163 132Z",cream,6);
        c.Dot(cream,376,54,14);
        c.Spark("FFD576",81,77,22);
        c.Spark("FFD576",416,79,14);
        c.Spark(cream,253,133,13);
        const string outline="M27 359 L75 296 V256 H60 V201 H96 V187 H132 V154 H112 V117 H183 V154 H165 V186 H198 V162 H242 V186 H283 V153 H266 Q256 114 307 114 H414 Q453 114 449 153 H430 V288 H452 V336 H424 Q370 435 300 364 L184 354 Q143 418 95 361Z";
        c.Shape(navy,outline,cream,14);
        c.Box("24A19B/075567",294,147,123,141,6);
        c.Box(brass,299,253,114,6);
        c.Box(red,273,128,167,18,9);
        c.Box(brass,270,142,173,6);
        for(int x=305;x<414;x+=55)
        {
            c.Box(navy,x,162,46,80,12);
            c.Box("FFF8AE/FF973A",x+5,168,36,68,9);
            c.Box(navy,x+4,195,38,5);
            c.Box(navy,x+20,168,5,68);
            c.Dot("*53FFD344/00FFBE5B",x+23,201,46);
        }
        c.Box("16B4A4/0C6B77/063350",91,196,190,85,15);
        c.Box("81E6CD",112,201,148,5,2);
        c.Box(brass,134,191,11,93,3);
        c.Box(brass,249,191,11,93,3);
        c.Box(brass,202,164,36,17,7);
        c.Box("A43534",116,120,64,28,6);
        c.Box(brass,111,117,73,8,3);
        c.Box(brass,127,153,40,7,3);
        c.Dot(navy,94,240,54);
        c.Ring(brass,6,94,240,44,44);
        c.Dot("156570",94,240,35);
        c.Dot("*FFFFEF/FFF0A8/FF9D34",94,240,23);
        c.Dot("*A0FFE596/00FFD161",94,240,71);
        c.Spark("FFFFFF",94,240,19);
        c.Box(red,46,290,399,19,5);
        c.Box(brass,52,290,393,5);
        c.Shape(red,"M35 354 L66 311 H102 L91 354Z");
        c.Line(navy,6,80,318,63,348);
        c.Line(navy,6,95,318,82,348);
        c.Push(198,243,1,-8);
        c.Box(cream,-29,-20,58,40,5);
        c.Trace(red,3,"M-27 -16 L0 5 27 -16");
        c.Dot(red,0,3,7);
        c.Pop();
        foreach(var (x,y,r) in new[]{(138,342,41),(227,342,41),(351,319,65)})
        {
            c.Dot(navy,x,y,r+6);
            c.Ring(cream,5,x,y,r,r);
            c.Ring(red,9,x,y,r-7,r-7);
            for(int j=0;j<6;j++)
            {
                c.Push(x,y,1,j*30);
                c.Box(red,-3,7-r,6,2*r-14);
                c.Pop();
            }
            c.Dot(brass,x,y,13);
            c.Dot(navy,x,y,6);
        }
        c.Line(navy,15,138,356,351,342);
        c.Line(cream,8,138,356,351,342);
        c.Dot(brass,138,356,9);
        c.Dot(brass,351,342,9);
    }
}
