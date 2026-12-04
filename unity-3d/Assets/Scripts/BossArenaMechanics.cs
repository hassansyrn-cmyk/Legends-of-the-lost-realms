using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Interactive boss arena mechanics (Phase 1):
 //  - Ch 4 Heartwood (Kind 8): Briar Root-Tethers grant damage reduction until shattered.
 //  - Ch 7 Lava Guardian (Kind 9): Cooling Vents quench charge/slams into a long stun.
 //  - Ch 10 Whiteout (Kind 10): Frost Monoliths shatter to deal burst stagger & chunk boss HP.
 //  - Ch 25 Fracture Keeper (Kind 31): Phase 3 Shattered-Starlight celestial arena ring.
 // All spawned objects parent under World.transform (never under boss.transform).
 public sealed class BossArenaMechanics:MonoBehaviour {
  public enum Kind { RootTether, FrostMonolith, CoolingVent }
  public static readonly List<BossArenaMechanics> Active=new List<BossArenaMechanics>();

  static Mesh cubeMesh;
  static Material tetherMat,monolithMat,ventMat,shardMat;
  static readonly int ColorId=Shader.PropertyToID("_Color"),EmissionId=Shader.PropertyToID("_EmissionColor");

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics(){Active.Clear();tetherMat=null;monolithMat=null;ventMat=null;shardMat=null;cubeMesh=null;}

  static Mesh Cube(){
   if(cubeMesh)return cubeMesh;
   cubeMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
   if(!cubeMesh){var p=GameObject.CreatePrimitive(PrimitiveType.Cube);cubeMesh=p.GetComponent<MeshFilter>().sharedMesh;Destroy(p);}
   return cubeMesh;
  }
  static Material MatFor(Kind kind){
   switch(kind){
    case Kind.RootTether:
     if(!tetherMat){tetherMat=new Material(Shader.Find("Standard")){name="BossRootTether"};tetherMat.color=new Color(.24f,.58f,.24f);tetherMat.EnableKeyword("_EMISSION");tetherMat.SetColor(EmissionId,new Color(.15f,.55f,.18f));}
     return tetherMat;
    case Kind.FrostMonolith:
     if(!monolithMat){monolithMat=new Material(Shader.Find("Standard")){name="BossFrostMonolith"};monolithMat.color=new Color(.42f,.86f,1f);monolithMat.SetFloat("_Glossiness",.85f);monolithMat.EnableKeyword("_EMISSION");monolithMat.SetColor(EmissionId,new Color(.18f,.55f,.95f));}
     return monolithMat;
    default:
     if(!ventMat){ventMat=new Material(Shader.Find("Standard")){name="BossCoolingVent"};ventMat.color=new Color(.28f,.44f,.52f);ventMat.EnableKeyword("_EMISSION");ventMat.SetColor(EmissionId,new Color(.12f,.45f,.62f));}
     return ventMat;
   }
  }
  static Material ShardMaterial(){
   if(!shardMat){shardMat=new Material(Shader.Find("Standard")){name="BossStarlightShard"};shardMat.color=new Color(.68f,.58f,1f);shardMat.EnableKeyword("_EMISSION");shardMat.SetColor(EmissionId,new Color(.55f,.35f,1f)*1.4f);}
   return shardMat;
  }

  public Kind Type;
  public Enemy Boss;
  public float Health=12f,MaxHealth=12f;
  float cooldownUntil;
  Transform visual;

  void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
  void OnDisable(){Active.Remove(this);}

  public static bool HasActiveRootTether(Enemy boss){
   if(!boss)return false;
   for(int i=0;i<Active.Count;i++){
    var m=Active[i];
    if(m&&m.Boss==boss&&m.Type==Kind.RootTether&&m.Health>0f)return true;
   }
   return false;
  }

  public static int CountForBoss(Enemy boss,Kind kind){
   int c=0;
   for(int i=0;i<Active.Count;i++){var m=Active[i];if(m&&m.Boss==boss&&m.Type==kind&&m.Health>0f)c++;}
   return c;
  }

  public static void SpawnRootTethers(Enemy boss){
   if(!boss||CountForBoss(boss,Kind.RootTether)>=2)return;
   SpawnPair(boss,Kind.RootTether,5.2f,"Briar Root-Tether",10f,new Vector3(.75f,2.4f,.75f));
  }

  public static void SpawnFrostMonoliths(Enemy boss){
   if(!boss||CountForBoss(boss,Kind.FrostMonolith)>=2)return;
   SpawnPair(boss,Kind.FrostMonolith,5.6f,"Frost Monolith",11f,new Vector3(.8f,2.6f,.8f));
  }

  public static void SpawnCoolingVents(Enemy boss){
   if(!boss||CountForBoss(boss,Kind.CoolingVent)>=2)return;
   SpawnPair(boss,Kind.CoolingVent,5.0f,"Cooling Vent",999f,new Vector3(1.5f,.3f,1.5f));
  }

  static void SpawnPair(Enemy boss,Kind kind,float dist,string label,float hp,Vector3 scale){
   var g=RealmGame.I;if(!g||!g.World)return;
   Vector3 anchor=boss.transform.position;
   float y=anchor.y;
   Vector3[] offsets={new Vector3(-dist,0f,1.4f),new Vector3(dist,0f,-1.4f)};
   foreach(var off in offsets){
    Vector3 pos=anchor+off;pos.y=y;
    if(Physics.Raycast(pos+Vector3.up*4f,Vector3.down,out var hit,9f,~0,QueryTriggerInteraction.Ignore)&&!hit.collider.GetComponentInParent<Enemy>())pos.y=hit.point.y;
    var go=new GameObject(label);
    go.transform.SetParent(g.World.transform,false);
    go.transform.position=pos;
    var comp=go.AddComponent<BossArenaMechanics>();
    comp.Type=kind;comp.Boss=boss;comp.Health=comp.MaxHealth=hp;
    var vis=new GameObject("Visual");vis.transform.SetParent(go.transform,false);
    vis.transform.localPosition=Vector3.up*(scale.y*.5f);
    vis.transform.localScale=scale;
    vis.AddComponent<MeshFilter>().sharedMesh=Cube();
    var mr=vis.AddComponent<MeshRenderer>();mr.sharedMaterial=MatFor(kind);
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    comp.visual=vis.transform;
    Vfx.Play(kind==Kind.FrostMonolith?"ga_vfx_Explosion_02":"ga_vfx_Implosion_01",pos+Vector3.up*.6f,Quaternion.identity,.85f);
   }
  }

  public static void SpawnStarlightArena(Enemy boss){
   var g=RealmGame.I;if(!boss||!g||!g.World)return;
   if(g.World.transform.Find("Starlight Arena Ring"))return;
   var ring=new GameObject("Starlight Arena Ring");
   ring.transform.SetParent(g.World.transform,false);
   ring.transform.position=boss.transform.position;
   ring.AddComponent<StarlightArenaOrbit>().Boss=boss;
   for(int i=0;i<6;i++){
    float a=i*(Mathf.PI*2f/6f);
    var shard=new GameObject("Star Shard "+i);
    shard.transform.SetParent(ring.transform,false);
    shard.transform.localPosition=new Vector3(Mathf.Cos(a)*7.5f,1.8f,Mathf.Sin(a)*7.5f);
    shard.transform.localScale=new Vector3(.32f,1.1f,.32f);
    shard.transform.localRotation=Quaternion.Euler(15f,i*60f,12f);
    shard.AddComponent<MeshFilter>().sharedMesh=Cube();
    var mr=shard.AddComponent<MeshRenderer>();mr.sharedMaterial=ShardMaterial();
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   Pulse.Create(boss.transform.position+Vector3.up*.15f,9.5f,new Color(.68f,.52f,1f),.85f);
  }

  public static void OnMeleeStrike(Vector3 origin,Vector3 forward,float reach,int power,float arcDot){
   for(int i=Active.Count-1;i>=0;i--){
    var m=Active[i];
    if(!m||m.Health<=0f||m.Type==Kind.CoolingVent)continue;
    Vector3 d=m.transform.position-origin;d.y=0f;
    float dist=d.magnitude;
    if(dist>reach+.95f)continue;
    if(dist>.05f&&Vector3.Dot(forward,d/dist)<arcDot)continue;
    m.Strike(3.5f,power);
   }
  }

  public static void OnBurst(Vector3 center,float radius){
   for(int i=Active.Count-1;i>=0;i--){
    var m=Active[i];
    if(!m||m.Health<=0f||m.Type==Kind.CoolingVent)continue;
    Vector3 d=m.transform.position-center;d.y=0f;
    if(d.magnitude<=radius+.8f)m.Strike(12f,-1);
   }
  }

  void Strike(float dmg,int power){
   var g=RealmGame.I;if(g==null||Health<=0f)return;
   Health-=dmg;
   HitSpark.Burst(transform.position+Vector3.up*1f,-Vector3.forward,Type==Kind.FrostMonolith?Color.cyan:Color.green,10);
   if(Health>0f){g.Sound("impact");return;}
   Vector3 p=transform.position;
   if(Type==Kind.RootTether){
    Vfx.Play("ga_vfx_Explosion_01",p+Vector3.up*1f,Quaternion.identity,1f);
    KenneyPuff.Burst(p+Vector3.up*.8f,new Color(.35f,.75f,.32f),16,1.2f);
    g.Sound("impact");
    gameObject.SetActive(false);
    if(Boss&&Boss.Health>0f&&!HasActiveRootTether(Boss)){
     Boss.PoiseHit(Boss.MaxPoise+1f);
     DamageTip.Show(Boss.transform.position+Vector3.up*3.1f,"ROOTS SEVERED!",new Color(.45f,1f,.55f));
     CombatStyle.Record("reaction",18f);
    }
   }else if(Type==Kind.FrostMonolith){
    Vfx.Play("ga_vfx_Explosion_02",p+Vector3.up*1.1f,Quaternion.identity,1.2f);
    KenneyPuff.Burst(p+Vector3.up*.9f,new Color(.75f,.95f,1f),18,1.4f);
    g.Sound("frost_cast");
    gameObject.SetActive(false);
    if(Boss&&Boss.Health>0f){
     Boss.PoiseHit(Boss.MaxPoise+1f);
     Boss.ApplyBossMechanicDamage(Boss.MaxHealth*.10f);
     DamageTip.Show(Boss.transform.position+Vector3.up*3.1f,"MONOLITH SHATTERED!",new Color(.45f,.92f,1f));
     CombatStyle.Record("reaction",18f);
    }
   }
   Destroy(gameObject,.05f);
  }

  void Update(){
   var g=RealmGame.I;if(g==null||g.Screen!=GameScreen.Playing)return;
   if(!Boss||Boss.Health<=0f){Destroy(gameObject);return;}
   if(visual&&Type!=Kind.CoolingVent)visual.Rotate(0f,48f*Time.deltaTime,0f,Space.Self);
   if(Type==Kind.CoolingVent&&g.Elapsed>=cooldownUntil){
    Vector3 d=Boss.transform.position-transform.position;d.y=0f;
    if(d.magnitude<2.6f&&(Boss.GuardianAction=="charge"||Boss.Striking)){
     cooldownUntil=g.Elapsed+10f;
     Vfx.Play("ga_vfx_Explosion_02",transform.position+Vector3.up*.5f,Quaternion.identity,1.5f);
     KenneyPuff.Burst(transform.position+Vector3.up*.5f,new Color(.82f,.94f,1f),22,1.6f);
     Boss.Stun(2.4f);
     Boss.PoiseHit(Boss.MaxPoise*.65f);
     DamageTip.Show(Boss.transform.position+Vector3.up*3.2f,"ARMOR QUENCHED!",new Color(.55f,.92f,1f));
     CombatStyle.Record("reaction",18f);
     g.Sound("frost_cast");
    }
   }
  }

  sealed class StarlightArenaOrbit:MonoBehaviour {
   public Enemy Boss;
   void Update(){
    var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing)return;
    if(!Boss||Boss.Health<=0f){Destroy(gameObject);return;}
    transform.Rotate(0f,18f*Time.deltaTime,0f,Space.World);
   }
  }
 }
}
