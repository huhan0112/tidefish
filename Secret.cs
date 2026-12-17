using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
namespace Tide {
 public partial class Pier {
  void DayIcon(int x,int y,bool moon){
   if(moon){
    Ball(x,y,7,blue);Ball(x+3,y-3,6,card);Gem(x+5,y-4,2,gold);
   }else{
    Ball(x,y,4,gold);
    for(int i=0;i<8;i++){double a=i*Math.PI/4;Sq(x+(int)(7*Math.Cos(a))-1,y+(int)(7*Math.Sin(a))-1,2,2,gold);}
   }
  }
  void CatchArt(Catch f,Rectangle b,bool right=true){
   if(f.Altered)Mutant(b,right);else FishDraw(f.Id,b,right);
  }
  static Bitmap[,] hiddenArt=new Bitmap[6,2];
  void Mutant(Rectangle b,bool right){
   int frame=(int)(clock*6)%6;int dir=right?1:0;
   if(hiddenArt[frame,dir]==null){
    Bitmap img=new Bitmap(60,42);
    using(Graphics a=Graphics.FromImage(img)){
     Action<int,int,int,int,int> dot=delegate(int x,int y,int w,int h,int col){using(var p=new SolidBrush(C(col)))a.FillRectangle(p,x,y,w,h);};
     int dk=0x110f30,sea=0x2c235b,plum=0x6c3aba,iris=0xb675ff,silk=0x88ffdd,rose=0xff5797,light=0xffde91;
     double t=frame*Math.PI/3;
     for(int side=-1;side<=1;side+=2){
      for(int i=0;i<22;i++){
       int x=30+side*(i+7),y=18-(int)(i*.53+Math.Sin(t)*i*.13);
       int h=(int)(15-i*.6-3*Math.Abs(Math.Sin(i*.48)));
       dot(x,y,1,h+1,dk);if(h>3&&i<21){dot(x,y+1,1,h-2,plum);dot(x,y+2,1,2,iris);if(i%6<4)dot(x,y+h-2,1,1,silk);}
      }
     }
     for(int k=-2;k<=2;k++){
      for(int j=0;j<16;j++){
       int x=30+5*k+(int)(Math.Sin(j*.45+k+t)*2.4+j*k*.21),y=23+j-Math.Abs(k)*2;
       dot(x-3,y,6,3,dk);dot(x-2,y,4,2,plum);dot(x,y,2,2,iris);if(j==15)dot(x,y+1,3,2,silk);
      }
     }
     for(int j=-12;j<=12;j++){
      int w=(int)Math.Sqrt(170-j*j)+1;
      dot(30-w,17+j,w*2,1,dk);
      if(Math.Abs(j)<12){
       dot(31-w,17+j,w*2-2,1,j<0?plum:sea);dot(32-w,17+j,2,1,j<0?iris:plum);
       if(j<-5)dot(33-w,17+j,w,1,iris);
      }
     }
     for(int i=0;i<15;i++){
      int center=30+i-7;int half=4-Math.Abs(i-7)/2;
      dot(center,18-half,1,2*half+1,dk);
      if(half>1)dot(center,19-half,1,2*half-1,rose);
     }
     dot(29,14,3,9,light);dot(30,15,1,7,dk);dot(31,15,2,2,0xffffff);
     for(int i=-1;i<=1;i++){
      int x=30+9*i,y=4+Math.Abs(i)*3;
      dot(x-1,y-3,3,8,dk);dot(x,y-3,1,7,light);dot(x-2,y,5,2,light);dot(x,y,1,1,0xffffff);
     }
     for(int i=0;i<5;i++){int x=10+i*10,y=25+(i%2)*3;dot(x-1,y,3,1,silk);dot(x,y-1,1,3,silk);}
    }
    if(!right)img.RotateFlip(RotateFlipType.RotateNoneFlipX);
    hiddenArt[frame,dir]=img;
   }
   int width=Math.Min(b.Width,b.Height*60/42),height=width*42/60;
   var s=g.Save();g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
   g.DrawImage(hiddenArt[frame,dir],R(b.X+(b.Width-width)/2,b.Y+(b.Height-height)/2,width,height),0,0,60,42,GraphicsUnit.Pixel);g.Restore(s);
  }
  void Secret(){
   Btn(R(694,14,112,33),"返回图鉴",delegate{secretPage=false;},sub);
   PanelBox(R(20,62,464,398),C(0x211c3c),C(0x654984));
   var state=g.Save();g.SetClip(R(29,71,445,187),CombineMode.Intersect);
   SeaArt.Coast(g,R(29,71,1306,187),clock,3,2,0,true,4,m.Gear,true);
   g.Restore(state);
   T("暗潮 · 沉眠海沟",42,289,20,violet,true);
   T("理智 "+m.Sanity,42,328,16,mint,true);RightText("深海污染 "+(100-m.Sanity),458,328,16,coral,true);
   Sq(42,349,416,8,coral);Sq(42,349,416*m.Sanity/100,8,mint);
   T("每钓到一条深渊鱼，污染就会上升。",42,388,15,ink);
   T("其他海域的鱼能恢复理智。古神会让理智瞬间归零。",42,423,15,sub);
   PanelBox(R(500,62,360,398),card,edge);
   bool found=m.Mutations>0;
   Mid(found?"隐藏异变 · 蚀星幼神":"隐藏异变 · ？？？",680,100,19,rank[4],true);
   if(found)Mutant(R(560,127,240,130),true);else FishDraw(31,R(568,127,224,130),true,true);
   Mid(found?secretLore:"理智归零后，普通的深渊鱼会发生异变。",680,290,15,ink);
   Mid(found?"异变 "+m.Mutations+" 次    最大体长 "+m.LongestMutant+" cm":"成功钓起它，理智就会恢复。",680,333,15,sub);
   Btn(R(535,382,290,48),m.Zone==3?"回到钓场":m.Unlocked[3]?"前往沉眠海沟":"前往码头解锁",delegate{if(m.Zone==3)Open(0);else if(m.Unlocked[3])Visit(3);else Open(4);},violet,"",2,16);
  }
 }
}
