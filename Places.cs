using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Tide {
 public partial class Pier {
  void Tank(){
   var list=m.Fish.Where(f=>f.InTank).ToList();int num=list.Count;
   T(num+" / 24",132,31,14,sub,true);
   for(int i=0;i<3;i++){int n=i;Btn(R(420+101*i,15,94,32),themeNames[n],delegate{m.Theme=n;Persist();},n==m.Theme?mint:sub,"水族馆背景",n==m.Theme?2:0,13);}
   Btn(R(727,15,90,32),"+ 添加鱼",delegate{Open(1);},mint,"在鱼篓选一条，点击放入水族馆",1,14);
   var state=g.Save();SeaArt.Tank(g,R(20,62,840,304),clock,m.Theme);g.Restore(state);
   int ix=list.FindIndex(f=>f.Serial==tank);if(ix<0&&num>0){ix=0;tank=list[0].Serial;}
   if(num==0){
    PanelBox(R(306,160,268,106),A(222,bg),C(0x388ca0),9);
    Mid("给第一位住客安个家",440,189,17,ink,true);
    Btn(R(361,215,158,35),"从鱼篓挑选",delegate{Open(1);},mint,"",1);
    Mid("点击游动的鱼即可选中，随时可以将它放回鱼篓。",440,411,14,sub);
    return;
   }
   double[] xs=new double[num],ys=new double[num],widths=new double[num],turns=new double[num];
   for(int j=0;j<num;j++){
    Catch f=list[j];double lean=f.Serial*.638+f.Id;
    double time=clock*(.095+((f.Serial*3)%7)*.012)+j*2.4+lean*.09;
    turns[j]=time;
    widths[j]=(83+Math.Min(72,Math.Sqrt(f.Length)*5))*(num>15?.60:num>8?.82:1.04);
    xs[j]=440+(376-widths[j]/2)*Math.Sin(time);
    ys[j]=120+(j*53+22)%175+Math.Sin(clock*.59+lean)*17+Math.Cos(time*1.35)*12;
   }
   for(int it=0;it<12;it++){
    for(int i=0;i<num;i++)for(int j=i+1;j<num;j++){
     double dx=xs[i]-xs[j],dy=(ys[i]-ys[j])*1.58;
     double gap=(widths[i]+widths[j])*.5+5,dist=Math.Sqrt(dx*dx+dy*dy+.015);
     if(dist>=gap)continue;
     double step=(gap-dist)*.46/dist;
     xs[i]+=dx*step;xs[j]-=dx*step;ys[i]+=dy*step/1.58;ys[j]-=dy*step/1.58;
    }
    for(int j=0;j<num;j++){
     xs[j]=Math.Min(837-widths[j]*.5,Math.Max(43+widths[j]*.5,xs[j]));
     ys[j]=Math.Min(345-widths[j]*.35,Math.Max(80+widths[j]*.35,ys[j]));
    }
   }
   for(int j=0;j<num;j++){
    Catch f=list[j];int wide=(int)widths[j],ht=(int)(wide*.71),x=(int)xs[j],y=(int)ys[j];
    Rectangle b=R(x-wide/2,y-ht/2,wide,ht);
    CatchArt(f,b,Math.Cos(turns[j])>0);
    if(f.Shiny){Gem(x-wide/3,y-(int)(ht*.32),6,gold);Gem(x+wide/4,y-(int)(ht*.24),4,ink);}
    if(tank==f.Serial||Over(b)){
     int ty=y-ht/2-6;
     Sq(x-5,ty,11,2,mint);Sq(x-3,ty+2,7,2,mint);Sq(x-1,ty+4,3,2,mint);
    }
    Place(b,delegate{tank=f.Serial;},FishName(f)+" · "+f.Length+" cm");
   }
   Catch sel=list[ix];
   PanelBox(R(20,378,840,82),card,edge,6);
   Tool(44,418,5,"上一条",delegate{tank=list[(ix+num-1)%num].Serial;});
   CatchArt(sel,R(63,388,84,61));
   Tool(165,418,6,"下一条",delegate{tank=list[(ix+1)%num].Serial;});
   int k=FishRank(sel);
   T(FishName(sel)+(sel.Shiny?" · 闪光":""),197,402,17,ink,true);
   T(rarity[k]+"   "+sel.Length+" cm",197,433,14,rank[k],true);
   T(FishLore(sel),382,418,13,sub);
   Btn(R(716,398,125,41),"放回鱼篓",delegate{MoveFish(sel);},mint,"",2);
  }
  void Visit(int z){
   if(!m.Travel(z)){Message("还差 "+Price(Game.Costs[z]-m.Coins)+" 贝币");return;}
   Cast();Persist();Open(0);Message("已抵达"+zoneNames[z]);
  }
  void Port(){
   T("解锁新钓场，购买更好的鱼竿",119,31,14,sub);
   for(int i=0;i<5;i++){
    int n=i,y=62+81*i;
    bool here=m.Zone==i,ok=m.Unlocked[i];
    PanelBox(R(20,y,534,74),here?C(0x193b4c):card,here?mint:edge,7);
    var s=g.Save();g.SetClip(R(29,y+7,139,60),CombineMode.Intersect);SeaArt.Coast(g,R(29,y+7,420,60),clock,n,0,0,night,0,m.Gear,false);g.Restore(s);
    T(zoneNames[i],183,y+22,16,ink,true);
    int seen=m.Records.Skip(i*8).Take(8).Count(x=>x>0);
    T(groupNames[i]+"    "+seen+" / 8",183,y+51,13,FishArt.Colors[i],true);
    FishDraw(i*8+7,R(311,y+9,84,55),true,m.Records[i*8+7]==0);
    Btn(R(405,y+18,133,38),here?"正在钓鱼":ok?"前往":"解锁 "+Price(Game.Costs[i]),here?null:(Action)delegate{Visit(n);},ok?mint:gold,ok?"前往该钓场":"支付贝币，永久解锁并前往",2,14);
   }
   PanelBox(R(569,62,290,398),card,edge,7);
   T("钓竿强化",588,89,18,ink,true);RightText("Lv. "+m.Rod,839,89,16,gold,true);
   Color color=m.Rod>=4?violet:m.Rod>=2?mint:gold;
   for(int i=0;i<48;i++){int x=635+i*3,y=211-i*2;Sq(x,y,i<12?7:5,i<12?7:5,i<12?C(0xb47949):i%8==0?ink:color);}
   Ball(668,200,11,deep);Ball(668,200,7,gold);Ball(668,200,4,card);
   Sq(779,119,1,66,sub);Sq(775,185,9,16,ink);Sq(775,185,9,8,coral);
   for(int i=0;i<5;i++)Sq(590+i*51,243,44,7,i<m.Rod?mint:bg);
   T("抛竿等待时间",590,284,14,sub);RightText(m.WaitFactor==1?"标准":"减少 "+Math.Round(100*(1-m.WaitFactor))+"%",838,284,14,mint,true);
   T("稀有及以上",590,312,14,sub);RightText((100-m.Odds()[0])+"%",838,312,14,gold,true);
   T("强化与装备效果叠加，下次抛竿生效。",590,351,13,sub);
   int cost=m.UpgradeCost;
   Btn(R(589,388,249,49),cost<0?"已满级":"升级鱼竿    "+Price(cost)+" 贝币",cost<0?null:(Action)delegate{
    if(m.Upgrade()){Persist();Message("鱼竿升级成功");}else Message("还差 "+(cost-m.Coins)+" 贝币");
   },gold,"下一次抛竿生效",1,15);
  }
  void HelpPage(){
   T("潮汐猫  /  钓鱼手册",24,31,20,ink,true);
   RightText("本地时间  "+DateTime.Now.ToString("HH:mm")+"    "+(night?"夜间":"白昼"),809,31,15,night?blue:gold,true);
   PanelBox(R(20,60,840,114),card,edge);
   T("当前鱼类概率",39,87,16,ink,true);
   T("抛竿可能遇到鱼 76%  ·  杂物 10%  ·  宝石 7%  ·  装备 7%",227,87,15,sub);
   var odds=m.Odds();
   for(int i=0;i<5;i++){
    int x=38+i*163;
    PanelBox(R(x,111,151,44),A(25,rank[i]),A(110,rank[i]),5);
    T(rarity[i],x+17,133,15,rank[i],true);RightText(odds[i]+"%",x+132,133,17,rank[i],true);
   }
   string[] heads={"收竿","咬钩","昼夜","装备","桌面"};
   string[] info={
    "手动成功率 "+m.HookRate(true)+"%，自动 "+m.HookRate(false)+"%。开启自动时也可抢先点收竿，或在游戏里按空格。",
    "浮漂下沉时留心猫咪的表情和竿尖。感叹号出现后收竿，每竿可提前诱鱼三次。",
    "每天 06:00 天亮，18:00 入夜。图鉴里的太阳和月亮表示专属时段，无标记则全天出没。",
    "背包里可以试穿、装备或出售。每个部位只能装备一件，强化鱼竿可提高稀有鱼概率。",
    "拖动调整位置，右键打开菜单。下箭头切到迷你条，减号隐藏到托盘，叉号保存退出。"};
   for(int i=0;i<5;i++){
    int y=202+i*41;
    T(heads[i],38,y,16,FishArt.Colors[i],true);T(info[i],114,y,15,ink);
   }
   Line(22,395,858,395,edge);
   T("界面大小",34,431,16,ink,true);
   for(int i=0;i<3;i++){
    int n=i;Btn(R(135+113*i,412,104,38),sizeLabels[i],delegate{SetSize(n);},i==m.UiSize?mint:sub,"",i==m.UiSize?2:0,15);
   }
   Btn(R(691,411,157,40),"继续钓鱼",delegate{Open(0);},mint,"",1,16);
  }
 }
}
