using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LostRealms {
 [DefaultExecutionOrder(20)] public partial class Hero:MonoBehaviour {
  public CharacterController Controller;public int MaxHealth,Health,Power;public float Energy=100;public bool Grounded=>Controller&&Controller.isGrounded; public CharacterVisual Visual;
  public int windUsed;
  HeroBuildEffects buildEffects;
  HeroBuildEffects BuildEffects=>buildEffects?buildEffects:(buildEffects=gameObject.AddComponent<HeroBuildEffects>());
  const float MaxMoveSpeed=4.8f,GroundResponse=18f,AirResponse=8f,StopResponse=22f;
  public float MoveSpeedMultiplier=1f;
  public float CurrentMoveSpeed=>MaxMoveSpeed*MoveSpeedMultiplier;
  Vector3 velocity;Vector3 moveWish;float vertical,jumpGrace,dashUntil,dashReady,dodgeVisualUntil,hitUntil,immuneUntil,attackReady,comboUntil,chargeStart,attackBufferUntil,spellUntil;int jumps,combo,airDashes,airCombo;bool charging,airCharging,attackBufferCharged,spellCharging,wasGrounded,plunging;float jumpBuffer,spellChargeStart,airFloatUntil;string attackState="attack_1",hitState="hit",parryState="charged",dodgeVisualState="dodge";
  float parryUntil,parryReady,counterUntil,pullUntil,stepTimer;Vector3 pullPoint;bool dodgeRewarded,stepAlt;
  Vector3 platformDisplacement;float hyperArmorUntil,ledgeLostAt,grappleSampleAt;Enemy grappleEnemy;
  bool pendingCharge;int chargeReleaseVersion;
  bool shadowStepReady;int unarmedHitCounter;
  public bool Parrying=>RealmGame.I!=null&&RealmGame.I.Elapsed<parryUntil;
  public bool HasGrappleTarget{get;private set;}
  public Vector3 GrappleIndicatorPos{get;private set;}
  public bool GrappleIsCombat{get;private set;}
  public void CarryByPlatform(Vector3 delta){platformDisplacement+=delta;}
  public float VerticalVelocity=>vertical;
  // Heavy weapons (greataxes/hammers) grant hyper-armor during the active
  // swing: damage still lands but the flinch and knockback are shrugged off.
  public bool HyperArmor=>RealmGame.I!=null&&RealmGame.I.Elapsed<hyperArmorUntil;
  public bool CounterReady=>RealmGame.I!=null&&RealmGame.I.Elapsed<counterUntil;
  public float HorizontalSpeed{get{var horizontal=velocity;horizontal.y=0;return horizontal.magnitude;}}
  // Read by FollowCamera for FOV kick (dash/attack) without exposing internals.
  public bool Dashing=>RealmGame.I!=null&&RealmGame.I.Elapsed<dashUntil;
  public bool Attacking=>RealmGame.I!=null&&RealmGame.I.Elapsed<attackReady-.06f;
  public bool Pulling=>RealmGame.I!=null&&RealmGame.I.Elapsed<pullUntil;
  public bool Plunging=>plunging;
  public float EnergyRegenMultiplier=1f;
  public void ApplySkin(SkinDefinition skin,bool reEquipWeapon=true){
   var g=RealmGame.I;var save=g!=null?g.Save:null;
   float speedMult=skin.SpeedMult;
   if(save!=null&&BuildProgression.HasSet2(save,2))speedMult*=1.10f;
   if(g!=null&&save!=null&&BuildProgression.HasTierPerk(save,0,3,2,g.CurrentWeapon))speedMult*=1.08f;
   MoveSpeedMultiplier=speedMult;EnergyRegenMultiplier=skin.EnergyRegenMult>0f?skin.EnergyRegenMult:1f;
   int baseHp=5+(save!=null?save.healthRank:0)+(save!=null&&BuildProgression.HasSet4(save,3)?2:0);
   int prevMax=MaxHealth;
   MaxHealth=Mathf.Max(1,baseHp+skin.BonusHealth);
   if(prevMax<=0)Health=MaxHealth;
   else Health=Mathf.Clamp(Health+(MaxHealth-prevMax),1,MaxHealth);
   if(Visual){
    Destroy(Visual.gameObject);
    Visual=null;
   }
   var visualSkin=save!=null?SkinCatalog.Get(save.VisualSkinIndex):skin;
   Visual=CharacterVisual.Create(visualSkin.PrefabName,transform,1.8f,new Color(.25f,.55f,.57f));
   if(reEquipWeapon&&g&&save!=null&&save.equippedWeapon>=0){
    EquippedWeapon.Equip(this,(WeaponId)save.equippedWeapon);
   }
  }
  void Awake(){
   Controller=gameObject.AddComponent<CharacterController>();Controller.height=1.75f;Controller.radius=.32f;Controller.center=Vector3.up*.9f;Controller.stepOffset=.35f;Controller.slopeLimit=48;Controller.skinWidth=.08f;Controller.minMoveDistance=.001f;
   var skin=SkinCatalog.Get(RealmGame.I!=null?RealmGame.I.Save.equippedSkin:0);
   ApplySkin(skin,false);
   ContactShadow.Attach(gameObject,1.15f);
  }
  void Start(){if(RealmGame.I&&RealmGame.I.Save.equippedWeapon>=0)EquippedWeapon.Equip(this,(WeaponId)RealmGame.I.Save.equippedWeapon);}
  void Update(){
   var g=RealmGame.I;
   if(!g||!g.CameraRig||!Visual||!Controller)return;
   if(g.Screen!=GameScreen.Playing){
    if(g.Screen==GameScreen.Defeated)Visual.Play("death");else if(!pendingCharge)Visual.Play("idle");
    return;
   }
   // Input shaping only: camera-facing wish is computed here for rotation
   // and animation, while ALL CharacterController physics runs in FixedUpdate
   // so input timing can never make the capsule stutter or jitter.
   Vector3 forward=Quaternion.Euler(0,g.CameraRig.Yaw,0)*Vector3.forward;
   Vector3 right=Quaternion.Euler(0,g.CameraRig.Yaw,0)*Vector3.right;
   moveWish=forward*g.MoveInput.y+right*g.MoveInput.x;
   if(moveWish.sqrMagnitude>1f)moveWish.Normalize();
   float sdt=Mathf.Min(Time.deltaTime,1f/30f);

   // Smooth turning with subtle banking (yaw on root, lean on visual only
   // so the CharacterController capsule never tilts and jitters).
   if(moveWish.sqrMagnitude>.02f){
    Vector3 flatWish=moveWish;flatWish.y=0;
    if(flatWish.sqrMagnitude>.001f){
     Quaternion targetRot=Quaternion.LookRotation(flatWish.normalized);
     float turnAngle=Vector3.SignedAngle(transform.forward,flatWish.normalized,Vector3.up);
     Quaternion bank=Quaternion.Euler(0,0,Mathf.Clamp(-turnAngle*0.25f,-8f,8f));
     transform.rotation=Quaternion.Slerp(transform.rotation,targetRot,sdt*12f);
     if(Visual)Visual.transform.localRotation=Quaternion.Slerp(Visual.transform.localRotation,bank,sdt*10f);
    }
   }else if(Visual&&Visual.transform.localRotation!=Quaternion.identity){
    Visual.transform.localRotation=Quaternion.Slerp(Visual.transform.localRotation,Quaternion.identity,sdt*10f);
   }

   // Attack inputs (taps chain via a short queue so swings link smoothly;
   // airborne taps perform a 3-hit air combo, holds or Down+Attack plunge)
   if(g.AttackPressed){
    if(!Grounded&&!plunging&&transform.position.y>-6f){
     if(g.MoveInput.y<-.65f)StartPlunge();
     else{charging=true;airCharging=true;chargeStart=RealmGame.I.Elapsed;}
    }else{
     charging=true;airCharging=false;chargeStart=RealmGame.I.Elapsed;
    }
   }
   if(charging&&airCharging&&!Grounded&&!plunging){
    if(g.AttackReleased){charging=false;airCharging=false;if(RealmGame.I.Elapsed-chargeStart>=.28f)StartPlunge();else Attack(false);}
    else if(RealmGame.I.Elapsed-chargeStart>=.34f){charging=false;airCharging=false;StartPlunge();}
   }else{
    if(charging&&g.AttackReleased){Attack(RealmGame.I.Elapsed-chargeStart>=.38f);charging=false;airCharging=false;}
    if(charging&&RealmGame.I.Elapsed-chargeStart>=.75f){Attack(true);charging=false;airCharging=false;}
   }
   if(attackBufferUntil>0&&RealmGame.I.Elapsed>=attackReady&&RealmGame.I.Elapsed>=dodgeVisualUntil&&RealmGame.I.Elapsed>=hitUntil){attackBufferUntil=0;Attack(attackBufferCharged);}
   if(g.Save!=null&&g.Save.autoCombo&&g.AttackHeld&&Grounded&&!charging&&!plunging&&RealmGame.I.Elapsed>=attackReady&&RealmGame.I.Elapsed>=dodgeVisualUntil&&RealmGame.I.Elapsed>=hitUntil){Attack(false);}
   if(g.CastPressed)Cast();
   if(g.ParryPressed)Parry();
   // Spell: tap = bolt, hold (>=.45s) = lobbed AoE. Release or a 1.15s cap fires.
   if(g.SpellPressed){spellCharging=true;spellChargeStart=RealmGame.I.Elapsed;}
   if(spellCharging&&g.SpellReleased){if(RealmGame.I.Elapsed-spellChargeStart>=.45f)LobSpell();else CastSpell();spellCharging=false;}
   if(spellCharging&&RealmGame.I.Elapsed-spellChargeStart>=1.15f){LobSpell();spellCharging=false;}
   if(g.GrapplePressed)TryGrapple();
   if(Time.unscaledTime>=grappleSampleAt){
    grappleSampleAt=Time.unscaledTime+.15f;
    HasGrappleTarget=FindGrappleTarget(out var gp,out grappleEnemy,out var gc);
    if(HasGrappleTarget){GrappleIndicatorPos=gp;GrappleIsCombat=gc;}
   }
   if(transform.position.y<-12){Health=0;g.DamageTaken++;g.Defeat();}

   // Character Animation state selection with natural speeds
   bool v2=Visual.MotionV2Active;float now=RealmGame.I.Elapsed;
   bool moving=moveWish.sqrMagnitude>.01f||HorizontalSpeed>.2f;
   if(now<dodgeVisualUntil){
    Visual.Play(dodgeVisualState);
   }else if(now<hitUntil){
    Visual.Play(hitState);
   }else if(now<parryUntil){
    Visual.Play(parryState);
   }else if(now<specialAnimUntil){
    // Burst / execution / plunge own the pose until their motion ends.
   }else if(v2&&now<castAnimUntil&&!moving){
    // Spell casts hold their element pose while standing.
   }else if(plunging){
    if(!v2)Visual.Play("charged");
   }else if(v2&&now<attackAnimUntil&&!(moving&&now>=attackMoveFreeAt)){
    Visual.Play(attackState);
   }else if(!v2&&now<attackReady-(pendingCharge?0f:.06f)){
    Visual.Play(attackState);
   }else if(v2&&now<attackReady&&pendingCharge){
    Visual.Play(attackState);
   }else if(!Grounded){
    // V2: rising = jump (the second jump replays it by design), a real drop = the fall loop.
    if(v2&&vertical<-3.2f&&airTime>.42f)Visual.Play("fall");else Visual.Play("jump");
   }else if(v2&&now<landUntil&&!moving){
    Visual.Play(landState);
   }else if(moving){
    idleTime=0f;
    if(v2)Visual.PlayLocomotion(HorizontalSpeed,CurrentMoveSpeed);
    else{float speedRatio=Mathf.Clamp01(HorizontalSpeed/CurrentMoveSpeed);Visual.PlayWalk(speedRatio);}
   }else if(v2){
    idleTime+=Time.deltaTime;
    if(now>=threatCheckAt){threatCheckAt=now+.3f;threatNear=ThreatWithin(7.5f);}
    if(threatNear){idleTime=0f;Visual.Play(CombatIdleState());}
    else if(idleTime>8f&&idleTime<14f)Visual.Play("idle_2");
    else{if(idleTime>=14f)idleTime=0f;Visual.Play("idle");}
   }else{
    Visual.Play("idle");
   }
  }
  // ---- Round 12 state (motion V2 + combat V2) ----
  float attackAnimUntil,attackMoveFreeAt,specialAnimUntil,castAnimUntil,landUntil,idleTime,threatCheckAt,airTime;bool threatNear;string landState="land";
  // Element cast pose on the V2 set (the old "cast" restart was replaced by idle on the next frame).
  void PlayCastPose(){if(Visual.MotionV2Active){Visual.Restart(Power==0?"cast_ember":Power==1?"cast_frost":"cast_gale");castAnimUntil=RealmGame.I.Elapsed+.62f;}else Visual.Restart("cast");}
  bool ThreatWithin(float range){var g=RealmGame.I;float r2=range*range;foreach(var e in g.Enemies){if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;Vector3 d=e.transform.position-transform.position;if(Mathf.Abs(d.y)>3f)continue;d.y=0;if(d.sqrMagnitude<r2)return true;}return false;}
  string CombatIdleState(){string style=WeaponCatalog.AttackStyle(RealmGame.I.CurrentWeapon);return style=="chop"?"combat_idle_2h":style=="spear"?"combat_idle_polearm":style=="unarmed"?"combat_idle":"combat_idle_1h";}

  void FixedUpdate(){
   var g=RealmGame.I;
   if(!g||!Controller||g.Screen!=GameScreen.Playing){platformDisplacement=Vector3.zero;return;}
   // Button edges are consumed here so a single press can never fire twice
   // when a frame happens to contain multiple physics steps.
   bool jumpPressed=g.JumpPressed;if(jumpPressed)g.JumpPressed=false;
   bool dashPressed=g.DashPressed;if(dashPressed)g.DashPressed=false;
   // Physics always advances on the constant fixed timestep: frame-rate
   // spikes no longer move Aster farther (the old dt clamp) or make the
   // controller skip collision layers.
   float dt=Time.fixedDeltaTime;
   // Passive Aether regen (8/s base, +4/s per AETHER rank, times outfit multiplier;
   // active combat hits and parries supply the lion's share of Aether tension).
   float tierRegen=(BuildProgression.HasTierPerk(g.Save,2,3,2,g.CurrentWeapon)?3f:0f)+(BuildProgression.HasTierPerk(g.Save,3,3,2,g.CurrentWeapon)?4f:0f);
   if(Health>0)Energy=Mathf.Min(100f,Energy+dt*((8f+4f*g.Save.aetherRank)*EnergyRegenMultiplier*FracturedRift.RegenMultiplier()+tierRegen));
   Vector3 wish=moveWish;

   // Grounding and Jump Grace (Coyote time)
   if(Grounded){var skin=SkinCatalog.Get(RealmGame.I!=null?RealmGame.I.Save.equippedSkin:0);jumps=0;airCombo=0;airFloatUntil=0f;airCharging=false;airDashes=1+Mathf.Min(3,RealmGame.I.Save.moxieRank)+skin.BonusAirDashes;jumpGrace=.14f;if(vertical<0)vertical=-3f;}else jumpGrace-=dt;
   jumpBuffer=jumpPressed?.13f:Mathf.Max(0,jumpBuffer-dt);
   if(jumpBuffer>0&&(jumps<2||jumpGrace>0)){
    jumpBuffer=0;
    vertical=8.4f;jumps=jumpGrace>0?1:jumps+1;jumpGrace=0;
    // Platform dismount inertia: inherit the carrying island's horizontal
    // velocity (damped + capped) so hops off ferries/elevators carry momentum
    // instead of braking hard in mid-air.
    Vector3 platformVelocity=platformDisplacement/Mathf.Max(dt,1e-5f);platformVelocity.y=0;
    if(platformVelocity.sqrMagnitude>.04f)velocity+=Vector3.ClampMagnitude(platformVelocity*.85f,4.5f);
    g.Sound(jumps==1?"jump":"double_jump");
    if(jumps==2){
     Color elemColor=Power==0?new Color(1f,.45f,.1f):Power==1?new Color(.2f,.85f,1f):new Color(.2f,1f,.55f);
    }
    Visual.Restart("jump");
   }else if(jumpBuffer>0&&jumps==0&&ledgeLostAt>0f&&RealmGame.I.Elapsed-ledgeLostAt<=.15f){
    // Ledge forgiveness hop: narrowly missed an island edge just after coyote
    // time expired — a slightly weaker rescue jump that keeps the double jump.
    jumpBuffer=0;jumps=1;vertical=6.9f;ledgeLostAt=0f;
    g.Sound("jump");Visual.Restart("jump");
   }
   // Variable jump height removed: a tap-vs-hold trim shortened jumps on
   // touch devices (JumpHeld is never true for a tap), breaking island gaps.

   // Dash (one extra allowed per airtime; also supports air-dash cancel out of air combo)
   bool canDodgeCancel=(Grounded||airDashes>0)&&RealmGame.I.Elapsed<attackReady&&RealmGame.I.Elapsed>=attackReady-.35f;
   if(dashPressed&&(RealmGame.I.Elapsed>=dashReady||canDodgeCancel)&&(Grounded||airDashes>0)){
    bool wasAirDash=!Grounded;
    if(wasAirDash)airDashes--;
    if(canDodgeCancel){dashReady=0;attackReady=RealmGame.I.Elapsed;charging=false;plunging=false;}
    CancelPendingStrikes();lungeUntil=0f;moveDampUntil=0f;attackAnimUntil=0f;specialAnimUntil=0f;castAnimUntil=0f;landUntil=0f;
    dashUntil=RealmGame.I.Elapsed+.22f;dodgeVisualUntil=RealmGame.I.Elapsed+.63f;dashReady=RealmGame.I.Elapsed+.9f;
    if(RealmGraphics.Current!=RealmGraphics.Tier.Low){var ghosts=GetComponent<DashAfterimage>();if(!ghosts)ghosts=gameObject.AddComponent<DashAfterimage>();ghosts.Burst(RealmGame.ElementColors[Mathf.Clamp(Power,0,2)]);} // visual only (open-world afterimages)
    dodgeRewarded=false;
    immuneUntil=Mathf.Max(immuneUntil,dashUntil+.1f);
    attackReady=RealmGame.I.Elapsed;charging=false;
    if(wish.sqrMagnitude<.1f)wish=transform.forward;
    wish.y=0;wish.Normalize();
    float dashSpeed=(wasAirDash&&BuildProgression.Has(g.Save,16))?11.4f:9.5f;
    velocity=wish*dashSpeed;velocity.y=0;g.Sound("player_dash");
    if(wasAirDash&&BuildProgression.HasSet4(g.Save,2)){
     Pulse.Create(transform.position+Vector3.up*.6f,3.6f,new Color(.35f,1f,.62f),.4f);
     var galeFoes=g.RentEnemySnapshot();
     try{for(int gi=0;gi<galeFoes.Count;gi++){var ge=galeFoes[gi];if(!ge||ge.Health<=0)continue;Vector3 gd=ge.transform.position-transform.position;if(Mathf.Abs(gd.y)<3.5f&&gd.sqrMagnitude<=3.6f*3.6f)ge.Hit(1.4f,2,true,gd.normalized);}}finally{g.ReturnEnemySnapshot(galeFoes);}
    }
    dodgeVisualState=Grounded?"roll":"dodge";
    Visual.Restart(dodgeVisualState);
   }

   float fall=vertical;
   // Grapple pull overrides steering until arrival (or until grounded).
   if(RealmGame.I.Elapsed<pullUntil){
    Vector3 to=pullPoint-transform.position;
    if(to.magnitude<1.3f||Grounded){pullUntil=0;velocity*=.4f;vertical=Mathf.Max(vertical,0f);}
    else{Vector3 d=to.normalized;velocity=d*Mathf.Min(15f,to.magnitude*4.5f);velocity.y=0;vertical=Mathf.Max(vertical,d.y*9f);}
   }else if(RealmGame.I.Elapsed<lungeUntil&&RealmGame.I.Elapsed>=dashUntil){
    // Combat V2 lunge: the swing closes on its target over the wind-up (path pre-checked for deck).
    velocity=lungeVelocity;velocity.y=0;
   }else if(RealmGame.I.Elapsed>=dashUntil){
    Vector3 desiredVelocity=wish.sqrMagnitude>.0001f?wish.normalized*(CurrentMoveSpeed*Mathf.Clamp01(wish.magnitude)):Vector3.zero;
    if(RealmGame.I.Elapsed<moveDampUntil)desiredVelocity*=.12f; // planted wind-up
    float response=desiredVelocity.sqrMagnitude>.001f?(Grounded?GroundResponse:AirResponse):StopResponse;
    velocity=Vector3.MoveTowards(velocity,desiredVelocity,response*dt);
    velocity.y=0;
    // Dash leftover (or knockback) must not linger above run speed and
    // slingshot Aster across small islands.
    if(velocity.sqrMagnitude>CurrentMoveSpeed*CurrentMoveSpeed)velocity=Vector3.MoveTowards(velocity,desiredVelocity,StopResponse*2f*dt);
   }else{
    velocity.y=0;
   }

   // Vertical physics with Jump Apex Float. Exactly one Move per fixed step:
   // sub-stepping added extra capsule collision resolutions that jittered.
   float grav=Mathf.Abs(vertical)<2.5f?11f:23f;
   if(!Grounded&&!plunging&&RealmGame.I.Elapsed<airFloatUntil){grav*=.22f;if(vertical<-1.2f)vertical=-1.2f;}
   vertical-=grav*dt;
   vertical=Mathf.Max(vertical,-20f);
   if(platformDisplacement.y>0f&&vertical<0f)vertical=0f;
   CollisionFlags contacts=Controller.Move((velocity+Vector3.up*vertical)*dt+platformDisplacement);
   if((contacts&CollisionFlags.Above)!=0&&vertical>0f)vertical=0f;
   platformDisplacement=Vector3.zero;
   bool nowGrounded=Grounded;
   // Ledge-loss bookkeeping for the forgiveness hop (consumed by the jump
   // block next step): stamp the moment Aster walks off an edge.
   if(nowGrounded)ledgeLostAt=0f;else if(wasGrounded)ledgeLostAt=RealmGame.I.Elapsed;
   if(nowGrounded&&plunging){
    LandPlunge();
   }
   if(nowGrounded&&!wasGrounded){
    if(fall<-11f){g.Sound("land_hard");KenneyPuff.Burst(transform.position+Vector3.up*.05f,new Color(.62f,.56f,.46f),12,1f);}
    else if(fall<-4.5f){g.Sound("land_soft");if(fall<-7f)KenneyPuff.Burst(transform.position+Vector3.up*.05f,new Color(.62f,.56f,.46f),10,.8f);}
    // V2 landing beat (standing landings only: a running landing keeps its stride).
    if(Visual&&Visual.MotionV2Active&&fall<-6.5f&&!plunging&&g.Elapsed>=attackAnimUntil&&g.Elapsed>=specialAnimUntil&&wish.sqrMagnitude<.01f){landState=fall<-12.5f?"land_hard":"land";landUntil=g.Elapsed+(fall<-12.5f?.42f:.34f);Visual.Restart(landState);}
   }
   airTime=nowGrounded?0f:airTime+dt;
   if(nowGrounded&&HorizontalSpeed>1.2f){
    stepTimer-=dt;
     if(stepTimer<=0f){
      stepTimer=HorizontalSpeed>3.5f?.32f:.42f;stepAlt=!stepAlt;
      var surface=g.Realm==0?RealmAudio.FootstepSurface.Grass:g.Realm==1?RealmAudio.FootstepSurface.Sand:g.Realm==2?RealmAudio.FootstepSurface.Snow:g.Realm==5?RealmAudio.FootstepSurface.Crystal:RealmAudio.FootstepSurface.Stone;
      if(Physics.Raycast(transform.position+Vector3.up*.25f,Vector3.down,out var gh,1.3f,~(1<<2),QueryTriggerInteraction.Ignore)){
       string hn=gh.collider.name.ToLower();
       if(hn.Contains("bridge")||hn.Contains("wood")||hn.Contains("plank"))surface=RealmAudio.FootstepSurface.Wood;
       else if(hn.Contains("crystal")||hn.Contains("astral")||hn.Contains("terrace"))surface=RealmAudio.FootstepSurface.Crystal;
       else if(hn.Contains("snow")||hn.Contains("ice")||hn.Contains("frost"))surface=RealmAudio.FootstepSurface.Snow;
       else if(hn.Contains("sand")||hn.Contains("dune"))surface=RealmAudio.FootstepSurface.Sand;
       else if(hn.Contains("stone")||hn.Contains("crypt")||hn.Contains("deck")||hn.Contains("rock"))surface=RealmAudio.FootstepSurface.Stone;
      }
      if(g.Audio)g.Audio.PlayFootstep(surface,stepAlt);else g.Sound(stepAlt?"step":"step2",1f);
     }
   }else{stepTimer=.15f;}
   wasGrounded=nowGrounded;
   // Passive Aether regeneration disabled; Aether is restored via Aether Potions and Kill Perks.
  }

  public void Warp(Vector3 p){CancelPendingStrikes();lungeUntil=0f;moveDampUntil=0f;attackAnimUntil=0f;specialAnimUntil=0f;castAnimUntil=0f;landUntil=0f;platformDisplacement=Vector3.zero;Controller.enabled=false;transform.position=p;Controller.enabled=true;vertical=0;velocity=Vector3.zero;jumpBuffer=0;charging=false;airCharging=false;airCombo=0;airFloatUntil=0f;plunging=false;dashUntil=0;attackBufferUntil=0;immuneUntil=RealmGame.I.Elapsed+1.2f;parryUntil=0;parryReady=0;counterUntil=0;RealmGame.I.CameraRig.Snap();}
  public void Push(Vector3 p){Controller.enabled=false;transform.position=p;Controller.enabled=true;}
  public void Bounce(float upwardVelocity,Vector3 horizontalImpulse=default){vertical=upwardVelocity;if(horizontalImpulse.sqrMagnitude>.01f)velocity=horizontalImpulse;jumps=1;airDashes=1+Mathf.Min(3,RealmGame.I.Save.moxieRank)+SkinCatalog.Get(RealmGame.I!=null?RealmGame.I.Save.equippedSkin:0).BonusAirDashes;jumpGrace=0;jumpBuffer=0;Visual.Restart("jump");}
  public void Boost(Vector3 impulse){velocity=Vector3.ClampMagnitude(velocity+impulse,14f);airDashes=Mathf.Max(airDashes,1);}
  // Continuous external force (wind vents, geysers): small per-step impulses,
  // no clamp and no air-dash refresh — Boost is for one-shot launches.
  public void ApplyForce(Vector3 impulse){velocity+=impulse;}
  public bool Damage(int damage,Vector3 source){
   plunging=false;
   if(Health<=0)return false;
   if(RealmGame.I.Elapsed<parryUntil){ParrySuccess(source);return false;}
   if(RealmGame.I.Elapsed<immuneUntil){if(RealmGame.I.Elapsed<dashUntil)PerfectDodge(source);return false;}
var skin=SkinCatalog.Get(RealmGame.I!=null?RealmGame.I.Save.equippedSkin:0);
    var g=RealmGame.I;var save=g!=null?g.Save:null;
    float dmgMult=skin.DamageTakenMult*EndgameSystem.PlayerDamageTakenMult(save);
    if(Attacking&&save!=null&&BuildProgression.Has(save,11))dmgMult*=.88f;
    if((HyperArmor||skin.InnateHyperArmor)&&g!=null&&save!=null&&BuildProgression.HasTierPerk(save,1,2,2,g.CurrentWeapon))dmgMult*=.85f;
    int netDamage=Mathf.Max(1,Mathf.RoundToInt(damage*dmgMult));
    Health=Mathf.Max(0,Health-netDamage);RealmGame.I.DamageTaken+=netDamage;immuneUntil=RealmGame.I.Elapsed+1;
    CombatStyle.OnPlayerDamaged();
    // Hyper-armor: heavy-weapon swings absorb the hit without flinching or
    // losing ground — the swing commits. Lethal hits always break through.
    bool canRevive=EndgameSystem.RevivesAllowed(save)&&RealmGame.I.Save.windRank>windUsed;
    bool armored=(HyperArmor||skin.InnateHyperArmor)&&Health>0;
    if(!armored){
     hitUntil=RealmGame.I.Elapsed+.5f;
     CancelPendingStrikes();lungeUntil=0f;moveDampUntil=0f;attackAnimUntil=0f;specialAnimUntil=0f;castAnimUntil=0f;
     Vector3 knock=transform.position-source;knock.y=0;if(knock.sqrMagnitude<.01f)knock=-transform.forward;knock.y=0;velocity=knock.normalized*4.5f;RealmGame.I.Sound("hurt");RealmGame.I.CameraRig.Shake=.18f;RealmGame.I.CameraRig.Kick(knock.normalized,.4f);
     Visual.Restart(Health<=0&&!canRevive?"death":(hitState=HitVariant()));
    }else{
     DamageTip.Show(transform.position+Vector3.up*1.9f,"UNSTOPPABLE",new Color(1f,.82f,.35f));
    }
    if(Health<=0&&canRevive){windUsed++;Health=Mathf.Max(3,Mathf.RoundToInt(MaxHealth*.45f));Energy=Mathf.Max(Energy,60);immuneUntil=RealmGame.I.Elapsed+2.2f;RealmGame.I.Tell("SECOND WIND — the realm spirit holds you up.",3);RealmGame.I.Sound("respawn");Vfx.Play("ga_vfx_Heal_02",transform.position+Vector3.up*.9f,Quaternion.identity,1f);}
    else if(Health<=0)RealmGame.I.Defeat();
    return true;
  }

  void Attack(bool charged){
   // Never cut a dodge roll or hit flinch mid-clip: queue instead so the
   // swing starts exactly as the current visual blends out.
   if(pendingCharge||RealmGame.I.Elapsed<attackReady||RealmGame.I.Elapsed<dodgeVisualUntil||RealmGame.I.Elapsed<hitUntil){
    attackBufferUntil=RealmGame.I.Elapsed+.3f;attackBufferCharged=charged;return;
   }
   if(UsingCombatV2){AttackV2(charged);return;}
   var g=RealmGame.I;var weapon=g.CurrentWeapon;
   string style=WeaponCatalog.AttackStyle(weapon);
   int affinity=WeaponCatalog.Affinity(weapon);
   combo=RealmGame.I.Elapsed<comboUntil?(combo%3)+1:1;
   float baseSpeed=charged?2.55f:combo==2?3.15f:combo==3?2.9f:3.05f;
   float playSpeed=baseSpeed*Mathf.Max(.4f,weapon.Tempo);
   attackState=charged?"charged":"attack_"+Mathf.Clamp(combo,1,3);
   float clipLen=Visual?Visual.ClipLength(attackState,style):0f;
   float attackDuration=clipLen>0f?clipLen/playSpeed:(charged?.84f:(combo==2?.78f:(combo==3?.64f:.66f)))/weapon.Tempo;
   // Archetype perks by weapon family (Sep 2026 combat pass):
   //  heavy (greataxe/hammer grips, Damage>=1.4) = hyper-armor through the swing,
   //  pole (spear/halberd/staff) = tipper sweet-spot, flurry (fists/dagger) =
   //  faster chains + backstab crits, chakram = returning-disc specialist.
   var skin=SkinCatalog.Get(g.Save.equippedSkin);
   bool heavy=(style=="chop"&&weapon.Damage>=1.4f)||skin.InnateHyperArmor;
   bool pole=style=="spear";
   bool flurry=style=="unarmed"||weapon.Id==WeaponId.RiftDagger;
   if(flurry)attackDuration*=.85f;
   hyperArmorUntil=heavy?RealmGame.I.Elapsed+attackDuration*.8f:0f;
   attackReady=RealmGame.I.Elapsed+attackDuration;
   comboUntil=attackReady+.35f;
    bool isDashStrike=RealmGame.I.Elapsed<dashUntil;
    dashUntil=0;

    // Small facing assist keeps nearby targets usable with a phone stick.
    // Partial turn only: an instant snap reads as a teleport pop.
    Enemy closest=SoftLock.Assist(this);
    if(!closest){float nearest=3.5f;foreach(var foe in g.Enemies){if(!foe||!foe.gameObject.activeInHierarchy||foe.Health<=0)continue;Vector3 d=foe.transform.position-transform.position;d.y=0;if(d.magnitude<nearest&&Vector3.Dot(transform.forward,d.normalized)>.35f){closest=foe;nearest=d.magnitude;}}}
    if(closest){Vector3 aim=closest.transform.position-transform.position;aim.y=0;if(aim.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(aim.normalized),.65f);}
    // Forward attack step blended with current momentum (never a teleport
    // pop), softened in air so jump arcs survive the swing.
    Vector3 lungeDir=transform.forward;lungeDir.y=0;
    if(lungeDir.sqrMagnitude<.01f)lungeDir=Vector3.forward;
    lungeDir.Normalize();
    float lungeStep=(isDashStrike?4.2f:charged?3f:2f)*(Grounded?1f:.5f);
    velocity=Vector3.ClampMagnitude(velocity*.55f+lungeDir*lungeStep*.45f,CurrentMoveSpeed);velocity.y=0;

     Visual.PlayAttack(combo,charged,weapon.Tempo/(flurry?.85f:1f),style);
     // Armed swings ring steel; bare fists thud — never swords unarmed.
     g.Sound("attack_"+(charged?"charged":style)+"_"+((combo-1)%3+1));
    if(isDashStrike){
     Vfx.Play("ga_vfx_Hyperdrive_01",transform.position+Vector3.up*.9f,Quaternion.LookRotation(transform.forward),.8f);
     DamageTip.Show(transform.position+Vector3.up*1.6f,"DASH STRIKE!",new Color(1f,.95f,.4f));
    }
    if(combo==3&&!charged){
     g.CameraRig.Shake=.2f;
     DamageTip.Show(transform.position+Vector3.up*1.8f,"FINISHER!",new Color(1f,.85f,.2f));
    }

    float reach=(charged?3.4f:2.7f)*weapon.Reach;
    float damage=(charged?3.5f:combo==3?2.5f:1.5f)*weapon.Damage;
    reach*=BlacksmithSystem.ReachMult(g.Save,weapon.Id);
    damage*=BlacksmithSystem.DamageMult(g.Save,weapon.Id);
    bool buildRiposte=g.Elapsed<counterUntil;
    if(combo==3&&!charged&&BuildProgression.Perk(g.Save,0,2,weapon))Energy=Mathf.Min(100,Energy+8);
    if(isDashStrike){damage*=1.35f;reach*=1.2f;}
    damage*=1f+g.Save.arsenalRank*.08f;
    damage*=skin.DamageMult;
    if(combo==3&&!charged)damage*=skin.FinisherDamageMult;
    if(RealmGame.I.Elapsed<counterUntil){
     damage*=2.6f+RealmGame.I.Save.tempoRank*.30f;
     counterUntil=0;
     CombatStyle.Record("riposte",18f);
     g.HitStop(.16f,.05f);
     g.CameraRig.Shake=.35f;
     g.CameraRig.Kick(transform.forward,.5f);
     g.Sound("impact");
     Vfx.Play("ga_vfx_Hyperdrive_01",transform.position+Vector3.up*.9f,Quaternion.LookRotation(transform.forward),1.2f);
     DamageTip.Show(transform.position+Vector3.up*2.2f,"CRITICAL RIPOSTE!",new Color(1f,.92f,.25f));
    }
    damage*=BuildProgression.DamageMultiplier(g.Save,weapon,buildRiposte,combo,false,false);
    damage*=BuildProgression.ExtraCombatDamageMultiplier(g.Save,weapon,buildRiposte,charged,combo==3&&!charged,false);
    affinity=WeaponCatalog.EffectiveAffinity(g.Save,weapon);
    int staffElement=WeaponCatalog.ChargedShot(weapon.Id);
    if(charged&&(staffElement>=0||WeaponCatalog.ChargedSlash(weapon.Id)||WeaponCatalog.HasSpecialHold(weapon.Id))){
     pendingCharge=true;int version=++chargeReleaseVersion;
     // Release before the recovery tail; normalized timing follows weapon playback speed.
     float releaseAt=g.Elapsed+attackDuration*.85f;
     StartCoroutine(ReleaseChargedShot(weapon.Id,damage+g.Save.powerRank*.18f,releaseAt,version,GetComponentInChildren<EquippedWeapon>()));
     return; // Ranged charge replaces the melee hit, rather than hitting twice.
    }
    // Moon Chakram's charged throw: a returning disc that hits on both passes.
    if(charged&&weapon.Id==WeaponId.MoonChakram)ChakramProjectile.Throw(transform.position+Vector3.up*1f,transform.forward,damage,Power);

// Dynamic 3D curved slash arc ribbon + imported particle slash
    SlashArc.Create(transform.position+Vector3.up*.85f,transform.forward,combo,charged,Power);
    Vfx.Play(Vfx.Slash(Power),transform.position+Vector3.up*.85f+transform.forward*.45f,Quaternion.LookRotation(transform.forward),charged?1.25f:.95f);

   var foeSnap=g.RentEnemySnapshot();
   try{for(int ei=0;ei<foeSnap.Count;ei++){
    var e=foeSnap[ei];if(!e||e.Health<=0)continue;
    Vector3 delta=e.transform.position-transform.position;delta.y=0;
    if(delta.magnitude<reach+e.Radius&&Vector3.Dot(transform.forward,delta.normalized)>-.2f){
     float dmg=damage+(g.Save.powerRank*.18f);
     if(affinity>=0&&affinity==e.WeakElement)dmg*=1.15f;
     // Spear tipper: strikes landing in the outer ~40% of reach hit harder,
     // close-in pokes are weaker — rewards spacing.
     if(pole)dmg*=delta.magnitude>reach*.62f?1.3f:.85f;
     // Dagger/fist backstab: striking a foe from behind is a critical.
     if(flurry&&Vector3.Dot(e.transform.forward,transform.forward)>.45f){
      dmg*=1.6f;
      DamageTip.Show(e.transform.position+Vector3.up*(e.Boss?2.4f:1.6f),"BACKSTAB!",new Color(.6f,1f,.55f));
     }
     dmg*=BuildProgression.DamageMultiplier(g.Save,weapon,false,0,delta.magnitude>reach*.62f,Power==e.WeakElement);
     float priorHealth=e.Health;e.Hit(dmg,Power,false,transform.forward,heavy||buildRiposte);
     if(charged&&e.Health>0&&e.Health<priorHealth){if(BuildProgression.Has(g.Save,1))e.IgniteRelic();if(BuildProgression.Perk(g.Save,1,1,weapon)&&!e.Boss)e.Stun(.45f);}
    }
   }}finally{g.ReturnEnemySnapshot(foeSnap);}
   // The blade also smashes breakable crates/barrels in reach.
   for(int i=BreakableCrate.All.Count-1;i>=0;i--){
    var c=BreakableCrate.All[i];if(!c)continue;
    Vector3 d=c.transform.position-transform.position;d.y=0;
    if(d.magnitude<reach+.6f&&Vector3.Dot(transform.forward,d.normalized)>-.2f)c.Break();
   }
  }

  System.Collections.IEnumerator ReleaseChargedShot(WeaponId weapon,float damage,float releaseAt,int version,EquippedWeapon equipped){
   var g=RealmGame.I;
   while(g&&version==chargeReleaseVersion){
    if(Health<=0||!equipped||!equipped.gameObject.activeInHierarchy||g.Player!=this||(g.Screen!=GameScreen.Playing&&g.Screen!=GameScreen.Paused))break;
    if(g.Screen==GameScreen.Playing){
     if(g.Elapsed<hitUntil||g.Elapsed<dodgeVisualUntil||g.Elapsed<parryUntil||plunging)break;
     if(g.Elapsed>=releaseAt){
      Vector3 origin=transform.position+Vector3.up*1.05f;
      if(WeaponCatalog.IsEpic(weapon)){
       EpicChargedAttack.Fire(origin,transform.forward,damage,weapon);
      }else if(weapon==WeaponId.GlacierMaul){
       EarthQuakeSlam.Create(transform.position,transform.forward,damage,1);
      }else if(weapon==WeaponId.FantasyGreatsword){
       EarthQuakeSlam.Create(transform.position,transform.forward,damage);
      }else if(weapon==WeaponId.FierySword){
       InfernoWave.Fire(origin,transform.forward,damage);
      }else if(weapon==WeaponId.OrnateCurvedBlade){
       for(int side=-1;side<=1;side+=2)
        StaffShot.Fire(origin+transform.right*(side*.10f),Quaternion.AngleAxis(side*4f,Vector3.up)*transform.forward,damage*.7f,2,weapon);
      }else StaffShot.Fire(origin,transform.forward,damage,WeaponCatalog.ChargedSlash(weapon)?2:WeaponCatalog.ChargedShot(weapon),weapon);
      break;
     }
    }
    yield return null;
   }
   if(version==chargeReleaseVersion)pendingCharge=false;
  }
  void StartPlunge(){
   var g=RealmGame.I;
   plunging=true;charging=false;
   vertical=-20f;
   velocity=Vector3.ClampMagnitude(velocity*.2f,1.5f);
   attackState="charged";
   attackReady=g.Elapsed+1.5f;
   if(Visual.MotionV2Active){CancelPendingStrikes();lungeUntil=0f;attackAnimUntil=0f;Visual.PlayAt("attack_4",WeaponCatalog.AttackStyle(g.CurrentWeapon),.65f,.05f,.05f);}
   g.Sound(WeaponCatalog.AttackStyle(g.CurrentWeapon)=="unarmed"?"punch":"sword_slash");
   Vfx.Play(Vfx.Slash(Power),transform.position+Vector3.up*.9f,Quaternion.Euler(90,0,0),1.1f);
   DamageTip.Show(transform.position+Vector3.up*1.7f,"AIR PLUNGE!",new Color(1f,.85f,.3f));
  }
  void LandPlunge(){
   plunging=false;
   var g=RealmGame.I;
   attackReady=g.Elapsed+.25f;
   g.CameraRig.Shake=.42f;
   g.CameraRig.Kick(Vector3.down,.6f);
   g.Sound("land_hard");g.Sound("impact");
   Color elemColor=Power==0?new Color(1f,.45f,.1f):Power==1?new Color(.2f,.85f,1f):new Color(.2f,1f,.55f);
   Vfx.Play("ga_vfx_Shockwave_01",transform.position+Vector3.up*.15f,Quaternion.identity,1.6f);
   Vfx.Play("ga_vfx_Explosion_01",transform.position+Vector3.up*.25f,Quaternion.identity,1.1f);
   ImpactMarks.Place(transform.position,1.3f,elemColor);
   DamageTip.Show(transform.position+Vector3.up*1.8f,"EARTH SHATTER!",elemColor);
   if(Visual.MotionV2Active){landState="land_hard";landUntil=g.Elapsed+.4f;Visual.Restart("land_hard");SwingFx.GroundSlam(transform.position,Power,1.5f);}
   var weapon=g.CurrentWeapon;
   float pReach=4.8f*weapon.Reach*BlacksmithSystem.ReachMult(g.Save,weapon.Id);
   float pDmg=3.8f*weapon.Damage*BlacksmithSystem.DamageMult(g.Save,weapon.Id)*(1f+g.Save.arsenalRank*.08f)*BuildProgression.ExtraCombatDamageMultiplier(g.Save,weapon,false,false,true,true);
   var plungeFoes=g.RentEnemySnapshot();
   try{for(int fi=0;fi<plungeFoes.Count;fi++){
    var foe=plungeFoes[fi];if(!foe||foe.Health<=0)continue;
    Vector3 toFoe=foe.transform.position-transform.position;toFoe.y=0;
    if(toFoe.magnitude<pReach+foe.Radius){
     float prior=foe.Health;
     foe.Hit(pDmg,Power,true,toFoe.normalized);
     foe.Stun(.8f);
     if(UsingCombatV2&&foe.Health<prior){foe.PoiseHit(foe.Boss?3f:6f*BlacksmithSystem.PoiseMult(g.Save,weapon.Id)*BuildProgression.PoiseMultiplier(g.Save,weapon,foe.Boss));AddBurst(Mathf.Min(10f,(prior-foe.Health)*3f));if(foe.Health>0&&!foe.Boss)foe.Launch(toFoe.sqrMagnitude>.01f?toFoe.normalized:transform.forward,7.5f,1.6f);}
    }
   }}finally{g.ReturnEnemySnapshot(plungeFoes);}
   RealmPuzzles.OnBurst(transform.position,pReach*.7f,Power);
   for(int i=BreakableCrate.All.Count-1;i>=0;i--){
    var c=BreakableCrate.All[i];if(!c)continue;
    Vector3 d=c.transform.position-transform.position;d.y=0;
    if(d.magnitude<pReach)c.Break();
   }
   if(Power==2){
    for(int pi=RealmPickup.Active.Count-1;pi>=0;pi--){
     var pickup=RealmPickup.Active[pi];
     if(pickup&&Vector3.Distance(transform.position,pickup.transform.position)<14f){
      pickup.transform.position=Vector3.MoveTowards(pickup.transform.position,transform.position+Vector3.up*.8f,18f*Time.deltaTime);
     }
    }
   }
  }

   // Timing-based guard: a short window that negates one incoming hit, stuns the
   // attacker and opens a counter. Armed Aster raises a real block; unarmed
   // Aster braces in the charged pose until a dedicated animation is baked.
   string HitVariant(){int r=Random.Range(0,5);return r==0?"hit":r==1?"hit_2":r==2?"hit_3":r==3?"hit_4":"hit_5";}
   string ParryState(){return WeaponCatalog.AttackStyle(RealmGame.I.CurrentWeapon)=="unarmed"?"charged":"block";}
   void Parry(){
   float now=RealmGame.I.Elapsed;if(now<parryReady)return;
   var g=RealmGame.I;
   var skin=SkinCatalog.Get(g!=null?g.Save.equippedSkin:0);
   float extraWin=(g!=null&&g.Save!=null&&BuildProgression.HasTierPerk(g.Save,0,2,2,g.CurrentWeapon))?.08f:0f;
   float assistWin=(g!=null&&g.Save!=null&&g.Save.parryAssist)?.14f:0f;
   float diffWin=EndgameSystem.ParryWindowDelta(g?.Save);
   parryUntil=now+Mathf.Max(.10f,.2f+skin.BonusParryWindow+extraWin+assistWin+diffWin);parryReady=now+.55f;
   RealmGame.I.Sound("player_dash");
   Visual.Restart(ParryState());
  }
  void ParrySuccess(Vector3 source){
   var g=RealmGame.I;parryUntil=0;parryReady=g.Elapsed+.55f;
   if(g.Trial)g.Trial.PerfectDefense();
   if(g.Save!=null)g.Save.lifetimeParries++;
   g.HitStop(.14f,.08f);g.CameraRig.Shake=.35f;g.Sound("impact");g.Sound("parry_clang");g.Haptic();
   BuildEffects.PerfectDefense(true);
   Energy=Mathf.Min(100,Energy+25+RealmGame.I.Save.tempoRank*5);counterUntil=g.Elapsed+2.4f;
   HitSpark.Burst(transform.position+Vector3.up*.95f,-transform.forward,new Color(1f,.96f,.72f),32);
   DamageTip.Show(transform.position+Vector3.up*1.95f,"PARRY! RIPOSTE OPEN!",new Color(1f,.94f,.6f));
   if(!Grounded){
    AirParries++;airDashes=Mathf.Max(airDashes,1);vertical=Mathf.Max(vertical,4.2f);
    AddBurst(18f);
    DamageTip.Show(transform.position+Vector3.up*2.3f,"AIR PARRY!",new Color(.6f,.95f,1f));
   }
   for(int bi=EnemyBolt.Active.Count-1;bi>=0;bi--){
    var bolt=EnemyBolt.Active[bi];
    if(bolt&&!bolt.Reflected&&Vector3.Distance(transform.position+Vector3.up*.9f,bolt.transform.position)<4.2f)bolt.Deflect(this);
   }
   var foe=NearestEnemy(source,5.5f);
   if(!foe)foe=NearestEnemy(transform.position,5.5f);
   if(foe){
    Vector3 knockDir=foe.transform.position-transform.position;knockDir.y=0;
    if(knockDir.sqrMagnitude<.01f)knockDir=transform.forward;else knockDir.Normalize();
    foe.Stun(1.6f);
    float knockDist=foe.Boss?.8f:1.85f;
    foe.PushBack(knockDir,knockDist,.22f);
    Vfx.Play("ga_vfx_Nova_01",foe.transform.position+Vector3.up*1f,Quaternion.identity,foe.Boss?1.4f:.9f);
    g.Sound("blade");
   }
   Visual.Restart(ParryState());
   Vfx.Play("ga_vfx_Shield_01",transform.position+Vector3.up*1f,Quaternion.identity,1.0f);
   OnPerfectDefense(true);
   CombatStyle.Record(Grounded?"parry":"air_parry",20f);
   float poiseHit=(foe&&foe.Boss?5f:7f)+(BuildProgression.Has(g.Save,14)?10f:0f);
   if(foe)foe.PoiseHit(poiseHit);
   if(BuildProgression.HasSet2(g.Save,3)){
    Pulse.Create(transform.position+Vector3.up*.4f,4.5f,new Color(1f,.82f,.32f),.35f);
    var pFoes=g.RentEnemySnapshot();
    try{for(int pi=0;pi<pFoes.Count;pi++){var pe=pFoes[pi];if(!pe||pe.Health<=0)continue;if((pe.transform.position-transform.position).sqrMagnitude<=4.5f*4.5f)pe.PoiseHit((pe.Boss?5f:7f)*1.3f);}}finally{g.ReturnEnemySnapshot(pFoes);}
   }
   FracturedRift.OnParry(this,foe);
  }
  // A dodge that actually shrugs off a hit during its active i-frame window
  // rewards the player with energy and a counter opening.
  void PerfectDodge(Vector3 source){
   if(dodgeRewarded)return;dodgeRewarded=true;
   var g=RealmGame.I;g.HitStop(.1f,.1f);g.CameraRig.Shake=.2f;g.Sound("player_dash");g.Haptic();
   if(g.Trial)g.Trial.PerfectDefense();
   if(g.Save!=null)g.Save.lifetimeDodges++;
   BuildEffects.PerfectDefense(false);
   Energy=Mathf.Min(100,Energy+15);counterUntil=g.Elapsed+1.4f;
   DamageTip.Show(transform.position+Vector3.up*1.95f,"PERFECT DODGE",new Color(.65f,.95f,1f));
   CombatStyle.Record("dodge",16f);
   if(BuildProgression.HasCapstone(g.Save,0,g.CurrentWeapon)){
    shadowStepReady=true;
    DamageTip.Show(transform.position+Vector3.up*2.3f,"SHADOW STEP READY!",new Color(.75f,.85f,1f));
   }
   if(BuildProgression.Has(g.Save,16))AddBurst(8f);
   OnPerfectDefense(false);
   FracturedRift.OnPerfectDodge(this,source);
  }
  Enemy NearestEnemy(Vector3 source,float range){
   Enemy best=null;float closest=range;
   foreach(var foe in RealmGame.I.Enemies){if(!foe||foe.Health<=0)continue;float d=Vector3.Distance(foe.transform.position,source);if(d<closest){closest=d;best=foe;}}
   return best;
  }

  // Spellbolt skill (F key / SPELL touch button): a fast elemental projectile
  // with soft homing toward the enemy ahead. Shares the Power element (Q) and
  // scales with powerRank like every other elemental hit, so weaknesses and
  // reactions apply automatically through Enemy.Hit.
  void CastSpell(){
   var g=RealmGame.I;
   if(g.Elapsed<spellUntil)return;
   float cost=BuildProgression.SpellCost(g.Save,g.CurrentWeapon,15f,!Grounded&&jumps>=2)*FracturedRift.SpellCostMultiplier();
   if(Energy<cost){g.Sound("power_fail");g.Tell("Wait for your energy to recharge.");spellUntil=g.Elapsed+.3f;return;}
   Energy-=cost;spellUntil=g.Elapsed+.8f;
   g.Sound(Power==0?"ember_cast":Power==1?"frost_cast":"gale_cast");
   PlayCastPose();
   Vector3 dir=transform.forward;dir.y=0;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;dir.Normalize();
   Vector3 origin=transform.position+Vector3.up*1.1f+dir*.5f;
   Vfx.Play("ga_vfx_MuzzleFlash_01",origin,Quaternion.LookRotation(dir),.8f);
   SpellBolt.Create(origin,dir,Power);
  }
  // Charged spell: a lobbed arc that detonates in an area on landing.
  void LobSpell(){
   var g=RealmGame.I;
   if(g.Elapsed<spellUntil)return;
   float cost=BuildProgression.SpellCost(g.Save,g.CurrentWeapon,20f,!Grounded&&jumps>=2)*FracturedRift.SpellCostMultiplier();
   if(Energy<cost){g.Sound("power_fail");g.Tell("Wait for your energy to recharge.");spellUntil=g.Elapsed+.3f;return;}
   Energy-=cost;spellUntil=g.Elapsed+.95f;
   g.Sound(Power==0?"ember_cast":Power==1?"frost_cast":"gale_cast");
   PlayCastPose();
   Vector3 dir=transform.forward;dir.y=0;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;dir.Normalize();
   Vector3 origin=transform.position+Vector3.up*1.1f+dir*.5f;
   Vfx.Play("ga_vfx_MuzzleFlash_01",origin,Quaternion.LookRotation(dir),1f);
   SpellBolt.Create(origin,dir,Power,true);
  }
  // Grapple 2.0: 360-degree world route anchors + combat grapple (zips to
  // staggered/airborne foes or yanks shielded foes off-balance).
  public bool FindGrappleTarget(out Vector3 point,out Enemy foe,out bool isCombat){
   point=Vector3.zero;foe=null;isCombat=false;
   var g=RealmGame.I;if(g==null)return false;
   Vector3 p=transform.position;Vector3 fwd=transform.forward;fwd.y=0;
   if(fwd.sqrMagnitude<.01f)fwd=Vector3.forward;else fwd.Normalize();
   // Combat grapple: hard/soft lock or exposed/flying/shielded foe in range
   Enemy lockT=SoftLock.Target;
   float bestCombat=float.MaxValue;
   if(lockT&&lockT.Health>0&&lockT.gameObject.activeInHierarchy){
    float d=Vector3.Distance(p,lockT.transform.position);
    if(d>=3.8f&&d<=18f){foe=lockT;point=lockT.transform.position+Vector3.up*1.15f;isCombat=true;return true;}
   }
   foreach(var e in g.Enemies){
    if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;
    if(!e.Broken&&!e.Airborne&&e.Kind!=11&&e.Kind!=17&&e.Kind!=5)continue;
    Vector3 to=e.transform.position-p;float d=to.magnitude;
    if(d<3.8f||d>17f)continue;
    to.y=0;float dot=to.sqrMagnitude>.01f?Vector3.Dot(fwd,to.normalized):1f;
    if(dot<.1f)continue;
    float s=d*(1.35f-dot*.35f);
    if(s<bestCombat){bestCombat=s;foe=e;}
   }
   if(foe){point=foe.transform.position+Vector3.up*1.15f;isCombat=true;return true;}
   if(g.World==null||g.World.Route==null)return false;
   float bestScore=float.MaxValue;bool found=false;
   foreach(var node in g.NavigationRoute){
    Vector3 to=node-p;float d=to.magnitude;
    if(d<3.5f||d>22f)continue;
    Vector3 flat=new Vector3(to.x,0f,to.z);
    float dot=flat.sqrMagnitude>.01f?Vector3.Dot(fwd,flat.normalized):1f;
    // Allow 360-degree grapple targets, preferring where Aster looks
    float s=d*(dot>.2f?.75f:dot>-.2f?1.05f:1.35f);
    if(s<bestScore){bestScore=s;point=node+Vector3.up*1.4f;found=true;}
   }
   return found;
  }
  void TryGrapple(){
   var g=RealmGame.I;if(!FindGrappleTarget(out var pt,out var targetFoe,out bool combat))return;
   if(combat&&targetFoe){
    if(targetFoe.Kind==5&&!targetFoe.Broken){
     targetFoe.Stun(1.0f);targetFoe.PushBack(transform.position-targetFoe.transform.position,2.2f,.22f);
     DamageTip.Show(targetFoe.transform.position+Vector3.up*1.8f,"GUARD YANKED!",new Color(.4f,.95f,1f));
     pullPoint=Vector3.Lerp(transform.position,targetFoe.transform.position,.55f)+Vector3.up*.8f;
    }else{
     pullPoint=targetFoe.transform.position+Vector3.up*1.15f;
    }
    airDashes=Mathf.Max(airDashes,1);
   }else{
    pullPoint=pt;
   }
   pullUntil=g.Elapsed+.5f;
   velocity=Vector3.zero;vertical=Mathf.Max(vertical,4f);
   CombatStyle.Record("grapple",10f);
   g.Sound("player_dash");
   Vfx.Play("ga_vfx_Lightning_02",transform.position+Vector3.up*1f,Quaternion.identity,.7f);
  }
  void Cast(){
   if(UsingCombatV2&&BurstReady&&Health>0){RealmBurst();return;}
   var g=RealmGame.I;float cost=28-g.Save.powerRank*2;
   if(Energy<cost){g.Sound("power_fail");g.Tell("Wait for your energy to recharge.");return;}
   Energy-=cost;
   g.Sound(Power==0?"ember_cast":Power==1?"frost_cast":"gale_cast");
   if(Visual.MotionV2Active)PlayCastPose();

   // Cast elemental burst
   Color elemColor=Power==0?new Color(1f,.38f,.1f):Power==1?new Color(.22f,.85f,1f):new Color(.3f,1f,.62f);
   SlashArc.Create(transform.position+Vector3.up*.5f,transform.forward,0,true,Power);
   Vfx.Play(Power==0?"ga_vfx_Flames_01":Power==1?"ga_vfx_Explosion_02":"ga_vfx_Tornado_01",transform.position+Vector3.up*.9f,Quaternion.identity,Power==2?1.3f:.9f);

   var castFoes=g.RentEnemySnapshot();
   try{for(int ci=0;ci<castFoes.Count;ci++){var e=castFoes[ci];
    if(e&&e.Health>0&&Vector3.Distance(transform.position,e.transform.position)<6.5f){
     e.Hit(2.5f+g.Save.powerRank*.5f,Power,true,(e.transform.position-transform.position).normalized);AddBurst(3f);}}}finally{g.ReturnEnemySnapshot(castFoes);}
   RealmPuzzles.OnSpell(transform.position,Power,6.5f);

   if(Power==2){
    for(int bi=EnemyBolt.Active.Count-1;bi>=0;bi--){var p=EnemyBolt.Active[bi];
     if(p&&Vector3.Distance(transform.position,p.transform.position)<7.5f)Destroy(p.gameObject);}
    vertical=Mathf.Max(vertical,6f);
    FracturedRift.OnGaleImpact(transform.position,this);
   }
  }
  // CharacterController shoves dynamic props (pushable blocks) on contact.
  void OnControllerColliderHit(ControllerColliderHit hit){
   var rb=hit.rigidbody;if(!rb||rb.isKinematic||!rb.GetComponent<PushableBlock>()||hit.moveDirection.y<-.3f)return;
   Vector3 push=hit.moveDirection;push.y=0;
   Vector3 horizontal=rb.linearVelocity;horizontal.y=0;
   rb.AddForce(Vector3.ClampMagnitude(push*2.6f-horizontal,.35f),ForceMode.VelocityChange);
  }
 }

  // Hero spell bolt: fast elemental projectile with soft homing. Its look is
  // built from in-project assets — a tinted shard + Kenney flare core, a smoke
  // trail, and one attached element shell (eric fireball / mayker water /
  // mayker electric projectiles). Impacts reuse the shared puff + sparks.
  public class SpellBolt:MonoBehaviour {
   Vector3 direction;float speed=14f,life=2.2f,damage,coreBase=.3f,phase;int power,rank;Transform core,flare;
   bool lob;float vy,detonateY;
   static int spawnCount;
   static Mesh shardMesh,quadMesh;
   static readonly System.Collections.Generic.Dictionary<string,Material> spellMats=new System.Collections.Generic.Dictionary<string,Material>();
   static Mesh Shard(){
    if(shardMesh)return shardMesh;
    var m=new Mesh{name="Spell shard"};
    m.vertices=new[]{new Vector3(0,.5f,0),new Vector3(0,-.5f,0),new Vector3(.22f,0,0),new Vector3(-.22f,0,0),new Vector3(0,0,.22f),new Vector3(0,0,-.22f)};
    m.triangles=new[]{0,2,4, 0,4,3, 0,3,5, 0,5,2, 1,4,2, 1,3,4, 1,5,3, 1,2,5};
    m.RecalculateNormals();m.RecalculateBounds();shardMesh=m;return m;
   }
   static Mesh Quad(){
    if(quadMesh)return quadMesh;
    var m=new Mesh{name="Spell quad"};
    m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
    m.triangles=new[]{0,1,2,0,2,3};m.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
    m.RecalculateNormals();m.RecalculateBounds();quadMesh=m;return m;
   }
   static Material SpellGlow(Color c){
    string key=ColorUtility.ToHtmlStringRGB(c);
    if(spellMats.TryGetValue(key,out var m))return m;
    m=new Material(Shader.Find("Standard")){name="Spell glow "+key};
    m.SetColor("_Color",c);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*1.8f);
    m.SetFloat("_Metallic",0f);m.SetFloat("_Glossiness",.4f);spellMats[key]=m;return m;
   }
   static Color ElemColor(int power,int rank=0){
    Color c=power==0?new Color(1,.45f,.12f):power==1?new Color(.25f,.85f,1f):new Color(.35f,1f,.65f);
    return Color.Lerp(c,Color.white,Mathf.Clamp01(rank*.14f));
   }
   static string ShellFor(int power)=>power==0?"eric_FX_Fireball":power==1?"mayker_Slash Projectile VFX Water":"mayker_Slash Projectile VFX Eletric";
   // (ShellFor retained for reference; the Eric pack ships URP shaders which
   // render magenta in this BIRP project, so bolts are code-built only.)
   public static void Create(Vector3 p,Vector3 dir,int power,bool lob=false){
    var g=RealmGame.I;if(!g||!g.SceneRoot)return;
    var go=new GameObject(lob?"Hero lob":"Hero spell");go.transform.SetParent(g.SceneRoot,false);go.transform.position=p;
    int rank=g.Save.powerRank;
    Color color=ElemColor(power,rank);
    var bolt=go.AddComponent<SpellBolt>();bolt.direction=dir;bolt.power=power;bolt.rank=rank;bolt.lob=lob;
    if(lob){bolt.speed=8.5f;bolt.life=3f;bolt.vy=5.6f;bolt.detonateY=p.y-.2f;}
    bolt.damage=(2.2f+rank*.45f+(lob?.8f:0f))*BuildProgression.SpellDamageMultiplier(g.Save,g.CurrentWeapon);
    bolt.phase=(spawnCount%100)*0.0628f;spawnCount++;
    bolt.coreBase=.3f*(1f+.18f*rank);
    var coreGo=new GameObject("Spell core");coreGo.transform.SetParent(go.transform,false);
    coreGo.AddComponent<MeshFilter>().sharedMesh=Shard();
    var cr=coreGo.AddComponent<MeshRenderer>();cr.sharedMaterial=SpellGlow(color);cr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;cr.receiveShadows=false;
    coreGo.transform.localScale=Vector3.one*bolt.coreBase;bolt.core=coreGo.transform;
    var flareTex=Resources.Load<Texture2D>("VFX/Textures/flare_01");
    if(flareTex){
     var fl=new GameObject("Spell flare");fl.transform.SetParent(go.transform,false);
     fl.AddComponent<MeshFilter>().sharedMesh=Quad();
     var mr=fl.AddComponent<MeshRenderer>();var fm=new Material(Shader.Find("Sprites/Default"));fm.mainTexture=flareTex;fm.color=color;mr.sharedMaterial=fm;
     mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
     fl.transform.localScale=Vector3.one*.8f*(1f+.2f*rank);bolt.flare=fl.transform;
    }
    var smoke=Resources.Load<Texture2D>("VFX/Textures/smoke_04");
    if(smoke){
     var tr=new GameObject("Spell trail");tr.transform.SetParent(go.transform,false);
     var ps=tr.AddComponent<ParticleSystem>();
     var main=ps.main;main.playOnAwake=false;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
     main.loop=false;main.duration=10;main.startLifetime=.45f;main.startSpeed=0f;main.startSize=.35f+.08f*rank;main.maxParticles=24;main.startColor=color;main.simulationSpace=ParticleSystemSimulationSpace.World;
     var em=ps.emission;em.rateOverTime=28+10*rank;
     var sh=ps.shape;sh.enabled=false;
     var pr=tr.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=Vfx.TintedSprite(smoke,color);
     ps.Play();
    }
   }
   void Update(){
    var g=RealmGame.I;if(g.Screen!=GameScreen.Playing)return;
    Enemy best=null;float bestScore=.93f;
    foreach(var e in g.Enemies){
     if(!e||e.Health<=0)continue;Vector3 to=e.transform.position+Vector3.up*.8f-transform.position;
     float dist=to.magnitude;if(dist>8)continue;
     float dot=Vector3.Dot(direction,to.normalized);if(dot>bestScore){bestScore=dot;best=e;}
    }
    if(best){Vector3 want=(best.transform.position+Vector3.up*.8f-transform.position).normalized;direction=Vector3.Slerp(direction,want,Mathf.Min(1f,Time.deltaTime*2f)).normalized;}
    float step=speed*Time.deltaTime;
    Vector3 perp=Vector3.Cross(direction,Vector3.up);if(perp.sqrMagnitude<.01f)perp=Vector3.right;perp.Normalize();
    float wob=Mathf.Sin(g.Elapsed*9f+phase)*.12f;
    if(core){core.Rotate(320*Time.deltaTime,410*Time.deltaTime,0);core.localPosition=perp*wob;core.localScale=Vector3.one*coreBase*(1f+.18f*Mathf.Sin(g.Elapsed*14f+phase));}
    if(flare){flare.localPosition=perp*wob;if(Camera.main)flare.rotation=Camera.main.transform.rotation;}
    life-=Time.deltaTime;
    if(lob){
     vy-=20f*Time.deltaTime;
     transform.position+=(direction*speed+Vector3.up*vy)*Time.deltaTime;
     var lobFoes=g.RentEnemySnapshot();
     try{for(int li=0;li<lobFoes.Count;li++){
      var e=lobFoes[li];if(!e||e.Health<=0)continue;Vector3 d=e.transform.position-transform.position;
      if(new Vector2(d.x,d.z).magnitude<e.Radius+.6f&&Mathf.Abs(d.y)<1.8f){Detonate();return;}
     }}finally{g.ReturnEnemySnapshot(lobFoes);}
     if(vy<0f&&transform.position.y<detonateY){Detonate();return;}
    }else{
     transform.position+=direction*step;
     if(RealmPuzzles.OnSpell(transform.position,power,.7f)){KenneyPuff.Burst(transform.position,ElemColor(power,rank),12,1f);Destroy(gameObject);return;}
     ExpansionChapter.OnTactileStrike(transform.position,direction,.9f,power);
     for(int ei=ExplosiveBarrel.All.Count-1;ei>=0;ei--){var b=ExplosiveBarrel.All[ei];if(b&&Vector3.Distance(transform.position,b.transform.position)<1.2f){b.Detonate();Destroy(gameObject);return;}}
     if(power==2)foreach(var pb in Object.FindObjectsByType<PushableBlock>(FindObjectsSortMode.None))if(pb&&Vector3.Distance(transform.position,pb.transform.position)<1.6f)pb.ApplyGaleImpulse(direction);
     var boltFoes=g.RentEnemySnapshot();
     try{for(int bi=0;bi<boltFoes.Count;bi++){
      var e=boltFoes[bi];if(!e||e.Health<=0)continue;Vector3 d=e.transform.position-transform.position;
      if(new Vector2(d.x,d.z).magnitude<e.Radius+.38f&&Mathf.Abs(d.y)<1.6f){
       float prior=e.Health;
       e.Hit(damage,power,true,direction);
       if(g.Player&&e.Health<prior)g.Player.NotifySpecialHit(e,prior-e.Health,.9f,false,"spell");
       KenneyPuff.Burst(transform.position,ElemColor(power,rank),10+4*rank,.8f+.35f*rank);
       ImpactMarks.Place(transform.position,1f,ElemColor(power,rank));
       if(power==2)FracturedRift.OnGaleImpact(transform.position,g.Player);
       Destroy(gameObject);return;
      }
     }}finally{g.ReturnEnemySnapshot(boltFoes);}
    }
    if(life<=0){if(lob)Detonate();else Destroy(gameObject);}
   }
   void Detonate(){
    var g=RealmGame.I;
    for(int i=0;i<g.Enemies.Count;i++){var e=g.Enemies[i];if(!e||e.Health<=0)continue;if(Vector3.Distance(e.transform.position,transform.position)<2.8f){float prior=e.Health;e.Hit(damage,power,true,(e.transform.position-transform.position).normalized);if(g.Player&&e.Health<prior)g.Player.NotifySpecialHit(e,prior-e.Health,1.3f,true,"spell");}}
    if(power==2)FracturedRift.OnGaleImpact(transform.position,g.Player);
    RealmPuzzles.OnBurst(transform.position,2.8f,power);RealmPuzzles.OnSpell(transform.position,power,2.8f);
    Vfx.Play("ga_vfx_Explosion_01",transform.position,Quaternion.identity,1.1f);
    KenneyPuff.Burst(transform.position,ElemColor(power,rank),18,1.4f);
    ImpactMarks.Place(transform.position,2f,ElemColor(power,rank));
    Destroy(gameObject);
   }
  }
  // Moon Chakram's charged throw: an outward disc that returns to Aster,
  // damaging on both passes. Ricochets read as a real weapon identity rather
  // than another melee arc.
  public class ChakramProjectile:MonoBehaviour {
   EquippedWeapon equipment;
   Vector3 dir;float damage,age,outTime=.45f;int power;bool returning;Transform disc,player;
   readonly System.Collections.Generic.Dictionary<Enemy,float> lastHit=new System.Collections.Generic.Dictionary<Enemy,float>();
   public static void Throw(Vector3 p,Vector3 forward,float dmg,int pow){
    var g=RealmGame.I;if(g==null||g.SceneRoot==null)return;
    var equipped=g.Player?g.Player.GetComponentInChildren<EquippedWeapon>():null;
    if(!equipped||equipped.Id!=WeaponId.MoonChakram||equipped.InFlight)return;
    var go=new GameObject("Moon chakram");go.transform.SetParent(g.SceneRoot,false);go.transform.position=p;
    var c=go.AddComponent<ChakramProjectile>();c.dir=forward;c.damage=dmg;c.power=pow;c.player=g.Player?g.Player.transform:null;
    var dgo=WeaponCatalog.CreateModel(WeaponId.MoonChakram,go.transform);
    if(!dgo){Destroy(go);return;}
    var renderer=dgo.GetComponentInChildren<Renderer>();
    if(renderer){
     var size=renderer.localBounds.size;
     var axis=size.x<=size.y&&size.x<=size.z?Vector3.right:size.y<=size.z?Vector3.up:Vector3.forward;
     dgo.transform.rotation=Quaternion.FromToRotation(renderer.transform.TransformDirection(axis),Vector3.up)*dgo.transform.rotation;
     dgo.transform.position+=p-renderer.bounds.center;
    }
    c.equipment=equipped;equipped.BeginThrow();c.disc=go.transform;
   }
   void Update(){
    var g=RealmGame.I;if(!g||!player||!equipment){Destroy(gameObject);return;}if(g.Screen!=GameScreen.Playing)return;
    age+=Time.deltaTime;
    if(!returning){transform.position+=dir*15f*Time.deltaTime;if(age>=outTime)returning=true;}
    else{
     if(player){Vector3 to=equipment.CatchPosition-transform.position;float d=to.magnitude;
      if(d<1.1f){Destroy(gameObject);return;}
      transform.position=Vector3.MoveTowards(transform.position,equipment.CatchPosition,18f*Time.deltaTime);}
    }
    if(disc)disc.Rotate(0,900f*Time.deltaTime,0);
    var discFoes=g.RentEnemySnapshot();
    try{for(int di=0;di<discFoes.Count;di++){
     var e=discFoes[di];if(!e||e.Health<=0)continue;Vector3 d=e.transform.position-transform.position;
     if(new Vector2(d.x,d.z).magnitude<e.Radius+.55f&&Mathf.Abs(d.y)<1.8f){
      float last;lastHit.TryGetValue(e,out last);
      if(Time.time-last<.25f)continue;
      lastHit[e]=Time.time;
      float prior=e.Health;
      e.Hit(damage,power,true,(e.transform.position-transform.position).normalized);
      if(g.Player&&e.Health<prior)g.Player.NotifySpecialHit(e,prior-e.Health,1f,true,"special");
      HitSpark.Burst(transform.position,d.normalized,new Color(1f,.95f,.7f),8);
      KenneyPuff.Burst(transform.position,new Color(1f,.9f,.6f),6,.6f);
     }
    }}finally{g.ReturnEnemySnapshot(discFoes);}
    if(age>3.5f)Destroy(gameObject);
   }
   void OnDestroy(){if(equipment)equipment.EndThrow();}
  }
  public class CharacterVisual:MonoBehaviour {
  public Animator animator;PlayableGraph graph;AnimationMixerPlayable mixer;AnimationClipPlayable[] playable=new AnimationClipPlayable[2];AnimationClip[] clips;string current="";float blend;int slot;bool hasGraph;Transform fallbackBody;
  // Extra per-role clips (boss movesets): attack_2/victory/gethit/dizzy loaded
  // from Animations/<role>_<state> for rigged enemy roles with authored extras.
  public readonly System.Collections.Generic.Dictionary<string,AnimationClip> extraClips=new System.Collections.Generic.Dictionary<string,AnimationClip>();
  public bool UsesFallback=>fallbackBody!=null;
  // Per-weapon attack style variants (chop/spear/unarmed × combo 1-3), baked by
  // AsterPhase1 alongside the base set. Entries stay null when a style file is
  // missing and playback falls back to the slash clips, so a partial bake set
  // can never break attacks.
  AnimationClip[] chopClips=new AnimationClip[3],spearClips=new AnimationClip[3],unarmedClips=new AnimationClip[3];
  public string CurrentState=>current;
  bool lavaBoss;
  static readonly string[] Names={"idle","walk","run","attack_1","attack_2","attack_3","charged","jump","double_jump","dodge","hit","death","block","hit_2","hit_3","cast","roll","hit_4","hit_5"};
  // Motion set V2 (Round 12): Aster plays the open-world motion library (AsterMotion) with start offsets,
  // stride-matched locomotion and the body-height side-car. OFF = the original Phase 1 set, exactly as before.
  public static bool MotionV2=true;
  bool v2;Transform model;Vector3 modelBase;readonly MotionClipMeta[] slotMeta=new MotionClipMeta[2];readonly bool[] slotLoop=new bool[2];float fadeRate;
  public bool MotionV2Active=>v2;
  public bool Freeze; // frozen solid: the pose holds still (enemy frost status)
  public string CurrentClip{get;private set;}=""; // the clip actually playing (chop_2 for the logical attack_2)

  public static CharacterVisual Create(string role,Transform parent,float height,Color color){
   var holder=new GameObject(role+" visual");holder.transform.SetParent(parent,false);
   bool isAsterRole=role=="Aster"||role.StartsWith("Aster_");
   if(isAsterRole)holder.transform.localPosition=new Vector3(0,-.055f,0);
   var v=holder.AddComponent<CharacterVisual>();
   v.lavaBoss=role=="LavaBoss";
   GameObject modelRef=null;
   var prefab=Resources.Load<GameObject>("Characters/"+role);
   if(prefab){
    var model=Instantiate(prefab,holder.transform);
    model.transform.localPosition=Vector3.zero;
    modelRef=model;
    if(role=="Aster"){
     var asterMaterial=Resources.Load<Material>("Materials/Aster");
     if(!asterMaterial)throw new System.Exception("Missing runtime Aster material");
     foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=asterMaterial;
    }else if(role.StartsWith("Aster_")){
     var skinMaterial=Resources.Load<Material>("Materials/"+role);
     if(skinMaterial)foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=skinMaterial;
    }else{
     var skin=CharacterSkin(role);
     if(skin)foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=skin;
    }
    v.animator=model.GetComponentInChildren<Animator>();
    if(v.animator){
     v.animator.applyRootMotion=false;
     v.animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
    }
    // The supplied Aster mesh already includes a sword; avoid attaching a second weapon.
    if(role=="Aster"&&model.GetComponentsInChildren<SkinnedMeshRenderer>().Length==0){
     Transform rightHand=null;
     foreach(var t in model.GetComponentsInChildren<Transform>()){
      if(t.name.Equals("hand_R",System.StringComparison.OrdinalIgnoreCase)||t.name.EndsWith("hand_r",System.StringComparison.OrdinalIgnoreCase)||t.name.EndsWith("RightHand",System.StringComparison.OrdinalIgnoreCase)){
       rightHand=t;break;
      }
     }
     if(rightHand!=null)HeroWeapon.Attach(rightHand);
    }
   }else{
    v.fallbackBody=Art.Shape("Body",PrimitiveType.Capsule,Vector3.up*.9f,new Vector3(.65f,.65f,.5f),color,holder.transform).transform;
    Art.Shape("Head",PrimitiveType.Sphere,Vector3.up*1.65f,Vector3.one*.45f,new Color(.85f,.71f,.52f),holder.transform);
    Art.Shape("Blade",PrimitiveType.Cube,new Vector3(.5f,.9f,.28f),new Vector3(.1f,.9f,.1f),Color.white,holder.transform);
    holder.transform.localScale=Vector3.one*height/1.8f;
   }

   v.clips=new AnimationClip[Names.Length];
   // The supplied Mixamo Aster clips are generated into Resources/Animations/Aster.
   // Other characters retain the existing shared fallback set.
    for(int i=0;i<Names.Length;i++){
     if(isAsterRole)v.clips[i]=Resources.Load<AnimationClip>("Animations/Aster/"+Names[i]);
     else{
      string legacy=Names[i].StartsWith("attack_")?"attack":Names[i]=="charged"?"attack":Names[i]=="run"?"walk":Names[i];
      v.clips[i]=Resources.Load<AnimationClip>("Animations/"+role+"/"+Names[i])
        ??Resources.Load<AnimationClip>("Animations/"+role+"/"+legacy)
        ??(role=="Footman"?Resources.Load<AnimationClip>("Animations/Elite/"+legacy):null)
        ??Resources.Load<AnimationClip>("Animations/"+role+"_"+Names[i])
        ??Resources.Load<AnimationClip>("Animations/"+role+"_"+legacy)
        ??Resources.Load<AnimationClip>("Animations/Shared/"+legacy);
     }
    }
   if(isAsterRole&&System.Array.Exists(v.clips,c=>c==null))throw new System.Exception("Aster Phase 1 animation set is incomplete");
   if(isAsterRole&&MotionV2&&modelRef&&AsterMotion.Available){v.v2=true;v.model=modelRef.transform;}
   if(isAsterRole)for(int s=0;s<3;s++){
    v.chopClips[s]=Resources.Load<AnimationClip>("Animations/Aster/chop_"+(s+1));
    v.spearClips[s]=Resources.Load<AnimationClip>("Animations/Aster/spear_"+(s+1));
    v.unarmedClips[s]=Resources.Load<AnimationClip>("Animations/Aster/unarmed_"+(s+1));
   }
   if(!isAsterRole)foreach(var st in new[]{"attack_2","victory","gethit","dizzy","run_fast"}){
    var extra=Resources.Load<AnimationClip>("Animations/"+role+"_"+st);
    if(extra)v.extraClips[st]=extra;
   }
   if(!isAsterRole){var runFast=Resources.Load<AnimationClip>("Animations/"+role+"_run");if(runFast)v.extraClips["run_fast"]=runFast;}
   if(role=="StoneBrute")foreach(var st in new[]{"slam","sweep","stomp","eruption","roar","charge_ready"}){var clip=Resources.Load<AnimationClip>("Animations/StoneBrute_"+st);if(clip)v.extraClips[st]=clip;}
   // Removed dynamic Animator addition. Prefabs should contain their own Animators if they are animated.
   // Normalize any FBX model to the requested role height and ground it on its
   // real bounds — pack FBX ship arbitrary scales and pivot offsets (the golem
   // imported at 473 units with feet 1.3 below origin). Aster is exempt: its
   // prefab scale is baked by AsterPhase1.
    if(modelRef&&!isAsterRole){
     var renderers=modelRef.GetComponentsInChildren<Renderer>(true);
     if(renderers.Length>0){
      Bounds nb=renderers[0].bounds;
      for(int i=1;i<renderers.Length;i++)nb.Encapsulate(renderers[i].bounds);
      if(nb.size.y>.01f){
       float s=height/nb.size.y;
       modelRef.transform.localScale=Vector3.one*s;
       // Re-measure AFTER scaling, then shift in WORLD space so the mesh is
       // centered and grounded on the holder. Renderer.bounds is world
       // space — never fold it into localPosition: far down-route that
       // teleports the visible body back toward the world origin, and the
       // displaced mesh then swings wide whenever the enemy turns
       // ("flying enemies").
       nb=renderers[0].bounds;
       for(int i=1;i<renderers.Length;i++)nb.Encapsulate(renderers[i].bounds);
       Vector3 anchor=new Vector3(nb.center.x,nb.min.y,nb.center.z);
       modelRef.transform.position-=anchor-modelRef.transform.parent.position;
      }
     }
    }

   if(v.animator&&System.Array.Exists(v.clips,c=>c!=null)){
    v.graph=PlayableGraph.Create(role+" motion");v.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
    v.mixer=AnimationMixerPlayable.Create(v.graph,2);
    var output=AnimationPlayableOutput.Create(v.graph,"Character",v.animator);
    output.SetSourcePlayable(v.mixer);
    v.hasGraph=true;v.graph.Play();
   }
   if(v.v2&&!v.hasGraph)v.v2=false;
   if(v.v2)v.modelBase=v.model.localPosition; // same prefab baseline as the open world: no re-fit needed (OverhaulChecks compares old vs V2 soles)
   if((role=="IronGoblin"||role=="AshDemon"||role=="StoneBrute"||role=="StormStalker"||role=="StormScribe"||role=="TempestRegent"||role=="AstralSentinel"||role=="StarOracle"||role=="FractureKeeper")&&v.animator){
    // Grounding samples the animated soles even beyond the camera view.
    // A stale culled pose causes a height pop when the enemy becomes visible.
    v.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    var skin=v.GetComponentInChildren<SkinnedMeshRenderer>();
    if(skin)v.gameObject.AddComponent<EnemyGroundPose>().Setup(parent,skin);
    v.Play("idle");v.blend=1;v.mixer.SetInputWeight(v.slot,1);v.mixer.SetInputWeight(1-v.slot,0);
    // Bind these hand props from the drawn idle grip, rather than from T-pose.
    if(role=="StormScribe"||role=="AstralSentinel")v.graph.Evaluate(0);
   }
   return v;
  }

  // New enemy families ship as decimated showcase meshes with a basecolor baked
  // to Resources/Characters/Textures. Bind it at runtime; roles without a texture
  // (the original prefab families) are left untouched.
  static readonly System.Collections.Generic.Dictionary<string,Material> skins=new System.Collections.Generic.Dictionary<string,Material>();
  static Material CharacterSkin(string role){
   if(skins.TryGetValue(role,out var cached))return cached;
   var texture=Resources.Load<Texture2D>("Characters/Textures/"+role+"_basecolor");
   if(!texture){skins[role]=null;return null;}
   var mat=new Material(Shader.Find("Standard")){name=role,color=Color.white};
   mat.mainTexture=texture;mat.SetFloat("_Metallic",.05f);mat.SetFloat("_Glossiness",.26f);
   var normal=Resources.Load<Texture2D>("Characters/Textures/"+role+"_normal");
   if(normal){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
   skins[role]=mat;return mat;
  }

  public void Restart(string state){current="";Play(state);}
  // Manual playback-speed override for controller-driven movement (boss charge).
  public void SetCurrentSpeed(float s){if(hasGraph&&playable[slot].IsValid())playable[slot].SetSpeed(s);}
  public void PlayTimed(string state,float duration){
   Restart(state);
   if(hasGraph&&playable[slot].IsValid()){var c=playable[slot].GetAnimationClip();if(c)playable[slot].SetSpeed(c.length/Mathf.Max(.1f,duration));}
  }
  // ---- Motion set V2 -------------------------------------------------------------------------------------------
  // Plays the logical state (attack_2, charged, ...) with the weapon style's clip (chop_2, charged_spear, ...),
  // starting `start` seconds in (skips the take's idle lead-in) at `speed`, blended over `fade` seconds.
  public void PlayAt(string state,string style,float speed,float start,float fade=.08f){
   if(!v2){if(state.StartsWith("attack_")||state=="charged"){int combo=state.Length>7&&state.StartsWith("attack_")?Mathf.Clamp(state[7]-'0',1,3):1;PlayAttack(combo,state=="charged",1f,style);}else Restart(state);return;}
   string clipState=AsterMotion.Styled(state,style);
   var clip=AsterMotion.Clip(clipState)??AsterMotion.Clip(state);
   if(!clip){Restart(state);return;}
   current="";StartV2(clip,state,clipState,speed,start,fade,false);
  }
  public float[] StrikesV2(string state,string style)=>AsterMotion.Strikes(AsterMotion.Styled(state,style));
  public float FirstStrikeV2(string state,string style,float start)=>AsterMotion.FirstStrike(AsterMotion.Styled(state,style),start);
  public float ClipLengthV2(string state,string style)=>AsterMotion.Length(AsterMotion.Styled(state,style));
  // Walk/run chosen by real speed; playback matches the measured planted-foot stride so the feet never slide.
  public void PlayLocomotion(float speed,float maxSpeed){
   if(!v2){PlayWalk(Mathf.Clamp01(speed/Mathf.Max(.1f,maxSpeed)));return;}
   string want=speed>2.55f||(current=="run"&&speed>2.1f)?"run":"walk";
   if(current!=want){var clip=AsterMotion.Clip(want);if(clip)StartV2(clip,want,want,1f,0f,.16f,true);else{Play(want);return;}}
   var meta=AsterMotion.Meta(want);float stride=meta!=null&&meta.stride>.1f?meta.stride:(want=="walk"?1.96f:4.13f);
   float rate=want=="walk"?Mathf.Clamp(speed/stride,.55f,1.45f):Mathf.Clamp(speed/stride,.72f,1.3f);
   if(hasGraph&&playable[slot].IsValid())playable[slot].SetSpeed(rate);
  }
  // Default playback for states reached through Play()/Restart() on the V2 set.
  void PlayV2(string state){
   string clipState=state;
   if(state=="dodge")clipState=AsterMotion.Clip("dash")?"dash":"dodge"; // air dash: the forward dash pose, not the old backflip
   var clip=AsterMotion.Clip(clipState);
   if(!clip){int i=System.Array.IndexOf(Names,state);var old=i>=0?clips[i]:null;if(old){current="";StartV2(old,state,state,1f,0f,.1f,false);slotMeta[slot]=null;return;}clip=AsterMotion.Clip("idle");clipState="idle";}
   float speed=1f,start=0f,fade=.12f;
   switch(state){
    case "jump":fade=.06f;break;
    case "double_jump":speed=.9f;fade=.05f;break;
    case "fall":fade=.2f;break;
    case "land":speed=1.2f;fade=.04f;break;
    case "land_hard":speed=.9f;fade=.04f;break;
    case "dodge":speed=1.35f;start=.08f;fade=.04f;break;
    case "roll":speed=1.9f;start=.05f;fade=.05f;break;
    case "block":speed=1.6f;fade=.05f;break;
    case "cast":case "cast_ember":case "cast_frost":case "cast_gale":speed=1.25f;fade=.08f;break;
    case "burst":speed=.9f;fade=.08f;break;
    case "death":fade=.1f;break;
    case "idle":case "idle_2":case "combat_idle":case "combat_idle_1h":case "combat_idle_2h":case "combat_idle_polearm":fade=.22f;break;
   }
   if(state=="hit"||state.StartsWith("hit_")){speed=clip.length/.5f;fade=.05f;}
   current="";StartV2(clip,state,clipState,speed,start,fade,false);
  }
  void StartV2(AnimationClip clip,string state,string clipState,float speed,float start,float fade,bool keepPhase){
   double time=start;
   if(keepPhase&&hasGraph&&playable[slot].IsValid()){
    var oldClip=playable[slot].GetAnimationClip();var oldMeta=slotMeta[slot];var newMeta=AsterMotion.Meta(clipState);
    if(oldClip&&oldClip.length>0){double norm=(playable[slot].GetTime()/oldClip.length)%1.0;float op=oldMeta!=null&&oldMeta.plant>=0?oldMeta.plant:0f,np=newMeta!=null&&newMeta.plant>=0?newMeta.plant:0f;time=((norm-op+np)%1.0+1.0)%1.0*clip.length;}
   }
   current=state;CurrentClip=clipState;if(!hasGraph)return;
   slot=1-slot;
   if(playable[slot].IsValid()){mixer.DisconnectInput(slot);graph.DestroyPlayable(playable[slot]);}
   playable[slot]=AnimationClipPlayable.Create(graph,clip);
   playable[slot].SetApplyFootIK(false);
   playable[slot].SetSpeed(speed);
   playable[slot].SetTime(time);
   slotMeta[slot]=AsterMotion.Meta(clipState);slotLoop[slot]=clip.isLooping;
   fadeRate=1f/Mathf.Max(.02f,fade);
   graph.Connect(playable[slot],0,mixer,slot);blend=0;mixer.SetInputWeight(slot,0f);mixer.SetInputWeight(1-slot,1f);
  }
  // Seconds the current V2 clip still needs at its playback speed (0 when unknown or looping).
  public float RemainingV2{get{if(!hasGraph||!playable[slot].IsValid())return 0f;var c=playable[slot].GetAnimationClip();if(!c||c.isLooping)return 0f;double sp=playable[slot].GetSpeed();return sp>1e-4?(float)((c.length-playable[slot].GetTime())/sp):0f;}}
  public void PlayBossAction(string state,float duration){
   var clip=Resources.Load<AnimationClip>("Animations/LavaBoss/"+state);
   current="";PlayClip(clip,state);
   if(clip&&hasGraph&&playable[slot].IsValid())playable[slot].SetSpeed(clip.length/Mathf.Max(.1f,duration));
  }
  public void PlayAttack(int combo,bool charged,float tempo=1f,string style="slash"){
   if(v2){PlayAt(charged?"charged":"attack_"+Mathf.Clamp(combo,1,4),style,1.25f*Mathf.Max(.4f,tempo),.12f);return;}
   current="";string state=charged?"charged":"attack_"+Mathf.Clamp(combo,1,3);
   int ci=System.Array.IndexOf(Names,state);
   AnimationClip clip=ci>=0&&clips!=null&&ci<clips.Length?clips[ci]:null;
   AnimationClip styled=StyleClip(state,style,combo);
   PlayClip(styled?styled:clip,state);
   float baseSpeed=charged?2.55f:combo==2?3.15f:combo==3?2.9f:3.05f;
   if(hasGraph&&playable[slot].IsValid())playable[slot].SetSpeed(baseSpeed*Mathf.Max(.4f,tempo));
  }
  AnimationClip StyleClip(string state,string style,int combo){
   if(!state.StartsWith("attack_"))return null;
   AnimationClip[] set=style=="chop"?chopClips:style=="spear"?spearClips:style=="unarmed"?unarmedClips:null;
   if(set!=null&&combo>=1&&combo<=3&&set[combo-1])return set[combo-1];
   return null;
  }
  public float ClipLength(string state){if(v2){float l=AsterMotion.Length(state);if(l>0f)return l;}int i=System.Array.IndexOf(Names,state);if(i>=0&&clips!=null&&i<clips.Length&&clips[i]!=null)return clips[i].length;return 0f;}
  public float ClipLength(string state,string style){
   if(v2){float l=ClipLengthV2(state,style);if(l>0f)return l;}
   if(state.StartsWith("attack_")){
    int combo=state.Length>7?(state[7]-'0'):1;
    AnimationClip styled=StyleClip(state,style,combo);
    if(styled)return styled.length;
   }
   return ClipLength(state);
  }
  public void PlayWalk(float speedRatio=1f){
   // Hysteresis keeps a thumbstick near the walk/run threshold from restarting
   // clips every frame and making the character appear to twitch.
   string locomotion=speedRatio>.72f||(current=="run"&&speedRatio>.58f)?"run":"walk";Play(locomotion);
   if(hasGraph&&playable[slot].IsValid())playable[slot].SetSpeed(locomotion=="run"?Mathf.Lerp(.76f,1.02f,Mathf.InverseLerp(.68f,1f,speedRatio)):Mathf.Lerp(.62f,.9f,Mathf.InverseLerp(.08f,.68f,speedRatio)));
  }
  public void Play(string state){
   if(state=="attack")state="attack_1";
   if(current==state)return;
   if(v2){PlayV2(state);return;}
   int i=System.Array.IndexOf(Names,state);AnimationClip clip=i>=0?clips[i]:null;
   if(extraClips.TryGetValue(state,out var extra))clip=extra;
   if(lavaBoss&&!clip)clip=Resources.Load<AnimationClip>("Animations/LavaBoss/"+state);
   PlayClip(clip,state);
  }
  void PlayClip(AnimationClip clip,string state){
   bool stride=(current=="walk"||current=="run")&&(state=="walk"||state=="run");
   double phase=0;
   if(stride&&hasGraph&&playable[slot].IsValid()){var oldClip=playable[slot].GetAnimationClip();if(oldClip&&oldClip.length>0)phase=(playable[slot].GetTime()/oldClip.length)%1.0;}
   current=state;if(!hasGraph)return;
   if(!clip)clip=clips[0]?clips[0]:clips[1];if(!clip)return;
   slot=1-slot;
   if(playable[slot].IsValid()){mixer.DisconnectInput(slot);graph.DestroyPlayable(playable[slot]);}
   playable[slot]=AnimationClipPlayable.Create(graph,clip);
   playable[slot].SetApplyFootIK(false);
   if(state=="jump")playable[slot].SetSpeed(1.9f);
   if(state=="double_jump")playable[slot].SetSpeed(3.55f);
   if(state=="dodge"||state=="roll")playable[slot].SetSpeed(3.35f);
   if(state=="run_fast")playable[slot].SetSpeed(1.7f);
   if(state=="victory"||state=="gethit"||state=="dizzy")playable[slot].SetSpeed(1.15f);
   if(state=="hit"||state.StartsWith("hit_"))playable[slot].SetSpeed(clip.length/.5f);
   playable[slot].SetTime(stride?phase*clip.length:0);
   graph.Connect(playable[slot],0,mixer,slot);blend=0;mixer.SetInputWeight(slot,0f);mixer.SetInputWeight(1-slot,1f);
  }

  void Update(){
   if(hasGraph){
    float speed=RealmGame.I.Screen==GameScreen.Playing&&!Freeze?1:0;
    graph.GetRootPlayable(0).SetSpeed(speed);
    float blendRate=v2?fadeRate:current=="dodge"||current=="roll"||current=="hit"||current=="hit_2"||current=="hit_3"||current=="hit_4"||current=="hit_5"||current=="block"?16f:current=="double_jump"?15f:current.StartsWith("attack_")||current=="charged"||current=="cast"?12f:9f;
    blend=Mathf.MoveTowards(blend,1,Time.deltaTime*blendRate);
    mixer.SetInputWeight(slot,blend);mixer.SetInputWeight(1-slot,1-blend);
    if(v2&&model){
     // Body-height side-car, blended with the same weights as the poses.
     float h=0f;
     for(int i=0;i<2;i++){if(!playable[i].IsValid()||slotMeta[i]==null)continue;float w=i==slot?blend:1f-blend;if(w<=.0001f)continue;h+=w*AsterMotion.Height(slotMeta[i],(float)playable[i].GetTime(),slotLoop[i]);}
     model.localPosition=modelBase+Vector3.up*h;
    }
   }else if(fallbackBody){
    float bob=current=="walk"?Mathf.Sin(RealmGame.I.Elapsed*11)*.07f:Mathf.Sin(RealmGame.I.Elapsed*2)*.015f;
    fallbackBody.localPosition=Vector3.up*(.9f+bob);
   }
  }
  void OnDestroy(){if(hasGraph&&graph.IsValid())graph.Destroy();}
 }

 public class HeroWeapon:MonoBehaviour {
  public static HeroWeapon Instance;
  Renderer runeRenderer;Material runeMat;int lastPower=-1;
  public static void Attach(Transform hand){
   var go=new GameObject("HeroBlade");
   go.transform.SetParent(hand,false);
   Vector3 inherited=hand.lossyScale;
   go.transform.localScale=new Vector3(1f/Mathf.Max(.0001f,Mathf.Abs(inherited.x)),1f/Mathf.Max(.0001f,Mathf.Abs(inherited.y)),1f/Mathf.Max(.0001f,Mathf.Abs(inherited.z)));
   go.transform.localPosition=new Vector3(0.04f,0.06f,-0.02f);
   go.transform.localRotation=Quaternion.Euler(15f,95f,-85f);
   Instance=go.AddComponent<HeroWeapon>();
   Instance.Build();
  }
  void Build(){
   // Hilt and pommel
   Art.Shape("Grip",PrimitiveType.Cylinder,new Vector3(0,-.09f,0),new Vector3(.032f,.13f,.032f),new Color(.16f,.13f,.11f),transform);
   Art.Shape("Pommel",PrimitiveType.Sphere,new Vector3(0,-.24f,0),Vector3.one*.065f,new Color(.85f,.68f,.25f),transform);
   // Winged crossguard
   Art.Shape("Guard",PrimitiveType.Cube,new Vector3(0,.03f,0),new Vector3(.24f,.045f,.06f),new Color(.85f,.68f,.25f),transform);
   Art.Shape("GuardWingL",PrimitiveType.Cube,new Vector3(-.13f,.06f,0),new Vector3(.05f,.08f,.04f),new Color(.85f,.68f,.25f),transform);
   Art.Shape("GuardWingR",PrimitiveType.Cube,new Vector3(.13f,.06f,0),new Vector3(.05f,.08f,.04f),new Color(.85f,.68f,.25f),transform);
   // Blade steel
   Art.Shape("BladeCore",PrimitiveType.Cube,new Vector3(0,.60f,0),new Vector3(.065f,1.08f,.018f),new Color(.88f,.93f,.98f),transform);
   var tip=Art.Shape("BladeTip",PrimitiveType.Cube,new Vector3(0,1.17f,0),new Vector3(.046f,.046f,.016f),new Color(.88f,.93f,.98f),transform);
   tip.transform.localRotation=Quaternion.Euler(0,0,45f);
   // Glowing runic core channel
   var rune=Art.Shape("RuneCore",PrimitiveType.Cube,new Vector3(0,.56f,0),new Vector3(.024f,.94f,.024f),Color.white,transform);
   runeRenderer=rune.GetComponent<Renderer>();
   UpdatePower(RealmGame.I&&RealmGame.I.Player?RealmGame.I.Player.Power:0);
  }
  void Update(){
   if(RealmGame.I&&RealmGame.I.Player&&RealmGame.I.Player.Power!=lastPower)
    UpdatePower(RealmGame.I.Player.Power);
  }
  public void UpdatePower(int power){
   lastPower=power;if(!runeRenderer)return;
   Color c=power==0?new Color(1f,.45f,.08f):power==1?new Color(.15f,.88f,1f):new Color(.15f,1f,.55f);
   if(!runeMat){
    runeMat=new Material(Shader.Find("Standard"));
    runeMat.EnableKeyword("_EMISSION");
   }
   runeMat.color=c;
   runeMat.SetColor("_EmissionColor",c*2.5f);
   runeRenderer.sharedMaterial=runeMat;
  }
 }

 public class SlashArc:MonoBehaviour {
  static Material sharedMat;static readonly int ColorId=Shader.PropertyToID("_Color");
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics(){sharedMat=null;}
  float age,duration=.22f;Vector3 initialScale;MeshRenderer mr;MaterialPropertyBlock mpb;Mesh ownedMesh;
  public static void Create(Vector3 origin,Vector3 forward,int combo,bool charged,int power){
   var go=new GameObject("SlashArc");
   go.transform.position=origin+forward*.35f;

   Quaternion rot=Quaternion.LookRotation(forward);
   if(charged)rot=Quaternion.LookRotation(forward)*Quaternion.Euler(0,0,0);
   else if(combo==1)rot=Quaternion.LookRotation(forward)*Quaternion.Euler(15f,-20f,15f);
   else if(combo==2)rot=Quaternion.LookRotation(forward)*Quaternion.Euler(-25f,30f,-40f);
   else rot=Quaternion.LookRotation(forward)*Quaternion.Euler(0,0,85f);
   go.transform.rotation=rot;

   Color elem=power==0?new Color(1f,.45f,.1f):power==1?new Color(.2f,.85f,1f):new Color(.2f,1f,.55f);
   if(charged)elem=Color.Lerp(elem,Color.white,.35f);

   var mf=go.AddComponent<MeshFilter>();
   var mr=go.AddComponent<MeshRenderer>();
   var arc=go.AddComponent<SlashArc>();
   arc.duration=charged?.30f:.22f;

   int segments=charged?36:24;
   float startAngle=charged?-140f:-70f;
   float endAngle=charged?140f:70f;
   float innerRadius=charged?.6f:.4f;
   float outerRadius=charged?3.4f:2.4f;

   Mesh mesh=new Mesh();
   Vector3[] verts=new Vector3[(segments+1)*2];
   int[] tris=new int[segments*6];
   Color[] colors=new Color[verts.Length];
   Vector2[] uvs=new Vector2[verts.Length];

   for(int i=0;i<=segments;i++){
    float t=(float)i/segments;
    float deg=Mathf.Lerp(startAngle,endAngle,t);
    float rad=deg*Mathf.Deg2Rad;
    Vector3 dir=new Vector3(Mathf.Sin(rad),0,Mathf.Cos(rad));
    verts[i*2]=dir*innerRadius;
    verts[i*2+1]=dir*outerRadius;
    float a=Mathf.Sin(t*Mathf.PI);
    colors[i*2]=new Color(elem.r*.7f,elem.g*.7f,elem.b*.7f,a*.25f);
    colors[i*2+1]=new Color(elem.r*1.5f,elem.g*1.5f,elem.b*1.5f,a);
    uvs[i*2]=new Vector2(t,0);
    uvs[i*2+1]=new Vector2(t,1);
    if(i<segments){
     int v=i*2,tri=i*6;
     tris[tri]=v;tris[tri+1]=v+1;tris[tri+2]=v+2;
     tris[tri+3]=v+2;tris[tri+4]=v+1;tris[tri+5]=v+3;
    }
   }
   mesh.vertices=verts;mesh.triangles=tris;mesh.colors=colors;mesh.uv=uvs;
   mesh.RecalculateNormals();
   mf.sharedMesh=mesh;
   arc.ownedMesh=mesh;

   if(!sharedMat)sharedMat=new Material(Shader.Find("Sprites/Default")){name="SlashArc shared"};
   mr.sharedMaterial=sharedMat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
   arc.mr=mr;arc.mpb=new MaterialPropertyBlock();
   go.transform.localScale=Vector3.one*.85f;
   arc.initialScale=Vector3.one*.85f;
  }

  void Update(){
   if(RealmGame.I.Screen!=GameScreen.Playing)return;
   age+=Time.deltaTime;
   float p=age/duration;
   transform.localScale=initialScale*(1f+p*.45f);
   if(mr&&mpb!=null){
    mpb.SetColor(ColorId,new Color(1f,1f,1f,Mathf.Clamp01(1f-p*1.2f)));
    mr.SetPropertyBlock(mpb);
   }
   if(age>=duration)Destroy(gameObject);
  }
  void OnDestroy(){if(ownedMesh)Destroy(ownedMesh);}
 }

 public class HitSpark:MonoBehaviour {
  static Mesh sparkMesh;static Material sparkMat;static readonly int ColorId=Shader.PropertyToID("_Color");
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics(){sparkMat=null;}
  static Mesh CubeMesh(){
   if(sparkMesh)return sparkMesh;
   sparkMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
   if(!sparkMesh){var p=GameObject.CreatePrimitive(PrimitiveType.Cube);sparkMesh=p.GetComponent<MeshFilter>().sharedMesh;Destroy(p);}
   return sparkMesh;
  }
  Vector3 velocity;float age,duration=.2f;
  public static void Burst(Vector3 pos,Vector3 dir,Color color,int count=8){
   if(!sparkMat)sparkMat=new Material(Shader.Find("Sprites/Default")){name="HitSpark shared"};
   Color c=Color.Lerp(color,Color.white,.45f);
   var mpb=new MaterialPropertyBlock();mpb.SetColor(ColorId,c);
   var mesh=CubeMesh();
   for(int i=0;i<count;i++){
    var go=new GameObject("Hit spark");
    go.transform.position=pos;
    go.transform.localScale=new Vector3(.04f,.04f,.18f);
    Vector3 spread=dir+Random.insideUnitSphere*.85f;
    if(spread.sqrMagnitude<.0001f)spread=Vector3.forward;
    go.transform.rotation=Quaternion.LookRotation(spread);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=sparkMat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
    r.SetPropertyBlock(mpb);
    var spark=go.AddComponent<HitSpark>();
    spark.velocity=spread.normalized*Random.Range(5f,11f);
    spark.duration=Random.Range(.14f,.25f);
   }
  }
  void Update(){
   age+=Time.deltaTime;
   transform.position+=velocity*Time.deltaTime;
   transform.localScale*=(1f-Time.deltaTime*3.2f);
   if(age>=duration)Destroy(gameObject);
  }
 }

  public class FollowCamera:MonoBehaviour {
   readonly RaycastHit[] obstructionHits=new RaycastHit[32];
   public Transform Target;public float Yaw,Pitch=14f,PitchInput,Shake,ZoomBias;Vector3 currentFocus;Vector3 velocity;Vector3 kick;float groundY;float currentDist=8.3f;float distVelocity;bool initialized;float currentFov=58f,fovVelocity;float pitchIdleTime;Transform cineFocus;float cineUntil,cineDuration;
   // Combat framing (ported from the open world's OpenWorldCamera adaptive framing): with awake foes near Aster the
   // camera eases back a little and slides its focus part of the way toward them, so the fight stays on screen.
   // Sampled 4x a second; guardians frame wider. CombatFraming=false restores the plain follow.
   public static bool CombatFraming=true;
   Vector3 combatShift,combatShiftTarget;float combatPull,combatPullTarget,nextCombatSample;Hero hero;
   public void ResetBehindPlayer(){if(Target){Yaw=Target.eulerAngles.y;Pitch=14f;pitchIdleTime=0f;}}
   public void PlayCinematic(Transform focus,float duration){if(RealmGame.Testing||!focus||duration<=0f)return;cineFocus=focus;cineDuration=duration;cineUntil=Time.unscaledTime+duration;}
   void SampleCombat(){
    if(Time.unscaledTime<nextCombatSample)return;nextCombatSample=Time.unscaledTime+.25f;
    combatShiftTarget=Vector3.zero;combatPullTarget=0f;
    var g=RealmGame.I;if(!CombatFraming||!g||g.Screen!=GameScreen.Playing||!Target)return;
    if(SoftLock.HardLocked&&SoftLock.Target&&SoftLock.Target.Health>0){
     Vector3 toLock=SoftLock.Target.transform.position-Target.position;toLock.y=0f;
     combatShiftTarget=Vector3.ClampMagnitude(toLock*.45f,2.8f);
     combatPullTarget=SoftLock.Target.Boss?2.4f:1.6f;
     return;
    }
    Vector3 p=Target.position,sum=Vector3.zero;int n=0;bool boss=false;
    foreach(var e in g.Enemies){
     if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;
     Vector3 d=e.transform.position-p;float range=e.Boss?16f:9f;
     if(d.y*d.y>9f||d.x*d.x+d.z*d.z>range*range)continue;
     sum+=e.transform.position;n++;boss|=e.Boss;
    }
    if(n==0)return;
    Vector3 shift=(sum/n-p)*.28f;shift.y=0f;
    combatShiftTarget=Vector3.ClampMagnitude(shift,boss?2.2f:1.4f);
    combatPullTarget=boss?2f:Mathf.Min(1.6f,.7f+.3f*n);
   }
   public void Snap(){combatShift=combatShiftTarget=Vector3.zero;combatPull=combatPullTarget=0f;initialized=false;velocity=Vector3.zero;currentDist=8.3f;ZoomBias=0f;currentFov=RealmGame.I!=null?Mathf.Clamp(RealmGame.I.Save.cameraFov,50f,75f):58f;kick=Vector3.zero;Pitch=14f;PitchInput=0f;pitchIdleTime=0f;cineUntil=0f;cineFocus=null;}
   public void Kick(Vector3 dir,float amount){if(RealmGame.I&&!RealmGame.I.Save.shake)return;if(dir.sqrMagnitude>.001f)kick+=dir.normalized*amount;}
   void LateUpdate(){
    if(!Target)return;ZoomBias=Mathf.MoveTowards(ZoomBias,0f,Time.deltaTime*1.4f);kick=Vector3.MoveTowards(kick,Vector3.zero,Time.deltaTime*1.6f);Vector3 targetFocus=Target.position+Vector3.up*1.35f;
   if(!hero||hero.transform!=Target)hero=Target.GetComponent<Hero>();
   if(Mathf.Abs(PitchInput)>.005f){Pitch=Mathf.Clamp(Pitch+PitchInput,-8f,42f);pitchIdleTime=0f;PitchInput=0f;}
   else{pitchIdleTime+=Time.deltaTime;if(!SoftLock.HardLocked&&pitchIdleTime>1.5f&&hero&&hero.HorizontalSpeed>1.2f)Pitch=Mathf.MoveTowards(Pitch,14f,Time.deltaTime*6f);}
   if(SoftLock.HardLocked&&SoftLock.Target&&SoftLock.Target.Health>0&&Time.unscaledTime>=cineUntil){
    Vector3 toL=SoftLock.Target.transform.position-Target.position;toL.y=0;
    if(toL.sqrMagnitude>.2f){float wantYaw=Mathf.Atan2(toL.x,toL.z)*Mathf.Rad2Deg;Yaw=Mathf.LerpAngle(Yaw,wantYaw,1f-Mathf.Exp(-Time.deltaTime*5.5f));}
   }
   SampleCombat();
   combatShift=Vector3.Lerp(combatShift,combatShiftTarget,1-Mathf.Exp(-Time.deltaTime*2.5f));combatPull=Mathf.Lerp(combatPull,combatPullTarget,1-Mathf.Exp(-Time.deltaTime*2f));
   if(!initialized){currentFocus=targetFocus;groundY=Target.position.y;initialized=true;}
   else{if(hero&&hero.Grounded)groundY=Mathf.Lerp(groundY,Target.position.y,Time.deltaTime*14f);targetFocus.y=groundY+1.35f+Mathf.Clamp(Target.position.y-groundY,0,1.5f)*.18f;currentFocus=Vector3.Lerp(currentFocus,targetFocus+combatShift,1-Mathf.Exp(-Time.deltaTime*10));}
   Vector3 lookTarget=currentFocus+Vector3.up*0.2f;
   float effectiveYaw=Yaw,effectivePitch=Pitch;
   if(Time.unscaledTime<cineUntil&&cineFocus){
    float k=1f-(cineUntil-Time.unscaledTime)/Mathf.Max(.01f,cineDuration);
    float blend=Mathf.Sin(k*Mathf.PI);
    lookTarget=Vector3.Lerp(lookTarget,cineFocus.position+Vector3.up*1.8f,blend);
    effectiveYaw=Yaw+blend*24f;
    effectivePitch=Mathf.Lerp(Pitch,18f,blend);
   }
   Vector3 dir=Quaternion.Euler(effectivePitch,effectiveYaw,0)*new Vector3(0,0.25f,-1f).normalized;float targetDist=8.0f+combatPull;
   int mask=~(1<<2);
   int count=Physics.SphereCastNonAlloc(lookTarget,.28f,dir,obstructionHits,targetDist,mask,QueryTriggerInteraction.Ignore);
   for(int i=0;i<count;i++){
    var hit=obstructionHits[i];var c=hit.collider;
    if(!c||c.transform.IsChildOf(Target)||c.GetComponentInParent<Enemy>()||c.GetComponentInParent<PushableBlock>())continue;
    targetDist=Mathf.Min(targetDist,Mathf.Max(2f,hit.distance-.25f));
   }
   currentDist=Mathf.SmoothDamp(currentDist,targetDist+ZoomBias,ref distVelocity,0.12f);Vector3 desired=lookTarget+dir*currentDist;
   bool shakeEnabled=!RealmGame.I||RealmGame.I.Save.shake;
   transform.position=Vector3.SmoothDamp(transform.position,desired,ref velocity,0.08f)+(shakeEnabled?kick:Vector3.zero);transform.LookAt(lookTarget);
   if(Shake>0){Shake-=Time.deltaTime;if(RealmGame.I==null||RealmGame.I.Save.shake)transform.position+=Random.insideUnitSphere*0.06f;}
   float targetFov=RealmGame.I!=null?Mathf.Clamp(RealmGame.I.Save.cameraFov,50f,75f):58f;var motion=hero;
   if(motion){if(motion.Pulling)targetFov+=10f;else if(motion.Dashing)targetFov+=7.5f;else if(motion.Attacking)targetFov+=2.5f;}
   currentFov=Mathf.SmoothDamp(currentFov,targetFov,ref fovVelocity,.14f);
   var cam=GetComponent<Camera>();if(cam)cam.fieldOfView=currentFov;
  }
 }

 public class Pulse:MonoBehaviour {
  static Mesh ringMesh;static Material ringMat;static readonly int ColorId=Shader.PropertyToID("_Color"),TintId=Shader.PropertyToID("_TintColor");
  static Mesh RingMesh(){
   if(ringMesh)return ringMesh;
   const int seg=24;const float inner=.78f,outer=1f;
   var v=new Vector3[(seg+1)*2];var uv=new Vector2[v.Length];var t=new int[seg*6];
   for(int i=0;i<=seg;i++){
    float a=i*(Mathf.PI*2f/seg);float c=Mathf.Cos(a),s=Mathf.Sin(a);
    v[i*2]=new Vector3(c*inner,0f,s*inner);v[i*2+1]=new Vector3(c*outer,0f,s*outer);
    uv[i*2]=new Vector2(i/(float)seg,0f);uv[i*2+1]=new Vector2(i/(float)seg,1f);
    if(i<seg){int b=i*2,o=i*6;t[o]=b;t[o+1]=b+1;t[o+2]=b+2;t[o+3]=b+2;t[o+4]=b+1;t[o+5]=b+3;}
   }
   ringMesh=new Mesh{name="Pulse ring mesh",vertices=v,uv=uv,triangles=t};ringMesh.RecalculateBounds();return ringMesh;
  }
  float age,duration,radius;Color color;MeshRenderer mr;MaterialPropertyBlock mpb;
  public static void Create(Vector3 at,float radius,Color color,float duration){
   var g=RealmGame.I;Transform host=g&&g.SceneRoot?g.SceneRoot:null;
   var root=new GameObject("Pulse ring");if(host)root.transform.SetParent(host,false);root.transform.position=at;
   root.AddComponent<MeshFilter>().sharedMesh=RingMesh();
   var r=root.AddComponent<MeshRenderer>();if(!ringMat)ringMat=VfxAdditive.Material(Texture2D.whiteTexture);
   r.sharedMaterial=ringMat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
   var p=root.AddComponent<Pulse>();p.duration=Mathf.Max(.05f,duration);p.radius=radius;p.color=color;p.mr=r;p.mpb=new MaterialPropertyBlock();
   p.Apply(0f);
  }
  void Apply(float k){
   float a=Mathf.Clamp01(1f-k)*.85f;
   Color c=new Color(color.r*a,color.g*a,color.b*a,a);
   mpb.SetColor(ColorId,c);mpb.SetColor(TintId,c);mr.SetPropertyBlock(mpb);
   transform.localScale=Vector3.one*Mathf.Lerp(.15f,radius*2f,k);
  }
  void Update(){
   if(RealmGame.I&&RealmGame.I.Screen!=GameScreen.Playing)return;
   age+=Time.deltaTime;
   float k=Mathf.Clamp01(age/duration);
   Apply(k);
   if(age>=duration)Destroy(gameObject);
  }
 }
}
