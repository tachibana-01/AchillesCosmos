using System;

namespace AchillesCosmos;

internal static partial class Originals
{
    private static void Blossom(Canvas c,double x,double y,double s,double angle)
    {
        c.Push(x,y,s,angle);
        for(int i=0;i<5;i++)
        {
            c.Push(0,0,1,72*i);
            c.Shape("FFF9D8/FF91A2","M0 1 C-12 -5 -9 -20 -1 -15 L0 -12 2 -16 C9 -17 10 -5 0 1Z");
            c.Pop();
        }
        c.Dot("AB3653",0,0,4);
        c.Dot("FFDE77",0,0,2.5);
        c.Pop();
    }

    private static void Sunset(Canvas c)
    {
        c.Box("DE5070/FF956C/FFCF83/FFEAB5/FEBA89",0,0,1200,720);
        c.Oval("*AAFFF8B9/00FFF7B0",450,284,380,318);
        c.Dot("FFFADE/FFEB9A",449,271,154);
        c.Ring("D9FFE7A6",1.6,449,271,169,169);
        c.Ring("87FFE2A0",1.5,449,271,194,194);
        var rand=new Random(173);
        for(int i=0;i<40;i++)
        {
            double x=rand.Next(-100,1200),y=rand.Next(20,380),w=rand.Next(24,208);
            c.Box(i%4==0?"7AFFE9A0":"44FFF3BD",x,y,w,rand.Next(2,10),5);
            c.Box("65FFF2BC",x+w*.47,y-8,w*.8,2,1);
        }
        // Parallel ink washes on the waterline, with cut-paper snow on the ridge.
        c.Shape("B8475D/F58A66","M0 414 L148 295 208 334 283 294 314 305 420 272 512 210 535 209 598 268 695 319 768 313 869 348 994 224 1200 345 V520 H0Z");
        c.Shape("FFE4AA","M417 274 L512 210 535 209 596 269 548 242 569 269 523 236 531 260 506 239 475 271 479 250Z");
        c.Shape("AA91324D","M535 209 L600 330 612 312 666 350 734 337 695 319 598 268Z");
        c.Shape("8E3255/DA6766","M0 271 L45 280 125 342 199 330 256 369 367 347 510 405 629 399 840 338 980 380 1076 305 1200 284 V550 H0Z");
        c.Shape("632444/AF4654","M0 335 Q107 338 262 425 L376 410 499 461 661 436 774 411 853 419 1084 333 1200 354 V490 H0Z");
        c.Box("FFCA84/F29478/933558",0,456,1200,264);
        for(int i=0;i<244;i++)
        {
            int x=rand.Next(1200),y=rand.Next(456,720);
            c.Box(Math.Abs(x-430)<rand.Next(65,177)?"B7FFF3BC":"78C65962",x,y,rand.Next(5,75),rand.Next(1,5),2);
        }
        const string plum="491D37";
        c.Shape(plum,"M725 473 Q828 405 879 433 L985 415 1089 436 1200 377 V509 L1146 496 1073 506Z M0 387 L89 449 182 468 242 515 0 544Z");
        c.Push(902,425,1.25);
        foreach(int x in new[]{-60,60})
        {
            c.Box("94293A",x-9,-132,18,146);
            c.Box(plum,x-9,-12,18,26);
            c.Box("F3AB54",x-9,-24,18,5);
        }
        c.Box(plum,-89,-97,178,10);
        c.Box(plum,-6,-129,12,40);
        c.Shape("AC313A","M-106 -135 Q0 -121 106 -135 L97 -118 H-97Z");
        c.Shape(plum,"M-125 -155 Q0 -133 125 -155 L113 -132 Q0 -119 -113 -132Z");
        c.Trace("FFE297",2,"M-123 -155 Q0 -133 123 -155");
        c.Pop();
        for(int i=0;i<6;i++)
        {
            c.Push(616+i*43,152+Math.Sin(i*.95)*33,1.5-i*.15,-16+i*7);
            c.Shape(plum,"M-18 -8 Q-8 -10 0 -2 Q11 -10 19 -5 Q4 -4 0 3 Q-7 -4 -18 -8Z");
            c.Pop();
        }
        c.Shape(plum,"M0 4 Q112 84 224 67 L315 8 303 29 246 72 357 81 382 64 361 89 231 85 Q145 88 79 73 L144 153 228 184 144 166 57 100 0 208Z");
        for(int i=0;i<65;i++)
        {
            int x=rand.Next(375);
            Blossom(c,x,(i%4==0 && x<230?x*.44+85:68)+rand.Next(-27,24),rand.Next(4,14)*.1,i*57);
        }
        for(int i=0;i<26;i++)
        {
            c.Push(rand.Next(1200),rand.Next(720),.6+rand.NextDouble(),i*31);
            c.Shape("FFF2C8/FF9AA4","M0 8 Q-10 -5 0 -10 Q9 1 0 8Z");
            c.Pop();
        }
    }

    private static void Crane(Canvas c)
    {
        const string silk="FFF4CD",wine="9A3140";
        c.Dot("FA6C4A/AD2349",209,194,153);
        c.Ring(silk,5,209,194,153,153);
        c.Ring("FFE489",3,209,194,140,140);
        for(int i=0;i<40;i++)
        {
            c.Push(209,194,1,i*9);
            c.Box("84FFF4A2",-1,-139,2,i%5==0?28:12);
            c.Pop();
        }
        c.Trace(wine,10,"M219 246 Q207 303 243 352");
        c.Trace("FFE695",4,"M219 246 Q207 303 243 352");
        c.Shape("A92037","M239 345 Q266 355 278 391 L235 401 Q245 378 232 352Z",silk,4);
        c.Dot(silk,241,348,15);
        c.Dot("FFB641",241,348,10);
        const string outline="M23 112 L159 191 116 22 278 169 333 198 395 92 455 139 394 130 304 262 220 288 84 328 164 251Z";
        c.Shape("FFDB67",outline,silk,15);
        c.Shape("FFFCD7/FFB630","M23 112 L222 240 220 288Z");
        c.Shape("BA3639","M23 112 L163 231 220 288Z");
        c.Shape("FFED9E/EE7724","M116 22 L278 169 221 239 164 210Z");
        c.Shape("FFFAE0/FFCC58","M116 22 L199 201 278 169Z");
        c.Shape("E46829","M221 239 L278 169 333 198Z");
        c.Shape("FFFBE1/FFCE61","M278 169 L395 92 304 262Z");
        c.Shape("BE4935","M395 92 L304 262 394 130Z");
        c.Shape("FFE382/EF8830","M395 92 L455 139 394 130Z");
        c.Shape("F0A438","M84 328 L204 194 304 262Z");
        c.Shape("FFFCDD/FFDD70","M84 328 L204 194 251 222Z");
        c.Shape("B8322B","M84 328 L304 262 220 288Z");
        c.Trace("FFFFDB",3,"M116 22 L204 194 304 262 395 92 M204 194 L84 328");
        c.Trace(wine,3,outline);
        Blossom(c,355,285,2.1,15);
        Blossom(c,390,247,1.35,50);
        Blossom(c,62,207,1.4,45);
        c.Spark(silk,325,69,21);
        c.Spark("FFD556",60,270,17);
    }
}
