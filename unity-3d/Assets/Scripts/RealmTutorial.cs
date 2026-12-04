using UnityEngine;
namespace LostRealms {
 // First steps (idea from the open world's OpenWorldFirstSteps): one-time contextual lessons that appear the first
 // time each situation happens, worded for the device (keys on desktop, button names on touch). Each lesson is a bit
 // in Progress.tipsSeen (bit 1 is the older parry tip in Enemy), so it shows once per save; NEW JOURNEY resets it.
 // Lessons never overwrite a story line or objective (they wait while a notice is up) and are spaced 9 s apart.
 // Skipped under -realmTest so story/notice checks stay deterministic. RealmTutorial.Enabled=false = off.
 public sealed class RealmTutorial:MonoBehaviour {
  public static bool Enabled=true;
  public static int Shown{get;private set;}
  const int Strike=2,Dodge=4,Spell=8,Gate=16,Checkpoint=32,Power=64,Weapon=128;
  float next,lastLesson=-99f;
  static bool Touch=>Application.isMobilePlatform;
  void Update(){
   var g=RealmGame.I;
   if(!Enabled||RealmGame.Testing||!g||g.Screen!=GameScreen.Playing||!g.Player||g.Save==null)return;
   if(Time.unscaledTime<next)return;next=Time.unscaledTime+.25f;
   if(g.NoticeActive||Time.unscaledTime-lastLesson<9f)return;
   var hero=g.Player;int seen=g.Save.tipsSeen;
   float nearest=NearestFoe(g,hero.transform.position);
   if(Need(seen,Strike)&&nearest<7f){Teach(g,Strike,Touch?"Tap BLADE to strike. Keep hitting to build a COMBO.":"Press J to strike. Keep hitting to build a COMBO.");return;}
   if(Need(seen,Dodge)&&hero.Health<hero.MaxHealth){Teach(g,Dodge,Touch?"Tap DODGE to roll away. Dodge just as a blow lands for a PERFECT DODGE.":"Press SHIFT to dodge. Dodge just as a blow lands for a PERFECT DODGE.");return;}
   if(Need(seen,Gate)&&(g.Coins>0||g.Gems>0)){Teach(g,Gate,"Restore the chapter objectives to awaken the realm gate. Collect coins and gems for extra stars.");return;}
   if(Need(seen,Checkpoint)&&g.CheckpointActive){Teach(g,Checkpoint,"Checkpoint awakened. If you fall, you return here.");return;}
   if(Need(seen,Weapon)&&g.Save.equippedWeapon>=0){Teach(g,Weapon,"New weapon equipped! Change your loadout in the ARSENAL from the pause menu.");return;}
   if(!Need(seen,Strike)&&Need(seen,Spell)&&g.Level>=2&&nearest<12f&&hero.Energy>=15f){Teach(g,Spell,Touch?"Tap SPELL to cast a homing bolt. Hold it for a charged blast.":"Press F to cast a homing bolt. Hold F for a charged blast.");return;}
   if(!Need(seen,Spell)&&Need(seen,Power)&&g.Level>=3&&nearest<10f&&hero.Energy>=28f){Teach(g,Power,Touch?"Tap POWER to unleash your element. Foes take extra damage from their weak element.":"Press K to unleash your element. Foes take extra damage from their weak element.");return;}
  }
  static bool Need(int seen,int bit)=>(seen&bit)==0;
  void Teach(RealmGame g,int bit,string message){lastLesson=Time.unscaledTime;Shown++;g.TriggerTip(bit,message,6f);}
  static float NearestFoe(RealmGame g,Vector3 p){
   float best=float.MaxValue;
   foreach(var e in g.Enemies){if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;float d=(e.transform.position-p).sqrMagnitude;if(d<best)best=d;}
   return best==float.MaxValue?best:Mathf.Sqrt(best);
  }
 }
}
