using System;
using System.Drawing;
using System.Windows.Forms;

namespace Tide {
 public partial class Pier {
  static readonly string[] tabnames={"鱼篓","水族馆","图鉴","码头","背包"};
  static readonly Color[] tabcols={C(0xffd17b),C(0x67efcd),C(0xcbafff),C(0x79c7ff),C(0xffaf9c)};
  void Coast(int y,bool compact){
   var s=g.Save();
   g.SetClip(compact?R(0,0,114,54):R(0,y,880,112));
   SeaArt.Coast(g,compact?R(0,0,378,54):R(0,y-6,880,126),clock,m.Zone,phase==4?3:phase,Warning,night,RankNow,m.Gear,Omen);
   if(!compact&&phase==0&&clock-jerk<1.3){
    double t=(clock-jerk)/1.3;int w=(int)(15+36*t);
    using(Pen p=new Pen(A((int)(255*(1-t)),ink),2))g.DrawEllipse(p,218-w,y+78-w/4,2*w,w/2);
   }
   g.Restore(s);Place(compact?R(0,0,114,54):R(0,y,269,112),FishClick);
  }
  void SunMoon(int x,int y){
   if(night){
    Ball(x,y,9,C(0xa5ccff));Ball(x+4,y-3,8,bg);Gem(x+7,y-5,3,gold);
   }else{
    Ball(x,y,6,gold);
    for(int j=0;j<8;j++){double a=j*Math.PI/4;Sq(x+(int)(10*Math.Cos(a))-1,y+(int)(10*Math.Sin(a))-1,3,3,gold);}
   }
  }
  void DockBar(){
   int y=DockY;
   Coast(y,false);
   PanelBox(R(267,y+5,608,102),A(249,bg),C(0x476283),8);
   Line(513,y+18,513,y+94,edge);
   if(phase==2&&(recent!=null||recentItem>=0))ResultBar(y);
   else{
    string title=phase==3?"鱼篓已满":phase==4?(escaped?"错过咬钩":manualLast?"脱钩了":"自动失手"):phase==1?rarity[RankNow]+" · 咬钩！":Warning>0?"浮漂动了":zoneNames[m.Zone];
    Color tone=phase==1?rank[RankNow]:phase==4?coral:ink;
    T(title,282,y+32,18,tone,true);SunMoon(437,y+32);T(night?"夜间":"白昼",455,y+32,15,night?blue:gold,true);
    string label=phase==1?"立即收竿":phase==3?"整理鱼篓":phase==4?"再抛一竿":Warning>0?"等它咬钩":lureCount>=3?"静候咬钩":clock-jerk<1.4?"水波荡漾":"抖竿诱鱼";
    bool locked=phase==0&&(Warning>0||lureCount>=3||clock-jerk<1.4);
    Btn(R(281,y+56,116,37),label,locked?null:(Action)FishClick,phase==1?rank[RankNow]:mint,"",1,16);
    Rectangle box=R(405,y+56,95,37);
    PanelBox(box,C(0x213950),Over(box)?mint:edge,6);
    T("自动",413,y+74,15,ink,true);PanelBox(R(452,y+65,38,19),m.Auto?mint:C(0x0b1c2d),Color.Transparent,4);
    Sq(m.Auto?474:455,y+68,13,13,m.Auto?deep:sub);Place(box,SaveAuto);
   }
   Coin(536,y+27);T(Price(m.Coins),552,y+26,17,gold,true);
   Tool(675,y+25,7,"",delegate{Open(tab==5?0:5);});
   Tool(710,y+25,0,"",delegate{TopMost=m.Top=!m.Top;Persist();},m.Top);
   Tool(745,y+25,1,"",SoundToggle,m.Sound);
   Tool(780,y+25,2,"",Shrink);Tool(815,y+25,3,"",Hide);
   Tool(850,y+25,4,"",Close);
   if(error)RightText("存档!",661,y+26,12,coral,true);
   for(int i=0;i<5;i++){
    int n=i==4?6:i+1;var b=R(526+i*68,y+44,63,54);bool on=tab==n;
    Color hue=tabcols[i];
    PanelBox(b,on?A(45,hue):Over(b)?C(0x28435e):card,on?hue:Over(b)?ink:edge,5);
    IconAt(i,b.X+30,y+59,hue);Mid(tabnames[i],b.X+31,y+84,14,on?hue:ink,true);
    if(i==0&&m.BagCount>0){
     int w=m.BagCount>=100?27:20;
     PanelBox(R(b.Right-w+4,b.Y-4,w,16),gold,Color.Transparent,4);
     Mid(""+m.BagCount,b.Right-w/2+4,b.Y+4,11,deep,true);
    }
    if(i==4&&unread)Gem(b.Right-8,b.Top+7,6,gold);
    Place(b,delegate{Open(tab==n?0:n);});
   }
  }
  void ResultBar(int y){
   bool item=recentItem>=0;
   int id=item?recentItem:recent.Id;
   int k=item?Loot.Ranks[id]:FishRank(recent);
   if(item)Loot.Draw(g,id,R(280,y+11,66,44),clock);else CatchArt(recent,R(280,y+11,66,44));
   T(item?Loot.Names[id]:FishName(recent),351,y+24,17,ink,true);
   T(item?rarity[k]+"   "+ItemType(id):(recent.Shiny?"闪光 ":"")+rarity[k]+"   "+recent.Length+" cm",351,y+46,13,rank[k],true);
   if(item?m.Found[id]==1:m.Counts[id]==1)RightText("新",495,y+24,13,mint,true);
   Place(R(278,y+10,225,45),FishClick);
   if(item){
    Btn(R(281,y+61,106,34),"查看背包",FishClick,mint,"",1,14);
    if(id>=8)Btn(R(394,y+61,105,34),Worn(id)?"已穿戴":"装备",Worn(id)?null:(Action)delegate{Wear(id);},gold,"",2,14);
    else Btn(R(394,y+61,105,34),SellLabel(id),delegate{SellLoot(id);},gold,"",2,14);
   }else{
    Btn(R(281,y+61,106,34),ConfirmSale(recent)?"确认出售":"出售 "+recent.Price,delegate{if(recent!=null)Offer(recent);},gold,"",2,14);
    Btn(R(394,y+61,105,34),"入水族馆",delegate{if(recent!=null)MoveFish(recent);},mint,"",1,14);
   }
  }
  void MiniBar(){
   Coast(0,true);
   if(phase==2&&(recent!=null||recentItem>=0)){
    if(recentItem>=0)Loot.Draw(g,recentItem,R(118,5,43,44),clock);
    else CatchArt(recent,R(118,5,43,44));
    T(recentItem>=0?Loot.Names[recentItem]:FishName(recent),165,26,14,ink,true);
   }else{
    string label=phase==3?"鱼篓已满":phase==4?"脱钩了":phase==1?rarity[RankNow]+" · 收竿":Warning>0?"浮漂动了":night?"夜钓":"垂钓中";
    Mid(label,173,17,15,phase==1?rank[RankNow]:ink,true);
    Mid(m.Auto?"自动收竿":"手动收竿",173,38,13,m.Auto?mint:sub);
   }
   Place(R(114,0,119,54),FishClick);
   Tool(247,27,8,"",delegate{Open(0);});Tool(282,27,3,"",Hide);
  }
  void Sheet(){
   Sq(0,0,880,480,bg);int icon=tab==6?4:tab-1;
   Sq(0,0,880,2,tab!=5?tabcols[icon]:mint);
   if(tab!=5){IconAt(icon,33,30,tabcols[icon]);T(tabnames[icon],55,31,20,ink,true);}
   Tool(848,30,4,"",delegate{Open(0);});
   if(tab==1)Bag();else if(tab==2)Tank();else if(tab==3)Book();else if(tab==4)Port();else if(tab==6)Backpack();else HelpPage();
   Line(0,479,879,479,edge);
  }
 }
}
