using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tide {
public static class Loot {
    public static readonly string[] Slots = { "外套", "帽子", "围巾", "鱼竿" };
    public static readonly string[] Names = {
        "破皮靴","空罐头","旧轮胎","漂流瓶",
        "海蓝石","玫瑰晶","紫星簇","太阳之心",
        "柠檬雨衣","水手外套","星云斗篷",
        "麦穗草帽","蓝鲸船帽","潮汐王冠",
        "红豆围巾","薄荷围巾","晚霞披巾",
        "青竹竿","珊瑚竿","星轨竿"
    };
    public static readonly string[] Lore = {
        "小螃蟹刚搬走，还留着一把沙子。","鱼吃完了，罐底还沾着猫爪印。",
        "寄居蟹曾用它办过一场环岛赛。","纸条上画着一条没钓到的大鱼。",
        "对着阳光看，里面有一片小小的海。","藏在贝壳里的玫瑰，永远不会凋谢。",
        "夜深时，晶尖会长出新的星星。","落日沉入海底后留下的一点余温。",
        "下雨天，连胡须都是干的。","白领巾上沾着远航时的海盐。",
        "翻起衣角，就能看见整条银河。","帽檐下藏着午睡用的一小片树荫。",
        "老船长把认路的窍门缝在帽子里。","每朵浪花都会向它低头致意。",
        "奶奶织的围巾，闻起来像红豆汤。","系紧一点，海风也带上薄荷味。",
        "用晚霞最柔软的部分织成。","竿尖那片嫩叶始终舍不得掉。",
        "潮水退去后，竿身开出粉色的花。","轻轻一甩，星星便排成了一条线。"
    };
    public static readonly int[] Prices = { 2,3,4,6, 50,180,560,1500, 60,170,420, 80,210,520, 50,160,400, 100,260,700 };
    public static readonly int[] Ranks = { 0,0,0,0, 1,2,3,4, 1,2,3, 1,2,3, 1,2,3, 1,2,4 };
    static readonly string[] props = {
        "退役的小蟹屋","空空如也","还能滚两圈","来自远方",
        "海色宝石","花瓣切面","星光结晶","凝固的日落",
        "手动上钩 +3%","手动上钩 +5%","手动上钩 +7%",
        "稀有及以上 +2%","稀有及以上 +4%","稀有及以上 +6%",
        "自动上钩 +4%","自动上钩 +7%","自动上钩 +10%",
        "等待时间 -8%","等待时间 -14%","等待时间 -20%"
    };
    public static int Slot(int id) { return id < 8 || id >= 20 ? -1 : (id-8)/3; }
    public static string Bonus(int id) { return id>=0 && id<props.Length ? props[id] : ""; }

    const int N = 44, Ink = 0x0B142D, Snow = 0xFFF9E5, Gold = 0xFFCC43, Lemon = 0xFFEE88;
    const int Ocean = 0x25447B, Aqua = 0x21E2D2, Ice = 0xBAFFF5, Grape = 0x7845CE;
    // Each item uses a common crop for all four glint or sway frames.
    static readonly Bitmap[,] sprites = new Bitmap[20,4];
    public static void Draw(Graphics g,int id,RectangleF box,double time) {
        if(id<0 || id>=20 || box.Width<=0 || box.Height<=0)return;
        int phase = (int)Math.Floor(time*(id>=17?5:3.5)+id*1.43)&3;
        if(sprites[id,0]==null) {
            int frames=id>=4 ? 4 : 1;
            var make=new Icon[4];
            Rectangle crop=Rectangle.Empty;
            for(int j=0;j<frames;j++) {
                make[j]=new Icon(id,j);
                var b=make[j].Bounds();
                crop=j==0? b:Rectangle.Union(crop,b);
            }
            for(int j=0;j<frames;j++)sprites[id,j]=make[j].Render(crop);
            for(int j=frames;j<4;j++)sprites[id,j]=sprites[id,0];
        }
        var sprite=sprites[id,phase];
        float k=Math.Min(box.Width/sprite.Width,box.Height/sprite.Height);
        int w=Math.Max(1,(int)Math.Round(sprite.Width*k)),h=Math.Max(1,(int)Math.Round(sprite.Height*k));
        var rect=new Rectangle((int)Math.Round(box.X+(box.Width-w)*0.5),(int)Math.Round(box.Y+(box.Height-h)*0.5),w,h);
        var interp=g.InterpolationMode;
        var offset=g.PixelOffsetMode;
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(sprite,rect,0,0,sprite.Width,sprite.Height,GraphicsUnit.Pixel);
        g.PixelOffsetMode=offset;
        g.InterpolationMode=interp;
    }

    sealed class Icon {
        readonly int[] pixels=new int[N*N];
        readonly int phase;
        public Icon(int id,int frame) {
            phase=frame;
            if(id<4) Junk(id);
            else if(id<8) Jewel(id);
            else if(id<11) Coat(id);
            else if(id<14) Hat(id);
            else if(id<17) Scarf(id);
            else Rod(id);
        }
        int Get(int x,int y){return x<0||x>=N||y<0||y>=N?0:pixels[x+y*N];}
        public Rectangle Bounds(){
            int l=N,t=N,r=0,b=0;
            for(int y=0;y<N;y++)for(int x=0;x<N;x++)if(Get(x,y)!=0) {
                l=Math.Min(l,x);t=Math.Min(t,y);r=Math.Max(r,x);b=Math.Max(b,y);
            }
            return Rectangle.FromLTRB(l-2,t-2,r+3,b+3);
        }
        public Bitmap Render(Rectangle rect) {
            var image=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppPArgb);
            int[] data=new int[rect.Width*rect.Height];
            for(int y=rect.Top;y<rect.Bottom;y++)for(int x=rect.Left;x<rect.Right;x++){
                int c=Get(x,y);
                if(c==0 && (Get(x-1,y)|Get(x+1,y)|Get(x,y-1)|Get(x,y+1))!=0)c=Ink;
                if(c!=0)data[(y-rect.Top)*rect.Width+x-rect.Left]=c|unchecked((int)0xFF000000);
            }
            var dst=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.WriteOnly,image.PixelFormat);
            Marshal.Copy(data,0,dst.Scan0,data.Length);image.UnlockBits(dst);
            return image;
        }
        void Put(int x,int y,int c){if(x>=0&&x<N&&y>=0&&y<N)pixels[x+y*N]=c;}
        void L(int c,params int[] pts){
            for(int j=0;j+3<pts.Length;j+=2) {
                int x=pts[j],y=pts[j+1],u=pts[j+2]-x,v=pts[j+3]-y;
                int len=Math.Max(1,Math.Max(Math.Abs(u),Math.Abs(v)));
                for(int i=0;i<=len;i++)Put(x+(int)Math.Round(u*i/(double)len),y+(int)Math.Round(v*i/(double)len),c);
            }
        }
        void B(int c,int x,int y,int w,int h) {
            for(int i=y;i<y+h;i++)for(int j=x;j<x+w;j++)Put(j,i,c);
        }
        void E(int c,int x,int y,int w,int h) {
            for(int i=-h;i<=h;i++){
                int d=(int)((w+.44)*Math.Sqrt(1-i*i/((h+.36)*(h+.36))));
                B(c,x-d,y+i,2*d+1,1);
            }
        }
        void P(int c,params int[] p) {
            int lo=N,hi=0;
            for(int i=1;i<p.Length;i+=2){lo=Math.Min(lo,p[i]);hi=Math.Max(hi,p[i]);}
            int[] xs=new int[p.Length];
            for(int y=lo;y<=hi;y++){
                int n=0;
                for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2){
                    if((p[i+1]>y)==(p[j+1]>y))continue;
                    xs[n++]=(int)Math.Round(p[i]+(p[j]-p[i])*(y-p[i+1])/(double)(p[j+1]-p[i+1]));
                }
                Array.Sort(xs,0,n);
                for(int k=0;k<n;k+=2)B(c,xs[k],y,xs[k+1]-xs[k]+1,1);
            }
            L(c,p); L(c,p[p.Length-2],p[p.Length-1],p[0],p[1]);
        }
        void Star(int x,int y,int r,int c) {
            P(c,x,y-r,x+2,y-2,x+r,y-1,x+3,y+1,x+3,y+r-1,x,y+3,x-3,y+r-1,x-3,y+1,x-r,y-1,x-2,y-2);
            L(Lemon,x-2,y-1,x,y-3,x+2,y-1);B(Snow,x-1,y-1,2,2);
        }
        void Glint(int x,int y,int c,int alt=0) {
            int step=(phase+alt)&3;
            int r=step==2?3:step==0?0:1;
            L(c,x-r,y,x+r,y);L(c,x,y-r,x,y+r);Put(x,y,Snow);
            if(r==3)B(Snow,x-1,y-1,2,2);
        }
        void Junk(int id) {
            switch(id) {
            case 0:
                P(0x804642,9,8,25,7,25,19,21,21,23,24,34,24,39,28,39,34,9,34);
                P(0xBC6840,10,11,21,11,20,22,26,26,35,26,38,29,38,31,10,31);
                P(0xEC9760,11,12,15,12,15,26,11,29);
                B(0x572E3E,7,7,20,7);B(0xA45D40,7,7,19,5);B(0xE69652,8,7,16,2);
                B(0x492C3A,8,32,32,5);B(0x97513C,9,32,30,2);
                B(0,15,35,9,2);B(0,33,36,2,1);
                E(0x602F36,14,23,4,3);L(Gold,11,22,16,24);L(Gold,12,25,15,21);
                B(Lemon,29,26,5,1);B(0xFFEA8B,20,16,5,2);B(0xFFEA8B,19,20,5,2);
                L(0x67BB75,24,9,26,3,30,4,31,10,34,11);break;
            case 1:
                E(0x95B9C6,26,10,9,6);E(0x405873,26,11,7,4);
                E(0x63839A,21,34,13,4);B(0x7AA1B3,8,14,27,20);B(0xB5D5D5,10,15,20,19);
                P(0xC4443E,8,17,34,17,34,30,24,33,14,33,8,31);
                P(0xEF7653,10,17,28,17,28,31,17,32,10,30);
                E(0xBCCDD4,21,14,13,4);E(0x344462,21,14,11,3);
                L(Snow,9,13,15,11,26,11);L(Snow,10,34,15,35,26,35);
                E(Snow,23,25,6,3);P(Snow,18,25,14,22,14,28);Put(26,24,Ink);
                B(0xFFBC81,11,19,2,10);B(0xA45038,32,17,3,3);B(0xA45038,31,15,2,2);
                L(0xA45038,27,29,23,33,30,32);break;
            case 2:
                E(0x242C48,23,23,17,17);E(0x495574,20,21,15,16);
                E(0x8295A4,19,19,14,14);E(0x465373,20,22,14,14);
                E(0x161A31,20,21,9,10);E(0x61718B,22,23,8,8);E(0,23,24,7,7);
                for(int j=0;j<12;j++) {
                    double a=j*Math.PI/6;
                    int x=20+(int)(13*Math.Cos(a)),y=21+(int)(14*Math.Sin(a));
                    L(0x1E2842,x,y,x+(int)(3*Math.Cos(a+.9)),y+(int)(3*Math.Sin(a+.9)));
                }
                L(0xCCDADB,8,16,12,11,17,9);L(0x879396,8,20,8,22);
                L(0x57607A,18,36,25,37,30,35);L(0x57607A,34,14,37,20,37,23);
                L(0xA0845C,33,21,36,23,36,31,31,35);L(0x87CB7D,31,34,32,28,28,27);break;
            default:
                P(0x327D82,30,6,38,14,30,22,30,26,16,40,4,29,17,15,22,15);
                P(0x59B89D,30,8,35,13,23,25,16,36,5,29,18,16,22,16);
                P(0xB2F4CF,21,16,28,11,18,21,9,30,7,28,18,17);
                P(0x985439,30,9,36,3,41,8,35,14);
                L(0xFFC684,32,8,36,4,38,6);L(Ocean,28,8,36,16);
                L(Ice,28,7,37,16);L(Aqua,27,8,36,17);
                P(0xD38C54,9,28,22,17,28,23,15,35);
                P(0xFFE59D,10,27,21,18,26,23,14,33);
                L(0xA66147,15,25,18,28);L(0xC28653,18,23,21,26);
                E(0xE74847,21,22,2,2);L(Snow,9,24,15,18);break;
            }
        }
        void Jewel(int id) {
            switch(id){
            case 4:
                P(0x3751BE,4,16,12,7,31,7,39,16,22,37);
                P(0x36B8F6,4,16,12,7,31,7,39,16,22,25);
                P(0x10A0DB,4,16,12,16,22,37);
                P(0x58EFEA,12,16,30,16,22,37);
                P(0x2978F2,12,16,22,37,16,16);
                P(0x3978C8,23,8,30,16,31,8);
                P(Ice,12,7,22,7,13,16);
                P(Aqua,14,15,22,8,29,15);
                L(Snow,5,15,12,7,29,7);L(Ice,7,16,35,16);
                Glint(14,12,Snow);Glint(36,29,Aqua,2);break;
            case 5:
                P(0xBE306E,11,13,21,4,34,7,39,19,29,33,15,38,6,27);
                P(0xF85990,11,13,21,4,34,7,38,18,24,28,15,37,6,27);
                P(0xFD92BB,11,13,21,4,34,7,25,12);
                P(0xFFACB7,11,14,24,12,15,26,7,27);
                P(0xEF3283,26,12,34,8,38,18,30,23);
                P(0xF6799E,25,14,30,23,20,33,15,26);
                P(0x9B225D,21,34,31,24,38,20,29,32);
                P(0xFFDFC4,12,13,21,5,18,10,22,11);
                L(Snow,7,25,12,14,18,13);L(0xFFE6B0,16,28,25,14,30,23);
                Glint(17,12,Snow);Glint(34,34,0xFF8ECA,2);break;
            case 6:
                P(0x713AD3,16,35,27,18,39,14,37,26,28,36);
                P(0xCF82FC,26,20,39,14,35,22,27,31);L(Ice,27,20,37,15);
                P(0x9658EA,13,33,14,13,23,3,30,13,28,36);
                P(0xC898FF,14,13,23,3,21,16,17,33);
                P(0x6252D3,21,16,30,13,27,34,20,36);
                P(0x6842AC,13,35,5,22,5,12,14,16,21,34);
                P(0xEEA4FC,5,12,14,16,10,21,5,21);
                P(0xA466FE,11,21,14,16,21,33,16,34);
                P(0x595BBE,8,35,17,30,23,33,30,28,37,35,24,39,15,38);
                P(0xA77CFF,8,35,17,30,19,34,27,35,30,28,36,34,27,36,20,37);
                L(Snow,14,13,22,4);L(Ice,17,13,21,15,27,13);L(0xE6ACFF,21,16,21,27);
                Glint(23,13,Snow);Glint(35,8,Gold,2);Glint(12,30,Ice,1);break;
            default:
                for(int j=0;j<12;j++){
                    double a=j*Math.PI/6;
                    int x=22+(int)(14*Math.Cos(a)),y=22+(int)(14*Math.Sin(a));
                    int u=22+(int)(19*Math.Cos(a)),v=22+(int)(19*Math.Sin(a));
                    L(0xFA7536,x,y,u,v);L(Gold,x+1,y,u,v-1);
                }
                E(0xD83439,22,22,14,14);E(0xFF7F32,22,21,13,13);
                P(0xFFB12C,10,17,18,9,30,11,35,21,24,32,12,27);
                P(0xF05534,10,17,18,20,22,33,13,27);
                P(0xD53951,22,33,34,21,30,31);
                P(0xFFDC5D,11,17,18,10,29,11,24,14,18,20);
                E(Gold,23,21,8,8);
                P(0xFFF8A1,22,11,25,19,32,21,25,24,22,32,19,24,13,21,19,19);
                E(Snow,22,21,3,4);Glint(10,13,Snow);Glint(35,30,Lemon,2);break;
            }
        }
        void Coat(int id) {
            if(id==10){
                P(0x40296E,20,11,28,11,33,22,41,34,37,37,22,34,10,38,3,35,8,26,13,16);
                P(Grape,19,10,28,10,34,25,40,33,35,35,22,31,7,36,4,34,11,21);
                P(0xB26CF7,9,31,18,13,20,13,15,29);
                P(0x50359B,20,17,24,16,31,33,19,31,11,35);
                P(0x281F58,22,17,26,32,18,32);
                L(Gold,4,34,9,36,17,33,22,18,28,32,36,35,40,33);
                P(0x8E55F0,13,18,12,10,18,4,26,5,32,11,30,18,22,22);
                P(0x4A2778,14,13,18,8,25,8,30,13,28,17,22,20,15,17);
                L(0xDC98FF,14,10,18,6,25,6,29,10);L(Gold,13,15,21,20,30,16);
                Star(22,21,5,Gold);Glint(12,25,Snow);Glint(30,28,Ice,2);Glint(37,12,Gold,1);
                return;
            }
            bool rain=id==8;
            int body=rain?0xFFCA36:0x307CD5, shade=rain?0xE58121:0x17418F, light=rain?0xFFE98C:0x64C1F8;
            if(rain){
                E(shade,22,13,11,10);E(body,22,12,11,9);E(0xAC561D,22,14,8,6);
                L(Lemon,13,10,18,5,25,5,29,8);
            }
            for(int side=0;side<2;side++){
                int d=side==0?-1:1;
                P(shade,22+d*6,12,22+d*13,14,22+d*19,30,22+d*12,33,22+d*5,23);
                P(body,22+d*7,12,22+d*12,14,22+d*17,27,22+d*10,29);
                L(light,22+d*11,15,22+d*15,26);
                L(rain?Gold:Snow,22+d*13,31,22+d*18,29);
            }
            P(shade,11,37,13,22,11,14,17,10,22,14,27,10,33,14,31,22,33,37);
            P(body,12,34,14,23,12,14,16,12,22,15,29,12,32,14,30,23,31,34);
            B(shade,21,17,2,19); B(light,14,18,2,6);
            for(int i=0;i<3;i++) {E(shade,23,21+i*6,1,1);E(Snow,23,20+i*6,1,1);}
            for(int i=0;i<2;i++){
                B(shade,14+i*11,27,6,5);B(body,14+i*11,28,5,3);B(light,14+i*11,27,5,1);
            }
            if(!rain){
                P(Ocean,12,13,17,8,22,12,27,8,32,13,22,21);
                P(Snow,12,12,17,8,22,13,27,8,32,12,22,19);
                L(0x689ACC,15,12,22,17,29,12);P(0xE93249,18,19,22,17,26,19,23,20,25,26,22,24,19,27,21,20);
                B(0xFF7973,21,18,3,2);Glint(13,12,Snow);
            }else{
                L(Snow,17,13,18,20);L(Snow,27,13,26,20);
                E(0xEB7841,18,20,1,1);E(0xEB7841,26,20,1,1);
                Glint(15,9,Snow);
            }
        }
        void Hat(int id) {
            if(id==11){
                E(0xA95E37,22,28,20,6);E(0xEEBD63,22,26,20,6);
                E(0xEEBD63,22,21,12,12);B(0xEEBD63,10,18,25,9);
                P(0xDC8D40,26,10,31,14,34,19,34,28,25,28,28,17);
                L(Lemon,11,18,15,12,21,10,25,11);
                P(0xCF583D,10,20,20,22,33,20,34,25,24,28,17,27,10,25);
                L(0xFF9661,10,21,21,23,32,21);L(Lemon,4,26,10,28,21,30,32,28,39,26);
                for(int i=0;i<4;i++)L(0xBF7836,13+i*4,17,14+i*4,16);
                L(Lemon,28,25,38,12);
                for(int j=0;j<3;j++) {
                    E(Gold,31+2*j,18-2*j,1,2);E(Lemon,34+2*j,20-2*j,2,1);
                }
                Glint(14,15,Snow);
            }else if(id==12){
                P(0x99C3E2,8,24,4,17,10,11,22,7,34,11,40,17,36,25);
                P(Snow,9,22,5,17,11,11,22,7,33,11,38,16,32,22);
                P(0xCCDDE8,33,12,39,17,36,23,19,25,30,19);
                B(Ocean,9,21,27,7);B(0x152744,9,25,27,3);
                P(0x112340,8,27,35,27,34,32,29,35,17,35,10,32);
                P(Ocean,9,27,34,27,33,30,29,32,16,32,10,30);
                L(Gold,10,25,22,27,34,25);E(Gold,22,18,5,5);E(Ocean,22,18,4,4);
                L(Gold,22,15,22,21,19,19);L(Gold,22,21,25,19);L(Gold,20,16,24,16);
                Glint(25,15,Snow);Glint(11,25,Lemon,2);
            }else{
                E(0xBD344F,22,22,15,10);
                P(0xC36A2F,4,14,14,20,22,7,30,20,40,14,35,33,9,33);
                P(Gold,4,14,14,20,22,7,30,20,40,14,34,29,10,29);
                P(Lemon,8,18,15,22,21,11,18,26,10,26);
                P(0xEB8F23,25,18,30,23,37,18,34,26,27,27);
                B(0xC27233,9,28,27,6);B(Gold,9,28,27,4);B(Lemon,9,27,27,2);
                E(Gold,5,14,2,2);E(Gold,39,14,2,2);E(Gold,22,7,2,2);
                P(Ocean,16,24,22,16,28,24,22,32);
                P(Aqua,17,24,22,18,27,24,22,30);P(0x277ABE,22,24,27,24,22,30);
                L(Ice,19,23,22,19);Glint(20,21,Snow);Glint(34,27,Lemon,2);Glint(12,10,Gold,1);
            }
        }
        void Scarf(int id) {
            int c=id==14?0xEE4153:id==15?0x28CFB0:0xF64D93;
            int shade=id==14?0xA42D4D:id==15?0x127685:0xA52C74;
            int light=id==14?0xFF8366:id==15?0x70F6DB:0xFF9949;
            int trim=id==16?Gold:Snow;
            int shift=phase==1?1:phase==3?-1:0;
            if(id==16){
                P(shade,9,16,27,16,39,30,31,28,27,34,22,31,16,38,5,36);
                P(light,9,21,27,20,37,28,30,26,26,31,22,29,16,35,6,34);
                P(c,8,14,28,16,33,25,28,23,25,27,21,25,15,32,7,30);
                L(Gold,6,35,16,35,22,30,26,32,30,27,37,29);
            }else{
                P(shade,14,15,30,17,34+shift,29,23+shift,33,17,21);
                P(c,16,16,29,17,33+shift,27,24+shift,31);
                L(trim,23+shift,28,32+shift,24);L(trim,24+shift,30,33+shift,26);
                P(shade,12,16,25,17,23,28,17+shift,38,6+shift,34,11,24);
                P(c,12,19,23,19,21,27,17+shift,36,6+shift,32,12,22);
                L(trim,9+shift,29,19+shift,33);L(trim,8+shift,31,18+shift,35);
                L(light,12,26,10+shift,28);
                for(int j=0;j<5;j++) {
                    L(j%2==0?shade:c,7+shift+2*j,33+j,6+shift+2*j,36+j);
                    L(shade,24+shift+2*j,32-j,25+shift+2*j,35-j);
                }
            }
            E(shade,22,15,16,9);E(c,22,13,16,8);E(light,22,12,15,6);
            E(shade,22,12,12,5);E(0x292340,22,13,11,4);
            P(c,6,13,16,17,29,17,37,12,37,18,29,22,16,22,6,18);
            L(light,7,14,15,17,26,18,36,14);
            L(shade,28,18,21,21,13,21);
            if(id==15) {
                L(Snow,11,15,10,19);L(Snow,14,16,13,20);L(Snow,31,17,32,20);L(Snow,34,15,35,18);
                L(Ice,17,24,13,30);
            }
            if(id==16){
                L(Gold,9,9,15,6,25,6);
                Star(28,20,6,Gold);Glint(25,18,Snow);Glint(14,29,Lemon,2);Glint(37,10,Gold,1);
            }else Glint(12,9,Snow);
        }
        void Rod(int id) {
            int pole=id==17?0x89C756:id==18?0xFF6573:0x7953D8;
            int trim=id==17?0xD1F280:id==18?0xFFB787:0x5EF7FF;
            int shade=id==17?0x397552:id==18?0xBD374F:0x3D337C;
            int reel=id==18?0x39DDD3:Gold;
            int tilt=phase==1?1:phase==3?-1:0;
            int hookX=34+tilt, hookY=31+tilt;
            L(0x83B6CE,16,29,25,18,34,9,hookX,hookY);
            L(Snow,hookX,hookY,hookX-1,hookY+3,hookX-3,hookY+4,hookX-6,hookY+2,hookX-6,hookY-1,hookX-5,hookY);
            E(0xFD574C,hookX,hookY-6,3,4);
            E(Snow,hookX,hookY-5,3,2);B(0xFF8873,hookX-1,hookY-9,2,2);
            P(shade,5,34,10,25,18,14,26,8,36,5,38,8,29,11,22,17,15,26,10,37);
            P(pole,6,33,12,22,19,14,26,9,35,5,36,7,28,10,21,16,14,25,9,35);
            L(trim,11,24,18,15,26,9,33,6);
            L(shade,14,19,18,22);L(shade,22,11,25,14);L(shade,31,6,33,9);
            L(trim,15,18,18,20);L(trim,23,10,25,12);L(trim,31,5,33,7);
            P(0x7C3F44,3,37,10,24,15,27,9,41);
            P(0xB16C49,4,36,10,25,13,27,7,38);
            L(Gold,4,36,9,39);L(Gold,10,25,14,27);L(Lemon,4,35,8,37);
            E(Ocean,17,30,6,6);E(reel,17,29,5,5);E(0x333662,17,29,3,3);
            E(trim,17,29,1,1);L(Snow,17,29,20,32,24,32);E(reel,24,32,1,1);
            if(id==17){
                P(0x5DA557,17,16,11,15,8,9,14,11);L(0xD0FA63,10,11,16,15);
                P(pole,17,14,14,7,17,4,19,8);Glint(14,26,Snow);
            }
            if(id==18){
                P(shade,15,19,10,17,7,12,9,10,12,15,15,15,13,8,16,5,18,8,18,15);
                L(pole,16,17,12,16,8,11); L(pole,16,18,16,7);L(trim,15,14,14,9);
                E(pole,16,7,2,2);E(pole,8,10,2,2);E(pole,21,10,2,2);
                L(pole,16,15,21,10);L(trim,7,9,8,9);L(trim,15,6,16,6);
                Glint(18,8,Snow);Glint(13,27,Ice,2);
            }
            if(id==19){
                P(Grape,19,16,8,12,14,11,14,6,21,11);
                L(trim,10,12,15,12,15,8,20,12);
                Star(21,13,6,Gold);Star(34,7,5,Gold);
                L(trim,6,32,9,34);L(trim,8,29,11,31);
                Glint(11,19,Snow);Glint(22,10,Lemon,2);Glint(28,23,trim,1);
            }
        }
    }
}
}
