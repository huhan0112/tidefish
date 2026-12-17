using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
namespace Tide {
 public partial class Pier : Form {
  static Color C(int h){return Color.FromArgb(h>>16,(h>>8)&255,h&255);}
  static Color A(int a,Color c){return Color.FromArgb(a,c);}
  static Rectangle R(int x,int y,int w,int h){return new Rectangle(x,y,w,h);}
  readonly static Color bg=C(0x101d32),card=C(0x192e48),inset=C(0x0f2239),edge=C(0x2a425c),sub=C(0xabc1d4),ink=C(0xeaf7fb),mint=C(0x67efcd),gold=C(0xffd17b),coral=C(0xff9b85),violet=C(0xcbafff),blue=C(0x79c7ff),deep=C(0x0c2332);
  static readonly string[] rarity={"普通","稀有","史诗","传说","神话"},zoneNames={"晴风湾","晚霞礁","巨蕨岛","沉眠海沟","霓虹港"},groupNames={"海湾","珊瑚","远古","克苏鲁","未来"},themeNames={"珊瑚礁","古遗迹","深海夜"};
  static readonly Color[] rank={C(0x9dd7c8),blue,violet,gold,C(0xff94b6)};
  class Spot { public Rectangle Box; public Action Do; }
  List<Spot> hits=new List<Spot>();
  Point pointer=new Point(-1,-1);
  Dictionary<int,Font> fonts=new Dictionary<int,Font>();
  Font F(int size,bool bold) {
   Font f; int k=bold?-size:size;
   if(!fonts.TryGetValue(k,out f))fonts[k]=f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);return f;
  }
  void T(string text,int x,int y,int size,Color color,bool bold=false,int align=0) {
   if(String.IsNullOrEmpty(text))return;
   if(scale<.91&&size>=12&&size<16)size+=1;
   using(var brush=new SolidBrush(color))using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()){
    fmt.Alignment=align==1?StringAlignment.Center:align==2?StringAlignment.Far:StringAlignment.Near;
    fmt.LineAlignment=StringAlignment.Center;fmt.FormatFlags|=StringFormatFlags.NoWrap;
    g.DrawString(text,F(size,bold),brush,new PointF(x,y),fmt);
   }
  }
  void Mid(string t,int x,int y,int sz,Color col,bool b=false){T(t,x,y,sz,col,b,1);}
  void RightText(string t,int x,int y,int sz,Color col,bool b=false){T(t,x,y,sz,col,b,2);}
  static GraphicsPath PathFor(Rectangle b,int r){
   int x=b.X,y=b.Y,w=b.Width-1,h=b.Height-1;
   r=Math.Min(r,Math.Min(w,h)/2);
   GraphicsPath path=new GraphicsPath();
   if(r<=0){path.AddRectangle(b);return path;}
   path.AddPolygon(new Point[]{new Point(x+r,y),new Point(x+w-r,y),new Point(x+w,y+r),new Point(x+w,y+h-r),new Point(x+w-r,y+h),new Point(x+r,y+h),new Point(x,y+h-r),new Point(x,y+r)});
   return path;
  }
  void PanelBox(Rectangle b,Color fill,Color border,int radius=7){
   using(var path=PathFor(b,radius)){
    using(var br=new SolidBrush(fill))g.FillPath(br,path);
    if(border.A>0)using(var p=new Pen(border))g.DrawPath(p,path);
   }
  }
  void Sq(int x,int y,int w,int h,Color color){using(var br=new SolidBrush(color))g.FillRectangle(br,x,y,w,h);}
  void Line(int x,int y,int a,int b,Color color,int w=1){using(var pen=new Pen(color,w))g.DrawLine(pen,x,y,a,b);}
  void Ball(int x,int y,int radius,Color color){using(var br=new SolidBrush(color))g.FillEllipse(br,x-radius,y-radius,2*radius,2*radius);}
  void Place(Rectangle b,Action action,string tip=""){if(action!=null)hits.Add(new Spot{Box=b,Do=action});}
  bool Over(Rectangle b){return b.Contains(pointer)&&!dragging;}
  void Btn(Rectangle b,string name,Action action,Color accent,string tip="",int type=0,int fs=14) {
   bool hi=action!=null&&Over(b);
   Color baseColor=action==null?card:type==1?accent:type==2?A(42,accent):hi?C(0x29455f):C(0x213b56);
   Color text=action==null?C(0x798da0):type==1?deep:accent;
   Color border=action==null?edge:hi?ink:type>0?accent:C(0x36516b);
   PanelBox(b,baseColor,border,6);
   if(hi&&type>0)PanelBox(b,A(29,Color.White),Color.Transparent,6);
   Mid(name,b.X+b.Width/2,b.Y+b.Height/2,fs,text,true);Place(b,action,tip);
  }
  void Bar(int x,int y,int width,int height,double t,Color col){
   Sq(x,y,width,height,C(0x08192b));int n=(int)(width*Math.Max(0,Math.Min(1,t)));
   if(n>0){Sq(x,y,n,height,col);Sq(x,y,n,2,A(83,Color.White));}
  }
  void Gem(int x,int y,int s,Color color){
   Sq(x-s/2,y-s/2,s,s,color);Sq(x-1,y-s/2-2,2,s+4,color);Sq(x-s/2-2,y-1,s+4,2,color);Sq(x-1,y-1,2,2,ink);
  }
  void Coin(int x,int y){
   Color shade=C(0xb97135),hi=C(0xffefaa);
   Sq(x-6,y-7,12,15,shade);Sq(x-8,y-5,16,11,shade);
   Sq(x-5,y-8,10,14,gold);Sq(x-7,y-6,14,10,gold);Sq(x-4,y-7,8,2,hi);Sq(x-6,y-5,2,5,hi);Sq(x-1,y-4,3,7,C(0xdf9140));Sq(x-1,y-4,1,6,hi);
  }
  void IconAt(int i,int x,int y,Color a,int scale=2){
   string[] pix=new string[]{
    "...####....|..#....#...|..#....#...|##########.|#++++++++#.|.########..|.#..##..#..|.#..++..#..|.########..",
    "###########|#.........#|#.+++..++.#|#......+..#|#..###..#.#|#.#######.#|#..###..#.#|#.+...+...#|###########",
    ".####.####.|#....#....#|#.+++#+++.#|#....#....#|#.+++#++..#|#....#....#|#....#....#|.####.####.|.....#.....",
    "....##.....|...####....|..##++##...|.##....##..|##########.|.#......#..|.#.++...#..|.#.++...#..|##########.",
    "...#####...|..#.....#..|.#########.|.#.......#.|.#..+++..#.|.#########.|.#...#...#.|.#..+++..#.|.#########."
   }[i].Split('|');
   for(int r=0;r<pix.Length;r++)for(int j=0;j<pix[r].Length;j++)if(pix[r][j]!='.')Sq(x+(j-5)*scale,y+(r-4)*scale,scale,scale,pix[r][j]=='#'?a:A(148,a));
  }
  void Tool(int x,int y,int symbol,string tip,Action act,bool on=false){
   var box=R(x-13,y-13,27,27);Color q=Over(box)?ink:on?mint:sub;
   if(Over(box)||on)PanelBox(box,A(28,q),Color.Transparent,4);
   if(symbol==0){Sq(x-4,y-7,8,2,q);Sq(x-3,y-6,6,6,q);Sq(x-6,y,12,2,q);Sq(x-1,y,2,7,q);}
   if(symbol==1){Sq(x-7,y-2,4,5,q);Sq(x-4,y-4,2,9,q);Sq(x-2,y-6,2,13,q);
    if(on){using(var p=new Pen(q,2)){g.DrawArc(p,x-6,y-6,12,13,-56,112);g.DrawArc(p,x-9,y-9,18,19,-46,92);}}
    else {Line(x+2,y-3,x+8,y+3,q,2);Line(x+8,y-3,x+2,y+3,q,2);}
   }
   if(symbol==2){Sq(x-7,y+4,14,2,q);Line(x-4,y-5,x,y-1,q,2);Line(x,y-1,x+4,y-5,q,2);}
   if(symbol==3){Sq(x-6,y+3,12,2,q);}
   if(symbol==4){Line(x-5,y-5,x+5,y+5,q,2);Line(x+5,y-5,x-5,y+5,q,2);}
   if(symbol==5){Line(x-7,y,x-1,y-6,q,2);Line(x-7,y,x-1,y+6,q,2);}
   if(symbol==6){Line(x+7,y,x+1,y-6,q,2);Line(x+7,y,x+1,y+6,q,2);}
   if(symbol==7)Mid("?",x,y,16,q,true);
   if(symbol==8){Line(x-5,y+3,x,y-2,q,2);Line(x,y-2,x+5,y+3,q,2);}
   Place(box,act,tip);
  }
  void FishDraw(int id,Rectangle box,bool right=true,bool shadow=false){
   var state=g.Save();g.SetClip(box,CombineMode.Intersect);
   FishArt.Draw(g,id,box,clock,right,shadow);g.Restore(state);
  }
  string Price(int p){return p.ToString("N0");}
  void Message(string message){toast=message;until=clock+2.4;}
 }
}
