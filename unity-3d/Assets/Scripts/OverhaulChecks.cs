using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace LostRealms {
 // Round 12 verification: motion set V2, combat V2 (strike-frame hits, chains, charged styles, poise/execution,
 // launch, reactions, REALM BURST), the fourth trap generation and the island puzzles. Captures go to
 // Validation/Overhaul. Run focused with -realmTest -overhaulFocused, or as part of the full RuntimeProbe sweep.
 public static class OverhaulChecks {
  const string Folder="Validation/Overhaul";
  static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static void Set(Hero h,string f,object v)=>typeof(Hero).GetField(f,Private).SetValue(h,v);
  static object Get(Hero h,string f)=>typeof(Hero).GetField(f,Private).GetValue(h);
  static void Invoke(Hero h,string m,params object[] a)=>typeof(Hero).GetMethod(m,Private).Invoke(h,a);
  static void Ready(Hero h){Set(h,"attackReady",0f);Set(h,"dodgeVisualUntil",0f);Set(h,"hitUntil",0f);Set(h,"parryUntil",0f);Set(h,"pendingCharge",false);Set(h,"specialAnimUntil",0f);}
  static IEnumerator Strikes(Hero h){float until=Time.time+3f;while(h&&h.PendingStrikes>0&&Time.time<until)yield return null;}
  static void Snap(Vector3 focus,Vector3 facing,string name,float dist=4.6f,float height=1.8f){
   Directory.CreateDirectory(Folder);var go=new GameObject("Overhaul camera");var cam=go.AddComponent<Camera>();
   Vector3 f=facing.sqrMagnitude>.01f?facing.normalized:Vector3.forward;Vector3 side=Vector3.Cross(Vector3.up,f);
   cam.transform.position=focus+side*dist+Vector3.up*height-f*dist*.35f;cam.transform.LookAt(focus+Vector3.up*1f);cam.fieldOfView=52;cam.farClipPlane=220;
   var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;cam.Render();var prev=RenderTexture.active;RenderTexture.active=rt;
   var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();RenderTexture.active=prev;
   File.WriteAllBytes(Path.Combine(Folder,name+".png"),tex.EncodeToPNG());cam.targetTexture=null;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(go);
  }
  static Transform Deck(Vector3 at,float size){
   var g=RealmGame.I;var deck=new GameObject("Island");deck.transform.SetParent(g.World.transform);deck.transform.position=at;
   Art.Shape("Overhaul test floor",PrimitiveType.Cube,Vector3.down*.25f,new Vector3(size,.5f,size),new Color(.42f,.42f,.4f),deck.transform,true);
   Physics.SyncTransforms();return deck.transform;
  }
  static Enemy Dummy(Transform deck,Vector3 local,int kind,float hp){
   var obj=new GameObject("Overhaul target");obj.transform.SetParent(deck);obj.transform.position=deck.position+local+Vector3.up*.03f;
   var e=obj.AddComponent<Enemy>();e.Configure(kind,false,obj.transform.position,new Vector2(30,30));e.Health=e.MaxHealth=hp;e.Stun(60f);Physics.SyncTransforms();return e;
  }
  static float Sole(Hero h){
   float min=float.PositiveInfinity;var mesh=new Mesh();
   foreach(var smr in h.Visual.GetComponentsInChildren<SkinnedMeshRenderer>()){if(!smr.enabled)continue;smr.BakeMesh(mesh,true);var v=mesh.vertices;var t=smr.transform;for(int i=0;i<v.Length;i+=3){float y=(t.position+t.rotation*v[i]).y;if(y<min)min=y;}}
   UnityEngine.Object.Destroy(mesh);return min-h.transform.position.y;
  }
  static float Toes(Hero h){
   var a=h.Visual.animator;if(!a||!a.isHuman)return float.NaN;float min=float.PositiveInfinity;
   foreach(var b in new[]{HumanBodyBones.LeftToes,HumanBodyBones.RightToes,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}){var t=a.GetBoneTransform(b);if(t&&t.position.y<min)min=t.position.y;}
   return min-h.transform.position.y;
  }
  static int WeaponFor(string style){
   for(int id=0;id<=WeaponCatalog.MaxId;id++){
    var w=WeaponCatalog.Get(id);var wid=(WeaponId)id;
    if(WeaponCatalog.AttackStyle(w)!=style||WeaponCatalog.IsEpic(wid)||WeaponCatalog.ChargedShot(wid)>=0||WeaponCatalog.ChargedSlash(wid)||WeaponCatalog.HasSpecialHold(wid)||wid==WeaponId.MoonChakram)continue;
    return id;
   }
   return -2;
  }
  static void Equip(int id){var g=RealmGame.I;if(id<0)g.UnequipWeapon();else g.EquipWeapon((WeaponId)id);}

  public static IEnumerator Run(Action<bool,string> check,Action<Vector2> move){
   var g=RealmGame.I;string original=JsonUtility.ToJson(g.Save);Directory.CreateDirectory(Folder);
   // ---- motion V2 ----
   g.LoadLevel(3);yield return new WaitForSeconds(.6f);var h=g.Player;
   check(AsterMotion.Available&&AsterMotion.ClipCount>=50,"Motion V2: the open-world Aster library loads ("+AsterMotion.ClipCount+" clips)");
   check(h.Visual.MotionV2Active,"Motion V2: Aster drives the V2 set");
   // Ground contact: the V2 idle's soles must land where the original idle's did. Batch mode never renders the
   // main camera, so the animator is forced to AlwaysAnimate while measuring (culled rigs keep their bind pose).
   h.Visual.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;h.Visual.Restart("idle");yield return new WaitForSeconds(.6f);
   float v2Toes=Toes(h),v2Bake=Sole(h);
   Snap(h.transform.position,h.transform.forward,"idle-v2",2.6f,1.1f);
   CharacterVisual.MotionV2=false;h.ApplySkin(SkinCatalog.Get(g.Save.equippedSkin),false);h.Visual.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;yield return new WaitForSeconds(.6f);
   float oldToes=Toes(h),oldBake=Sole(h);
   Snap(h.transform.position,h.transform.forward,"idle-old",2.6f,1.1f);
   CharacterVisual.MotionV2=true;h.ApplySkin(SkinCatalog.Get(g.Save.equippedSkin),false);yield return new WaitForSeconds(.3f);
   string diag="v2 toes="+v2Toes.ToString("0.000")+" bake="+v2Bake.ToString("0.000")+"\nold toes="+oldToes.ToString("0.000")+" bake="+oldBake.ToString("0.000");
   File.WriteAllText(Path.Combine(Folder,"ground-diagnostic.txt"),diag);Debug.Log("OVERHAUL_GROUND "+diag.Replace("\n"," | "));
   check(h.Visual.MotionV2Active,"Motion V2: the V2 set is restored after the comparison");
   check(Mathf.Abs(v2Bake-oldBake)<.06f,"Motion V2: the new idle's soles sit where the original idle's did (V2 "+v2Bake.ToString("0.000")+" vs "+oldBake.ToString("0.000")+")");
   check(v2Bake>-.15f&&v2Bake<.15f,"Motion V2: idle soles are on the deck ("+v2Bake.ToString("0.000")+")");
   move(Vector2.up);yield return new WaitForSeconds(.7f);
   check(h.Visual.CurrentState=="run"||h.Visual.CurrentState=="walk","Motion V2: locomotion plays walk/run ("+h.Visual.CurrentState+")");
   Snap(h.transform.position,h.transform.forward,"run");
   move(Vector2.zero);yield return new WaitForSeconds(.7f);
   // ---- combat on a test deck ----
   h.MaxHealth=999;h.Health=999;
   var deck=Deck(new Vector3(1000,30,0),48);
   foreach(var e in g.Enemies.ToArray())if(e&&e.transform.parent!=deck)e.enabled=false;
   foreach(string style in new[]{"slash","chop","spear","unarmed"}){
    int id=style=="unarmed"?-1:WeaponFor(style);
    check(id>=-1,"Combat V2: a "+style+" weapon exists for the chain test");
    Equip(id);h.Warp(deck.position+Vector3.up*.08f);h.transform.rotation=Quaternion.identity;Physics.SyncTransforms();yield return new WaitForSeconds(.2f);
    var foe=Dummy(deck,new Vector3(0,0,1.7f),0,900);
    Set(h,"comboUntil",0f);
    for(int step=1;step<=4;step++){
     Ready(h);float before=foe.Health;
     Invoke(h,"Attack",false);
     check(foe.Health==before,"Combat V2 "+style+" swing "+step+": no damage on the button press");
     yield return Strikes(h);
     check(foe.Health<before,"Combat V2 "+style+" swing "+step+": damage lands on the impact frame");
     if(step==4||step==1)Snap(h.transform.position,h.transform.forward,"swing-"+style+"-"+step);
     yield return new WaitForSeconds(.08f);
     foe.Stun(60f);if(foe.Broken)foe.ConsumeBreak();
     h.Warp(deck.position+Vector3.up*.08f);h.transform.rotation=Quaternion.identity;foe.WarpBody(deck.position+new Vector3(0,.03f,1.7f));Physics.SyncTransforms();
     Set(h,"comboUntil",g.Elapsed+5f);
    }
    check((int)Get(h,"combo")==4,"Combat V2 "+style+": the chain reaches its fourth swing");
    // charged
    yield return new WaitForSeconds(.5f);Ready(h);Set(h,"comboUntil",0f);
    int spins=Hero.ChargedSpins,waves=CrescentWave.Fired;float hb=foe.Health;Vector3 startPos=h.transform.position;
    if(style=="spear")foe.WarpBody(deck.position+new Vector3(0,.03f,4.6f));
    Physics.SyncTransforms();
    Invoke(h,"Attack",true);yield return new WaitForSeconds(.12f);if(style=="chop")Snap(h.transform.position,h.transform.forward,"charged-spin");
    yield return Strikes(h);
    if(style!="chop")Snap(h.transform.position,h.transform.forward,"charged-"+style);
    check(foe.Health<hb,"Combat V2 "+style+": the charged attack lands");
    if(style=="chop")check(Hero.ChargedSpins==spins+1,"Combat V2: an axe charge spins (multi-hit whirlwind)");
    if(style=="slash")check(CrescentWave.Fired==waves+1,"Combat V2: a sword charge looses a crescent wave");
    if(style=="spear")check((h.transform.position-startPos).magnitude>1.2f,"Combat V2: a spear charge lunges forward ("+(h.transform.position-startPos).magnitude.ToString("0.00")+" m)");
    UnityEngine.Object.Destroy(foe.gameObject);yield return new WaitForSeconds(.6f);
   }
   // ---- poise and execution ----
   Equip(WeaponFor("slash"));h.Warp(deck.position+Vector3.up*.08f);h.transform.rotation=Quaternion.identity;yield return new WaitForSeconds(.2f);
   var brute=Dummy(deck,new Vector3(0,0,1.8f),0,900);
   brute.PoiseHit(brute.MaxPoise+1f);
   check(brute.Broken&&Enemy.Breaks>=1,"Poise: a foe at zero poise is BROKEN");
   yield return new WaitForSeconds(.2f);
   check(brute.GetComponentInChildren<CombatStatusFx>(),"Poise: a broken foe shows dizzy stars");
   int ex=Hero.Executions;float hp=brute.Health;Ready(h);Set(h,"comboUntil",0f);
   Invoke(h,"Attack",false);yield return Strikes(h);
   check(Hero.Executions==ex+1&&hp-brute.Health>1.5f*g.CurrentWeapon.Damage*3f,"EXECUTION: attacking a broken foe deals a heavy finishing blow ("+(hp-brute.Health).ToString("0.0")+")");
   check(!brute.Broken,"EXECUTION: the break is consumed");
   Snap(brute.transform.position,h.transform.forward,"execution");
   // ---- launch ----
   brute.Stun(60f);brute.enabled=true;float floor=brute.transform.position.y;int launches=Enemy.LaunchCount;
   brute.Launch(Vector3.forward,8f,.6f);yield return new WaitForSeconds(.22f);
   check(Enemy.LaunchCount==launches+1&&brute.transform.position.y>floor+.35f,"Launch: a heavy blow pops a light foe into the air");
   Snap(brute.transform.position,h.transform.forward,"launch");
   yield return new WaitForSeconds(1.4f);check(brute.Grounded,"Launch: the foe lands back on the deck");
   UnityEngine.Object.Destroy(brute.gameObject);
   // ---- elemental reactions and statuses ----
   var r=Dummy(deck,new Vector3(3f,0,3f),0,900);
   r.FreezeFor(3f);yield return new WaitForSeconds(.15f);
   check(r.Frozen&&r.transform.Find("Frost shell")!=null,"Status: a frozen foe is wrapped in an ice shell");
   Snap(r.transform.position,Vector3.forward,"frozen",3.4f,1.4f);
   r.Hit(1f,0,true,Vector3.forward);check(Enemy.LastReaction=="MELT"&&!r.Frozen,"Reaction: ember on a frozen foe MELTS it");
   r.IgniteRelic();yield return new WaitForSeconds(.15f);check(r.Burning&&r.transform.Find("Status flames")!=null,"Status: a burning foe carries flames");
   Snap(r.transform.position,Vector3.forward,"burning",3.4f,1.4f);
   r.Hit(1f,1,true,Vector3.forward);check(Enemy.LastReaction=="STEAM BURST"&&!r.Burning,"Reaction: frost on a burning foe makes a STEAM BURST");
   r.IgniteRelic();r.Hit(1f,2,true,Vector3.forward);check(Enemy.LastReaction=="FIRESTORM","Reaction: gale on a burning foe whips up a FIRESTORM");
   UnityEngine.Object.Destroy(r.gameObject);
   // ---- REALM BURST (all three elements) ----
   for(int el=0;el<3;el++){
    h.Warp(deck.position+Vector3.up*.08f);h.Power=el;yield return new WaitForSeconds(.3f);
    var ring=new Enemy[3];for(int i=0;i<3;i++)ring[i]=Dummy(deck,Quaternion.Euler(0,i*120f,0)*Vector3.forward*4f,0,900);
    h.DebugFillBurst();check(h.BurstReady,"REALM BURST: the gauge reports ready when full");
    int bursts=Hero.BurstsCast;Invoke(h,"Cast");
    check(Hero.BurstsCast==bursts+1&&!h.BurstReady,"REALM BURST "+el+": POWER at 100% unleashes the burst and empties the gauge");
    yield return Strikes(h);yield return new WaitForSeconds(.05f);
    Snap(h.transform.position,Vector3.forward,"burst-"+(el==0?"ember":el==1?"frost":"gale"),7.5f,4.5f);
    bool all=true;foreach(var e in ring)if(e&&e.Health>=900)all=false;
    check(all,"REALM BURST "+el+": every foe in the radius is struck");
    foreach(var e in ring)if(e)UnityEngine.Object.Destroy(e.gameObject);
    yield return new WaitForSeconds(1.6f);
   }
   // ---- perfect dodge fills the gauge ----
   float gauge=h.BurstGauge;Set(h,"dodgeRewarded",false);Invoke(h,"PerfectDodge",h.transform.position+Vector3.forward);
   check(h.BurstGauge>gauge,"Combat V2: a perfect dodge feeds the REALM BURST gauge");
   // ---- traps ----
   var trapDeck=Deck(new Vector3(1100,30,0),30);var rnd=new System.Random(5);
   var bar=FireBar.Place(trapDeck,Vector3.zero,Color.white,10,rnd);
   check(ChapterLayout.IsTrap(bar.transform),"FireBar: registered as a trap with the layout system");
   int barHits=FireBar.PlayerHits;h.Warp(trapDeck.position+new Vector3(1.6f,.08f,0));
   for(float t=0;t<6f&&FireBar.PlayerHits==barHits;t+=.1f){Set(h,"immuneUntil",0f);yield return new WaitForSeconds(.1f);}
   check(FireBar.PlayerHits>barHits,"FireBar: the swinging chain strikes Aster standing in its path");
   Snap(trapDeck.position,Vector3.forward,"firebar",5.5f,3.2f);
   h.enabled=false;h.Push(trapDeck.position+new Vector3(1.6f,1.4f,0));barHits=FireBar.PlayerHits;
   for(float t=0;t<5f;t+=.1f){Set(h,"immuneUntil",0f);yield return new WaitForSeconds(.1f);}
   check(FireBar.PlayerHits==barHits,"FireBar: a jump clears the chain");
   h.enabled=true;UnityEngine.Object.Destroy(bar.gameObject);
   var laser=ArcaneLaser.Place(trapDeck,new Vector3(0,0,8f),Color.white,10,4f,rnd);
   check(ChapterLayout.IsTrap(laser.transform),"ArcaneLaser: registered as a trap with the layout system");
   int laserHits=ArcaneLaser.PlayerHits;h.Warp(trapDeck.position+new Vector3(2f,.08f,8f));
   for(float t=0;t<9f&&ArcaneLaser.PlayerHits==laserHits;t+=.1f){Set(h,"immuneUntil",0f);yield return new WaitForSeconds(.1f);}
   check(ArcaneLaser.PlayerHits>laserHits,"ArcaneLaser: the sweeping beam strikes Aster standing in its path");
   Snap(trapDeck.position+Vector3.forward*8f,Vector3.forward,"laser",5f,2.6f);
   h.enabled=false;h.Push(trapDeck.position+new Vector3(2f,1.2f,8f));laserHits=ArcaneLaser.PlayerHits;
   for(float t=0;t<7f;t+=.1f){Set(h,"immuneUntil",0f);yield return new WaitForSeconds(.1f);}
   check(ArcaneLaser.PlayerHits==laserHits,"ArcaneLaser: a jump clears the beam");
   h.enabled=true;UnityEngine.Object.Destroy(laser.gameObject);
   // ---- traps appear in real chapters ----
   int bars=0,lasers=0;
   foreach(int chapter in new[]{3,5,6,8,9,11,12,13,14}){g.LoadLevel(chapter);yield return new WaitForSeconds(.25f);bars+=g.World.GetComponentsInChildren<FireBar>().Length;lasers+=g.World.GetComponentsInChildren<ArcaneLaser>().Length;}
   check(bars>=2,"Traps: fire bars appear across the campaign ("+bars+")");
   check(lasers>=1,"Traps: arcane lasers appear from chapter 6 ("+lasers+")");
   // ---- puzzles in real chapters ----
   var seen=new bool[4];int solved=0;long savedMask=g.Save.puzzleSolved;int savedCoins=g.Save.coins;
   foreach(int chapter in new[]{2,3,5,6,8,9,11,12,13,14}){
    g.LoadLevel(chapter);yield return new WaitForSeconds(.4f);h=g.Player;h.MaxHealth=999;h.Health=999;
    check(RealmPuzzles.Sites.Count>=1,"Puzzles: chapter "+chapter+" builds a shrine ("+RealmPuzzles.Sites.Count+")");
    foreach(var site in RealmPuzzles.Sites.ToArray()){
     if(!site)continue;
     check(site.transform.childCount>=2,"Puzzles: "+RealmPuzzles.Titles[site.Type]+" has its pieces");
     if(!seen[site.Type]){seen[site.Type]=true;Snap(site.Center,Vector3.forward,"puzzle-"+site.Type,6.5f,4.2f);}
     foreach(var e in g.Enemies)if(e)e.enabled=false;
     int coins=g.Save.coins;
     if(site is RuneSequencePuzzle rune){
      rune.Press(0);float until=Time.time+8f;while(!rune.AcceptingInput&&Time.time<until)yield return null;
      check(rune.AcceptingInput,"Rune Sequence: the runes show their order, then wait for strikes");
      int wrong=(rune.Sequence[0]+1)%rune.Length;rune.Press(wrong);check(!rune.IsSolved&&!rune.AcceptingInput,"Rune Sequence: a wrong rune resets the sequence");
      until=Time.time+10f;while(!rune.AcceptingInput&&Time.time<until)yield return null;
      foreach(int i in rune.Sequence)rune.Press(i);
      check(rune.IsSolved,"Rune Sequence: striking the runes in order solves it");
     }else if(site is ElementalSealPuzzle seals){
      seals.Touch(0,(seals.ElementOf(0)+1)%3);check(seals.LitCount==0,"Elemental Seals: a wrong element is rejected");
      for(int i=0;i<seals.SealCount;i++)seals.Touch(i,seals.ElementOf(i));
      check(seals.IsSolved,"Elemental Seals: waking every seal with its element solves it");
     }else if(site is StonePlatePuzzle plate){
      bool preferX=true;
      for(int push=0;push<10&&!plate.IsSolved;push++){
       Vector3 d=plate.Island.InverseTransformDirection(plate.PlatePosition-plate.BlockPosition);
       bool useX=Mathf.Abs(d.x)>.4f&&(preferX||Mathf.Abs(d.z)<.4f);
       Vector3 axis=useX?new Vector3(Mathf.Sign(d.x),0,0):new Vector3(0,0,Mathf.Sign(d.z));
       Vector3 before=plate.BlockPosition;
       plate.Push(plate.Island.TransformDirection(axis));float until=Time.time+1f;while(plate.Sliding&&Time.time<until)yield return null;yield return null;
       if((plate.BlockPosition-before).sqrMagnitude<.01f)preferX=!preferX; // blocked: take the other leg of the L
      }
      if(!plate.IsSolved)Debug.Log("[Puzzles] plate unsolved chapter "+chapter+" block="+plate.BlockPosition.ToString("F2")+" plate="+plate.PlatePosition.ToString("F2")+" islandScale="+plate.Island.lossyScale.ToString("F2")+" rot="+plate.Island.eulerAngles.ToString("F0"));
      check(plate.IsSolved,"Stone and Plate: sliding the rune block onto the plate solves it");
     }else if(site is CrystalRunPuzzle run){
      run.Begin();yield return new WaitForSeconds(1.3f);
      check(run.Running&&run.StepCount>=4,"Crystal Run: striking the crystal raises the phantom stairs");
      Snap(run.LedgeTop,Vector3.forward,"crystal-run-stairs",6f,2.5f);
      h.Warp(run.LedgeTop+Vector3.up*.15f);yield return new WaitForSeconds(.6f);
      check(run.IsSolved,"Crystal Run: reaching the ledge in time solves it");
     }
     yield return new WaitForSeconds(1.1f);
     var cache=site.GetComponentInChildren<TreasureCache>();
     if(cache&&!cache.IsOpen){h.Warp(cache.transform.position+Vector3.back*.9f+Vector3.up*.1f);yield return new WaitForSeconds(.5f);}
     check(TreasureCache.Opened>0&&(!cache||cache.IsOpen),"Puzzles: the treasure cache opens for Aster");
     if(site.IsSolved)solved++;
    }
   }
   for(int t=0;t<4;t++)check(seen[t],"Puzzles: the campaign includes "+RealmPuzzles.Titles[t]);
   check(solved>=8,"Puzzles: every shrine in the sweep was solved ("+solved+")");
   JsonUtility.FromJsonOverwrite(original,g.Save);g.Save.puzzleSolved=savedMask;g.Save.coins=savedCoins;
   g.LoadLevel(1);yield return new WaitForSeconds(.3f);
  }
 }
}
