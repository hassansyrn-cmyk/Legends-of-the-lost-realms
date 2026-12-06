using System;
using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // Authored campaign objectives. Progress belongs to the run, survives checkpoint
 // retries, and is discarded only when a chapter is restarted.
 public sealed class ExpansionChapter:MonoBehaviour {
  public static bool EnabledFor(int chapter)=>chapter>=1&&chapter<=15;
  public readonly List<ExpansionNode> Nodes=new List<ExpansionNode>();
  public Enemy OptionalElite {get;private set;}
  public Transform Branch {get;private set;}
  public bool BranchVisited {get;private set;}
  public bool RewardClaimed {get;private set;}
  public ChapterAdventure Definition=>ChapterAdventure.Get(level);
  public int CompletedCount {get{int count=0;foreach(var n in Nodes)if(n.Completed)count++;return count;}}
  public bool Ready=>CompletedCount==Nodes.Count&&Nodes.Count>0&&(Definition.Kind!=AdventureKind.Guardian||!Game.Enemies.Exists(e=>e&&e.Boss&&e.Health>0));
  public string Counter=>Ready?"GATE RESTORED":CompletedCount==Nodes.Count?"GUARDIAN REMAINS":Definition.Label+" "+CompletedCount+"/"+Nodes.Count;
  public string Objective=>Ready?"The realm gate is restored. Follow the golden trail.":Definition.Instruction;
  public string SealText=>"Realm gate sealed — "+Counter+". "+Objective;
  public Vector3 SecretPosition=>secretPoint.position;
  public int GoldReward=>Definition.EliteKind>=0?60+level*5:25+level*3;
  public int GemReward=>Definition.EliteKind>=0?4:2;
  int level;Transform choice,shortcutStart,shortcutEnd,secretPoint;float choiceDwell,shortcutDwell,shortcutCooldown,secretDwell;bool shortcutNeedsExit;string lastHint;
  RealmGame Game=>RealmGame.I;
  public static void Reserve(Transform island,int stage,int index){
   if(!EnabledFor(stage)||Array.IndexOf(ChapterAdventure.Get(stage).Route,index)<0)return;
   TrapArt.Reserve(island,new Vector3(0,.05f,-2.5f),2.3f);
   if(stage==2&&index==7)TrapArt.Reserve(island,new Vector3(3f,.05f,-2.5f),2.0f);
   if(stage==6)TrapArt.Reserve(island,new Vector3(-2.5f,.05f,-2.5f),2.2f);
  }
  public static ExpansionChapter Build(RealmWorld world,int stage){
   if(!EnabledFor(stage))return null;
   var c=world.gameObject.AddComponent<ExpansionChapter>();c.level=stage;
   int[] route=c.Definition.Route;
   for(int i=0;i<route.Length;i++){
    Transform island=Nearest(world,world.Route[route[i]]);Vector3 p=ClearSpot(world,island,world.Route[route[i]]+Vector3.back*2.5f);
    var node=c.MakeNode(island,p,i,c.Definition.Elements!=null?new[]{"EMBER","FROST","GALE"}[c.Definition.Elements[i]]+" "+c.Definition.Label:c.Definition.Label+" "+(i+1));
    node.Element=c.Definition.Elements!=null?c.Definition.Elements[i]:-1;node.DwellTime=c.Definition.Kind==AdventureKind.Ritual?2.5f:.85f;
    if(c.Definition.Guarded)foreach(var foe in RealmGame.I.Enemies)if(foe&&Vector3.Distance(foe.transform.position,world.Route[route[i]])<7f)node.Guards.Add(foe);
    c.Nodes.Add(node);
   }
   // The second crossing can be restored from either flank, not two extra chores.
   if(stage==2){var n=c.Nodes[1];Vector3 p=ClearSpot(world,n.transform.parent,n.transform.position+Vector3.right*3f);c.choice=c.Decoration(n.transform.parent,p,"ALTERNATE BEACON",new Color(.35f,.8f,1f),2);}
   if(stage==6){c.shortcutStart=c.Decoration(c.Nodes[0].transform.parent,ClearSpot(world,c.Nodes[0].transform.parent,c.Nodes[0].transform.position+Vector3.left*2.5f),"RETURN PASSAGE",Color.cyan,0);c.shortcutEnd=c.Decoration(c.Nodes[1].transform.parent,ClearSpot(world,c.Nodes[1].transform.parent,c.Nodes[1].transform.position+Vector3.left*2.5f),"RETURN PASSAGE",Color.cyan,1);}
   Vector3 branchPoint=world.Route[4]+new Vector3(-9.5f,.4f,0);c.Branch=Nearest(world,world.IsBoss?world.Route[1]:branchPoint);
   if(c.Definition.EliteKind>=0){
    c.OptionalElite=world.SpawnExpansionElite(c.Branch,c.Definition.EliteKind);
    c.OptionalElite.DisplayName=c.Definition.Secret;c.OptionalElite.NamedSignature=c.Definition.Signature;
    c.OptionalElite.MaxHealth*=1.4f;c.OptionalElite.Health=c.OptionalElite.MaxHealth;
   }
   c.secretPoint=c.Decoration(c.Branch,ClearSpot(world,c.Branch,c.Branch.position+(world.IsBoss?new Vector3(2.8f,0,2f):Vector3.back*2.6f)),"OPTIONAL: "+c.Definition.Secret,new Color(1f,.78f,.3f),stage);
   return c;
  }
  public static Transform Nearest(RealmWorld world,Vector3 point){Transform best=null;float distance=float.MaxValue;foreach(Transform t in world.transform){if(t.name!="Island")continue;float d=(t.position-point).sqrMagnitude;if(d<distance){distance=d;best=t;}}return best;}
  internal static bool ObjectiveSpotClear(Vector3 point,Transform world,float radius){
    var rw=world?world.GetComponent<RealmWorld>():null;
    if(rw&&InteractionClearance.IsNearTrap(rw,point,2.3f))return false;
   if(!RealmTrials.ShrineClear(point,world,radius))return false;
   foreach(var collider in Physics.OverlapCapsule(point+Vector3.up*.25f,point+Vector3.up*1.6f,radius,~0,QueryTriggerInteraction.Ignore)){
    for(var t=collider.transform;t&&t!=world;t=t.parent){
     if(t.name.StartsWith("Adventure ")||t.name.StartsWith("Crypt ")||t.name.StartsWith("Optional trial")||t.GetComponent<RealmCheckpoint>()||t.GetComponent<BouncePad>()||t.GetComponent<RealmGate>())return false;
    }
   }
   return true;
  }
  internal static bool ModelSpotClear(Vector3 point,Transform world,float radius){
    var rw=world?world.GetComponent<RealmWorld>():null;
    if(rw&&InteractionClearance.IsNearTrap(rw,point,2.2f))return false;
   foreach(var collider in Physics.OverlapCapsule(point+Vector3.up*.25f,point+Vector3.up*1.6f,radius,~0,QueryTriggerInteraction.Ignore)){
    for(var t=collider.transform;t&&t!=world;t=t.parent){
     if(ChapterLayout.IsTrap(t)||t.GetComponent<Enemy>()||t.name.StartsWith("Adventure ")||t.name.StartsWith("Crypt ")||t.name.StartsWith("Optional trial")||t.GetComponent<RealmCheckpoint>()||t.GetComponent<BouncePad>()||t.GetComponent<RealmGate>())return false;
    }
   }
   return true;
  }
  internal static void ClearOverlappingProps(Transform island,Vector3 anchor,Vector3 modelCenter,float radius=1.45f){
   if(!island)return;
   Physics.SyncTransforms();
   var toRemove=new List<GameObject>();
   foreach(Transform child in island){
    if(!child||!ChapterLayout.IsProp(child)||child.name=="Prop Crypt arch"||child.name.StartsWith("Prop Storm")||child.name.StartsWith("Prop Astral"))continue;
    if(!ChapterLayout.BoundsOf(child,out var b))continue;
    Vector3 aFlat=new Vector3(anchor.x,b.center.y,anchor.z);
    Vector3 mFlat=new Vector3(modelCenter.x,b.center.y,modelCenter.z);
    if(Vector3.Distance(aFlat,b.ClosestPoint(aFlat))<radius||Vector3.Distance(mFlat,b.ClosestPoint(mFlat))<radius){
     toRemove.Add(child.gameObject);
    }
   }
   foreach(var go in toRemove){
    go.SetActive(false);
    if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);
   }
   Physics.SyncTransforms();
  }
  internal static Vector3 ClearSpot(RealmWorld world,Transform island,Vector3 target){
   Physics.SyncTransforms();
   Vector3 result=default;float best=float.MaxValue;
   for(int pass=0;pass<2&&best==float.MaxValue;pass++){
    for(int x=-7;x<=7;x++)for(int z=-7;z<=7;z++){
     Vector3 p=target+new Vector3(x*.45f,0,z*.45f);
     if(!ChapterLayout.Supported(island,null,new Bounds(p,new Vector3(.8f,.1f,.8f)),out float y))continue;
     if(pass==0&&!ChapterLayout.Supported(island,null,new Bounds(p+Vector3.forward*.68f,new Vector3(.8f,.1f,.8f)),out _))continue;
     p.y=y+.03f;
     if(pass==0?!ObjectiveSpotClear(p,world.transform,.95f)||!ModelSpotClear(p+Vector3.forward*.68f,world.transform,.75f):!RealmTrials.ShrineClear(p,world.transform,.9f))continue;
     float score=(p-target).sqrMagnitude;if(score<best){best=score;result=p;}
    }
   }
   if(best==float.MaxValue){
    if(island&&ChapterLayout.Supported(island,null,new Bounds(target,new Vector3(.8f,.1f,.8f)),out float fallbackY))
     result=new Vector3(target.x,fallbackY+.03f,target.z);
    else if(island)
     result=island.position+Vector3.up*.05f;
    else
     result=target;
   }
   TrapArt.Reserve(island,island.InverseTransformPoint(result),1.5f);return result;
  }
  ExpansionNode MakeNode(Transform island,Vector3 point,int order,string name){var t=Decoration(island,point,name,Definition.Elements!=null?RealmGame.ElementColors[Definition.Elements[order]]:new Color(.3f,.7f,1f),order);var n=t.gameObject.AddComponent<ExpansionNode>();n.Owner=this;n.Order=order;return n;}
  static readonly Dictionary<string,Material> puzzleMaterials=new Dictionary<string,Material>();
  public static string ModelForTitle(string title,int stage=1,int index=0){
   if(title.Contains("RETURN PASSAGE"))return index%2==0?"Props/Expansion/PortalArch":"Props/Expansion/ReturnPassage";
   if(title.Contains("KEY"))return (stage+index)%2==0?"Props/Expansion/RunicKey":"Props/Expansion/TempleKey";
   if(title.Contains("BEACON"))return index==1?"Stormveil/Conductor":"Props/Expansion/WatchkeeperBeacon";
   if(title.Contains("SEAL"))return (stage+index)%2==0?"Props/Expansion/SealStone":"Astral/WardFocus";
   if(title.Contains("RITUAL"))return index%3==0?"Props/Expansion/RitualAltar":index%3==1?"Props/Expansion/SealStone":"Props/Expansion/CrystalShrine";
   if(title.Contains("OUTPOST")||title.Contains("RAMPART")||title.Contains("BANNER"))return (stage+index)%2==0?"Props/Expansion/RallyBanner":"Props/Expansion/WatchkeeperBeacon";
   if(title.Contains("WARD")){
    if(title.Contains("FROST"))return "Props/Expansion/SealStone";
    if(title.Contains("EMBER"))return "Props/Expansion/EmberFocus";
    return "Relics/Wardstone";
   }
   if(title.Contains("CRYSTAL")){
    if(title.Contains("EMBER"))return "Props/Expansion/EmberFocus";
    if(title.Contains("FROST"))return "Props/Expansion/CrystalShrine";
    if(title.Contains("GALE"))return "Props/Expansion/GaleFocus";
   }
   if(title.Contains("SIGIL")){
    if(title.Contains("GALE"))return "Props/Expansion/GaleFocus";
    if(title.Contains("EMBER"))return "Relics/DawnSigil";
    if(title.Contains("FROST"))return "Props/Expansion/FrostFocus";
    return "Relics/DawnSigil";
   }
   if(title.Contains("EMBER"))return "Props/Expansion/EmberFocus";
   if(title.Contains("FROST"))return "Props/Expansion/FrostFocus";
   if(title.Contains("GALE"))return "Props/Expansion/GaleFocus";
   if(title.Contains("MEMORY"))return stage%2==0?"Stormveil/MemoryPlaque":"Props/Expansion/SealStone";
   if(title.Contains("CACHE")||title.Contains("OPTIONAL"))return stage%2==1?"Props/Expansion/TreasureCache":"Props/Expansion/SecretCache";
   return (stage+index)%2==1?"Props/Expansion/CrystalShrine":"Props/Expansion/TrailShrine";
  }
  public static float TargetHeightFor(string assetPath){
   if(assetPath.Contains("PortalArch")||assetPath.Contains("ReturnPassage")||assetPath.Contains("CryptEntrance"))return 2.95f;
   if(assetPath.Contains("WatchkeeperBeacon")||assetPath.Contains("Conductor")||assetPath.Contains("RallyBanner"))return 2.3f;
   if(assetPath.Contains("CrystalShrine")||assetPath.Contains("TrailShrine")||assetPath.Contains("SealStone")||assetPath.Contains("WardFocus")||assetPath.Contains("MemoryPlaque")||assetPath.Contains("CryptMemoryAltar"))return 1.9f;
   if(assetPath.Contains("RunicKey")||assetPath.Contains("TempleKey"))return 1.35f;
   if(assetPath.Contains("TreasureCache")||assetPath.Contains("SecretCache"))return 1.1f;
   return 1.65f;
  }
  public static GameObject PlacePuzzleModel(string assetPath,Transform parent,Color accent,out float visualHeight){
   visualHeight=TargetHeightFor(assetPath);
   var prefab=Resources.Load<GameObject>(assetPath);
   if(!prefab)return null;
   string modelName=System.IO.Path.GetFileNameWithoutExtension(assetPath);
   bool isArch=modelName=="PortalArch"||modelName=="ReturnPassage"||modelName=="CryptEntrance";
   bool isKey=modelName=="RunicKey"||modelName=="TempleKey";
   Vector3 localOffset=isArch?Vector3.zero:new Vector3(0f,0f,.72f);
   var go=new GameObject("PuzzleModel "+modelName);
   go.transform.SetParent(parent,false);
   go.transform.localPosition=localOffset;
   var model=Instantiate(prefab,go.transform,false);
   foreach(var oldCol in go.GetComponentsInChildren<Collider>(true)){oldCol.enabled=false;if(Application.isPlaying)Destroy(oldCol);else DestroyImmediate(oldCol);}
   var renderers=model.GetComponentsInChildren<Renderer>();
   Bounds worldBounds=default;
   if(renderers.Length>0){
    worldBounds=renderers[0].bounds;
    foreach(var r in renderers)worldBounds.Encapsulate(r.bounds);
    float scale=visualHeight/Mathf.Max(.01f,worldBounds.size.y);
    go.transform.localScale=Vector3.one*scale;
    worldBounds=renderers[0].bounds;
    foreach(var r in renderers)worldBounds.Encapsulate(r.bounds);
    model.transform.position+=go.transform.position-new Vector3(worldBounds.center.x,worldBounds.min.y,worldBounds.center.z);
    worldBounds=renderers[0].bounds;
    foreach(var r in renderers)worldBounds.Encapsulate(r.bounds);
   }
   if(isKey){
    model.transform.position+=Vector3.up*.22f;
    visualHeight+=.22f;
    var spinner=go.AddComponent<PuzzleSpinner>();spinner.Target=model.transform;
   }
   if(!puzzleMaterials.TryGetValue(assetPath,out var mat)||!mat){
    mat=new Material(Shader.Find("Standard")??Shader.Find("Mobile/Diffuse")??Shader.Find("Sprites/Default")){name="Puzzle "+modelName};
    string folder=assetPath.Contains("/")?assetPath.Substring(0,assetPath.LastIndexOf('/')):"Props/Expansion";
    var tex=Resources.Load<Texture2D>(folder+"/Textures/"+modelName+"_basecolor");
    if(!tex&&folder=="Astral")tex=Resources.Load<Texture2D>("Astral/AstralPalette");
    if(!tex&&folder=="Stormveil")tex=Resources.Load<Texture2D>("Stormveil/StormPalette");
    var norm=Resources.Load<Texture2D>(folder+"/Textures/"+modelName+"_normal");
    if(tex)mat.mainTexture=tex;
    mat.SetFloat("_Glossiness",.32f);
    mat.SetFloat("_Metallic",.18f);
    if(norm){mat.SetTexture("_BumpMap",norm);mat.SetFloat("_BumpScale",1f);mat.EnableKeyword("_NORMALMAP");}
    puzzleMaterials[assetPath]=mat;
   }
   foreach(var r in model.GetComponentsInChildren<Renderer>()){
    r.sharedMaterial=mat;
    if(accent!=Color.white){
     var block=new MaterialPropertyBlock();
     r.GetPropertyBlock(block);
     block.SetColor("_EmissionColor",accent*.38f);
     r.SetPropertyBlock(block);
    }
   }
   // Solid collision for Aster and enemies (placed on an unscaled child so BoxCollider sizes are exact world metres)
   var colHolder=new GameObject("SolidCollider");
   colHolder.transform.SetParent(parent,false);
   colHolder.transform.localPosition=localOffset;
   colHolder.transform.localRotation=Quaternion.identity;
   colHolder.transform.localScale=Vector3.one;
   if(isArch){
    var leftCol=colHolder.AddComponent<BoxCollider>();
    leftCol.center=new Vector3(-.92f,visualHeight*.48f,0f);
    leftCol.size=new Vector3(.48f,visualHeight*.95f,.72f);
    var rightCol=colHolder.AddComponent<BoxCollider>();
    rightCol.center=new Vector3(.92f,visualHeight*.48f,0f);
    rightCol.size=new Vector3(.48f,visualHeight*.95f,.72f);
   }else{
    var box=colHolder.AddComponent<BoxCollider>();
    float sx=renderers.Length>0?Mathf.Clamp(worldBounds.size.x*.8f,.52f,1.1f):.75f;
    float sz=renderers.Length>0?Mathf.Clamp(worldBounds.size.z*.75f,.42f,.48f):.46f;
    box.center=new Vector3(0f,visualHeight*.5f,0f);
    box.size=new Vector3(sx,visualHeight,sz);
   }
   return go;
  }
  Transform Decoration(Transform island,Vector3 point,string title,Color color,int index=0){
   var go=new GameObject("Adventure "+title);go.transform.SetParent(island,false);go.transform.position=point;
   string assetPath=ModelForTitle(title,level,index);
   var model=PlacePuzzleModel(assetPath,go.transform,color,out float height);
   if(!model){
    var crystal=new GameObject("Attunement crystal");crystal.transform.SetParent(go.transform,false);crystal.transform.localPosition=new Vector3(0,.85f,.72f);crystal.transform.localScale=Vector3.one*.65f;RelicArt.Gem(crystal.transform,color);
    height=1.5f;
   }
   ClearOverlappingProps(island,point,model?model.transform.position:point,1.45f);
   Vector3 labelOffset=model?model.transform.localPosition:Vector3.zero;
   var label=new GameObject("Objective label");label.transform.SetParent(go.transform,false);label.transform.localPosition=labelOffset+Vector3.up*(height+.35f);
   var text=label.AddComponent<TextMesh>();LocalizedWorldText.Set(text,title);text.fontSize=36;text.characterSize=.035f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(1f,.9f,.65f);
   var font=Resources.Load<Font>("UI/Fonts/Cinzel-Bold");if(font){text.font=font;text.GetComponent<Renderer>().sharedMaterial=font.material;}
   label.AddComponent<ExpansionBillboard>();return go.transform;
  }
  public bool CanActivate(ExpansionNode node){if(node.Completed)return false;if(Definition.Ordered&&node.Order!=CompletedCount)return false;foreach(var e in node.Guards)if(e&&e.Health>0)return false;return node.Element<0||Game.Player.Power==node.Element;}
  public static void OnTactileStrike(Vector3 pos,Vector3 fwd,float reach,int power){
   var g=RealmGame.I;if(!g||!g.Adventure||g.Screen!=GameScreen.Playing)return;
   var adv=g.Adventure;
   if(adv.Definition.Kind==AdventureKind.Ritual)return;
   for(int i=0;i<adv.Nodes.Count;i++){
    var node=adv.Nodes[i];if(!node||node.Completed||!adv.CanActivate(node))continue;
    Vector3 d=node.transform.position-pos;d.y=0;
    if(d.magnitude<=reach+1.4f){
     Pulse.Create(node.transform.position+Vector3.up*.5f,2.1f,RealmGame.ElementColors[Mathf.Clamp(power,0,2)],.35f);
     DamageTip.Show(node.transform.position+Vector3.up*1.9f,"STRUCK!",new Color(1f,.9f,.45f));
     adv.Complete(node);
    }
   }
  }
  public void Complete(ExpansionNode node){
   if(!CanActivate(node))return;
   if(Definition.Kind==AdventureKind.Ambush&&!node.WaveStarted){
    node.WaveStarted=true;node.Guards.Add(Game.World.SpawnExpansionCompanion(node.transform.parent,level==5?19:16,new Vector3(-1.4f,0,1.6f)));node.Guards.Add(Game.World.SpawnExpansionCompanion(node.transform.parent,level==5?7:17,new Vector3(1.4f,0,2f)));
    Game.Tell("AMBUSH! Clear the reinforcements, then restore the rally point.",4f);return;
   }
   node.Completed=true;BuildProgression.OnObjective(Game,level,CompletedCount);node.MarkRestored();Game.Sound("checkpoint");
   if(node.name.Contains("KEY")){
    Vfx.Play("ga_vfx_LootDrop_01",node.transform.position+Vector3.up*.6f,Quaternion.identity,.85f);
    node.gameObject.SetActive(false);
   }
   Game.Tell(node.name.Replace("Adventure ","")+" RESTORED. "+Counter,4f);
   if(Ready&&!Game.VerdantGuidanceActive){Game.Tell(Objective,5f);if(level==6)Game.Tell("Temple keys recovered. Stand by a return passage to travel between the two clearings.",5f);}
  }
  void Hint(string hint){if(hint==lastHint)return;lastHint=hint;if(hint!=null)Game.Tell(hint,4f);}
  internal static bool NearPointOrModel(Vector3 playerPos,Transform t,float range){
   if(!t)return false;
   if(Vector3.Distance(playerPos,t.position)<range)return true;
   return Vector3.Distance(playerPos,t.position+Vector3.forward*.72f)<range;
  }
  bool Near(Transform t,float range)=>NearPointOrModel(Game.Player.transform.position,t,range);
  void Update(){
   var g=Game;if(!g||!g.Player||g.Screen!=GameScreen.Playing)return;
   string hint=null;if(!g.VerdantGuidanceActive)foreach(var node in Nodes)if(!node.Completed&&Near(node.transform,3f)){
    bool guarded=node.Guards.Exists(e=>e&&e.Health>0);
    hint=guarded?"Defeat the guards to restore this point.":Definition.Ordered&&node.Order!=CompletedCount?"Restore the marked objectives in order. "+Definition.Instruction:node.Element>=0&&g.Player.Power!=node.Element?"Select "+new[]{"EMBER","FROST","GALE"}[node.Element]+" using the power selector above.":"Stand still beside "+node.name.Replace("Adventure ","")+" to restore it.";break;
   }
   if(choice&&!Nodes[1].Completed){bool ready=Near(choice,1.65f)&&g.Player.Grounded&&g.Player.HorizontalSpeed<.5f&&CanActivate(Nodes[1]);choiceDwell=ready?choiceDwell+Time.deltaTime:0;InteractionCountdown.Report(choice,choiceDwell,.85f,"RESTORING");if(choiceDwell>=.85f)Complete(Nodes[1]);}
   bool onBranch=Near(Branch,7f)&&g.Player.Grounded&&RealmProps.TryDeckSurface(Branch,Branch.InverseTransformPoint(g.Player.transform.position).x,Branch.InverseTransformPoint(g.Player.transform.position).z,secretPoint,out float branchLocalY)&&Mathf.Abs(Branch.TransformPoint(new Vector3(0,branchLocalY,0)).y-g.Player.transform.position.y)<.35f;
   if(onBranch&&(Definition.EliteKind>=0||Near(secretPoint,2f))){BranchVisited=true;if(!RewardClaimed)hint=OptionalElite&&OptionalElite.Health>0?"OPTIONAL: defeat "+OptionalElite.DisplayName+" for "+GoldReward+" Gold and "+GemReward+" Gems.":"Claiming the secret clearing reward.";}
   bool cacheReady=onBranch&&Near(secretPoint,1.65f)&&g.Player.HorizontalSpeed<.5f;secretDwell=cacheReady?secretDwell+Time.deltaTime:0;
   if(!RewardClaimed&&Definition.EliteKind<0)InteractionCountdown.Report(secretPoint,secretDwell,.85f,"COLLECTING");
   if(onBranch&&!RewardClaimed&&(Definition.EliteKind>=0?(!OptionalElite||OptionalElite.Health<=0):secretDwell>=.85f)){
    RewardClaimed=true;BuildProgression.OnSecret(g,level);g.Coins+=GoldReward;g.Gems+=GemReward;g.Sound("upgrade");
     Vfx.Play("ga_vfx_LootDrop_01",secretPoint.position+Vector3.up*.6f,Quaternion.identity,1.0f);
     if(secretPoint)secretPoint.gameObject.SetActive(false);
    hint=null;
    if(level!=1||!GrantVerdantCacheRelic(g))
     g.Tell(Definition.Secret+" discovered: +"+GoldReward+" Gold, +"+GemReward+" Gems. Finish the chapter to bank rewards.",5f);
   }
   if(level==6&&Ready&&g.Elapsed>=shortcutCooldown){
    if(shortcutNeedsExit&&!Near(shortcutStart,1.5f)&&!Near(shortcutEnd,1.5f))shortcutNeedsExit=false;
    Transform source=shortcutNeedsExit?null:Near(shortcutStart,1.5f)?shortcutStart:Near(shortcutEnd,1.5f)?shortcutEnd:null;
    // Leaving the passage or a foe within 5 m resets; a knock or stumble on it only pauses the dwell.
    bool safe=source&&!g.Enemies.Exists(e=>e&&e.Health>0&&Vector3.Distance(e.transform.position,g.Player.transform.position)<5f);
    if(!safe)shortcutDwell=0;else if(g.Player.Grounded&&g.Player.HorizontalSpeed<.5f)shortcutDwell+=Time.deltaTime;
    InteractionCountdown.Report(source,shortcutDwell,1.2f,"TRAVELLING");
    if(source)hint="Stand still in the return passage to use the shortcut.";
    if(shortcutDwell>=1.2f){var destination=source==shortcutStart?shortcutEnd:shortcutStart;g.Player.Warp(destination.position+Vector3.up*.05f);RealmVeil.Reveal(.08f,.4f);shortcutCooldown=g.Elapsed+3f;shortcutDwell=0;shortcutNeedsExit=true;g.Sound("respawn");g.Tell("Temple return passage crossed. Step away before using it again.",3f);}
   }
   Hint(hint);
  }

  static bool GrantVerdantCacheRelic(RealmGame game){
   if(!BuildProgression.Unlock(game,0))return false;
   for(int slot=0;slot<BuildProgression.UnlockedRelicSlots(game.Save);slot++){
    if(BuildProgression.GetSlot(game.Save,slot)>=0||!BuildProgression.Equip(game.Save,0,slot))continue;
    game.Persist();
    game.Tell("Dawn Sigil equipped. A perfect parry restores 8 extra Energy.",6f);
    return true;
   }
   game.Tell("Dawn Sigil found. Equip it in Mastery & Relics.",6f);
   return true;
  }
 }
 public sealed class ExpansionNode:MonoBehaviour {
  public ExpansionChapter Owner;public int Order,Element=-1;public bool Completed,WaveStarted;public float DwellTime=.85f;public readonly List<Enemy> Guards=new List<Enemy>();float dwell;
  internal bool InRestorationRange(Hero hero)=>ExpansionChapter.NearPointOrModel(hero.transform.position,transform,1.65f);
  internal static bool SteadyForRestoration(Hero hero)=>hero.Grounded&&hero.HorizontalSpeed<.5f;
  float RestorationDuration(Progress save)=>DwellTime*BuildProgression.ChannelMultiplier(save);
  internal float RestorationProgress(Progress save)=>1-InteractionCountdown.Fraction(dwell,RestorationDuration(save));
  void Update(){var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||Completed||!g.Player)return;// Leaving the node (or it becoming invalid) resets the channel; a knock or stumble while still on it only
   // pauses it. A dart or wind hit used to reset a 2.5 s ritual to zero (chapter 13 node 2 sits in range of one).
   bool onNode=Owner.CanActivate(this)&&InRestorationRange(g.Player);
   if(!onNode)dwell=0;else if(SteadyForRestoration(g.Player))dwell+=Time.deltaTime;
   float duration=RestorationDuration(g.Save);InteractionCountdown.Report(transform,dwell,duration,"RESTORING");if(dwell>=duration)Owner.Complete(this);}
  public void MarkRestored(){ObjectiveRestoration.Activate(gameObject);}

 }
 public sealed class ExpansionBillboard:MonoBehaviour {void LateUpdate(){if(Camera.main)transform.rotation=Camera.main.transform.rotation;}}
 public sealed class PuzzleSpinner:MonoBehaviour {
  public Transform Target;
  void Update(){if(Target)Target.Rotate(0,40f*Time.deltaTime,0,Space.World);}
 }
}
