using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
namespace Tide {
 public partial class Pier {
  int sellId=-1;double sellTime;
  bool ConfirmSale(Catch fish){return sellId==fish.Serial&&clock<sellTime;}
  void Offer(Catch f){
   if((f.Altered||f.Shiny||Game.Rarity(f.Id)>=3)&&!ConfirmSale(f)){
    sellId=f.Serial;sellTime=clock+4;Message("珍贵渔获，再点一次确认出售");return;
   }
   sellTime=0;SellFish(f);
  }
  void Tile(int id,Rectangle b,bool selected,Action action,Catch f=null){
   bool known=m.Records[id]>0;
   int k=f==null?Game.Rarity(id):FishRank(f),cx=b.X+b.Width/2;
   PanelBox(b,selected?C(0x203e55):Over(b)?C(0x203952):card,selected?mint:Over(b)?sub:edge,6);
   if(selected)Sq(b.X+1,b.Y+10,3,b.Height-20,mint);
   Color rc=rank[k];
   T(f==null?"#"+(id+1).ToString("00"):rarity[k],b.X+12,b.Y+15,12,f==null?sub:rc,true);
   if(f==null)RightText(rarity[k],b.Right-12,b.Y+15,12,rc,true);
   else if(f.Shiny)Gem(b.Right-17,b.Top+16,7,gold);
   int bh=b.Height-51;
   var art=R(b.X+17,b.Y+22+(int)(1.9*Math.Sin(clock*2+id)),b.Width-34,bh);
   if(f!=null)CatchArt(f,art);else FishDraw(id,art,true,!known);
   if(f==null&&Game.Habit(id)>0)DayIcon(b.X+16,b.Bottom-42,Game.Habit(id)==2);
   if(f==null)Mid(known?FishArt.Names[id]:"未发现",cx,b.Bottom-16,14,known?ink:sub,true);
   else{T(FishName(f),b.X+12,b.Bottom-16,14,ink,true);RightText(f.Length+" cm",b.Right-12,b.Bottom-16,12,sub);}
   Place(b,action);
  }
  void Detail(int id,Catch f=null){
   int k=f==null?Game.Rarity(id):FishRank(f);Color hue=rank[k];bool known=m.Records[id]>0;
   PanelBox(R(563,62,296,398),card,edge,9);
   T(groupNames[id/8]+"  /  "+rarity[k],582,85,13,hue,true);
   RightText(f==null?"#"+(id+1).ToString("00"):f.Shiny?"闪光 ×2.5":f.Length==m.Records[id]?"最大纪录":"",840,85,13,gold,true);
   Ball(711,161,65,A(13,hue));Ball(711,161,53,A(13,hue));
   for(int j=0;j<9;j++){
    int dx=j%2==0?1:-1;Gem(711+dx*(76+(j*23)%42),114+(int)((j*31+clock*6)%100),j%3==0?3:1,A(80,hue));
   }
   var art=R(607,107+(int)(3*Math.Sin(clock*2)),208,108);
   if(f!=null)CatchArt(f,art);else FishDraw(id,art,true,!known);
   Mid(f!=null?FishName(f):known?FishArt.Names[id]:"未发现",711,243,21,ink,true);
   Mid(f!=null?FishLore(f):known?FishArt.Lore[id]:zoneNames[id/8]+"有未知的生物出没。",711,272,13,sub);
   if(f!=null)Line(584,294,839,294,edge);else Mid(temperament[Temper(id)],711,295,13,mint,true);
   if(f!=null){
    T("体长",585,316,13,sub);RightText(f.Length+" cm",837,316,16,ink,true);
    T("售价",585,345,13,sub);RightText(Price(f.Price)+" 贝币",837,345,16,gold,true);
    Btn(R(582,371,123,40),ConfirmSale(f)?"确认出售":"卖掉",delegate{Offer(f);},gold,"出售所选的这一条",2,15);
    Btn(R(715,371,125,40),"放入水族馆",delegate{MoveFish(f);},mint,"放入的鱼不会被批量出售",1,15);
    Btn(R(582,420,258,29),"查看图鉴",delegate{Open(3);book=id/8;species=id;secretPage=f.Altered;},sub,"",0,13);
   }else{
    T("出没钓场",585,324,13,sub);RightText(zoneNames[id/8]+" · "+habitLabels[Game.Habit(id)],837,324,14,ink,true);
    T("累计钓获",585,349,13,sub);RightText(m.Counts[id]+" 条",837,349,14,ink,true);
    T("最大体长",585,375,13,sub);RightText(known?m.Records[id]+" cm":"—",837,375,14,ink,true);
    Btn(R(582,401,258,40),book==m.Zone?"回到钓场":m.Unlocked[book]?"前往"+zoneNames[book]:"前往码头解锁",delegate{
     if(m.Zone==book)Open(0);else if(m.Unlocked[book])Visit(book);else Open(4);
    },mint,"",2);
   }
  }
  void Bag(){
   var fish=m.Fish.Where(f=>!f.InTank);
   if(sort==1)fish=fish.OrderByDescending(f=>f.Price);if(sort==2)fish=fish.OrderByDescending(f=>f.Length);
   var list=fish.ToList();int n=list.Count;int extras=m.ExtrasValue();
   T(n+" / "+Game.Capacity,115,31,14,sub,true);
   Btn(R(514,15,117,31),new[]{"按入篓时间","按售价排序","按体长排序"}[sort],delegate{sort=(sort+1)%3;page=0;chosen=-1;},sub,"点击切换排序",0,13);
   Btn(R(641,15,174,31),clock<confirm?"再点确认 +"+Price(extras):"卖重复鱼"+(extras>0?" +"+Price(extras):""),extras==0?null:(Action)SellAll,gold,"保留每种最大个体和所有闪光鱼，水族馆不参与出售",2,13);
   if(n==0){
    PanelBox(R(20,64,840,394),card,edge,8);
    FishDraw(0,R(363,144,154,102));Mid("鱼篓还是空的",440,282,20,ink,true);
    Mid("钓到鱼后，在这里挑选住进水族馆的伙伴。",440,321,14,sub);
    Btn(R(366,359,148,40),"回去钓鱼",delegate{Open(0);},mint,"",1);return;
   }
   int pages=(n+8)/9,ix=list.FindIndex(f=>f.Serial==chosen);
   page=ix<0?Math.Min(page,pages-1):ix/9;
   if(ix<0){ix=page*9;chosen=list[ix].Serial;}
   for(int j=0;j<9&&j+page*9<n;j++){
    Catch f=list[j+page*9];Tile(f.Id,R(20+(j%3)*179,62+j/3*121,170,112),chosen==f.Serial,delegate{chosen=f.Serial;},f);
   }
   T("重复出售保留最大个体和闪光鱼",20,443,13,sub);
   if(page>0)Tool(414,444,5,"上一页",delegate{chosen=-1;page--;});
   Mid((page+1)+" / "+pages,473,444,14,sub,true);
   if(page+1<pages)Tool(531,444,6,"下一页",delegate{chosen=-1;page++;});
   Detail(list[ix].Id,list[ix]);
  }
  void Book(){
   T(m.Seen+" / 40",115,31,14,sub,true);Bar(193,27,146,7,m.Seen/40.0,mint);
   if(secretPage){Secret();return;}
   Btn(R(386,15,154,32),m.Mutations>0?"暗潮 · 已异变":"暗潮 · 理智 "+m.Sanity,delegate{secretPage=true;},violet,"",2,14);
   RightText("累计钓获  "+m.Total+" 条",808,31,14,sub,true);
   for(int i=0;i<5;i++){
    int n=i;Btn(R(20+i*107,62,99,35),groupNames[i],delegate{book=n;species=n*8;},book==i?FishArt.Colors[i]:sub,"",book==i?2:0);
   }
   for(int j=0;j<8;j++){
    int id=book*8+j;Tile(id,R(20+(j%4)*134,109+j/4*151,126,141),species==id,delegate{species=id;});
   }
   int found=m.Records.Skip(8*book).Take(8).Count(k=>k>0);
   T(zoneNames[book]+"    "+found+" / 8",22,438,14,FishArt.Colors[book],true);
   RightText(night?"夜间 · 月亮标记的鱼正在活动":"白昼 · 太阳标记的鱼正在活动",547,438,13,sub);
   Detail(species);
  }
 }
}
