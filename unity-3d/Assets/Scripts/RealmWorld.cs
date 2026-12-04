using UnityEngine;
using System.Collections.Generic;
namespace LostRealms {
 public static class Art {
  static readonly Dictionary<Color,Material> materials=new Dictionary<Color,Material>();
  static readonly Dictionary<(string,Color32),Material> pickupMaterials=new Dictionary<(string,Color32),Material>();
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics(){materials.Clear();pickupMaterials.Clear();}
  public static Material Material(Color color){
   if(materials.TryGetValue(color,out var m)&&m)return m;
   m=new Material(Shader.Find("Standard"));m.color=color;m.SetFloat("_Glossiness",.22f);
   materials[color]=m;return m;
  }
  public static GameObject Shape(string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color,Transform parent,bool solid=false){
   var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
   go.transform.localPosition=pos;go.transform.localScale=scale;
   go.GetComponent<Renderer>().sharedMaterial=Material(color);
   if(!solid){var c=go.GetComponent<Collider>();if(c){c.enabled=false;if(Application.isPlaying)Object.Destroy(c);else Object.DestroyImmediate(c);}}
   return go;
  }
  public static GameObject Crystal(Vector3 pos,float size,Color color,Transform parent){
   var g=new GameObject("Realm crystal");g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=Vector3.one*(size*2.2f);
   RelicArt.Gem(g.transform,color);return g;
  }
  public static GameObject Ring(Vector3 pos,float radius,Color color,Transform parent){
   var root=new GameObject("Rune ring");root.transform.SetParent(parent,false);root.transform.localPosition=pos;
   return root;
  }
  public static void CoinMesh(Transform parent){
   if(PickupModel("Coin",parent,new Color(1f,.8f,.25f),.34f,null))return;
   Shape("CoinRim",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.46f,.06f,.46f),new Color(1f,.78f,.2f),parent);
   Shape("CoinCore",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.38f,.075f,.38f),new Color(.92f,.68f,.15f),parent);
   var rune=Shape("StarRune",PrimitiveType.Cube,Vector3.zero,new Vector3(.18f,.09f,.18f),new Color(1f,.92f,.45f),parent);
   rune.transform.localRotation=Quaternion.Euler(0,45,0);
  }
  public static void GemMesh(Transform parent,Color accent){
   if(PickupModel("5SideDiamond",parent,accent,.3f,null))return;
   var top=Shape("GemTop",PrimitiveType.Cube,Vector3.up*.04f,new Vector3(.32f,.32f,.32f),accent,parent);
   top.transform.localRotation=Quaternion.Euler(45,45,0);
   var core=Shape("GemCore",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.22f,Color.Lerp(accent,Color.white,.65f),parent);
   for(int i=0;i<3;i++){
    float a=i*Mathf.PI*2f/3f;
    var shard=Shape("Shard",PrimitiveType.Cube,new Vector3(Mathf.Sin(a)*.32f,Mathf.Cos(a)*.08f,Mathf.Cos(a)*.32f),Vector3.one*.08f,accent*1.2f,parent);
    shard.transform.localRotation=Quaternion.Euler(30,a*Mathf.Rad2Deg,45);
   }
  }
  // Instantiate a BenjaTheMaker pickup model, normalized to targetHeight and
  // tinted. Returns null when the model is missing so builders fall back to
  // the old procedural shapes.
 public static GameObject PickupModel(string name,Transform parent,Color color,float targetHeight,Material glow=null){
     var prefab=Resources.Load<GameObject>("Pickups/"+name);
     if(!prefab)return null;
     // worldPositionStays=false: the model must start exactly on the pickup
     // root. The 2-arg Instantiate keeps the prefab's world pose, which parks
     // the mesh near the world origin with a giant local offset â€” the offset
     // child then whips around the spinning pickup root ("flying pickups").
     var go=Object.Instantiate(prefab,parent,false);
     go.name=name;
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.identity;
     go.transform.localScale=Vector3.one;
    Material material=(glow!=null&&glow)?glow:null;
    if(!material){
     var key=(name,(Color32)color);
     if(!pickupMaterials.TryGetValue(key,out material)||!material){
      material=new Material(Shader.Find("Standard")){name="Pickup "+name};
      material.color=color;
      if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.7f);
      if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",name=="Coin"||name=="StarCoin"?.6f:.12f);
      if(material.HasProperty("_EmissionColor")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.45f);}
      pickupMaterials[key]=material;
     }
    }
    foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=material;
    var renderers=go.GetComponentsInChildren<Renderer>(true);
    if(renderers.Length>0){
     var bounds=renderers[0].bounds;
     for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
     if(bounds.size.y>.0001f){
      float s=targetHeight/bounds.size.y;
      go.transform.localScale=Vector3.one*s;
      // Re-measure AFTER scaling, then shift in WORLD space so the mesh sits
      // grounded and centered on the pickup root. Renderer.bounds is world
      // space â€” never mix it into localPosition: far down-route that parks
      // the visible mesh back near the world origin ("flying pickups").
      bounds=renderers[0].bounds;
      for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
      Vector3 anchor=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
      go.transform.position-=anchor-parent.position;
     }
    }
    return go;
  }
 }
 public enum IslandArchetype { Standard, Arena, NarrowBridge, SteppingStones, TieredPlatform, MovingFerry }
 public enum IslandMotionStyle { Sinusoidal, PingPongDwell, VerticalElevator, Orbit, DiagonalWave, PendulumSway, FigureEight, ExplorationShuttle, ExplorationOrbit, ExplorationEight, ExplorationLift }
 public partial class RealmWorld:MonoBehaviour {
  public struct PuzzleSlot{public Transform island;public float width,length;public int index;}
  public readonly List<PuzzleSlot> PuzzleSlots=new List<PuzzleSlot>();
  bool placedFireBar,placedLaser;
  public Vector3 Spawn;public bool IsBoss;public float EndZ; public readonly List<Vector3> Route=new List<Vector3>();
static readonly float[][] RouteX={
    new float[]{0,1,2,2,0,-1,-2,-1,0,2,1,0},
    new float[]{0,2,4,1,-2,-4,-1,2,4,2,-1,0},
    new float[]{0,-2,-4,-2,1,4,2,-1,-4,-2,1,0},
    new float[]{0,0,2,3,1,-2,-1,0},
    new float[]{0,0,3,5,3,0,-3,-5,-3,0,2,0},
    new float[]{0,3,5,3,0,-3,-5,-3,0,3,1,0},
    new float[]{0,2,4,2,0,-3,-2,0},
    new float[]{0,-2,0,3,1,-2,0,3,1,-2,0,0},
    new float[]{0,3,0,-3,0,3,5,2,-1,-4,-2,0},
    new float[]{0,-3,-1,2,4,2,0,0},
    new float[]{0,1,3,1,-1,-3,-1,2,4,2,-1,0},
    new float[]{0,2,4,2,-1,-4,-2,1,3,1,-2,0},
    new float[]{0,-1,-3,-1,2,4,2,-1,-4,-2,1,0},
    new float[]{0,0,2,4,1,-2,-4,-1,2,4,1,0},
    new float[]{0,2,4,1,-2,-4,-1,0}};
static readonly float[][] RouteY={
    new float[]{0,0,.7f,0,0,.7f,0,0,.7f,0,0,0},
    new float[]{0,.6f,1.2f,.6f,0,.6f,1.2f,.6f,0,.6f,1.2f,1.2f},
    new float[]{0,.8f,1.6f,.8f,0,.8f,1.6f,.8f,0,.8f,1.6f,1.6f},
    new float[]{0,.5f,1,.5f,0,.5f,1,1},
    new float[]{0,.7f,1.4f,1.4f,.7f,0,.7f,1.4f,1.4f,.7f,0,0},
    new float[]{0,1,2,3,2,1,0,1,2,3,2,2},
    new float[]{0,.8f,1.6f,.8f,0,.8f,1.6f,1.6f},
    new float[]{0,.7f,1.4f,2.1f,2.8f,3.5f,4.2f,4.9f,5.6f,6.3f,7,7},
    new float[]{0,1,2,3,2,1,2,3,4,3,2,2},
    new float[]{0,.8f,1.6f,2.4f,3.2f,4,4.8f,4.8f},
    new float[]{0,.5f,1,.5f,0,.6f,1.2f,.8f,.4f,.9f,.4f,.4f},
    new float[]{0,.7f,1.4f,2.1f,1.4f,.7f,1.5f,2.2f,1.5f,.7f,0,0},
    new float[]{0,.6f,1.2f,1.8f,2.4f,1.6f,.8f,1.6f,2.2f,1.3f,.5f,0},
    new float[]{0,.8f,1.6f,2.4f,3.2f,3.9f,3.2f,2.4f,1.6f,.8f,0,0},
    new float[]{0,1,2,3,2,1,0,0}};
  int realm,level;Color top,stone,accent;System.Random random;
public void Build(int stage,int world){IslandSpatialMap.Clear();if(!GetComponent<ExplorationPhysicsStep>())gameObject.AddComponent<ExplorationPhysicsStep>();if(stage>=21){BuildAstral(stage);return;}if(stage>=16){BuildStorm(stage);return;}level=stage;realm=world;IsBoss=stage==4||stage==7||stage==10||stage==15;random=new System.Random(stage*793);accent=RealmGame.Accents[world];
    top=world==0?new Color(.18f,.38f,.29f):world==1?new Color(.63f,.38f,.20f):world==2?new Color(.59f,.75f,.82f):new Color(.32f,.22f,.27f);
    stone=world==0?new Color(.10f,.20f,.20f):world==1?new Color(.32f,.20f,.16f):world==2?new Color(.23f,.35f,.48f):new Color(.14f,.12f,.15f);
    RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.011f;
    RenderSettings.fogColor=world==0?new Color(.13f,.25f,.28f):world==1?new Color(.44f,.25f,.22f):world==2?new Color(.22f,.35f,.5f):new Color(.32f,.18f,.20f);
    RenderSettings.ambientLight=new Color(.6f,.66f,.72f);RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
    Camera.main.backgroundColor=RenderSettings.fogColor;Camera.main.clearFlags=CameraClearFlags.SolidColor;
    var sun=new GameObject("Realm sunlight").AddComponent<Light>();sun.transform.SetParent(transform);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(48,-35,0);
    sun.color=world==1?new Color(1,.83f,.62f):world==3?new Color(1,.55f,.38f):new Color(.88f,.95f,1);sun.intensity=world==3?.95f:1.25f;sun.shadows=LightShadows.Soft;
   // Difficulty pass: chapters grow with progress (12 â†’ 19 islands; boss
   // arenas 8 â†’ 10) so late chapters read as long expeditions.
   int count=IsBoss?8+(stage>=8?1:0)+(stage>=12?1:0):Mathf.Min(19,12+(stage-1)/2);int weaponIsland=random.Next(2,count-2);WeaponId weaponId=ChestSystem.WorldDrops[(stage-1)%ChestSystem.WorldDrops.Length];
   int deferredEnemyKind=-1;
   var checkpoints=new System.Collections.Generic.HashSet<int>{3, IsBoss?6:7};
   if(count>=15&&!IsBoss)checkpoints.Add(count-4);
   for(int i=0;i<count;i++){
    Vector3 p=RoutePoint(stage,i);Route.Add(p);bool last=i==count-1;
    IslandArchetype arch=IslandArchetype.Standard;
    if(i>0&&!last){
     if(IsBoss){
      if(i==2)arch=stage>=2?IslandArchetype.NarrowBridge:IslandArchetype.Standard;
      else if(i==3)arch=IslandArchetype.Arena;
      else if(i==4)arch=stage>=3?IslandArchetype.SteppingStones:IslandArchetype.Standard;
      else if(i==5)arch=stage>=2?IslandArchetype.MovingFerry:IslandArchetype.Standard;
      else if(i==6)arch=IslandArchetype.TieredPlatform;
     }else{
      int cycle=i%6;
      if(cycle==2)arch=stage>=2?IslandArchetype.NarrowBridge:IslandArchetype.Standard;
      else if(cycle==3)arch=IslandArchetype.Arena;
      else if(cycle==4)arch=IslandArchetype.TieredPlatform;
      else if(cycle==5)arch=stage>=2?IslandArchetype.SteppingStones:IslandArchetype.Standard;
      else if(cycle==0&&i>=6)arch=stage>=3?IslandArchetype.MovingFerry:IslandArchetype.Standard;
     }
    }
    if(checkpoints.Contains(i) && (arch==IslandArchetype.MovingFerry || arch==IslandArchetype.SteppingStones)){
     checkpoints.Remove(i);checkpoints.Add(i+1);
    }
    float width=last&&IsBoss?19:last?11:arch==IslandArchetype.Arena?13.5f:arch==IslandArchetype.NarrowBridge?4.2f:arch==IslandArchetype.TieredPlatform?10.5f:arch==IslandArchetype.MovingFerry?6f:arch==IslandArchetype.SteppingStones?7.5f:9;
    float length=last?15:arch==IslandArchetype.Arena?13f:arch==IslandArchetype.NarrowBridge?14f:arch==IslandArchetype.TieredPlatform?10f:arch==IslandArchetype.MovingFerry?6f:arch==IslandArchetype.SteppingStones?8f:8.3f;
    if(ExpansionChapter.EnabledFor(stage)&&System.Array.IndexOf(ChapterAdventure.Get(stage).Route,i)>=0&&arch!=IslandArchetype.Arena)arch=IslandArchetype.Standard;
    var islandObj=Island(p,width,length,i,arch,last&&IsBoss);if(islandObj)ExpansionChapter.Reserve(islandObj.transform,stage,i);if(i==0)Spawn=p+Vector3.up*.05f;
    // Round 12 puzzle shrines: roomy route islands that carry no authored objective.
    if(islandObj&&!last&&i>=2&&(arch==IslandArchetype.Standard||arch==IslandArchetype.TieredPlatform)&&!(ExpansionChapter.EnabledFor(stage)&&System.Array.IndexOf(ChapterAdventure.Get(stage).Route,i)>=0))PuzzleSlots.Add(new PuzzleSlot{island=islandObj.transform,width=width,length=length,index=i});
     if(i==1&&islandObj){
      var tk=realm==1?DartTurret.TurretKind.Lion:(realm==2?DartTurret.TurretKind.Dragon:(realm==3?(stage%2==0?DartTurret.TurretKind.Dragon:DartTurret.TurretKind.Lion):DartTurret.TurretKind.Stone));
      Vector3 spot=NudgeSpot(islandObj.transform,new Vector3(-width*.34f,.05f,length*.25f),1.4f,width,length);
      DartTurret.Place(islandObj.transform,spot,accent,stone,tk);
     }
    // Ferry variety: later chapters mix up ferry motion styles and speed.
    if(arch==IslandArchetype.MovingFerry&&islandObj){
     var motion=islandObj.GetComponent<MovingIsland>();
     if(motion){
      motion.Speed=0.68f;
      motion.TravelTime=3.0f;
      motion.DwellTime=2.0f;
      motion.PhaseOffset=i*2.2f+stage*1.1f;
      int pick=(i+stage)%5;
      if(pick==0){
       motion.Style=IslandMotionStyle.PingPongDwell;
       motion.Offset=new Vector3((i%2==0?1:-1)*3.2f,0,0);
      }else if(pick==1){
       motion.Style=IslandMotionStyle.VerticalElevator;
       motion.Offset=new Vector3(0,2.1f,0);
      }else if(pick==2){
       motion.Style=IslandMotionStyle.DiagonalWave;
       motion.Offset=new Vector3((i%2==0?1:-1)*2.6f,1.4f,0);
      }else if(pick==3){
       motion.Style=IslandMotionStyle.PendulumSway;
       motion.Offset=new Vector3((i%2==0?1:-1)*2.8f,1.3f,0);
      }else{
       motion.Style=IslandMotionStyle.FigureEight;
       motion.Offset=new Vector3((i%2==0?1:-1)*2.4f,1.1f,0);
      }
     }
    }
    for(int j=-1;j<=1;j++){float py=(arch==IslandArchetype.TieredPlatform&&j<0)?2.1f:.8f;Pickup(p+new Vector3(0,py,j*2.2f),false);}
    if(i>1&&!last&&i%2==0){bool adventureBranch=ExpansionChapter.EnabledFor(stage)&&!IsBoss&&i==4;var side=p+new Vector3((i%4==0?-1:1)*9.5f,adventureBranch?.4f:1.2f,0);var sideIsland=Island(side,adventureBranch?9f:4.8f,adventureBranch?9f:5.3f,100+i);if(adventureBranch)TrapArt.Reserve(sideIsland.transform,Vector3.zero,3.4f);Pickup(side+Vector3.up*.9f,true);
     // Side islands become moving ferries as chapters progress: the gem detour
     // is a moving target from chapter 6 on.
     if(!adventureBranch&&(i==6||i==10||i==14||(stage>=6&&i>=4)||(stage>=9&&i==13&&count>=15))){var move=FindIsland(side);if(move){var motion=move.AddComponent<MovingIsland>();motion.Origin=move.transform.position;
      motion.Style=IslandMotionStyle.VerticalElevator;
      motion.Offset=new Vector3(0,1.8f,0);
      motion.TravelTime=3.0f;
      motion.DwellTime=2.0f;
      motion.PhaseOffset=i*3.1f+stage*1.4f;
      motion.Speed=0.65f;
      motion.AddThrusters(accent);}}}
     if(checkpoints.Contains(i)){
      Checkpoint(islandObj?islandObj.transform:null,p,width,length);
     }
    if(i>=2&&i%4==0){float hx=(i%2==0?-1:1)*(1.2f+(float)random.NextDouble()*.9f);HealPickup(p+new Vector3(hx,.6f,-1.2f+(float)random.NextDouble()*2.4f));}
      if(i>=2&&i%4==2){float ax=(i%2==0?1:-1)*(1.2f+(float)random.NextDouble()*.9f);AetherPickup(p+new Vector3(ax,.6f,-1.2f+(float)random.NextDouble()*2.4f));}
    // Temporary user playtest drops; remove this override after weapon approval.
    if(stage<=2&&i==1&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-epicPlaytest")>=0)WeaponDrop(p+new Vector3(-1.4f,.18f,-1.2f),stage==1?WeaponId.Duskblade:WeaponId.Soulreaper);
    if(i==weaponIsland)WeaponDrop(p+new Vector3((i%2==0?-2.3f:2.3f),.18f,-1.4f),weaponId);
    if(stage>=2&&!last&&(i==3||i==7)){
     BouncePad.Place(transform,p+new Vector3((i%2==0?-2.8f:2.8f),.05f,-1.8f),accent);
     Vector3 secretPos=p+new Vector3((i%2==0?-4.8f:4.8f),8.5f,1.5f);
     Island(secretPos,5.2f,5.2f,300+i,IslandArchetype.Standard);
     Pickup(secretPos+Vector3.up*.9f,true);
     Pickup(secretPos+new Vector3(-1f,.9f,0),false);
     Pickup(secretPos+new Vector3(1f,.9f,0),false);
     BreakableCrate.Place(transform,secretPos+new Vector3(0,.05f,1.2f),stone*1.3f);
    }
    if(stage>=2&&!last&&(i==5||i==9||(stage>=10&&i==12))){
     Vector3 nextP=RoutePoint(stage,Mathf.Min(i+1,count-1));
     SpeedRing.Place(transform,(p+nextP)*.5f+Vector3.up*1.5f,nextP-p,accent);
    }
    if(i>=2&&!last){int kind=(stage+i)%8;
     if(stage>=9&&i%6==2)kind=17;else if(stage>=3&&i%6==2)kind=11;else if(stage>=5&&i%5==4)kind=12;else if(stage>=6&&i%7==3)kind=13;else if(stage>=4&&i%6==5)kind=14;else if(stage>=4&&i%7==6)kind=15;else if(stage>=5&&i==7)kind=16;else if(stage>=3&&((stage+i)%8)==2)kind=18;else if(stage>=4&&((stage+i)%8)==5)kind=19;else if(stage>=4&&((stage+i)%8)==6)kind=20;
     if(world==1&&i==5)kind=25;else if(stage>=11&&i==5)kind=24;else if(stage>=5&&i==4&&(world==1||world==3))kind=23;else if(stage>=2&&i==3&&world==0)kind=22;
     if(EndgameSystem.EffectiveDifficulty(RealmGame.I?RealmGame.I.Save:null)==DifficultyTier.Ascended&&stage<=10){
      int[] ngPool={22,24,26,29,14};
      kind=ngPool[(stage+i)%ngPool.Length];
     }
     kind=ChapterAdventure.GuardKind(stage,i,kind);
     float ez=arch==IslandArchetype.TieredPlatform?-2.2f:1f;float ey=arch==IslandArchetype.TieredPlatform?1.28f:.03f;
     if(arch==IslandArchetype.SteppingStones){
      deferredEnemyKind=kind;
     }else{
      SpawnEnemy(p+new Vector3(1.8f,ey,ez),kind,false,p,width,length);
      if(deferredEnemyKind>=0){
       SpawnEnemy(p+new Vector3(-1.8f,ey,ez-1.2f),deferredEnemyKind,false,p,width,length);
       deferredEnemyKind=-1;
      }
     }
     // Arena pressure: a second patroller joins from chapter 8, pair patrols
     // on wide standard islands from chapter 12.
     int partner=ChapterAdventure.PartnerKind(stage,i);
     if(partner>=0)SpawnEnemy(p+new Vector3(-1.8f,ey,ez+.6f),partner,false,p,width,length);
     else if(stage>=8&&arch==IslandArchetype.Arena)SpawnEnemy(p+new Vector3(-1.8f,ey,ez+.6f),(kind+1)%21,false,p,width,length);
     else if(stage>=12&&arch==IslandArchetype.Standard)SpawnEnemy(p+new Vector3(-1.8f,ey,ez-1f),(kind+2)%21,false,p,width,length);
     // Difficulty ramp: chapter 1 stays trap-free; from chapter 2 the cadence
     // tightens (every 4th island â†’ every 2nd) and big islands take a second
     // trap from chapter 6 on.
      int cadence=stage>=8?2:stage>=3?3:4;
      bool isTraversable=arch!=IslandArchetype.NarrowBridge&&arch!=IslandArchetype.SteppingStones&&arch!=IslandArchetype.MovingFerry;
      if(stage>=2&&i%cadence==0&&isTraversable){
       int traps=stage>=6&&(arch==IslandArchetype.Arena||width>=10.5f)?2:1;
       // Two slots never roll the same trap type — no triple-brazier ring storms.
       var usedTypes=new List<string>();
       if(arch==IslandArchetype.Arena)usedTypes.Add(stage>=3&&i%2==1?"blade":"spike");
       bool hasRing=stage>=2&&!last&&(i==5||i==9||(stage>=10&&i==12));
       for(int t=0;t<traps;t++)PlaceTrap(islandObj?islandObj.transform:transform,width,length,usedTypes,hasRing,arch);
       // Ring takeoff reserved after trap lanes are set: rings fly above, so
       // ground traps may sit underneath, but props still keep the takeoff clear.
       if(hasRing&&islandObj)TrapArt.Reserve(islandObj.transform,new Vector3(0,.05f,length*.42f),3.2f);
      }
    }
    if(last){EndZ=p.z+4;Gate(p+new Vector3(0,0,5));
     // Late-game guardian arenas are trapped too.
     if(IsBoss&&islandObj&&stage>=7){
      CrusherPillar.Place(islandObj.transform,new Vector3(-5.5f,.05f,-3.5f),accent,stone);
      CrusherPillar.Place(islandObj.transform,new Vector3(5.5f,.05f,-3.5f),accent,stone);
      if(stage>=12){
       DartTurret.Place(islandObj.transform,new Vector3(-8f,.05f,4f),accent,stone,DartTurret.TurretKind.Lion);
       DartTurret.Place(islandObj.transform,new Vector3(8f,.05f,4f),accent,stone,DartTurret.TurretKind.Dragon);
      }else if(stage==7){
       DartTurret.Place(islandObj.transform,new Vector3(-8f,.05f,4f),accent,stone,DartTurret.TurretKind.Lion);
      }else if(stage==10){
       DartTurret.Place(islandObj.transform,new Vector3(8f,.05f,4f),accent,stone,DartTurret.TurretKind.Dragon);
      }
     }
     if(IsBoss)SpawnEnemy(p+new Vector3(0,.05f,-1),world==3?21:world+8,true,p,width,length);}
   }
    RealmScenery.Upgrade(this,realm);
    IslandSpatialMap.Clear();
    ChapterLayout.PlaceTurretsOnDeck(transform);
    InteractionClearance.MoveDesertSpikes(this,stage);
    RealmProps.SpawnGuard=Spawn;
    RealmProps.Scatter(transform,realm,random);
    // Spawn plaza: after all dressing, guarantee the first metres of the
    // chapter are physically clear â€” oversized prop colliders, crates and any
    // stray box near the spawn get removed so Aster can never be wedged in.
    Physics.SyncTransforms();
    foreach(var col in Physics.OverlapSphere(Spawn+Vector3.up*.4f,2.1f,~0,QueryTriggerInteraction.Ignore)){
     Transform root=col.transform;
     while(root&&root!=transform&&!ChapterLayout.IsProp(root))root=root.parent;
     if(root&&root!=transform&&ChapterLayout.IsProp(root)){
      root.gameObject.SetActive(false);Object.Destroy(root.gameObject);
     }
    }
      // Settle pass: snap clear outlier props straight onto the deck, either
      // direction within tolerance. Planted bases and deep pits are untouched.
      RealmProps.SettleProps(transform);
      ChapterLayout.GroundTraps(transform);
      // Final arbiter: remove anything deeply overlapping a trap footprint, by
      // real positions (not reservations) â€” backstop for every placement path.
      ResolveOverlaps();
      ChapterLayout.SettleEnemies(transform);
      ChapterLayout.Clean(transform);
      InteractionClearance.Clear(this,stage);
      ChapterBlueprints.BuildSetPiece(this,stage);
      if(stage>=2&&PuzzleSlots.Count>0){
       int slotIdx=stage%PuzzleSlots.Count;
       var slot=PuzzleSlots[slotIdx];
       if(ExpansionChapter.EnabledFor(stage)&&slot.index==4&&PuzzleSlots.Count>1)slot=PuzzleSlots[(slotIdx+1)%PuzzleSlots.Count];
       if(!ExpansionChapter.EnabledFor(stage)||slot.index!=4){
        Vector3 barrelSpot=NudgeSpot(slot.island,new Vector3(slot.width*.28f,.05f,-slot.length*.24f),1.2f,slot.width,slot.length);
        if(TrapArt.IsClear(slot.island,barrelSpot,1.1f))ExplosiveBarrel.Place(slot.island,barrelSpot);
       }
      }
     }
   GameObject FindIsland(Vector3 p){
    if(Physics.Raycast(p+Vector3.up*6f,Vector3.down,out var rh,14f,~0,QueryTriggerInteraction.Ignore)){
     Transform t=rh.transform;
     while(t!=null&&t.parent!=transform)t=t.parent;
     if(t!=null&&t.name=="Island")return t.gameObject;
    }
    float best=float.MaxValue;GameObject found=null;
    foreach(Transform t in transform){
     if(t.name!="Island")continue;
     float d=(new Vector2(t.position.x-p.x,t.position.z-p.z)).sqrMagnitude;
     if(d<best&&d<100f){best=d;found=t.gameObject;}
    }
    return found;
   }
  // Route point for island i: the authored arrays cover the original chapter
  // length; longer chapters (difficulty pass) continue with a gentle serpentine
  // that keeps the weave feel and a low-glide elevation into the gate.
  Vector3 RoutePoint(int stage,int i){
   var xs=RouteX[stage-1];var ys=RouteY[stage-1];
   if(i<xs.Length)return new Vector3(xs[i],ys[Mathf.Min(i,ys.Length-1)],i*10f);
   int n=i-xs.Length+1;
   float x=(n%2==0?1f:-1f)*(1.6f+(n%3));
   float y=ys[ys.Length-1]+Mathf.Sin(n*1.7f)*1.1f;
   return new Vector3(x,y,i*10f);
  }
  // Stage-gated trap picker: new traps join the pool as chapters progress
  // (wind 3+, crusher 4+, turret 5+, boulder 6+), with realm flavour â€” geysers
  // dominate Emberfall, saws the Dunes, spikes the Frozen Peaks.
   void PlaceTrap(Transform island,float width,float length,List<string> usedTypes,bool hasSpeedRing=false,IslandArchetype arch=IslandArchetype.Standard){
    var pool=new List<string>{"turret","spike","saw"};
    pool.Add("turret");
    if(realm==1)pool.Add("turret");
    if(realm==2)pool.Add("turret");
    if(realm==3)pool.Insert(0,"geyser");else if(level>=5)pool.Add("geyser");
    if(realm==1)pool.Add("saw");
    if(level>=4)pool.Add("crusher");
    if(level>=6)pool.Add("boulder");
    // Tripo-model traps (Round 10): realm-weighted elemental hazards.
     if(level>=7)pool.Add("brazier");
     if(realm==2||(level>=8&&realm==0))pool.Add("totem");
     if(level>=9)pool.Add("serpent");
     if(realm==2)pool.Add("totem");
     if(realm==1){pool.Add("serpent");pool.Add("brazier");}
     if(realm==3)pool.Add("brazier");
     // Round 12 rhythm traps: jump the swinging fire chain (3+) and the sweeping arcane beam (6+).
     if(level>=3&&arch!=IslandArchetype.TieredPlatform){pool.Add("firebar");if(realm==1||realm==3)pool.Add("firebar");}
     if(level>=6&&arch!=IslandArchetype.TieredPlatform){pool.Add("laser");if(realm==2)pool.Add("laser");}
     if(hasSpeedRing)pool.RemoveAll(t=>t=="boulder");
    string pick=null;
    // Round 12: every chapter shows its new rhythm trap at least once (first trapped islands get it).
    bool firstSlot=usedTypes.Count<=(arch==IslandArchetype.Arena?1:0)&&arch!=IslandArchetype.TieredPlatform;
    if(firstSlot&&level>=3&&!placedFireBar)pick="firebar";
    else if(firstSlot&&level>=6&&!placedLaser)pick="laser";
    for(int attempt=0;attempt<8&&pick==null;attempt++){
     var candidate=pool[(random.Next(pool.Count)+attempt)%pool.Count];
     if(!usedTypes.Contains(candidate))pick=candidate;
    }
     if(pick==null)pick=pool[random.Next(pool.Count)];
     // "thorn" is the realm-flavored extra hazard: route it through the vetted
     // pool cases (saw/geyser/spike all steer clear of other traps) instead of
     // the unvetted Hazard lane. Realm 0 keeps procedural thorn spikes.
     if(pick=="thorn")pick=realm==3?"geyser":realm==1?"saw":realm==2?"spike":"thorn";
     usedTypes.Add(pick);
     Vector3 lane=arch==IslandArchetype.TieredPlatform?new Vector3(0f,.08f,length*.3f):new Vector3(-.8f,.08f,1f);
     switch(pick){
      case "crusher":{Vector3 spot=NudgeSpot(island,new Vector3((usedTypes.Count>1?1f:-1f)*width*.26f,.05f,0),2.2f,width,length);CrusherPillar.Place(island,spot,accent,stone);break;}
      case "turret":{Vector3 spot=NudgeSpot(island,new Vector3((usedTypes.Count>1?1f:-1f)*width*.34f,.05f,length*.3f),1.3f,width,length);var tk=realm==1?DartTurret.TurretKind.Lion:(realm==2?DartTurret.TurretKind.Dragon:(realm==3?(level%2==0?DartTurret.TurretKind.Dragon:DartTurret.TurretKind.Lion):(level>=6?DartTurret.TurretKind.Lion:DartTurret.TurretKind.Stone)));DartTurret.Place(island,spot,accent,stone,tk);break;}
     case "boulder":{
      Vector3 bp=new Vector3(0,.05f,length*.42f);
      // The boulder rolls down the middle; sidestep it when the lane is
      // reserved (arena blade disc) so it doesn't grind through another trap.
      if(!TrapArt.IsClear(island,new Vector3(bp.x,.05f,0),2.4f))
       bp.x=Mathf.Min(2.6f,width*.5f-1.2f);
      // Walk the whole roll lane: sidestep once when it crosses a reserved
      // rail, else skip the boulder â€” a roll through a saw track reads broken.
      if(!RollLaneClear(island,bp,new Vector3(0,0,-1))){
       float altX=Mathf.Min(2.6f,width*.5f-1.2f);
       Vector3 bp2=new Vector3(bp.x>=0f?-altX:altX,bp.y,bp.z);
       if(RollLaneClear(island,bp2,new Vector3(0,0,-1)))bp=bp2;
       else break;
      }
      RollingBoulder.Place(island,bp,new Vector3(0,0,-1),accent,stone);break;}
      case "brazier":{Vector3 spot=NudgeSpot(island,new Vector3((usedTypes.Count>1?-1f:1f)*width*.20f,.12f,0),1.6f,width,length);FlameBrazier.Place(island,spot,accent,stone);break;}
      case "totem":{Vector3 spot=NudgeSpot(island,new Vector3((usedTypes.Count>1?-1f:1f)*width*.22f,.12f,length*.16f),1.5f,width,length);FrostTotem.Place(island,spot,accent,stone);break;}
      case "serpent":{Vector3 spot=NudgeSpot(island,new Vector3((usedTypes.Count>1?1f:-1f)*width*.24f,.12f,length*.20f),1.4f,width,length);SerpentStatue.Place(island,spot,accent,stone);break;}
      case "wind":{Vector3 spot=NudgeSpot(island,new Vector3((usedTypes.Count>1?1f:-1f)*width*.22f,.08f,0),1.6f,width,length);WindVent.Place(island,spot,new Vector3(usedTypes.Count>1?1f:-1f,0,0),accent);break;}
      case "firebar":{if(WideSpot(island,width,length,new Vector3((usedTypes.Count>1?-1f:1f)*width*.1f,.05f,length*.06f),1.6f,out var spot)){FireBar.Place(island,spot,accent,level,random);placedFireBar=true;}break;}
      case "laser":{if(WideSpot(island,width,length,new Vector3((usedTypes.Count>1?1f:-1f)*width*.14f,.05f,-length*.08f),1.5f,out var spot)){ArcaneLaser.Place(island,spot,accent,level,Mathf.Min(width,length)*.4f,random);placedLaser=true;}break;}
     case "geyser":{
      Vector3 gp=new Vector3(usedTypes.Count>1?.8f:-.8f,.08f,1f);float maxZ=length*.5f-1.2f;
      for(int n=0;n<3&&!TrapArt.IsClear(island,gp,1.5f);n++){
       float nz=Mathf.Clamp(gp.z+(gp.z>=0f?2f:-2f),-maxZ,maxZ);
       if(Mathf.Abs(nz-gp.z)<.01f)break;
       gp.z=nz;
      }
      FireGeyser.Place(island,gp,accent);break;}
     case "saw":{
      // Try candidate lanes both directions (the greedy +z walk can climb
      // straight into another trap); skip rather than overlap when none fit.
      float maxZ=length*.5f-.9f;
      float[] candZ={1f,-.7f,2.7f,-2.4f,4.4f,-4.1f};
      foreach(float cz in candZ){
       float z=Mathf.Clamp(cz,-maxZ,maxZ);
       Vector3 ca=new Vector3(lane.x-2.6f,lane.y,z),cb=new Vector3(lane.x+2.6f,lane.y,z);
       if(RailClear(island,ca,cb)){SawTrap.Place(island,ca,cb,accent);break;}
      }
      break;}
     case "spike":{
      Vector3 sp=lane;float maxZ=length*.5f-1.2f;
      for(int n=0;n<3&&!TrapArt.IsClear(island,sp,1.6f);n++){
       float nz=Mathf.Clamp(sp.z+(sp.z>=0f?2f:-2f),-maxZ,maxZ);
       if(Mathf.Abs(nz-sp.z)<.01f)break;
       sp.z=nz;
      }
      SpikeTrap.Place(island,sp,accent);break;}
     default:{Vector3 tp=NudgeSpot(island,lane,1f,width,length);Hazard(island,tp,0);break;}
    }
   }
   // Whole-segment clearance for the saw rail: sample along its length so no
   // part of the track crosses a reserved trap footprint.
   bool RailClear(Transform island,Vector3 a,Vector3 b){
    for(int k=0;k<=4;k++)if(!TrapArt.IsClear(island,Vector3.Lerp(a,b,k/4f),1f))return false;
    return true;
   }
   // Roll-lane clearance for the boulder's 10 m downhill run.
   bool RollLaneClear(Transform island,Vector3 start,Vector3 dir){
    for(int k=0;k<=5;k++)if(!TrapArt.IsClear(island,start+dir*(k*2f),1.2f))return false;
    return true;
   }
   // Nudge a trap spot until it clears reserved footprints, clamped to deck.
   // Candidates spiral out so a crowded island still finds a flank.
   static readonly Vector2[] NudgeCand={new Vector2(1.6f,0),new Vector2(-1.6f,0),new Vector2(2.6f,1.8f),new Vector2(-2.6f,-1.8f),new Vector2(3.4f,0),new Vector2(-3.4f,0),new Vector2(0,2.6f),new Vector2(0,-2.6f)};
   // Round 12 rhythm traps need room to swing: scan the whole deck for the free spot nearest the wanted one.
   bool WideSpot(Transform island,float width,float length,Vector3 desired,float radius,out Vector3 spot){
    spot=desired;float best=float.MaxValue;bool found=false;
    for(float x=-width*.5f+1.4f;x<=width*.5f-1.4f+.01f;x+=.5f)for(float z=-length*.5f+1.4f;z<=length*.5f-1.4f+.01f;z+=.5f){
     var c=new Vector3(x,desired.y,z);if(!TrapArt.IsClear(island,c,radius))continue;
     float d=(c-desired).sqrMagnitude;if(d<best){best=d;spot=c;found=true;}
    }
    return found;
   }
   Vector3 NudgeSpot(Transform island,Vector3 spot,float radius,float width,float length){
    if(TrapArt.IsClear(island,spot,radius))return spot;
    foreach(var o in NudgeCand){
     Vector3 cand=spot+new Vector3(o.x,0,o.y);
     cand.x=Mathf.Clamp(cand.x,-width*.5f+1.8f,width*.5f-1.8f);
     cand.z=Mathf.Clamp(cand.z,-length*.5f+1.8f,length*.5f-1.8f);
     if(TrapArt.IsClear(island,cand,radius))return cand;
    }
    return spot;
   }
   struct TrapFoot{public GameObject go;public Transform island;public Vector3 pos;public float r;public bool seg;public Vector3 a,b;public float hw;}
   static Transform IslandOf(Transform t){while(t!=null){if(t.name=="Island")return t;t=t.parent;}return null;}
   static float D2(Vector3 x,Vector3 z){x.y=0;z.y=0;return Vector3.Distance(x,z);}
   static float SegD(Vector3 a,Vector3 b,Vector3 p){
    Vector3 ab=b-a;float t=ab.sqrMagnitude>1e-6f?Mathf.Clamp01(Vector3.Dot(p-a,ab)/ab.sqrMagnitude):0f;
    return D2(a+ab*t,p);
   }
   static float FootGap(TrapFoot A,TrapFoot B){
    if(A.seg&&B.seg){float best=float.MaxValue;for(int k=0;k<=6;k++){Vector3 p=A.a+(A.b-A.a)*(k/6f);float d=SegD(B.a,B.b,p);if(d<best)best=d;}return best-A.hw-B.hw;}
    if(A.seg)return SegD(A.a,A.b,B.pos)-A.hw-B.r;
    if(B.seg)return SegD(B.a,B.b,A.pos)-B.hw-A.r;
    return D2(A.pos,B.pos)-A.r-B.r;
   }
   void CollectTrap<T>(System.Collections.Generic.List<TrapFoot> o,bool seg,float r) where T:Component{
    foreach(var c in FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(!c.transform.IsChildOf(transform))continue;
     var f=new TrapFoot{go=c.gameObject,island=IslandOf(c.transform),pos=c.transform.position,r=r,seg=false};
     if(c is DartTurret turret)f.r=turret.PlacementRadius;
     if(seg){
      if(typeof(T)==typeof(RollingBoulder)){f.a=f.pos;f.b=f.pos+new Vector3(0,0,-11f);f.hw=1.1f;}
      else{
       var col=c.GetComponent<BoxCollider>();
       float half=col?col.size.x*.5f:2.6f;
       f.a=f.pos-c.transform.right*half;f.b=f.pos+c.transform.right*half;f.hw=typeof(T)==typeof(SawTrap)?.7f:.9f;
      }
      f.seg=true;
     }
     o.Add(f);
    }
   }
   // Final arbiter: destroy the smaller side of any deeply-overlapping pair
   // (traps) and any prop buried inside a trap footprint. Build-time only, so
   // DestroyImmediate is safe in live game and headless batch alike.
   void ResolveOverlaps(){
    var traps=new System.Collections.Generic.List<TrapFoot>();
    CollectTrap<SawTrap>(traps,true,0f);
    CollectTrap<FloorBladeTrap>(traps,false,1.15f);
    CollectTrap<SpikeTrap>(traps,false,1.05f);
    CollectTrap<PendulumTrap>(traps,true,0f);
    CollectTrap<FireGeyser>(traps,false,1f);
    CollectTrap<CrusherPillar>(traps,false,1.3f);
    CollectTrap<DartTurret>(traps,false,.8f);
    CollectTrap<RollingBoulder>(traps,true,0f);
    CollectTrap<WindVent>(traps,false,1f);
    CollectTrap<FlameBrazier>(traps,false,.9f);
    CollectTrap<FrostTotem>(traps,false,1.5f);
    CollectTrap<SerpentStatue>(traps,false,1f);
    CollectTrap<FireBar>(traps,false,1.5f);
    CollectTrap<ArcaneLaser>(traps,false,1.5f);
    for(int i=0;i<traps.Count;i++)for(int j=i+1;j<traps.Count;j++){
     var A=traps[i];var B=traps[j];
     if(!A.go||!B.go||!A.island||!B.island||A.island!=B.island)continue;
     if(FootGap(A,B)<0f){
      float sa=A.seg?A.hw:A.r,sb=B.seg?B.hw:B.r;
      var victim=sa<=sb?A:B;var other=sa<=sb?B:A;
      Debug.Log("ResolveOverlaps: removing "+victim.go.name+" overlapping "+other.go.name+" on island "+victim.island.GetSiblingIndex());
      // Drop its reserve circles too so later checks don't see a ghost.
      Vector3 vlocal=victim.island.InverseTransformPoint(victim.pos);
      Transform visl=victim.island;
      TrapArt.Reserved.RemoveAll(s=>s.island&&s.island==visl&&Vector3.Distance(s.local,vlocal)<.6f);
      Object.DestroyImmediate(victim.go);
      if(sa<=sb)traps[i]=new TrapFoot{go=null};else traps[j]=new TrapFoot{go=null};
     }
    }
    foreach(Transform island in transform){
     if(island.name!="Island")continue;
     var victims=new System.Collections.Generic.List<GameObject>();
     foreach(Transform c in island){
      if(!c.name.StartsWith("Prop ")&&!c.name.StartsWith("Breakable")&&!c.name.StartsWith("Pushable"))continue;
      var r=c.GetComponentInChildren<Renderer>();if(!r)continue;
      Bounds b=r.bounds;foreach(var r2 in c.GetComponentsInChildren<Renderer>())b.Encapsulate(r2.bounds);
      float pr=Mathf.Max(.3f,Mathf.Max(b.size.x,b.size.z)*.5f);
      foreach(var t in traps){
       if(!t.go||t.island!=island)continue;
       float gap=t.seg?SegD(t.a,t.b,b.center)-t.hw-pr:D2(t.pos,b.center)-t.r-pr;
       if(gap<0f){victims.Add(c.gameObject);break;}
      }
     }
     foreach(var v in victims){
      Debug.Log("ResolveOverlaps: removing "+v.name+" inside a trap footprint on island "+island.GetSiblingIndex());
      Object.DestroyImmediate(v);
     }
    }
   }
     GameObject DressIslandVisual(Transform root,IslandArchetype archetype,float width,float length,int index,bool isBoss){
      if(realm>3)return null;
      string prefix=realm==3?"R3_":realm==2?"R2_":realm==1?"R1_":"";
      string modelName=null;Vector3 baseDim=Vector3.one;
      if(archetype==IslandArchetype.Arena){
       modelName=prefix+"Island_Arena";baseDim=isBoss?new Vector3(19f,1f,15f):new Vector3(13.5f,1f,13f);
      }else if(archetype==IslandArchetype.NarrowBridge){
       modelName=prefix+"Island_Bridge";baseDim=new Vector3(4.2f,1f,14f);
      }else if(archetype==IslandArchetype.TieredPlatform){
       modelName=prefix+"Island_Tiered";baseDim=new Vector3(10.5f,1f,10f);
      }else if(archetype==IslandArchetype.MovingFerry){
       modelName=prefix+"Island_Ferry";baseDim=new Vector3(6f,1f,6f);
      }else if(index>=100){
       modelName=prefix+"Island_Small";baseDim=new Vector3(5.2f,1f,5.2f);
      }else{
       if(index%2==0){modelName=prefix+"Island_Plateau";baseDim=new Vector3(9f,1f,8.3f);}
       else{modelName=prefix+"Island_Meadow";baseDim=new Vector3(9f,1f,9f);}
      }
      var prefab=Resources.Load<GameObject>("Islands/"+modelName);
      if(!prefab)return null;
      var go=Instantiate(prefab,root,false);
      go.name="IslandMeshVisual";
      go.transform.localPosition=new Vector3(0,.02f,0);
      go.transform.localRotation=Quaternion.identity;
      go.transform.localScale=new Vector3(width/baseDim.x,1f,length/baseDim.z);
      var tex=Resources.Load<Texture2D>("Islands/Textures/"+modelName+"_basecolor");
      if(tex){
       var mat=new Material(Shader.Find("Standard")){name=modelName+"_Mat"};
       mat.mainTexture=tex;mat.SetFloat("_Glossiness",.25f);
       foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=mat;
      }
      foreach(var mf in go.GetComponentsInChildren<MeshFilter>()){
       if(mf&&mf.sharedMesh&&mf.sharedMesh.vertexCount>0&&!mf.GetComponent<Collider>()){
        var mc=mf.gameObject.AddComponent<MeshCollider>();
        mc.sharedMesh=mf.sharedMesh;
       }
      }
      return go;
     }
     GameObject Island(Vector3 pos,float width,float length,int index,IslandArchetype archetype=IslandArchetype.Standard,bool isBoss=false){
      var root=new GameObject("Island");root.transform.SetParent(transform);root.transform.position=pos;
      if(isBoss)new GameObject("BossArenaMarker").transform.SetParent(root.transform,false);
       if(archetype==IslandArchetype.SteppingStones){
        Vector3[] stepOffsets=new[]{new Vector3(-2.2f,0,-3.4f),new Vector3(2.1f,.3f,0),new Vector3(-1.8f,.15f,3.4f)};
         string stepModel=realm==3?"Islands/R3_Island_SteppingStone":realm==2?"Islands/R2_Island_SteppingStone":realm==1?"Islands/R1_Island_SteppingStone":realm==0?"Islands/Island_SteppingStone":null;
         var stepPrefab=stepModel!=null?Resources.Load<GameObject>(stepModel):null;
         string stepTexPath=realm==3?"Islands/Textures/R3_Island_SteppingStone_basecolor":realm==2?"Islands/Textures/R2_Island_SteppingStone_basecolor":realm==1?"Islands/Textures/R1_Island_SteppingStone_basecolor":realm==0?"Islands/Textures/Island_SteppingStone_basecolor":null;
        var stepTex=stepTexPath!=null?Resources.Load<Texture2D>(stepTexPath):null;
       Material stepMat=null;
       if(stepTex){stepMat=new Material(Shader.Find("Standard")){name="StepStone_Mat"};stepMat.mainTexture=stepTex;stepMat.SetFloat("_Glossiness",.25f);}
       for(int k=0;k<stepOffsets.Length;k++){
        Vector3 stoneWorldPos=pos+stepOffsets[k];
        if(k==1){
         var crumbleRoot=new GameObject("CrumblingPlatform");
         crumbleRoot.transform.SetParent(root.transform,false);
         crumbleRoot.transform.position=stoneWorldPos;
         var magmaPrefab=Resources.Load<GameObject>("Props/MagmaPlatform");
         if(magmaPrefab){
          var mp=Instantiate(magmaPrefab,crumbleRoot.transform,false);
          mp.name="MagmaPlatformVisual";
          mp.transform.localPosition=Vector3.zero;
          mp.transform.localScale=new Vector3(.9f,.9f,.9f);
          var mTex=Resources.Load<Texture2D>("Props/Textures/MagmaPlatform_basecolor");
          if(mTex){
           var mmat=new Material(Shader.Find("Standard")){name="MagmaPlat_Mat"};
           mmat.mainTexture=mTex;mmat.SetFloat("_Glossiness",.25f);
           foreach(var r in mp.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=mmat;
          }
         }else{
          Art.Shape("CrumbleSlab",PrimitiveType.Cube,new Vector3(0,-.3f,0),new Vector3(4f,.6f,4f),stone,crumbleRoot.transform,true);
         }
         var crumbleBase=crumbleRoot.AddComponent<BoxCollider>();
         crumbleBase.size=new Vector3(4.5f,.4f,4.5f);
         crumbleBase.center=new Vector3(0,-.2f,0);
         CrumblePlatform.Attach(crumbleRoot);
         var motion=crumbleRoot.AddComponent<MovingIsland>();
         motion.Origin=stoneWorldPos;
         motion.Style=IslandMotionStyle.VerticalElevator;
         motion.Offset=new Vector3(0,1.1f,0);
         motion.PhaseOffset=k*2.5f+index*1.1f;
         motion.Speed=0.8f;
         continue;
        }
        var stepRoot=new GameObject("StepRoot_"+k);
        stepRoot.transform.SetParent(root.transform,false);
        stepRoot.transform.position=stoneWorldPos;

        var solidBase=stepRoot.AddComponent<BoxCollider>();
        solidBase.size=new Vector3(3.8f,.6f,3.8f);
        solidBase.center=new Vector3(0,-.30f,0);

        var sp=Art.Shape("StepPillar",PrimitiveType.Cylinder,new Vector3(0,-.6f,0),new Vector3(3.4f,1.2f,3.4f),stone,stepRoot.transform,false);
        var ss=Art.Shape("StepSurface",PrimitiveType.Cylinder,Vector3.zero,new Vector3(3.5f,.12f,3.5f),top,stepRoot.transform,false);
        if(stepPrefab){
         var spr=sp.GetComponent<Renderer>();if(spr)spr.enabled=false;
         var ssr=ss.GetComponent<Renderer>();if(ssr)ssr.enabled=false;
         var stepObj=Instantiate(stepPrefab,stepRoot.transform,false);
         stepObj.name="StepVisual_"+k;
         stepObj.transform.localPosition=Vector3.zero;
         stepObj.transform.localScale=Vector3.one;
         if(stepMat)foreach(var r in stepObj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=stepMat;
         foreach(var mf in stepObj.GetComponentsInChildren<MeshFilter>()){
          if(mf&&mf.sharedMesh&&mf.sharedMesh.vertexCount>0&&!mf.GetComponent<Collider>()){
           var mc=mf.gameObject.AddComponent<MeshCollider>();
           mc.sharedMesh=mf.sharedMesh;
          }
         }
        }
        var motion2=stepRoot.AddComponent<MovingIsland>();
        motion2.Origin=stoneWorldPos;
        motion2.Style=k==0?IslandMotionStyle.PingPongDwell:IslandMotionStyle.PendulumSway;
        motion2.Offset=k==0?new Vector3(1.3f,0,0):new Vector3(-1.3f,0.7f,0);
        motion2.PhaseOffset=k*2.5f+index*1.1f;
        motion2.Speed=0.8f;
       }
       return root;
      }
     // 1. Walkable solid stone base
     var solid=Art.Shape("Walkable stone",PrimitiveType.Cube,new Vector3(0,-.92f,0),new Vector3(width,1.7f,length),stone,root.transform,true);
     // 2. Realm terrain surface with slight border reveal
     var surf=Art.Shape("Realm surface",PrimitiveType.Cube,new Vector3(0,.02f,0),new Vector3(width+.08f,.16f,length+.08f),top,root.transform);
     var visual=DressIslandVisual(root.transform,archetype,width,length,index,isBoss);
     if(visual!=null){
      var sr=solid.GetComponent<Renderer>();if(sr)sr.enabled=false;
      var surfr=surf.GetComponent<Renderer>();if(surfr)surfr.enabled=false;
     }else{
      // 3. Beveled outer stone curb trim
      Art.Shape("CurbNorth",PrimitiveType.Cube,new Vector3(0,.08f,length*.5f),new Vector3(width+.25f,.14f,.25f),stone*1.25f,root.transform);
      Art.Shape("CurbSouth",PrimitiveType.Cube,new Vector3(0,.08f,-length*.5f),new Vector3(width+.25f,.14f,.25f),stone*1.25f,root.transform);
      Art.Shape("CurbEast",PrimitiveType.Cube,new Vector3(width*.5f,.08f,0),new Vector3(.25f,.14f,length+.25f),stone*1.25f,root.transform);
      Art.Shape("CurbWest",PrimitiveType.Cube,new Vector3(-width*.5f,.08f,0),new Vector3(.25f,.14f,length+.25f),stone*1.25f,root.transform);
      // 4. Tiered rocky underside (shelf + tapered keel)
      var shelf=Art.Shape("CliffShelf",PrimitiveType.Cube,new Vector3(0,-2.1f,0),new Vector3(width*.82f,1.6f,length*.82f),stone*.85f,root.transform);
      shelf.transform.localRotation=Quaternion.Euler(0,4,3);
      var keel=Art.Shape("RockKeel",PrimitiveType.Cube,new Vector3(0,-3.6f,0),new Vector3(width*.52f,2.6f,length*.52f),stone*.7f,root.transform);
      keel.transform.localRotation=Quaternion.Euler(0,14,7);
      // 5. Floating keystone fragment
      var keystone=Art.Shape("FloatingKeystone",PrimitiveType.Cube,new Vector3(Mathf.Sin(index)*1.2f,-5.2f,Mathf.Cos(index)*1.2f),new Vector3(1.1f,1.3f,1.1f),stone*.65f,root.transform);
      keystone.transform.localRotation=Quaternion.Euler(20,index*35,15);
     }
     if(archetype==IslandArchetype.Arena){
      if(visual==null){
       for(int sx=-1;sx<=1;sx+=2){
        for(int sz=-1;sz<=1;sz+=2){
         Art.Shape("ArenaPillar",PrimitiveType.Cube,new Vector3(sx*5.2f,1.8f,sz*5.2f),new Vector3(.85f,3.6f,.85f),stone*1.2f,root.transform);
         Art.Crystal(new Vector3(sx*5.2f,3.8f,sz*5.2f),.5f,accent,root.transform);
        }
       }
      }
      BreakableCrate.Place(root.transform,new Vector3(-4.2f,.05f,4f),stone*1.3f);
      BreakableCrate.Place(root.transform,new Vector3(4.2f,.05f,4f),stone*1.3f,true);
      if(level>=3&&index%2==1)FloorBladeTrap.Place(root.transform,new Vector3(0,.05f,0),accent);
      else SpikeTrap.Place(root.transform,new Vector3(0,.05f,0),accent);
     }else if(archetype==IslandArchetype.NarrowBridge){
      PendulumTrap.Place(root.transform,new Vector3(0,.05f,0),width,accent);
     }else if(archetype==IslandArchetype.TieredPlatform){
      var ut=Art.Shape("UpperTerrace",PrimitiveType.Cube,new Vector3(-.84f,.20f,-2.55f),new Vector3(8.50f,2.20f,4.90f),stone,root.transform,true);
      var utRight=Art.Shape("UpperTerraceRight",PrimitiveType.Cube,new Vector3(3.48f,.08f,-2.90f),new Vector3(3.35f,2.20f,3.80f),stone,root.transform,true);
      var ramp=Art.Shape("StairRamp",PrimitiveType.Cube,new Vector3(0,.51f,.55f),new Vector3(3.90f,.40f,1.98f),stone*1.15f,root.transform,true);
      ramp.transform.localRotation=Quaternion.Euler(38.43f,0,0);
      var wallLeft=Art.Shape("StairWallLeft",PrimitiveType.Cube,new Vector3(-3.45f,.18f,-.20f),new Vector3(3.10f,2.20f,2.00f),stone,root.transform,true);
      var wallRight=Art.Shape("StairWallRight",PrimitiveType.Cube,new Vector3(3.53f,-.10f,-.10f),new Vector3(3.25f,1.60f,2.20f),stone,root.transform,true);
      var ts=Art.Shape("TerraceSurface",PrimitiveType.Cube,new Vector3(-.84f,1.35f,-2.55f),new Vector3(8.55f,.12f,4.95f),top,root.transform);
      if(visual!=null){
       var ur=ut.GetComponent<Renderer>();if(ur)ur.enabled=false;
       var urr=utRight.GetComponent<Renderer>();if(urr)urr.enabled=false;
       var rr=ramp.GetComponent<Renderer>();if(rr)rr.enabled=false;
       var wlr=wallLeft.GetComponent<Renderer>();if(wlr)wlr.enabled=false;
       var wrr=wallRight.GetComponent<Renderer>();if(wrr)wrr.enabled=false;
       var tr=ts.GetComponent<Renderer>();if(tr)tr.enabled=false;
      }
     }else if(archetype==IslandArchetype.MovingFerry){
      if(visual==null){
       var crystalPrefab=Resources.Load<GameObject>("Props/CrystalPlatform");
       var skullPrefab=Resources.Load<GameObject>("Props/Platform_Skull_01");
       if(index%2==0&&crystalPrefab){
        var cObj=Instantiate(crystalPrefab,root.transform,false);
        cObj.name="CrystalPlatformVisual";cObj.transform.localPosition=Vector3.up*.02f;
        cObj.transform.localScale=new Vector3(width/5.8f,1f,length/5.8f);
        var cTex=Resources.Load<Texture2D>("Props/Textures/CrystalPlatform_basecolor");
        if(cTex){
         var cmat=new Material(Shader.Find("Standard")){name="CrystalPlat_Mat"};
         cmat.mainTexture=cTex;cmat.SetFloat("_Glossiness",.35f);
         foreach(var r in cObj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=cmat;
        }
       }else if(skullPrefab){
        var skullObj=Instantiate(skullPrefab,root.transform,false);
        skullObj.name="SkullPlatformVisual";
        skullObj.transform.localPosition=new Vector3(0,-.15f,0);
        skullObj.transform.localRotation=Quaternion.Euler(-90,0,0);
        skullObj.transform.localScale=new Vector3(width/3.1f,length/3.1f,1.8f);
        var skullTex=Resources.Load<Texture2D>("Props/Textures/Platform_Skull_basecolor");
        if(skullTex){
         var smat=new Material(Shader.Find("Standard")){name="SkullPlat_Mat",color=stone*1.2f};
         smat.mainTexture=skullTex;smat.SetFloat("_Glossiness",.3f);
         foreach(var r in skullObj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=smat;
        }
       }
      }
      var motion=root.AddComponent<MovingIsland>();
      motion.Origin=pos;
      motion.Offset=new Vector3((index%2==0?1:-1)*3.8f,0,0);
      motion.Style=IslandMotionStyle.PingPongDwell;
      motion.Speed=1.35f;motion.DwellTime=1.2f;
      motion.AddThrusters(accent);
     }else{
     // 6. Perimeter decor & ancient runes
     if(visual==null){
      for(int side=-1;side<=1;side+=2){
       if(width<7)break;
       for(int n=0;n<2;n++){
        Vector3 p=new Vector3(side*(width*.5f-.85f),0,(n==0?-1:1)*(length*.5f-.95f));
        Decor(p,root.transform,index+n);
       }
      }
     }
    }
    Physics.SyncTransforms();
    // Deck normalization: the FBX island meshes carry their own terrain
    // relief, so the walkable surface can sit metres away from the route
    // anchor â€” shift the whole island so the surface under its center matches
    // the route deck. Everything route-anchored (spawn, pickups, checkpoints,
    // enemies, shrines) then lands correctly on every island.
    if(Physics.Raycast(root.transform.position+Vector3.up*18f,Vector3.down,out var deckHit,40f,~0,QueryTriggerInteraction.Ignore)&&deckHit.normal.y>.55f){
     float deckDelta=(pos.y+.02f)-deckHit.point.y;
     if(Mathf.Abs(deckDelta)>.05f&&Mathf.Abs(deckDelta)<20f){
      root.transform.position+=Vector3.up*deckDelta;
      var mi=root.GetComponent<MovingIsland>();if(mi)mi.Origin=root.transform.position;
     }
    }
    Physics.SyncTransforms();
    return root;
   }
  void Decor(Vector3 p,Transform parent,int seed){
   if(realm==0){
    Art.Shape("Ancient trunk",PrimitiveType.Cylinder,p+Vector3.up*1.6f,new Vector3(.42f,1.8f,.42f),new Color(.24f,.18f,.14f),parent);
    for(int i=0;i<3;i++)Art.Shape("Foliage",PrimitiveType.Sphere,p+new Vector3(Mathf.Sin(i*2)*.45f,2.7f+i*.6f,Mathf.Cos(i*2)*.35f),new Vector3(2.2f,1.9f,2.2f),top*(1.2f+i*.12f),parent);
    Art.Shape("MossyCairn",PrimitiveType.Cube,p+new Vector3(.4f,.2f,-.3f),new Vector3(.45f,.4f,.45f),stone*1.2f,parent);
   }else if(realm==1){
    Art.Shape("Ruined pillar",PrimitiveType.Cube,p+Vector3.up*1.4f,new Vector3(.72f,2.8f,.72f),top*1.2f,parent);
    Art.Shape("Pillar crown",PrimitiveType.Cube,p+Vector3.up*2.85f,new Vector3(1.2f,.28f,1.2f),accent*.85f,parent);
    var shard=Art.Shape("PillarFragment",PrimitiveType.Cube,p+new Vector3(.45f,.25f,.35f),new Vector3(.45f,.5f,.4f),top*.9f,parent);
    shard.transform.localRotation=Quaternion.Euler(15,35,10);
   }else if(realm==2){
    var g=Art.Crystal(p+Vector3.up*1.2f,1.25f,accent,parent);g.transform.localScale=new Vector3(.65f,1.85f,.65f);
    Art.Shape("IceShard",PrimitiveType.Cube,p+new Vector3(-.35f,.35f,.25f),new Vector3(.3f,.7f,.3f),Color.Lerp(accent,Color.white,.4f),parent);
   }else{
    var g=Art.Crystal(p+Vector3.up*1.2f,1.25f,accent,parent);g.transform.localScale=new Vector3(.75f,2.1f,.75f);
    Art.Shape("EmberHotStone",PrimitiveType.Cube,p+new Vector3(.4f,.3f,-.2f),new Vector3(.5f,.5f,.5f),top*1.35f,parent);
   }
  }
  void Pickup(Vector3 position,bool gem){
    // Route pickups count toward the chapter totals (enemy loot drops are a
    // bonus on top and stay out of the denominator).
    if(RealmGame.I!=null){if(gem)RealmGame.I.GemsTotal++;else RealmGame.I.CoinsTotal++;}
    Physics.SyncTransforms();
   var hits=Physics.RaycastAll(position+Vector3.up*5f,Vector3.down,10f,~0,QueryTriggerInteraction.Ignore);
   float bestY=float.NegativeInfinity;
   for(int i=0;i<hits.Length;i++){if(hits[i].normal.y>=.5f&&!hits[i].transform.name.StartsWith("Prop ")&&hits[i].point.y>bestY)bestY=hits[i].point.y;}
   if(bestY>float.NegativeInfinity)position=new Vector3(position.x,bestY+(gem?.65f:.48f),position.z);
   Transform parent=transform;
   GameObject island=FindIsland(position);
   if(island!=null)parent=island.transform;
   var go=new GameObject(gem?"GemPickup":"CoinPickup");
   go.transform.SetParent(parent,false);go.transform.position=position;
   if(gem)RelicArt.Gem(go.transform,accent);
   else Art.CoinMesh(go.transform);
   var pickup=go.AddComponent<RealmPickup>();pickup.Gem=gem;pickup.Origin=position;
  }
   void Checkpoint(Transform island,Vector3 p,float width,float length){
    Physics.SyncTransforms();
    float offX=-Mathf.Clamp(width*.22f,1.2f,2.2f),offZ=-0.5f;
    Vector3 checkPos=p+new Vector3(offX,0,offZ);
    float bestY=float.NegativeInfinity;
    for(int attempt=0;attempt<8;attempt++){
     var hits=Physics.RaycastAll(checkPos+Vector3.up*10f,Vector3.down,20f,~0,QueryTriggerInteraction.Ignore);
     float foundY=float.NegativeInfinity;
     for(int j=0;j<hits.Length;j++){
      var h=hits[j];
      if(island&&!h.transform.IsChildOf(island))continue;
      if(h.normal.y<.45f)continue;
      if(h.point.y>foundY)foundY=h.point.y;
     }
     if(foundY>float.NegativeInfinity){
      bool allSupported=true;
      Vector3[] offsets=new[]{new Vector3(.6f,0,0),new Vector3(-.6f,0,0),new Vector3(0,0,.6f),new Vector3(0,0,-.6f)};
      for(int k=0;k<offsets.Length;k++){
       var ch=Physics.RaycastAll(checkPos+offsets[k]+Vector3.up*10f,Vector3.down,20f,~0,QueryTriggerInteraction.Ignore);
       bool cornerHit=false;
       for(int m=0;m<ch.Length;m++){
        if((!island||ch[m].transform.IsChildOf(island))&&ch[m].normal.y>=.4f&&Mathf.Abs(ch[m].point.y-foundY)<.45f){cornerHit=true;break;}
       }
       if(!cornerHit){allSupported=false;break;}
      }
      if(allSupported){bestY=foundY;break;}
     }
     offX*=.72f;offZ*=.72f;
     checkPos=p+new Vector3(offX,0,offZ);
    }
    if(bestY>float.NegativeInfinity)checkPos.y=bestY;else checkPos=p+Vector3.up*.05f;
    var go=new GameObject("Checkpoint shrine");go.transform.SetParent(transform);go.transform.position=checkPos;
    Vector3 toCenter=(p+Vector3.forward*2f-checkPos);toCenter.y=0;
    if(toCenter.sqrMagnitude>.01f)go.transform.rotation=Quaternion.LookRotation(toCenter);
    RelicArt.Checkpoint(go.transform,accent,stone);
    var cp=go.AddComponent<RealmCheckpoint>();
    Vector3 spawnPos=checkPos+go.transform.forward*2.2f;
    var sHits=Physics.RaycastAll(spawnPos+Vector3.up*6f,Vector3.down,12f,~0,QueryTriggerInteraction.Ignore);
    float sY=float.NegativeInfinity;
    for(int j=0;j<sHits.Length;j++){if(!sHits[j].transform.IsChildOf(go.transform)&&sHits[j].normal.y>=.4f&&sHits[j].point.y>sY)sY=sHits[j].point.y;}
    if(sY>float.NegativeInfinity)spawnPos.y=sY+.05f;else spawnPos.y=checkPos.y+.05f;
    cp.SpawnPoint=spawnPos;
   }
   void Checkpoint(Vector3 p){Checkpoint(null,p,9f,9f);}
void WeaponDrop(Vector3 p,WeaponId id){
    var go=new GameObject("Weapon drop - "+WeaponCatalog.Get(id).Name);go.transform.SetParent(transform,false);go.transform.position=p;
    var drop=go.AddComponent<WeaponDrop>();drop.Configure(id,p);
    Vfx.Play("ga_vfx_LootDrop_01",p+Vector3.up*1f,Quaternion.identity,.85f);
   }
   void HealPickup(Vector3 p){
    Physics.SyncTransforms();
    var hits=Physics.RaycastAll(p+Vector3.up*6f,Vector3.down,12f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    for(int i=0;i<hits.Length;i++){if(hits[i].normal.y>=.5f&&!hits[i].transform.name.StartsWith("Prop ")&&hits[i].point.y>bestY)bestY=hits[i].point.y;}
    if(bestY>float.NegativeInfinity)p=new Vector3(p.x,bestY+.75f,p.z);

    Transform parent=transform;
    GameObject island = FindIsland(p);
    if(island!=null) parent=island.transform;

    var go=new GameObject("Heal pickup");go.transform.SetParent(parent,false);go.transform.position=p;
    Color potionRed=new Color(.92f,.12f,.16f);
    var palTex=Resources.Load<Texture2D>("Pickups/Gradient Pallete");
    Material potionMat=null;
    if(palTex){
     potionMat=new Material(Shader.Find("Standard")){name="Potion_Mat",color=Color.white,mainTexture=palTex};
     potionMat.SetFloat("_Glossiness",.65f);
     potionMat.SetFloat("_Metallic",.15f);
     potionMat.EnableKeyword("_EMISSION");
     potionMat.SetColor("_EmissionColor",potionRed*.35f);
    }
    if(!Art.PickupModel("RedPotion",go.transform,potionRed,.55f,potionMat)){
     Art.Shape("PotionBulb",PrimitiveType.Sphere,new Vector3(0,.08f,0),new Vector3(.38f,.38f,.38f),potionRed,go.transform);
     Art.Shape("PotionNeck",PrimitiveType.Cylinder,new Vector3(0,.28f,0),new Vector3(.18f,.12f,.18f),new Color(.95f,.25f,.3f),go.transform);
     Art.Shape("PotionCork",PrimitiveType.Cylinder,new Vector3(0,.37f,0),new Vector3(.16f,.06f,.16f),new Color(.55f,.35f,.2f),go.transform);
    }
    go.AddComponent<RealmHeal>().Origin=p;
   }
   static Material aetherPotionMat;
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   static void ResetWorldStatics(){aetherPotionMat=null;}
   void AetherPickup(Vector3 p){
    Physics.SyncTransforms();
    var hits=Physics.RaycastAll(p+Vector3.up*6f,Vector3.down,12f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    for(int i=0;i<hits.Length;i++){if(hits[i].normal.y>=.5f&&!hits[i].transform.name.StartsWith("Prop ")&&hits[i].point.y>bestY)bestY=hits[i].point.y;}
    if(bestY>float.NegativeInfinity)p=new Vector3(p.x,bestY+.75f,p.z);
    Transform parent=transform;
    GameObject island=FindIsland(p);
    if(island!=null)parent=island.transform;
    var go=new GameObject("Aether pickup");go.transform.SetParent(parent,false);go.transform.position=p;
    Color potionPurple=new Color(.72f,.18f,.95f);
    if(!aetherPotionMat){
     var palTex=Resources.Load<Texture2D>("Pickups/Gradient Pallete");
     if(palTex){
      aetherPotionMat=new Material(Shader.Find("Standard")){name="AetherPotion_Mat",color=potionPurple,mainTexture=palTex};
      aetherPotionMat.SetFloat("_Glossiness",.65f);
      aetherPotionMat.SetFloat("_Metallic",.15f);
      aetherPotionMat.EnableKeyword("_EMISSION");
      aetherPotionMat.SetColor("_EmissionColor",potionPurple*.45f);
     }
    }
    if(!Art.PickupModel("RedPotion",go.transform,potionPurple,.55f,aetherPotionMat)){
     Art.Shape("PotionBulb",PrimitiveType.Sphere,new Vector3(0,.08f,0),new Vector3(.38f,.38f,.38f),potionPurple,go.transform);
     Art.Shape("PotionNeck",PrimitiveType.Cylinder,new Vector3(0,.28f,0),new Vector3(.18f,.12f,.18f),new Color(.85f,.35f,1f),go.transform);
     Art.Shape("PotionCork",PrimitiveType.Cylinder,new Vector3(0,.37f,0),new Vector3(.16f,.06f,.16f),new Color(.55f,.35f,.2f),go.transform);
    }
    go.AddComponent<RealmAether>().Origin=p;
   }
   void Gate(Vector3 p){
    Physics.SyncTransforms();
    var hits=Physics.RaycastAll(p+Vector3.up*6f,Vector3.down,14f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    for(int i=0;i<hits.Length;i++){
     if(hits[i].normal.y>=.45f&&!hits[i].transform.name.StartsWith("Prop ")&&hits[i].point.y>bestY){
      bestY=hits[i].point.y;
     }
    }
    if(bestY>float.NegativeInfinity)p.y=bestY;

    string[] gateNames={"Verdant","Desert","Snow","Lava","Storm","Astral"};
    string realmName=realm<gateNames.Length?gateNames[realm]:"Verdant";
    var prefab=Resources.Load<GameObject>("Gates/TeleportGate_"+realmName);
    GameObject root;
    if(prefab!=null){
     root=Instantiate(prefab,transform);
     root.name="Realm gate";
     root.transform.position=p;
     if(IsBoss)root.transform.localScale=Vector3.one*1.25f;
    }else{
     root=TeleportGateFactory.Create(transform,realm,p,IsBoss);
    }
    var controller=root.GetComponent<TeleportGateController>();
    if(controller)controller.EnsureBaseColliders();
    Vfx.Play("ga_vfx_Heal_02",p+Vector3.up*2f,Quaternion.identity,1.1f);
   }
   void Hazard(Transform island,Vector3 localPos,int kind){
    if(kind==3||realm==3){
     FireGeyser.Place(island,localPos,accent);
    }else if(kind==1||realm==1){
     SawTrap.Place(island,localPos-new Vector3(2.6f,0,0),localPos+new Vector3(2.6f,0,0),accent);
    }else if(kind==2||realm==2){
     SpikeTrap.Place(island,localPos,accent);
     }else{
      var go=new GameObject("Realm hazard");go.transform.SetParent(island,false);go.transform.localPosition=localPos;
      TrapArt.Reserve(island,localPos,1f);
     for(int i=0;i<5;i++){
      var spike=Art.Shape("Thorn",PrimitiveType.Cube,new Vector3((i%3)*.37f-.4f,.28f,(i/3)*.4f),new Vector3(.18f,.65f,.18f),kind==1?new Color(1,.35f,.12f):accent,go.transform);
      spike.transform.localRotation=Quaternion.Euler(0,30,15);
     }
     go.AddComponent<RealmHazard>();
    }
   }
   void Hazard(Vector3 p,int kind){
    var island=FindIsland(p);
    if(island!=null)Hazard(island.transform,island.transform.InverseTransformPoint(p),kind);
    else Hazard(transform,p,kind);
   }
  public GameObject AdventureIsland(Vector3 position,int index)=>Island(position,14f,14f,index,IslandArchetype.Standard);
  public Enemy SpawnExpansionCompanion(Transform island,int kind,Vector3 offset){var point=ExpansionChapter.ClearSpot(this,island,island.position+offset);SpawnEnemy(point,kind,false,island.position,9f,9f);RealmGame.I.KillsTotal--;return RealmGame.I.Enemies[RealmGame.I.Enemies.Count-1];}
  public Enemy SpawnExpansionElite(Transform island,int kind){
   SpawnEnemy(island.position+new Vector3(0,.05f,1f),kind,false,island.position,9f,9f);RealmGame.I.KillsTotal--;return RealmGame.I.Enemies[RealmGame.I.Enemies.Count-1];
  }
  void SpawnEnemy(Vector3 p,int kind,bool boss,Vector3 center,float width,float length){
   // Every initial spawn counts toward the chapter's foe total (mid-fight
   // heralds/minions spawn via Configure directly and stay bonus kills).
   if(RealmGame.I!=null)RealmGame.I.KillsTotal++;
   // Spawn validation: irregular island meshes (volcanic calderas, serpentine
   // extensions) can leave an offset point over a hole â€” probe candidates and
   // snap to the first solid surface so no enemy is born over the void.
   Vector3 spawnP=p;float bestScore=float.MaxValue;
   Physics.SyncTransforms();var island=FindIsland(center);
   if(island){
    // Only the real deck can support a spawn; never another foe or a trap roof.
    for(int x=-6;x<=6;x++)for(int z=-6;z<=6;z++){
     Vector3 c=p+new Vector3(x*.5f,0,z*.5f);
     var local=island.transform.InverseTransformPoint(c);
     if(!RealmProps.TryDeckSurface(island.transform,local.x,local.z,null,out float y))continue;
     var surface=island.transform.TransformPoint(new Vector3(local.x,y,local.z));
     if(!ChapterLayout.Supported(island.transform,null,new Bounds(surface,new Vector3(boss?2.3f:1f,.1f,boss?2.3f:1f)),out _))continue;
     bool occupied=false;
     foreach(var foe in RealmGame.I.Enemies)if(foe&&Vector3.Distance(foe.transform.position,surface)<(boss?2.5f:1.2f)){occupied=true;break;}
     if(occupied)continue;
     float score=(c-p).sqrMagnitude+Mathf.Abs(surface.y-center.y)*4f;
     if(score<bestScore){bestScore=score;spawnP=surface+Vector3.up*.03f;}
    }
   }
   var go=new GameObject(boss?"Realm guardian":"Realm enemy");go.transform.SetParent(transform);go.transform.position=spawnP;
   var e=go.AddComponent<Enemy>();e.Configure(kind,boss,center,new Vector2(width,length));
   if(boss)Vfx.Play("ga_vfx_Portal_02",spawnP+Vector3.up*1.7f,Quaternion.identity,1.2f);
  }
 }
public class RealmPickup:MonoBehaviour {
   public static readonly List<RealmPickup> Active=new List<RealmPickup>();
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
   static void ResetActive(){Active.Clear();}
   void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
   void OnDisable(){Active.Remove(this);}
   public bool Gem;public Vector3 Origin;
   Vector3 localOrigin;bool hasLocal;
   void Start(){
    var hits=Physics.RaycastAll(Origin+Vector3.up*5f,Vector3.down,10f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    for(int i=0;i<hits.Length;i++){if(hits[i].normal.y>=.5f&&hits[i].point.y>bestY)bestY=hits[i].point.y;}
    if(bestY>float.NegativeInfinity){float minSafe=bestY+(Gem?.65f:.48f);if(Origin.y<minSafe)Origin.y=minSafe;}
    transform.position=Origin;
    if(transform.parent!=null&&transform.parent!=RealmGame.I.World.transform){
     localOrigin=transform.localPosition;hasLocal=true;
    }
   }
   void Update(){
    var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
    // GemVisual supplies the main faceted motion. Keep the pickup root slow so
    // its orbiting shards read clearly instead of turning into a spinning cube.
    transform.Rotate(0,(Gem?12f:45f)*Time.deltaTime,0,Space.World);
    if(hasLocal){
     Vector3 target=g.Player.transform.position+Vector3.up*.8f;
     if(Vector3.Distance(transform.position,target)<(Gem?1.85f:2.1f)){
      Vector3 localTarget=transform.parent.InverseTransformPoint(target);
      localOrigin=Vector3.MoveTowards(localOrigin,localTarget,Time.deltaTime*(Gem?5.4f:4.5f));
     }
     transform.localPosition=localOrigin+Vector3.up*Mathf.Sin(RealmGame.I.Elapsed*1.4f)*.09f;
    }else{
     Vector3 target=g.Player.transform.position+Vector3.up*.8f;
     if(Vector3.Distance(Origin,target)<(Gem?1.85f:2.1f))Origin=Vector3.MoveTowards(Origin,target,Time.deltaTime*(Gem?5.4f:4.5f));
     transform.position=Origin+Vector3.up*Mathf.Sin(RealmGame.I.Elapsed*1.4f)*.09f;
    }
    if(Vector3.Distance(g.Player.transform.position+Vector3.up*.8f,transform.position)<1.15f){
     if(Gem)Vfx.Play("ga_vfx_LootDrop_02",transform.position,Quaternion.identity,.8f);
     g.Collect(Gem);Destroy(gameObject);
    }
   }
   // Spawn one or more gem pickups around a point (enemy drops). Same magnet
   // behaviour as the scattered route gems, so nothing new to learn.
   public static void Drop(Vector3 position,int count){
    var g=RealmGame.I;if(!g||!g.World||count<=0)return;
    for(int i=0;i<count;i++){
     var go=new GameObject("Loot gem");go.transform.SetParent(g.World.transform,false);
     float a=(i+1)*(360f/count)*Mathf.Deg2Rad;
     Vector3 p=position+new Vector3(Mathf.Cos(a)*.8f,.3f,Mathf.Sin(a)*.8f);
     var hits=Physics.RaycastAll(p+Vector3.up*5f,Vector3.down,10f,~0,QueryTriggerInteraction.Ignore);
     float bestY=float.NegativeInfinity;
     for(int k=0;k<hits.Length;k++){if(hits[k].normal.y>=.5f&&hits[k].point.y>bestY)bestY=hits[k].point.y;}
     if(bestY>float.NegativeInfinity)p.y=bestY+.65f;
     go.transform.position=p;
     RelicArt.Gem(go.transform,g.Accent);
     var pickup=go.AddComponent<RealmPickup>();pickup.Gem=true;pickup.Origin=go.transform.position;
    }
   }
  }
  public class RealmHeal:MonoBehaviour {
   public Vector3 Origin;public int Amount=3;
   Vector3 localOrigin;bool hasLocal;
   void Start(){
    var hits=Physics.RaycastAll(Origin+Vector3.up*6f,Vector3.down,12f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    for(int i=0;i<hits.Length;i++){if(hits[i].normal.y>=.5f&&hits[i].point.y>bestY)bestY=hits[i].point.y;}
    if(bestY>float.NegativeInfinity){float minSafe=bestY+.75f;if(Origin.y<minSafe)Origin.y=minSafe;}
    transform.position=Origin;
    if(transform.parent!=null&&transform.parent!=RealmGame.I.World.transform){
     localOrigin=transform.localPosition;hasLocal=true;
    }
   }
   void Update(){
    var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
    transform.Rotate(0,28f*Time.deltaTime,0,Space.World);
    if(hasLocal){
     transform.localPosition=localOrigin+Vector3.up*Mathf.Sin(RealmGame.I.Elapsed*1.4f)*.09f;
    }else{
     transform.position=Origin+Vector3.up*Mathf.Sin(RealmGame.I.Elapsed*1.4f)*.09f;
    }
    if(Vector3.Distance(g.Player.transform.position+Vector3.up*.8f,transform.position)<1.15f){
     int before=g.Player.Health;g.Player.Health=Mathf.Min(g.Player.MaxHealth,before+Amount);
     if(g.Player.Health>before){Vfx.Play("ga_vfx_Heal_01",transform.position,Quaternion.identity,.9f);g.Sound("heal");}
     else{g.Sound("gem");}
     Destroy(gameObject);
    }
   }
  }
  public class RealmAether:MonoBehaviour {
   public Vector3 Origin;public float Amount=40f;
   Vector3 localOrigin;bool hasLocal;
   void Start(){
    var hits=Physics.RaycastAll(Origin+Vector3.up*6f,Vector3.down,12f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    for(int i=0;i<hits.Length;i++){if(hits[i].normal.y>=.5f&&hits[i].point.y>bestY)bestY=hits[i].point.y;}
    if(bestY>float.NegativeInfinity){float minSafe=bestY+.75f;if(Origin.y<minSafe)Origin.y=minSafe;}
    transform.position=Origin;
    if(transform.parent!=null&&transform.parent!=RealmGame.I.World.transform){
     localOrigin=transform.localPosition;hasLocal=true;
    }
   }
   void Update(){
    var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
    transform.Rotate(0,28f*Time.deltaTime,0,Space.World);
    if(hasLocal)transform.localPosition=localOrigin+Vector3.up*Mathf.Sin(RealmGame.I.Elapsed*1.4f)*.09f;
    else transform.position=Origin+Vector3.up*Mathf.Sin(RealmGame.I.Elapsed*1.4f)*.09f;
    if(Vector3.Distance(g.Player.transform.position+Vector3.up*.8f,transform.position)<1.15f){
     float before=g.Player.Energy;g.Player.Energy=Mathf.Min(100f,before+Amount);
     if(g.Player.Energy>before){
      Vfx.Play("ga_vfx_Sparks_01",transform.position,Quaternion.identity,.9f);
      g.Sound("power_charge");
      DamageTip.Show(g.Player.transform.position+Vector3.up*2f,"+40 AETHER",new Color(.75f,.35f,1f));
     }else{g.Sound("gem");}
     Destroy(gameObject);
    }
   }
  }
  public class RealmCheckpoint:MonoBehaviour {
   public Vector3 SpawnPoint;
   bool active;CheckpointVisual visual;
   void Awake(){visual=GetComponent<CheckpointVisual>();}
   void Update(){
    var g=RealmGame.I;
    if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
    Vector3 pPos=g.Player.transform.position;
    Vector3 cpPos=transform.position;
    float dx=pPos.x-cpPos.x;
    float dz=pPos.z-cpPos.z;
    float hDistSq=dx*dx+dz*dz;
    if(!active&&hDistSq<2.85f*2.85f&&Mathf.Abs(pPos.y-cpPos.y)<3.5f){
     active=true;if(visual)visual.Activate();Vfx.Play("ga_vfx_Portal_01",transform.position+Vector3.up*1.3f,Quaternion.identity,.9f);
     Vector3 spawn=SpawnPoint!=Vector3.zero?SpawnPoint:(transform.position+transform.forward*2.2f+Vector3.up*.05f);
     g.ActivateCheckpoint(spawn);
    }
    float minSafeDist=1.28f;
    if(hDistSq<minSafeDist*minSafeDist&&pPos.y>=cpPos.y-0.6f&&pPos.y<=cpPos.y+3.5f){
     Vector3 dir=new Vector3(dx,0,dz);
     if(dir.sqrMagnitude<0.001f)dir=transform.forward;
     dir.Normalize();
     Vector3 targetPos=cpPos+dir*minSafeDist;
     targetPos.y=pPos.y;
     g.Player.Push(targetPos);
    }
   }
  }
  public class RealmGate:MonoBehaviour {
   float next;public readonly System.Collections.Generic.List<Transform> spin=new System.Collections.Generic.List<Transform>();public readonly System.Collections.Generic.List<float> speeds=new System.Collections.Generic.List<float>();
   void Update(){
    var g=RealmGame.I;
    if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
    for(int i=0;i<spin.Count;i++)if(spin[i])spin[i].localRotation*=Quaternion.Euler(0,(speeds.Count>i?speeds[i]:30)*Time.deltaTime,0);
    if(GetComponent<TeleportGateController>()!=null)return;
    if(g.Elapsed>next&&Vector3.Distance(g.Player.transform.position,transform.position)<1.6f){
     next=RealmGame.I.Elapsed+2;Vfx.Play("ga_vfx_Portal_02",transform.position+Vector3.up*2f,Quaternion.identity,1.25f);
     g.Finish();
    }
   }
  }
 public class RealmHazard:MonoBehaviour {
  void Update(){
   var g=RealmGame.I;
   if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   if(Vector3.Distance(g.Player.transform.position,transform.position)<.85f)
    g.Player.Damage(1,transform.position);
  }
 }
 [DefaultExecutionOrder(-10)] public class MovingIsland:MonoBehaviour {
  public Vector3 Origin,Offset;public Vector3 CrossAxis;public IslandMotionStyle Style=IslandMotionStyle.PingPongDwell;
  public float Speed=0.72f,DwellTime=2.0f,TravelTime=2.8f,PhaseOffset;
  float cycleTimer;bool initialized;Rigidbody rb;Bounds riderArea;bool hasRiderArea;
  void Awake(){
   rb=GetComponent<Rigidbody>();
   if(!rb){
    rb=gameObject.AddComponent<Rigidbody>();
    rb.isKinematic=true;
    rb.useGravity=false;
    rb.interpolation=RigidbodyInterpolation.Interpolate;
   }
  }
  void Start(){
   foreach(var renderer in GetComponentsInChildren<Renderer>()){
    var b=renderer.bounds;
    for(int i=0;i<8;i++){
     var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
     var local=transform.InverseTransformPoint(corner);
     if(!hasRiderArea){riderArea=new Bounds(local,Vector3.zero);hasRiderArea=true;}else riderArea.Encapsulate(local);
    }
   }
   if(!initialized){
    initialized=true;
    float totalCycle=Mathf.Max(1f,TravelTime*2f+DwellTime*2f);
    cycleTimer=Mathf.Repeat(PhaseOffset,totalCycle);
   }
  }
  public void AddThrusters(Color accent){
   var thruster=new GameObject("LevitationThruster");thruster.transform.SetParent(transform,false);
   thruster.transform.localPosition=new Vector3(0,-2.4f,0);
   Art.Ring(Vector3.zero,1.35f,accent*.9f,thruster.transform);
   Art.Crystal(Vector3.down*.3f,.55f,accent,thruster.transform);
  }
  void FixedUpdate(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   bool riding=IsPlayerRiding(g.Player);
   enemyRiders.Clear();
   foreach(var foe in g.Enemies){
    if(!foe||foe.Health<=0||foe.VerticalVelocity>1.2f)continue;
    if(!RiderNear(foe.transform.position))continue;
    foreach(var hit in Physics.RaycastAll(foe.transform.position+Vector3.up*.4f,Vector3.down,.65f,~0,QueryTriggerInteraction.Ignore)){
     if(!hit.transform.IsChildOf(transform)&&hit.transform!=transform)continue;
     if(foe.Controller&&Physics.GetIgnoreCollision(foe.Controller,hit.collider))continue;
     float height=foe.transform.position.y-hit.point.y;
     if(height>=-.1f&&height<=.15f){enemyRiders.Add(foe);break;}
    }
   }
   Vector3 prior=transform.position;
   float priorTimer=cycleTimer;
   float totalCycle=Mathf.Max(1f,TravelTime*2f+DwellTime*2f);
   cycleTimer=(cycleTimer+Time.fixedDeltaTime*Speed)%totalCycle;

   float s=0f;
   if(cycleTimer<TravelTime){
    float u=cycleTimer/TravelTime;
    s=(1f-Mathf.Cos(u*Mathf.PI))-1f;
   }else if(cycleTimer<TravelTime+DwellTime){
    s=1f;
   }else if(cycleTimer<TravelTime*2f+DwellTime){
    float u=(cycleTimer-TravelTime-DwellTime)/TravelTime;
    s=1f-(1f-Mathf.Cos(u*Mathf.PI));
   }else{
    s=-1f;
   }

   Vector3 candidate=Origin;
   if(Style==IslandMotionStyle.ExplorationOrbit||Style==IslandMotionStyle.ExplorationEight||Style==IslandMotionStyle.ExplorationLift){
    candidate=ExplorationPosition(cycleTimer);
   }else if(Style==IslandMotionStyle.ExplorationShuttle){
    candidate=Origin+Offset*s;
   }else if(Style==IslandMotionStyle.PingPongDwell){
    candidate=Origin+new Vector3(s*Offset.x,0,0);
   }else if(Style==IslandMotionStyle.VerticalElevator){
    candidate=Origin+new Vector3(0,s*Offset.y,0);
   }else if(Style==IslandMotionStyle.DiagonalWave){
    candidate=Origin+new Vector3(s*Offset.x,s*Offset.y,0);
   }else if(Style==IslandMotionStyle.PendulumSway){
    float dip=-(1f-s*s)*Mathf.Abs(Offset.y);
    candidate=Origin+new Vector3(s*Offset.x,dip,0);
   }else if(Style==IslandMotionStyle.FigureEight){
    float t=(cycleTimer/totalCycle)*Mathf.PI*2f;
    candidate=Origin+new Vector3(Mathf.Sin(t)*Offset.x,Mathf.Sin(t*2f)*Offset.y*.75f,0);
   }else if(Style==IslandMotionStyle.Orbit){
    float t=(cycleTimer/totalCycle)*Mathf.PI*2f;
    candidate=Origin+new Vector3(Mathf.Cos(t)*Offset.x,Mathf.Sin(t)*Offset.y,0);
   }else{
    candidate=Origin+new Vector3(s*Offset.x,0,0);
   }

   if(rb)rb.MovePosition(candidate);
   transform.position=candidate;
   // ExplorationPhysicsStep batches the expanded realms before Hero.FixedUpdate.
   // One batched sync per step (ExplorationPhysicsStep, now in every chapter) instead of one per ferry.
   if(Style<IslandMotionStyle.ExplorationOrbit&&ExplorationPhysicsStep.Active<=0)Physics.SyncTransforms();
   Vector3 delta=transform.position-prior;
   if(riding){
    if(delta.y>0f){
     g.Player.Push(g.Player.transform.position+new Vector3(0,delta.y,0));
     g.Player.CarryByPlatform(new Vector3(delta.x,0,delta.z));
    }else{
     g.Player.CarryByPlatform(delta);
    }
   }
   foreach(var foe in enemyRiders)if(foe)foe.CarryByPlatform(delta);
  }
  // Shared by live physics and the crossing-window validation. Adjacent ferries
  // share a phase so their relative landing gap never stretches unpredictably.
  public Vector3 ExplorationPosition(float time){
   float total=Mathf.Max(1,2*(TravelTime+DwellTime));
   float t=Mathf.Repeat(time,total);float angle;
   if(t<DwellTime)angle=0;
   else if(t<DwellTime+TravelTime)angle=Mathf.SmoothStep(0,1,(t-DwellTime)/TravelTime)*Mathf.PI;
   else if(t<2*DwellTime+TravelTime)angle=Mathf.PI;
   else angle=Mathf.PI+Mathf.SmoothStep(0,1,(t-2*DwellTime-TravelTime)/TravelTime)*Mathf.PI;
   float wave=Mathf.Sin(angle);
   if(Style==IslandMotionStyle.ExplorationLift)
    return Origin+Offset*wave+CrossAxis*(wave*wave);
   if(Style==IslandMotionStyle.ExplorationEight)
    return Origin+Offset*wave+CrossAxis*Mathf.Sin(angle*2);
   return Origin+Offset*wave+CrossAxis*(1-Mathf.Cos(angle*2))*.5f;
  }
  readonly System.Collections.Generic.List<Enemy> enemyRiders=new System.Collections.Generic.List<Enemy>();
  bool RiderNear(Vector3 point){
   if(!hasRiderArea)return true;
   var p=transform.InverseTransformPoint(point);var lo=riderArea.min;var hi=riderArea.max;
   return p.x>=lo.x-.8f&&p.x<=hi.x+.8f&&p.z>=lo.z-.8f&&p.z<=hi.z+.8f&&p.y>=lo.y-.5f&&p.y<=hi.y+1.2f;
  }
  bool IsPlayerRiding(Hero player){
   if(!player||!player.Controller)return false;
   if(!RiderNear(player.transform.position))return false;
   if(!player.Grounded&&player.VerticalVelocity>1.2f)return false;
   Vector3 foot=player.transform.position;
   var hits=Physics.RaycastAll(foot+Vector3.up*.6f,Vector3.down,1.2f,~0,QueryTriggerInteraction.Ignore);
   for(int i=0;i<hits.Length;i++){
    var h=hits[i];
    if(h.collider==player.Controller||h.transform==player.transform||h.transform.IsChildOf(player.transform))continue;
    if(h.transform==transform||h.transform.IsChildOf(transform)){
     if(foot.y>=h.point.y-.35f&&foot.y<=h.point.y+.85f)return true;
    }
   }
   Vector3 lf=transform.InverseTransformPoint(foot);
   if(Mathf.Abs(lf.x)<=2.0f&&Mathf.Abs(lf.z)<=2.0f&&lf.y>=-0.45f&&lf.y<=0.85f)return true;
   return false;
  }
 }
}
