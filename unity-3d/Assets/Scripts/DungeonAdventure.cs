using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 public partial class Enemy {public bool DungeonShield;}
 public partial class RealmGame {public DungeonAdventure Crypt {get;private set;}public List<Vector3> NavigationRoute=>Crypt&&Crypt.Active?Crypt.Route:World.Route;}

 public readonly struct DungeonSpec {
  public readonly int Index,Chapter,RealmIndex,MiniBossKind,Room1KindA,Room1KindB,Room3KindA,Room3KindB,RewardGold,RewardShards,RewardWeaponIdx,RewardRelic,ChronicleId;
  public readonly float MiniBossHp;
  public readonly string Name,ReturnLabel,MiniBossName;
  public readonly string[] RoomNames;
  public readonly Color AccentColor;
  public DungeonSpec(int index,int chapter,int realmIndex,string name,string returnLabel,string[] roomNames,
   string miniBossName,int miniBossKind,float miniBossHp,int r1A,int r1B,int r3A,int r3B,
   int gold,int shards,int weaponIdx,int relic,int chronicleId,Color accentColor){
   Index=index;Chapter=chapter;RealmIndex=realmIndex;Name=name;ReturnLabel=returnLabel;RoomNames=roomNames;
   MiniBossName=miniBossName;MiniBossKind=miniBossKind;MiniBossHp=miniBossHp;
   Room1KindA=r1A;Room1KindB=r1B;Room3KindA=r3A;Room3KindB=r3B;
   RewardGold=gold;RewardShards=shards;RewardWeaponIdx=weaponIdx;RewardRelic=relic;ChronicleId=chronicleId;AccentColor=accentColor;
  }
 }

 // Six secret optional dungeons across the six realms (starting with Ch 3 Oathkeeper's Crypt).
 public sealed class DungeonAdventure:MonoBehaviour {
  public static readonly DungeonSpec[] Specs={
   new DungeonSpec(0,3,0,"OATHKEEPER'S CRYPT","RETURN TO ROOTBOUND RUINS",
    new[]{"THE LOST OATH","HALL OF WATCHERS","THE THREEFOLD CIPHER","THE BROKEN GUARD","OATHKEEPER'S VIGIL"},
    "THE OATHKEEPER",19,26f,19,7,24,17,150,10,0,6,14,new Color(.35f,.85f,1f)),
   new DungeonSpec(1,6,1,"SUNKEN SUN VAULT","RETURN TO TEMPLE OF KEYS",
    new[]{"SUNKEN THRESHOLD","SCORCHED GALLERY","SAND-CLOCK CIPHER","ASHEN BASTION","SANCTUM OF PYRES"},
    "ASHEN SENTRY",25,34f,25,1,23,17,210,12,1,-1,15,new Color(1f,.62f,.24f)),
   new DungeonSpec(2,9,2,"FROSTSPIRE CATACOMB","RETURN TO CRYSTAL HOLLOW",
    new[]{"GLACIAL STEP","RIMEHALL WATCHERS","CHILLED TRIAD","WINTER'S BULWARK","SPIREKEEPER'S ALTAR"},
    "RIME SENTINEL",19,42f,3,7,20,17,260,14,2,-1,16,new Color(.35f,.86f,1f)),
   new DungeonSpec(3,12,3,"CINDER FOUNDRY","RETURN TO BRIMSTONE RAMPART",
    new[]{"SLAG ENTRYWAY","FURNACE GUARD","MOLTEN CIPHER","ANVIL COURT","FOUNDRY WARDEN'S SEAT"},
    "FORGE WARDEN",24,52f,4,23,20,17,320,16,3,-1,17,new Color(1f,.38f,.24f)),
   new DungeonSpec(4,17,4,"SKYBREAKER RELAY","RETURN TO THUNDERWATCH REST",
    new[]{"WINDWARD LANDING","COPPER CLOISTER","STORMCALL CIPHER","GALE COURT","TEMPEST PRELATE'S PERCH"},
    "TEMPEST PRELATE",26,64f,26,27,26,27,380,18,4,-1,18,new Color(.42f,.76f,1f)),
   new DungeonSpec(5,22,5,"SHATTERED OBSERVATORY","RETURN TO ARCHIVIST'S REST",
    new[]{"ECLIPSE THRESHOLD","LUNAR CORRIDOR","STARLIGHT CIPHER","ORBITAL COURT","KEEPER'S ASTROLABE"},
    "STAR KEEPER",29,78f,29,30,29,30,450,22,5,-1,19,new Color(.72f,.48f,1f))
  };

  public static int IndexForChapter(int chapter){for(int i=0;i<Specs.Length;i++)if(Specs[i].Chapter==chapter)return i;return -1;}
  public static DungeonSpec? SpecForChapter(int chapter){int idx=IndexForChapter(chapter);return idx>=0?Specs[idx]:(DungeonSpec?)null;}

  public int SpecIndex {get;private set;}
  public DungeonSpec Spec=>Specs[Mathf.Clamp(SpecIndex,0,Specs.Length-1)];
  public bool Active {get;private set;}public int Room {get;private set;}public int PuzzleCount {get;private set;}
  public Transform Entrance {get;private set;}public readonly List<Transform> Islands=new List<Transform>();public readonly List<Enemy> Foes=new List<Enemy>();public readonly List<DungeonFocus> Foci=new List<DungeonFocus>();
  readonly List<GameObject> mainObjects=new List<GameObject>();readonly List<bool> mainActive=new List<bool>();readonly List<Vector3> arrivals=new List<Vector3>();
  readonly List<Transform> exits=new List<Transform>();Vector3 returnPoint,oldCheckpoint;bool oldCheckpointActive,built;float entranceDwell,exitDwell;bool needsExit=true;
  RealmGame Game=>RealmGame.I;
  public List<Vector3> Route=>arrivals;
  public string Status=>Room>=5?(SpecIndex==0?"CRYPT RESTORED":Spec.Name+" RESTORED"):((SpecIndex==0?"CRYPT ":"VAULT ")+(Room+1)+"/5");
  public string[] RoomNames=>Spec.RoomNames;
  public static DungeonAdventure Build(RealmGame g){
   int idx=IndexForChapter(g.Level);if(idx<0)return null;
   var spec=Specs[idx];
   var d=g.World.gameObject.AddComponent<DungeonAdventure>();d.SpecIndex=idx;
   Transform host=null;Vector3 spot=Vector3.zero;
   if(g.Adventure!=null&&g.Adventure.Branch){
    host=g.Adventure.Branch;spot=ExpansionChapter.ClearSpot(g.World,host,host.position+(idx==0?Vector3.right*2.6f:new Vector3(-2.6f,0f,1.8f)));
   }else if(g.World.Exploration!=null&&g.World.Exploration.Sites.Count>9){
    host=g.World.Exploration.Sites[9].transform;
    spot=ExpansionChapter.ClearSpot(g.World,host,host.position+new Vector3(4.2f,0,-2.6f));
   }
   if(!host)return d;
   d.Entrance=Marker(host,spot,spec.Name+" — STAND TO ENTER",spec.AccentColor,true,idx);
   return d;
  }
  static readonly Dictionary<string,Material> cryptMaterials=new Dictionary<string,Material>();
  static GameObject PlaceCryptModel(string name,Transform parent,Vector3 pos,Vector3 scale,bool solid=false,Color? accent=null){
   var prefab=Resources.Load<GameObject>("Props/Crypt/"+name);
   if(!prefab)return null;
   var go=new GameObject("Crypt "+name);go.transform.SetParent(parent,false);
   go.transform.localPosition=pos;go.transform.localScale=scale;
   var model=Instantiate(prefab,go.transform,false);
   var renderers=model.GetComponentsInChildren<Renderer>();
   if(renderers.Length>0){
    Bounds b=renderers[0].bounds;
    foreach(var r in renderers)b.Encapsulate(r.bounds);
    model.transform.position+=go.transform.position-new Vector3(b.center.x,b.min.y,b.center.z);
   }
   if(!cryptMaterials.TryGetValue(name,out var mat)||!mat){
    mat=new Material(Shader.Find("Standard")??Shader.Find("Mobile/Diffuse")){name="Crypt "+name};
    var tex=Resources.Load<Texture2D>("Props/Crypt/Textures/"+name+"_basecolor");
    var norm=Resources.Load<Texture2D>("Props/Crypt/Textures/"+name+"_normal");
    if(tex)mat.mainTexture=tex;
    mat.SetFloat("_Glossiness",.22f);
    mat.SetFloat("_Metallic",.18f);
    if(norm){
     mat.SetTexture("_BumpMap",norm);
     mat.SetFloat("_BumpScale",1f);
     mat.EnableKeyword("_NORMALMAP");
    }
    cryptMaterials[name]=mat;
   }
   foreach(var r in go.GetComponentsInChildren<Renderer>()){
    r.sharedMaterial=mat;
    if(accent.HasValue&&accent.Value!=Color.white){
     var block=new MaterialPropertyBlock();
     r.GetPropertyBlock(block);
     block.SetColor("_EmissionColor",accent.Value*.4f);
     r.SetPropertyBlock(block);
    }
   }
   if(solid)foreach(var mesh in go.GetComponentsInChildren<MeshFilter>()){
    var c=mesh.gameObject.AddComponent<MeshCollider>();
    c.sharedMesh=mesh.sharedMesh;
   }
   return go;
  }
  internal static Transform Marker(Transform parent,Vector3 point,string caption,Color color,bool entrance=false,int index=0){
   var go=new GameObject("Crypt "+caption);go.transform.SetParent(parent,false);go.transform.position=point;
   string assetPath;
   if(entrance){
    assetPath=index%2==0?"Props/Crypt/CryptEntrance":"Props/Expansion/PortalArch";
   }else if(caption.Contains("RETURN")){
    assetPath=index%2==0?"Props/Expansion/PortalArch":"Props/Crypt/CryptEntrance";
   }else if(caption.Contains("EMBER CIPHER")){
    assetPath="Props/Expansion/EmberFocus";
   }else if(caption.Contains("FROST CIPHER")){
    assetPath="Props/Expansion/FrostFocus";
   }else if(caption.Contains("GALE CIPHER")){
    assetPath="Props/Expansion/GaleFocus";
   }else{
    string[] altarPool={"Props/Crypt/CryptMemoryAltar","Props/Expansion/SealStone","Props/Expansion/CrystalShrine"};
    assetPath=altarPool[index%altarPool.Length];
   }
   var model=ExpansionChapter.PlacePuzzleModel(assetPath,go.transform,color,out float height);
   if(!model){
    var fallback=new GameObject("Crypt memory crystal");fallback.transform.SetParent(go.transform,false);fallback.transform.localPosition=new Vector3(0,.75f,.72f);fallback.transform.localScale=Vector3.one*.65f;RelicArt.Gem(fallback.transform,color);
    height=1.6f;
   }
   ExpansionChapter.ClearOverlappingProps(parent,point,model?model.transform.position:point,1.45f);
   Vector3 labelOffset=model?model.transform.localPosition:Vector3.zero;
   var label=new GameObject("Crypt inscription");label.transform.SetParent(go.transform,false);label.transform.localPosition=labelOffset+Vector3.up*(height+.35f);var t=label.AddComponent<TextMesh>();LocalizedWorldText.Set(t,caption);t.fontSize=36;t.characterSize=.036f;t.anchor=TextAnchor.MiddleCenter;t.color=new Color(1f,.89f,.6f);var font=Resources.Load<Font>("UI/Fonts/Cinzel-Bold");if(font){t.font=font;t.GetComponent<Renderer>().sharedMaterial=font.material;}label.AddComponent<ExpansionBillboard>();
   return go.transform;
  }
  void BuildRoute(){
   var g=Game;var spec=Spec;
   // Snapshot actual active flags; hidden/disabled chapter objects must stay so on return.
   foreach(Transform child in g.World.transform)if(child!=g.Player.transform&&!child.GetComponent<Light>()){mainObjects.Add(child.gameObject);mainActive.Add(child.gameObject.activeSelf);}
   for(int room=0;room<5;room++){
    var island=g.World.AdventureIsland(new Vector3(1000+(room%2)*1.2f,0,room*17f),700+SpecIndex*10+room).transform;Islands.Add(island);
    var deckObj=PlaceCryptModel("CryptRoomDeck",island,Vector3.zero,new Vector3(14,1,14),true,spec.AccentColor);
    if(deckObj){
     var walkCol=deckObj.AddComponent<BoxCollider>();
     walkCol.name="WalkableDeck";
     walkCol.center=new Vector3(0,.22f,0);
     walkCol.size=new Vector3(13.6f,.44f,13.6f);
    }
    Physics.SyncTransforms();
    Vector3 arrival=ExpansionChapter.ClearSpot(g.World,island,island.position+Vector3.back*4f);arrivals.Add(arrival+Vector3.up*.25f);
    exits.Add(Marker(island,ExpansionChapter.ClearSpot(g.World,island,island.position+new Vector3(-3f,0,-3f)),spec.ReturnLabel,new Color(.5f,.8f,1f),false,room));
    var altar=Marker(island,ExpansionChapter.ClearSpot(g.World,island,island.position+Vector3.forward*2.5f),RoomNames[room],new Color(1f,.76f,.28f),false,room);
    var focus=altar.gameObject.AddComponent<DungeonFocus>();focus.Owner=this;focus.Room=room;focus.Order=-1;Foci.Add(focus);
    PlaceArch(island);
    if(room==2){for(int order=0;order<3;order++){var marker=Marker(island,ExpansionChapter.ClearSpot(g.World,island,island.position+new Vector3((order-1)*3f,0,-.7f)),new[]{"EMBER","FROST","GALE"}[order]+" CIPHER",RealmGame.ElementColors[order],false,order);var f=marker.gameObject.AddComponent<DungeonFocus>();f.Owner=this;f.Room=room;f.Order=order;Foci.Add(f);}}
    if(room==3&&SpecIndex>0){
     Vector3 hSpot=new Vector3(-4.4f,.06f,0f);
     if(SpecIndex==2)FrostTotem.Place(island,hSpot,spec.AccentColor,Color.gray);
     else if(SpecIndex==4)WindVent.Place(island,hSpot,Vector3.right,spec.AccentColor);
     else FlameBrazier.Place(island,hSpot,spec.AccentColor,Color.gray);
    }
   }
   built=true;
  }
  static void PlaceArch(Transform island){
   var go=PlaceCryptModel("CryptArch",island,new Vector3(4f,0,2.5f),Vector3.one*1.2f,true);
   if(!go)return;
   go.name="Prop Crypt arch";
   var renderers=go.GetComponentsInChildren<Renderer>();if(renderers.Length==0){Destroy(go);return;}
   Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
   if(!ChapterLayout.Supported(island,go.transform,bounds,out float deck)){Destroy(go);return;}
   go.transform.position+=Vector3.up*(deck-bounds.min.y);
   TrapArt.Reserve(island,island.InverseTransformPoint(go.transform.position),Mathf.Max(bounds.extents.x,bounds.extents.z)+.3f);
  }
  Enemy Spawn(Transform island,int kind,Vector3 offset,int room){var foe=Game.World.SpawnExpansionCompanion(island,kind,offset);foe.gameObject.name="Crypt room "+room+" defender";foe.gameObject.AddComponent<DungeonDefender>().Room=room;Foes.Add(foe);return foe;}
  public bool Enter(){
   var g=Game;if(Active||g.Screen!=GameScreen.Playing||!Entrance)return false;
   // Optional elite protects the entrance; don't allow free escape from its fight.
   if(g.Adventure&&g.Adventure.OptionalElite&&g.Adventure.OptionalElite.Health>0){g.Tell($"Defeat {g.Adventure.Definition.Secret} before entering {Spec.Name}.",4f);return false;}
   g.Save.NormalizeBuild();
   returnPoint=Entrance.position+Vector3.back*.8f+Vector3.up*.05f;oldCheckpoint=g.Checkpoint;oldCheckpointActive=g.CheckpointActive;
   if(!built)BuildRoute();foreach(var obj in mainObjects)if(obj)obj.SetActive(false);foreach(var island in Islands)island.gameObject.SetActive(true);
   bool cleared=SpecIndex==0?g.Save.cryptCleared:g.Save.dungeonsCleared[SpecIndex];
   int savedRoom=SpecIndex==0?g.Save.cryptRoom:g.Save.dungeonRooms[SpecIndex];
   Room=cleared?0:Mathf.Clamp(savedRoom,0,4);PuzzleCount=0;Active=true;ResetEncounters();ActivateRoom();g.Player.Warp(arrivals[Room]);RealmVeil.Reveal();g.Checkpoint=arrivals[Room];g.CheckpointActive=true;needsExit=true;entranceDwell=exitDwell=0;g.Tell(Spec.Name+": "+Instruction(),6f);return true;
  }
  void ResetEncounters(){
   var spec=Spec;
   foreach(var foe in Foes)if(foe){foe.Health=0;foe.gameObject.SetActive(false);Destroy(foe.gameObject);}Foes.Clear();
   foreach(var focus in Foci)if(focus)focus.Completed=focus.Room<Room;
   for(int room=Room;room<5;room++){
    var island=Islands[room];if(room==1){Spawn(island,spec.Room1KindA,new Vector3(-2,0,0),room).DungeonShield=true;Spawn(island,spec.Room1KindB,new Vector3(2,0,1),room);}
    if(room==3){Spawn(island,spec.Room3KindA,new Vector3(-2,0,0),room);Spawn(island,spec.Room3KindB,new Vector3(2,0,1),room);}
    if(room==4){var keeper=Spawn(island,spec.MiniBossKind,new Vector3(0,0,0),room);keeper.DisplayName=spec.MiniBossName;keeper.NamedSignature=6;keeper.Health=keeper.MaxHealth=spec.MiniBossHp;}
   }
  }
  void ActivateRoom(){
   bool cleared=SpecIndex==0?Game.Save.cryptCleared:Game.Save.dungeonsCleared[SpecIndex];
   foreach(var foe in Foes)if(foe){var role=foe.GetComponent<DungeonDefender>();foe.gameObject.SetActive(Active&&role.Room==Room&&foe.Health>0);}
   foreach(var focus in Foci)if(focus)focus.gameObject.SetActive(focus.Room>=Room||cleared);
  }
  string Instruction()=>Room==0?"Read the oath at the golden memory crystal. Return shrines can leave the dungeon at any time.":Room==1?"Defeat the shield watcher and caster, then restore the memory crystal.":Room==2?"Attune the three cipher crystals in order: Ember, Frost, Gale. Then restore the memory crystal.":Room==3?"Clear the defenders and restore the memory crystal.":Room==4?$"Defeat {Spec.MiniBossName}, then restore the final memory crystal.":"Dungeon restored. Stand at a return shrine to leave.";
  public bool CanRestore(DungeonFocus f){if(!Active||Room>=5||f.Room!=Room||f.Completed)return false;if(f.Order>=0)return Room==2&&f.Order==PuzzleCount&&Game.Player.Power==f.Order;if(Room==2&&PuzzleCount<3)return false;foreach(var e in Foes)if(e&&e.Health>0&&e.GetComponent<DungeonDefender>().Room==Room)return false;return true;}
  public void Restore(DungeonFocus f){if(!CanRestore(f))return;f.Completed=true;ObjectiveRestoration.Activate(f.gameObject);if(f.Order>=0){PuzzleCount++;Game.Sound("checkpoint");Game.Tell("Cipher attuned "+PuzzleCount+"/3. "+Instruction(),4f);return;}
   Room++;
   Game.Save.NormalizeBuild();
   bool already=SpecIndex==0?Game.Save.cryptCleared:Game.Save.dungeonsCleared[SpecIndex];
   if(!already){
    Game.Save.dungeonRooms[SpecIndex]=Room;
    if(SpecIndex==0)Game.Save.cryptRoom=Room;
    Game.Persist();
   }
   Game.Sound("checkpoint");Vfx.Play("ga_vfx_Portal_01",f.transform.position+Vector3.up*.5f,Quaternion.identity,1.2f);
   if(Room>=5){CompleteDungeon();return;}ActivateRoom();Game.Checkpoint=arrivals[Room];Game.CheckpointActive=true;Game.Tell("Vault memory restored. "+Instruction(),6f);
  }
  void CompleteDungeon(){
   var g=Game;var spec=Spec;g.Save.NormalizeBuild();
   bool already=SpecIndex==0?g.Save.cryptCleared:g.Save.dungeonsCleared[SpecIndex];
   if(!already){
    g.Save.dungeonsCleared[SpecIndex]=true;g.Save.dungeonRooms[SpecIndex]=5;
    if(SpecIndex==0){g.Save.cryptCleared=true;g.Save.cryptRoom=5;if(g.Save.wayfinderQuest==3)g.Save.wayfinderQuest=4;}
    g.Save.coins+=spec.RewardGold;g.Save.realmShards+=spec.RewardShards;
    int wIdx=Mathf.Clamp(spec.RewardWeaponIdx,0,ChestSystem.DungeonTreasureWeapons.Length-1);
    ChestSystem.GrantCuratedWeapon(g,ChestSystem.DungeonTreasureWeapons[wIdx],spec.Name);
    if(spec.RewardRelic>=0)BuildProgression.Unlock(g,spec.RewardRelic);
    ChronicleArchive.Unlock(g,spec.ChronicleId,true);
    g.Persist();
    g.Tell($"{spec.Name} RESTORED: +{spec.RewardShards} Shards & +{spec.RewardGold} Gold banked!",7f);
   }else{
    g.Save.dungeonReplayCount[SpecIndex]++;
    BuildProgression.AddMasteryXp(g.Save,g.CurrentWeapon,60);
    g.Save.realmShards+=4;g.Save.coins+=80;
    g.Persist();
    g.Tell($"{spec.Name} REPLAY REWARD: +60 Mastery XP, +4 Shards & +80 Gold!",6f);
   }
   ActivateRoom();
  }
  public void Leave(){if(!Active)return;Active=false;foreach(var foe in Foes)if(foe)foe.gameObject.SetActive(false);foreach(var island in Islands)if(island)island.gameObject.SetActive(false);for(int i=0;i<mainObjects.Count;i++)if(mainObjects[i])mainObjects[i].SetActive(mainActive[i]);Game.Checkpoint=oldCheckpoint;Game.CheckpointActive=oldCheckpointActive;Game.Player.Warp(returnPoint);RealmVeil.Reveal();needsExit=true;exitDwell=entranceDwell=0;Game.Tell($"Returned from {Spec.Name}. Progress is saved.",5f);}
  void Update(){var g=Game;if(!g||!g.Player||g.Screen!=GameScreen.Playing)return;
   if(!Active){if(!Entrance)return;bool near=ExpansionChapter.NearPointOrModel(g.Player.transform.position,Entrance,1.65f);if(needsExit){if(!near)needsExit=false;return;}entranceDwell=near&&g.Player.Grounded&&g.Player.HorizontalSpeed<.5f?entranceDwell+Time.deltaTime:0;InteractionCountdown.Report(Entrance,entranceDwell,1.2f,"ENTERING");if(entranceDwell>=1.2f){entranceDwell=0;Enter();}return;}
   Transform exit=null;foreach(var t in exits)if(ExpansionChapter.NearPointOrModel(g.Player.transform.position,t,1.5f)){exit=t;break;}
   exitDwell=exit&&g.Player.Grounded&&g.Player.HorizontalSpeed<.5f?exitDwell+Time.deltaTime:0;InteractionCountdown.Report(exit,exitDwell,1.2f,"LEAVING");if(exitDwell>=1.2f){Leave();return;}
  }
 }
 public sealed class DungeonFocus:MonoBehaviour {
  public DungeonAdventure Owner;public int Room,Order;public bool Completed;float dwell;
  void Update(){var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!Owner.CanRestore(this)) {dwell=0;return;}bool ready=g.Player.Grounded&&g.Player.HorizontalSpeed<.5f&&ExpansionChapter.NearPointOrModel(g.Player.transform.position,transform,1.65f);dwell=ready?dwell+Time.deltaTime:0;float duration=.85f*BuildProgression.ChannelMultiplier(g.Save);InteractionCountdown.Report(transform,dwell,duration,"RESTORING");if(dwell>=duration)Owner.Restore(this);}
 }
 public sealed class DungeonDefender:MonoBehaviour {public int Room;}
}
