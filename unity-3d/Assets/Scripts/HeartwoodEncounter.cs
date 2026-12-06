using UnityEngine;

namespace LostRealms {
 public partial class RealmGame {
  Enemy heartwoodGuardian;
  bool heartwoodAwakened;
  float heartwoodRevealUntil;

  void BindHeartwoodEncounter(){
   heartwoodGuardian=Level==4?Enemies.Find(foe=>foe&&foe.Boss&&foe.Kind==8):null;
   heartwoodAwakened=false;
   heartwoodRevealUntil=0;
  }

  internal bool HeartwoodIsWaiting(Enemy foe)=>
   !Testing&&foe==heartwoodGuardian&&(!heartwoodAwakened||Time.unscaledTime<heartwoodRevealUntil);

  void UpdateHeartwoodEncounter(){
   if(Testing||!heartwoodGuardian||heartwoodGuardian.Health<=0)return;
   bool action=JumpPressed||DashPressed||AttackPressed||ParryPressed||
    SpellPressed||GrapplePressed||Mathf.Abs(yawInput)>.1f||Mathf.Abs(CameraRig.PitchInput)>.1f;
   if(heartwoodAwakened){
    if(action&&Time.unscaledTime<heartwoodRevealUntil){
     heartwoodRevealUntil=0;
     CameraRig.CancelCinematic();
    }
    return;
   }
   if(!Adventure||Adventure.CompletedCount<Adventure.Nodes.Count||!ReachedHeartwoodArena())return;
   heartwoodAwakened=true;
   DialogueCard.Dismiss();
   noticeUntil=0;
   Sound("boss_roar_8",RealmAudio.BossPitch(8));
   // Camera movement or a combat action takes priority over the reveal.
   if(action)return;
   const float duration=1.35f;
   heartwoodRevealUntil=Time.unscaledTime+duration;
   heartwoodGuardian.Visual.Restart("victory");
   CameraRig.PlayHeartwoodReveal(heartwoodGuardian.transform,duration);
  }

  bool ReachedHeartwoodArena(){
   if(!Player.Grounded||World.Route.Count<2)return false;
   Vector3 arena=World.Route[World.Route.Count-1];
   Vector3 approach=World.Route[World.Route.Count-2];
   Vector3 lane=Vector3.ProjectOnPlane(arena-approach,Vector3.up);
   Vector3 offset=Player.transform.position-arena;
   return Mathf.Abs(offset.y)<2.5f&&offset.sqrMagnitude<9f*9f&&
    Vector3.Dot(Player.transform.position-approach,lane)>=lane.sqrMagnitude*.64f;
  }

  bool HeartwoodRevealActive=>heartwoodGuardian&&Time.unscaledTime<heartwoodRevealUntil;

  void DrawHeartwoodCue(){
   if(Event.current.type!=EventType.Repaint||fieldMap||!heartwoodGuardian||heartwoodGuardian.Health<=0)return;
   if(heartwoodAwakened&&Vector3.Distance(Player.transform.position,heartwoodGuardian.transform.position)>19f)return;
   Rect card=new Rect(TouchRouter.LeftHanded?892:24,224,364,66);
   if(!VerdantClearsTouchControls(card))return;
   Panel(card.x,card.y,card.width,card.height);
   Box(new Rect(GameLanguage.IsArabic?card.xMax-3:card.x,card.y+8,3,50),MenuGold);
   string instruction=Adventure&&Adventure.CompletedCount<Adventure.Nodes.Count?"Restore the seals to wake Heartwood."
    :HeartwoodRevealActive?"The guardian awakens."
    :heartwoodAwakened?"Dodge the windup. Strike during recovery.":"Enter the grove to face Heartwood.";
   string title=heartwoodAwakened&&!HeartwoodRevealActive?"Counter the guardian":heartwoodGuardian.DisplayName;
   Text(card.x+15,card.y+5,334,25,title,label);
   Text(card.x+15,card.y+30,334,30,instruction,small);
  }
 }
}
