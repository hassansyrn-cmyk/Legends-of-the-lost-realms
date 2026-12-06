using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class PhaseFiveCampaignProbe {
  const string Session="LostRealms.PhaseFiveCampaignProbe";
  const string ModeKey="LostRealms.PhaseFiveMode";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  enum Mode { Campaign, Beacons, Finale }
  static Mode ActiveMode=>(Mode)SessionState.GetInt(ModeKey,0);
  static string Log=>ActiveMode switch{
   Mode.Beacons=>"Logs/phase5-beacon-review.txt",
   Mode.Finale=>"Logs/phase5-finale-profile.txt",
   _=>"Logs/phase5-campaign.txt"
  };
  static bool started;
  static bool previousArabic;
  static double startedAt;
  static int levels, guardians, recoveries;

  static PhaseFiveCampaignProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=StartPlay;
  }

  [MenuItem("Lost Realms/Probes/Phase 5 Campaign")]
  static void Run()=>Begin(Mode.Campaign);

  [MenuItem("Lost Realms/Probes/Phase 5 Beacon Review")]
  static void RunReview()=>Begin(Mode.Beacons);

  [MenuItem("Lost Realms/Probes/Phase 5 Finale Profile")]
  static void RunProfile()=>Begin(Mode.Finale);

  static void Begin(Mode mode){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   SessionState.SetInt(ModeKey,(int)mode);
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Log,$"Phase 5 {mode} / Windows Editor / disposable progress\n");
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   SessionState.SetBool(Session,true);
   started=false;
   EditorApplication.update-=StartPlay;
   EditorApplication.update+=StartPlay;
   EditorApplication.EnterPlaymode();
  }

  static void StartPlay(){
   var game=RealmGame.I;
   if(started||!EditorApplication.isPlaying||!game)return;
   started=true;
   levels=guardians=recoveries=0;
   startedAt=EditorApplication.timeSinceStartup;
   previousArabic=GameLanguage.IsArabic;
   GameLanguage.SetArabic(false,false);
   typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
   game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
   game.Save.weapons.Add((int)WeaponId.SwordShort);
   Campaign.Normalize(game.Save);
   EditorApplication.update-=StartPlay;
   EditorApplication.playModeStateChanged+=WatchPlayMode;
   game.StartCoroutine(Execute(ActiveMode switch{
    Mode.Beacons=>ReviewBeacons(game),Mode.Finale=>ProfileFinale(game),_=>CampaignSweep(game)
   }));
  }

  // Advance nested routines here so an assertion always produces a result in the report.
  static IEnumerator Execute(IEnumerator work){
   var stack=new System.Collections.Generic.Stack<IEnumerator>();
   stack.Push(work);
   while(stack.Count>0){
    var routine=stack.Peek();
    object next=null;
    bool more;
    try{more=routine.MoveNext();if(more)next=routine.Current;}
    catch(Exception error){Write("FAIL "+error.GetBaseException().Message);break;}
    if(!more)stack.Pop();
    else if(next is IEnumerator child)stack.Push(child);
    else yield return next;
   }
   EditorApplication.ExitPlaymode();
  }

  static void WatchPlayMode(PlayModeStateChange state){
   if(state!=PlayModeStateChange.ExitingPlayMode)return;
   EditorApplication.playModeStateChanged-=WatchPlayMode;
   SessionState.SetBool(Session,false);
   GameLanguage.SetArabic(previousArabic,false);
  }

  static IEnumerator ReviewBeacons(RealmGame game){
   for(int chapter=16;chapter<=20;chapter++){
    LoadChapter(game,chapter);
    yield return new WaitForSeconds(.45f);
    CheckBeaconPlacement(game);
    if(chapter==18)yield return CheckBeacon(game);
   }
   Write("PASS Phase 5 beacon review");
  }

  static IEnumerator ProfileFinale(RealmGame game){
   foreach(var tier in new[]{RealmGraphics.Tier.High,RealmGraphics.Tier.Balanced}){
    game.Save.graphicsTier=(int)tier;
    LoadChapter(game,25);
    RealmGraphics.Apply((int)tier);
    yield return new WaitForSeconds(.5f);
    yield return SampleEncounter(game,25);
   }
   Write("PASS Phase 5 finale profiling");
  }

  static IEnumerator CampaignSweep(RealmGame game){
   CheckLegacyAndInput();
   for(int chapter=1;chapter<=Campaign.Chapters;chapter++){
    LoadChapter(game,chapter);
    yield return new WaitForSeconds(.42f);
    var portal=game.World.GetComponentInChildren<TeleportGateController>();
    Require(game.Level==chapter&&game.Player.Grounded&&portal&&!game.GateOpen(),$"Chapter {chapter} starts grounded with a sealed portal");
    CheckObjective(game,chapter);
    if(game.Storm)CheckBeaconPlacement(game);
    if(chapter==1)yield return CheckMotion(game);
    if(chapter==18)yield return CheckBeacon(game);
    if(chapter==12||chapter==25)yield return SampleEncounter(game,chapter);
    DisableGuards(game);
    var checkpoint=game.World.Spawn;
    game.ActivateCheckpoint(checkpoint);
    game.Player.Warp(checkpoint+Vector3.up*2f);
    game.Respawn();
    Require(Vector3.Distance(checkpoint,game.Player.transform.position)<.1f&&game.Player.Health==game.Player.MaxHealth,$"Chapter {chapter} retry restores the checkpoint and health");
    recoveries++;
    if(game.Adventure)CompleteLinearObjectives(game);
    if(game.World.Exploration)yield return CompleteExploration(game);
    if(game.World.IsBoss)yield return FightGuardian(game);
    Require(game.GateOpen(),$"Chapter {chapter} requirements unlock the portal");
    yield return WaitUntil(()=>portal.State==GateState.Active,4,$"Chapter {chapter} portal did not activate");
    Place(game,portal.transform.position+Vector3.up*.55f);
    yield return WaitUntil(()=>game.Screen==GameScreen.Complete,4,$"Chapter {chapter} portal did not finish the chapter");
    Require(game.Save.stars[chapter-1]>0,$"Chapter {chapter} records stars through the live portal");
    levels++;
   }
   Require(levels==25&&guardians==6&&recoveries==25,"25 live portal clears, six guardians, and 25 checkpoint recoveries");
   game.ShowEnding();
   Require((bool)typeof(RealmGame).GetField("showEnding",Private).GetValue(game),"The campaign ending opens after the finale");
   LoadChapter(game,25);
   yield return new WaitForSeconds(.45f);
   Write("Repeat of the finale workload after the full campaign sweep");
   yield return SampleEncounter(game,25);
   Write($"PASS Phase 5 campaign sweep in {EditorApplication.timeSinceStartup-startedAt:F1}s");
  }

  static void LoadChapter(RealmGame game,int chapter){
   game.LoadLevel(chapter);
   typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
  }

  static void CheckLegacyAndInput(){
   const string json="{\"version\":2,\"unlocked\":20,\"coins\":901,\"gems\":31,\"stars\":[3],\"best\":[95],\"weapons\":[1],\"relics\":[7]}";
   var old=JsonUtility.FromJson<Progress>(json);
   Campaign.Normalize(old);
   old.NormalizeBuild();
   InputBindings.EnsureDefaults(old);
   Require(old.stars.Length==25&&old.best.Length==25&&old.stars[0]==3&&old.best[0]==95&&old.coins==901&&old.gems==31&&old.weapons.Contains(1)&&old.relics.Contains(7),"Older progress retains scores, inventory, and currency");
   InputBindings.Rebind(old,GameAction.FieldMap,KeyCode.U);
   var reloaded=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(old));
   Require(InputBindings.Prompt(GameAction.FieldMap,reloaded,InputDeviceKind.Keyboard).Contains("U")&&InputBindings.Prompt(GameAction.FieldMap,reloaded,InputDeviceKind.Xbox)=="[VIEW]","Rebound keyboard input survives a save round trip and Xbox keeps its map prompt");
   var touch=new TouchRouter();
   var jump=TouchRouter.ActionRect(3).center;
   touch.BeginFrame();touch.Sample(1,jump,Vector2.zero,TouchPhase.Began);
   touch.Sample(1,jump+Vector2.left*200,Vector2.left*200,TouchPhase.Moved);
   Require(touch.Jump&&touch.Yaw==0,"A touch that starts on Jump does not orbit the camera");
  }

  static void CheckObjective(RealmGame game,int chapter){
   if(chapter==1||chapter==12)return;
   var target=(Transform)typeof(RealmGame).GetField("campaignTarget",Private).GetValue(game);
   Require(target,$"Chapter {chapter} starts with a tracked objective");
   if(chapter==8||chapter==9||chapter==14)Require(target.GetComponent<ExpansionNode>().Order==0,$"Chapter {chapter} marks the first ordered element objective");
   if(chapter==16)Require(target.GetComponent<StormCircuit>(),"Stormveil points to a conductor court from the opening island");
   if(chapter==21)Require(target.GetComponent<AstralRoute>(),"Astral Reach points to an observatory from the opening island");
  }

  static IEnumerator CheckMotion(RealmGame game){
   Require(game.Player.Visual.MotionV2Active,"Aster uses the current motion set");
   var origin=game.Player.transform.position;
   var doubleJump=Resources.Load<AnimationClip>("Animations/Aster/double_jump");
   Require(doubleJump,"Baked double jump animation is present");
   foreach(var clip in Resources.LoadAll<AnimationClip>("Animations/Aster")){
    foreach(var binding in AnimationUtility.GetCurveBindings(clip))if(binding.propertyName.StartsWith("RootT.",StringComparison.Ordinal))
     Require(AnimationUtility.GetEditorCurve(clip,binding).keys.All(key=>Mathf.Abs(key.value)<.0001f),$"{clip.name} keeps its flattened {binding.propertyName}",false);
   }
   game.JumpPressed=true;
   yield return new WaitForSeconds(.17f);
   Require(game.Player.transform.position.y>origin.y+.3f,"Aster leaves the deck using the normal jump input path");
   yield return WaitUntil(()=>game.Player.VerticalVelocity<1.8f,1.2f,"First jump did not reach its apex");
   game.JumpPressed=true;
   yield return new WaitForSeconds(.12f);
   Require(game.Player.Visual.CurrentState=="jump"&&game.Player.VerticalVelocity>2f,"The double jump adds upward motion and replays Aster's jump animation");
   Place(game,origin);
  }

  static IEnumerator CheckBeacon(RealmGame game){
   var beacon=game.World.GetComponentInChildren<StormWindBeacon>();
   var wind=(StormWindWindow)typeof(StormWindBeacon).GetField("wind",Private).GetValue(beacon);
   var renderers=beacon.GetComponent<LODGroup>().GetLODs();
   int Triangles(LOD lod)=>lod.renderers.Take(1).Sum(r=>{
    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
    int count=0;for(int i=0;i<mesh.subMeshCount;i++)count+=(int)mesh.GetIndexCount(i)/3;return count;
   });
   int near=Triangles(renderers[0]),far=Triangles(renderers[1]);
   Require(near<400&&far<near&&beacon.GetComponentsInChildren<Collider>().Length==0&&beacon.GetComponentsInChildren<Light>().Length==0,$"Beacon has {near}/{far} body triangles, two LODs, no route obstruction, and no realtime light");
   var spot=beacon.transform.position-beacon.transform.forward*3.6f-beacon.transform.right*2.1f;
   var deck=beacon.transform.parent;
   var local=deck.InverseTransformPoint(spot);
   Require(RealmProps.TryDeckSurface(deck,local.x,local.z,null,out float y),"Beacon approach is on the actual takeoff deck");
   spot.y=deck.TransformPoint(new Vector3(local.x,y,local.z)).y+.08f;
   Place(game,spot);
   var look=Vector3.ProjectOnPlane(beacon.transform.position-spot,Vector3.up);
   game.CameraRig.Yaw=Quaternion.LookRotation(look).eulerAngles.y;
   game.CameraRig.Snap();
   int idx=0;
   foreach(float phase in new[]{.3f,2.7f,4.3f}){
    wind.PhaseOffset=phase-game.Elapsed;
    yield return new WaitForSeconds(.22f);
    int shown=(int)typeof(StormWindBeacon).GetProperty("Phase",Private).GetValue(beacon);
    Require(shown==idx&&game.Player.Grounded,$"Beacon reads wind phase {idx+1} from grounded takeoff");
    Vector3 signal=beacon.transform.position+Vector3.up*1.9f;
    var point=Camera.main.WorldToViewportPoint(signal);
    Require(point.z>0&&point.x>.05f&&point.x<.95f&&point.y>.05f&&point.y<.95f,"Gameplay camera includes the beacon signal",false);
    if(Physics.Linecast(Camera.main.transform.position,signal,out var obstruction,~0,QueryTriggerInteraction.Ignore))
     Require(!obstruction.collider.transform.IsChildOf(deck),"Gameplay camera has a clear view of the beacon signal. Hit: "+obstruction.collider.name,false);
    object[] cue={null,null,null,0f};
    var hasCue=(bool)typeof(RealmGame).GetMethod("TryPilotCue",Private).Invoke(game,cue);
    Require(hasCue&&(string)cue[0]==new[]{"Calm crossing","Wind rising","Gust crossing"}[idx],"The HUD and beacon agree from the takeoff deck",false);
    ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/phase5-beacon-"+(idx+1)+".png"));
    idx++;
    yield return new WaitForSeconds(.1f);
   }
   GameLanguage.SetArabic(true,false);
   typeof(RealmGame).GetField("fieldMap",Private).SetValue(game,true);
   yield return new WaitForSeconds(.2f);
   ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/phase5-storm-map-ar.png"));
   yield return new WaitForSeconds(.15f);
   typeof(RealmGame).GetField("fieldMap",Private).SetValue(game,false);
   game.Pause();
   float pausedTime=game.Elapsed;
   yield return new WaitForSecondsRealtime(.2f);
   Require(game.Elapsed==pausedTime,"The tracked field map can be viewed with the journey paused");
   ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/phase5-storm-pause-map-ar.png"));
   yield return new WaitForSecondsRealtime(.15f);
   game.Resume();
   GameLanguage.SetArabic(false,false);
  }

  static void CheckBeaconPlacement(RealmGame game){
   var winds=game.World.GetComponentsInChildren<StormWindWindow>();
   var beacons=game.World.GetComponentsInChildren<StormWindBeacon>();
   if(beacons.Length!=winds.Length){
    var linked=typeof(StormWindWindow).GetField("ApproachSignal",Private);
    var omitted=game.World.Exploration.Crossings.Where(crossing=>{
     var wind=crossing.Stops[1].GetComponent<StormWindWindow>();
     return wind&&!(Transform)linked.GetValue(wind);
    }).Select(crossing=>crossing.Stops[0].GetComponent<ExplorationSite>().Title);
    throw new InvalidOperationException($"Chapter {game.Level} has {beacons.Length}/{winds.Length} takeoff beacons. Missing at {string.Join(", ",omitted)}");
   }
   Require(beacons.Length>0,$"Chapter {game.Level} has one clear takeoff beacon per wind crossing ({beacons.Length}/{winds.Length})");
   foreach(var beacon in beacons)
    Require(!Physics.CheckBox(beacon.transform.position+Vector3.up*1.5f,new Vector3(.55f,1.18f,.55f),beacon.transform.rotation,~0,QueryTriggerInteraction.Ignore),
     $"Chapter {game.Level} beacon overlaps a solid object at {beacon.transform.position}",false);
  }

  static IEnumerator SampleEncounter(RealmGame game,int chapter){
   var spot=chapter==12?new Vector3(2.50f,2.36f,64.90f):new Vector3(-83.66f,1.36f,37.86f);
   game.CameraRig.Yaw=chapter==12?330.02f:313.65f;
   Place(game,spot);
   game.Player.enabled=false;
   int vsync=QualitySettings.vSyncCount,cap=Application.targetFrameRate;
   QualitySettings.vSyncCount=0;
   Application.targetFrameRate=-1;
   for(int i=0;i<60;i++)yield return null;
   using var cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",241);
   using var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count",241);
   using var hud=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"Lost Realms.Encounter Pilot HUD",241);
   var frames=new double[240];
   var gpu=new System.Collections.Generic.List<double>(frames.Length);
   var timing=new FrameTiming[1];
   var markers=ActiveMode==Mode.Finale?FinaleMarkers():Array.Empty<(string Name,ProfilerRecorder Recorder)>();
   var observations=new double[markers.Length,frames.Length];
   for(int i=0;i<frames.Length;i++){
    FrameTimingManager.CaptureFrameTimings();
    yield return null;
    frames[i]=Time.unscaledDeltaTime*1000;
    if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].gpuFrameTime>0)gpu.Add(timing[0].gpuFrameTime);
    for(int m=0;m<markers.Length;m++)observations[m,i]=markers[m].Recorder.LastValue/1e6;
   }
   var cpuMs=cpu.ToArray().Where(sample=>sample.Value>0).Select(sample=>sample.Value/1e6).ToArray();
   var drawBatches=batches.ToArray().Where(sample=>sample.Value>0).Select(sample=>(double)sample.Value).ToArray();
   var hudMs=hud.ToArray().Where(sample=>sample.Value>0).Select(sample=>sample.Value/1e6).ToArray();
   int playingParticles=UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Count(particles=>particles.isPlaying);
   Write($"Chapter {chapter} Editor {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType}, {RealmGraphics.Label}, frame ms {Times((double[])frames.Clone())}, main thread ms {Times(cpuMs)}, GPU ms {Times(gpu.ToArray())}, guidance HUD ms {Times(hudMs)}, batches {Times(drawBatches)}, playing particle systems at sample end {playingParticles}");
   if(markers.Length>0){
    var slowest=Enumerable.Range(0,frames.Length).OrderByDescending(i=>frames[i]).Take(12).ToArray();
    var measured=markers.Select((entry,index)=>(entry.Name,Slow:slowest.Average(i=>observations[index,i]),
     All:Enumerable.Range(0,frames.Length).Average(i=>observations[index,i])));
    foreach(var marker in measured.Where(marker=>marker.Slow>.15).OrderByDescending(marker=>marker.Slow).Take(18))
     Write($"  {marker.Name}: {marker.Slow:F2} ms on slowest 5%, {marker.All:F2} ms across sample");
    foreach(var marker in markers)marker.Recorder.Dispose();
   }
   QualitySettings.vSyncCount=vsync;
   Application.targetFrameRate=cap;
   game.Player.enabled=true;
  }

  static (string Name,ProfilerRecorder Recorder)[] FinaleMarkers(){
   var handles=new System.Collections.Generic.List<ProfilerRecorderHandle>();
   ProfilerRecorderHandle.GetAvailable(handles);
   return handles.Select(ProfilerRecorderHandle.GetDescription).Where(desc=>desc.UnitType==ProfilerMarkerDataUnit.TimeNanoseconds&&
    (desc.Name=="PlayerLoop"||desc.Name=="EditorLoop"||desc.Name.Contains("Gfx.Wait")||desc.Name.Contains("Rendering.Wait")||
     desc.Name.Contains("BehaviourUpdate")||desc.Name.StartsWith("Physics.")||desc.Name.StartsWith("GC.")||
     desc.Name.StartsWith("Camera.Render")||desc.Name.Contains("GraphicJobs")||desc.Name=="WaitForJobGroupID"))
    .Select(desc=>(desc.Name,ProfilerRecorder.StartNew(desc.Category,desc.Name,1))).ToArray();
  }

  static string Times(double[] samples){
   if(samples.Length==0)return "unavailable";
   Array.Sort(samples);
   return $"{samples[samples.Length/2]:F2} median, {samples[Mathf.CeilToInt(samples.Length*.95f)-1]:F2} p95 (n={samples.Length})";
  }

  static void DisableGuards(RealmGame game){
   foreach(var foe in game.Enemies)if(foe&&!foe.Boss){foe.Health=0;foe.gameObject.SetActive(false);}
  }

  static void CompleteLinearObjectives(RealmGame game){
   foreach(var node in game.Adventure.Nodes){
    if(node.Element>=0)game.Player.Power=node.Element;
    game.Adventure.Complete(node);
    if(!node.Completed){DisableGuards(game);game.Adventure.Complete(node);}
    Require(node.Completed,$"Chapter {game.Level} objective {node.Order+1} resolves",false);
   }
  }

  static IEnumerator CompleteExploration(RealmGame game){
   var world=game.World.Exploration;
   foreach(var find in world.Finds){
    if(!find.Key)continue;
    Place(game,find.transform.position+Vector3.back*1.1f+Vector3.up*.05f);
    yield return WaitUntil(()=>find.Claimed,2,$"Chapter {game.Level} key '{find.Title}' did not collect");
   }
   Require(world.Keys==3,$"Chapter {game.Level} physically collects all three keys");
   if(game.Storm)foreach(var court in game.Storm.Circuits){
    for(int round=0;round<court.Rounds;round++){
     for(int i=0;i<court.Relays.Count;i++)court.Turn(i,court.CorrectFor(i));
     int currentRound=round;
     yield return WaitUntil(()=>court.Completed||court.Round>currentRound,2,$"Chapter {game.Level} conductor {court.Index+1} did not settle");
    }
   }
   if(game.Astral)foreach(var route in game.Astral.Mechanisms){
    for(int side=0;side<2;side++){
     int selected=side;
     Place(game,route.PadPosition(side));
     yield return WaitUntil(()=>route.Side==selected&&!route.Shifting,2.5f,$"Chapter {game.Level} bridge {route.Index+1} did not align");
     Place(game,route.Focuses[side].position+Vector3.back*1.4f+Vector3.up*.05f);
     yield return WaitUntil(()=>route.Attuned[selected],2,$"Chapter {game.Level} focus {route.Index+1}/{side+1} did not connect");
    }
   }
  }

  static IEnumerator FightGuardian(RealmGame game){
   var boss=game.Enemies.Find(foe=>foe&&foe.Boss&&foe.Health>0);
   Require(boss&&boss.BossPhase==1,$"Chapter {game.Level} guardian enters in phase one");
   Place(game,boss.transform.position+Vector3.back*5+Vector3.up*.08f);
   if(game.Level==4){
    Vector3 arena=game.World.Route[game.World.Route.Count-1];
    Place(game,arena+Vector3.up*.10f);
    var waiting=typeof(RealmGame).GetMethod("HeartwoodIsWaiting",Private);
    yield return WaitUntil(()=>!(bool)waiting.Invoke(game,new object[]{boss}),4,"Heartwood reveal did not hand off to live phase one");
   }
   yield return new WaitForSeconds(.4f);
   if(game.Storm){
    Place(game,game.Storm.ArenaRods[0].position+Vector3.back*1.3f);
    var ready=typeof(StormChapter).GetProperty("ConductorReady",Private);
    yield return WaitUntil(()=>!(bool)ready.GetValue(game.Storm),2.5f,"Regent's conductor did not ground lightning");
   }
   for(int phase=1;phase<=3;phase++){
    Require(boss.BossPhase==phase,$"Chapter {game.Level} guardian expected phase {phase}, got {boss.BossPhase} at {boss.Health:F1}/{boss.MaxHealth:F1} HP",false);
    Write($"Chapter {game.Level} guardian reaches phase {phase}");
    if(game.Astral){
     game.Player.Power=phase-1;
     Place(game,game.Astral.Seals[phase-1].position+Vector3.back*1.4f);
     yield return WaitUntil(()=>!boss.AstralWard,2.5f,$"Fracture Keeper's ward {phase} did not ground");
    }
    if(phase==3)break;
    for(int hit=0;hit<30&&boss&&boss.Health>0&&boss.BossPhase==phase;hit++){
     boss.Hit(boss.MaxHealth*.032f,-1,false,Vector3.zero,true);
     yield return null;
    }
    yield return new WaitForSeconds(.12f);
   }
   boss.Hit(boss.MaxHealth*5,-1,false,Vector3.zero,true);
   yield return WaitUntil(()=>!boss||boss.Health<=0,2,$"Chapter {game.Level} guardian did not fall");
   guardians++;
  }

  static void Place(RealmGame game,Vector3 position){
   game.Player.Warp(position);
   typeof(Hero).GetField("immuneUntil",Private).SetValue(game.Player,float.MaxValue);
  }

  static IEnumerator WaitUntil(Func<bool> condition,float timeout,string failure){
   float end=Time.realtimeSinceStartup+timeout;
   while(!condition()&&Time.realtimeSinceStartup<end)yield return null;
   Require(condition(),failure,false);
  }

  static void Require(bool passed,string message,bool report=true){
   if(!passed)throw new InvalidOperationException(message);
   if(report)Write(message);
  }

  static void Write(string line)=>File.AppendAllText(Log,line+Environment.NewLine);
 }
}
