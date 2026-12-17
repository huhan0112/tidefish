using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tide {
public static class SeaArt {
    // Art is painted on a half-size integer grid. All scenery is cached.
    sealed class Canvas {
        public readonly int W,H;
        public readonly int[] pixels;
        public Bitmap bitmap;
        public Canvas(int w,int h) { W=w; H=h; pixels=new int[w*h]; }
        public void P(int x,int y,int c) {
            if ((uint)x<(uint)W && (uint)y<(uint)H) pixels[y*W+x]=c | unchecked((int)0xff000000);
        }
        public void B(int x,int y,int w,int h,int c) {
            int end=Math.Min(W,x+w), bottom=Math.Min(H,y+h); x=Math.Max(0,x);
            c |= unchecked((int)0xff000000);
            for(int j=Math.Max(0,y);j<bottom;j++) for(int i=x;i<end;i++) pixels[j*W+i]=c;
        }
        public void E(int x,int y,int rx,int ry,int c) {
            for(int j=-ry;j<=ry;j++) {
                int dx=(int)Math.Round(rx*Math.Sqrt(1-j*j/(double)(ry*ry)));
                B(x-dx,y+j,2*dx+1,1,c);
            }
        }
        public void L(int x,int y,int X,int Y,int c,int w=1) {
            int dx=Math.Abs(X-x),dy=Math.Abs(Y-y),n=Math.Max(1,Math.Max(dx,dy));
            for(int i=0;i<=n;i++) B(x+(X-x)*i/n,y+(Y-y)*i/n,w,w,c);
        }
        public void Show(Graphics g, Rectangle box) {
            if(bitmap==null) bitmap=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
            BitmapData data=bitmap.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(pixels,0,data.Scan0,pixels.Length); }
            finally { bitmap.UnlockBits(data); }
            GraphicsState save=g.Save();
            g.InterpolationMode=InterpolationMode.NearestNeighbor; g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(bitmap,box,0,0,W,H,GraphicsUnit.Pixel);
            g.Restore(save);
        }
    }
    static int Mix(int a,int b,double v) {
        v=Math.Max(0,Math.Min(1,v));
        int u=(int)(v*256), t=256-u;
        return (((((a>>16)&255)*t+((b>>16)&255)*u)>>8)<<16) |
               (((((a>>8)&255)*t+((b>>8)&255)*u)>>8)<<8) |
               (((a&255)*t+(b&255)*u)>>8);
    }
    static int Wave(double v,double amp) {return (int)Math.Round(Math.Sin(v)*amp);}
    static void Star(Canvas a,int x,int y,int c,int r) {
        a.B(x-r,y,r*2+1,1,c);a.B(x,y-r,1,r*2+1,c);
    }
    static readonly Canvas[] coasts=new Canvas[11], tanks=new Canvas[3];
    static readonly Canvas coast=new Canvas(440,63),tank=new Canvas(406,150);
    // Zenith, horizon, cloud shadow & sunlit rim, sun, distant cliff, near cliff, foliage, surf, sea floor, glitter.
    static readonly int[][] zones={
        new int[]{0x68c7f1,0xfff0c1,0xd1eff5,0xffffeb,0xfff7ab,0x8fbec3,0x548fa1,0x61b7a1,0x51d6de,0x1564a0,0xd4fff0},
        new int[]{0x9653a1,0xffb960,0xf58282,0xffb99c,0xffec86,0xc26179,0x693f72,0x904975,0xf48a76,0x522768,0xffd795},
        new int[]{0x38adac,0xffec8e,0xa6e1bc,0xfff6c2,0xffffac,0x76b89d,0x175f68,0x5da84a,0x5bd6b6,0x10496b,0xc3ffb4},
        new int[]{0x6747b2,0xfeb2bd,0xa879cf,0xe2a2de,0xffecaf,0x6750a1,0x362f73,0x503690,0x9168df,0x151949,0xbfeaff},
        new int[]{0x543994,0xff7190,0x964079,0xde649c,0xffdf70,0x792875,0x281952,0x43319a,0xbf42ba,0x111740,0x46f5ff}
    };
    static readonly int[][] evening={
        new int[]{0x0b163b,0x376bae,0x2a416e,0x4865a4,0xfff5c9,0x243e70,0x112754,0x225475,0x267da5,0x0e2047,0x77e7ef},
        new int[]{0x210f43,0xae467a,0x532659,0x8e4574,0xffcc96,0x4c2e60,0x211639,0x332245,0xa54b76,0x2d1a51,0xff9fbc},
        new int[]{0x051b36,0x187272,0x153650,0x226374,0xcaffc7,0x18435b,0x082437,0x096151,0x1a7c79,0x042842,0x3ff7cc},
        new int[]{0x130d32,0x63409b,0x28185e,0x583488,0xf1d6ff,0x342268,0x171737,0x452c73,0x6547b7,0x0b0d32,0xccacff},
        new int[]{0x070d31,0x8b2288,0x322869,0x513480,0x91eeff,0x51105d,0x141137,0x243178,0x5e359f,0x0b1238,0x2df5ff}
    };
    static readonly int[] redSea={0x100921,0xbb2640,0x370d2c,0x65122c,0xff492f,0x611133,0x220a24,0x411628,0xd31a2e,0x360721,0xff674b};
    static readonly int[] rankTint={0x8dfad4,0x54c3ff,0xc78aff,0xffca39,0xff568f};
    static int Item(int[] gear,int slot) {return gear!=null && gear.Length>slot ? gear[slot] : -1;}
    static int SunX(int z,bool night,bool omen) { return omen?107:night?106:z==0?90:z==1?100:z==2?86:95; }
    static void Moon(Canvas a,int[] p,int x,int y) {
        for(int j=-14;j<=14;j++) for(int i=-14;i<=14;i++){
            double d=Math.Sqrt(i*i+j*j);
            if(d<14&&x+i>=0&&y+j>=0) {
                int sky=a.pixels[(j+y)*440+i+x];
                double h=d<=9?.28:d<=11?.14:.07;
                if(d<=8&&(i-4)*(i-4)+(j+3)*(j+3)>48)h=1;
                a.P(i+x,j+y,Mix(sky,p[4],h));
            }
        }
        Star(a,x+4,y-3,0xfffbd4,2);
        Star(a,x+10,y+3,p[4],1);
    }
    static void Horror(Canvas a,double t) {
        const int x=107,y=16,dark=0x17081a;
        int open=9-Wave(t*2.1,1);
        // Coiling tentacles crop up from behind a ruddy horizon.
        for(int i=0;i<4;i++){
            int side=i%2==0?1:-1;
            int root=x+side*(14+i*4), h=13+i*2;
            for(int k=0;k<h;k++) {
                int u=root+side*Wave(t*1.5+i*.37+k*.27,4);
                int w=1+4*(h-k)/h;
                a.B(u-w,36-k,w*2,2,dark);
                a.P(u+side*w,36-k,0xe43341);
                if(k%4==0)a.P(u-side*(w-1),36-k,0xff9657);
            }
        }
        for(int i=-20;i<=20;i++){
            int v=(int)(open*(1-i*i/400.0));
            a.B(x+i,y-v-3,1,2*v+6,0x922446);
            a.B(x+i,y-v-2,1,2*v+4,dark);
            if(v>0)a.B(x+i,y-v,1,v*2,0xf54734);
            if(v>3)a.B(x+i,y-v+2,1,v*2-3,0xff9b54);
        }
        int u0=x+Wave(t*1.7,3)-2;
        a.E(u0,y,open-1,open,dark);
        a.E(u0,y,open-2,open-1,0xfd2a31);
        a.E(u0,y,open-4,open-2,0xff773a);
        for(int j=-open;j<=open;j++) {
            int w=3-Math.Abs(j)*3/open;
            a.B(u0-w,y+j,2*w+1,1,dark);
        }
        a.B(u0-4,y-4,3,2,0xffef99);a.P(u0+3,y+3,0xffae6a);
        for(int i=0;i<15;i++) {
            double angle=i*.419+t*.21;
            int u=Wave(angle,23),v=Wave(angle+Math.PI*.5,13);
            a.L(x+u,y+v,x+u*8/7,y+v*6/5,0xff5545);
        }
        for(int i=0;i<24;i++){
            int u=64+i*71%68,v=37-(int)((i*17+t*13)%38);
            a.P(u,v,0xff4f3e);
            if(i%2==0)a.P(u+1,v-1,0xffca64);
        }
    }
    static void Cloud(Canvas a,int x,int y,int w,int c,int shade) {
        for(int i=0;i<2;i++) {
            int color=i==0?c:shade;
            int yy=y-1+i*2;
            a.E(x-w/2,yy,w/3,Math.Max(1,w/5),color);
            a.E(x-1,yy-1,w/3+1,Math.Max(2,w/3),color);
            a.E(x+w/3,yy,w/3,Math.Max(1,w/5),color);
            a.B(x-w,yy+1,2*w+1,1,color);
        }
        a.B(x-w-2,y,5,1,c);
        a.B(x-2,y+2,w+6,1,c);
        a.B(x-w+2,y+3,w/2,1,shade);
    }
    static void Tower(Canvas a,int x,int y) {
        const int ink=0x51506b, cream=0xffffdf, shadow=0xf3c4a2, red=0xe35748;
        a.B(x-3,y-8,7,9,ink);a.B(x-2,y-15,5,9,ink);
        a.B(x-2,y-7,5,8,cream);a.B(x-1,y-13,3,7,cream);
        a.B(x+1,y-12,1,5,shadow);a.B(x+2,y-7,1,8,shadow);
        a.B(x-1,y-10,3,3,red);a.B(x-2,y-5,5,2,red);
        a.B(x-1,y-2,2,3,ink);
        a.B(x-3,y-14,7,1,ink);a.B(x-2,y-18,5,4,ink);a.B(x-1,y-17,3,3,0xffd764);a.B(x-1,y-17,1,2,0xffffe1);
        a.B(x-3,y-18,7,1,0xb24042);a.B(x-2,y-19,5,1,red);a.B(x-1,y-20,3,1,red);a.P(x,y-21,ink);
        a.B(x+4,y-5,6,6,shadow);a.B(x+3,y-5,8,2,red);a.B(x+4,y-6,6,1,red);a.B(x+6,y-2,2,2,ink);
    }
    static void Palm(Canvas a,int x,int y,int h,int dark,int light) {
        int u=x+h/4;
        a.L(x,y,u,y-h,dark,2);
        for(int i=0;i<5;i++){
            int s=i-2,xx=u+s*4,yy=y-h-4+Math.Abs(s)*2;
            a.L(u,y-h,xx,yy,dark,2);
            a.L(xx,yy,xx+s,yy+3,dark);
            a.L(u,y-h-1,xx,yy-1,light);a.P(xx+s,yy+4,dark);
        }
    }
    static void Pier(Canvas a) {
        const int k=0x412e43, br=0x82464a, wood=0xc97546, face=0xe69b58, hi=0xffcf7c;
        for(int j=1;j<=53;j+=25) {
            a.L(j+2,56,j+14,44,k,4);a.L(j+3,56,j+14,45,br,2);
            a.B(j,44,8,18,k);a.B(j+1,46,6,14,br);a.B(j+1,47,2,12,wood);
            a.B(j+1,49,6,1,0x573844);a.B(j+1,56,6,1,0x573844);
            a.B(j-1,57,10,1,0x6de4ef);a.B(j-2,60,6,1,0x419bc1);
        }
        a.B(0,41,63,7,k);
        for(int i=0;i<5;i++){
            int x=i*12;
            a.B(x+1,42,12,4,wood);a.B(x+1,42,12,2,face);a.B(x+1,42,12,1,hi);
            a.B(x+1,45,11,2,br);a.B(x+3,45,6,1,wood);a.B(x+11,42,1,3,br);a.P(x+8,43,k);
        }
        a.B(62,42,1,5,br);
        // Metal pail, rope handle.
        a.B(6,32,10,10,k);a.B(5,31,12,3,k);a.B(7,34,8,6,0x4e7999);
        a.B(8,34,3,6,0x95d4d8);a.B(6,32,10,1,0xe8faf1);
        a.B(9,35,1,4,0xeafff9);a.B(6,36,10,1,0x255278);a.B(9,36,4,1,0xfce1ac);
        a.B(7,29,1,3,k);a.B(14,29,1,3,k);a.B(8,28,6,1,k);
    }
    static Canvas CoastLayer(int z,bool night,bool omen,int[] p) {
        Canvas a=new Canvas(440,63);
        Random r=new Random(239+z*71); 
        int sun=SunX(z,night,omen),sy=z==1?23:z==4?20:14,rad=z==1?11:z==4?12:8;
        for(int j=0;j<36;j++) for(int i=0;i<440;i++) {
            int c=Mix(p[0],p[1],Math.Floor(j/2.0)/17);
            double d=Math.Sqrt((i-sun)*(i-sun)+(j-sy)*(j-sy));
            a.P(i,j,night||omen?c:Mix(c,p[4],d<=rad ? 1: d<=rad+2?.35:d<=rad+5?.18:d<=rad+8?.09:0));
        }
        if(!night&&!omen&&z==4)for(int j=0;j<5;j++)a.B(sun-11,sy+2+j*2,23,1,Mix(p[1],p[0],.25));
        if(night||omen)for(int i=0;i<174;i++){int x=r.Next(440),y=r.Next(25);if(Math.Abs(x-sun)>rad+1)a.P(x,y,p[4]);}
        if(z!=4){
            for(int i=0;i<13;i++) {
                int x=i*35+8+r.Next(15),y=r.Next(10,23),w=r.Next(7,17);
                if (i==2){x=77;y=22;w=10;}
                if (i==3){x=126;y=14;w=15;}
                if(night||omen)y+=6;
                Cloud(a,x,y,w,p[3],p[2]);
                a.B(x-w-7,y+3,6,1,p[2]);a.B(x+w+3,y+1,5,1,p[3]);
            }
        }
        // Recurring hills interleaved with nearer headlands.
        for(int i=0;i<440;i+=2){
            int h=4+Wave(i*.047,2)+Wave(i*.21,1)+r.Next(3);
            a.B(i,36-h,2,h,p[5]);
        }
        if(z==4) {
            for(int n=0;n<2;n++){
                for(int x=-4;x<440;) {
                    int w=r.Next(4,14),h=r.Next(6,n==0?27:22);
                    if(Math.Abs(x-sun)<20)h/=2;
                    int c=n==0?p[5]:p[6];
                    a.B(x,36-h,w,h,c);a.B(x+2,34-h,w-3,2,c);
                    a.B(x,36-h,1,h,n==0?0xd858ae:0x3650ac);
                    if(r.Next(3)==0){a.B(x+3,31-h,1,4,c);a.P(x+3,30-h,0xffb344);}
                    for(int u=2;u<w-1;u+=3)for(int k=38-h;k<34;k+=3)if(r.Next(3)!=0)a.B(x+u,k,2,1,n==0?0xff84de:r.Next(2)==0?0x8670ff:0x50ecf2);
                    if(n==1&&w>7)a.B(x+w-2,36-h,1,h/2,0xff38bf);
                    x+=w+1;
                }
            }
        } else {
            for(int q=-1;q<=4;q++) {
                int x=14+q*108,y=31+r.Next(3),w=20+r.Next(10);
                a.E(x,36,w,36-y,p[6]);
                if(z==2) {
                    for(int j=0;j<12;j++){int xx=x+r.Next(-16,17),yy=y+r.Next(-16,1);
                        a.B(xx,yy,3,36-yy,p[6]);a.E(xx,yy,6,5,p[6]);a.E(xx-1,yy-2,6,3,p[7]);a.E(xx-2,yy-4,4,1,night?0x2b997b:0xb0d358);}
                    a.B(x-3,y-12,4,16,night?0x50c1cd:0xb4ffff);a.B(x-1,y-12,2,16,night?0x167177:0x5fd0d1);
                }
                for(int j=0;j<6;j++){int u=x+r.Next(-14,15);a.E(u,y+r.Next(2),6,2,p[7]);}
                if(z==0 && (q==0||q==2))Tower(a,x-4,y-1);
                if(z==0 && q==1) {
                    a.B(x-5,y-4,9,5,0xffe6be);a.B(x-6,y-6,11,3,0xd76a55);a.B(x-4,y-7,7,1,0xf07e53);
                    a.B(x-3,y-2,2,3,p[6]);a.B(x+1,y-2,2,2,p[6]);
                }
                if(z==1){Palm(a,x+3,y,13,p[6],p[7]);Palm(a,x-7,y,8,p[6],p[7]);}
                if(z==3)for(int j=-1;j<=1;j++){
                    int u=x+j*6,ht=r.Next(7,18);a.B(u,y-ht+5,6,ht-3,p[6]);
                    for(int k=1;k<=5;k++)a.B(u+3-k/2,y-ht+k,k,1,0x7667cf);
                    a.B(u+1,y-ht+5,2,ht-5,0x6555af);a.B(u+1,y-ht+5,1,4,0xc4adff);
                }
            }
        }
        if(night&&!omen) {
            Moon(a,p,sun,11);
            if(z==0) {
                a.B(123,29,2,2,0xffe578);a.B(119,29,2,2,0xffffbd);
                for(int i=0;i<16;i++) {
                    int x=13+i,h=i/5;
                    for(int j=-h;j<=h;j++) {
                        int y=15+j;
                        a.P(x,y,Mix(a.pixels[y*440+x],0xffe595,.7-i*.037));
                    }
                }
            }
        }
        for(int y=36;y<63;y++) {
            a.B(0,y,440,1,Mix(p[8],p[9],(y-36)/26.0));
            for(int i=0;i<26;i++){
                int x=r.Next(440);
                a.B(x,y,r.Next(3,17),1,Mix(p[8],p[9],(y-35+r.Next(-4,5))/26.0));
            }
        }
        a.B(0,36,440,1,Mix(p[10],p[8],.35));
        Pier(a);return a;
    }
    const int Ink=0x3a2940, Ivory=0xfff9ed, Shade=0xf2cba9, Gold=0xf8ac55;
    static void Tail(Canvas a,double t) {
        int x=21+Wave(t*2,1),y=34+Wave(t*2,1);
        for(int i=0;i<2;i++){
            int m=6-i*2,c=i==0?Ink:Ivory;
            a.L(32+i,36+i,23+i,36+i,c,m);
            a.L(23+i,36+i,x+i,y-2+i,c,m);
            a.L(x+i,y-2+i,x+i,y-5+i,c,m);
            a.E(x+3,y-5,3-i,3-i,c);
        }
        a.B(x+1,y-5,4,3,Gold);a.B(x+1,y-6,5,2,Gold);
        a.B(x+2,y-7,3,2,0xffcb79);
        a.B(x+2,y+1,4,2,Shade);
        a.B(25,39,6,2,Shade);a.B(28,37,2,4,Gold);
    }
    static void Hat(Canvas a,int y,int hat) {
        if(hat==11) {
            // Braided wheat and terracotta ribbon on a wide brim.
            a.B(32,y+1,20,6,0xeebd63);a.B(35,y,14,2,0xffdc85);
            a.B(31,y+4,22,3,0xcf583d);a.B(32,y+4,20,1,0xff9a59);
            a.B(23,y+7,38,4,Ink);a.B(24,y+8,36,2,0xeebd63);
            a.B(27,y+7,30,1,0xffeda2);a.B(29,y+10,26,1,0xb57339);
            for(int n=0;n<10;n++)a.B(27+n*3,y+9,1,1,0xb57339);
            a.L(32,y+7,22,y,Ink,2);
            for(int i=0;i<4;i++){
                int u=23+2*i;
                a.B(u,y+2*i-1,2,3,0xa25a32);a.B(u-1,y+2*i,2,2,0xffda65);
                a.B(u+2,y+2*i,2,2,0xffefa0);
            }
        }
        if(hat==12){
            const int navy=0x25447b,cream=0xfff5df;
            a.B(30,y-1,24,2,Ink);a.B(28,y,28,7,Ink);a.B(26,y+2,32,3,Ink);
            a.B(29,y+1,26,5,cream);a.B(27,y+3,30,2,cream);a.B(31,y,22,1,cream);
            a.B(29,y+5,26,2,0x98c9dc);a.B(30,y+6,24,3,navy);
            a.B(27,y+8,30,4,Ink);a.B(28,y+8,28,2,navy);
            a.B(28,y+8,28,1,0x679de3);a.B(33,y+9,18,1,0x182c50);
            a.B(31,y+6,23,1,0xffcf55);a.E(42,y+4,4,4,navy);a.E(42,y+4,3,3,0xc88b41);
            Star(a,42,y+4,0xffed8a,2);a.P(42,y+4,0xfffdea);
        }
        if(hat==13){
            const int gold=0xffcc43,edge=0xb5622e;
            a.B(32,y+2,20,6,Ink);a.B(33,y+3,18,5,0xc73049);
            for(int i=0;i<3;i++){
                int x=32+i*10,top=y-(i==1?2:0);
                for(int j=0;j<7;j++){
                    int w=1+j/2;
                    a.B(x-w-1,top+j,2*w+3,1,Ink);a.B(x-w,top+j,2*w+1,1,gold);
                    a.P(x-w,top+j,0xfff8ad);a.P(x+w,top+j,edge);
                }
                a.B(x-1,top-1,3,2,0xfff0a3);
            }
            a.B(28,y+6,29,5,Ink);a.B(29,y+6,27,4,gold);a.B(29,y+6,27,1,0xfff4a1);a.B(29,y+9,27,1,edge);
            for(int i=0;i<5;i++){a.B(31+i*5,y+7,2,2,0xf36953);}
            a.E(42,y+6,4,4,edge);a.E(42,y+6,3,3,0xfff9ab);a.E(42,y+6,2,3,0x21e2d2);
            a.B(41,y+4,2,2,Ivory);a.B(43,y+6,1,2,0x0f9793);
        }
    }
    static void Coat(Canvas a,int coat) {
        if(coat<8||coat>10)return;
        int main=coat==8?0xffca36:coat==9?0x307cd5:0x7845ce;
        int trim=coat==8?0xf4792a:coat==9?0xf5f9ff:0xffcf58;
        int shade=Mix(main,Ink,.3);
        a.B(28,29,20,11,Ink);a.B(26,33,21,8,Ink);
        a.B(29,30,18,8,main);a.B(27,34,15,5,main);a.B(28,38,12,2,shade);
        a.B(27,34,3,3,shade);a.B(43,32,3,2,trim);
        a.B(28,38,12,1,trim);a.B(36,32,1,6,shade);
        a.B(43,34,6,4,main);a.B(43,37,6,1,trim);
        if(coat==8){
            a.B(38,33,8,4,main);a.B(35,32,1,6,trim);a.B(36,33,2,2,Ivory);
            a.B(36,36,2,2,Ivory);a.B(29,35,4,1,trim);a.B(44,35,2,2,Ivory);
        }
        if(coat==9){
            a.L(30,30,36,36,trim,2);a.L(43,30,37,36,trim,2);
            a.B(35,34,3,5,0xff3947);a.B(45,34,2,2,0xffdf52);
        }
        if(coat==10){
            a.B(23,36,14,5,Ink);a.B(25,35,12,5,main);a.B(24,39,13,1,trim);
            Star(a,31,36,trim,2);a.P(27,37,Ivory);a.P(36,38,Ivory);
            a.B(38,33,3,3,trim);a.P(39,34,Ivory);a.P(43,34,trim);
        }
    }
    static void Scarf(Canvas a,int id,int move,double t) {
        int j=30+move;
        int c=id==14?0xee4153:id==15?0x28cfb0:id==16?0xf64d93:0xff5640;
        int d=Mix(c,Ink,.4),accent=id==16?0xff9949:Ivory;
        a.B(33,j-2,16,5,Ink);a.B(34,j-1,14,3,d);
        a.B(37,j,10,2,c);a.B(43,j+1,4,2,c);
        a.B(44,j+2,2,2,d);a.B(42,j+1,3,1,0xffb460);
        if(id<14||id>16) {
            a.B(29,j,7,4,Ink);a.B(27,j+1,5,4,Ink);a.B(28,j+2,4,2,c);a.B(30,j+1,5,2,c);
            return;
        }
        for(int i=0;i<15;i++){
            int u=35-i,v=j-1+Wave(t*3+i*.39,i*.14);
            a.B(u,v-1,1,6,Ink);a.B(u,v,1,4,c);a.P(u,v+3,d);
            if(i==9||i==12)a.B(u,v,1,4,accent);
            if(i==14){a.B(u-2,v,2,1,c);a.B(u-2,v+2,2,1,c);}
        }
        a.B(34,j,13,3,c);a.B(36,j+2,11,1,d);a.B(39,j,2,3,accent);
        a.B(44,j+3,3,2,c);
        if(id==16)Star(a,34,j+1,0xffed66,2);
    }
    static void Face(Canvas a,int y,bool bright,bool watch,bool blink,bool sleep,int level,bool fear) {
        const int blush=0xff8980;
        bool ready=bright||watch;
        int color=rankTint[level];
        for(int i=0;i<2;i++){
            int x=i==0?38:50;
            if(fear){
                a.E(x,y+16,3,3,0x593461);a.E(x,y+16,2,2,0xe7f8ff);
                a.B(x,y+15,2,3,0x260e32);a.B(x-1,y+20,2,2,0x65ccff);
            } else if(sleep||(!ready&&blink)){
                a.B(x-2,y+17,4,1,Ink);a.P(x+2,y+16,Ink);
            } else if(ready&&level==4) {
                // Hearts.
                a.B(x-3,y+14,7,4,Ink);a.B(x-2,y+17,5,2,Ink);a.B(x-1,y+19,3,1,Ink);
                a.B(x-2,y+13,2,3,Ink);a.B(x+1,y+13,2,3,Ink);
                a.B(x-2,y+14,2,3,color);a.B(x+1,y+14,2,3,color);
                a.B(x-1,y+15,3,3,color);a.P(x,y+18,color);a.P(x-2,y+15,Ivory);
            } else if(ready&&level>=2){
                a.E(x,y+16,3,3,Ink);
                if(level==2){
                    a.E(x,y+16,2,2,color);a.B(x,y+15,1,3,Ink);a.P(x+1,y+14,Ivory);
                } else {Star(a,x,y+16,color,2);a.P(x,y+16,Ivory);a.P(x+1,y+17,color);}
            } else if(ready&&level==1){
                a.E(x,y+16,2,3,Ink);a.B(x-1,y+15,3,3,color);a.P(x,y+16,Ink);a.P(x+1,y+15,Ivory);
            } else if(bright){
                a.L(x-2,y+16,x,y+14,Ink,2);a.L(x,y+14,x+2,y+16,Ink,2);
            } else {
                a.B(x-1,y+14,3,5,Ink);a.B(x-2,y+15,4,3,Ink);
                a.P(x,y+15,0xffffff);a.P(x-1,y+17,0x9a6e54);
                if(watch)a.B(x-2,y+13,4,1,Ink);
            }
            if(!fear){a.B(i==0?32:51,y+19,3,1,blush);a.B(i==0?33:52,y+18,2,1,blush);}
        }
        a.B(43,y+17,2,1,0xb45750);
        if(fear) {
            a.B(41,y+20,6,1,Ink);a.B(41,y+21,1,2,Ink);a.B(46,y+21,1,2,Ink);a.B(42,y+21,4,1,0x98628d);
            for(int i=0;i<3;i++)a.B(30+i*2,y+13,1,3,0x4e628c);
        }else if(bright){
            a.B(42,y+18,4,3,Ink);a.B(43,y+20,2,1,blush);
        }else if(watch){
            a.B(43,y+19,2,2,Ink);
        }else {a.B(43,y+18,2,1,Ink);a.B(41,y+19,2,1,Ink);a.B(45,y+19,2,1,Ink);}
        a.B(27,y+17,4,1,Ink);a.B(26,y+20,4,1,Ink);
        a.B(55,y+17,4,1,Ink);a.B(55,y+20,4,1,Ink);
    }
    static void Head(Canvas a,int y,bool bright,bool blink,bool sleep,bool watch,int level,bool fear,int cap) {
        const int blush=0xff8980, hat=0xf4ae43, hatDark=0xb56b35, hatLight=0xffdc70;
        // Puffs of cream fur, translucent pink ears and marmalade spots.
        a.E(42,y+15,14,10,Ink);a.B(29,y+6,26,9,Ink);
        a.E(42,y+15,13,9,Ivory);a.B(30,y+7,24,10,Ivory);
        a.B(29,y+14,2,5,Shade);a.B(30,y+18,2,3,Shade);
        a.B(31,y+20,2,2,Shade);a.B(33,y+21,2,2,Shade);
        a.B(35,y+22,4,1,Shade);a.B(39,y+23,7,1,Shade);
        a.B(30,y+10,6,4,Gold);a.B(29,y+12,4,3,Gold);a.B(31,y+12,4,2,Gold);
        a.B(30,y+15,3,1,0xffb867);a.B(32,y+10,2,3,0xe89140);
        a.B(49,y+10,5,3,Gold);a.B(52,y+12,2,2,Gold);
        if(cap<11||cap>13){
        // Hat crown.
        a.B(32,y+2,20,7,Ink);a.B(34,y,16,4,Ink);a.B(36,y-1,12,2,Ink);
        a.B(33,y+3,18,5,hat);a.B(35,y+1,14,4,hatLight);a.B(37,y,10,1,hatLight);
        a.B(34,y+2,2,3,hatLight);a.B(47,y+2,3,3,hat);a.B(49,y+3,2,2,hatDark);
        a.B(37,y+1,5,1,0xfff59e);a.B(43,y+2,2,1,hat);a.P(36,y+3,hat);a.P(41,y+3,hat);
        a.B(33,y+5,18,3,0x9f3944);a.B(35,y+5,13,2,0xee5147);a.B(36,y+5,5,1,0xff8463);
        }
        // Ears peeking through the hat.
        for(int i=0;i<2;i++){
            int x=i==0?29:54,s=i==0?1:-1;
            for(int j=0;j<8;j++){
                a.B(i==0?x-1:x-j,y+j,j+2,1,Ink);
                if(j>1)a.B(i==0?x:x-j+1,y+j,j,1,Ivory);
                if(j>3)a.B(i==0?x+1:x-j+2,y+j,j-3,1,blush);
            }
            a.B(x-s,y+1,1,5,Ink);
        }
        if(cap<11||cap>13){
        // Curved straw brim.
        a.B(25,y+8,34,3,Ink);a.B(27,y+7,30,5,Ink);a.B(30,y+6,24,7,Ink);
        a.B(26,y+9,32,1,hat);a.B(28,y+8,28,3,hat);a.B(31,y+7,22,5,hatDark);
        a.B(28,y+8,28,2,hatLight);a.B(31,y+7,22,2,hatLight);a.B(29,y+10,26,1,hat);
        a.B(29,y+8,7,1,0xfff0a3);a.B(38,y+7,8,1,0xfff0a3);
        for(int i=0;i<6;i++) a.B(32+i*4,y+9,2,1,hat);
        a.B(32,y+12,20,1,Shade);a.B(34,y+11,17,1,hat);
        // Little blue flower.
        a.B(30,y+4,3,6,0x316384);a.B(29,y+5,5,4,0x316384);
        a.B(31,y+4,1,5,0x81f0e7);a.B(29,y+6,5,2,0x59d5d9);a.B(31,y+6,2,2,0xfff4a3);
        } else Hat(a,y,cap);
        Face(a,y,bright,watch,blink,sleep,level,fear);
    }
    static void Cat(Canvas a,double t,int phase,int bob,bool watch,int level,bool fear,int[] gear) {
        bool excited=phase==1||phase==2,sleep=phase==3;
        int move=excited||watch?bob:Wave(t*2.5,.72);
        Tail(a,t);
        a.E(39,34,10,8,Ink);a.E(39,34,9,7,Ivory);
        a.E(36,36,7,6,Ink);a.E(36,36,6,5,Shade);a.E(36,35,6,5,Ivory);
        a.B(39,36,5,5,Ivory);
        a.B(30,35,3,3,Gold);a.B(31,37,4,2,Gold);
        a.B(33,39,3,2,Shade);
        int coat=Item(gear,0);
        Coat(a,coat);
        // Rear foot and tiny toes.
        a.B(38,37,7,5,Ink);a.B(39,36,5,6,Ink);a.B(39,37,5,4,Shade);
        a.B(39,37,5,3,Ivory);a.B(41,39,1,2,Shade);
        a.B(44,35,7,7,Ink);a.B(45,35,5,6,Ivory);a.B(45,40,5,1,Shade);
        a.P(47,39,Shade);
        if(coat>=8&&coat<=10){
            move=Math.Max(-2,move-1);
            a.B(45,35,5,2,coat==8?0xffca36:coat==9?0x307cd5:0x7845ce);
            a.B(45,37,5,1,coat==8?0xf4792a:coat==9?0xf5f9ff:0xffcf58);
        }
        Scarf(a,Item(gear,2),move,t);
        Head(a,5+move,excited,(t%4.1<.115&&t>.2),sleep,watch,level,fear,Item(gear,1));
        if(fear) {
            int n=Wave(t*30,1);
            a.L(24+n,15,22+n,21,0x9df2ff);a.L(20+n,15,18+n,20,0x9df2ff);
            a.L(61+n,15,63+n,21,0x9df2ff);a.L(65+n,15,67+n,20,0x9df2ff);
        }
    }
    static void SmallFish(Canvas a,int x,int y,int s,int c,int light,int tick) {
        a.B(x-3,y-1,7,3,c);a.B(x-2,y-2,4,1,c);a.B(x-2,y+2,4,1,c);
        a.B(x+s*3,y,2,1,c);
        a.B(x-4*s,y-1,1,3,c);a.B(x-5*s,y-2+tick,1,5,c);a.B(x-6*s,y-2+tick,1,5,c);
        a.B(x-1,y+1,4,1,light);a.P(x+2*s,y-1,0x203252);a.B(x-1,y-2,2,1,light);
    }
    static void Warning(Canvas a,int x,int y,int rarity,bool hook,int hue) {
        int count=rarity==4?3:rarity>=2?2:1;
        for(int i=0;i<count;i++) {
            int u=x+i*8,v=y+(i==1?-1:1);
            if(hook){
                a.B(u,v,6,10,Ink);a.B(u,v+10,6,5,Ink);
                a.B(u+1,v+1,4,6,hue);a.B(u+2,v+7,2,2,hue);
                a.B(u+1,v+11,4,3,hue);a.B(u+1,v+1,1,4,Ivory);
            } else {
                a.B(u,v+1,8,5,Ink);a.B(u+1,v,6,7,Ink);a.B(u+2,v+6,4,7,Ink);
                a.B(u+2,v+1,4,2,hue);a.B(u+1,v+2,2,2,hue);
                a.B(u+5,v+2,2,3,hue);a.B(u+4,v+4,2,2,hue);
                a.B(u+3,v+5,2,3,hue);a.B(u+3,v+10,2,2,hue);
                a.P(u+2,v+1,Ivory);
            }
        }
    }
    static void Alert(Canvas a,double t,int level,int fx,int fy,double force,bool pull) {
        int c=rankTint[level];
        int drops=3+level*3+(pull?5:0);
        for(int i=0;i<drops;i++) {
            double u=(t*(1.3+level*.29)+i*.31)%1;
            int side=i%2==0?1:-1;
            int xx=fx+side*(4+(int)(u*(7+i%7+level)));
            int yy=fy-(int)(Math.Sin(u*Math.PI)*((3+i%6+level*3)*force+1));
            a.B(xx,yy,2,2,c);a.P(xx,yy-1,0xffffff);
            if(level>1&&i%3==0)a.B(xx+1,yy+1,1,3,c);
        }
        if(level>=1) {
            for(int i=0;i<2+level;i++) {
                int xx=fx+Wave(i*1.7+t*2,15),yy=fy-5-Wave(i*2+t*4,9);
                Star(a,xx,yy,c,i%2+1);a.P(xx,yy,0xffffff);
            }
        }
        if(level>=3){
            for(int side=-1;side<=1;side+=2) {
                int n=Wave(t*17+side,2),x=fx+side*13+n,y=fy-12-Wave(4*t,2);
                for(int i=0;i<2;i++){
                    int v=i==0?2:1,k=i==0?Ink:c;
                    a.L(x,y-7,x-side*4,y,k,v);a.B(x-(side<0?0:4),y,5,v,k);
                    a.L(x,y,x-side*4,y+6,k,v);
                }
            }
        }
    }
    static void Tackle(Canvas a,double t,int phase,int bob,double progress,int[] p,int level,int rod,bool omen) {
        bool pull=phase==1,win=phase==2,idle=phase==3,watch=phase==0&&progress>0;
        int hue=rankTint[level];
        double force=pull?1:watch?.25+progress*.55:0;
        double rate=8.0+level*3.6;
        int shake=Wave(t*rate,force*(1+level*1.4));
        int x=53,y=34+bob,tx=idle?92:win?75:pull?90+shake/2:93+shake/2;
        int ty=idle?28:win?4:pull?17+shake+level:10+bob+shake+(int)(force*level*2);
        int fx=win?tx+Wave(t*4,5):idle?101:109+Wave(t*1.4,2)+Wave(t*rate*.73,level*force);
        int fy=win?26+bob:pull?47+Wave(t*rate,1+level*.7):44+Wave(t*3,1)+shake/2;
        int px=x,py=y;
        int core=rod==17?0x89c756:rod==18?0xff6573:rod==19?0x7953d8:0xffcc66;
        int join=rod==17?0x285935:rod==18?0xffc7a5:rod==19?0x5ef7ff:0xe56137;
        int reel=rod==17?0xb9ec67:rod==18?0x39ddd3:rod==19?0xaffcff:0x437996;
        int stroke=rod>=17?3:2;
        a.L(48,y+3,x+1,y,Ink,3);
        for(int n=1;n<=10;n++){
            double v=n/10.0;
            int xx=x+(tx-x)*n/10,yy=(int)Math.Round(y+(ty-y)*v-(win?3:4+force*(3+level))*Math.Sin(v*Math.PI));
            if(level>=2&&force>0&&n>=6){
                int d=2+(int)(force*level);
                a.L(px,py+d,xx,yy+d,hue);a.L(px,py-d,xx,yy-d,hue);
            }
            a.L(px,py,xx,yy,Ink,stroke);
            a.L(px,py,xx,yy,n%3==0?join:core,stroke-1);
            if(rod==18&&(n==4||n==8)){
                a.L(xx,yy,xx-2,yy-4,0xff6573,2);
                a.B(xx-3,yy-5,3,2,0xffb19b);
                a.B(xx,yy-4,2,3,0xff6573);
            }
            if(rod==17&&n%3==0)a.B(xx-1,yy-1,3,2,0xbbf769);
            if(rod==19&&n%4==1&&n>=4){
                Star(a,xx,yy-3,0x784abc,3);Star(a,xx,yy-3,0xffe274,2);a.P(xx,yy-3,Ivory);
            }
            px=xx;py=yy;
        }
        a.B(tx-1,ty,3,3,Ink);a.P(tx,ty+1,0xfff3cf);
        if(rod==19) {
            Star(a,tx,ty,Ink,4);Star(a,tx,ty,0xffc741,3);a.P(tx,ty,Ivory);
        }
        a.E(57,y+2,3,3,Ink);a.E(57,y+2,2,2,reel);a.E(57,y+2,1,1,0xccf9f0);a.P(57,y+2,Ink);
        a.E(50,y,4,3,Ink);a.E(50,y,3,2,Shade);a.B(48,y-2,5,3,Ivory);a.B(48,y+1,4,1,Ivory);
        a.P(52,y,Shade);
        px=tx;py=ty+2;
        for(int j=3;j<fy-ty;j++) {
            double v=j/(double)(fy-ty);
            int u=tx+(int)Math.Round((fx-tx)*v+Math.Sin(v*3.14)*(idle?2:win?.7:pull?1:3));
            a.L(px+1,py,u+1,j+ty,0x426683);a.L(px,py,u,j+ty,force>0?hue:rod==19?join:0xf8ffff);
            px=u;py=j+ty;
        }
        if(!win) {
            for(int i=0;i<2+(int)(force*2);i++){
                int w=5+((int)(t*(9+force*10))+i*6)%14;
                int col=Mix(force>0?hue:p[10],p[8],(w-5)/17.0);
                a.B(fx-w,fy+1,4,1,col);a.B(fx+w-3,fy+1,4,1,col);
                a.B(fx-w+2,fy+2,5,1,col);a.B(fx+w-6,fy+2,5,1,col);a.B(fx-4,fy+3,9,1,col);
            }
        }
        if(watch||pull){
            Alert(a,t,level,fx,fy,force,pull);
            Warning(a,61,3+Wave(t*5,1),level,pull,hue);
        }
        a.B(fx-1,fy-7,3,5,Ink);a.B(fx-2,fy-4,5,6,Ink);a.B(fx-3,fy-3,7,4,Ink);
        a.B(fx,fy-6,1,4,0xff623d);a.B(fx-1,fy-4,3,2,0xff3b2c);a.B(fx-2,fy-3,5,2,0xff3b2c);
        a.P(fx-1,fy-3,Ivory);a.B(fx-2,fy-1,5,2,Ivory);
        if(win) {
            for(int i=0;i<6;i++) {
                int u=fx+(i%2==0?1:-1)*(6+i*2),v=fy-10+i*4+Wave(t*5+i,1);
                Star(a,u,v,omen?0xff4731:hue,2+Wave(t*4+i,1));a.P(u,v,Ivory);
            }
            a.B(fx,fy+2,1,4,Ink);a.B(fx-2,fy+5,2,1,Ink);a.B(fx-3,fy+3,1,2,Ink);
        }
        if(idle) {
            for(int i=0;i<2;i++){
                int u=61+i*7,v=11-i*6+Wave(t*2,1);
                a.B(u,v,5,1,Ink);a.L(u+4,v,u,v+4,Ink);a.B(u,v+4,5,1,Ink);
            }
        }
    }
    public static void Coast(Graphics g,Rectangle box,double time,int zone,int phase,double progress) {
        // The original overload receives elapsed wait, not a bite signal.
        Coast(g,box,time,zone,phase,0,false,0,null,false);
    }
    public static void Coast(Graphics g,Rectangle box,double time,int zone,int phase,double progress,bool night,int rarity,int[] gear,bool omen) {
        int z=Math.Max(0,Math.Min(4,zone)),level=Math.Max(0,Math.Min(4,rarity));
        progress=Math.Max(0,Math.Min(1,progress));
        if(omen)z=3;
        int cache=omen?10:night?z+5:z;
        Canvas a=coast;
        int[] p=omen?redSea:night?evening[z]:zones[z];double t=time;
        if(coasts[cache]==null)coasts[cache]=CoastLayer(z,night,omen,p);
        Array.Copy(coasts[cache].pixels,a.pixels,a.pixels.Length);
        for(int i=0;i<94;i++){
            int x=(i*193+Wave(t*1.7+i,5))%440,y=37+(i*29)%26;
            int len=3+(i*7)%11;
            a.B(x,y,len,1,Mix(a.pixels[Math.Max(0,x)+440*y],p[10],.22+.21*Math.Sin(i*7+t*3)));
        }
        int sun=SunX(z,night,omen);
        for(int i=0;i<16;i++){
            int x=sun+Wave(t*1.6+i*1.4,6),y=37+i;
            int len=6+Wave(t*1.5+i*3.4,4);
            a.B(x-len,y,len*2,1,Mix(a.pixels[x+y*440],p[4],(16-i)/22.0));
        }
        for(int i=0;i<15;i++){
            int x=72+i*25%362,y=38+(i*17)%20;
            if(Math.Sin(t*2+i*7)>.69)Star(a,x,y,p[10],Math.Sin(t*2+i*7)>.96?2:1);
        }
        if(omen)Horror(a,t);
        else if(night)for(int i=0;i<9;i++){
            int x=61+i*34%380,y=5+(i*11)%18;
            if(Math.Cos(t*1.8+i)>.3)Star(a,x,y,p[10],1);
        }
        else for(int i=0;i<3;i++){
            int x=60+i*7+Wave(t*.25,6),y=7+(i*3)%7+Wave(t*1.7+i,1),k=Wave(t*5+i,1);
            a.L(x-2,y-k,x,y+1,0x495975);a.L(x,y+1,x+2,y-k,0x495975);
        }
        bool watch=phase==0&&progress>0;
        int bob=omen?Wave(t*29,1.75):phase==1?Wave(t*(9+level*3.1),.85+level*.25):phase==2?Wave(t*6,1):watch?Wave(t*(6+level*2),.7+.23*progress*level):Wave(t*2.5,.72);
        int tick=Wave(t*6,1);
        SmallFish(a,81+Wave(t*.9,10),55+Wave(t*1.9,2),Math.Cos(t*.9)>0?1:-1,0xffb351,0xffefb3,tick);
        SmallFish(a,126+Wave(t*.63,7)-(int)(Math.Min(1,progress)*11),56+Wave(t*2,2),-1,Mix(p[9],0x182c67,.7),p[10],-tick);
        for(int i=0;i<3;i++){
            int yy=54-(int)((t*6+4*i)%12);
            a.P(89+Wave(t*3+i,2),yy,p[10]);
        }
        Cat(a,t,phase,bob,watch,level,omen,gear);
        Tackle(a,t,phase,bob,progress,p,level,Item(gear,3),omen);
        a.Show(g,box);
    }
    // Tank palettes: surface, water, depths, backdrop, sand, shadow, crest, weeds, highlights, accent and bright tips.
    static readonly int[][] reef = {
        new int[]{0x23c7cb,0x0a6691,0x072953,0x0a4260,0xd59779,0x985670,0xffd88c,0x078780,0x71eeab,0xec5360,0xffab72},
        new int[]{0x5fb8ad,0x195f70,0x0c3444,0x134553,0xa89263,0x595549,0xf3d594,0x449873,0xbfe489,0xafa97a,0xffdf90},
        new int[]{0x4244a0,0x27205a,0x100f33,0x240f45,0x413476,0x211344,0x7663ac,0x3660a5,0x5eefe2,0xb649c5,0xff97df}
    };
    static void Rock(Canvas a,int x,int y,int w,int h,int dark,int top,Random rng) {
        int c=Mix(dark,top,.36);
        for(int j=h;j>=0;j--){
            int left=w*(h-j)/h/2,right=w*(h-j)/h/3;
            a.B(x-w+left,y-h+j,2*w-left-right,1,dark);
            if(j>0&&j<h*3/4)a.B(x-w+left+1,y-h+j,w-left/2,1,c);
            if(j<3)a.B(x-w+left,y-h+j,2*w-left-right-1,1,top);
        }
        for(int i=0;i<w;i++) {
            int u=x+rng.Next(-w/2,w/2+1),v=y-rng.Next(0,h);
            a.P(u,v,c);
        }
        a.B(x-w,y,w*2,1,dark);
    }
    static void Coral(Canvas a,int x,int y,int len,int dir,int rank,int c,int hi,Random r){
        int w=rank+1, xx=x+dir*len*2/3, yy=y-len;
        a.L(x,y,xx,yy,Mix(c,0x2c164a,.46),w+1);
        a.L(x,y,xx,yy,c,w);
        a.L(x,y,xx,yy,hi);
        if(rank==0){a.B(xx-1,yy-1,3,3,hi);a.P(xx,yy-2,0xffebbe);return;}
        int l2=len*2/3+r.Next(0,3);
        Coral(a,xx,yy,l2,0,rank-1,c,hi,r);
        int sign=dir==0?(r.Next(2)==0?-1:1):dir;
        Coral(a,xx,yy+1,l2,sign,rank-1,c,hi,r);
        if(rank>=2)Coral(a,(xx+x)/2,yy+len/3,l2/2+3,-sign,rank-1,c,hi,r);
    }
    static void Kelp(Canvas a,int x,int y,int h,int c,int hi,Random rng) {
        int k=rng.Next(0,8);
        for(int i=0;i<h;i++){
            int u=x+Wave(i*.19+k,3);
            a.B(u,y-i,2,1,c);a.P(u,y-i,hi);
            if(i%7!=2)continue;
            int side=i%2==1?1:-1;
            for(int j=0;j<9;j++){
                int w=j==0||j==8?1:j==1||j==7?2:3;
                a.B(u+side*j,y-i-j/2-w,w,w+1,c);
                a.P(u+side*j,y-i-j/2-w,hi);
            }
        }
    }
    static void Pillar(Canvas a,int x,int y,int h,bool cap,int[] p,Random r) {
        int shadow=0x244353,stone=0x628481,pale=0xb2b582,lit=0xe4d896;
        a.B(x-8,y-h,17,h,shadow);a.B(x-6,y-h,12,h,stone);
        for(int i=0;i<3;i++) {
            a.B(x-6+i*4,y-h,2,h,pale);
            a.B(x-6+i*4,y-h,1,h,lit);
        }
        for(int k=0;k<3;k++){
            int u=x+r.Next(-5,3),v=y-r.Next(5,h-3);
            a.L(u,v,u+3,v+3,shadow);a.L(u+3,v+3,u+2,v+5,shadow);
        }
        for(int i=0;i<25;i++)a.P(x+r.Next(-5,5),y-r.Next(2,h),stone);
        for(int i=0;i<(cap?2:1);i++){
            int top=i==0?y-5:y-h;
            a.B(x-12,top,25,7,shadow);a.B(x-11,top,20,5,stone);a.B(x-9,top+1,15,3,pale);
            a.B(x-12,top,24,2,lit);a.B(x-9,top+5,18,1,pale);
        }
        for(int i=0;i<9;i++){
            int u=x+r.Next(-8,8);a.B(u,y-h-1,4,r.Next(2,5),p[7]);a.B(u,y-h-1,3,1,p[8]);
        }
    }
    static void Chest(Canvas a,int x,int y) {
        const int k=0x392937, br=0x854343, hi=0xffb949;
        a.B(x,y-8,25,12,k);a.B(x+1,y-7,23,10,br);a.B(x+1,y-6,23,3,0xc06c42);
        a.B(x+2,y-3,21,1,0x592f44);a.B(x+2,y+1,21,1,0x592f44);
        for(int i=0;i<2;i++) {
            int u=x+1+20*i;
            a.B(u,y-7,3,10,hi);a.B(u+2,y-7,1,10,0xb86730);a.P(u+1,y-5,k);a.P(u+1,y+1,k);
        }
        a.B(x+10,y-7,5,6,hi);a.B(x+11,y-5,3,2,k);a.P(x+12,y-3,k);
        a.B(x,y-17,24,8,k);a.B(x+1,y-18,22,2,k);
        a.B(x+1,y-16,22,2,hi);a.B(x+2,y-14,20,4,br);
        for(int i=0;i<7;i++){
            int u=x+3+i*3,v=y-9-i%3;a.B(u-1,v,4,2,0xe79522);a.B(u-1,v,3,1,0xffed69);
        }
        Star(a,x+7,y-11,0xfffcad,3);Star(a,x+18,y-10,0xfff286,2);
    }
    static void Crystal(Canvas a,int x,int y,int h,int c,int glow) {
        int k=h/5;
        for(int i=0;i<h;i++){
            int w=Math.Min(k,(i+1)/2);
            a.B(x-w,y-h+i,2*w+1,1,Mix(c,0x140d38,.60));
            a.B(x-w,y-h+i,w,1,Mix(glow,c,i/(double)h));
            a.P(x-w,y-h+i,glow);
            if(i<=2*k)a.P(x+w,y-h+i,glow);
            if(i>=k)a.P(x+1,y-h+i,c);
        }
        Star(a,x,y-h,glow,2);
    }
    static Canvas TankLayer(int z) {
        int[] p=reef[z];Random r=new Random(53+z);
        Canvas a=new Canvas(406,150);
        for(int y=0;y<150;y++)for(int x=0;x<406;x++){
            int c=y<47?Mix(p[0],p[1],Math.Sqrt(y/47.0)):Mix(p[1],p[2],(y-47)/65.0);
            double v=x+y*.43;
            double s=(v%121);
            double rays=s<15?.13:s<22?.035:s<25?.155:s>56&&s<81?.06:s>83&&s<90?.05:0;
            if((x+y*.51)%83<12)rays+=.075;
            double g=Math.Cos(x*.029+y*.012)*.038;
            a.P(x,y,Mix(c,p[8],(g+rays)*(145-y)/145));
        }
        // Far reef and broad dunes.
        for(int i=0;i<43;i++){
            int x=i*10,h=r.Next(10,28)+Math.Abs(x-200)/18;
            int dark=Mix(p[2],p[3],.55);
            a.E(x,130,r.Next(15,31),h,dark);
            if(i%3==0)Kelp(a,x,120,r.Next(18,43),dark,p[3],r);
        }
        if(z==1) {
            for(int i=0;i<6;i++){
                int x=94+i*37,h=39+Wave(i*.53,16);
                a.B(x,124-h,13,h,p[3]);a.B(x-4,124-h,21,7,p[3]);
                if(i>1&&i<5){a.B(x-24,124-h,34,4,p[3]);a.B(x-25,126-h,8,6,p[3]);}
            }
            Pillar(a,23,133,84,true,p,r);Pillar(a,54,127,38,false,p,r);
            Pillar(a,367,123,52,true,p,r);Pillar(a,394,128,68,true,p,r);
        }
        for(int i=0;i<406;i+=3) {
            int baseY=124+Wave(i*.036,4)+Wave(i*.091,2)+r.Next(2);
            a.B(i,baseY,3,34,Mix(p[3],p[4],.46));
            a.B(i,baseY+4,3,34,p[4]);a.B(i,baseY+4,3,1,p[6]);
        }
        for(int i=0;i<84;i++){
            int x=r.Next(406),y=r.Next(134,149);
            a.B(x,y,r.Next(4,21),1,Mix(p[5],p[4],.56));a.B(x+2,y-1,r.Next(3,11),1,Mix(p[6],p[4],.72));
        }
        for(int i=0;i<330;i++) {
            int x=r.Next(406),y=r.Next(132,149),w=r.Next(1,4);
            a.B(x,y,w,1,r.Next(2)==0?p[5]:p[6]);
        }
        for(int j=0;j<2;j++) {
            int x=j==0?12:394,s=j==0?1:-1;
            for(int i=0;i<7;i++){
                int u=x+s*r.Next(3,46);
                Kelp(a,u,136,r.Next(27,z==1?48:79),Mix(p[7],p[2],.6),p[7],r);
            }
            if(z==0) {
                Coral(a,x+s*26,134,j==0?15:20,-s,3,p[9],p[10],r);
                Coral(a,x+s*53,132,10,s,2,0x9957b3,0xf3a5cc,r);
            } else if(z==2){
                for(int i=0;i<8;i++)Crystal(a,x+s*i*7,135,r.Next(18,58),i%2==0?p[9]:p[7],i%2==0?p[10]:p[8]);
            }
            for(int i=0;i<5;i++) {
                int u=x+s*i*12;
                Rock(a,u,r.Next(138,146),r.Next(8,18),r.Next(8,19),p[2],Mix(p[7],p[3],.7),r);
            }
            for(int i=0;i<3;i++)Kelp(a,x+s*(i*10+2),143,r.Next(19,42),p[7],p[8],r);
            if(z==0){
                for(int i=0;i<4;i++) {
                    int u=x+s*(38+i*4),h=r.Next(8,18);
                    a.B(u-2,142-h,5,h,0xeb7c3d);a.B(u-2,142-h,2,h,0xffc250);
                    a.B(u-3,141-h,7,3,0xffd862);a.B(u-2,142-h,5,1,0xac4d54);
                }
            }
            if(z==2)Coral(a,x+s*46,140,11,s,2,0x663cba,0xff75dd,r);
        }
        if(z==1)Chest(a,306,135);
        for(int i=0;i<8;i++) {
            int x=r.Next(75,298),y=r.Next(135,145);
            Rock(a,x,y,r.Next(2,6),r.Next(2,5),p[5],p[6],r);
        }
        // Seashell, starfish, and dark foreground leaves.
        int star=z==2?0xf85dc9:0xfb6d45;
        for(int i=0;i<5;i++) {
            a.L(114,138,114+Wave(i*1.257,6),138-Wave(i*1.257+1.57,5),star,2);
        }
        a.P(115,137,0xffdda0);a.P(112,139,0xffdda0);
        a.E(264,137,6,2,p[5]);a.E(264,135,5,3,p[10]);a.B(259,136,11,2,p[6]);
        for(int i=0;i<3;i++)a.L(263+i,136,261+i*3,133,p[6]);
        for(int i=0;i<30;i++){
            int x=r.Next(85)+(i%2==0?0:321);
            a.E(x,151,r.Next(5,12),r.Next(4,12),p[2]);
        }
        return a;
    }
    public static void Tank(Graphics g,Rectangle box,double time,int theme) {
        int z=Math.Max(0,Math.Min(2,theme));double t=time;
        if(tanks[z]==null)tanks[z]=TankLayer(z);
        Canvas a=tank;Array.Copy(tanks[z].pixels,a.pixels,a.pixels.Length);
        int[] p=reef[z];
        for(int i=0;i<71;i++) {
            int x=i*47%406+Wave(t*1.8+i,6),y=1+(i*17)%8+Wave(t*2+i,1);
            a.B(x,y,9+Wave(t*2+i,6),1,Mix(p[0],p[8],.35+Math.Sin(t*2+i)*.3));
        }
        int shine=Mix(0xffffff,p[8],.45);
        for(int i=0;i<44;i++){
            int x=(i*163)%390+Wave(t*.5+i,6)+7,y=(int)(116-(t*3+i*37)%116);
            if(Math.Sin(t*1.7+i*.8)>.1)a.P(x,y,Mix(p[0],shine,.48));
        }
        for(int i=0;i<22;i++){
            int x=18+(i%5)*91+Wave(t*1.7+i*9,4)+i%7-3;
            int y=(int)(133-(t*(9+i%4)+i*61)%140);
            int c=Mix(p[8],p[0],.44);
            if(i%3==0) {
                a.B(x-1,y-2,3,1,c);a.B(x-1,y+2,3,1,c);a.B(x-2,y-1,1,3,c);a.B(x+2,y-1,1,3,c);
                a.P(x-1,y-1,shine);
            } else if(i%2==1) {
                a.P(x,y-1,c);a.P(x-1,y,shine);a.P(x+1,y,c);a.P(x,y+1,c);
            } else a.B(x,y,1,2,shine);
        }
        for(int j=0;j<2;j++)for(int i=0;i<8;i++){
            int u=(j==1?346:4)+i*8;
            int last=u,h=9+(i*11)%18;
            for(int k=0;k<h;k++){
                int x=u+Wave(k*.21+i+t*1.7,k*.24);
                int c=Mix(p[7],p[2],.36);
                int w=(int)(Math.Sin(k*3.14/h)*3)+1;
                a.B(Math.Min(x,last)-w/2,151-k,w+Math.Abs(x-last),2,c);
                a.P(x-w/2,151-k,p[7]);last=x;
            }
        }
        a.Show(g,box);
    }
}}

