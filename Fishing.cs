using System;
using System.Drawing;
using System.Media;
using System.Linq;
namespace Tide {
 public partial class Pier {
  Bite plan;
  bool night,escaped,manualLast,altering;
  int lureCount,recentItem=-1;
  // Temperament is separate from the day/night window. A paired fish in the
  // opposite time window always responds differently to the rod.
  static int Temper(int id){return (id+id/8*2)%3;}
  int Tendency {get{return plan==null||plan.Item?-1:Temper(plan.Id);}}
  static readonly string[] temperament={"追饵型 · 抖竿诱鱼更有效","试探型 · 浮漂会更早出现动静","恋饵型 · 手动收竿的机会更久"};
  double WarningDuration {get{return (1.7+.62*RankNow)*(Tendency==1?1.6:1);}}
  double LureEffect {get{return Tendency==0?.12:.075;}}
  double HoldTime {get{return Tendency==2?13:9;}}
  double Warning {
   get{
    if(phase!=0||plan==null)return 0;
    return Math.Max(0,Math.Min(1,1-(end-clock)/WarningDuration));
   }
  }
  int RankNow {get{return plan==null?0:plan.Rank;}}
  bool Omen {get{return phase==2&&recent!=null&&(recent.Id==31||recent.Altered);}}
  static bool AtNight(DateTime now){return now.Hour<6||now.Hour>=18;}
  static readonly string[] habitLabels={"全天","白昼","夜间"};
  void Cast(){Cast(AtNight(DateTime.Now));}
  void Cast(bool dark){
   night=dark;recent=null;recentItem=-1;start=clock;lureCount=0;jerk=clock-8;escaped=false;
   if(m.BagCount>=Game.Capacity){phase=3;plan=null;altering=false;return;}
   plan=m.Plan(night);
   altering=!plan.Item&&plan.Id/8==3&&plan.Rank==0&&m.Sanity<=0;
   if(altering){plan.Rank=4;plan.Delay*=2.1;}
   end=start+plan.Delay;phase=0;
  }
  void Miss(bool manual){
   phase=4;end=clock+2.9;manualLast=manual;dirty=true;
  }
  void Land(bool manual){
   if(phase!=1||plan==null)return;
   if(!m.Hook(manual)){Miss(manual);return;}
   recent=m.Land(plan,manual);
   if(plan.Item){
    recentItem=plan.Id;if(tab!=6){unread=true;lootId=recentItem;}
   }
   else if(recent==null){phase=3;return;}
   else m.AfterCatch(recent,altering);
   phase=2;end=clock+(Omen?10:6.2);
   if(m.Sound&&Visible)SystemSounds.Asterisk.Play();
   Persist();
  }
  void FishClick(){
   if(phase==1)Land(true);
   else if(phase==0&&Warning<=0&&lureCount<3&&clock-jerk>=1.4){
    jerk=clock;lureCount++;end=Math.Max(clock+WarningDuration+.1,end-plan.Delay*LureEffect);
   }
   else if(phase==3)Open(1);
   else if(phase==2&&recent!=null){Open(1);chosen=recent.Serial;sort=0;}
   else if(phase==2&&recentItem>=0){lootId=recentItem;Open(6);}
   else if(phase==4)Cast();
  }
  void Advance(double stamp,DateTime now){
   clock=stamp;
   bool dark=AtNight(now);
   if(phase==0&&dark!=night)Cast(dark);
   else if(phase==3)night=dark;
   if(phase==0&&clock>=end){
    phase=1;start=clock;end=clock+HoldTime;
    if(m.Sound&&Visible)SystemSounds.Beep.Play();
   }else if(phase==1){
    if(m.Auto&&clock-start>=4.8)Land(false);
    else if(clock>=end){escaped=true;Miss(true);}
   }else if((phase==2||phase==4)&&clock>=end)Cast(dark);
   else if(phase==3&&m.BagCount<Game.Capacity)Cast(dark);
  }
  string FishName(Catch f){return f.Altered?"蚀星幼神":FishArt.Names[f.Id];}
  int FishRank(Catch f){return f.Altered?4:Game.Rarity(f.Id);}
  string FishLore(Catch f){return f.Altered?secretLore:FishArt.Lore[f.Id];}
  const string secretLore="它每打一个嗝，天上就会少一颗星。";
 }
 public partial class Game {
  public int Sanity=100,Mutations=0,LongestMutant=0;
  public void AfterCatch(Catch f,bool mutate){
   if(mutate){
    f.Altered=true;Mutations++;Sanity=100;
    LongestMutant=Math.Max(LongestMutant,f.Length);
    f.Price=Math.Max(1,f.Price*12);
   }else if(f.Id/8==3)Sanity=Math.Max(0,Sanity-(f.Id==31?100:20+5*Rarity(f.Id)));
   else Sanity=Math.Min(100,Sanity+10);
  }
 }
}
