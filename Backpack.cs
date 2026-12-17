using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
namespace Tide {
 public partial class Pier {
  int lootId=8,offerId=-1;
  bool unread,secretPage;
  double offerEnd;
  string ItemType(int id){return id<4?"杂物":id<8?"宝石":Loot.Slots[Loot.Slot(id)];}
  bool Worn(int id){return id>=8&&m.Gear[Loot.Slot(id)]==id;}
  void Wear(int id){
   if(!m.Equip(id))return;
   offerEnd=0;lootId=id;Persist();
   Message((Worn(id)?"已装备 · ":"已卸下 · ")+Loot.Names[id]);
  }
  string SellLabel(int id){return offerId==id&&clock<offerEnd?"确认卖出":"出售 "+Price(Loot.Prices[id]);}
  void SellLoot(int id){
   if(id>=4&&(offerId!=id||clock>=offerEnd)){offerId=id;offerEnd=clock+4;return;}
   offerEnd=0;if(!m.SellItem(id))return;
   if(recentItem==id)Cast();
   Message("已卖出 "+Loot.Names[id]+"   +"+Loot.Prices[id]);Persist();
  }
  void Backpack(){
   T(m.Found.Count(n=>n>0)+" / 20",112,31,15,sub,true);
   T("手动 "+m.HookRate(true)+"%     自动 "+m.HookRate(false)+"%",228,31,15,mint,true);
   T("稀有及以上 "+(100-m.Odds()[0])+"%",450,31,15,blue,true);
   int junk=m.Items.Take(4).Select((v,i)=>v*Loot.Prices[i]).Sum();
   Btn(R(633,13,177,35),clock<confirm?"再次点击确认":"卖杂物"+(junk>0?" +"+Price(junk):""),junk==0?null:(Action)delegate{
    if(clock>=confirm){confirm=clock+4;return;}
    confirm=0;int paid=m.SellJunk();if(recentItem>=0&&recentItem<4)Cast();
    Persist();Message("杂物已清理   +"+paid+" 贝币");
   },gold,"",2);
   for(int j=0;j<20;j++){
    int id=j<8?j:8+(j%4)*3+(j-8)/4;
    bool worn=Worn(id),owned=m.Items[id]>0,selected=lootId==id;
    var b=R(20+(j%4)*130,62+j/4*81,122,74);
    Color color=rank[Loot.Ranks[id]];
    PanelBox(b,selected?C(0x203e55):Over(b)?C(0x253952):owned?card:inset,selected?mint:Over(b)?sub:worn?A(156,mint):edge,6);
    Loot.Draw(g,id,R(b.X+31,b.Y+5,60,45),clock);
    if(!owned)Sq(b.X+7,b.Y+4,b.Width-14,47,A(135,inset));
    if(worn){
     Line(b.X+8,b.Y+13,b.X+11,b.Y+16,mint,2);Line(b.X+11,b.Y+16,b.X+18,b.Y+8,mint,2);
    }else if(m.Found[id]>0)Gem(b.X+12,b.Y+13,4,color);
    if(owned)RightText("×"+m.Items[id],b.Right-7,b.Y+14,12,ink,true);
    Mid(Loot.Names[id],b.X+61,b.Bottom-14,14,owned?color:sub,owned);
    Place(b,delegate{lootId=id;offerEnd=0;});
   }
   int h=lootId,r=Loot.Ranks[h];bool equip=h>=8,on=Worn(h),have=m.Items[h]>0;
   PanelBox(R(550,62,310,398),card,edge,7);
   if(equip){
    int[] costume=(int[])m.Gear.Clone();costume[Loot.Slot(h)]=h;
    var st=g.Save();g.SetClip(R(558,70,294,138),CombineMode.Intersect);
    SeaArt.Coast(g,R(558,70,964,138),clock,m.Zone,0,0,night,0,costume,false);g.Restore(st);
    PanelBox(R(773,78,71,24),A(227,bg),Color.Transparent,5);Mid(on?"已穿戴":"试穿",808,90,13,on?mint:ink,true);
   }else{
    Ball(705,140,61,A(18,rank[r]));Loot.Draw(g,h,R(645,86,120,108),clock);
   }
   T(Loot.Names[h],568,235,19,ink,true);
   RightText(rarity[r]+" · "+ItemType(h),841,235,14,rank[r],true);
   T(Loot.Lore[h],568,266,14,sub);
   Line(569,290,839,290,edge);
   T(equip?Loot.Bonus(h):"单价  "+Loot.Prices[h]+" 贝币",568,316,16,equip?mint:gold,true);
   RightText("持有 "+m.Items[h],841,316,14,ink);
   string note=on?"已生效 · 卸下后可出售":!have?(m.Found[h]>0?"已收集，当前没有库存":"尚未钓到 · 所有钓场均有机会"):equip?"同一部位只能穿戴一件":"累计获得 "+m.Found[h]+" 件";
   T(note,568,354,14,sub);
   if(equip)Btn(R(568,393,127,46),on?"卸下":"装备",have?(Action)delegate{Wear(h);}:null,mint,"",1,16);
   bool canSell=m.Items[h]>(on?1:0);
   Btn(R(equip?706:568,393,equip?135:273,46),on&&!canSell?"穿戴中":SellLabel(h),canSell?(Action)delegate{SellLoot(h);}:null,gold,"",2,15);
  }
 }
}
