#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
   // ---- Phase 0: Frost freeze + MELT + ICE SHATTER, Pulse, MoonChakram, AstersBlade, Arabic cache ----
   var fr=Dummy(deck,new Vector3(4f,0,3f),0,900);
   fr.Hit(1f,1,true,Vector3.forward);check(fr.Frozen,"Phase 0: first Frost hit freezes foe instead of self-shattering");
   fr.Hit(1f,0,true,Vector3.forward);check(Enemy.LastReaction=="MELT"&&!fr.Frozen,"Phase 0: Frost hit followed by Ember hit triggers MELT");
   fr.Hit(1f,1,true,Vector3.forward);check(fr.Frozen,"Phase 0: second Frost hit freezes again");
   fr.Hit(3f,-1,false,Vector3.forward);check(!fr.Frozen,"Phase 0: follow-up heavy blow shatters frozen foe");
   UnityEngine.Object.Destroy(fr.gameObject);
   Pulse.Create(deck.position+Vector3.up*.1f,2f,Color.cyan,.4f);
   var pulseObj=GameObject.Find("Pulse ring");
   check(pulseObj&&pulseObj.GetComponentInChildren<MeshRenderer>()!=null,"Phase 0: Pulse creates visible ring MeshRenderer");
   Equip((int)WeaponId.MoonChakram);h.Warp(deck.position+Vector3.up*.08f);h.transform.rotation=Quaternion.identity;yield return new WaitForSeconds(.1f);
   Ready(h);Set(h,"comboUntil",0f);
   int wavesBefore=CrescentWave.Fired;Invoke(h,"Attack",true);yield return Strikes(h);
   check(CrescentWave.Fired==wavesBefore&&UnityEngine.Object.FindAnyObjectByType<ChakramProjectile>()!=null,"Phase 0: MoonChakram charged V2 spawns ChakramProjectile without CrescentWave");
   check(ChestSystem.GetStandardWeapons().Contains(WeaponId.AstersBlade),"Phase 0: AstersBlade is in standard weapon pool");
   bool prevArabic=GameLanguage.IsArabic;GameLanguage.SetArabic(true,false);
   var testStyle=new GUIStyle(){fontSize=18};
   check(ReferenceEquals(GameLanguage.Style(testStyle),GameLanguage.Style(testStyle)),"Phase 0: GameLanguage.Style caches Arabic GUIStyle");
   GameLanguage.SetArabic(prevArabic,false);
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
   // ---- Phase 1: Aerial combat, Lock-On, Camera Pitch, Grapple 2.0, CombatStyle, Unarmed 6, Special-Hold Poise ----
   Equip(WeaponFor("slash"));
   h.Warp(deck.position+Vector3.up*.08f);h.transform.rotation=Quaternion.identity;Physics.SyncTransforms();yield return new WaitForSeconds(.15f);
   var airFoe=Dummy(deck,new Vector3(0,0,1.65f),0,900);
   h.Push(deck.position+Vector3.up*2.0f);yield return new WaitForFixedUpdate();
   int airBefore=Hero.AirCombos;float airHp=airFoe.Health;Ready(h);
   for(int s=0;s<3;s++){
    Ready(h);Invoke(h,"Attack",false);yield return Strikes(h);
    h.Push(deck.position+Vector3.up*1.9f);yield return new WaitForFixedUpdate();
   }
   check(Hero.AirCombos>=airBefore+3&&airFoe.Health<airHp&&!h.Plunging,"Phase 1: 3-hit air combo hits suspended target without triggering plunge");
   Invoke(h,"StartPlunge");check(h.Plunging,"Phase 1: deliberate air plunge enters Plunging state");
   h.Warp(deck.position+Vector3.up*.08f);yield return new WaitForSeconds(.25f);
   h.Push(deck.position+Vector3.up*2.0f);yield return new WaitForFixedUpdate();
   int apBefore=Hero.AirParries;float bBefore=h.BurstGauge;
   Invoke(h,"Parry");Invoke(h,"ParrySuccess",airFoe.transform.position);
   check(Hero.AirParries==apBefore+1&&h.BurstGauge>bBefore,"Phase 1: air-parry executes airborne and feeds Burst (ap "+Hero.AirParries+" vs "+apBefore+", burst "+h.BurstGauge+" vs "+bBefore+", grounded="+h.Grounded+")");
   h.Warp(deck.position+Vector3.up*.08f);yield return new WaitForSeconds(.15f);
   bool prevSoftLock=g.Save.softLock;g.Save.softLock=true;
   var lockB=Dummy(deck,new Vector3(2.4f,0,2.2f),0,900);
   check(SoftLock.ToggleHardLock()&&SoftLock.HardLocked&&SoftLock.Target!=null,"Phase 1: hard lock-on engages living target");
   var firstLocked=SoftLock.Target;
   check(SoftLock.CycleHardLock(1)&&SoftLock.Target!=firstLocked,"Phase 1: hard lock-on cycles between targets");
   SoftLock.ClearHardLock();check(!SoftLock.HardLocked,"Phase 1: hard lock-on clears cleanly");
   g.Save.softLock=prevSoftLock;
   g.CameraRig.PitchInput=90f;yield return null;
   check(g.CameraRig.Pitch<=42.01f&&g.CameraRig.Pitch>=-8.01f,"Phase 1: camera pitch clamps cleanly to [-8, 42]");
   g.CameraRig.ResetBehindPlayer();
   airFoe.PoiseHit(airFoe.MaxPoise+1f);
   bool hasCombatGrp=h.FindGrappleTarget(out _,out var grpFoe,out bool grpCombat);
   check(hasCombatGrp&&grpCombat&&grpFoe!=null,"Phase 1: FindGrappleTarget resolves combat targets");
   UnityEngine.Object.Destroy(airFoe.gameObject);UnityEngine.Object.Destroy(lockB.gameObject);yield return null;
   CombatStyle.ResetRun();
   CombatStyle.Record("light",16f);CombatStyle.Record("charged",16f);CombatStyle.Record("air",16f);CombatStyle.Record("parry",18f);
   check(CombatStyle.RankIndex>=3,"Phase 1: CombatStyle climbs ranks with varied moves (rank "+CombatStyle.RankLabel+")");
   int peakR=CombatStyle.RankIndex;CombatStyle.OnPlayerDamaged();
   check(CombatStyle.RankIndex==peakR-1,"Phase 1: CombatStyle drops 1 tier when Aster takes damage");
   CombatStyle.Tick(5f);CombatStyle.Tick(5f);
   check(CombatStyle.RankIndex==0,"Phase 1: CombatStyle decays smoothly after idle timeout");
   int unarmedCount=0;
   for(int uid=(int)WeaponId.BrassFangs;uid<=(int)WeaponId.TitanCaestus;uid++){
    var udef=WeaponCatalog.Get(uid);
    if(WeaponCatalog.AttackStyle(udef)=="unarmed")unarmedCount++;
    string iname=udef.Resource.Substring(udef.Resource.LastIndexOf('/')+1);
    check(Resources.Load<Texture2D>("Weapons/Icons/"+iname)!=null,"Phase 1: unarmed weapon icon loads: "+iname);
   }
   check(unarmedCount==6,"Phase 1: all 6 collectible UNARMED weapons registered");
   Equip((int)WeaponId.AstralGauntlets);yield return null;
   var dualEq=h.GetComponentInChildren<EquippedWeapon>();
   check(dualEq!=null&&dualEq.transform.childCount>=2,"Phase 1: UNARMED weapon equips dual-hand gauntlets");
   h.DebugFillBurst();Invoke(h,"Cast");yield return Strikes(h);yield return new WaitForSeconds(.6f);
   var slamDummy=Dummy(deck,new Vector3(0,0,2.2f),0,900);
   float spBefore=slamDummy.Poise,sbBefore=h.BurstGauge;
   EarthQuakeSlam.Create(h.transform.position,h.transform.forward,4f,-1);
   yield return new WaitForSeconds(.15f);
   check((slamDummy.Poise<spBefore||slamDummy.Broken)&&h.BurstGauge>sbBefore,"Phase 1: special-hold EarthQuakeSlam damages poise and feeds Burst");
   UnityEngine.Object.Destroy(slamDummy.gameObject);
   CombatStyle.ResetRun();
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
   // ---- Phase 0: RealmGame.Accent & TrapArt.Reserved ----
   g.LoadLevel(5);yield return new WaitForSeconds(.2f);
   check(g.Accent==RealmGame.Accents[1],"Phase 0: RealmGame.Accent tracks active realm");
   g.LoadLevel(3);yield return new WaitForSeconds(.2f);int resCount=TrapArt.Reserved.Count;
   g.LoadLevel(3);yield return new WaitForSeconds(.2f);
   check(TrapArt.Reserved.Count==resCount,"Phase 0: TrapArt.Reserved clears on chapter reload");
   // ---- Phase 1: Enemy scaling, Ch 10 Whiteout Guardian & Ch 25 Fracture Keeper HP ----
   float ch1MobHp=Enemy.ComputeMaxHealth(0,false,1,0);
   float ch25MobHp=Enemy.ComputeMaxHealth(29,false,25,5);
   float keeperHp=Enemy.ComputeMaxHealth(31,true,25,5);
   check(ch25MobHp>ch1MobHp*6f&&Mathf.Approximately(keeperHp,340f),"Phase 1: tiered scaling curves late mobs ("+ch25MobHp+") and Fracture Keeper ("+keeperHp+" HP)");
   g.LoadLevel(10);yield return new WaitForSeconds(.3f);
   var whiteoutBoss=g.Enemies.Find(e=>e&&e.Boss&&e.Kind==10);
   check(whiteoutBoss!=null&&whiteoutBoss.IsWhiteoutBoss,"Phase 1: Ch 10 uses bespoke WhiteoutBossCombat");
   if(whiteoutBoss){
    whiteoutBoss.Hit(whiteoutBoss.MaxHealth*.4f,-1,false);yield return new WaitForSeconds(.15f);
    check(BossArenaMechanics.CountForBoss(whiteoutBoss,BossArenaMechanics.Kind.FrostMonolith)>=2,"Phase 1: Whiteout phase 2 spawns interactive Frost Monoliths under World");
    bool parentedUnderWorld=true;
    foreach(var bm in BossArenaMechanics.Active)if(bm.Boss==whiteoutBoss&&bm.transform.IsChildOf(whiteoutBoss.transform))parentedUnderWorld=false;
    check(parentedUnderWorld,"Phase 1: boss arena mechanics never parent under boss transform");
   }
   // ---- Phase 2: Blacksmith Forge, Curated Drops, Fair Pity & Transmog, 3-Tier Mastery, 20 Relics & Loadouts ----
   h=g.Player;var p=g.Save;
   p.coins+=6000;p.gems+=1500;p.realmShards+=100;p.NormalizeForge();p.NormalizeBuild();
   if(!p.weapons.Contains((int)WeaponId.SwordShort))p.weapons.Add((int)WeaponId.SwordShort);
   Equip((int)WeaponId.SwordShort);
   for(int lv=0;lv<BlacksmithSystem.MaxTemper;lv++)check(BlacksmithSystem.Temper(p,WeaponId.SwordShort),"Phase 2: Temper SwordShort +"+(lv+1));
   check(!BlacksmithSystem.Temper(p,WeaponId.SwordShort),"Phase 2: Temper caps cleanly at +5");
   check(Mathf.Approximately(BlacksmithSystem.DamageMult(p,WeaponId.SwordShort),1.40f),"Phase 2: +5 Temper grants 1.40x weapon damage");
   check(BlacksmithSystem.SocketRune(p,WeaponId.SwordShort,0)&&WeaponCatalog.EffectiveAffinity(p,WeaponCatalog.Get(WeaponId.SwordShort))==0,"Phase 2: Ember Rune overrides weapon affinity");
   check(BlacksmithSystem.SocketRune(p,WeaponId.SwordShort,4)&&BlacksmithSystem.PoiseMult(p,WeaponId.SwordShort)>1.5f,"Phase 2: Poise Rune scales weapon poise");
   var eqWep=h.GetComponentInChildren<EquippedWeapon>();
   if(eqWep)eqWep.RefreshAppearance();
   check(ChestSystem.WorldDrops.Length==4&&ChestSystem.BossTrophyWeapons.Length==6&&ChestSystem.RealmCacheWeapons.Length==12&&ChestSystem.DungeonTreasureWeapons.Length==6,"Phase 2: curated weapon tables sized cleanly (4/6/12/6)");
   int preShards=p.realmShards;
   ChestSystem.GrantCuratedWeapon(g,ChestSystem.BossTrophyWeapons[0],"Test Trophy");
   check((p.weapons.Contains((int)ChestSystem.BossTrophyWeapons[0])||p.realmShards>preShards),"Phase 2: curated trophy grants weapon or duplicate shards");
   p.goldenPity=ChestSystem.GoldenPityLimit-1;
   var gpReward=ChestSystem.Open(ChestType.Golden,p);
   check(gpReward.Rarity>=RewardRarity.Rare&&p.goldenPity==0,"Phase 2: Golden Chest guarantees Rare+ on pull 5 and resets pity");
   p.sovereignEssence=ChestSystem.SovereignCraftCost;p.skins.Remove((int)SkinId.AetherSovereign);
   check(g.CraftSovereign()&&p.skins.Contains((int)SkinId.AetherSovereign),"Phase 2: 100 Sovereign Essence crafts AetherSovereign");
   g.SetVisualSkin((int)SkinId.Wanderer);h=g.Player;
   check(p.VisualSkinIndex==(int)SkinId.Wanderer&&g.CurrentSkin.Id==SkinId.AetherSovereign,"Phase 2: Transmog separates visual outfit from equipped stats");
   // 3-Tier Mastery + Capstones + 4 Relic Slots + 5 Aspect Sets + Loadouts
   p.stars[1]=3;p.stars[9]=3;p.stars[19]=3;p.NormalizeBuild();
   check(BuildProgression.UnlockedRelicSlots(p)==4&&BuildProgression.RelicCount==20,"Phase 2: 20 Relics and 4 Relic slots unlock after Ch 10 & Ch 20");
   foreach(int sunId in new[]{1,8,12,15})if(!p.relics.Contains(sunId))p.relics.Add(sunId);
   check(BuildProgression.Equip(p,1,0)&&BuildProgression.Equip(p,8,1)&&BuildProgression.Equip(p,12,2)&&BuildProgression.Equip(p,15,3),"Phase 2: equip 4 Sunfire relics across 4 slots");
   check(BuildProgression.HasSet2(p,0)&&BuildProgression.HasSet4(p,0),"Phase 2: Sunfire 2pc & 4pc set bonuses activate");
   var bladeW=WeaponCatalog.Get(WeaponId.SwordShort);
   BuildProgression.AddMasteryXp(p,bladeW,BuildProgression.CapstoneXp);
   check(BuildProgression.ChooseTier(p,0,1,1)&&BuildProgression.ChooseTier(p,0,2,1)&&BuildProgression.ChooseTier(p,0,3,1),"Phase 2: 3-tier Mastery selections unlock with Mastery XP");
   check(BuildProgression.HasCapstone(p,0,bladeW)&&BuildProgression.ExtraCombatDamageMultiplier(p,bladeW,true,true,true,false)>1.3f,"Phase 2: Blade Capstone & Tier 2/3 scaling active");
   BuildProgression.SaveLoadout(p,0,"Sunfire Blade");
   g.UnequipWeapon();BuildProgression.Equip(p,-1,3);g.SetVisualSkin(-1);
   check(BuildProgression.ApplyLoadout(g,0)&&p.equippedWeapon==(int)WeaponId.SwordShort&&p.relicD==15&&p.visualSkin==(int)SkinId.Wanderer,"Phase 2: Loadout preset restores weapon, relics & transmog");
   g.OpenBuild(3);g.OpenBuild(4);g.OpenBuild(2);
   // ---- Phase 3: 3D Sanctum Hub, Training Golem, Blueprints, 6 Dungeons, Chronicle, DialogueCard & 3D Epilogue ----
   for(int ch=1;ch<=25;ch++)check(ChapterBlueprints.Get(ch).Chapter==ch,"Phase 3: ChapterBlueprints authored for ch "+ch);
   check(DungeonAdventure.Specs.Length==6,"Phase 3: 6 Realm Dungeons registered");
   // Sanctum Hub + Training Golem
   g.EnterSanctumHub();yield return new WaitForSeconds(.2f);
   check(g.InSanctumHub&&g.Player&&g.Player.Grounded,"Phase 3: 3D Sanctum Hub spawns grounded Aster");
   check(g.Hub.LyraTransform!=null&&g.Hub.Golem!=null,"Phase 3: Sanctum Hub spawns Lyra NPC & Training Golem");
   var golemEnemy=g.Hub.Golem.GetComponent<Enemy>();
   golemEnemy.Hit(12f,0,true,Vector3.forward);yield return null;
   check(g.Hub.Golem.TotalDamage>=10f&&g.Hub.Golem.Dps>0f&&golemEnemy.Health>9000f,"Phase 3: Training Golem tracks DPS cleanly without dying");
   g.Hub.Golem.Sparring=true;check(g.Hub.Golem.Sparring,"Phase 3: Training Golem Spar mode toggles");
   g.ExitSanctumHub();check(!g.InSanctumHub,"Phase 3: ExitSanctumHub cleans up Hub state");
   // ExplosiveBarrel sandbox chain reaction
   g.LoadLevel(5);yield return new WaitForSeconds(.2f);
   var barrelDeck=Deck(new Vector3(1100,30,0),20);
   var barrelFoe=Dummy(barrelDeck,new Vector3(0,0,1.2f),0,50f);
   ExplosiveBarrel.Place(barrelDeck,new Vector3(0,.05f,0));
   if(ExplosiveBarrel.All.Count>0)ExplosiveBarrel.All[ExplosiveBarrel.All.Count-1].Detonate();
   check(barrelFoe.Health<50f,"Phase 3: ExplosiveBarrel detonation damages nearby foes");
   // Bespoke Stormveil Topologies (non-rotated)
   g.LoadLevel(16);yield return new WaitForSeconds(.2f);Vector3 s16Site2=g.World.Exploration.Sites[2].transform.position;
   g.LoadLevel(17);yield return new WaitForSeconds(.2f);Vector3 s17Site2=g.World.Exploration.Sites[2].transform.position;
   check(g.World.Exploration.Sites.Count==12&&Vector3.Distance(s16Site2,s17Site2)>2f,"Phase 3: Stormveil chapters use bespoke non-identical 12-island topologies");
   // Chapter 6 Sunken Sun Vault (Dungeon #2)
   g.LoadLevel(6);yield return new WaitForSeconds(.25f);
   check(g.Crypt!=null&&g.Crypt.SpecIndex==1&&g.Crypt.Entrance!=null,"Phase 3: Ch 6 builds Sunken Sun Vault dungeon entrance");
   if(g.Adventure&&g.Adventure.OptionalElite){g.Adventure.OptionalElite.Hit(9999f,0,false,Vector3.zero,true);yield return null;}
   check(g.Crypt.Enter()&&g.Crypt.Active,"Phase 3: Entering Sunken Sun Vault after clearing guardian");
   for(int rm=0;rm<5;rm++){
    foreach(var foe in g.Crypt.Foes)if(foe&&foe.gameObject.activeInHierarchy)foe.Hit(9999f,0,false,Vector3.zero,true);
    if(rm==2){for(int ord=0;ord<3;ord++){g.Player.Power=ord;var cf=g.Crypt.Foci.Find(f=>f.Room==2&&f.Order==ord);if(cf)g.Crypt.Restore(cf);}}
    var altar=g.Crypt.Foci.Find(f=>f.Room==rm&&f.Order<0);if(altar)g.Crypt.Restore(altar);
   }
   check(g.Save.dungeonsCleared[1]&&ChronicleArchive.Has(g.Save,15),"Phase 3: Clearing Sunken Sun Vault saves completion & unlocks Chronicle");
   g.Crypt.Leave();
   // Chronicle, DialogueCard & 3D Epilogue
   ChronicleArchive.Unlock(g,0,true);
   var chrCopy=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(g.Save));chrCopy.NormalizeBuild();
   check(ChronicleArchive.Has(chrCopy,0)&&ChronicleArchive.Has(chrCopy,15),"Phase 3: Chronicle discoveries persist across save roundtrip");
   DialogueCard.Show("Archivist Lyra","Phase 3 dialogue verification card.","VERIFICATION",4f,true);
   check(DialogueCard.Active,"Phase 3: DialogueCard displays cleanly");
   DialogueCard.Dismiss();
   check(!DialogueCard.Active,"Phase 3: DialogueCard dismisses cleanly");
   g.Save.stars[24]=3;g.ShowEnding();
   check(g.Screen==GameScreen.Complete&&g.ActiveEpilogue!=null&&g.ActiveEpilogue.BridgeCount==6,"Phase 3: 3D Epilogue builds Heart Unbound stage with 6 realm sky-bridges");
   g.CleanupEpilogueStage();

   // ---- Phase 4: Visuals, Shaders, Probes, Contact Shadows & Audio 2.0 ----
   int savedTier=g.Save.graphicsTier;
   RealmGraphics.Apply(2); // Ensure High tier before building Frozen Peaks (aurora, probe, basin, horizon)
   g.LoadLevel(8);yield return new WaitForSeconds(.25f);
   var heroShadow=g.Player?g.Player.GetComponentInChildren<ContactShadow>(true):null;
   check(RealmGraphics.HdrEnabled&&Camera.main&&Camera.main.allowHDR,"Phase 4: High tier enables HDR + ACES camera target");
   yield return null;
   check(heroShadow&&!heroShadow.IsVisible,"Phase 4: ContactShadow hides on High tier with real shadows");
   RealmGraphics.Apply(0); // Low
   check(!RealmGraphics.HdrEnabled&&Camera.main&&!Camera.main.allowHDR,"Phase 4: Low tier disables HDR cleanly");
   yield return null;
   check(heroShadow&&heroShadow.IsVisible,"Phase 4: ContactShadow visible on Low tier");
   RealmGraphics.Apply(2); // Restore High for rest of scene/audio checks
   foreach(var sPath in new[]{"Shaders/RealmPost","Shaders/RealmPanoramicSky","Shaders/FoliageWind","Shaders/Weathered","Shaders/VfxAdditive","Shaders/RealmLiquid","Shaders/RealmAurora"}){
    var sh=Resources.Load<Shader>(sPath);
    check(sh&&sh.isSupported,"Phase 4: Shader loads and is supported: "+sPath);
   }
   var atmo8=g.World?g.World.GetComponent<RealmAtmosphere>():null;
   check(atmo8&&atmo8.Probe!=null,"Phase 4: RealmAtmosphere builds skybox ReflectionProbe");
   check(atmo8&&atmo8.BasinObject!=null,"Phase 4: RealmAtmosphere builds RealmLiquid basin");
   check(atmo8&&atmo8.AuroraCount>=5,"Phase 4: Frozen Peaks revives overhead RealmAurora ribbons");
   check(atmo8&&atmo8.HorizonCount>=8,"Phase 4: RealmAtmosphere spawns distant horizon silhouettes");
   var foliMat=GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
   bool hasInstancedWind=false;
   foreach(var mr in foliMat)if(mr&&mr.sharedMaterial&&mr.sharedMaterial.shader&&mr.sharedMaterial.shader.name=="LostRealms/FoliageWind"&&mr.sharedMaterial.enableInstancing){hasInstancedWind=true;break;}
   check(hasInstancedWind,"Phase 4: FoliageWind materials enable GPU instancing");

   // Adaptive Audio 2.0 checks
   check(g.Audio&&g.Audio.SpatialPoolSize>=8,"Phase 4: Spatial audio pool allocates >=8 3D sources");
   bool savedSound=g.Save.sound,savedMusic=g.Save.music;
   g.Save.sound=true;g.Save.music=true;g.Save.NormalizeAudio();
   check(Mathf.Approximately(g.Save.masterVolume,1f)&&Mathf.Approximately(g.Save.ambienceVolume,1f),"Phase 4: Volume controls initialize cleanly to 1.0");
   var legacyAudioSave=JsonUtility.FromJson<Progress>("{\"unlocked\":5}");legacyAudioSave.NormalizeAudio();
   check(Mathf.Approximately(legacyAudioSave.masterVolume,1f)&&Mathf.Approximately(legacyAudioSave.sfxVolume,1f),"Phase 4: Legacy saves migrate volume sliders to 1.0");
   g.Audio.PlaySpatial("trap_dart",g.Player.transform.position+Vector3.right*4f,3f,15f,1f);
   check(g.Audio.ActiveSpatialVoices>=1,"Phase 4: PlaySpatial activates true 3D AudioSource");
   g.Audio.ForceLayerIntensityForTest(0.95f,0f,6f);yield return new WaitForSecondsRealtime(.55f);
   check(g.Audio.ActiveLayer==RealmAudio.MusicLayer.Combat,"Phase 4: Adaptive music transitions to Combat stem layer");
   g.Audio.ForceLayerIntensityForTest(0.95f,0.95f,6f);yield return new WaitForSecondsRealtime(.65f);
   check(g.Audio.ActiveLayer==RealmAudio.MusicLayer.Climax,"Phase 4: Adaptive music transitions to Climax stem layer");
   g.Audio.Duck(0.45f,0.5f);
   check(g.Audio.DuckFactor<.8f,"Phase 4: Duck() compresses music bed cleanly");
   g.Player.Health=1;yield return new WaitForSecondsRealtime(.7f);
   check(g.Audio.LowPassCutoff<3000f,"Phase 4: Low-HP triggers smooth music low-pass muffle (<3000 Hz)");
   g.Audio.SetRealmAmbience(4);
   check(g.Audio.CurrentAmbienceRealm==4&&g.Audio.GetAmbientClip(4)!=null,"Phase 4: Biome ambient bed switches cleanly");
   foreach(RealmAudio.FootstepSurface surf in System.Enum.GetValues(typeof(RealmAudio.FootstepSurface))){
    var fClip=g.Audio.GetFootstepClip(surf);
    check(fClip!=null&&fClip.length>.05f,"Phase 4: Surface-aware footstep buffer resolves: "+surf);
   }
   int cleanCount=0;
   foreach(var k in RealmAudio.GroupKeys){
    var arr=g.Audio.GroupClips(k);
    foreach(var ac in arr)if(ac&&ac.length>.05f)cleanCount++;
   }
   check(cleanCount>=51,"Phase 4: Clean-room SFX clips load across all RealmAudio groups ("+cleanCount+")");

   // Phase 5: ResponsiveUi (uGUI/TMP + safe-area viewport), GameLanguage O(1) lookup, AccessibilityUi, InputBindings, Touch HUD customizer, Wardrobe turntable
   ResponsiveUi.Ensure();
   check(ResponsiveUi.CanvasReady,"Phase 5: ResponsiveUi builds ScreenSpaceOverlay Canvas");
   check(ResponsiveUi.Scaler!=null&&ResponsiveUi.Scaler.uiScaleMode==UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize&&ResponsiveUi.Scaler.referenceResolution==new Vector2(1280f,720f),"Phase 5: CanvasScaler uses 1280x720 ScaleWithScreenSize");
   Vector2 rtCenter=ResponsiveUi.ScreenToVirtual(new Vector2(ResponsiveUi.OffsetX+640f*ResponsiveUi.Scale,ResponsiveUi.OffsetY+360f*ResponsiveUi.Scale));
   check(Vector2.Distance(rtCenter,new Vector2(640f,360f))<1.5f,"Phase 5: ScreenToVirtual round-trips 1280x720 center");
   ResponsiveUi.ShowBanner("PHASE 5 CHECK",Color.cyan,0.5f);
   ResponsiveUi.TriggerStarCascade(3);

   bool wasArabic=GameLanguage.IsArabic;
   check(GameLanguage.Key("text.e4164b8319ef","FALLBACK")=="ASTRAL GATE OPEN","Phase 5: GameLanguage.Key resolves English localization key");
   GameLanguage.SetArabic(true);
   string arGate=GameLanguage.Key("text.e4164b8319ef","FALLBACK");
   check(!string.IsNullOrEmpty(arGate)&&arGate!="ASTRAL GATE OPEN"&&arGate!="FALLBACK","Phase 5: GameLanguage.Key resolves Arabic localization key");
   GameLanguage.SetArabic(wasArabic);

   check(AccessibilityUi.ElementSymbol(0)!=AccessibilityUi.ElementSymbol(1)&&AccessibilityUi.ElementSymbol(1)!=AccessibilityUi.ElementSymbol(2),"Phase 5: AccessibilityUi provides distinct geometric element symbols");
   check(AccessibilityUi.ElementColor(0,ColorblindMode.Deuteranopia)!=AccessibilityUi.ElementColor(0,ColorblindMode.Standard),"Phase 5: AccessibilityUi Deuteranopia shifts Ember palette color");
   g.Save.visualSoundCues=true;
   AccessibilityUi.ReportSoundCue(g.Player.transform.position+Vector3.right*6f,"trap_dart");
   check(AccessibilityUi.ActiveCueCount>=1,"Phase 5: AccessibilityUi.ReportSoundCue tracks directional audio cues");

   string xboxAtk=InputBindings.Prompt(GameAction.Attack,g.Save,InputDeviceKind.Xbox);
   string psAtk=InputBindings.Prompt(GameAction.Attack,g.Save,InputDeviceKind.PlayStation);
   check(xboxAtk=="[X]"&&!string.IsNullOrEmpty(psAtk)&&psAtk!=xboxAtk,"Phase 5: InputBindings switches Attack prompt cleanly across Xbox and PlayStation");
   InputBindings.Rebind(g.Save,GameAction.Dash,KeyCode.C);
   var reboundCopy=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(g.Save));
   reboundCopy.NormalizeUiAndInput();
   check(InputBindings.KeyFor(reboundCopy,GameAction.Dash)==KeyCode.C,"Phase 5: Custom key rebinding persists across JSON round-trip");
   InputBindings.ResetDefaults(g.Save);
   check(InputBindings.KeyFor(g.Save,GameAction.Dash)==KeyCode.LeftShift,"Phase 5: InputBindings.ResetDefaults restores Dash to LeftShift");

   Rect defaultJump=TouchRouter.ActionRect(3);
   TouchRouter.Configure(1.2f,true,new float[8]{10f,0f,0f,15f,0f,0f,0f,0f},new float[8]);
   check(TouchRouter.ActionRect(3)!=defaultJump&&TouchRouter.StickCenter().x>640f,"Phase 5: TouchRouter applies scale, left-handed flip, and custom offsets");
   TouchRouter.ResetLayout();
   check(TouchRouter.ActionRect(3)==defaultJump,"Phase 5: TouchRouter.ResetLayout restores default ActionRect");

   var legacyUiSave=JsonUtility.FromJson<Progress>("{\"unlocked\":3}");
   legacyUiSave.NormalizeUiAndInput();
   check(Mathf.Approximately(legacyUiSave.uiTextScale,1f)&&Mathf.Approximately(legacyUiSave.cameraFov,58f)&&legacyUiSave.keyBindings!=null&&legacyUiSave.keyBindings.Length==InputBindings.ActionCount,"Phase 5: Legacy saves migrate UI/Input preferences cleanly");

   var wpGo=new GameObject("TempWardrobePreviewProbe");
   var wp=wpGo.AddComponent<WardrobePreview>();
   float yaw0=wp.TurntableYaw;
   wp.RotateBy(30f);
   check(Mathf.Abs(wp.TurntableYaw-yaw0)>20f,"Phase 5: WardrobePreview.RotateBy spins 3D turntable yaw");
   wp.ResetTurntable();
   check(Mathf.Approximately(wp.TurntableYaw,yaw0),"Phase 5: WardrobePreview.ResetTurntable restores default yaw");
   UnityEngine.Object.DestroyImmediate(wpGo);

   g.Save.parryAssist=true;
   g.Save.cameraFov=68f;
   var uiRoundTrip=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(g.Save));
   uiRoundTrip.NormalizeUiAndInput();
   check(uiRoundTrip.parryAssist&&Mathf.Approximately(uiRoundTrip.cameraFov,68f),"Phase 5: ParryAssist and cameraFov persist across JSON round-trip");

   // Phase 6: EndgameSystem (Difficulty Tiers, Ascended NG+, Master Tempering +6..+10, Ascended Relics, Speedrun Medals, Fractured Rift, Pantheon of Guardians)
   var legacyEndSave=JsonUtility.FromJson<Progress>("{\"unlocked\":4}");
   legacyEndSave.NormalizeEndgame();
   check(legacyEndSave.difficultyTier==1&&legacyEndSave.noHitChapters.Length==Campaign.Chapters&&legacyEndSave.ascendedRelics.Length==BuildProgression.RelicCount&&legacyEndSave.pantheonBossesCleared.Length==6,"Phase 6: Legacy saves migrate to Adventurer difficulty and resize endgame arrays");

   EndgameSystem.AllowDifficultyInTests=true;
   g.Save.campaignCompleted=false;
   if(g.Save.stars!=null&&g.Save.stars.Length>=25)g.Save.stars[24]=0;
   g.Save.difficultyTier=(int)DifficultyTier.Ascended;
   check(EndgameSystem.EffectiveDifficulty(g.Save)==DifficultyTier.Sovereign,"Phase 6: Ascended NG+ stays locked before Chapter 25 completion");
   check(EndgameSystem.MaxMeleeTokens(g.Save)==3&&EndgameSystem.EnemyHealthMult(g.Save)>1.2f,"Phase 6: Sovereign scales melee tokens to 3 and boosts enemy HP");
   g.Save.difficultyTier=(int)DifficultyTier.Story;
   check(EndgameSystem.PlayerDamageTakenMult(g.Save)<0.7f&&EndgameSystem.ParryWindowDelta(g.Save)>0.1f&&EndgameSystem.MaxMeleeTokens(g.Save)==1,"Phase 6: Story reduces incoming damage, widens parry window, limits melee tokens");

   check(BlacksmithSystem.EffectiveMaxTemper(g.Save)==5,"Phase 6: Max temper stays +5 prior to Chapter 25");
   g.Save.campaignCompleted=true;
   g.Save.difficultyTier=(int)DifficultyTier.Ascended;
   check(EndgameSystem.EffectiveDifficulty(g.Save)==DifficultyTier.Ascended&&EndgameSystem.EnemyHealthMult(g.Save)>1.5f,"Phase 6: Ascended NG+ activates after Chapter 25");
   check(BlacksmithSystem.EffectiveMaxTemper(g.Save)==10,"Phase 6: Master tempering +10 unlocks after Chapter 25");

   g.Save.NormalizeForge();g.Save.NormalizeBuild();
   if(!g.Save.weapons.Contains((int)WeaponId.SwordShort))g.Save.weapons.Add((int)WeaponId.SwordShort);
   g.Save.weaponLevels[(int)WeaponId.SwordShort]=5;
   g.Save.coins=5000;g.Save.realmShards=120;
   check(BlacksmithSystem.Temper(g.Save,WeaponId.SwordShort)&&BlacksmithSystem.GetLevel(g.Save,WeaponId.SwordShort)==6,"Phase 6: BlacksmithSystem tempers blade from +5 to +6");
   check(Mathf.Approximately(BlacksmithSystem.DamageMult(g.Save,WeaponId.SwordShort),1.48f),"Phase 6: +6 Master temper yields 1.48x damage multiplier");

   if(!g.Save.relics.Contains(2))g.Save.relics.Add(2);
   g.Save.relicA=2;
   float preAscDmg=BuildProgression.DamageMultiplier(g.Save,WeaponCatalog.Get(WeaponId.SwordShort),true,1,false,false);
   check(BuildProgression.AscendRelic(g.Save,2)&&BuildProgression.IsAscendedRelic(g.Save,2),"Phase 6: Owned relic ascends cleanly");
   check(BuildProgression.DamageMultiplier(g.Save,WeaponCatalog.Get(WeaponId.SwordShort),true,1,false,false)>preAscDmg,"Phase 6: Ascended relic boosts combat multiplier (+35% bonus)");

   float par1=EndgameSystem.ParTimeSeconds(1);
   check(EndgameSystem.MedalFor(1,0f)==SpeedrunMedal.None&&EndgameSystem.MedalFor(1,par1*.9f)==SpeedrunMedal.Astral&&EndgameSystem.MedalFor(1,par1*1.15f)==SpeedrunMedal.Gold&&EndgameSystem.MedalFor(1,par1*1.45f)==SpeedrunMedal.Silver&&EndgameSystem.MedalFor(1,par1*2.1f)==SpeedrunMedal.Bronze,"Phase 6: Speedrun par times evaluate None/Bronze/Silver/Gold/Astral medals");

   check(FracturedRift.DailySeed()==FracturedRift.DailySeed()&&FracturedRift.WeeklySeed()==FracturedRift.WeeklySeed(),"Phase 6: Daily and Weekly Rift seeds are deterministic");
   g.StartFracturedRift(RiftMode.Daily,12345);
   yield return null;
   check(g.Rift!=null&&g.Rift.Active&&g.Rift.Floor==1&&g.Player!=null&&g.Enemies.Count>=2,"Phase 6: Fractured Rift spawns Floor 1 arena, Aster, and wave enemies");
   foreach(var rf in g.Enemies.ToArray())if(rf&&rf.Health>0)rf.Hit(9999f,0,true,Vector3.forward,true);
   yield return null;
   check(g.Rift.AwaitingBoonDraft&&g.Rift.BankedShards>0,"Phase 6: Clearing Rift Floor 1 banks Shards and opens Boon Draft");
   check(g.Rift.OfferedBoons[0]!=g.Rift.OfferedBoons[1]&&g.Rift.OfferedBoons[1]!=g.Rift.OfferedBoons[2],"Phase 6: Boon Draft offers 3 distinct Rift Boons");
   g.Rift.PickBoon(0);
   yield return null;
   check(g.Rift.Floor==2&&!g.Rift.AwaitingBoonDraft&&g.Enemies.Count>=2,"Phase 6: Picking a boon advances cleanly to Floor 2");
   foreach(var rf in g.Enemies.ToArray())if(rf&&rf.Health>0)rf.Hit(9999f,1,true,Vector3.forward,true);
   yield return null;
   g.Rift.PickBoon(1);
   yield return null;
   check(g.Rift.Floor==3&&g.Rift.IsBossFloor&&g.Enemies.Exists(x=>x&&x.Boss),"Phase 6: Rift Floor 3 spawns a Guardian encounter");
   foreach(var rf in g.Enemies.ToArray())if(rf&&rf.Health>0)rf.Hit(9999f,2,true,Vector3.forward,true);
   yield return null;
   check(g.Save.unlockedRiftTrails.Contains((int)RiftTrailId.AstralComet),"Phase 6: Clearing Rift Floor 3 unlocks Astral Comet weapon trail");
   int shardsBeforeCashOut=g.Save.realmShards;
   g.Rift.CashOutAndExit(g,GameScreen.Menu);
   yield return null;
   check(g.Save.realmShards>shardsBeforeCashOut&&g.Rift==null&&FracturedRift.ActiveInstance==null,"Phase 6: CashOutAndExit deposits Rift rewards and cleans up cleanly");

   var testVows=PantheonVow.NoRevives|PantheonVow.FastBosses|PantheonVow.ElementalChaos;
   check(EndgameSystem.VowRewardMultiplier(testVows)>2.4f,"Phase 6: Pantheon Vow reward multiplier compounds cleanly");
   g.StartPantheon(testVows,0);
   yield return null;
   check(g.Pantheon!=null&&g.Pantheon.Active&&!EndgameSystem.RevivesAllowed(g.Save)&&g.Pantheon.CurrentBoss!=null&&g.Pantheon.CurrentBoss.Boss&&g.Pantheon.CurrentBoss.Kind==8,"Phase 6: Pantheon spawns Guardian arena with Vow flags enforced");
   g.Pantheon.CurrentBoss.Hit(9999f,2,true,Vector3.forward,true);
   yield return null;
   check(g.Pantheon.Completed&&g.Pantheon.Score>1000&&g.Pantheon.RewardShards>0,"Phase 6: Defeating Pantheon Rematch awards Vow-multiplied score & shards");
   g.Pantheon.ExitPantheon(g,GameScreen.Menu);
   yield return null;
   check(g.Pantheon==null&&PantheonBossRush.ActiveInstance==null,"Phase 6: ExitPantheon cleans up Pantheon instance and resets Vows");

   // Phase 7: Core Architecture (AtomicSaveStore, RealmEventBus, IslandSpatialMap, AssetDeliveryManifest, PlatformServices, Async Load)
   string testSaveDir=System.IO.Path.Combine(Application.temporaryCachePath,"Phase7SaveCheck_"+System.Guid.NewGuid().ToString("N"));
   AtomicSaveStore.CustomRootDirectory=testSaveDir;
   try{
    string p1="{\"unlocked\":2,\"coins\":75}";
    string p2="{\"unlocked\":9,\"coins\":410}";
    check(AtomicSaveStore.Save(0,p1)&&AtomicSaveStore.Save(0,p2),"Phase 7: AtomicSaveStore writes primary and promotes backup");
    check(AtomicSaveStore.TryLoad(0,out string loadedP2,out bool rec0)&&!rec0&&loadedP2==p2,"Phase 7: AtomicSaveStore verifies SHA-256 envelope on load");
    System.IO.File.WriteAllText(AtomicSaveStore.PrimaryPath(0),"{\"version\":1,\"slot\":0,\"sha256\":\"tampered\",\"payload\":\"{}\"}");
    check(AtomicSaveStore.TryLoad(0,out string recP1,out bool rec1)&&rec1&&recP1==p1,"Phase 7: AtomicSaveStore rejects tampered primary and recovers verified backup");
    AtomicSaveStore.Save(1,"{\"slot\":1}");AtomicSaveStore.Save(2,"{\"slot\":2}");
    check(AtomicSaveStore.GetSlotSummary(1).Exists&&AtomicSaveStore.GetSlotSummary(2).Exists,"Phase 7: Multi-slot save storage isolates slots 0..2");
   }finally{
    AtomicSaveStore.CustomRootDirectory=null;
    if(System.IO.Directory.Exists(testSaveDir))try{System.IO.Directory.Delete(testSaveDir,true);}catch{}
   }

   int evtCount=0;
   System.Action<ConsentUpdatedEvent> evtHandler=e=>evtCount++;
   RealmEventBus.Subscribe(evtHandler);
   var prevConsent=PlatformServices.Consent.State;
   PlatformServices.Consent.SetConsent(ConsentState.NonPersonalized);
   check(evtCount==1&&PlatformServices.Consent.State==ConsentState.NonPersonalized,"Phase 7: UMP Consent state updates & publishes RealmEventBus event");
   RealmEventBus.Unsubscribe(evtHandler);
   PlatformServices.Consent.SetConsent(prevConsent);

   check(AssetDeliveryManifest.PackForChapter(1)=="base_core"&&AssetDeliveryManifest.PackForChapter(25)=="pack_realm_6_astral","Phase 7: PAD AssetDeliveryManifest routes chapters to realm packs");
   check(System.IO.File.Exists("Assets/Resources/Animations/Aster/walk.anim"),"Phase 7: Protected Aster V1 baked clips remain intact");

   bool asyncLoadedFired=false;
   System.Action<ChapterLoadedEvent> asyncHandler=e=>{if(e.Chapter==1)asyncLoadedFired=true;};
   RealmEventBus.Subscribe(asyncHandler);
   yield return g.LoadLevelAsync(1);
   RealmEventBus.Unsubscribe(asyncHandler);
   check(asyncLoadedFired&&!g.IsLoadingChapter&&Mathf.Approximately(g.LoadingProgress,1f)&&g.World!=null&&g.Player!=null,"Phase 7: LoadLevelAsync mounts chapter cleanly without blocking");
   check(IslandSpatialMap.CacheHits>0,"Phase 7: IslandSpatialMap records O(1) cache hits during ChapterLayout ("+IslandSpatialMap.CacheHits+" hits / "+IslandSpatialMap.CacheMisses+" misses)");
   check(g.Screen==GameScreen.Playing&&!g.ShouldDrawMenuBackdrop(),"Phase 7: Playing screen never draws opaque fullscreen backdrop over 3D camera");
   var prevScreenForBackdrop=g.Screen;g.Screen=GameScreen.Menu;
   check(g.ShouldDrawMenuBackdrop(),"Phase 7: Menu screen retains fullscreen letterbox backdrop");
   g.Screen=prevScreenForBackdrop;

   EndgameSystem.AllowDifficultyInTests=false;
   g.ExitEndgameModes();
   g.Save.sound=savedSound;g.Save.music=savedMusic;g.Save.graphicsTier=savedTier;
   JsonUtility.FromJsonOverwrite(original,g.Save);g.Save.puzzleSolved=savedMask;g.Save.coins=savedCoins;
   g.Save.NormalizeUiAndInput();
   g.Save.NormalizeEndgame();
   TouchRouter.ResetLayout();
   g.ApplyTouchCustomization();
   g.ApplyDisplaySettings();
   RealmGraphics.Apply(g.Save.graphicsTier);
   g.LoadLevel(1);yield return new WaitForSeconds(.3f);
  }
 }
}
#endif
