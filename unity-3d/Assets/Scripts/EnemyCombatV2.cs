using UnityEngine;

namespace LostRealms {
 // Combat V2, enemy side (Round 12; poise from the open world's OpenWorldEnemies.Poise, statuses from .Status):
 //  - Poise: every landed blow wears it down (heavy, axe and guard-breaking blows more). At zero the foe is
 //    BROKEN: dizzy stars, AI frozen for ~2.8 s (bosses 3.2 s via the stagger pose gate) and open to an EXECUTION.
 //    Poise refills after a short lull, and fully after a break or execution.
 //  - Launch: heavy blows pop light foes into the air (juggle). Physics stays the enemy's own capsule + gravity;
 //    a launched foe lands with a dust puff. Bosses are never launched.
 //  - Frozen solid: a frost freeze stops the animation pose and wraps the body in an ice shell (no tint flash).
 //  - Elemental reactions: MELT (ember on frozen, x2), STEAM BURST (frost on burning: stuns the pack around),
 //    FIRESTORM (gale on burning: the fire leaps to nearby foes).
 // Switches: Enemy.PoiseSystem, Enemy.Reactions (default ON).
 public partial class Enemy {
  public static bool PoiseSystem=true,Reactions=true;
  public static int Breaks{get;private set;}
  public static int LaunchCount{get;private set;}
  public static int ReactionCount{get;private set;}
  public static string LastReaction{get;private set;}="";
  public float Poise{get;private set;}
  public float MaxPoise{get;private set;}
  float poiseRegenAt,brokenUntil,launchedAt,airSuspendUntil;bool launched,slamLanding;
  public bool Broken=>Health>0&&RealmGame.I&&RealmGame.I.Elapsed<brokenUntil;
  public bool Burning=>RealmGame.I&&RealmGame.I.Elapsed<burnUntil;
  public bool Frozen=>RealmGame.I&&RealmGame.I.Elapsed<freezeUntil;
  public bool Airborne=>launched;
  protected bool AirSuspended=>RealmGame.I&&RealmGame.I.Elapsed<airSuspendUntil;
  void InitPoise(){
   var g=RealmGame.I;int level=g?g.Level:1,realm=g?g.Realm:0;
   MaxPoise=Boss?18f+realm*5f:Kind==14?9f:Affix!=0?6f:3.4f+level*.2f;
   if(Kind>=22&&!Boss)MaxPoise*=1.45f;
   Poise=MaxPoise;
  }
  public void PoiseHit(float amount){
   if(!PoiseSystem||Health<=0||MaxPoise<=0f||amount<=0f||Broken)return;
   if(Kind==31&&AstralWard)return;
   Poise-=amount;poiseRegenAt=RealmGame.I.Elapsed+2.4f;
   if(Poise<=0f){Poise=0f;Break();}
  }
  void Break(){
   var g=RealmGame.I;Breaks++;
   float hold=Boss?3.2f:2.8f;brokenUntil=g.Elapsed+hold;
   // The pose gate pauses every AI (including bespoke boss controllers) while phases and summons continue.
   poseState=Visual&&Visual.extraClips.ContainsKey("dizzy")?"dizzy":Boss&&Visual&&Visual.extraClips.ContainsKey("gethit")?"gethit":"idle";
   poseUntil=g.Elapsed+hold;
   if(!Boss&&state!=State.Dead)Stun(hold);
   else if(Boss&&state!=State.Dead){state=State.Recover;timer=Mathf.Max(timer,.6f);comboLeft=0;CancelNamedSignature();if(IsLavaBoss){lavaRoaring=false;if(Visual)Visual.transform.localPosition=Vector3.zero;}}
   ClearGlow();if(warning){Destroy(warning);warning=null;}
   CombatStatusFx.Ensure(this).Dizzy(hold);
   var col=GetComponent<CapsuleCollider>();float top=Controller?Controller.height:col?col.height:1.8f;
   DamageTip.Show(transform.position+Vector3.up*(top+.45f),"BROKEN!",new Color(1f,.78f,.25f));
   g.Sound("parry_clang");g.HitStopFeel(.07f,.1f);
   if(g.CameraRig)g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.18f);
   if(g.Save!=null&&BuildProgression.HasCapstone(g.Save,1,g.CurrentWeapon)){
    Pulse.Create(transform.position+Vector3.up*.3f,4.2f,new Color(1f,.62f,.25f),.45f);
    Vfx.Play("ga_vfx_Shockwave_01",transform.position+Vector3.up*.25f,Quaternion.identity,1.1f);
    DamageTip.Show(transform.position+Vector3.up*(top+.85f),"EARTHBREAKER!",new Color(1f,.65f,.2f));
    var ebFoes=g.RentEnemySnapshot();
    try{for(int ei=0;ei<ebFoes.Count;ei++){
     var other=ebFoes[ei];if(!other||other==this||other.Health<=0)continue;
     if((other.transform.position-transform.position).sqrMagnitude<=4.2f*4.2f){other.ApplyDamage(2.2f);other.PoiseHit(1.5f);}
    }}finally{g.ReturnEnemySnapshot(ebFoes);}
   }
   if(!RealmGame.Testing)g.TriggerTip(512,Application.isMobilePlatform?"Guard BROKEN! Tap BLADE next to the dizzy foe to EXECUTE it.":"Guard BROKEN! Press J next to the dizzy foe to EXECUTE it.",5f);
  }
  public void ConsumeBreak(){brokenUntil=0f;poseUntil=0f;Poise=MaxPoise;CombatStatusFx.Ensure(this).Dizzy(0f);}
  void TickCombatV2(float dt){
   var g=RealmGame.I;
   if(!Broken&&brokenUntil>0f){brokenUntil=0f;Poise=MaxPoise;}
   if(!Broken&&Poise<MaxPoise&&g.Elapsed>=poiseRegenAt)Poise=Mathf.Min(MaxPoise,Poise+MaxPoise*.3f*dt);
   if(launched&&g.Elapsed-launchedAt>.2f&&Grounded){
    launched=false;
    KenneyPuff.Burst(transform.position+Vector3.up*.1f,new Color(.6f,.55f,.46f),10,.9f);
    if(Visual){var f=Visual.GetComponent<EnemyFlinch>();if(f)f.Hit(-transform.forward,2.5f,false);}
    if(slamLanding){
     slamLanding=false;
     Pulse.Create(transform.position+Vector3.up*.1f,2.5f,new Color(1f,.78f,.35f),.32f);
     KenneyPuff.Burst(transform.position+Vector3.up*.15f,new Color(.75f,.68f,.55f),16,1.3f);
     if(g.CameraRig)g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.22f);
     var slamFoes=g.RentEnemySnapshot();
     try{for(int si=0;si<slamFoes.Count;si++){
      var other=slamFoes[si];if(!other||other==this||other.Boss||other.Health<=0)continue;
      if((other.transform.position-transform.position).sqrMagnitude<=2.4f*2.4f)other.ApplyDamage(1.5f);
     }}finally{g.ReturnEnemySnapshot(slamFoes);}
    }
   }
   if(Visual)Visual.Freeze=Frozen&&!Boss;
  }
  // Juggle: an upward pop plus a short shove. Bosses shrug it off.
  public void Launch(Vector3 dir,float up,float distance){
   if(Boss||Health<=0||!Controller||!Controller.enabled)return;
   if(Kind==31&&AstralWard)return;
   verticalVelocity=Mathf.Max(verticalVelocity,up);
   if(distance>0f)PushBack(dir,distance,.32f);
   launched=true;launchedAt=RealmGame.I.Elapsed;LaunchCount++;
   if(state!=State.Dead)Stun(Mathf.Max(.75f,up*.11f));
   if(Visual){var f=Visual.GetComponent<EnemyFlinch>();if(f)f.Hit(dir,up*1.4f,false);}
  }
  public void AirSuspend(float upVel){
   if(Boss||Health<=0||!Controller||!Controller.enabled)return;
   if(Kind==31&&AstralWard)return;
   verticalVelocity=Mathf.Max(verticalVelocity,upVel);
   launched=true;launchedAt=RealmGame.I.Elapsed;airSuspendUntil=RealmGame.I.Elapsed+.45f;
   if(state!=State.Dead)Stun(.55f);
   if(Visual){var f=Visual.GetComponent<EnemyFlinch>();if(f)f.Hit(-transform.forward,upVel,false);}
  }
  public void SlamDown(){
   if(Boss||Health<=0||!Controller||!Controller.enabled)return;
   if(Kind==31&&AstralWard)return;
   verticalVelocity=-15f;launched=true;launchedAt=RealmGame.I.Elapsed-.15f;airSuspendUntil=0f;slamLanding=true;
   if(state!=State.Dead)Stun(.95f);
  }
  public void FreezeFor(float seconds){
   if(Health<=0||(Kind==31&&AstralWard))return;
   CancelNamedSignature();
   freezeUntil=Mathf.Max(freezeUntil,RealmGame.I.Elapsed+seconds);
   CombatStatusFx.Ensure(this);
  }
  // Called from Hit with the statuses captured before this blow applied its own element.
  void ElementalReaction(int power,bool wasBurning,bool wasFrozen,ref float real){
   if(!Reactions||power<0||power>2)return;
   var g=RealmGame.I;float top=Boss?2.6f:1.8f;
   float fireBonus=(g.Save!=null&&BuildProgression.Has(g.Save,8)?1.15f:1f)*(g.Save!=null&&BuildProgression.HasSet2(g.Save,0)?1.30f:1f);
   if(power==0&&wasFrozen){
    freezeUntil=0f;real*=2f*fireBonus;React("MELT",new Color(1f,.6f,.3f));
    KenneyPuff.Burst(transform.position+Vector3.up*1f,new Color(.92f,.95f,1f),16,1.2f);
    Vfx.Play("ga_vfx_Explosion_02",transform.position+Vector3.up*.9f,Quaternion.identity,Boss?1.1f:.75f);
    if(g.Save!=null&&BuildProgression.HasSet2(g.Save,0)){
     var mfFoes=g.RentEnemySnapshot();
     try{for(int mi=0;mi<mfFoes.Count;mi++){var fe=mfFoes[mi];if(!fe||fe==this||fe.Health<=0)continue;if((fe.transform.position-transform.position).sqrMagnitude<=3.6f*3.6f){fe.IgniteRelic();fe.ApplyDamage(1.2f);}}}finally{g.ReturnEnemySnapshot(mfFoes);}
    }
   }else if(power==1&&wasBurning){
    burnUntil=0f;React("STEAM BURST",new Color(.85f,.95f,1f));
    KenneyPuff.Burst(transform.position+Vector3.up*1f,new Color(.95f,.97f,1f),26,1.8f);
    bool freezeSteam=g.Save!=null&&BuildProgression.HasSet4(g.Save,1);
    var steamFoes=g.RentEnemySnapshot();
    try{for(int si=0;si<steamFoes.Count;si++){
     var e=steamFoes[si];if(!e||e==this||e.Health<=0)continue;
     if((e.transform.position-transform.position).sqrMagnitude>3.4f*3.4f)continue;
     if(!e.Boss)e.Stun(1.1f);if(freezeSteam)e.FreezeFor(e.Boss?1f:2.5f);e.ApplyDamage(1.2f);
    }}finally{g.ReturnEnemySnapshot(steamFoes);}
    if(!Boss)Stun(1.1f);if(freezeSteam)FreezeFor(Boss?1f:2.5f);
   }else if(power==2&&wasBurning){
    React("FIRESTORM",new Color(1f,.55f,.2f));
    Vfx.Play("ga_vfx_Tornado_01",transform.position,Quaternion.identity,Boss?1.2f:.85f);
    Vfx.Play("ga_vfx_Flames_01",transform.position+Vector3.up*.6f,Quaternion.identity,.9f);
    real*=1.35f*fireBonus;
    float scorchDmg=g.Save!=null&&BuildProgression.HasSet2(g.Save,0)?1.6f:1f;
    var fireFoes=g.RentEnemySnapshot();
    try{for(int fi=0;fi<fireFoes.Count;fi++){
     var e=fireFoes[fi];if(!e||e==this||e.Health<=0)continue;
     if((e.transform.position-transform.position).sqrMagnitude>4.6f*4.6f)continue;
     e.IgniteRelic();e.ApplyDamage(scorchDmg);
    }}finally{g.ReturnEnemySnapshot(fireFoes);}
   }
   void React(string name,Color c){ReactionCount++;LastReaction=name;CombatStyle.Record("reaction",18f);DamageTip.Show(transform.position+Vector3.up*(top+.3f),name+"!",c);g.Sound("impact");if(g.CameraRig)g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.2f);}
  }
 }

 // Status visuals for one enemy: burning flames, frost shell, dizzy stars. Built lazily from shared assets.
 public sealed class CombatStatusFx:MonoBehaviour {
  Enemy enemy;GameObject flames,shell,stars;float dizzyUntil;float height=1.7f;
  static Material starMat,shellMat,flameMat;static Mesh shardMesh;
  public static CombatStatusFx Ensure(Enemy e){var s=e.GetComponent<CombatStatusFx>();if(!s){s=e.gameObject.AddComponent<CombatStatusFx>();s.enemy=e;var c=e.GetComponent<CharacterController>();s.height=c?c.height:1.7f;}return s;}
  public void Dizzy(float seconds){dizzyUntil=RealmGame.I.Elapsed+seconds;if(seconds<=0f&&stars)stars.SetActive(false);}
  void Update(){
   var g=RealmGame.I;if(!g||!enemy)return;
   if(g.Screen!=GameScreen.Playing)return;
   bool alive=enemy.Health>0;
   Toggle(ref flames,alive&&enemy.Burning,BuildFlames);
   Toggle(ref shell,alive&&enemy.Frozen,BuildShell);
   Toggle(ref stars,alive&&g.Elapsed<dizzyUntil,BuildStars);
   if(stars&&stars.activeSelf){stars.transform.localPosition=Vector3.up*(height+.25f);stars.transform.Rotate(0f,220f*Time.deltaTime,0f,Space.Self);}
   if(!alive&&!flames&&!shell&&!stars)enabled=false;
  }
  void Toggle(ref GameObject go,bool on,System.Func<GameObject> build){
   if(on&&!go)go=build();
   if(go&&go.activeSelf!=on)go.SetActive(on);
  }
  GameObject BuildFlames(){
   var go=new GameObject("Status flames");go.transform.SetParent(transform,false);go.transform.localPosition=Vector3.up*height*.45f;
   var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.startLifetime=.55f;main.startSpeed=1.2f;main.startSize=new ParticleSystem.MinMaxCurve(.25f,.5f);main.maxParticles=40;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,.55f,.15f),new Color(1f,.85f,.3f));main.gravityModifier=-.25f;
   var em=ps.emission;em.rateOverTime=26f;
   var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=height*.22f;
   var col=ps.colorOverLifetime;col.enabled=true;var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(new Color(1f,.8f,.35f),0f),new GradientColorKey(new Color(.9f,.2f,.05f),1f)},new[]{new GradientAlphaKey(.9f,0f),new GradientAlphaKey(0f,1f)});col.color=grad;
   var sz=ps.sizeOverLifetime;sz.enabled=true;sz.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,1,1,.2f));
   var r=go.GetComponent<ParticleSystemRenderer>();if(!flameMat)flameMat=VfxAdditive.Material(Resources.Load<Texture2D>("VFX/Textures/flare_01"));r.sharedMaterial=flameMat;
   ps.Play();return go;
  }
  GameObject BuildShell(){
   var go=new GameObject("Frost shell");go.transform.SetParent(transform,false);
   if(!shardMesh)shardMesh=Shard();
   if(!shellMat){shellMat=new Material(Shader.Find("Standard"));shellMat.SetFloat("_Mode",3f);shellMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);shellMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);shellMat.SetInt("_ZWrite",0);shellMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");shellMat.renderQueue=3000;shellMat.color=new Color(.55f,.85f,1f,.55f);shellMat.SetFloat("_Glossiness",.95f);shellMat.EnableKeyword("_EMISSION");shellMat.SetColor("_EmissionColor",new Color(.15f,.4f,.6f));}
   var rnd=new System.Random(enemy?enemy.Kind*977+(int)(transform.position.x*31f)+(int)(transform.position.z*17f):7);int n=9;float r=Mathf.Max(.38f,height*.26f);
   for(int i=0;i<n;i++){
    var s=new GameObject("Ice");s.transform.SetParent(go.transform,false);
    float a=i*Mathf.PI*2f/n+(float)rnd.NextDouble()*.4f;float y=(float)rnd.NextDouble()*height*.85f;
    s.transform.localPosition=new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
    s.transform.localRotation=Quaternion.Euler((float)rnd.NextDouble()*50f-25f,a*Mathf.Rad2Deg,(float)rnd.NextDouble()*50f-25f);
    float k=.35f+(float)rnd.NextDouble()*.45f;s.transform.localScale=new Vector3(k*.55f,k*1.5f,k*.55f)*Mathf.Clamp(height/1.7f,.7f,2f);
    s.AddComponent<MeshFilter>().sharedMesh=shardMesh;var mr=s.AddComponent<MeshRenderer>();mr.sharedMaterial=shellMat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   KenneyPuff.Burst(transform.position+Vector3.up*height*.5f,new Color(.8f,.95f,1f),10,.9f);
   return go;
  }
  GameObject BuildStars(){
   var go=new GameObject("Dizzy stars");go.transform.SetParent(transform,false);
   if(!starMat)starMat=VfxAdditive.Material(Resources.Load<Texture2D>("VFX/Textures/spark_02"));
   var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
   for(int i=0;i<4;i++){
    var s=new GameObject("Star");s.transform.SetParent(go.transform,false);
    float a=i*Mathf.PI*.5f;s.transform.localPosition=new Vector3(Mathf.Cos(a)*.42f,0f,Mathf.Sin(a)*.42f);s.transform.localScale=Vector3.one*.32f;
    s.AddComponent<MeshFilter>().sharedMesh=quad;var mr=s.AddComponent<MeshRenderer>();mr.sharedMaterial=starMat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    s.AddComponent<Billboard>();
   }
   return go;
  }
  static Mesh Shard(){
   var m=new Mesh{name="Frost shard"};
   var v=new[]{new Vector3(0,1,0),new Vector3(.5f,0,0),new Vector3(0,0,.5f),new Vector3(-.5f,0,0),new Vector3(0,0,-.5f),new Vector3(0,-.3f,0)};
   m.vertices=v;m.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};m.RecalculateNormals();m.RecalculateBounds();return m;
  }
 }
 public sealed class Billboard:MonoBehaviour{void LateUpdate(){var c=Camera.main;if(c)transform.rotation=c.transform.rotation;}}
}
