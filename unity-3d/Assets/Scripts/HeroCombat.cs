using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Combat V2 (Round 12, ported from the open world's OpenWorldHero moveset and rebuilt for the platformer):
 //  - Four-hit chains per weapon style on the V2 motion set. Each swing starts past the take's idle lead-in and
 //    its damage lands on the baked impact frame (AsterMotion strikes), not on the button press.
 //  - Charged attacks by style: sword = heavy arc + a travelling crescent wave, axe/hammer = a two-turn spinning
 //    whirlwind (several hits), spear = a lunging thrust that skewers a line, fists = a karate blow with a shockwave.
 //    Special-hold weapons (staffs, epics, slash volleys) keep their own release exactly as before.
 //  - Lunge: the swing closes toward the soft-lock target over the wind-up (never off an island edge).
 //  - Poise: every hit wears a foe's poise; at zero it is BROKEN (dizzy). ATTACK beside a broken foe = EXECUTION.
 //  - REALM BURST: hits, kills and perfect defence fill a gauge; POWER at 100% unleashes the element ultimate.
 //  - Heavy blows launch light foes into the air; a perfect dodge bends time.
 // Switch: Hero.CombatV2 (default ON; also needs the V2 motion set). OFF = the original combat, unchanged.
 public partial class Hero {
  public static bool CombatV2=true;
  public static int Executions{get;private set;}
  public static int BurstsCast{get;private set;}
  public static int ChargedSpins{get;private set;}
  public static int Lunges{get;private set;}
  public static int WitchTimes{get;private set;}
  public static int LastStrikeHits{get;private set;}
  bool UsingCombatV2=>CombatV2&&Visual&&Visual.MotionV2Active;
  public bool CombatV2Active=>UsingCombatV2;

  struct ChainHit{
   public string state;public float start,speed,damage,reach,lunge;public bool heavy;
   public ChainHit(string s,float st,float sp,float d,float r,float l,bool h=false){state=s;start=st;speed=sp;damage=d;reach=r;lunge=l;heavy=h;}
  }
  // start skips the take's lead-in (seconds at rate 1); damage is relative to the 1.5 x weapon base swing.
  static readonly Dictionary<string,ChainHit[]> Chains=new Dictionary<string,ChainHit[]>{
   {"slash",new[]{new ChainHit("attack_1",.26f,1.3f,1f,1f,.7f),new ChainHit("attack_2",.5f,1.35f,1.05f,1f,.7f),new ChainHit("attack_3",.36f,1.35f,1.15f,1.05f,.8f),new ChainHit("attack_4",.48f,1.25f,1.75f,1.2f,1.1f,true)}},
   {"chop",new[]{new ChainHit("attack_1",.16f,1.15f,1f,1f,.5f),new ChainHit("attack_2",.14f,1.15f,1.1f,1.05f,.6f),new ChainHit("attack_3",.14f,1.12f,1.2f,1.1f,.6f),new ChainHit("attack_4",.18f,1.05f,1.85f,1.3f,.9f,true)}},
   {"spear",new[]{new ChainHit("attack_1",.12f,1.2f,1f,1.05f,.8f),new ChainHit("attack_2",.1f,1.15f,1.05f,1.1f,.6f),new ChainHit("attack_3",.12f,1.15f,1.15f,1.1f,.7f),new ChainHit("attack_4",.06f,1f,1.7f,1.25f,1.6f,true)}},
   {"unarmed",new[]{new ChainHit("attack_1",.1f,1.25f,1f,.9f,.5f),new ChainHit("attack_2",.1f,1.25f,1.05f,.9f,.5f),new ChainHit("attack_3",.1f,1.2f,1.15f,.95f,.6f),new ChainHit("attack_4",.1f,1.1f,1.7f,1.1f,.9f,true)}}
  };
  static ChainHit ChargedHit(string style){
   switch(style){
    case "chop":return new ChainHit("charged",0f,1.15f,.7f,1.25f,.4f,true);     // per spin hit (x6)
    case "spear":return new ChainHit("charged",.05f,.95f,2.4f,1.45f,4.2f,true);
    case "unarmed":return new ChainHit("charged",.05f,1.1f,2.4f,1.2f,1.6f,true);
    default:return new ChainHit("charged",.25f,1.25f,2.35f,1.3f,.8f,true);
   }
  }

  // ---- strike scheduling (run time = RealmGame.Elapsed: pauses with the game, slows with hit-stop) ----
  int strikeVersion,pendingStrikes;
  public int PendingStrikes=>pendingStrikes;
  void Schedule(float delay,System.Action act){StartCoroutine(StrikeAfter(RealmGame.I.Elapsed+Mathf.Max(0f,delay),strikeVersion,act));}
  System.Collections.IEnumerator StrikeAfter(float at,int version,System.Action act){
   pendingStrikes++;
   try{
    var g=RealmGame.I;
    while(g&&g.Elapsed<at&&version==strikeVersion)yield return null;
    if(g&&version==strikeVersion&&Health>0&&g.Player==this)act?.Invoke();
   }finally{pendingStrikes--;}
  }
  void CancelPendingStrikes(){strikeVersion++;}

  // ---- lunge (read by FixedUpdate; never carries Aster past the deck edge) ----
  float lungeUntil,moveDampUntil;Vector3 lungeVelocity;
  void BeginLunge(float distance,float time){
   Vector3 dir=transform.forward;dir.y=0;if(dir.sqrMagnitude<.01f)return;dir.Normalize();
   distance=Mathf.Max(0f,distance);
   if(distance>.05f){
    // Walk the path: stop at the last sample that still has a deck underneath.
    float safe=0f;
    for(float d=.5f;d<=distance+.01f;d+=.5f){
     Vector3 p=transform.position+dir*Mathf.Min(d,distance)+Vector3.up*1.1f;
     if(!Physics.Raycast(p,Vector3.down,out var hit,3.2f,~0,QueryTriggerInteraction.Ignore)||hit.normal.y<.5f||hit.collider.GetComponentInParent<Enemy>())break;
     safe=Mathf.Min(d,distance);
    }
    distance=safe;
   }
   if(distance<.05f){lungeUntil=0f;return;}
   time=Mathf.Max(.06f,time);
   lungeVelocity=dir*Mathf.Min(14f,distance/time);lungeUntil=RealmGame.I.Elapsed+time;Lunges++;
  }

  Enemy AttackTarget(float range){
   Enemy best=SoftLock.Assist(this);
   if(best&&best.Health>0)return best;
   var g=RealmGame.I;float bestScore=float.MaxValue;best=null;
   bool all=g.MoveInput.sqrMagnitude<.04f; // stick released: look all around (open-world follow-aim)
   foreach(var e in g.Enemies){
    if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;
    Vector3 to=e.transform.position-transform.position;if(Mathf.Abs(to.y)>2.4f)continue;to.y=0;
    float d=to.magnitude;if(d>range||d<.01f)continue;
    float facing=Vector3.Dot(transform.forward,to/d);if(!all&&facing<.25f)continue;
    float score=d*(1.6f-facing);if(score<bestScore){bestScore=score;best=e;}
   }
   return best;
  }

  void AttackV2(bool charged){
   var g=RealmGame.I;var weapon=g.CurrentWeapon;float now=g.Elapsed;
   string style=WeaponCatalog.AttackStyle(weapon);if(!Chains.ContainsKey(style))style="slash";
   int affinity=WeaponCatalog.Affinity(weapon);
   var skin=SkinCatalog.Get(g.Save.equippedSkin);
   bool heavyArch=(style=="chop"&&weapon.Damage>=1.4f)||skin.InnateHyperArmor;
   bool pole=style=="spear";
   bool flurry=style=="unarmed"||weapon.Id==WeaponId.RiftDagger;
   bool isDashStrike=now<dashUntil;dashUntil=0;
   if(!charged&&Grounded&&TryExecution(weapon,style,skin))return;
   combo=now<comboUntil?(combo%4)+1:1;
   bool last=!charged&&combo==4;
   ChainHit hit=charged?ChargedHit(style):Chains[style][Mathf.Clamp(combo,1,4)-1];
   string state=charged?"charged":hit.state;attackState=state;
   float tempo=Mathf.Clamp(weapon.Tempo,.75f,1.35f);
   float sp=hit.speed*Mathf.Lerp(1f,tempo,.5f)*(flurry?1.12f:1f);
   float strike=Visual.FirstStrikeV2(state,style,hit.start);
   float start=Mathf.Min(hit.start,Mathf.Max(0f,strike-.12f));
   float clipLen=Mathf.Max(strike+.2f,Visual.ClipLengthV2(state,style));
   float strikeIn=(strike-start)/sp;
   bool heavyHit=hit.heavy||charged;
   CancelPendingStrikes();
   Visual.PlayAt(state,style,sp,start,.08f);
   float actionLen=Mathf.Min((clipLen-start)/sp,strikeIn+(style=="chop"||heavyHit?.62f:.46f));
   bool spin=charged&&style=="chop";
   List<float> spinHits=null;
   if(spin){
    spinHits=new List<float>();var strikes=Visual.StrikesV2("charged",style);float loop=clipLen/sp;
    for(int turn=0;turn<2;turn++)foreach(var s in strikes)spinHits.Add(turn*loop+s/sp);
    if(spinHits.Count==0)spinHits.Add(.35f);
    actionLen=2f*loop;strikeIn=spinHits[0];ChargedSpins++;
   }
   attackAnimUntil=now+actionLen;
   attackMoveFreeAt=charged?now+actionLen:now+strikeIn+.14f;
   attackReady=charged?now+actionLen*(spin?.85f:1f):now+strikeIn+.1f;
   comboUntil=charged?0f:now+strikeIn+(last?.45f:.9f);
   hyperArmorUntil=heavyArch||heavyHit?now+(spin?actionLen:strikeIn+.12f):0f;
   moveDampUntil=spin?0f:now+strikeIn;
   // Turn to the target and close in over the wind-up.
   var target=AttackTarget(5.5f);float targetDist=-1f;
   if(target){Vector3 aim=target.transform.position-transform.position;aim.y=0;if(aim.sqrMagnitude>.01f){transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(aim.normalized),.85f);targetDist=Mathf.Max(0f,aim.magnitude-target.Radius);}}
   float lunge=targetDist>=0f?Mathf.Clamp(targetDist-(weapon.Reach*.6f+.45f),0f,hit.lunge*1.6f):hit.lunge*.55f;
   if(isDashStrike)lunge=Mathf.Max(lunge,2.2f);
   if(charged&&style=="spear")lunge=hit.lunge; // the charged thrust always drives through
   if(!Grounded)lunge*=.5f;
   velocity*=.3f;
   if(!spin)BeginLunge(lunge,strikeIn*.9f);
   // Damage (same multiplier stack as the original swing).
   float damage=1.5f*hit.damage*weapon.Damage;
   float reach=2.7f*weapon.Reach*hit.reach;
   bool buildRiposte=g.Elapsed<counterUntil;
   if(combo==3&&!charged&&BuildProgression.Perk(g.Save,0,2,weapon))Energy=Mathf.Min(100,Energy+8);
   if(isDashStrike){damage*=1.35f;reach*=1.2f;}
   damage*=1f+g.Save.arsenalRank*.08f;
   damage*=skin.DamageMult;
   if(last)damage*=skin.FinisherDamageMult;
   bool riposte=false;
   if(g.Elapsed<counterUntil){damage*=2.2f+g.Save.tempoRank*.25f;counterUntil=0;riposte=true;}
   damage*=BuildProgression.DamageMultiplier(g.Save,weapon,buildRiposte,combo,false,false);
   int sound=(Mathf.Min(combo,3)-1)%3+1;
   Schedule(Mathf.Max(0f,strikeIn-.08f),()=>g.Sound("attack_"+(charged?"charged":style)+"_"+sound));
   if(isDashStrike){Vfx.Play("ga_vfx_Hyperdrive_01",transform.position+Vector3.up*.9f,Quaternion.LookRotation(transform.forward),.8f);DamageTip.Show(transform.position+Vector3.up*1.6f,"DASH STRIKE!",new Color(1f,.95f,.4f));}
   // Special-hold weapons release their own magic (unchanged mechanics, new motion).
   int staffElement=WeaponCatalog.ChargedShot(weapon.Id);
   if(charged&&(staffElement>=0||WeaponCatalog.ChargedSlash(weapon.Id)||WeaponCatalog.HasSpecialHold(weapon.Id))){
    CancelPendingStrikes();lungeUntil=0f;
    pendingCharge=true;int version=++chargeReleaseVersion;
    float duration=Mathf.Max(.35f,strikeIn/.85f);
    attackReady=now+duration;attackAnimUntil=Mathf.Max(attackAnimUntil,attackReady);
    StartCoroutine(ReleaseChargedShot(weapon.Id,damage+g.Save.powerRank*.18f,now+duration*.85f,version,GetComponentInChildren<EquippedWeapon>()));
    return;
   }
   int power=Power;
   if(spin){
    for(int i=0;i<spinHits.Count;i++){
     bool final=i==spinHits.Count-1;float share=final?1.6f:1f;
     Schedule(spinHits[i],()=>{
      SwingFx.Spin(this,power,reach,final);
      StrikeEnemies(damage*share,reach,heavyArch,false,false,affinity,weapon,true,final,style,-1.01f);
      if(final){g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.3f);SwingFx.GroundSlam(transform.position+transform.forward*.4f,power,1.1f);}
     });
    }
    return;
   }
   int step=combo;
   Schedule(strikeIn,()=>{
    SwingFx.Swing(this,style,step,charged,last,power,reach,riposte);
    if(charged&&weapon.Id==WeaponId.MoonChakram)ChakramProjectile.Throw(transform.position+Vector3.up*1f,transform.forward,damage,power);
    int hits=StrikeEnemies(damage,reach,heavyArch,pole,flurry,affinity,weapon,charged,heavyHit,style,charged&&style=="spear"?.3f:-.2f);
    if(charged&&style=="slash")CrescentWave.Fire(transform.position+Vector3.up*.95f+transform.forward*.8f,transform.forward,damage*.65f,power,weapon,transform.position,reach);
    if(heavyHit&&(style=="chop"||style=="unarmed"))SwingFx.GroundSlam(transform.position+transform.forward*Mathf.Clamp(reach*.5f,1f,2.2f),power,charged?1.2f:.85f);
    if(riposte){g.HitStop(.16f,.05f);g.CameraRig.Shake=.35f;g.CameraRig.Kick(transform.forward,.5f);g.Sound("impact");DamageTip.Show(transform.position+Vector3.up*2.2f,"CRITICAL RIPOSTE!",new Color(1f,.92f,.25f));}
    if(last&&hits>0){g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.22f);DamageTip.Show(transform.position+Vector3.up*1.9f,"FINISHER!",new Color(1f,.85f,.2f));}
   });
  }

  // Melee resolution shared by every V2 swing. arcDot -1.01 = all around (spin).
  int StrikeEnemies(float damage,float reach,bool guardBreak,bool pole,bool flurry,int affinity,WeaponDefinition weapon,bool charged,bool heavyHit,string style,float arcDot){
   var g=RealmGame.I;int hits=0;
   foreach(var e in g.Enemies.ToArray()){
    if(!e||e.Health<=0)continue;
    Vector3 delta=e.transform.position-transform.position;if(Mathf.Abs(delta.y)>2.6f&&!e.Boss)continue;delta.y=0;
    float dist=delta.magnitude;Vector3 dirTo=dist>.01f?delta/dist:transform.forward;
    if(dist>=reach+e.Radius||Vector3.Dot(transform.forward,dirTo)<=arcDot)continue;
    float dmg=damage+g.Save.powerRank*.18f;
    if(affinity>=0&&affinity==e.WeakElement)dmg*=1.15f;
    if(pole)dmg*=dist>reach*.62f?1.3f:.85f;
    if(flurry&&Vector3.Dot(e.transform.forward,transform.forward)>.45f){dmg*=1.6f;DamageTip.Show(e.transform.position+Vector3.up*(e.Boss?2.4f:1.6f),"BACKSTAB!",new Color(.6f,1f,.55f));}
    dmg*=BuildProgression.DamageMultiplier(g.Save,weapon,false,0,dist>reach*.62f,Power==e.WeakElement);
    float prior=e.Health;
    e.Hit(dmg,Power,false,dirTo,guardBreak);
    if(e.Health>=prior)continue;
    hits++;
    float dealt=prior-e.Health;
    SwingFx.ImpactFlash(e.transform.position+Vector3.up*(e.Boss?1.6f:1f)-dirTo*e.Radius*.6f,Power,heavyHit);
    e.PoiseHit(dmg*(heavyHit?2f:1f)*(style=="chop"?1.3f:1f)*(guardBreak?1.25f:1f));
    AddBurst(Mathf.Min(9f,dealt*3.2f));
    if(charged&&e.Health>0){if(BuildProgression.Has(g.Save,1))e.IgniteRelic();if(BuildProgression.Perk(g.Save,1,1,weapon)&&!e.Boss)e.Stun(.45f);}
    if(heavyHit&&e.Health>0&&!e.Boss){if(style=="chop"||style=="unarmed")e.Launch(dirTo,charged?8.5f:7.2f,1.3f);else e.PushBack(dirTo,charged?3.2f:2.4f,.25f);}
   }
   for(int i=BreakableCrate.All.Count-1;i>=0;i--){
    var c=BreakableCrate.All[i];if(!c)continue;
    Vector3 d=c.transform.position-transform.position;d.y=0;
    if(d.magnitude<reach+.6f&&(arcDot<-1f||Vector3.Dot(transform.forward,d.normalized)>-.2f))c.Break();
   }
   if(arcDot>-1f||heavyHit)RealmPuzzles.OnMeleeStrike(transform.position,transform.forward,reach,Power,arcDot); // a spin touches puzzle pieces once, on its last turn
   LastStrikeHits=hits;
   return hits;
  }

  // ---- EXECUTION: ATTACK beside a foe whose poise is broken ----
  bool TryExecution(WeaponDefinition weapon,string style,SkinDefinition skin){
   if(!Enemy.PoiseSystem)return false;
   var g=RealmGame.I;Enemy best=null;float bestD=4.2f*4.2f;
   foreach(var e in g.Enemies){
    if(!e||e.Health<=0||!e.Broken)continue;
    Vector3 d=e.transform.position-transform.position;if(Mathf.Abs(d.y)>2.2f)continue;d.y=0;
    float d2=d.sqrMagnitude;if(d2<bestD){bestD=d2;best=e;}
   }
   if(!best)return false;
   Executions++;
   float now=g.Elapsed;var foe=best;
   Vector3 to=foe.transform.position-transform.position;to.y=0;
   if(to.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(to.normalized);
   CancelPendingStrikes();
   float strike=Visual.FirstStrikeV2("attack_4",style,.1f);float start=Mathf.Min(.1f,Mathf.Max(0f,strike-.12f));const float sp=1.1f;
   float strikeIn=(strike-start)/sp;
   attackState="attack_4";Visual.PlayAt("attack_4",style,sp,start,.06f);
   specialAnimUntil=now+strikeIn+.5f;attackAnimUntil=specialAnimUntil;attackReady=now+strikeIn+.45f;comboUntil=0f;combo=0;
   hyperArmorUntil=now+strikeIn+.3f;immuneUntil=Mathf.Max(immuneUntil,now+strikeIn+.2f);moveDampUntil=now+strikeIn;
   BeginLunge(Mathf.Clamp(Mathf.Sqrt(bestD)-(weapon.Reach*.6f+.5f),0f,3.5f),strikeIn*.9f);
   g.CameraRig.ZoomBias=Mathf.Min(g.CameraRig.ZoomBias,-1.8f);
   if(!RealmGame.Testing)g.SlowMo(.3f,.35f);
   g.Sound("parry_clang");
   ScreenFx.Flash(new Color(1f,.82f,.35f),.18f,.25f);
   int power=Power;
   Schedule(strikeIn,()=>{
    if(!foe||foe.Health<=0)return;
    Vector3 dir=foe.transform.position-transform.position;dir.y=0;dir=dir.sqrMagnitude>.01f?dir.normalized:transform.forward;
    float dmg=1.5f*weapon.Damage*(foe.Boss?2.2f:4f)*(1f+g.Save.arsenalRank*.08f)*skin.DamageMult;
    foe.ConsumeBreak();
    foe.Hit(dmg,power,false,dir,true);
    SwingFx.Execution(foe.transform.position,dir,power,foe.Boss);
    DamageTip.Show(foe.transform.position+Vector3.up*(foe.Boss?3.2f:2.3f),"EXECUTION!",new Color(1f,.8f,.25f));
    g.HitStopFeel(.13f,.05f);g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.45f);g.CameraRig.Kick(dir,.6f);g.Haptic();
    if(foe.Health>0&&!foe.Boss)foe.Launch(dir,9f,2.4f);
    AddBurst(25f);
   });
   return true;
  }

  // ---- REALM BURST ----
  public float BurstGauge{get;private set;}
  public bool BurstReady=>BurstGauge>=100f;
  public void AddBurst(float amount){
   if(!UsingCombatV2||amount<=0f||Health<=0)return;
   bool was=BurstReady;BurstGauge=Mathf.Min(100f,BurstGauge+amount);
   if(!was&&BurstReady){
    var g=RealmGame.I;g.Sound("upgrade");
    DamageTip.Show(transform.position+Vector3.up*2.3f,"BURST READY",new Color(1f,.85f,.35f));
    Pulse.Create(transform.position+Vector3.up*.1f,2.6f,RealmGame.ElementColors[Mathf.Clamp(Power,0,2)],.6f);
    if(!RealmGame.Testing)g.TriggerTip(256,Application.isMobilePlatform?"REALM BURST is ready! Tap POWER to unleash your element.":"REALM BURST is ready! Press K to unleash your element.",6f);
   }
  }
  public void DebugFillBurst(){BurstGauge=100f;}
  void RealmBurst(){
   var g=RealmGame.I;float now=g.Elapsed;
   BurstGauge=0f;BurstsCast++;
   CancelPendingStrikes();charging=false;spellCharging=false;plunging=false;lungeUntil=0f;
   immuneUntil=Mathf.Max(immuneUntil,now+2.2f);hyperArmorUntil=now+2.2f;
   float strike=Visual.MotionV2Active?Mathf.Max(.3f,Visual.FirstStrikeV2("burst","slash",0f)):.45f;
   const float sp=.9f;float strikeIn=strike/sp;
   if(Visual.MotionV2Active)Visual.PlayAt("burst","slash",sp,0f,.08f);else Visual.Restart("charged");
   attackState="attack_burst";
   specialAnimUntil=now+strikeIn+.55f;attackAnimUntil=specialAnimUntil;attackReady=specialAnimUntil;moveDampUntil=now+strikeIn;velocity=Vector3.zero;
   int power=Power;
   g.Sound(power==0?"ember_cast":power==1?"frost_cast":"gale_cast");g.Sound("upgrade");
   g.CameraRig.ZoomBias=Mathf.Min(g.CameraRig.ZoomBias,-1.4f);
   SwingFx.BurstCharge(this,power,strikeIn);
   ScreenFx.Title("REALM BURST",RealmGame.ElementColors[Mathf.Clamp(power,0,2)],1.6f);
   ScreenFx.Vignette(RealmGame.ElementColors[Mathf.Clamp(power,0,2)],.55f,strikeIn+.4f);
   Schedule(strikeIn,()=>BurstImpact(power));
  }
  void BurstImpact(int power){
   var g=RealmGame.I;var weapon=g.CurrentWeapon;
   Vector3 c=transform.position;const float radius=8.5f;
   SwingFx.BurstImpact(c,power,radius);
   ScreenFx.Flash(Color.white,.55f,.35f);ScreenFx.SpeedLines(RealmGame.ElementColors[Mathf.Clamp(power,0,2)],.45f);
   g.HitStopFeel(.14f,.04f);g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.7f);g.Haptic();g.Sound("land_hard");g.Sound("impact");
   float dmg=(7f+g.Save.powerRank*1.6f+weapon.Damage*3f)*(1f+g.Save.arsenalRank*.08f);
   foreach(var e in g.Enemies.ToArray()){
    if(!e||e.Health<=0)continue;
    Vector3 d=e.transform.position-c;if(Mathf.Abs(d.y)>4f)continue;d.y=0;float dist=d.magnitude;
    if(dist>radius+e.Radius)continue;
    Vector3 dir=dist>.01f?d/dist:transform.forward;
    e.Hit(dmg*(e.Boss?.6f:1f)*Mathf.Lerp(1f,.7f,dist/radius),power,true,dir,true);
    e.PoiseHit(e.Boss?8f:999f);
    if(e.Health>0&&!e.Boss){if(power==2)e.Launch(dir,11f,1f);else e.Launch(dir,8f,2.2f);}
    if(power==1)e.FreezeFor(e.Boss?1.2f:3.5f);
    if(power==0)e.IgniteRelic();
   }
   for(int i=BreakableCrate.All.Count-1;i>=0;i--){var b=BreakableCrate.All[i];if(b&&Vector3.Distance(b.transform.position,c)<radius)b.Break();}
   RealmPuzzles.OnBurst(c,radius,power);
  }

  // Perfect defence: the world slows for a heartbeat (open world's dodge slow-mo) and the gauge fills.
  void OnPerfectDefense(bool parry){
   if(!UsingCombatV2)return;
   var g=RealmGame.I;
   AddBurst(parry?22f:18f);
   if(!parry){WitchTimes++;if(!RealmGame.Testing)g.SlowMo(.4f,.3f);ScreenFx.Vignette(new Color(.45f,.85f,1f),.45f,.7f);Pulse.Create(transform.position+Vector3.up*.2f,3.2f,new Color(.55f,.9f,1f),.45f);}
   else ScreenFx.Flash(new Color(1f,.95f,.7f),.22f,.18f);
  }
 }
}
