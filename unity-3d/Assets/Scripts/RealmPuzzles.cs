using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public partial class Progress {public long puzzleSolved;} // bit (chapter-1)*2+site: first solve pays banked gold

 // Island puzzles (Round 12). One puzzle shrine per chapter from chapter 2 (two from chapter 8 on long routes),
 // on a route island that has room, built after every other chapter system so it never takes their space.
 //  - RUNE SEQUENCE: the runes light in an order; strike them in the same order (3 runes, 4 from chapter 8).
 //  - ELEMENTAL SEALS: three foci, each wakes only to its own element (switch element: Q / the element pill).
 //  - STONE AND PLATE: strike the rune block to slide it one cell; seat it on the glowing plate.
 //  - CRYSTAL RUN: strike the crystal and race up the phantom stairs to the cache before they fade.
 // A solved shrine raises a treasure cache: gems (loot drop) plus, on the first solve, gold banked at once.
 // Combat drives the pieces through the hooks below (melee strikes, spells, slams). Switch: RealmPuzzles.Enabled.
 public static partial class RealmPuzzles {
  public interface IStrikeTarget{bool OnStrike(Vector3 from,Vector3 forward,float reach,int power,float arcDot);}
  public interface ISpellTarget{bool OnSpell(Vector3 at,int power,float radius);}
  public interface ISlamTarget{void OnSlam(Vector3 at,float radius,int power);}
  public static bool Enabled=true;
  public static int Built{get;private set;}
  public static int Solved{get;private set;}
  public static readonly List<PuzzleSite> Sites=new List<PuzzleSite>();
  public static readonly string[] Titles={"RUNE SEQUENCE","ELEMENTAL SEALS","STONE AND PLATE","CRYSTAL RUN"};
  public static readonly string[] Hints={
   "Watch the runes light up, then strike them in the same order.",
   "Wake each seal with its own element. Switch element with Q or the element button.",
   "Strike the rune block to slide it. Seat it on the glowing plate.",
   "Strike the crystal, then race up the phantom stairs before they fade."
  };
  static readonly List<MonoBehaviour> pieces=new List<MonoBehaviour>();
  public static void Register(MonoBehaviour m){if(m&&!pieces.Contains(m))pieces.Add(m);}
  public static void OnMeleeStrike(Vector3 from,Vector3 forward,float reach,int power,float arcDot){
   for(int i=pieces.Count-1;i>=0;i--){if(i>=pieces.Count)continue;var p=pieces[i];if(!p){pieces.RemoveAt(i);continue;}if(p is IStrikeTarget t&&p.isActiveAndEnabled)t.OnStrike(from,forward,reach,power,arcDot);}
  }
  public static bool OnSpell(Vector3 at,int power,float radius){
   bool any=false;
   for(int i=pieces.Count-1;i>=0;i--){if(i>=pieces.Count)continue;var p=pieces[i];if(!p){pieces.RemoveAt(i);continue;}if(p is ISpellTarget t&&p.isActiveAndEnabled&&t.OnSpell(at,power,radius))any=true;}
   return any;
  }
  public static void OnBurst(Vector3 at,float radius,int power){
   for(int i=pieces.Count-1;i>=0;i--){if(i>=pieces.Count)continue;var p=pieces[i];if(!p){pieces.RemoveAt(i);continue;}if(p is ISlamTarget t&&p.isActiveAndEnabled)t.OnSlam(at,radius,power);}
  }
  internal static void CountSolve(){Solved++;}

  public static void Build(RealmWorld world,int level){
   Sites.Clear();pieces.RemoveAll(p=>!p);
   if(!Enabled||!world||world.IsBoss||level<2)return;
   var slots=world.PuzzleSlots;slots.RemoveAll(s=>!s.island);
   if(RealmGame.Testing)Debug.Log("[Puzzles] level "+level+" slots "+slots.Count);
   if(slots.Count==0)return;
   int want=level>=8&&slots.Count>=6?2:1;
   // Middle of the route first, then outward; islands already carrying a trap come last.
   var order=new List<RealmWorld.PuzzleSlot>(slots);
   float mid=(slots[0].index+slots[slots.Count-1].index)*.5f;
   order.Sort((a,b)=>Score(a,mid).CompareTo(Score(b,mid)));
   int made=0;var used=new List<int>();
   foreach(var slot in order){
    if(made>=want)break;
    bool near=false;foreach(int u in used)if(Mathf.Abs(u-slot.index)<3)near=true;if(near)continue;
    // The chapter's own type first; if it cannot fit this island, the next type that does.
    PuzzleSite site=null;int baseType=(level+made*2)%4,type=baseType;
    for(int k=0;k<4&&!site;k++){type=(baseType+k)%4;if(slot.length<8f&&type==2)continue;site=PuzzleSite.Create(type,world,slot,level,made);}
    if(site){Sites.Add(site);used.Add(slot.index);made++;Built++;}
    else if(RealmGame.Testing)Debug.Log("[Puzzles] level "+level+" slot "+slot.index+" w="+slot.width+" l="+slot.length+" failed type "+type);
   }
  }
  static float Score(RealmWorld.PuzzleSlot s,float mid){
   float sc=Mathf.Abs(s.index-mid);
   foreach(var r in TrapArt.Reserved)if(r.island==s.island){sc+=6f;break;}
   return sc;
  }
 }

 // ------------------------------------------------------------------------------------------------------------
 public abstract class PuzzleSite:MonoBehaviour {
  public bool IsSolved{get;protected set;}
  public int Type{get;protected set;}
  public int Level{get;protected set;}
  public int Index{get;protected set;}
  public Transform Island{get;protected set;}
  protected RealmWorld world;protected TextMesh caption;protected float hintedAt=-99f;protected string failure="";
  protected readonly List<Vector3> taken=new List<Vector3>();
  public Vector3 Center{get;protected set;}

  public static PuzzleSite Create(int type,RealmWorld world,RealmWorld.PuzzleSlot slot,int level,int index){
   var go=new GameObject("Puzzle "+RealmPuzzles.Titles[type]);go.transform.SetParent(slot.island,false);
   PuzzleSite site=type==0?go.AddComponent<RuneSequencePuzzle>():type==1?go.AddComponent<ElementalSealPuzzle>():type==2?(PuzzleSite)go.AddComponent<StonePlatePuzzle>():go.AddComponent<CrystalRunPuzzle>();
   site.world=world;site.Island=slot.island;site.Type=type;site.Level=level;site.Index=index;
   Physics.SyncTransforms();
   if(!site.Setup(slot)){if(RealmGame.Testing)Debug.Log("[Puzzles] "+RealmPuzzles.Titles[type]+" setup failed on island "+slot.index+" ("+site.failure+")");Destroy(go);return null;}
   RealmPuzzles.Register(site);
   site.BuildCaption();
   return site;
  }
  protected abstract bool Setup(RealmWorld.PuzzleSlot slot);

  // A free, supported deck spot near the desired island-local point (keeps clear of traps, the gate,
  // checkpoints, bounce pads, foes and the other pieces of this puzzle), then clears props off it.
  protected bool FindSpot(Vector3 desiredLocal,float clearance,out Vector3 world,bool commit=true){
   world=default;float best=float.MaxValue;var island=Island;
   for(int x=-6;x<=6;x++)for(int z=-6;z<=6;z++){
    Vector3 local=desiredLocal+new Vector3(x*.45f,0,z*.45f);
    Vector3 p=island.TransformPoint(new Vector3(local.x,0f,local.z));
    if(!ChapterLayout.Supported(island,null,new Bounds(p,new Vector3(clearance,.1f,clearance)),out float y))continue;
    p.y=y;
    if(InteractionClearance.IsNearTrap(this.world,p,1.9f+clearance*.3f))continue;
    bool bad=false;
    foreach(var t in taken)if((new Vector2(t.x-p.x,t.z-p.z)).magnitude<1.7f+clearance*.25f){bad=true;break;}
    if(bad)continue;
    foreach(var e in RealmGame.I.Enemies)if(e&&(new Vector2(e.transform.position.x-p.x,e.transform.position.z-p.z)).magnitude<1.2f){bad=true;break;}
    if(bad)continue;
    foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.3f,p+Vector3.up*1.6f,clearance*.5f,~0,QueryTriggerInteraction.Ignore)){
     for(var t=c.transform;t&&t!=this.world.transform;t=t.parent)if(t.GetComponent<RealmCheckpoint>()||t.GetComponent<BouncePad>()||t.GetComponent<RealmGate>()||t.GetComponent<PuzzleSite>()||t.name.StartsWith("Adventure ")||t.name.StartsWith("Crypt ")||t.name.StartsWith("Optional trial")||ChapterLayout.IsTrap(t)){bad=true;break;}
     if(bad)break;
    }
    if(bad)continue;
    float score=(local-desiredLocal).sqrMagnitude;if(score<best){best=score;world=p;}
   }
   if(best==float.MaxValue){failure="no clear deck near "+desiredLocal;return false;}
   if(!commit)return true;
   taken.Add(world);
   ExpansionChapter.ClearOverlappingProps(Island,world,world,clearance+.35f);
   return true;
  }
  protected Transform Piece(string name,Vector3 at){var t=new GameObject(name).transform;t.SetParent(transform,true);t.position=at;return t;}
  void BuildCaption(){
   if(taken.Count==0)return;
   Vector3 c=Vector3.zero;foreach(var p in taken)c+=p;c/=taken.Count;Center=c;
   var label=new GameObject("Puzzle caption");label.transform.SetParent(transform,true);label.transform.position=c+Vector3.up*3.1f;
   caption=label.AddComponent<TextMesh>();LocalizedWorldText.Set(caption,RealmPuzzles.Titles[Type]);caption.fontSize=40;caption.characterSize=.04f;caption.anchor=TextAnchor.MiddleCenter;caption.alignment=TextAlignment.Center;
   caption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");caption.color=new Color(1f,.85f,.45f);
   var mr=label.GetComponent<MeshRenderer>();if(mr){mr.sharedMaterial=caption.font.material;}
   label.AddComponent<Billboard>();
  }
  protected virtual void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   if(!IsSolved&&Time.unscaledTime-hintedAt>40f&&(new Vector2(g.Player.transform.position.x-Center.x,g.Player.transform.position.z-Center.z)).magnitude<6.5f&&Mathf.Abs(g.Player.transform.position.y-Center.y)<3f){
    hintedAt=Time.unscaledTime;g.Tell(RealmPuzzles.Hints[Type],5f);
   }
   if(caption){float a=IsSolved?Mathf.MoveTowards(caption.color.a,0f,Time.deltaTime):1f;var c=caption.color;c.a=a;caption.color=c;}
  }
  // Solve: fanfare and the treasure cache rising at `at`.
  protected void Solve(Vector3 at){
   if(IsSolved)return;IsSolved=true;RealmPuzzles.CountSolve();
   var g=RealmGame.I;
   ScreenFx.Title("PUZZLE SOLVED",new Color(1f,.82f,.35f),2.2f);
   g.Sound("checkpoint");g.Sound("upgrade");g.Haptic();
   Vfx.Play("eric_FX_LightPillar",at,Quaternion.identity,1.1f);
   Pulse.Create(at+Vector3.up*.06f,3f,new Color(1f,.82f,.35f),.5f);
   TreasureCache.Raise(this,at);
  }
  internal void PayReward(Vector3 at){
   var g=RealmGame.I;if(!g)return;
   int bit=Mathf.Clamp((Level-1)*2+Index,0,62);long mask=1L<<bit;
   bool first=(g.Save.puzzleSolved&mask)==0;
   int gems=3+Level/4;RealmPickup.Drop(at+Vector3.up*.7f,gems);
   if(first){
    int gold=20+Level*3;g.Save.puzzleSolved|=mask;g.Save.coins+=gold;g.Save.realmShards+=3;
    var table=ChestSystem.RealmCacheWeapons;
    int idx=(Mathf.Max(0,g.Realm)*2+(Type%2))%table.Length;
    ChestSystem.GrantCuratedWeapon(g,table[idx],"Realm Cache");
    g.Persist();DamageTip.Show(at+Vector3.up*1.9f,"+"+gold+" GOLD  +3 SHARDS",new Color(1f,.85f,.3f));
   }
   if(g.Player){g.Player.Health=Mathf.Min(g.Player.MaxHealth,g.Player.Health+1);g.Player.AddBurst(35f);}
   g.Sound("gem");
  }
  protected static Color Gold=>new Color(1f,.82f,.35f);
 }

 // Treasure cache: rises out of the deck, opens when Aster reaches it.
 public sealed class TreasureCache:MonoBehaviour {
  public static int Opened{get;private set;}
  PuzzleSite site;float age;bool open;Transform model;Vector3 baseLocal;float height=1.1f;
  public bool IsOpen=>open;
  public static TreasureCache Raise(PuzzleSite site,Vector3 at){
   var go=new GameObject("Puzzle treasure cache");go.transform.SetParent(site.transform,true);go.transform.position=at;
   var c=go.AddComponent<TreasureCache>();c.site=site;
   var m=ExpansionChapter.PlacePuzzleModel("Props/Expansion/TreasureCache",go.transform,new Color(1f,.8f,.35f),out c.height);
   if(!m){m=new GameObject("Cache gem");m.transform.SetParent(go.transform,false);m.transform.localPosition=Vector3.up*.6f;RelicArt.Gem(m.transform,new Color(1f,.8f,.35f));}
   c.model=m.transform;c.baseLocal=c.model.localPosition;c.model.localPosition=c.baseLocal-Vector3.up*(c.height+.2f);
   return c;
  }
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   age+=Time.deltaTime;
   if(model&&!open){float k=Mathf.Clamp01(age/.9f);model.localPosition=baseLocal-Vector3.up*(height+.2f)*(1f-k*k*(3f-2f*k));}
   if(open||age<.9f)return;
   Vector3 d=g.Player.transform.position-transform.position;
   if(Mathf.Abs(d.y)<2.2f&&new Vector2(d.x,d.z).magnitude<1.9f){
    open=true;Opened++;
    Vfx.Play("ga_vfx_LootDrop_01",transform.position+Vector3.up*.6f,Quaternion.identity,1.2f);
    KenneyPuff.Burst(transform.position+Vector3.up*.8f,new Color(1f,.85f,.4f),16,1.2f);
    site.PayReward(transform.position);
    StartCoroutine(Fade());
   }
  }
  System.Collections.IEnumerator Fade(){
   float t=0f;Vector3 s=model?model.localScale:Vector3.one;
   while(t<1.2f){var g=RealmGame.I;if(g&&g.Screen==GameScreen.Playing)t+=Time.deltaTime;if(model)model.localScale=s*Mathf.Lerp(1f,.01f,Mathf.Clamp01((t-.5f)/.7f));yield return null;}
   Destroy(gameObject);
  }
 }

 // ---- RUNE SEQUENCE ------------------------------------------------------------------------------------------
 public sealed class RuneSequencePuzzle:PuzzleSite,RealmPuzzles.IStrikeTarget,RealmPuzzles.ISpellTarget {
  sealed class Rune{public Transform root,crystal;public Renderer r;public Color color;public float lit;}
  readonly List<Rune> runes=new List<Rune>();int[] sequence;int progress,showIndex;float timer;
  enum Phase{Idle,Showing,Input,Failed}Phase phase=Phase.Idle;
  public int Progress=>progress;public int Length=>sequence!=null?sequence.Length:0;public int[] Sequence=>sequence;
  static readonly Color[] Palette={new Color(1f,.8f,.3f),new Color(.35f,.85f,1f),new Color(.8f,.45f,1f),new Color(.4f,1f,.55f)};
  static Material crystalMat;static Mesh shard;
  public bool Showing=>phase==Phase.Showing;
  public bool AcceptingInput=>phase==Phase.Input;
  protected override bool Setup(RealmWorld.PuzzleSlot slot){
   int n=Level>=8?4:3;
   Vector3[] want={new Vector3(-slot.width*.28f,0,-slot.length*.12f),new Vector3(slot.width*.28f,0,-slot.length*.12f),new Vector3(0,0,-slot.length*.3f),new Vector3(0,0,slot.length*.2f)};
   for(int i=0;i<n;i++){
    if(!FindSpot(want[i],1.1f,out var p))continue;
    var root=Piece("Puzzle rune "+(i+1),p);
    ExpansionChapter.PlacePuzzleModel("Props/Expansion/SealStone",root,Palette[runes.Count]*.6f,out float h);
    if(!crystalMat){crystalMat=new Material(Shader.Find("Standard")){name="Rune crystal"};crystalMat.EnableKeyword("_EMISSION");crystalMat.SetFloat("_Glossiness",.9f);}
    if(!shard){shard=new Mesh{name="Rune crystal"};shard.vertices=new[]{new Vector3(0,.45f,0),new Vector3(.24f,0,0),new Vector3(0,0,.24f),new Vector3(-.24f,0,0),new Vector3(0,0,-.24f),new Vector3(0,-.45f,0)};shard.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};shard.RecalculateNormals();shard.RecalculateBounds();}
    var cr=new GameObject("Rune crystal");cr.transform.SetParent(root,false);cr.transform.localPosition=new Vector3(0,h+.55f,.72f);
    cr.AddComponent<MeshFilter>().sharedMesh=shard;var mr=cr.AddComponent<MeshRenderer>();mr.sharedMaterial=crystalMat;
    var rune=new Rune{root=root,crystal=cr.transform,r=mr,color=Palette[runes.Count]};runes.Add(rune);Paint(rune);
   }
   if(runes.Count<3){failure="runes placed "+runes.Count;return false;}
   var rnd=new System.Random(Level*131+Index*17);sequence=new int[runes.Count];
   for(int i=0;i<sequence.Length;i++)sequence[i]=i;
   for(int i=sequence.Length-1;i>0;i--){int j=rnd.Next(i+1);int t=sequence[i];sequence[i]=sequence[j];sequence[j]=t;}
   return true;
  }
  void Paint(Rune rune){
   var mpb=new MaterialPropertyBlock();float k=Mathf.Clamp01(rune.lit);
   Color c=phase==Phase.Failed?new Color(1f,.2f,.15f):rune.color;
   mpb.SetColor("_Color",Color.Lerp(rune.color*.35f,Color.white,k*.4f));mpb.SetColor("_EmissionColor",c*Mathf.Lerp(.25f,3.2f,k));rune.r.SetPropertyBlock(mpb);
   rune.crystal.localScale=Vector3.one*Mathf.Lerp(1f,1.35f,k);
  }
  protected override void Update(){
   base.Update();var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   float dt=Time.deltaTime;timer-=dt;
   foreach(var r in runes){r.crystal.Rotate(0f,70f*dt,0f,Space.Self);if(r.lit>0f){r.lit=Mathf.MoveTowards(r.lit,IsSolved?.9f:0f,dt*1.6f);}Paint(r);}
   if(IsSolved)return;
   switch(phase){
    case Phase.Idle:
     if((new Vector2(g.Player.transform.position.x-Center.x,g.Player.transform.position.z-Center.z)).magnitude<5.5f&&Mathf.Abs(g.Player.transform.position.y-Center.y)<3f)StartShow();
     break;
    case Phase.Showing:
     if(timer<=0f){
      if(showIndex<sequence.Length){Light(sequence[showIndex],true);showIndex++;timer=.8f;}
      else{phase=Phase.Input;progress=0;}
     }
     break;
    case Phase.Failed:if(timer<=0f)StartShow();break;
   }
  }
  void StartShow(){phase=Phase.Showing;showIndex=0;timer=.5f;progress=0;}
  void Light(int i,bool chime){var r=runes[i];r.lit=1f;if(chime)RealmGame.I.Sound("gem",1f+i*.12f);Pulse.Create(r.root.position+Vector3.up*.05f,1.2f,r.color,.3f);}
  public bool OnStrike(Vector3 from,Vector3 forward,float reach,int power,float arcDot){
   int best=-1;float bd=reach+1.1f;
   for(int i=0;i<runes.Count;i++){Vector3 d=runes[i].root.position-from;if(Mathf.Abs(d.y)>2.2f)continue;d.y=0;float m=d.magnitude;if(m<bd&&(arcDot<-1f||m<.01f||Vector3.Dot(forward,d/m)>arcDot)){bd=m;best=i;}}
   if(best<0)return false;Press(best);return true;
  }
  public bool OnSpell(Vector3 at,int power,float radius){
   for(int i=0;i<runes.Count;i++){Vector3 d=runes[i].crystal.position-at;if(d.magnitude<radius+.8f){Press(i);return true;}}
   return false;
  }
  public void Press(int i){
   if(IsSolved||i<0||i>=runes.Count)return;
   var g=RealmGame.I;
   if(phase==Phase.Idle||phase==Phase.Failed){StartShow();return;}
   if(phase!=Phase.Input)return;
   if(sequence[progress]==i){
    Light(i,true);progress++;
    if(progress>=sequence.Length){foreach(var r in runes)r.lit=1f;Solve(Center);}
   }else{
    phase=Phase.Failed;timer=1.6f;foreach(var r in runes)r.lit=1f;
    g.Sound("power_fail");DamageTip.Show(runes[i].root.position+Vector3.up*2.6f,"WRONG ORDER",new Color(1f,.35f,.3f));
   }
  }
 }

 // ---- ELEMENTAL SEALS -----------------------------------------------------------------------------------------
 public sealed class ElementalSealPuzzle:PuzzleSite,RealmPuzzles.IStrikeTarget,RealmPuzzles.ISpellTarget {
  sealed class Seal{public Transform root;public int element;public bool lit;public GameObject fx;public Light light;public float rejectAt=-9f;}
  readonly List<Seal> seals=new List<Seal>();
  public int LitCount{get{int n=0;foreach(var s in seals)if(s.lit)n++;return n;}}
  public int SealCount=>seals.Count;
  public int ElementOf(int i)=>seals[i].element;
  static readonly string[] Models={"Props/Expansion/EmberFocus","Props/Expansion/FrostFocus","Props/Expansion/GaleFocus"};
  static readonly string[] Names={"EMBER","FROST","GALE"};
  protected override bool Setup(RealmWorld.PuzzleSlot slot){
   Vector3[] want={new Vector3(-slot.width*.3f,0,0),new Vector3(0,0,-slot.length*.28f),new Vector3(slot.width*.3f,0,0)};
   var rnd=new System.Random(Level*31+Index);int shift=rnd.Next(3);
   for(int i=0;i<3;i++){
    int element=(i+shift)%3;
    if(!FindSpot(want[i],1.1f,out var p))continue;
    var root=Piece("Puzzle seal "+Names[element],p);
    ExpansionChapter.PlacePuzzleModel(Models[element],root,RealmGame.ElementColors[element]*.5f,out float h);
    var plate=new GameObject("Seal sigil");plate.transform.SetParent(root,false);plate.transform.localPosition=new Vector3(0,h+.5f,.72f);
    var tm=plate.AddComponent<TextMesh>();LocalizedWorldText.Set(tm,Names[element]);tm.fontSize=32;tm.characterSize=.032f;tm.anchor=TextAnchor.MiddleCenter;tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.color=RealmGame.ElementColors[element];
    var mr=plate.GetComponent<MeshRenderer>();if(mr)mr.sharedMaterial=tm.font.material;plate.AddComponent<Billboard>();
    seals.Add(new Seal{root=root,element=element});
   }
   return seals.Count==3;
  }
  public bool OnStrike(Vector3 from,Vector3 forward,float reach,int power,float arcDot){
   Seal best=null;float bd=reach+1.1f;
   foreach(var s in seals){Vector3 d=s.root.position-from;if(Mathf.Abs(d.y)>2.2f)continue;d.y=0;float m=d.magnitude;if(m<bd&&(arcDot<-1f||m<.01f||Vector3.Dot(forward,d/m)>arcDot)){bd=m;best=s;}}
   if(best==null)return false;Touch(best,power);return true;
  }
  public bool OnSpell(Vector3 at,int power,float radius){
   bool any=false;foreach(var s in seals){Vector3 d=s.root.position+Vector3.up*1f-at;if(d.magnitude<radius+1f){Touch(s,power);any=true;}}
   return any;
  }
  public void Touch(int index,int power){if(index>=0&&index<seals.Count)Touch(seals[index],power);}
  void Touch(Seal s,int power){
   if(IsSolved||s.lit)return;var g=RealmGame.I;
   if(power!=s.element){
    if(Time.unscaledTime-s.rejectAt<.8f)return;s.rejectAt=Time.unscaledTime;
    g.Sound("power_fail");DamageTip.Show(s.root.position+Vector3.up*2.4f,"NEEDS "+Names[s.element],RealmGame.ElementColors[s.element]);
    KenneyPuff.Burst(s.root.position+Vector3.up*1.2f,new Color(.5f,.5f,.55f),6,.6f);return;
   }
   s.lit=true;Color c=RealmGame.ElementColors[s.element];
   g.Sound(s.element==0?"ember_cast":s.element==1?"frost_cast":"gale_cast");
   s.fx=Vfx.Play(s.element==0?"ga_vfx_Flames_01":s.element==1?"ga_vfx_Electricity_01":"ga_vfx_Tornado_01",s.root.position+Vector3.up*(s.element==2?.2f:1.5f),Quaternion.identity,.6f,s.root);
   var lg=new GameObject("Seal light");lg.transform.SetParent(s.root,false);lg.transform.localPosition=Vector3.up*1.8f;s.light=lg.AddComponent<Light>();s.light.type=LightType.Point;s.light.color=c;s.light.range=4f;s.light.intensity=1.6f;s.light.shadows=LightShadows.None;
   Pulse.Create(s.root.position+Vector3.up*.05f,1.8f,c,.35f);
   foreach(var r in s.root.GetComponentsInChildren<Renderer>()){if(r is ParticleSystemRenderer)continue;var b=new MaterialPropertyBlock();r.GetPropertyBlock(b);b.SetColor("_EmissionColor",c*1.4f);r.SetPropertyBlock(b);}
   if(LitCount==seals.Count)Solve(Center);
  }
 }

 // ---- STONE AND PLATE -----------------------------------------------------------------------------------------
 public sealed class StonePlatePuzzle:PuzzleSite,RealmPuzzles.IStrikeTarget {
  const float Cell=1.6f;
  Transform block,plate;Vector3 start,from,to;float slideT=1f;int blocked;Renderer plateR;
  public Vector3 BlockPosition=>block?block.position:Vector3.zero;public Vector3 PlatePosition=>plate?plate.position:Vector3.zero;
  public bool Sliding=>slideT<1f;
  static Material stoneMat,plateMat;
  protected override bool Setup(RealmWorld.PuzzleSlot slot){
   // Plate first, then the block a few cells away: an L (or straight line) of pushes. Several layouts are tried;
   // the first whose block cell and whole push path are flat deck, clear of traps, wins.
   var rnd=new System.Random(Level*53+Index);float sx0=rnd.Next(2)==0?-1f:1f;
   Vector3 pp=default,lp=default,blockLocal=default,bp=default,corner=default;bool ok=false;float by=0f;
   bool CellOk(Vector3 q,float size){Vector3 w=Island.TransformPoint(new Vector3(q.x,0,q.z));if(!ChapterLayout.Supported(Island,null,new Bounds(w,new Vector3(size,.1f,size)),out float fy)||InteractionClearance.IsNearTrap(world,w,1.2f))return false;w.y=fy;return Blocker(w,Island.forward,true)==null;}
   bool PathOk(Vector3 from,Vector3 via,Vector3 to){for(int s=0;s<=8;s++){float k=s/8f;if(!CellOk(Vector3.Lerp(from,via,k),1f)||!CellOk(Vector3.Lerp(via,to,k),1f))return false;}return true;}
   Vector2[] cells={new Vector2(2,1),new Vector2(1,2),new Vector2(2,0),new Vector2(0,2),new Vector2(1,1),new Vector2(2,2)};
   Vector3[] plates={new Vector3(.22f,0,-.18f),new Vector3(.2f,0,.16f),new Vector3(0,0,-.22f),new Vector3(0,0,.2f)};
   foreach(float sx in new[]{sx0,-sx0}){
    foreach(var pd in plates){
     if(ok)break;
     if(!FindSpot(new Vector3(sx*slot.width*pd.x,0,slot.length*pd.z),1.3f,out var cand,false))continue;
     Vector3 cl=Island.InverseTransformPoint(cand);
     foreach(var c in cells){
      if(ok)break;
      foreach(float sz in new[]{1f,-1f}){
       Vector3 b=cl+new Vector3(-sx*Cell*c.x,0,sz*Cell*c.y);
       if(!CellOk(b,1.2f))continue;
       Vector3 cA=new Vector3(cl.x,0,b.z),cB=new Vector3(b.x,0,cl.z);
       Vector3 via=PathOk(b,cA,cl)?cA:PathOk(b,cB,cl)?cB:new Vector3(float.NaN,0,0);
       if(float.IsNaN(via.x))continue;
       Vector3 bw=Island.TransformPoint(new Vector3(b.x,0,b.z));
       if(!ChapterLayout.Supported(Island,null,new Bounds(bw,new Vector3(1.2f,.1f,1.2f)),out by))continue;
       pp=cand;lp=cl;blockLocal=b;corner=via;bp=bw;bp.y=by;ok=true;break;
      }
     }
    }
    if(ok)break;
   }
   if(!ok){failure="no plate layout with a clear push path";return false;}
   taken.Add(pp);ExpansionChapter.ClearOverlappingProps(Island,pp,pp,1.65f);
   for(int s=0;s<=4;s++){float k=s/4f;foreach(var q in new[]{Vector3.Lerp(blockLocal,corner,k),Vector3.Lerp(corner,lp,k)}){Vector3 w=Island.TransformPoint(new Vector3(q.x,0,q.z));ExpansionChapter.ClearOverlappingProps(Island,w,w,1.05f);}}
   taken.Add(bp);ExpansionChapter.ClearOverlappingProps(Island,bp,bp,1.3f);
   if(!plateMat){plateMat=new Material(Shader.Find("Standard")){name="Puzzle plate",color=new Color(.3f,.28f,.26f)};plateMat.EnableKeyword("_EMISSION");plateMat.SetColor("_EmissionColor",new Color(.9f,.65f,.2f));}
   if(!stoneMat){stoneMat=new Material(Shader.Find("Standard")){name="Rune block",color=new Color(.4f,.38f,.37f)};stoneMat.SetFloat("_Glossiness",.15f);stoneMat.EnableKeyword("_EMISSION");stoneMat.SetColor("_EmissionColor",new Color(.25f,.18f,.06f));var tex=Resources.Load<Texture2D>("Art/ember_rock_tile");if(tex)stoneMat.mainTexture=tex;}
   plate=Piece("Puzzle plate",pp+Vector3.up*.04f);
   var pv=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pv.name="Plate disc";Destroy(pv.GetComponent<Collider>());pv.transform.SetParent(plate,false);pv.transform.localScale=new Vector3(1.35f,.04f,1.35f);plateR=pv.GetComponent<Renderer>();plateR.sharedMaterial=plateMat;
   var ring=Art.Ring(Vector3.up*.05f,.85f,new Color(1f,.75f,.3f),plate);ring.name="Plate halo";
   block=Piece("Puzzle rune block",bp);start=bp;
   var bv=GameObject.CreatePrimitive(PrimitiveType.Cube);bv.name="Block body";bv.transform.SetParent(block,false);bv.transform.localPosition=Vector3.up*.55f;bv.transform.localScale=Vector3.one*1.1f;bv.GetComponent<Renderer>().sharedMaterial=stoneMat;
   // keep its BoxCollider: Aster and foes collide with the block
   // Carved look: glowing gold trim along the top edges and the four upright corners.
   (Vector3 p,Vector3 s)[] trims={(new Vector3(0,1.1f,.56f),new Vector3(1.16f,.07f,.07f)),(new Vector3(0,1.1f,-.56f),new Vector3(1.16f,.07f,.07f)),(new Vector3(.56f,1.1f,0),new Vector3(.07f,.07f,1.16f)),(new Vector3(-.56f,1.1f,0),new Vector3(.07f,.07f,1.16f)),
    (new Vector3(.56f,.55f,.56f),new Vector3(.07f,1.1f,.07f)),(new Vector3(-.56f,.55f,.56f),new Vector3(.07f,1.1f,.07f)),(new Vector3(.56f,.55f,-.56f),new Vector3(.07f,1.1f,.07f)),(new Vector3(-.56f,.55f,-.56f),new Vector3(.07f,1.1f,.07f))};
   foreach(var tr in trims){var bar=GameObject.CreatePrimitive(PrimitiveType.Cube);bar.name="Block trim";Destroy(bar.GetComponent<Collider>());bar.transform.SetParent(block,false);bar.transform.localPosition=tr.p;bar.transform.localScale=tr.s;bar.GetComponent<Renderer>().sharedMaterial=plateMat;}
   var glyph=new GameObject("Block glyph");glyph.transform.SetParent(block,false);glyph.transform.localPosition=Vector3.up*1.35f;var tm=glyph.AddComponent<TextMesh>();tm.text="◆";tm.fontSize=48;tm.characterSize=.05f;tm.anchor=TextAnchor.MiddleCenter;tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.color=new Color(1f,.75f,.3f);var gmr=glyph.GetComponent<MeshRenderer>();if(gmr)gmr.sharedMaterial=tm.font.material;glyph.AddComponent<Billboard>();
   return true;
  }
  public bool OnStrike(Vector3 from,Vector3 forward,float reach,int power,float arcDot){
   if(IsSolved||!block||Sliding)return false;
   Vector3 d=block.position-from;if(Mathf.Abs(d.y)>2f)return false;d.y=0;float m=d.magnitude;
   if(m>reach+1f||(arcDot>-1f&&m>.01f&&Vector3.Dot(forward,d/m)<=arcDot))return false;
   Push(m>.01f?d/m:forward);return true;
  }
  // The solid thing occupying a block cell above its floor (terrace walls, ramps, props, statues), or null.
  // During setup props are ignored: the chosen path is cleared of them afterwards.
  Collider Blocker(Vector3 floor,Vector3 dir,bool ignoreProps){
   dir.y=0;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;
   foreach(var c in Physics.OverlapBox(floor+Vector3.up*.7f,new Vector3(.42f,.4f,.42f),Quaternion.LookRotation(dir),~0,QueryTriggerInteraction.Ignore)){
    if((block&&c.transform.IsChildOf(block))||c.GetComponentInParent<Hero>())continue;
    var en=c.GetComponentInParent<Enemy>();if(en&&!en.Boss)continue; // foes get shoved aside
    if(c.bounds.max.y<floor.y+.35f)continue; // the deck and hidden walkable slabs under the cell
    if(c is MeshCollider&&c.GetComponentInParent<PuzzleSite>()==null&&!ChapterLayout.IsProp(c.transform)&&c.transform.parent==Island)continue; // the island's own deck mesh
    if(ignoreProps){bool prop=false;for(var t=c.transform;t&&t!=Island;t=t.parent)if(ChapterLayout.IsProp(t)){prop=true;break;}if(prop)continue;}
    return c;
   }
   return null;
  }
  public void Push(Vector3 worldDir){
   // Snap to the island's local axes.
   Vector3 l=Island.InverseTransformDirection(worldDir);l.y=0;
   Vector3 axis=Mathf.Abs(l.x)>Mathf.Abs(l.z)?new Vector3(Mathf.Sign(l.x),0,0):new Vector3(0,0,Mathf.Sign(l.z));
   Vector3 dir=Island.TransformDirection(axis);dir.y=0;dir.Normalize();
   Vector3 target=block.position+dir*Cell;
   var g=RealmGame.I;
   // Deck under the block's centre at about its own height (the strict 9-point flatness test is for placement).
   Vector3 tl=Island.InverseTransformPoint(target);
   bool ok=RealmProps.TryDeckSurface(Island,tl.x,tl.z,block,out float deckLocal);
   float ty=ok?Island.TransformPoint(new Vector3(tl.x,deckLocal,tl.z)).y:0f;
   if(ok&&Mathf.Abs(ty-block.position.y)>.45f)ok=false;
   if(!ok&&RealmGame.Testing)Debug.Log("[Puzzles] block push target unsupported "+target.ToString("F2"));
   if(ok){
    target.y=ty;
    var stop=Blocker(target,dir,false);
    if(stop){ok=false;if(RealmGame.Testing)Debug.Log("[Puzzles] block push stopped by "+stop.name+" ("+stop.GetType().Name+")");}
   }
   if(!ok){
    blocked++;g.Sound("land_hard");KenneyPuff.Burst(block.position+Vector3.up*.4f,new Color(.6f,.55f,.48f),6,.6f);
    if(blocked>=3){blocked=0;from=block.position;to=start;slideT=0f;DamageTip.Show(start+Vector3.up*2f,"THE BLOCK RETURNS",Gold);}
    return;
   }
   blocked=0;from=block.position;to=target;slideT=0f;g.Sound("trap_boulder",.9f);
   foreach(var e in g.Enemies)if(e&&!e.Boss&&e.Health>0&&(e.transform.position-target).sqrMagnitude<1.2f)e.PushBack(dir,1.6f,.2f);
  }
  protected override void Update(){
   base.Update();var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!block)return;
   if(plateR){var b=new MaterialPropertyBlock();float pulse=IsSolved?2.4f:.6f+Mathf.Sin(Time.time*3f)*.35f;b.SetColor("_EmissionColor",new Color(.9f,.65f,.2f)*pulse);plateR.SetPropertyBlock(b);}
   if(slideT<1f){
    slideT=Mathf.Min(1f,slideT+Time.deltaTime/.2f);float k=1f-(1f-slideT)*(1f-slideT);
    block.position=Vector3.Lerp(from,to,k);
    if(slideT>=1f){
     KenneyPuff.Burst(block.position+Vector3.up*.15f,new Color(.6f,.55f,.48f),8,.7f);
     Vector3 d=block.position-plate.position;d.y=0;
     if(!IsSolved&&d.magnitude<.6f){block.position=new Vector3(plate.position.x,block.position.y,plate.position.z);Solve(Center);}
    }
   }
  }
 }

 // ---- CRYSTAL RUN ---------------------------------------------------------------------------------------------
 public sealed class CrystalRunPuzzle:PuzzleSite,RealmPuzzles.IStrikeTarget,RealmPuzzles.ISpellTarget {
  Transform crystal;Transform ledge;readonly List<Transform> steps=new List<Transform>();float timeLeft;bool running;Vector3 ledgeTop;float cool;
  public bool Running=>running;public float TimeLeft=>timeLeft;public Vector3 LedgeTop=>ledgeTop;public int StepCount=>steps.Count;
  static Material phantomMat;
  protected override bool Setup(RealmWorld.PuzzleSlot slot){
   if(!FindSpot(new Vector3(0,0,-slot.length*.2f),1.2f,out var p))return false;
   crystal=Piece("Puzzle crystal",p);
   ExpansionChapter.PlacePuzzleModel("Props/Expansion/CrystalShrine",crystal,new Color(.5f,.85f,1f),out float h);
   if(!phantomMat){phantomMat=new Material(Shader.Find("Standard")){name="Phantom step"};phantomMat.SetFloat("_Mode",3f);phantomMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);phantomMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);phantomMat.SetInt("_ZWrite",0);phantomMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");phantomMat.renderQueue=3000;phantomMat.color=new Color(.45f,.8f,1f,.55f);phantomMat.EnableKeyword("_EMISSION");phantomMat.SetColor("_EmissionColor",new Color(.25f,.6f,1f));}
   // Phantom stairs: a rising spiral around the shrine, ending at a floating ledge above the deck.
   Vector3 c=p;float baseY=p.y;int n=5;float radius=2.3f;float a0=Random.Range(0f,360f);
   for(int i=0;i<n;i++){
    float a=(a0+i*62f)*Mathf.Deg2Rad;Vector3 sp=c+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;sp.y=baseY+.85f+i*.8f;
    var s=Piece("Puzzle phantom step "+(i+1),sp);var v=GameObject.CreatePrimitive(PrimitiveType.Cube);v.name="Phantom body";v.transform.SetParent(s,false);v.transform.localScale=new Vector3(1.45f,.22f,1.45f);v.GetComponent<Renderer>().sharedMaterial=phantomMat;
    s.gameObject.SetActive(false);steps.Add(s);
   }
   float la=(a0+n*62f)*Mathf.Deg2Rad;ledgeTop=c+new Vector3(Mathf.Cos(la),0,Mathf.Sin(la))*radius*.6f;ledgeTop.y=baseY+.85f+n*.8f;
   ledge=Piece("Puzzle phantom ledge",ledgeTop);var lv=GameObject.CreatePrimitive(PrimitiveType.Cube);lv.name="Ledge body";lv.transform.SetParent(ledge,false);lv.transform.localPosition=Vector3.down*.15f;lv.transform.localScale=new Vector3(2.1f,.3f,2.1f);lv.GetComponent<Renderer>().sharedMaterial=phantomMat;
   ledge.gameObject.SetActive(false);
   return true;
  }
  public bool OnStrike(Vector3 from,Vector3 forward,float reach,int power,float arcDot){
   if(!crystal)return false;Vector3 d=crystal.position-from;if(Mathf.Abs(d.y)>2.2f)return false;d.y=0;float m=d.magnitude;
   if(m>reach+1.1f||(arcDot>-1f&&m>.01f&&Vector3.Dot(forward,d/m)<=arcDot))return false;Begin();return true;
  }
  public bool OnSpell(Vector3 at,int power,float radius){if(!crystal)return false;if((crystal.position+Vector3.up*1f-at).magnitude<radius+1f){Begin();return true;}return false;}
  public void Begin(){
   if(IsSolved||running||cool>0f)return;
   running=true;timeLeft=9f+Mathf.Max(0,4-Level/4)*.5f;
   var g=RealmGame.I;g.Sound("upgrade");Vfx.Play("ga_vfx_Portal_01",crystal.position+Vector3.up*1f,Quaternion.identity,.8f);
   StartCoroutine(Reveal());
  }
  System.Collections.IEnumerator Reveal(){
   foreach(var s in steps){if(!running)yield break;s.gameObject.SetActive(true);s.localScale=Vector3.one*.2f;RealmGame.I.Sound("gem",1.2f);float t=0f;while(t<.12f){if(RealmGame.I.Screen==GameScreen.Playing)t+=Time.deltaTime;s.localScale=Vector3.one*Mathf.Lerp(.2f,1f,t/.12f);yield return null;}s.localScale=Vector3.one;}
   if(running){ledge.gameObject.SetActive(true);if(!IsSolved)TreasureCache.Raise(this,ledgeTop);Physics.SyncTransforms();}
  }
  protected override void Update(){
   base.Update();var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   if(cool>0f)cool-=Time.deltaTime;
   if(!running)return;
   // Reaching the ledge seals the run (the cache opens on contact).
   var cache=GetComponentInChildren<TreasureCache>();
   Vector3 d=g.Player.transform.position-ledgeTop;
   if(!IsSolved&&Mathf.Abs(d.y)<1.2f&&new Vector2(d.x,d.z).magnitude<1.3f){IsSolved=true;RealmPuzzles.CountSolve();ScreenFx.Title("PUZZLE SOLVED",new Color(1f,.82f,.35f),2.2f);g.Sound("checkpoint");g.Haptic();}
   if(IsSolved){if(cache==null||cache.IsOpen){timeLeft-=Time.deltaTime;if(timeLeft<-1.5f)End(false);}return;}
   timeLeft-=Time.deltaTime;
   bool blink=timeLeft<2.2f&&Mathf.Repeat(timeLeft*6f,1f)<.45f;
   foreach(var s in steps)if(s.gameObject.activeSelf){var r=s.GetComponentInChildren<Renderer>();if(r)r.enabled=!blink;}
   if(timeLeft<=0f)End(true);
  }
  void End(bool failed){
   running=false;foreach(var s in steps){var r=s.GetComponentInChildren<Renderer>();if(r)r.enabled=true;s.gameObject.SetActive(false);}
   if(!IsSolved){ledge.gameObject.SetActive(false);foreach(var c in GetComponentsInChildren<TreasureCache>())Destroy(c.gameObject);cool=1f;if(failed){RealmGame.I.Sound("power_fail");RealmGame.I.Tell("The phantom stairs faded. Strike the crystal to try again.",3f);}}
   Physics.SyncTransforms();
  }
 }
}
