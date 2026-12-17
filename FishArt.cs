using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tide {
public static class FishArt {
 public static readonly string[] Names = {
   "金桔鱼","蓝泡泡","奶糖河豚","西瓜鲷","星斑鳐","灯笼锦鲤","日落旗鱼","月冠鲸",
   "奶油小丑","柠檬蝶","薄荷天使","花园鳗","糖果狮子","蔷薇海马","琉璃孔雀","虹翼龙",
   "石纹鲈","苔甲鱼","螺旋菊石","剑齿鲑","骨帆鲨","沧海龙","火山巨龟","苍穹鲲",
   "夜灯鱼","墨团","幽灵水母","独眼鳗","梦魇魟","绯红祭司","深渊之眼","沉睡古神",
   "电路鲫","磁悬鲀","霓虹剑鱼","音波鲨","量子蝠鲼","星舰鲸","极光机龙","时空之环" };
 public static readonly Color[] Colors = {Color.FromArgb(255,207,102),Color.FromArgb(255,134,167),Color.FromArgb(157,231,138),Color.FromArgb(207,145,255),Color.FromArgb(90,239,252)};
 public static readonly string[] Lore = {
   "爱在落日下翻身，假装是颗小太阳。","吹的第七个泡泡里藏着一片蓝天。",
   "紧张时鼓成一颗圆滚滚的牛奶糖。","身上的瓜籽斑点会随潮汐换位置。",
   "趴在海底时，背上的星星才会亮。","每逢新月，便替迷路的船点亮归途。",
   "它的长剑曾划开过一整片晚霞。","月亮掉进水里那晚，它戴上了王冠。",
   "睡前总要把海葵揉成松软的枕头。","一群游过，珊瑚就开出了柠檬花。",
   "尾鳍扫过的海水尝起来冰冰凉。","爱把尾巴藏进沙里，装成一枝花。",
   "每根尖刺都裹着不同口味的糖衣。","尾巴卷着一封没寄出的玫瑰情书。",
   "展开尾屏时，浪尖也映出七彩花纹。","传说彩虹的另一端系在它的双翼上。",
   "鳞片的纹路记录着海岸最初的轮廓。","背上长着比这座岛还古老的森林。",
   "贴近螺壳，能听见远古海洋的回声。","每年都用长牙凿开第一块春冰。",
   "背鳍像一艘沉船留下的白色龙骨。","颈上的斑纹曾是古人寻找陆地的星图。",
   "每沉睡一千年，背上就长出一座岛。","它翻身的那天，云层下起了鱼群。",
   "头顶那盏灯只在无人注视时熄灭。","遇险就喷一团墨，自己也会迷路。",
   "透明的伞下住着一群忘记名字的梦。","从来不眨眼，怕错过深海里的黎明。",
   "它掠过的瞬间，睡梦中的人会失重。","潮汐倒流时，它会在海沟里敲响晚钟。",
   "你凝望它时，它在数你的心跳。","每一次呼吸，都让海面涨落了一次。",
   "侧线闪烁的节奏是它写给同伴的信。","即使睡着，也离海床恰好三厘米。",
   "一闪而过，身后留下一条粉色光轨。","能听出一颗螺丝松动时的细小杂音。",
   "左翼在昨天，右翼已经抵达了明天。","舷窗里的微光来自一座漂流的城市。",
   "它把极光编成鬃毛，再沿星轨洄游。","穿过圆环的水滴会落回一秒之前。" };

 const int W=72,H=52, Ink=0x0B142D, White=0xFFF8DF, Gold=0xFFCB48, Mint=0x7EFFEC, Pink=0xFF5B99;
 static readonly Bitmap[,,,] sprites = new Bitmap[40,5,2,2];
 static readonly Rectangle[] bounds = new Rectangle[40];
 public static void Draw(Graphics g,int id,RectangleF box,double time,bool faceRight,bool shadow) {
  if(id<0||id>=40||box.Width<=0||box.Height<=0)return;
  int phase=(int)Math.Round(2*Math.Sin(time*(id%8==7?3.2:4.6)+id*1.58));
  int mirror=faceRight?0:1, sil=shadow?1:0;
  Bitmap img=sprites[id,phase+2,mirror,sil];
  if(img==null){
   if(bounds[id].Width==0) {
    var model=new Painter(id,0);
    bounds[id]=model.Bounds();
   }
   img=new Painter(id,phase).Render(bounds[id],!faceRight,shadow);
   sprites[id,phase+2,mirror,sil]=img;
  }
  float k=Math.Min(box.Width/img.Width,box.Height/img.Height);
  int w=Math.Max(1,(int)Math.Round(k*img.Width)),h=Math.Max(1,(int)Math.Round(k*img.Height));
  var dest=new Rectangle((int)Math.Round(box.X+(box.Width-w)/2),(int)Math.Round(box.Y+(box.Height-h)/2),w,h);
  InterpolationMode old=g.InterpolationMode;
  PixelOffsetMode off=g.PixelOffsetMode;
  g.InterpolationMode=InterpolationMode.NearestNeighbor;
  g.PixelOffsetMode=PixelOffsetMode.Half;
  g.DrawImage(img,dest,0,0,img.Width,img.Height,GraphicsUnit.Pixel);
  g.PixelOffsetMode=off;
  g.InterpolationMode=old;
 }
 static int Mix(int c,int d,int amount) {
  int n=256-amount;
  return (((c&0xFF00FF)*n+(d&0xFF00FF)*amount)>>8&0xFF00FF) | (((c&65280)*n+(d&65280)*amount)>>8&65280);
 }
 sealed class Painter {
  int[] bits = new int[W*H];
  int id, flap;
  int main, fin, tint, belly;
  public Painter(int i,int phase) {
   id=i; flap=Math.Sign(phase);
   if(i<8)Bay(); else if(i<16)Reef(); else if(i<24)Ancient(); else if(i<32)Abyss(); else Future();
   bool vertical=(id==11||id==13||id==18||id==25||id==26||id==29||id==31||id==39);
   if(phase!=0) {
    var b=new int[W*H];
    for(int y=1;y<H-1;y++)for(int x=1;x<W-1;x++){
     int u=x,v=y;
     if(vertical) u+=phase*Math.Max(0,y-22)/18;
     else v+=phase*Math.Max(0,27-x)/20;
     if(u>=0&&u<W&&v>=0&&v<H)b[x+y*W]=bits[u+v*W];
    }
    bits=b;
   }
  }
  public Rectangle Bounds() {
   int x0=W,y0=H,x1=0,y1=0;
   for(int y=0;y<H;y++)for(int x=0;x<W;x++)if(bits[x+y*W]!=0){
    x0=Math.Min(x,x0);y0=Math.Min(y,y0);x1=Math.Max(x,x1);y1=Math.Max(y,y1);
   }
   return Rectangle.FromLTRB(Math.Max(0,x0-3),Math.Max(0,y0-3),Math.Min(W,x1+4),Math.Min(H,y1+4));
  }
  int At(int x,int y){return x>=0&&x<W&&y>=0&&y<H?bits[x+y*W]:0;}
  public Bitmap Render(Rectangle rect,bool flip,bool shadow) {
   var img=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppPArgb);
   int[] data=new int[rect.Width*rect.Height];
   for(int y=rect.Top;y<rect.Bottom;y++)for(int x=rect.Left;x<rect.Right;x++){
    int c=At(x,y);
    if(c!=0){if(shadow)c=0x11233D;}
    else if((At(x-1,y)|At(x+1,y)|At(x,y-1)|At(x,y+1))!=0)c=shadow?0x365575:Ink;
    else continue;
    int u=flip?rect.Right-x-1:x-rect.Left;
    data[(y-rect.Top)*rect.Width+u]=c|unchecked((int)0xFF000000);
   }
   var dst=img.LockBits(new Rectangle(0,0,img.Width,img.Height),ImageLockMode.WriteOnly,img.PixelFormat);
   Marshal.Copy(data,0,dst.Scan0,data.Length);img.UnlockBits(dst);
   return img;
  }
  void Put(int x,int y,int c){if(x>=0&&x<W&&y>=0&&y<H)bits[x+y*W]=c;}
  void L(int c,params int[] p){
   for(int k=0;k+3<p.Length;k+=2){
    int a=p[k],b=p[k+1],dx=p[k+2]-a,dy=p[k+3]-b,n=Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy)));
    for(int i=0;i<=n;i++)Put(a+(int)Math.Round(dx*i/(double)n),b+(int)Math.Round(dy*i/(double)n),c);
   }
  }
  int Shade(int c,double y) {
   if(y<.10)return Mix(c,White,129);
   if(y<.26)return Mix(c,White,53);
   if(y<.61)return c;
   if(y<.78)return Mix(c,0x31245A,55);
   if(y<.92)return Mix(c,0x21234A,103);
   return Mix(c,Ink,150);
  }
  void E(int c,int x,int y,int w,int h,bool shade=true) {
   for(int j=-h;j<=h;j++){
    int span=(int)((w+.42)*Math.Sqrt(1-j*j/((h+.35)*(h+.35))));
    for(int i=-span;i<=span;i++)Put(x+i,y+j,shade?Shade(c,(j+h+.5)/(2*h+1)+.07*i*i/(w*w+1)):c);
   }
  }
  void P(int c,params int[] p) {
   int a=H,b=0;
   for(int i=1;i<p.Length;i+=2){a=Math.Min(a,p[i]);b=Math.Max(b,p[i]);}
   int[] xs=new int[p.Length];
   for(int y=a;y<=b;y++){
    int n=0;
    for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2){
     if((p[i+1]>y)==(p[j+1]>y))continue;
     xs[n++]=(int)Math.Round(p[i]+(p[j]-p[i])*(y-p[i+1])/(double)(p[j+1]-p[i+1]));
    }
    Array.Sort(xs,0,n);
    for(int k=0;k<n;k+=2)for(int x=xs[k];x<=xs[k+1];x++)Put(x,y,Shade(c,(y-a+.5)/(b-a+1)));
   }
   int edge=Mix(c,Ink,82);
   L(edge,p);L(edge,p[p.Length-2],p[p.Length-1],p[0],p[1]);
  }
  void Spark(int x,int y,int c,int r=2) {
   L(c,x-r,y,x+r,y);L(c,x,y-r,x,y+r);Put(x,y,White);
  }
  void Eye(int x,int y,int r=3,int iris=0x49BCE5) {
   E(White,x,y,r+1,r+1,false);E(Ink,x+1,y,r,r,false);
   L(iris,x,y+r-1,x+2,y+r-1);
   E(White,x+1,y-1,1,1,false);Put(x,y+1,White);
  }
  void Face(int x,int y,int c=0xFF7B80) {
   Eye(x,y); E(c,x-4,y+4,2,1,false);
   L(Ink,x+5,y+3,x+6,y+4,x+8,y+4,x+9,y+3);
  }
  void Palette(int a,int b,int c,int d=White){main=a;fin=b;tint=c;belly=d;}
  void Tail(int size=10) {
   P(fin,24,24,14,21,6,25-size,6,21,9,25,6,29,6,25+size,15,29,24,27);
   L(tint,8,27-size,12,21,18,24);L(tint,8,23+size,13,29,17,27);
  }
  void Body(int h=10) {
   P(main,16,24,27,18,39,18,39,31,27,32,16,27);
   E(main,37,25,18,h);
   P(belly,23,26+h/2,33,27+h/2,45,26+h/2,54,27,51,25+h*2/3,45,24+h,36,25+h,29,23+h);
   L(Mix(main,White,170),32,27-h,38,26-h,41,26-h);
  }
  void Dorsal(int h=8) {P(fin,24,19,30,15,28,16-h,39,13,44,19); L(tint,31,19-h,36,14,37,17);}
  void Flipper(int x=34,int y=26) {
   y+=flap;
   P(fin,x+2,y+1,x-3,y+5,x-8,y+5,x-7,y,x-3,y-1);
   L(tint,x-6,y+1,x-3,y,x,y);
  }
  void Dot(int c,params int[] pts){for(int i=0;i<pts.Length;i+=2)Put(pts[i],pts[i+1],c);}
  void Bay() {
   switch(id){
    case 0:
     Palette(0xFFAB29,0xFF6234,0xFFE85F);
     Tail(9);Dorsal(7);Body(11);
     P(fin,27,17,30,16,28,21,29,24,26,23,25,20);
     P(fin,35,15,39,15,35,21,36,23,33,21);
     Dot(White,27,26,29,25,32,19,39,25,38,26);
     Flipper(); Face(45,24);break;
    case 1:
     Palette(0x389DFF,0x4F59E9,Mint,0xAEFAFF);
     Tail();Dorsal();Body(10);
     L(Mint,18,25,25,25,33,22,39,22);
     E(0x93EAFF,30,19,2,2);E(Mint,24,23,1,1);E(White,37,18,1,1);
     Flipper();Face(45,24);
     E(0x4BD9FB,57,17,2,2);E(0xA7EAFF,61,11,1,1);break;
    case 2:
     Palette(0xFFBF70,0xFF8254,White);
     Tail(7);
     for(int j=0;j<12;j++){
      double a=j*Math.PI/6;
      int x=37+(int)(15*Math.Cos(a)),y=25+(int)(15*Math.Sin(a));
      P(tint,x-2,y-2,x+(int)(4*Math.Cos(a)),y+(int)(4*Math.Sin(a)),x+2,y+2);
     }
     E(main,37,25,16,15);E(belly,37,30,15,10);
     E(main,37,22,15,8);
     for(int i=0;i<4;i++)E(fin,26+5*i,17-i%2*3,1,1,false);
     Flipper(32,25);Eye(44,22);E(Pink,52,27,3,2);L(Ink,52,27,55,27);E(0xFF9385,39,27,2,1);break;
    case 3:
     Palette(0xF94667,0x299D6D,0xC3FB66,0xBFF968);
     Tail();Dorsal();Body(12);
     for(int i=22;i<42;i+=5){L(fin,i,31,i+2,34,i+1,35);L(Ink,i+3,23-i%4,i+2,24-i%4);}
     L(White,26,30,36,32,44,31,50,29);Flipper();Face(45,23,0xFFA56D);break;
    case 4:
     L(0x7BA6FF,31,25,17,25,8,29,3,27);
     P(0x4851CB,16,25,28,17,34,8+flap,39,4+flap,43,18,55,21,58,26,45,31,37,46+flap,32,38,26,32);
     E(0x547FFC,40,25,17,7);L(Mint,23,23,35,14,39,6);L(Mint,21,27,32,34,36,42);
     Spark(33,18,Gold); Spark(39,31,White);Spark(35,24,Mint,1);Spark(33,34,Gold,1);Spark(40,14,White,1);
     Face(48,24);break;
    case 5:
     Palette(White,0xF44431,Gold);
     P(fin,23,24,12,13,4,11,11,19,6,24,16,24,6,34,3,40,16,34,22,28);
     L(Gold,5,12,15,18,19,24);L(White,6,37,17,29);
     Dorsal();Body(10);
     E(fin,27,21,6,4);E(fin,44,19,7,3);E(fin,39,30,4,3);E(Ink,36,20,2,2);
     L(Gold,20,26,31,25);Flipper(33,29);Face(45,24);
     L(Gold,53,28,58,30,62,27);L(Gold,51,31,55,35,57,34);
     Spark(21,13,Gold);break;
    case 6:
     Palette(0xFF6637,0xDC2861,0xFFDE4D);
     Tail(14);
     P(fin,18,22,20,10,25,13,29,6,32,10,39,5,46,19);
     for(int j=0;j<3;j++)L(tint,22+j*9,13-j*3,27+j*7,19);
     Body(7);P(Gold,48,23,68,21,54,27);
     L(tint,18,25,25,24,36,24);Eye(45,23,2);Flipper(35,27);Spark(63,17,Gold); break;
    case 7:
     Palette(0x6F6EE8,0x483997,0xFFE084,0xAAE6FF);
     Tail(13);Body(12);E(main,43,24,14,12);E(belly,42,30,14,7);
     L(0x7C95D9,34,34,39,36,46,36);L(0x6E71B1,39,32,51,32,55,29);
     P(Gold,34,14,30,5,37,9,41,3,45,9,53,6,49,14);
     L(White,34,12,48,12);E(0xCA4093,41,10,2,2);
     E(Gold,28,21,4,4);E(main,30,20,3,3,false);
     Flipper(36,30);Eye(46,24);Spark(21,12,Gold);Spark(58,13,White);Spark(18,34,Mint);break;
   }
  }
  void Reef(){
   switch(id){
    case 8:
     Palette(0xFF7A29,0xFF523D,White);
     Tail(8); Dorsal(4); Body(10);
     for(int i=0;i<2;i++){
      int x=23+i*14,y=20-i*4;
      P(0x412942,x,y,x+5,y-1,x+8,25,x+6,50-y,x,49-y,x+1,26);
      P(White,x+1,y,x+4,y,x+6,25,x+5,49-y,x+2,49-y,x+3,25);
     }
     L(White,12,21,14,25,11,31); Flipper(34); Face(46,24);break;
    case 9:
     Palette(0xFFDA38,0xFF8D24,0xFFFF8D);
     Tail(7);P(main,22,18,26,7,38,11,47,17,48,34,31,42,23,34);Body(12);
     P(0x494778,38,14,44,14,44,32,41,36,40,29);
     L(White,36,15,38,29,39,34); E(White,27,20,4,4);E(Ink,27,20,3,3);
     P(main,51,26,59,22,57,27,52,29);Flipper();Eye(46,23);break;
    case 10:
     Palette(0x30EFBA,0x2294C8,0xC2FFF9);
     Tail();P(main,21,25,28,17,25,4,39,11,47,18,46,34,29,46,31,36);
     L(White,27,6,33,15,33,34,30,44);Body(12);
     for(int j=0;j<2;j++)P(fin,26+j*9,17-j*3,29+j*9,16-j*2,31+j*9,25,29+j*9,34,27+j*9,32,28+j*9,24);
     L(White,43,31,41,39,38,46);L(White,46,31,47,41,43,44);Face(46,23);Flipper(35);break;
    case 11:
     for(int i=0;i<26;i++){
      int x=30+(int)(6*Math.Cos(i*.19)),y=42-i;
      E(i%8<4?0xED758F:White,x,y,5,4);
     }
     E(0xFFD989,32,15,11,7);
     for(int i=0;i<4;i++)E(Pink,27+(int)(4*Math.Cos(i*1.57)),9+(int)(4*Math.Sin(i*1.57)),3,3);
     E(Gold,27,9,2,2);Face(35,14);
     P(0xDB7E71,17,46,23,41,29,43,32,39,39,42,44,40,49,46);L(White,22,44,25,43,27,44);break;
    case 12:
     Palette(0xFF905D,0xE13D5D,0xFFEFAD);
     Tail(13);
     for(int i=0;i<6;i++){
      int x=20+i*5,h=6+Math.Abs(i-3)*2;
      P(fin,x,20,x-7,h-3,x+2,h+5,x+4,19);
      L(White,x-4,h,x+1,18);
     }
     Body(12);
     for(int j=0;j<4;j++) {
      int x=21+j*6;
      L(White,x+1,21-j,x+5,25,x+4,31);
      P(fin,x,25,x+5,28,x+3,36,x-4,41+(j%2)*3,x-1,30);
      L(White,x+2,29,x-2,39);
     }
     Face(46,23);break;
    case 13:
     Palette(0xFF6998,0xBF285D,Gold);
     P(fin,31,15,20,18,25,22,18,26+flap,26,30,24,35,34,30);
     for(int i=0;i<26;i++){
      double a=i*.22;int r=2+i/4;
      E(main,36+(int)(r*Math.Cos(a)),38+(int)(r*Math.Sin(a)),i/8+1,i/8+1);
     }
     E(main,32,26,7,10);E(0xFFCE8E,36,26,4,9);
     for(int y=22;y<34;y+=4)L(0xEF7C73,33,y,39,y+1);
     P(main,33,22,26,13,23,9,29,9,29,4,35,7,39,4,41,11);
     E(main,36,14,10,8);P(main,43,14,52,15,52,20,48,18,43,19);
     Eye(38,13);E(fin,29,11,4,4);L(0xFFA28B,27,12,28,9,31,10,30,12,29,11);
     Flipper(32,21);Spark(46,7,Gold);break;
    case 14:
     Palette(0x16C5BB,0x4352DC,0xFD84CF);
     for(int i=-2;i<=2;i++){
      int x=6+i*i*3,y=25+i*8;
      P(fin,31,24,x+3,y-6,x,y,x+3,y+6,32,28);
      L(Mint,x,y,31,25);
      E(main,x,y,5,5);E(Gold,x,y,3,3);E(0x49349F,x,y,2,2);Put(x,y-1,White);
     }
     P(tint,22,21,18,8,30,10,38,17);Body(9);Flipper();Face(46,24);
     E(Gold,30,21,1,1);E(White,36,19,1,1);Spark(49,12,Mint);break;
    case 15:
     Palette(0x9269FF,0xFA4DB0,Mint);
     for(int j=0;j<2;j++){
      int a=j==0?1:-1;
      int[] cols={0xFF537E,0xFFA643,0xF9E769,0x45F0BE,0x49B0FF};
      for(int k=0;k<5;k++)P(cols[k],42,25,31-k*4,25-a*(22-3*k)-flap,38-k*4,25-a*(16-3*k)-flap,40,25);
     }
     Tail();Body(7);P(Gold,42,22,35,12,45,16,52,10,51,19);
     E(main,48,22,10,8);E(belly,52,26,8,4);Eye(49,21);
     L(Gold,52,26,60,26,65,20,62,18);L(Pink,17,25,34,23);Flipper(37,27);
     Spark(50,37,Mint);Spark(15,10,Gold);Spark(59,9,White);break;
   }
  }
  void Ancient(){
   switch(id){
    case 16:
     Palette(0x829A99,0x516172,0xF8D797,0xEDD39C);
     Tail();Dorsal();Body(11);
     for(int i=0;i<4;i++){
      int x=22+i*5;
      L(fin,x,20-i,x+1,24,x-1,26);L(tint,x+1,20-i,x+2,23);
     }
     Flipper();Face(46,24,0xDF945E);break;
    case 17:
     Palette(0x89BC47,0x396757,0xD9EE79,0xECDA84);
     Tail();Body(10);
     for(int i=0;i<4;i++){
      int x=17+i*6,y=18-Math.Min(i,2)*2;
      P(fin,x,y+2,x+6,y-2,x+10,y+3,x+4,y+10,x,y+7);
      E(main,x+5,y,5,3);L(tint,x+2,y,x+5,y-2);
     }
     P(0x43AF6B,31,14,23,7,30,8,32,12,35,6,39,6,35,11);Flipper();Face(46,24); break;
    case 18:
     for(int j=0;j<4;j++){
      int y=29+j*3;
      L(0xFFAF58,37,y,48,y+2,54+j,y-1,56+j,y-4);
      L(0xFFD887,38,y+1,48,y+3,54+j,y);
     }
     E(0xF89C43,40,27,11,8);
     E(0xE2BB8E,26,22,17,17);
     for(int i=0;i<16;i++){
      double a=i*Math.PI/8;
      L(0x975341,26+(int)(11*Math.Cos(a)),22+(int)(11*Math.Sin(a)),26+(int)(16*Math.Cos(a+.18)),22+(int)(16*Math.Sin(a+.18)));
     }
     for(int i=0;i<64;i++){
      double a=i*.21,r=1+i*.177;
      int x=26+(int)(r*Math.Cos(a)),y=22+(int)(r*Math.Sin(a));
      E(0x6F423D,x,y,1,1,false);Put(x,y-1,Gold);
     }
     Eye(44,25);break;
    case 19:
     Palette(0xF1876D,0x8F463F,0xFFBB5F);
     Tail(12);Dorsal();Body();
     for(int x=19;x<40;x+=5)L(fin,x,24,x+4,22,x+2,20);
     P(White,47,29,50,30,49,39,47,36);P(White,52,27,55,27,55,36,53,33);
     Flipper();Eye(45,23,3,Gold);L(Ink,41,19,48,21);L(Ink,46,29,55,28);break;
    case 20:
     Palette(0x407F9A,0x33526C,White);
     Tail(14);
     P(fin,20,22,31,12,39,4,37,14,43,21);
     Body(9);L(tint,16,25,40,24);
     for(int i=0;i<4;i++)L(tint,24+i*4,21-i,27+i*4,24,24+i*4,29+i/2);
     P(Ink,45,27,57,26,52,31,47,31);
     for(int x=47;x<56;x+=3)P(White,x,27,x+2,27,x+1,29);
     Flipper(40,28);Eye(46,22,2,Gold);L(Ink,42,19,48,20);break;
    case 21:
     Palette(0x189C91,0x23576C,0x82FFAD,0xFFDA86);
     P(main,28,28,14,24,3,15,6,26,17,34,29,37);
     E(main,31,32,15,7);
     P(fin,36,26,29,18,34,19,33,13,40,15,40,9,48,12,42,27);
     for(int t=0;t<=22;t++)E(main,37+t/2,33-t,5,5);
     L(belly,39,34,44,30,51,16);E(main,51,12,10,7);
     E(belly,56,15,8,3);Eye(51,11);L(Ink,58,15,64,15);
     Flipper(28,33);Flipper(41,34);
     for(int x=21;x<=36;x+=5)E(tint,x,30-x%3,1,1);
     break;
    case 22:
     Palette(0x8F533C,0x46987A,Gold);
     Flipper(28,36);Flipper(46,35);
     E(fin,32,32,22,6);E(fin,55,28,9,6);Eye(56,26,2);L(Ink,59,30,63,29);
     E(main,31,25,20,10);
     P(0x44354A,13,27,21,19,27,9,37,9,43,20,50,28);
     P(0xFF5727,20,21,27,9,37,9,43,21,36,17,35,24,31,16,26,19,27,13);
     L(Gold,27,11,36,11,40,17);E(0xFF8049,29,5,2,2);E(Gold,36,4,1,1);
     for(int x=18;x<46;x+=7)L(Gold,x,26,x+3,28,x+6,26);
     break;
    case 23:
     Palette(0x218FA8,0x27477F,Gold,0xCBF8F4);
     Tail(15);P(fin,16,23,22,11,28,17,38,6,42,16,52,22);
     Body(11);E(main,46,25,15,10);E(belly,44,31,16,6);
     for(int j=0;j<3;j++)L(0x63ACB1,38+j*4,31,42+j*4,35);
     L(Gold,19,24,28,23,32,18,41,19,47,16);
     P(fin,39,28,27,31,18,43,30,41,42,32);L(tint,22,41,35,36);
     Eye(51,23,3,Gold);L(Ink,46,29,56,29,60,27);Spark(17,13,Gold);Spark(47,9,Mint);Spark(54,41,Gold);break;
   }
  }
  void Tendril(int x,int y,int dir,int len,int c,int thick=2) {
   for(int j=len;j>=0;j--){
    int u=x+(int)Math.Round(dir*(.32*j+3*Math.Sin(j*.39)+1.0*flap*j/len));
    E(c,u,y+j,thick-j*thick/len,1);
    if(j%4==0)Put(u,y+j,Mix(c,White,119));
   }
  }
  void Abyss(){
   switch(id){
    case 24:
     Palette(0x714DB3,0xCE468C,0xB1FFEE,0xA871BD);
     Tail(9);Dorsal();Body(12);
     L(fin,37,15,38,9,43,5,50,5,55,10);
     L(tint,39,12,41,9,45,6,50,6,54,10);
     E(0x2DD2CA,55,11,4,4);E(tint,55,11,3,3);E(White,54,10,1,1);
     for(int x=21;x<=36;x+=4)E(tint,x,24-x%3,1,1);
     Flipper();Eye(45,23,4,0xDA82FF);
     P(Ink,46,29,55,28,52,32,48,31);L(White,48,29,49,30,50,29);break;
    case 25:
     for(int j=0;j<5;j++)Tendril(22+j*5,27,j%2*2-1,13+j%3*2,0xB256AE,3);
     E(0x753DC5,33,20,15,13);
     E(0xAD70EE,28,13,4,2);E(White,34,11,1,1);
     Eye(31,22);Eye(43,21,2);
     E(0xFC72B2,38,27,2,2);Put(39,27,Ink);
     E(0x734CAD,53,21,2,2);E(0xA573D1,57,15,1,1);break;
    case 26:
     for(int i=0;i<5;i++)Tendril(24+i*6,23,(i%2==0)?1:-1,17+i%3*3,i%2==0?0xDB82E2:0x6A59C6);
     E(0x6DD7FF,35,21,17,6);E(0xA176F3,35,17,16,12);
     E(0x7748AC,35,22,16,5);L(Mint,20,21,26,24,32,21,39,24,45,21,51,23);
     L(White,25,12,30,9,36,8);E(Mint,39,12,2,2);
     Eye(30,18,2);Eye(43,18,2);Spark(53,7,Mint);Spark(13,26,Pink);break;
    case 27:
     Palette(0x51307D,0xD53B98,0xFFAE56);
     for(int i=44;i>=0;i--){
      int x=50-i,y=25+(int)(6*Math.Sin(i*.20));
      E(main,x,y,6-i/10,6-i/10);
      if(i%4==0)E(fin,x,y-5+i/10,2,2);
      Put(x,y+1,tint);
     }
     E(0x8245BA,50,22,12,10);Eye(52,20,6,Gold);L(Ink,54,28,60,26);L(White,56,28,58,31,59,27);break;
    case 28:
     L(Pink,28,25,15,23,10,27,5,27,2,23);
     P(0x422480,15,25,25,18,34,8,49,3,43,12,53,19,61,17,57,25,61,32,53,30,43,36,47,46,33,41,26,31);
     for(int a=-1;a<=1;a+=2){
      P(0x9A43D6,22,25,32,25+a*10,44,25+a*19,39,25+a*9,48,25+a*4);
      L(Pink,25,25,35,25+a*9,42,25+a*15);
      E(Pink,37,25+a*8,3,2);E(Ink,38,25+a*8,1,2);
     }
     E(0x3A2970,41,25,16,6);Eye(48,24,3,Pink);Spark(31,24,Mint);break;
    case 29:
     for(int j=0;j<5;j++)Tendril(23+j*6,23,j<2?-1:1,19+j%2*3,0xCF225A,3);
     P(0xB52E67,15,32,23,17,19,5,29,12,35,3,42,12,50,5,47,18,55,32,35,25);
     L(Gold,20,10,27,17,35,10,44,17,49,10);
     E(0x361D4B,35,22,12,9);
     E(0xFF3D60,30,22,3,2);E(0xFF3D60,40,22,3,2);
     L(Gold,28,21,31,22);L(Gold,42,21,39,22);
     E(Gold,35,13,2,3);L(Gold,23,26,35,34,48,26);Spark(35,35,Gold);
     break;
    case 30:
     for(int i=-1;i<=1;i++){
      L(Pink,16,25,10,25+i*9,4,27+i*9);
      L(Mint,49,25,58,24+i*8,65,19+i*9);
     }
     for(int j=0;j<12;j++){
      double a=j*Math.PI/6;
      int x=34+(int)(19*Math.Cos(a)),y=25+(int)(14*Math.Sin(a));
      P(0x7B3AA5,x-5,y-2,34+(int)(27*Math.Cos(a+.13)),25+(int)(21*Math.Sin(a+.13)),x+5,y+2,34,25);
     }
     E(0xA33394,34,25,20,14);E(Ink,34,25,18,12);
     P(White,16,25,26,17,34,15,42,17,52,25,42,33,34,35,26,33);
     E(Pink,34,25,10,10);E(0xFF9A55,35,25,7,7);
     E(Ink,35,25,3,9,false);E(White,39,21,2,2);Spark(26,21,White);break;
    case 31:
     for(int i=-1;i<=1;i+=2) {
      P(0x722F93,35,28,35+i*17,11,35+i*31,7,35+i*26,18,35+i*31,27,35+i*19,24,35+i*23,35,35,31);
      L(0xE16FDB,35+i*14,22,35+i*23,15,35+i*30,9);
      L(0xBC63E6,35+i*15,24,35+i*24,22,35+i*28,25);
      P(0x31ACAE,35+i*4,17,35+i*10,10,35+i*16,4,35+i*15,15,35+i*9,20);
     }
     E(0x338C94,35,20,14,13);
     E(0x44B9A0,35,16,11,9);
     for(int i=0;i<6;i++)Tendril(24+i*4,26,i<3?-1:1,15+(i==2||i==3?5:1),i%2==0?0x278C94:0x51CDA5,3);
     E(Ink,29,22,4,3);E(Ink,41,22,4,3);
     L(Gold,26,21,30,23,32,23);L(Gold,38,23,40,23,44,21);
     E(Gold,35,15,3,3);E(0xBB2D79,35,15,1,2);L(Mint,30,12,35,8,41,12);break;
   }
  }
  void Panel(int x,int y,int c){
   P(0xE3F5FF,x-3,y-7,x+4,y-5,x+7,y,x+3,y+7,x-4,y+6,x-1,y);
   L(0x354476,x+3,y-4,x+5,y,x+2,y+4); L(c,x+2,y-3,x+3,y,x+1,y+3);
  }
  void Lens(int x,int y,int c){
   E(0x293B69,x,y,5,5);E(c,x,y,4,4);E(Ink,x,y,3,3,false);
   E(c,x+1,y,1,2,false);Put(x,y-2,White);
  }
  void Future(){
   Palette(0x439BD9,0x36568D,Mint,0xE1EFFF);
   switch(id){
    case 32:
     Tail(9);Dorsal();Body(9);Panel(33,25,Mint);
     L(Mint,18,25,24,25,27,22,31,22);
     E(White,24,25,1,1);L(Mint,24,27,27,30,32,30);
     Lens(46,24,Mint); L(Ink,51,28,54,27);break;
    case 33:
     P(0xF74477,28,18,16,8,7,9,4,16,5,21,12,21,13,15,17,15,25,24);
     P(0x2966D6,28,32,16,42,7,41,4,34,5,29,12,29,13,35,17,35,25,26);
     L(White,5,17,12,17);L(White,4,33,12,33);
     E(0xE9FDFF,38,25,16,16);E(0x6389D6,38,25,16,9);E(0x1D2D59,40,25,14,7);
     Lens(45,25,Gold);E(Mint,32,25,2,2);Panel(27,25,Pink);Spark(35,15,Mint);break;
    case 34:
     Tail(14);P(0x8716B9,16,24,27,10,41,21,30,33,15,39);
     L(Pink,17,39,34,29);Body(7);P(Pink,48,23,68,20,53,26);
     L(White,49,24,65,21);Panel(29,25,Pink);L(Pink,6,14,12,22,31,25);
     L(Pink,4,30,20,28);Lens(44,24,Pink);break;
    case 35:
     Tail(12);P(0xB3CAED,25,22,41,5,38,18,45,23);
     Body(9);Panel(35,25,Mint);Lens(47,23,Mint);
     L(Ink,46,29,55,27);L(White,50,28,51,31,52,28);
     for(int x=6;x<29;x+=3){int h=1+x%7;L(Mint,x,25-h,x,25+h);}
     L(White,6,25,27,25);L(Mint,57,22,59,24,57,27);L(Mint,61,20,64,24,61,29);break;
    case 36:
     for(int a=-1;a<=1;a+=2){
      P(0x733BBE,17,25,25,25+a*10,22,25+a*21,39,25+a*14,53,25+a*5,57,25);
      P(0xD1EAFE,29,25,32,25+a*10,24,25+a*20,52,25+a*5);
      L(Mint,28,25+a*15,42,25+a*9,48,25+a*5);
      L(Pink,8,25+a*4,16,25+a*4,24,25+a*11);
      Spark(45,25+a*15,Mint);
     }
     P(0x35477F,9,25,29,19,47,20,58,25,47,30,29,31);
     L(Mint,4,25,28,25);Panel(31,25,Pink);Lens(46,25,Mint);break;
    case 37:
     Tail(13);
     P(0xAAC1FC,23,19,25,10,33,10,35,6,41,6,42,11,52,14,54,21);
     L(Mint,27,12,41,12);L(White,38,5,38,3);
     E(0xB8DBF2,37,25,24,11);E(0x2F4984,37,26,23,7);
     for(int x=19;x<=40;x+=4)E(Gold,x,24,1,1);
     P(0x668ACA,40,29,28,38,14,40,25,29);L(Mint,18,38,31,34);
     Lens(51,25,Mint);L(White,5,25,19,25);L(Mint,7,22,15,22);break;
    case 38:
     for(int j=-1;j<=1;j++)L(j==0?Mint:Pink,4,27+j*5,13,24+j*5,23,31+j*5,35,27+j*5);
     for(int j=0;j<7;j++){
      int x=15+5*j,y=28+(int)(6*Math.Sin(j*.8));
      P(0x66EAFE,x-10,y-9,x,y-6,x+4,y-2,x-5,y);
      E(0x6157C8,x,y,5+j/3,5+j/3);L(Pink,x-2,y-4,x,y,x-3,y+4);
     }
     P(0xE1F6FF,40,20,31,7,47,14,56,15,63,24,61,29,48,29);
     P(0x8C54DA,43,15,35,6,48,10,56,5,52,16);
     Lens(52,20,Mint);L(Ink,55,26,62,25);L(Pink,52,28,57,35,65,34);
     Spark(25,15,Mint);Spark(49,37,Gold);break;
    case 39:
     E(0x8468FA,35,25,22,22);E(Mint,35,25,20,20);E(Ink,35,25,18,18,false);
     E(0x5521B3,35,25,16,16);E(0,35,25,14,14,false);
     for(int i=0;i<12;i++){
      double a=i*Math.PI/6;
      int x=35+(int)Math.Round(19*Math.Cos(a)),y=25+(int)Math.Round(19*Math.Sin(a));
      if(i%3==0) {E(Gold,x,y,4,4);E(Ink,x,y,3,3);Spark(x,y,Mint);}
      else E(White,x,y,1,1);
     }
     P(0x7B54D3,13,24,5,15,18,18,27,22,43,16,55,22,60,26,47,33,31,29,16,33,5,37);
     L(Mint,5,16,20,25,33,24);L(Pink,7,34,21,28,34,28);
     Panel(35,25,Mint);Lens(48,24,Gold);
     Spark(15,10,White);Spark(60,36,Mint);break;
   }
  }
 }
}
}
