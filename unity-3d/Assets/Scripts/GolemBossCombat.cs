using UnityEngine;
namespace LostRealms {
 // Golem boss controller (Sep 2026 boss-animation pass): the three realm
 // guardians (kinds 8/9/10, the Dungeon Mason golem) previously reused the
 // generic enemy AI with a single swing. This partial mirrors LavaBossCombat:
 // melee combos (Attack01 → Attack02), a telegraphed ground slam (radial
 // StrikeZone + shockwave), a phase-3 charge, Victory pose on phase
 // transitions and a GetHit stagger when heavy hits interrupt their attacks.
 // Extra clips come from Animations/<Role>_{attack_2,victory,gethit} baked by
 // GolemBossSetup, resolved through CharacterVisual.extraClips.
 public partial class Enemy {
  public bool IsGolemBoss=>Boss&&(Kind==8||Kind==9||Kind==10);
  public bool IsDesertLavaGuardian=>Boss&&Kind==9;
  public int LavaEruptionCount {get;private set;}
  float eruptionReady;
  int golemSeenPhase=1;int golemMove;bool golemComboPending;bool golemHitThisCharge;
  float slamReady,chargeReady,chargeUntil;Vector3 chargeDir;
  // Pose override: while set, the AI pauses and the pose clip plays out
  // (victory / gethit / dizzy). Shared with the LavaBoss warden.
  float poseUntil;string poseState="idle";
  void LavaErupt(Vector3 point){
   point.y=baseY;StrikeZone.Create(point,1.65f,2,.01f);
   Vfx.Play("ga_vfx_Explosion_02",point+Vector3.up*.2f,Quaternion.identity,1.4f);
   KenneyPuff.Burst(point+Vector3.up*.25f,new Color(1f,.32f,.06f),16,1.1f);
  }
  void UpdateGolemBoss(float dt){
   var g=RealmGame.I;
   if(g==null||g.Screen!=GameScreen.Playing||state==State.Dead)return;
   if(golemSeenPhase!=phase){
    // Phase transition: victory flourish + arena shockwave, then a shorter
    // summon cooldown keeps phase 2/3 busy.
    golemSeenPhase=phase;ClearGlow();if(warning){Destroy(warning);warning=null;}
    state=State.Recover;timer=1.5f;
     poseState="victory";poseUntil=g.Elapsed+1.35f;Visual.Restart("victory");
     slamReady=g.Elapsed+(3.5f-g.Realm*.5f);chargeReady=g.Elapsed+(5f-g.Realm*.5f);
    bossAddAt=g.Elapsed+5f;
    if(Kind==8&&phase>=2)BossArenaMechanics.SpawnRootTethers(this);
     g.Sound("boss_roar_"+Kind,RealmAudio.BossPitch(Kind));g.CameraRig.Shake=.3f;
    return;
   }
   timer-=dt;
   Vector3 delta=g.Player.transform.position-transform.position;delta.y=0;
   float distance=delta.magnitude;
   // Charge in progress: bulldoze toward the locked direction.
   if(chargeUntil>g.Elapsed){
    Visual.Play("run_fast");
    if(!DeckAhead(chargeDir)){chargeUntil=0;state=State.Recover;timer=1f;return;}
    MoveBodyTo(Clamp(transform.position+chargeDir*7.8f*dt),7.8f,dt);
    if(distance<1.9f&&!golemHitThisCharge){
      golemHitThisCharge=true;
      if(g.Player.Damage(2+(g.Realm>=2?1:0),transform.position))g.Player.ApplyForce(delta.normalized*8f+Vector3.up*2.5f);
     chargeUntil=0;state=State.Recover;timer=1f;
    }
    return;
   }
   if(state==State.Patrol||state==State.Notice){
    Face(g.Player.transform.position,dt);
    if(distance>2.2f){
     MoveTo(g.Player.transform.position,(phase>=3?1.35f:1f)*1.9f,dt);
     Visual.Play(IsDesertLavaGuardian&&!LocomotionMoving?"idle":phase>=2?"run":"walk");
    }else Visual.Play("idle");
    if(timer>0)return;
    if(IsDesertLavaGuardian&&distance<16f&&g.Elapsed>=eruptionReady){
     golemMove=10;golemComboPending=false;state=State.Windup;timer=1.25f;
     target=Clamp(g.Player.transform.position);target.y=baseY;
     Visual.PlayTimed("cast",timer);warning=CombatTelegraph.Create(target,1.65f,timer,g.World.transform);
     if(phase>=2)foreach(float side in new[]{-1f,1f})CombatTelegraph.Create(Clamp(target+transform.right*side*3.6f),1.65f,timer,g.World.transform);
     g.Sound("boss_warning",RealmAudio.BossPitch(Kind));return;
    }
    // Attack selection: slam (close, phase 2+), charge (mid, phase 3),
    // otherwise a melee swing that may combo into a second.
    if(phase>=2&&distance<4.8f&&g.Elapsed>=slamReady){
     golemMove=9;state=State.Windup;timer=1.15f;golemComboPending=false;
     target=transform.position;target.y=baseY;
     Visual.Restart("attack_2");
      warning=CombatTelegraph.Create(transform.position,3.8f,timer,g.World.transform);
      g.Sound("boss_warning",RealmAudio.BossPitch(Kind));
      return;
    }
     if(phase>=3&&distance>5f&&distance<13f&&g.Elapsed>=chargeReady){
      chargeDir=delta.normalized;chargeReady=g.Elapsed+(7f-g.Realm);
      if(IsDesertLavaGuardian){golemMove=11;state=State.Windup;timer=.75f;golemComboPending=false;Visual.PlayTimed("victory",timer);warning=CombatTelegraph.Create(Clamp(transform.position+chargeDir*3.5f),2.2f,timer,g.World.transform);g.Sound("boss_warning");return;}
      chargeUntil=g.Elapsed+1.25f;
     golemHitThisCharge=false;state=State.Attack;timer=1.3f;
     Visual.Restart("run_fast");
     g.Sound("enemy_dash");
     return;
    }
    if(distance<3f){
     if(RealmGame.Testing)golemMove=attackCount++%5;
     else{attackCount++;golemMove=phase>=3&&(attackCount%2==0)?1:(attackCount%5);}
     golemComboPending=golemMove==1||(phase>=2&&golemMove==3);
     target=g.Player.transform.position;target.y=baseY;
     attackOrigin=transform.position;
     state=State.Windup;timer=golemComboPending?.55f:.85f-.06f*phase;
     Visual.Restart(golemComboPending?"attack_2":"attack");
     warning=CombatTelegraph.Create(g.Player.transform.position,1.9f,timer,g.World.transform);
     g.Sound("enemy_warning");
     return;
    }
    if(distance>19f){ReleaseToken();state=State.Patrol;timer=0;}
    return;
   }
   if(state==State.Windup){
    Visual.Play(golemMove==10?"cast":golemMove==11?"victory":golemMove==9?"attack_2":"attack");
    Glow(new Color(1,.25f,.1f),.2f);
    if(timer<=0){
     ClearGlow();if(warning){Destroy(warning);warning=null;}
     state=State.Attack;timer=.5f;
     if(golemMove==11){chargeUntil=g.Elapsed+1.25f;golemHitThisCharge=false;Visual.Restart("run_fast");g.Sound("enemy_dash");}
     else if(golemMove==10){
      LavaEruptionCount++;eruptionReady=g.Elapsed+Mathf.Max(5f,9f-phase);
      LavaErupt(target);if(phase>=2)foreach(float side in new[]{-1f,1f})LavaErupt(Clamp(target+transform.right*side*3.6f));
      g.Sound("ember_cast");g.CameraRig.Shake=.3f;
     }
     else if(golemMove==9){
      // Ground slam: radial crushing zone with dust and shockwave.
       StrikeZone.Create(transform.position,3.8f,3+(g.Realm>=2?1:0),.01f);
      Vfx.Play("ga_vfx_Shockwave_01",transform.position+Vector3.up*.15f,Quaternion.identity,1.8f);
      Vfx.Play("ga_vfx_Explosion_01",transform.position+Vector3.up*.3f,Quaternion.identity,1.2f);
      KenneyPuff.Burst(transform.position+Vector3.up*.25f,new Color(.62f,.56f,.46f),22,1.8f);
       g.Sound("boss",RealmAudio.BossPitch(Kind));g.CameraRig.Shake=.45f;
      slamReady=g.Elapsed+Mathf.Max(4.5f,6.5f-phase*.8f);
     }else{
      Vector3 strike=Clamp(golemComboPending?g.Player.transform.position:attackOrigin+transform.forward*1.6f);
      strike.y=baseY;
      StrikeZone.Create(strike,1.9f,2+(g.Realm>=2?1:0),.01f);
       g.Sound("boss",RealmAudio.BossPitch(Kind));
     }
    }
   }else if(state==State.Attack){
    if(timer<=0){
     if(golemComboPending){
      // Chain into the second swing with its own tracking telegraph.
      golemComboPending=false;state=State.Windup;timer=.5f;
      target=g.Player.transform.position;target.y=baseY;
      Visual.Restart("attack_2");
      warning=CombatTelegraph.Create(g.Player.transform.position,1.9f,timer,g.World.transform);
      g.Sound("enemy_warning");
     }else{
      state=State.Recover;timer=Mathf.Max(.7f,1.15f-.1f*phase);
      Visual.Play("idle");
     }
    }
   }else if(state==State.Recover){
    Visual.Play("idle");
    if(timer<=0){state=State.Notice;timer=.15f;}
   }
  }
 }
}
