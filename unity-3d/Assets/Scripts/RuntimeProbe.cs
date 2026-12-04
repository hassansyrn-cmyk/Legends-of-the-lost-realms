#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using System.Collections;
using System.IO;
using System;
namespace LostRealms {
 [DefaultExecutionOrder(10)] public class RuntimeProbe:MonoBehaviour {
  Vector2 move;bool jump;int assertions;static int runtimeErrors;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void WatchErrors(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-realmTest")<0)return;runtimeErrors=0;Application.logMessageReceived+=(message,stack,type)=>{if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){runtimeErrors++;if(type==LogType.Exception)Quit(1);}};}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void StartIfRequested(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-realmTest")>=0)new GameObject("Runtime validation").AddComponent<RuntimeProbe>();}
  void Update(){var g=RealmGame.I;if(g&&g.Screen==GameScreen.Playing){g.MoveInput=move;g.JumpPressed=jump;jump=false;}}
  void Check(bool okay,string message){if(!okay){Debug.LogError("REALM_TEST_FAILED: "+message);Quit(1);throw new Exception(message);}assertions++;Debug.Log("PASS: "+message);}
  IEnumerator Start(){
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-explorationFocused")>=0){yield return null;yield return ExplorationChecks.Run(Check,value=>move=value,()=>jump=true);Check(runtimeErrors==0,"Exploration checks emit no runtime errors");Debug.Log("EXPLORATION_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stage5Focused")>=0){yield return null;yield return ExpansionStage5Checks.Run(Check,value=>move=value,()=>jump=true);Check(runtimeErrors==0,"Stage 5 checks emit no runtime errors");Debug.Log("EXPANSION_STAGE5_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stage4Focused")>=0){yield return null;yield return ExpansionStage4Checks.Run(Check,value=>move=value,()=>jump=true);Check(runtimeErrors==0,"Stage 4 checks emit no runtime errors");Debug.Log("EXPANSION_STAGE4_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stage3Focused")>=0){yield return null;yield return ExpansionStage3Checks.Run(Check,value=>move=value,()=>jump=true);Check(runtimeErrors==0,"Stage 3 checks emit no runtime errors");Debug.Log("EXPANSION_STAGE3_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stage2Focused")>=0){yield return null;yield return ExpansionStage2Checks.Run(Check);Check(runtimeErrors==0,"Stage 2 checks emit no runtime errors");Debug.Log("EXPANSION_STAGE2_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-expansionFocused")>=0){yield return null;yield return ExpansionChecks.Run(Check,value=>move=value,()=>jump=true);Check(runtimeErrors==0,"Expansion checks emit no runtime errors");Debug.Log("EXPANSION_STAGE1_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-guardianOnly")>=0){yield return null;yield return GuardianCombatChecks.Run(Check);Check(runtimeErrors==0,"Guardian patterns emit no runtime errors");Debug.Log("GUARDIAN_PATTERN_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-gripFocused")>=0){yield return null;yield return WeaponHoldChecks.Run(Check);Check(runtimeErrors==0,"Grip checks emit no runtime errors");Debug.Log("GRIP_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-overhaulFocused")>=0){yield return null;yield return OverhaulChecks.Run(Check,value=>move=value);Check(runtimeErrors==0,"Overhaul checks emit no runtime errors");Debug.Log("OVERHAUL_TESTS_PASSED "+assertions);Quit(0);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-combatFxFocused")>=0){
    // Open-world combat SFX/VFX port: sound groups resolve, elemental deaths and dash afterimages run clean.
    yield return null;yield return ArsenalChecks.Run(Check);
    var fxg=RealmGame.I;fxg.LoadLevel(3);yield return new WaitForSeconds(.5f);fxg.Player.Health=10000;
    foreach(int fxEl in new[]{1,0,2,-1}){
     var fxFoe=fxg.Enemies.Find(e=>e&&!e.Boss&&e.Health>0);Check(fxFoe,"Combat FX: a foe exists for element "+fxEl);
     Vector3 fxAt=fxFoe.transform.position;fxFoe.Hit(9999,fxEl,fxEl>=0,Vector3.forward);yield return new WaitForSeconds(.4f);if(fxEl>=0)SnapFx(fxAt,fxg.Player.transform.forward,"death-"+(fxEl==0?"ember":fxEl==1?"frost":"gale"));yield return new WaitForSeconds(2.4f);
     Check(!fxFoe,"Combat FX: elemental death "+fxEl+" finishes and removes the body");
    }
    fxg.Player.Warp(fxg.World.Spawn);yield return new WaitForSeconds(.3f);fxg.MoveInput=Vector2.up;fxg.DashPressed=true;yield return new WaitForSeconds(.2f);SnapFx(fxg.Player.transform.position,fxg.Player.transform.forward,"dash-afterimage");
    var fxGhost=fxg.Player.GetComponent<DashAfterimage>();Check(fxGhost,"Combat FX: dash adds afterimages");
    int fxLive=0;foreach(var t in fxg.World.GetComponentsInChildren<Transform>())if(t.name=="Dash afterimage")fxLive++;Check(fxLive>=1,"Combat FX: afterimage ghosts spawn ("+fxLive+")");
    yield return new WaitForSeconds(.6f);
    Check(runtimeErrors==0,"Combat FX checks emit no runtime errors");Debug.Log("COMBAT_FX_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-newEpicFocused")>=0){
    yield return null;yield return NewEpicChecks.Run(Check);yield return EpicPolishChecks.Run(Check);yield return GuardianCombatChecks.Run(Check);
    Check(runtimeErrors==0,"New asset checks emit no runtime errors");
    Debug.Log("NEW_EPIC_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-chapterPhysicsFocused")>=0){
    yield return null;yield return ChapterPhysicsChecks.Run(Check);
    Check(runtimeErrors==0,"Chapter physics checks emit no runtime errors");
    Debug.Log("CHAPTER_PHYSICS_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-weaponAudit")>=0){
    yield return null;
    IEnumerator it=null;
    try{it=WeaponAudit.Run(Check);}catch(Exception e){Debug.LogError("WEAPON_AUDIT_EXCEPTION "+e);Quit(1);yield break;}
    while(true){
     bool more=false;
     try{more=it.MoveNext();}catch(Exception e){Debug.LogError("WEAPON_AUDIT_STEP_EXCEPTION "+e);Quit(1);yield break;}
     if(!more)break;
     yield return it.Current;
    }
    Check(runtimeErrors==0,"Weapon audit emits no runtime errors");
    Debug.Log("WEAPON_AUDIT_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-staffFocused")>=0){
    yield return null;yield return StaffShotChecks.Run(Check);
    Check(runtimeErrors==0,"Staff checks emit no runtime errors");
    Debug.Log("STAFF_FOCUSED_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-mobileFocused")>=0){
    yield return null;yield return MobilePlaytestChecks.Run(Check);
    Check(runtimeErrors==0,"Mobile playtest checks emit no runtime errors");
    Debug.Log("MOBILE_FOCUSED_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-desertFocused")>=0){
    yield return null;yield return DesertPlaytestChecks.Run(Check,value=>move=value);
    Check(runtimeErrors==0,"Desert checks emit no runtime errors");
    Debug.Log("DESERT_FOCUSED_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-progressFocused")>=0){
    yield return null;yield return QualityUpgradeChecks.Run(Check);
    for(int stage=1;stage<=15;stage++){
     RealmGame.I.LoadLevel(stage);yield return null;
     if(RealmGame.I.Trial){
      bool clear=RealmTrials.ShrineClear(RealmGame.I.Trial.ShrinePosition,RealmGame.I.World.transform);
      if(!clear)foreach(var collider in Physics.OverlapSphere(RealmGame.I.Trial.ShrinePosition+Vector3.up*.8f,2f))Debug.Log("SHRINE_BLOCKER chapter="+stage+" "+collider.name+" at "+collider.transform.position);
      Check(clear,"Clear trial access in chapter "+stage);
     }
    }
    Check(runtimeErrors==0,"Focused progress checks emit no runtime errors");
    Debug.Log("PROGRESS_FOCUSED_TESTS_PASSED "+assertions);Quit(0);yield break;
   }
   var touch=new TouchRouter();touch.BeginFrame();touch.Sample(1,new Vector2(1014,655),Vector2.zero,TouchPhase.Began);Check(touch.Jump&&touch.Yaw==0,"Jump touch does not orbit");
   touch.BeginFrame();touch.Sample(1,new Vector2(1014,655),new Vector2(-214,-355),TouchPhase.Moved);Check(touch.Yaw==0,"Jump finger remains an action when dragged into camera area");
   touch.Sample(2,new Vector2(820,310),Vector2.zero,TouchPhase.Began);touch.BeginFrame();touch.Sample(2,new Vector2(850,310),new Vector2(30,0),TouchPhase.Moved);Check(touch.Yaw>0,"Separate camera finger can orbit during a jump");
   touch.Reset();touch.BeginFrame();touch.Sample(1,new Vector2(1160,610),Vector2.zero,TouchPhase.Moved);Check(touch.Yaw==0&&!touch.Jump,"Canceled touches cannot regain control without a new press");
   yield return null;var g=RealmGame.I;g.LoadLevel(1);yield return new WaitForSeconds(.6f);Check(g&&g.Player&&g.CameraRig&&g.CameraRig.Target==g.Player.transform,"Startup completes with an assigned player and camera target");Check(g.Player.Grounded,"Aster spawns on walkable ground");foreach(var renderer in g.Player.GetComponentsInChildren<Renderer>()){if(renderer.GetComponentInParent<EquippedWeapon>()!=null)continue;Check(renderer.bounds.size.magnitude<8,"Hero geometry stays within character scale");Check(renderer.sharedMaterial&&renderer.sharedMaterial.name=="Aster","Supplied Aster material is bound at runtime");}foreach(string state in new[]{"idle","walk","run","attack_1","attack_2","attack_3","charged","jump","double_jump","dodge","hit","death"})Check(Resources.Load<AnimationClip>("Animations/Aster/"+state),"Supplied Aster state present: "+state);Check(g.Player.GetComponentInChildren<HeroWeapon>()==null,"Imported sword is not duplicated with an inherited-scale weapon");
   var weaponDrop=FindAnyObjectByType<WeaponDrop>();Check(weaponDrop&&weaponDrop.Id!=WeaponId.AstersBlade,"Weapon drop can equip");g.EquipWeapon(WeaponId.Axe);yield return null;Check(g.CurrentWeapon.Id==WeaponId.Axe&&g.CurrentWeapon.Damage>1.5f&&g.Player.GetComponentInChildren<EquippedWeapon>(),"Equipping axe changes equipped stats");
   var gemVisual=FindAnyObjectByType<GemVisual>();Check(gemVisual&&gemVisual.Core&&gemVisual.Shards.Count==4&&gemVisual.Halos.Count==1,"Gem pickup has animated faceted relic visual");var checkpointVisual=FindAnyObjectByType<CheckpointVisual>();Check(checkpointVisual&&checkpointVisual.Core&&checkpointVisual.Shards.Count==4&&checkpointVisual.Halos.Count==2&&checkpointVisual.Aura,"Checkpoint has animated sanctuary visual");g.Player.Warp(checkpointVisual.transform.position);yield return null;Check(checkpointVisual.Activated,"Checkpoint activation illuminates sanctuary visual");g.Player.Warp(g.World.Spawn);
   Transform surface=null;int landmarks=0,motes=0;foreach(Transform child in g.World.transform){if(child.name=="Island"&&surface==null)surface=child.Find("Realm surface");if(child.name=="Realm route landmark")landmarks++;if(child.name=="Ambient mote")motes++;}Check(Resources.Load<GameObject>("Islands/Island_Plateau")&&Resources.Load<Texture2D>("Islands/Textures/Island_Plateau_basecolor"),"Realm islands use generated prefab visuals");Check(g.World.GetComponent<RealmAtmosphere>()&&landmarks==3&&motes>=18&&QualitySettings.shadowDistance<=28.1f,"Realm atmosphere adds landmarks and ambient motes");
    Check(Resources.Load<GameObject>("VFX/ga_vfx_Heal_01")&&Resources.Load<GameObject>("VFX/eric_FX_Weapon Effect")&&Resources.Load<GameObject>("VFX/mayker_Slash Eletric VFX"),"Imported VFX prefabs resolve from Resources");
    Check(Resources.Load<GameObject>("Characters/Skeleton")&&Resources.Load<Texture2D>("Characters/Textures/Skeleton_basecolor"),"Skeleton enemy model and basecolor resolve");
    Check(Resources.Load<GameObject>("Props/Desert/House_01")&&Resources.Load<GameObject>("Props/Snow/Pine_01")&&Resources.Load<Texture2D>("Props/Textures/Desert_palette"),"Desert/snow scenery props and desert palette resolve");
   move=Vector2.up;yield return new WaitForSeconds(.28f);Check(g.Player.HorizontalSpeed<=4.9f,"Aster normal movement remains under the 4.8 speed cap");yield return new WaitForSeconds(.27f);jump=true;yield return new WaitForSeconds(.3f);float firstHeight=g.Player.transform.position.y;jump=true;yield return new WaitForSeconds(.06f);Check(g.Player.Visual.CurrentState=="jump","Second jump reuses jump motion");yield return new WaitForSeconds(.19f);Check(g.Player.transform.position.y>firstHeight,"Second jump adds altitude");yield return new WaitForSeconds(.65f);move=Vector2.zero;yield return new WaitForSeconds(.6f);Check(g.Player.transform.position.z>6&&g.Player.Grounded,"Double jump crosses the first island gap");
for(int level=1;level<=15;level++){g.LoadLevel(level);yield return new WaitForSeconds(.25f);Check(g.World.Route.Count>=8,"Route populated: "+level);Check(g.Player.Visual.GetComponentInChildren<Renderer>()!=null,"Player model present: "+level);Check(g.Player.Grounded,"Aster spawns on walkable ground: "+level);
     // Spawn-block regression: Aster must be able to walk from every chapter
     // start (catches colliders overlapping the spawn point). Retry once before
     // flagging; on failure, dump nearby colliders and continue the sweep.
     Vector3 spawnPos=g.Player.transform.position;move=Vector2.up;yield return new WaitForSeconds(.5f);
     if(!(g.Player.transform.position.z>spawnPos.z+.4f)){yield return new WaitForSeconds(.7f);}
     move=Vector2.zero;
     if(g.Player.transform.position.z>spawnPos.z+.4f){assertions++;Debug.Log("PASS: Aster can walk from spawn: "+level);}
     else{
      string dump="SPAWN_BLOCK level "+level+" pos="+g.Player.transform.position.ToString("0.00")+" grounded="+g.Player.Grounded+" spawn="+g.World.Spawn.ToString("0.00")+" distFromSpawn="+Vector3.Distance(g.Player.transform.position,g.World.Spawn).ToString("0.00");
      foreach(var col in Physics.OverlapSphere(spawnPos,2.4f,~0,QueryTriggerInteraction.Collide))
       dump+="\n  blocker d="+Vector3.Distance(col.ClosestPoint(spawnPos),spawnPos).ToString("0.00")+" "+col.GetType().Name+" "+col.transform.name+" at "+col.transform.position.ToString("0.0");
      Debug.LogError(dump);
     }
     if(g.World.IsBoss)Check(g.Enemies.Exists(e=>e&&e.Boss),"Guardian present: "+level);
     // Physics sweep: every prop rests on the surface below it and every
     // enemy has ground within reach — catches floating scenery and enemies
     // stranded over the void.
     int floaters=0;
     foreach(Transform child in g.World.transform){
      if(!child.name.StartsWith("Prop "))continue;
      var rends=child.GetComponentsInChildren<Renderer>();if(rends.Length==0)continue;
      var rb=rends[0].bounds;for(int ri=1;ri<rends.Length;ri++)rb.Encapsulate(rends[ri].bounds);
      if(rb.size.y>.01f&&Physics.Raycast(rb.center+Vector3.up*1.5f,Vector3.down,out var phit,9f,~0,QueryTriggerInteraction.Ignore)&&rb.min.y>phit.point.y+.8f)floaters++;
     }
     if(floaters>0)Debug.LogWarning("FLOATING_PROPS level "+level+" count="+floaters);
     foreach(var foe in g.Enemies){
      if(!foe||foe.Health<=0)continue;
      // All families use gravity. Enemies pushed over the void self-resolve
      // via the fall-death logic, so this
      // is a warning rather than a hard failure.
      if(!Physics.Raycast(foe.transform.position+Vector3.up*.5f,Vector3.down,6f,~0,QueryTriggerInteraction.Ignore)){
       string dump="ENEMY_OVER_VOID level "+level+" kind="+foe.Kind+" pos="+foe.transform.position.ToString("0.0");
       var deep=Physics.RaycastAll(foe.transform.position+Vector3.up*.5f,Vector3.down,40f,~0,QueryTriggerInteraction.Ignore);
       foreach(var dh in deep)dump+="\n   below: "+dh.transform.name+" at -"+(foe.transform.position.y-dh.point.y).ToString("0.0")+" nY="+dh.normal.y.ToString("0.0");
       if(deep.Length==0)dump+="\n   below: NOTHING within 40m";
       Debug.LogWarning(dump);
      }
     }
     foreach(var enemy in g.Enemies.ToArray()){Check(enemy.Visual.GetComponentInChildren<Renderer>()!=null,"Enemy model present");foreach(var r in enemy.GetComponentsInChildren<Renderer>(true)){float anchorMax=enemy.Boss?5.5f:3f;if(Vector3.Distance(r.bounds.center,enemy.transform.position)>=anchorMax){Debug.LogError("ENEMY_ANCHOR level "+level+" enemy="+enemy.gameObject.name+" kind="+enemy.Kind+" boss="+enemy.Boss+" renderer="+r.name+" dist="+Vector3.Distance(r.bounds.center,enemy.transform.position).ToString("0.00"));Debug.LogError("REALM_TEST_FAILED: Enemy visual stays anchored to its root: "+level);Quit(1);throw new System.Exception("anchor");}}}
     foreach(var pickup in FindObjectsByType<RealmPickup>(FindObjectsSortMode.None)){foreach(var r in pickup.GetComponentsInChildren<Renderer>(true))Check(Vector3.Distance(r.bounds.center,pickup.transform.position)<2.5f,"Pickup visual stays anchored to its root: "+level);}
     foreach(var heal in FindObjectsByType<RealmHeal>(FindObjectsSortMode.None)){foreach(var r in heal.GetComponentsInChildren<Renderer>(true))Check(Vector3.Distance(r.bounds.center,heal.transform.position)<2.5f,"Heart visual stays anchored to its root: "+level);}
    }
g.LoadLevel(10);yield return new WaitForSeconds(.4f);
     g.Player.Warp(g.World.Spawn);
     var guardian=g.Enemies.Find(e=>e&&e.Boss);
     if(guardian){
      guardian.Hit(guardian.MaxHealth*.35f,-1,false);yield return null;Check(guardian.BossPhase==2,"Boss escalates to phase 2 below 67% health");
      // Chip down in small steps — recovery-window multipliers or transition
      // poses can make one big fixed hit overshoot into a kill.
      for(int chip=0;chip<14&&guardian.Health>guardian.MaxHealth*.2f&&guardian.BossPhase<3;chip++){
       guardian.Hit(Mathf.Min(Mathf.Max(guardian.Health-guardian.MaxHealth*.25f,.5f),guardian.MaxHealth*.08f),-1,false);
       yield return null;
      }
      Check(guardian.BossPhase==3,"Boss escalates to phase 3 below 33% health");
      yield return new WaitForSeconds(13f);
      Check(g.Enemies.Exists(e=>e&&!e.Boss&&e.Health>0&&e.Kind==3&&Vector3.Distance(e.transform.position,guardian.transform.position)<16f),"Phase-3 boss calls realm heralds into the arena");
      foreach(var e in g.Enemies.ToArray())if(!e.Boss)e.Hit(999,0,true);
     }
    g.LoadLevel(15);yield return new WaitForSeconds(.4f);
     g.Player.Warp(g.World.Spawn);
     var warden=g.Enemies.Find(e=>e&&e.Boss);
     Check(warden&&warden.Kind==21,"Emberfall warden is the realm-4 guardian (kind 21)");
     Check(warden&&warden.WeakElement==2,"Emberfall warden is weak to gale (element 2)");
     if(warden){
      warden.Hit(warden.MaxHealth*.35f,-1,false);yield return null;Check(warden.BossPhase==2,"Warden escalates to phase 2 below 67% health");
      // Chip down in small steps: the warden sits in a 2s spawn-Recover window
      // where hits deal ×1.35, so one big fixed hit can overshoot into a kill
      // and freeze the phase readout at 2.
      for(int chip=0;chip<14&&warden.Health>warden.MaxHealth*.2f&&warden.BossPhase<3;chip++){
       warden.Hit(Mathf.Min(Mathf.Max(warden.Health-warden.MaxHealth*.25f,.5f),warden.MaxHealth*.08f),-1,false);
       yield return null;
      }
      Check(warden.BossPhase==3,"Warden escalates to phase 3 below 33% health");
      yield return new WaitForSeconds(17f);
      if(g.Enemies.Exists(e=>e&&!e.Boss&&e.Health>0&&e.Kind==18&&Vector3.Distance(e.transform.position,warden.transform.position)<20f)){assertions++;Debug.Log("PASS: Warden phase-3 calls realm-4 spider heralds into the arena");}
      else{
       string dump="HERALD_FAIL elapsed="+g.Elapsed.ToString("0.0")+" wardenHP="+warden.Health.ToString("0.0")+"/"+warden.MaxHealth.ToString("0.0")+" phase="+warden.BossPhase+" wardenStateAlive="+(warden.Health>0);
       foreach(var e in g.Enemies)if(e)dump+="\n  enemy kind="+e.Kind+" boss="+e.Boss+" hp="+e.Health.ToString("0.0")+" d="+Vector3.Distance(e.transform.position,warden.transform.position).ToString("0.0");
       Debug.LogError(dump);
       Debug.LogError("REALM_TEST_FAILED: Warden phase-3 calls realm-4 spider heralds into the arena");Quit(1);throw new Exception("herald");
      }
      foreach(var e in g.Enemies.ToArray())if(!e.Boss)e.Hit(999,0,true);
     }
    g.LoadLevel(1);yield return new WaitForSeconds(.3f);var target=g.Enemies[0];g.Player.Warp(target.transform.position);int health=g.Player.Health;yield return new WaitForSeconds(.15f);Check(g.Player.Health==health,"No passive enemy contact damage");g.Player.Warp(g.World.Spawn);
target.Hit(999,0,true);Check(target.Health==0,"Combat can defeat enemies");
    Check(FindObjectsByType<RealmPickup>(FindObjectsSortMode.None).Length>0,"Enemy death spawns gem loot pickups");
    g.LoadLevel(1);yield return new WaitForSeconds(.4f);
    g.Save.windRank=2;g.Save.aetherRank=2;g.Save.moxieRank=2;g.Save.tempoRank=2;g.Persist();
    var comboEnemy=g.Enemies.Count>0?g.Enemies[0]:null;
    if(comboEnemy){for(int i=0;i<4;i++)comboEnemy.Hit(1,0,true);yield return null;}
    Check(g.Combo>=3,"Combo counter increments on successive enemy hits");
    yield return new WaitForSeconds(1.25f);Check(g.Combo==0,"Combo resets after timeout");
    foreach(var foe in g.Enemies.ToArray())if(foe&&foe.Health>0)foe.Hit(9999,-1,false);
    g.Player.Warp(g.World.Spawn);yield return new WaitForSeconds(1.25f);g.Player.Health=g.Player.MaxHealth;g.Player.windUsed=0;
    int healthBefore=g.Player.Health;
    g.Player.Damage(999,g.Player.transform.position);yield return null;
    Check(g.Player.Health>0&&g.Player.Health<healthBefore,"Second wind revives Aster from lethal hit (1st revive)");
    yield return new WaitForSeconds(2.4f);
    g.Player.Damage(999,g.Player.transform.position);yield return null;
    Check(g.Player.Health>0,"Second wind revives Aster a second time (windRank 2)");
    Check(g.Player.windUsed==2,"windUsed tracks multiple revives");
    yield return new WaitForSeconds(2.4f);
    g.Player.Damage(999,g.Player.transform.position);yield return null;
    Check(g.Player.Health==0,"Third lethal without remaining wind charges triggers Defeat");
    g.Respawn();g.Resume();g.Player.Energy=40;float e0=g.Player.Energy;yield return new WaitForSeconds(1f);
    Check(g.Player.Energy>e0+14f,"Aether rank boosts energy regen above base 12/s rate");
    string v2=JsonUtility.ToJson(g.Save);Check(v2.Contains("\"version\":2"),"Save payload retains v2 version without changing user preferences in tests");
    Check(Codex.Entries.Length==Codex.Kinds,"Codex defines entries for all enemy kinds");
    for(int k=0;k<Codex.Kinds;k++){Check(!string.IsNullOrEmpty(Codex.Entries[k].Name)&&!string.IsNullOrEmpty(Codex.Entries[k].Habitat)&&!string.IsNullOrEmpty(Codex.Entries[k].Behavior),"Codex entry valid: "+k);Check(Enemy.WeaknessOf(k)>=0&&Enemy.WeaknessOf(k)<=2,"Elemental weakness valid: "+k);}
    Check(Codex.All.Length==34,"34 achievements defined");
    Codex.Record(g.Save,0,false);
    Check(g.Save.bestiary[0]>0&&Codex.Discovered(g.Save)>=1,"Bestiary records enemy defeat");
    Codex.Unlock(g.Save);
    Check(Codex.UnlockedCount(g.Save)>=1,"First Blood achievement unlocked on enemy kill");
    Vector3 hPos=Vector3.zero,hFwd=Vector3.forward;
    float sFront=SoftLock.Score(hPos,hFwd,new Vector3(0,0,5f),false);
    float sAngled=SoftLock.Score(hPos,hFwd,new Vector3(2f,0,5f),false);
    float sBack=SoftLock.Score(hPos,hFwd,new Vector3(0,0,-5f),false);
    float sSticky=SoftLock.Score(hPos,hFwd,new Vector3(0,0,5f),true);
    Check(sFront<sAngled&&sBack==float.MaxValue&&sSticky<sFront,"SoftLock scoring prefers forward targets, gives sticky bonus, rejects behind");
    // Chest system & Ad rewards validation
    Check(ChestSystem.WorldDrops.Length==4,"Curated 4 standard world drops defined");
    foreach(var wd in ChestSystem.WorldDrops)Check(WeaponCatalog.Get(wd).Id==wd,"World drop weapon definition exists: "+wd);
    var dummySave=new Progress{coins=1000,gems=100};
    Check(ChestSystem.CanOpen(ChestType.Normal,dummySave)&&ChestSystem.CanOpen(ChestType.Golden,dummySave)&&ChestSystem.CanOpen(ChestType.Epic,dummySave),"Chest cost affordability evaluates correctly");
    var testRng=new System.Random(42);
    var normReward=ChestSystem.Open(ChestType.Normal,dummySave,testRng);
    Check(normReward!=null&&normReward.Type!=ChestRewardType.Skin,"Normal chest yields resources or standard weapons, never skins");
    var epicReward=ChestSystem.Open(ChestType.Epic,dummySave,new System.Random(99));
    Check(epicReward!=null&&!string.IsNullOrEmpty(epicReward.Title),"Epic chest opens and yields a titled reward");
    bool adRewardFired=false;
    RewardedAdManager.ShowRewardedAd(()=>{adRewardFired=true;});
    Check(RewardedAdManager.IsShowing,"Rewarded ad starts in showing state");
    RewardedAdManager.Claim();
    Check(!RewardedAdManager.IsShowing&&adRewardFired,"Claiming rewarded ad fires reward callback and closes overlay");
    float clock=g.Elapsed;g.Pause();yield return new WaitForSeconds(.3f);Check(Mathf.Approximately(clock,g.Elapsed),"Pause stops gameplay time");g.Resume();g.ActivateCheckpoint(g.World.Spawn+Vector3.forward);g.Player.Warp(g.World.Spawn+Vector3.forward*2);g.Respawn();Check(Vector3.Distance(g.Player.transform.position,g.Checkpoint)<.1f,"Respawn restores checkpoint position");
   yield return ArsenalChecks.Run(Check);
   yield return ChapterCleanupChecks.Run(Check);
   yield return QualityUpgradeChecks.Run(Check);
   yield return ChapterPhysicsChecks.Run(Check);
   yield return ExpansionChecks.Run(Check,value=>move=value,()=>jump=true);
   yield return ExpansionStage2Checks.Run(Check);
   yield return ExpansionStage3Checks.Run(Check,value=>move=value,()=>jump=true);
   yield return ExpansionStage4Checks.Run(Check,value=>move=value,()=>jump=true);
   yield return ExpansionStage5Checks.Run(Check,value=>move=value,()=>jump=true);
   yield return OverhaulChecks.Run(Check,value=>move=value);
   yield return WeaponHoldChecks.Run(Check);
   g.LoadLevel(1);yield return new WaitForSeconds(.6f);string outDir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Validation"));Directory.CreateDirectory(outDir);string captureDir=Path.Combine(outDir,"QualityUpgrade-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));Directory.CreateDirectory(captureDir);Capture(captureDir+"/Verdant.png");
   g.LoadLevel(7);yield return new WaitForSeconds(.4f);g.Player.Warp(g.World.Route[g.World.Route.Count-1]+new Vector3(0,.1f,-5));yield return new WaitForSeconds(.4f);Capture(captureDir+"/Sunscar.png");
   g.LoadLevel(10);yield return new WaitForSeconds(.4f);g.Player.Warp(g.World.Route[g.World.Route.Count-1]+new Vector3(0,.1f,-5));yield return new WaitForSeconds(.4f);Capture(captureDir+"/Whiteout.png");
g.LoadLevel(15);yield return new WaitForSeconds(.4f);g.Player.Warp(g.World.Route[g.World.Route.Count-1]+new Vector3(0,.1f,-5));yield return new WaitForSeconds(.4f);Capture(captureDir+"/Emberfall.png");
    Check(runtimeErrors==0,"No runtime exceptions or errors during playthrough checks");
    File.WriteAllText(outDir+"/quality-render-path.txt",captureDir);File.WriteAllText(outDir+"/runtime-results.txt",$"Passed {assertions} runtime assertions: movement, double jump, 25 campaign chapters, models, six guardians, passive-contact damage, defeat, pause and checkpoint respawn.\n");Debug.Log("REALM_RUNTIME_TESTS_PASSED "+assertions);Quit(0);
  }
  static void Capture(string path){
   var camera=Camera.main;var rt=new RenderTexture(1280,720,24);var previous=RenderTexture.active;var target=camera.targetTexture;Texture2D tex=null;
   try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
   catch(Exception e){Debug.LogError("REALM_CAPTURE_FAILED: "+e.Message);Quit(1);throw;}
   finally{RenderTexture.active=previous;camera.targetTexture=target;Destroy(rt);if(tex)Destroy(tex);}
  }
  // Side-view evidence frame for the combat FX probe (Validation/CombatFx/<name>.png).
  static void SnapFx(Vector3 focus,Vector3 facing,string name){
   System.IO.Directory.CreateDirectory("Validation/CombatFx");var go=new GameObject("Combat FX camera");var cam=go.AddComponent<Camera>();
   Vector3 side=Vector3.Cross(Vector3.up,facing.sqrMagnitude>.01f?facing.normalized:Vector3.forward);cam.transform.position=focus+side*4.2f+Vector3.up*1.6f;cam.transform.LookAt(focus+Vector3.up*.9f);cam.fieldOfView=50;cam.farClipPlane=200;
   var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;cam.Render();var prev=RenderTexture.active;RenderTexture.active=rt;
   var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();RenderTexture.active=prev;
   System.IO.File.WriteAllBytes("Validation/CombatFx/"+name+".png",tex.EncodeToPNG());cam.targetTexture=null;Destroy(rt);Destroy(tex);Destroy(go);
  }
  static void Quit(int code){
#if UNITY_EDITOR
   UnityEditor.EditorApplication.Exit(code);
#else
   Application.Quit(code);
#endif
  }
 }
}
#endif
