using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LostRealms {
 // Scatters imported low-poly nature props (SimpleNaturePack) around each island
 // so the realms use real models instead of primitives. Models live in
 // Resources/Props/Nature; one shared palette texture feeds a single material.
 public static class RealmProps {
  // World-space spawn point of the current chapter: props keep a 2.6 m clear
  // radius around it so Aster can never be wedged in at level start.
  public static Vector3 SpawnGuard;
   static readonly Material[] byRealm=new Material[4];
   static readonly Dictionary<string,GameObject> cache=new Dictionary<string,GameObject>();
   static Material stoneMat;
   static readonly Dictionary<string,Material> glowMats=new Dictionary<string,Material>();

  // Realm 2 uses a snow-converted palette and the imported snow models;
  // realm 1 uses the imported desert-city models on a sandy palette so the
  // architecture reads as stone instead of lush grass; realm 0 keeps the lush
  // nature palette.
  static Material ForRealm(int realm){
if(realm<0||realm>3)realm=0;
    if(byRealm[realm])return byRealm[realm];
    var texture=Resources.Load<Texture2D>(realm==2?"Props/Textures/Nature_snow":realm==1?"Props/Textures/Desert_palette":realm==3?"Props/Textures/Ember_palette":"Props/Textures/Nature_basecolor");
   if(!texture)return null;
   var material=new Material(Shader.Find("Standard")){name="Realm nature "+realm,color=Color.white,enableInstancing=true};
   material.mainTexture=texture;material.SetFloat("_Metallic",0f);material.SetFloat("_Glossiness",.18f);
   byRealm[realm]=material;return material;
  }
  static string Folder(int realm,string name){
   if(name.StartsWith("rpgpp_lt_"))return "Village";
   if(realm==2)return "Snow";
   if(realm==1&&(name.StartsWith("House_")||name.StartsWith("Ruin_")||name=="Tower_01"||name=="Gate_01"||name=="Tent_01"||name=="Wall_01"))return "Desert";
   return "Nature";
  }
   static GameObject Model(string folder,string name){
   string key=folder+"/"+name;
   if(cache.TryGetValue(key,out var cached))return cached;
   var model=Resources.Load<GameObject>("Props/"+folder+"/"+name);
   if(!model&&folder=="Snow")model=Resources.Load<GameObject>("Props/Nature/"+name);
   cache[key]=model;return model;
  }
  // RPGPP_LT village props are UV-mapped to their own atlas (not the realm
  // palettes), so they get their own material, tinted per realm to sit in the
  // scene: lush in realm 0, sandy in realm 1, icy in realm 2.
static readonly Material[] villageByRealm=new Material[4];
   static Material VillageMat(int realm){
    if(realm<0||realm>3)realm=0;
    if(villageByRealm[realm])return villageByRealm[realm];
    var texture=Resources.Load<Texture2D>("Props/Textures/rpgpp_lt_tex_a");
    if(!texture)return null;
    var material=new Material(Shader.Find("Standard")){name="Village atlas "+realm,enableInstancing=true};
    material.mainTexture=texture;material.SetFloat("_Metallic",0f);material.SetFloat("_Glossiness",.18f);
    material.color=realm==0?new Color(.92f,.95f,.88f):realm==1?new Color(1f,.85f,.62f):realm==2?new Color(.72f,.82f,1f):new Color(.6f,.42f,.36f);
   villageByRealm[realm]=material;return material;
  }
  static Material MaterialFor(string name,int realm){var m=name.StartsWith("rpgpp_lt_")?VillageMat(realm):ForRealm(realm);return IsFoliage(name)?Windy(m,realm):m;}
  // Wind-swayed copies of the realm materials for trees, bushes, grass and flowers (LostRealms/FoliageWind, ported from
  // the open world's foliage wind). Off on LOW graphics and when the shader is missing: those keep the plain material.
  public static bool WindEnabled=true;
  static Shader windShader;static readonly Dictionary<Material,Material> windy=new Dictionary<Material,Material>();
  public static bool IsFoliage(string name)=>name.StartsWith("Tree_")||name.StartsWith("Pine_")||name.StartsWith("Bush_")||name.StartsWith("Grass_")||name.StartsWith("Flowers_")
   ||name.StartsWith("rpgpp_lt_tree")||name.StartsWith("rpgpp_lt_bush")||name.StartsWith("rpgpp_lt_flower")||name.StartsWith("rpgpp_lt_grass");
  static Material Windy(Material source,int realm){
   if(!source||!WindEnabled||RealmGraphics.Current==RealmGraphics.Tier.Low)return source;
   if(windy.TryGetValue(source,out var m)&&m)return m;
   if(!windShader)windShader=Resources.Load<Shader>("Shaders/FoliageWind");
   if(!windShader||!windShader.isSupported)return source;
   m=new Material(windShader){name=source.name+" (wind)",mainTexture=source.mainTexture,color=source.color,enableInstancing=true};
   m.SetFloat("_Glossiness",.18f);
   // Calm Verdant air, a dry Dunes breeze, cold Frozen gusts, still Emberfall heat; the shared prop materials only
   // cover realms 0-3 (later realms reuse them), so this stays a gentle default there.
   float sway=realm==1?.09f:realm==2?.15f:realm==3?.06f:.12f;
   m.SetFloat("_Sway",sway);m.SetFloat("_Flutter",realm==3?.02f:.035f);m.SetFloat("_WindSpeed",realm==2?1.25f:1f);
   windy[source]=m;return m;
  }
  public static GameObject Container(Transform parent,bool barrel,float height,bool heavyBox=false){
   string name=heavyBox?"rpgpp_lt_box_wood_01":barrel?"rpgpp_lt_barrel_01":"rpgpp_lt_crate_01";
   var prefab=Model("Village",name)??Model("Village",barrel?"rpgpp_lt_barrel_02":"rpgpp_lt_crate_02");
   if(!prefab)return null;
   var model=Object.Instantiate(prefab,parent,false);model.name="Imported "+(barrel?"barrel":"crate");
   foreach(var c in model.GetComponentsInChildren<Collider>(true)){c.enabled=false;if(Application.isPlaying)Object.Destroy(c);else Object.DestroyImmediate(c);}
   Fit(model,height);
   var rs=model.GetComponentsInChildren<Renderer>(true);
   if(rs.Length>0){
    Bounds b=rs[0].bounds;for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);
    model.transform.position+=parent.position-new Vector3(b.center.x,b.min.y,b.center.z);
   }
   var mat=VillageMat(RealmGame.I?Mathf.Clamp(RealmGame.I.Realm,0,3):0);
   if(mat)foreach(var r in rs){r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
   return model;
  }
  static string[][] Sets(int realm){
   if(realm==0)return new[]{new[]{"Tree_01","Tree_03","Tree_04","rpgpp_lt_tree_01","rpgpp_lt_tree_02"},new[]{"Rock_01","Rock_02","Rock_03"},new[]{"Bush_01","Bush_02","Bush_03","Grass_01","Grass_02","Flowers_01","Mushroom_01","rpgpp_lt_bush_01","rpgpp_lt_flower_01","rpgpp_lt_flower_02","rpgpp_lt_grass_small_01a"}};
if(realm==1)return new[]{new[]{"House_01","House_02","Tower_01","Ruin_01","Gate_01","Tent_01"},new[]{"Rock_03","Rock_04","Rock_05"},new[]{"Grass_02","Mushroom_01","Bush_02","rpgpp_lt_rock_small_01","rpgpp_lt_rock_small_02"}};
    if(realm==3)return new[]{new[]{"Tree_01","Tree_02","Tree_03","DeadTree_01"},new[]{"Rock_03","Rock_04","Rock_05"},new[]{"Grass_02","Flowers_01","Bush_02","rpgpp_lt_rock_small_01","rpgpp_lt_rock_small_02"}};
    return new[]{new[]{"Pine_01","Pine_02","Pine_03","Tree_01","Tree_02","DeadTree_01","rpgpp_lt_tree_pine_01"},new[]{"Rock_01","Rock_02","Rock_03","Rock_04","Rock_05","Snowman_01","Well_01","Stump_01","rpgpp_lt_rock_01","rpgpp_lt_rock_02"},new[]{"Sign_01","Stump_01","Bush_01","Bush_02","Mushroom_01","rpgpp_lt_rock_small_01","rpgpp_lt_rock_small_02","rpgpp_lt_bucket_01"}};
  }
  public static void Scatter(Transform world,int realm,System.Random rng){
   var material=ForRealm(realm);if(!material)return;
   var sets=Sets(realm);   foreach(Transform island in world){
    if(island.name!="Island")continue;
    var surface=island.Find("Realm surface");if(!surface)continue;
    float width=surface.localScale.x-.08f,length=surface.localScale.z-.08f;
    if(width<=7.5f)continue;
if(realm==1){if(!island.Find("BossArenaMarker"))PlaceDesertBuildings(island,width,length,rng,material);}
     else{
      int trees=2+rng.Next(0,2);
      for(int i=0;i<trees;i++)Place(island,realm,sets[0][rng.Next(sets[0].Length)],width,length,rng,realm==0?3.2f:2.6f,3.6f,material);
     }
    int rocks=2+rng.Next(0,3);
    for(int i=0;i<rocks;i++)Place(island,realm,sets[1][rng.Next(sets[1].Length)],width,length,rng,.6f,1.1f,material);
     int small=5+rng.Next(0,4);
     for(int i=0;i<small;i++)Place(island,realm,sets[2][rng.Next(sets[2].Length)],width,length,rng,.35f,.6f,material);
     PlaceVillage(island,realm,width,length,rng);
     PlaceOrnaments(island,realm,width,length,rng);
    }
   }
  // RPGPP village dressing: at most one structure per island, parked beside the
  // travel lane (same lane-safe philosophy as the desert buildings), plus a few
  // crates/barrels/benches and small clutter near the edges.
  static readonly string[] VillageStructures={"rpgpp_lt_shed_wood_01","rpgpp_lt_shed_wood_02","rpgpp_lt_well_01","rpgpp_lt_wagon_01"};
  static readonly string[] VillageMedium={"rpgpp_lt_barrel_01","rpgpp_lt_barrel_02","rpgpp_lt_crate_01","rpgpp_lt_crate_02","rpgpp_lt_bench_wood_01","rpgpp_lt_box_wood_01","rpgpp_lt_log_wood_01","rpgpp_lt_rock_01","rpgpp_lt_rock_02","rpgpp_lt_rock_03"};
  static readonly string[] VillageSmall={"rpgpp_lt_sack_01","rpgpp_lt_bucket_01","rpgpp_lt_vase_01","rpgpp_lt_rock_small_01","rpgpp_lt_rock_small_02","rpgpp_lt_bush_02"};
static void PlaceVillage(Transform island,int realm,float width,float length,System.Random rng){
    if(realm==3)return;
    if(width>9.5f&&rng.Next(0,100)<50)Place(island,realm,VillageStructures[rng.Next(VillageStructures.Length)],width,length,rng,1.8f,2.2f,null);
   int medium=1+rng.Next(0,2);
   for(int i=0;i<medium;i++)Place(island,realm,VillageMedium[rng.Next(VillageMedium.Length)],width,length,rng,.65f,1.0f,null);
   int tiny=1+rng.Next(0,3);
   for(int i=0;i<tiny;i++)Place(island,realm,VillageSmall[rng.Next(VillageSmall.Length)],width,length,rng,.3f,.5f,null);
  }
   static bool TrySurfaceY(Transform island,float x,float z,out float localY){
    localY=.02f;
    var hits=Physics.RaycastAll(island.TransformPoint(new Vector3(x,8f,z)),Vector3.down,16f,~0,QueryTriggerInteraction.Ignore);
    float bestY=float.NegativeInfinity;
    bool found=false;
    for(int i=0;i<hits.Length;i++){
     var h=hits[i];
     if(!h.transform.IsChildOf(island))continue;
     string n=h.transform.name;
     if(n.StartsWith("Prop ") || n.StartsWith("Breakable") || n.StartsWith("Pushable"))continue;
     if(h.normal.y<.55f)continue;
     float ly=island.InverseTransformPoint(h.point).y;
     if(ly<-2.5f)continue;
     if(ly>bestY){bestY=ly;found=true;}
    }
    if(found){localY=bestY;return true;}
    return false;
   }
    static float SurfaceY(Transform island,float x,float z){
     if(TrySurfaceY(island,x,z,out float ly))return ly;
     return .02f;
    }
    // Strict deck query shared by the settle pass and the organization sweep
    // (so both converge): island-owned scenery/deck only — never props,
    // traps, enemies or pickups, and never the tested prop itself.
    static RaycastHit[] deckHits=new RaycastHit[64];
    public static bool TryDeckSurface(Transform island,float x,float z,Transform ignoreRoot,out float localY){
     localY=.02f;
     // Non-allocating: enemies call this every frame via DeckAhead.
     int count=Physics.RaycastNonAlloc(island.TransformPoint(new Vector3(x,8f,z)),Vector3.down,deckHits,20f,~0,QueryTriggerInteraction.Ignore);
     if(count==deckHits.Length){deckHits=new RaycastHit[deckHits.Length*2];count=Physics.RaycastNonAlloc(island.TransformPoint(new Vector3(x,8f,z)),Vector3.down,deckHits,20f,~0,QueryTriggerInteraction.Ignore);}
     float bestY=float.NegativeInfinity;bool found=false;
     for(int k=0;k<count;k++){var h=deckHits[k];
      if(!IsDeckHit(h,island,ignoreRoot))continue;
      if(h.normal.y<.55f)continue;
      float ly=island.InverseTransformPoint(h.point).y;
      if(ly<-2.5f)continue;
      if(ly>bestY){bestY=ly;found=true;}
     }
     if(found){localY=bestY;return true;}
     return false;
    }
    static bool IsDeckHit(RaycastHit h,Transform island,Transform ignoreRoot){
     var t=h.transform;
     if(!t||(ignoreRoot&&(t==ignoreRoot||t.IsChildOf(ignoreRoot))))return false;
     var renderer=h.collider.GetComponent<Renderer>();
     if(!(h.collider is MeshCollider)&&renderer&&!renderer.enabled)return false;
     if(h.collider.name.StartsWith("Walkable",System.StringComparison.Ordinal)&&t.IsChildOf(island))return true;
     while(t!=null&&t!=island){
      var n=t.name;
      if(n.StartsWith("Prop ",System.StringComparison.Ordinal)||n.StartsWith("Breakable",System.StringComparison.Ordinal)||n.StartsWith("Pushable",System.StringComparison.Ordinal)||n.StartsWith("Adventure ",System.StringComparison.Ordinal)||n.StartsWith("Crypt ",System.StringComparison.Ordinal)||n.StartsWith("Optional trial",System.StringComparison.Ordinal)||n.StartsWith("Gate key",System.StringComparison.Ordinal)||n.StartsWith("Hidden supply",System.StringComparison.Ordinal)||n.StartsWith("Watchkeeper",System.StringComparison.Ordinal)||n.StartsWith("Checkpoint",System.StringComparison.Ordinal)||n=="SolidCollider"||n.StartsWith("PuzzleModel",System.StringComparison.Ordinal))return false;
      if(t.GetComponent<Enemy>()||t.GetComponent<RealmHeal>()||t.GetComponent<RealmAether>()||t.GetComponent<WeaponDrop>())return false;
      if(t.GetComponent<SawTrap>()||t.GetComponent<FloorBladeTrap>()||t.GetComponent<SpikeTrap>()||t.GetComponent<PendulumTrap>()||t.GetComponent<FireGeyser>()||t.GetComponent<CrusherPillar>()||t.GetComponent<DartTurret>()||t.GetComponent<RollingBoulder>()||t.GetComponent<WindVent>()||t.GetComponent<FlameBrazier>()||t.GetComponent<FrostTotem>()||t.GetComponent<SerpentStatue>()||t.GetComponent<FireBar>()||t.GetComponent<ArcaneLaser>())return false;
      t=t.parent;
     }
     return t==island;
    }
    // Post-scatter settle: snap clear outliers straight onto the deck, either
    // direction (floaters down, half-buried props up). Capped and deck-only —
    // scenery under terraces/overhangs is never teleported, planted bases and
    // deep pits are untouched.
    public static void SettleProps(Transform world){
     foreach(Transform island in world){
      if(island.name!="Island")continue;
      foreach(Transform c in island){
       if(!c.name.StartsWith("Prop ")&&!c.name.StartsWith("Breakable")&&!c.name.StartsWith("Pushable"))continue;
       var r=c.GetComponentInChildren<Renderer>();if(!r)continue;
       Bounds b=r.bounds;foreach(var r2 in c.GetComponentsInChildren<Renderer>())b.Encapsulate(r2.bounds);
       Vector3 bc=island.InverseTransformPoint(b.center);
       if(!TryDeckSurface(island,bc.x,bc.z,c,out float ly))continue;
       float surfY=island.TransformPoint(new Vector3(bc.x,ly,bc.z)).y;
       float gap=b.min.y-surfY;
       if(Mathf.Abs(gap)>.35f&&Mathf.Abs(gap)<1.6f)c.position+=Vector3.down*gap;
      }
     }
    }
    static void Place(Transform island,int realm,string name,float width,float length,System.Random rng,float hMin,float hMax,Material material){
     var source=Model(Folder(realm,name),name);if(!source)return;
     material=MaterialFor(name,realm);if(!material)return;
     // Probe with the real footprint (at max fitted height, so no rng is
     // consumed out of order): big models like wagons extend well past a
     // fixed radius, and a post-place Destroy would linger in batch runs.
     float probeR=FootprintRadius(source,hMax);
     float halfWidth=Mathf.Max(.6f,width*.5f-1.2f);
     int side=rng.Next(0,2)==0?-1:1;
     float x=side*Mathf.Min(halfWidth,1.4f+(float)rng.NextDouble()*halfWidth);
     float z=((float)rng.NextDouble()-.5f)*Mathf.Max(.6f,length-1.8f);
     // Keep props off trap spots (reserved circles) and away from the chapter
     // spawn point — a rock beside Aster's landing can wedge the capsule.
     if(!TrapArt.IsClear(island,new Vector3(x,.05f,z),probeR))return;
     if(SpawnGuard!=Vector3.zero){
      var surfaceY=island.parent?island.position:Vector3.zero;
      if(Vector3.Distance(island.TransformPoint(new Vector3(x,.05f,z)),SpawnGuard)<2.6f)return;
     }
     float localY=.02f;
     bool valid=false;
     for(int attempt=0;attempt<6;attempt++){
      if(TrySurfaceY(island,x,z,out localY)){valid=true;break;}
      x*=.75f;z*=.75f;
     }
     if(!valid)return;
     var prop=Object.Instantiate(source,island);
     prop.name="Prop "+name;
     prop.transform.localPosition=new Vector3(x,localY,z);
     // Apply rotation FIRST so the prop's bounding box is measured in its final orientation
     var baseRot=source.transform.localRotation;
     float yaw=(float)rng.NextDouble()*360f;
     prop.transform.localRotation=Quaternion.Euler(0,yaw,0)*baseRot;
     Fit(prop,hMin+(float)rng.NextDouble()*(hMax-hMin));
     // Ground prop accurately on its oriented, scaled bounds
     var groundRenderers=prop.GetComponentsInChildren<Renderer>(true);
     if(groundRenderers.Length>0){
      Bounds gb=groundRenderers[0].bounds;
      for(int i=1;i<groundRenderers.Length;i++)gb.Encapsulate(groundRenderers[i].bounds);
      float surfaceY=island.TransformPoint(new Vector3(x,localY,z)).y;
      prop.transform.position+=Vector3.up*(surfaceY-gb.min.y);
     }
     AddCollider(prop);
    foreach(var renderer in prop.GetComponentsInChildren<Renderer>(true)){
     renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
    }
   }
   // Real footprint radius of a source model at a fitted height (square,
   // yaw-agnostic so it stays valid after the random spin).
   static float FootprintRadius(GameObject source,float fitH){
    var rs=source.GetComponentsInChildren<Renderer>(true);
    if(rs.Length==0)return .9f;
    Bounds b=rs[0].bounds;for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);
    if(b.size.y<1e-4f)return .9f;
    float s=fitH/b.size.y;
    return Mathf.Max(.35f,Mathf.Max(b.size.x,b.size.z)*.5f*s);
   }
   public static void AddCollider(GameObject prop){
    bool solidDesert=prop.name=="Prop House_01"||prop.name=="Prop House_02"||prop.name=="Prop Tower_01"||prop.name=="Prop Ruin_01"||prop.name=="Prop Tent_01"||prop.name=="Prop Wall_01";
    if(solidDesert){
     // Solid architecture must not depend on one-sided imported triangles or
     // disabled/trigger colliders. Gates retain their open mesh below.
     foreach(var existing in prop.GetComponentsInChildren<Collider>(true)){existing.enabled=false;Object.Destroy(existing);}
    }else{foreach(var existing in prop.GetComponentsInChildren<Collider>())if(existing.enabled&&!existing.isTrigger)return;}
    var renderers=prop.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0)return;
    Bounds b=renderers[0].bounds;
    for(int i=1;i<renderers.Length;i++)b.Encapsulate(renderers[i].bounds);
    // Measure mesh bounds directly in the prop frame. Converting a world AABB
    // back into local space inflates rotated boxes and creates invisible walls.
    Vector3 min=Vector3.one*float.PositiveInfinity,max=Vector3.one*float.NegativeInfinity;
    foreach(var renderer in renderers){
     if(renderer is ParticleSystemRenderer||renderer is TrailRenderer)continue;
     var meshBounds=renderer.localBounds;
     for(int corner=0;corner<8;corner++){
      var point=new Vector3((corner&1)==0?meshBounds.min.x:meshBounds.max.x,(corner&2)==0?meshBounds.min.y:meshBounds.max.y,(corner&4)==0?meshBounds.min.z:meshBounds.max.z);
      var c=prop.transform.InverseTransformPoint(renderer.transform.TransformPoint(point));min=Vector3.Min(min,c);max=Vector3.Max(max,c);
     }
    }
    Vector3 center=(min+max)*.5f,size=max-min;
    bool isTree=prop.name.StartsWith("Prop Tree")||prop.name.StartsWith("Prop rpgpp_lt_tree")||prop.name.StartsWith("Prop DeadTree")||prop.name.StartsWith("Prop Pine")||prop.name.StartsWith("Prop Palm");
    bool isClutter=prop.name.StartsWith("Prop Bush")||prop.name.StartsWith("Prop Grass")||prop.name.StartsWith("Prop Flower")||prop.name.StartsWith("Prop Skull")||prop.name.StartsWith("Prop Pebbles")||prop.name.StartsWith("Prop rpgpp_lt_flower")||prop.name.StartsWith("Prop rpgpp_lt_grass")||prop.name.StartsWith("Prop rpgpp_lt_bush");
    if(isClutter){
      // No collision for purely visual clutter
    }else if(isTree){
      var col=prop.AddComponent<CapsuleCollider>();
      var up=prop.transform.InverseTransformDirection(Vector3.up);
      int axis=Mathf.Abs(up.x)>Mathf.Abs(up.y)&&Mathf.Abs(up.x)>Mathf.Abs(up.z)?0:Mathf.Abs(up.z)>Mathf.Abs(up.y)?2:1;
      col.direction=axis;var trunkCenter=center;trunkCenter[axis]=up[axis]>0?min[axis]+size[axis]*.35f:max[axis]-size[axis]*.35f;
      col.center=trunkCenter;col.height=size[axis]*.7f;
      var scale=prop.transform.lossyScale;
      float radialScale=Mathf.Max(Mathf.Abs(scale[(axis+1)%3]),Mathf.Abs(scale[(axis+2)%3]));
      col.radius=Mathf.Min(.32f/Mathf.Max(.001f,radialScale),Mathf.Min(size[(axis+1)%3],size[(axis+2)%3])*.25f);
     }else if(IsBuilding(prop.name)&&!solidDesert){
      // Buildings keep their real mesh for collision: the concave MeshCollider
      // follows the model, so doorway/gate openings stay passable while the
      // walls still block. One collider per renderer (same GameObject, so the
      // shared mesh matches that transform exactly).
      foreach(var renderer in prop.GetComponentsInChildren<MeshRenderer>(true)){
       var filter=renderer.GetComponent<MeshFilter>();
       if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount==0)continue;
       if(renderer.GetComponent<Collider>())continue;
       var mc=renderer.gameObject.AddComponent<MeshCollider>();
       mc.sharedMesh=filter.sharedMesh;mc.convex=false;
      }
     }else{
      var col=prop.AddComponent<BoxCollider>();
      col.center=center;col.size=new Vector3(size.x*.92f,size.y*.9f,size.z*.92f);
     }
    }
    static bool IsBuilding(string propName){
     // Desert city buildings + snow cottages/bridge have hollow doorways;
     // "Prop "+name where name is the model file. RPGPP sheds/wagons keep their
     // openings passable the same way.
      foreach(var n in new[]{"Gate_01","House_01","House_02","Ruin_01","Tent_01","Tower_01","Wall_01","Cottage_01","Cottage_02","Bridge_01","rpgpp_lt_shed_wood_01","rpgpp_lt_shed_wood_02","rpgpp_lt_wagon_01"})if(propName.EndsWith(" "+n))return true;
     return false;
    }
    // Desert realm: buildings go to organized, path-safe slots — flanking the
    // travel lane at fixed offsets with their front face toward the path, so the
    // way stays clear instead of the old random edge/mid-lane scatter. The Gate_01
    // (whose only reliable portal is measured in Validation/door-facing.txt) is
    // optionally built across the lane as a pass-through arch (yaw 90 puts its
    // opening along the travel axis); its exact mesh collision keeps walls solid.
    static void PlaceDesertBuildings(Transform island,float width,float length,System.Random rng,Material material){
      string[] flank={"House_01","House_02","Tower_01","Ruin_01","Tent_01"};
     int n=width>=11f?3:2;
     float halfX=Mathf.Min(Mathf.Max(width*.5f-1.05f,1f),4.2f);
     float zf=Mathf.Max(.9f,length*.22f);
     bool gateway=rng.NextDouble()<0.35f;
     if(gateway)PlaceBuilding(island,"Gate_01",halfX,0,0f,rng,material,gateway:true);
     for(int i=0;i<n;i++){
      int side=(i%2==0)?1:-1;
      float z=(i==0)?-zf*1.15f:(i==1)?(n==3?0f:zf*1.15f):zf*1.15f;
      if(n==3&&i==1&&gateway)continue; // gateway occupies the center slot
      string name=flank[rng.Next(flank.Length)];
      PlaceBuilding(island,name,halfX,side,z,rng,material,false);
     }
    }
     static void PlaceBuilding(Transform island,string name,float xMag,int side,float z,System.Random rng,Material material,bool gateway){
      var source=Model("Desert",name);if(!source)return;
      float x=gateway?0f:side*xMag;
      // Buildings honour trap reservations too — a tent on the serpent statue
      // was possible because this path bypassed Place(). Probe with the real
      // footprint (houses are metres wide).
      if(!TrapArt.IsClear(island,new Vector3(x,.08f,z),FootprintRadius(source,3.5f)))return;
     float localY=.02f;
     bool valid=false;
     for(int attempt=0;attempt<6;attempt++){
      if(TrySurfaceY(island,x,z,out localY)){valid=true;break;}
      x*=.8f;z*=.8f;
     }
     if(!valid)return;
     var prop=Object.Instantiate(source,island);
     prop.name="Prop "+name;
     prop.transform.localPosition=new Vector3(x,localY,z);
     var baseRot=source.transform.localRotation;
     // Gateway: gate across the lane (yaw 90 aims its portal down the route); flank
     // buildings face the path with the same side so the layout reads as rows.
     float yaw=gateway?90f:(side==-1?0f:180f);
     prop.transform.localRotation=Quaternion.AngleAxis(yaw,Vector3.up)*baseRot;
     Fit(prop,2.6f+(float)rng.NextDouble()*.9f);
     var groundRenderers=prop.GetComponentsInChildren<Renderer>(true);
     if(groundRenderers.Length>0){
      Bounds gb=groundRenderers[0].bounds;
      for(int i=1;i<groundRenderers.Length;i++)gb.Encapsulate(groundRenderers[i].bounds);
      float surfaceY=island.TransformPoint(new Vector3(x,localY,z)).y;
      prop.transform.position+=Vector3.up*(surfaceY-gb.min.y);
     }
     AddCollider(prop);
     foreach(var renderer in prop.GetComponentsInChildren<Renderer>(true)){renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;}
    }
   static GameObject CharModel(string name){
    string key="Char/"+name;
    if(cache.TryGetValue(key,out var cached))return cached;
    var model=Resources.Load<GameObject>("Characters/"+name);
    cache[key]=model;return model;
   }
   static Material Stone(){
    if(stoneMat)return stoneMat;
    stoneMat=new Material(Shader.Find("Standard")){name="Petrified stone"};
    stoneMat.color=new Color(.52f,.5f,.47f);stoneMat.SetFloat("_Metallic",.05f);stoneMat.SetFloat("_Glossiness",.4f);
    return stoneMat;
   }
   static Material GlowMat(Color c){
    string key=ColorUtility.ToHtmlStringRGB(c);
    if(glowMats.TryGetValue(key,out var m))return m;
    m=new Material(Shader.Find("Standard")){name="Prop glow "+key};
    m.SetColor("_Color",c);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*1.6f);
    m.SetFloat("_Metallic",0f);m.SetFloat("_Glossiness",.3f);glowMats[key]=m;return m;
   }
    // Petrified guardians: fallen Flyer/Bomber/Summoner/Elite meshes in stone,
   // flanking gate arches and the boss arena. Named "Prop Statue *" so the
   // shared AddCollider gives them a plain box.
   static void PlaceStatue(Transform island,string name,float x,float z,float yaw,float height){
    var source=CharModel(name);if(!source)return;
    float localY=.02f;
    bool valid=false;
    for(int attempt=0;attempt<6;attempt++){
     if(TrySurfaceY(island,x,z,out localY)){valid=true;break;}
     x*=.8f;z*=.8f;
    }
    if(!valid)return;
    if(!TrapArt.IsClear(island,new Vector3(x,localY,z),1.0f))return;
    var prop=Object.Instantiate(source,island);
    prop.name="Prop Statue "+name;
    prop.transform.localPosition=new Vector3(x,localY,z);
    prop.transform.localRotation=Quaternion.AngleAxis(yaw,Vector3.up)*source.transform.localRotation;
    Fit(prop,height);
    var groundRenderers=prop.GetComponentsInChildren<Renderer>(true);
    if(groundRenderers.Length>0){
      Bounds gb=groundRenderers[0].bounds;
      for(int i=1;i<groundRenderers.Length;i++)gb.Encapsulate(groundRenderers[i].bounds);
       float surfaceY=island.TransformPoint(new Vector3(x,localY,z)).y;
        prop.transform.position+=Vector3.up*(surfaceY-gb.min.y);
       }
       AddCollider(prop);
     foreach(var renderer in prop.GetComponentsInChildren<Renderer>(true)){renderer.sharedMaterial=Stone();renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;}
    }
    static void PlaceBanner(Transform island,float x,float z){
    float localY=.02f;
    bool valid=false;
    for(int attempt=0;attempt<6;attempt++){
     if(TrySurfaceY(island,x,z,out localY)){valid=true;break;}
     x*=.8f;z*=.8f;
    }
    if(!valid)return;
    if(!TrapArt.IsClear(island,new Vector3(x,localY,z),.9f))return;
    string modelName=x<0?"RallyBanner":"WatchkeeperBeacon";
    var source=Resources.Load<GameObject>("Props/Expansion/"+modelName);
    if(!source)return;
    var go=Object.Instantiate(source,island);
    go.name="Prop "+modelName;
    go.transform.localPosition=new Vector3(x,localY,z);
    Fit(go,2.2f);
    var rs=go.GetComponentsInChildren<Renderer>(true);
    if(rs.Length>0){
     Bounds gb=rs[0].bounds;for(int i=1;i<rs.Length;i++)gb.Encapsulate(rs[i].bounds);
     float surfaceY=island.TransformPoint(new Vector3(x,localY,z)).y;
     go.transform.position+=Vector3.up*(surfaceY-gb.min.y);
    }
    var tex=Resources.Load<Texture2D>("Props/Expansion/Textures/"+modelName+"_basecolor");
    var mat=new Material(Shader.Find("Standard")){name="Banner "+modelName,color=Color.white};
    if(tex)mat.mainTexture=tex;mat.SetFloat("_Glossiness",.28f);
    foreach(var r in rs){r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
    AddCollider(go);
   }
   static void PlaceLantern(Transform island,float x,float z){
    PlaceBanner(island,x,z);
   }
   // Interactive props: crates/barrels to smash, an occasional pushable block.
   static void PlaceBreakables(Transform island,int realm,float width,float length,System.Random rng){
    float halfX=Mathf.Max(.7f,width*.5f-1.1f);
    Color wood=realm==0?new Color(.5f,.36f,.2f):realm==1?new Color(.66f,.46f,.24f):new Color(.48f,.42f,.36f);
    int n=1+rng.Next(0,3);
    for(int i=0;i<n;i++){
     int side=rng.Next(0,2)==0?-1:1;
     float x=side*Mathf.Min(halfX,1.2f+(float)rng.NextDouble()*halfX);
     float z=((float)rng.NextDouble()-.5f)*Mathf.Max(.6f,length-1.2f);
     float localY=.02f;
     bool valid=false;
     for(int attempt=0;attempt<6;attempt++){
      if(TrySurfaceY(island,x,z,out localY)){valid=true;break;}
      x*=.8f;z*=.8f;
     }
     if(!valid)continue;
      if(!TrapArt.IsClear(island,new Vector3(x,localY,z),.9f))continue;
      BreakableCrate.Place(island,new Vector3(x,localY,z),wood,rng.NextDouble()<.4f);
    }
    if(width>8f&&rng.NextDouble()<.3f){
     float bx=(rng.Next(0,2)==0?-1:1)*1.4f;
     float bz=((float)rng.NextDouble()-.5f)*2f;
     float localY=.02f;
     if(TrySurfaceY(island,bx,bz,out localY)){
      if(!TrapArt.IsClear(island,new Vector3(bx,localY,bz),1f))return;
      PushableBlock.Place(island,new Vector3(bx,localY,bz),new Color(.45f,.42f,.4f));
     }
    }
   }
    static void PlaceOrnaments(Transform island,int realm,float width,float length,System.Random rng){
     float halfX=Mathf.Max(.6f,width*.5f-1.2f);
    if(realm==1&&rng.NextDouble()<.35){
     PlaceBanner(island,-(halfX-.4f),-1.4f);PlaceBanner(island,halfX-.4f,1.4f);
    }
    if(realm==3&&rng.NextDouble()<.4){
     PlaceBanner(island,-(halfX-.4f),-1.4f);PlaceBanner(island,halfX-.4f,1.4f);
    }
    PlaceBreakables(island,realm,width,length,rng);
   }
   static void Fit(GameObject prop,float targetHeight){
   var renderers=prop.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0)return;
   Bounds bounds=renderers[0].bounds;
   for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
   float height=bounds.size.y;if(height>1e-4f)prop.transform.localScale=Vector3.one*(prop.transform.localScale.x*targetHeight/height);
  }
 }
}
