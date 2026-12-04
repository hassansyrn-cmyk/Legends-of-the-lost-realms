using UnityEngine;

namespace LostRealms {
 // Ch 10 Whiteout Guardian bespoke controller (Phase 1):
 // Replaces the shared Heartwood golem clone AI with glacial spires,
 // blizzard nova rings + frost bolts, a DeckAhead frost slide charge,
 // melee cleave combo, and interactive Frost Monoliths on phase changes.
 public partial class Enemy {
  public bool IsWhiteoutBoss=>Boss&&Kind==10;
  public int WhiteoutMoveCount{get;private set;}
  int whiteoutSeenPhase=1,whiteoutMove;
  float whiteoutNext,whiteoutChargeUntil;
  Vector3 whiteoutDir;bool whiteoutContact,whiteoutComboPending;

  void UpdateWhiteoutBoss(float dt){
   var g=RealmGame.I;
   if(g==null||g.Screen!=GameScreen.Playing||state==State.Dead)return;
   if(whiteoutSeenPhase!=phase){
    whiteoutSeenPhase=phase;whiteoutChargeUntil=0f;ClearGlow();if(warning){Destroy(warning);warning=null;}
    state=State.Recover;timer=1.45f;
    poseState="victory";poseUntil=g.Elapsed+1.3f;Visual.Restart("victory");
    whiteoutNext=g.Elapsed+1.8f;
    bossAddAt=g.Elapsed+5f;
    BossArenaMechanics.SpawnFrostMonoliths(this);
    g.Sound("boss_roar_"+Kind,RealmAudio.BossPitch(Kind));g.Sound("frost_cast");
    g.CameraRig.Shake=.3f;
    return;
   }
   timer-=dt;
   Vector3 delta=g.Player.transform.position-transform.position;delta.y=0f;
   float distance=delta.magnitude;
   if(whiteoutChargeUntil>g.Elapsed){
    Visual.Play("run_fast");
    if(!DeckAhead(whiteoutDir)){whiteoutChargeUntil=0f;state=State.Recover;timer=1f;return;}
    MoveBodyTo(Clamp(transform.position+whiteoutDir*7.6f*dt),7.6f,dt);
    KenneyPuff.Burst(transform.position+Vector3.up*.2f,new Color(.78f,.94f,1f),2,.5f);
    if(distance<1.95f&&!whiteoutContact){
     whiteoutContact=true;
     if(g.Player.Damage(2+(g.Realm>=2?1:0),transform.position))g.Player.ApplyForce(whiteoutDir*7.5f+Vector3.up*2f);
     whiteoutChargeUntil=0f;state=State.Recover;timer=1f;
    }
    return;
   }
   if(state==State.Patrol||state==State.Notice){
    Face(g.Player.transform.position,dt);
    if(distance>2.5f){
     MoveTo(g.Player.transform.position,(phase>=3?1.3f:1f)*2.1f,dt);
     Visual.Play(LocomotionMoving?(phase>=2?"run":"walk"):"idle");
    }else Visual.Play("idle");
    if(timer>0f||g.Elapsed<whiteoutNext)return;
    // Distance-reactive Frost Guardian selection
    if(phase>=3&&distance>5.2f&&distance<13.5f){whiteoutMove=3;}
    else if(phase>=2&&distance<4.4f&&(attackCount%2==0)){whiteoutMove=2;}
    else if(distance>4.2f){whiteoutMove=1;}
    else{whiteoutMove=0;}
    attackCount++;WhiteoutMoveCount++;
    whiteoutDir=delta.sqrMagnitude>.01f?delta.normalized:transform.forward;
    target=Clamp(g.Player.transform.position);target.y=baseY;
    attackOrigin=transform.position;
    whiteoutComboPending=whiteoutMove==0&&phase>=2;
    state=State.Windup;
    if(whiteoutMove==3){
     timer=.85f;Visual.PlayTimed("victory",timer);
     warning=CombatTelegraph.Create(Clamp(attackOrigin+whiteoutDir*3.2f),2f,timer,g.World.transform);
     g.Sound("boss_warning",RealmAudio.BossPitch(Kind));
    }else if(whiteoutMove==2){
     timer=1.15f;Visual.Restart("attack_2");
     warning=CombatTelegraph.Create(transform.position,3.8f,timer,g.World.transform);
     g.Sound("frost_cast");
    }else if(whiteoutMove==1){
     timer=1.1f;Visual.PlayTimed("cast",timer+.3f);
     int count=phase>=2?4:3;
     for(int i=0;i<count;i++){
      Vector3 pt=Clamp(attackOrigin+whiteoutDir*(2.2f+i*2.3f));
      if(i==0)warning=CombatTelegraph.Create(pt,1.5f,timer,g.World.transform);
      else CombatTelegraph.Create(pt,1.5f,timer,g.World.transform);
     }
     g.Sound("frost_cast");
    }else{
     timer=whiteoutComboPending?.58f:.85f;Visual.Restart("attack");
     warning=CombatTelegraph.Create(Clamp(attackOrigin+whiteoutDir*1.9f),1.95f,timer,g.World.transform);
     g.Sound("enemy_warning");
    }
    return;
   }
   if(state==State.Windup){
    Visual.Play(whiteoutMove==3?"victory":whiteoutMove==2?"attack_2":whiteoutMove==1?"cast":"attack");
    Glow(new Color(.35f,.85f,1f),.2f);
    if(timer>0f)return;
    ClearGlow();if(warning){Destroy(warning);warning=null;}
    state=State.Attack;timer=.48f;whiteoutNext=g.Elapsed+(phase>=3?2.1f:2.7f);
    int dmg=2+(phase>=3?1:0);
    if(whiteoutMove==3){
     whiteoutChargeUntil=g.Elapsed+1.2f;whiteoutContact=false;Visual.Restart("run_fast");g.Sound("enemy_dash");
    }else if(whiteoutMove==2){
     StrikeZone.Create(transform.position,3.8f,dmg,.01f);
     Vfx.Play("ga_vfx_Shockwave_01",transform.position+Vector3.up*.15f,Quaternion.identity,1.8f);
     Vfx.Play("ga_vfx_Explosion_02",transform.position+Vector3.up*.35f,Quaternion.identity,1.4f);
     KenneyPuff.Burst(transform.position+Vector3.up*.25f,new Color(.78f,.95f,1f),22,1.8f);
     int bolts=phase>=3?6:4;
     for(int i=0;i<bolts;i++)EnemyBolt.Create(transform.position+Vector3.up*1.2f,Quaternion.Euler(0,i*(360f/bolts),0)*Vector3.forward,6.2f,1,true,1);
     g.Sound("frost_cast");g.CameraRig.Shake=.4f;
    }else if(whiteoutMove==1){
     int count=phase>=2?4:3;
     for(int i=0;i<count;i++){
      Vector3 pt=Clamp(attackOrigin+whiteoutDir*(2.2f+i*2.3f));
      StrikeZone.Create(pt,1.5f,dmg,.02f+i*.14f);
      Vfx.Play("ga_vfx_Explosion_02",pt+Vector3.up*.2f,Quaternion.identity,1.05f);
     }
     g.Sound("boss",RealmAudio.BossPitch(Kind));
    }else{
     Vector3 strike=Clamp(attackOrigin+whiteoutDir*1.9f);strike.y=baseY;
     StrikeZone.Create(strike,1.95f,dmg,.01f);
     KenneyPuff.Burst(strike+Vector3.up*.2f,new Color(.8f,.95f,1f),12,1.1f);
     g.Sound("boss",RealmAudio.BossPitch(Kind));
    }
   }else if(state==State.Attack){
    if(timer>0f)return;
    if(whiteoutComboPending){
     whiteoutComboPending=false;state=State.Windup;timer=.52f;
     Face(g.Player.transform.position,.4f);whiteoutDir=transform.forward;attackOrigin=transform.position;
     Visual.Restart("attack_2");
     warning=CombatTelegraph.Create(Clamp(attackOrigin+whiteoutDir*2f),2f,timer,g.World.transform);
     g.Sound("enemy_warning");
    }else{
     state=State.Recover;timer=Mathf.Max(.75f,1.2f-.12f*phase);
     Visual.Play("idle");
    }
   }else{
    Visual.Play("idle");
    if(timer<=0f){state=State.Notice;timer=.18f;}
   }
  }
 }
}
