using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class EncounterPilotsProbe {
  const string Session="LostRealms.EncounterPilotsProbe";
  const string Log="Logs/phase3-encounter-pilots.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly int[] Chapters={12,13,18,23};
  static readonly MethodInfo CueMethod=typeof(RealmGame).GetMethod("TryPilotCue",Private);
  static readonly MethodInfo RampartMethod=typeof(RealmGame).GetMethod("TryBrimstoneRampart",Private);
  static readonly MethodInfo GorgeMethod=typeof(RealmGame).GetMethod("TryGorgeCameraFocus",Private);
  static readonly MethodInfo OracleBounds=typeof(RealmGame).GetMethod("TryPilotOracleBounds",Private);
  static readonly FieldInfo Map=typeof(RealmGame).GetField("fieldMap",Private);
  static int chapter,step;
  static double deadline,next;
  static bool oldArabic;
  static TeleportGateController portal;
  static ExplosiveBarrel first,second;
  static StormWindWindow wind;
  static AstralRoute moonRoute;
  static Enemy oracle;
  static ProfilerRecorder hudTiming;
  static EditorWindow gameView;

  static EncounterPilotsProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Probes/Phase 3 Encounter Pilots")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Log,"Phase 3 encounter pilots / Unity Play Mode\n");
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   SessionState.SetBool(Session,true);
   chapter=step=0;
   deadline=next=0;
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   var game=RealmGame.I;
   if(!EditorApplication.isPlaying||!game)return;
   double now=EditorApplication.timeSinceStartup;
   if(deadline==0)deadline=now+120;
   if(now>deadline){Finish("FAIL timed out in chapter "+Chapters[chapter]+", step "+step);return;}
   if(gameView)gameView.Repaint();
   if(now<next)return;
   try{
    if(step==0){
     if(chapter==0){
      oldArabic=GameLanguage.IsArabic;
      GameLanguage.SetArabic(false,false);
      typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
      game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
      Campaign.Normalize(game.Save);
      gameView=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w=>w.GetType().Name=="GameView");
     }
     game.LoadLevel(Chapters[chapter]);
     typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
     portal=game.World.GetComponentInChildren<TeleportGateController>();
     Require(portal&&!game.GateOpen(),"Chapter "+game.Level+" opens with a sealed authored portal");
     foreach(var foe in game.Enemies)if(foe)foe.enabled=false;
     hudTiming=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"Lost Realms.Encounter Pilot HUD",384);
     Advance(.6);
     return;
    }
    if(step>=90){VerifyExit(game);return;}
    switch(game.Level){
     case 12: VerifyBrimstone(game);break;
     case 13: VerifyGorge(game);break;
     case 18: VerifyStorm(game);break;
     case 23: VerifyMoonshard(game);break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message);}
  }

  static void VerifyBrimstone(RealmGame game){
   switch(step){
    case 1:
     ClearEnemies(game);
     RestoreNode(game,game.Adventure.Nodes[0]);
     Place(game,portal.transform.position+Vector3.back*4.4f);
     Map.SetValue(game,true);
     var nearest=Rampart(game);
     Require(nearest&&nearest.Order==2,"The sealed gate points back to the nearest unfinished rampart");
     Require(game.GateSealedText().Contains("marked rampart"),"The sealed gate tells players where to look");
     game.ActivateCheckpoint(game.World.Route[9]);
     Advance(.5);break;
    case 2:
     Capture("phase3-brimstone-map.png");
     Advance(.22);break;
    case 3:
     game.Respawn();
     Require(game.Adventure.Nodes[0].Completed&&Rampart(game),"Checkpoint retry preserves ramparts and keeps an unfinished objective");
     foreach(var node in game.Adventure.Nodes.Where(node=>!node.Completed))RestoreNode(game,node);
     Require(!Rampart(game)&&game.GateOpen(),"Restoring the remaining ramparts clears the tracking marker");
     step=90;break;
   }
  }

  static void VerifyGorge(RealmGame game){
   switch(step){
    case 1:
     var barrels=ExplosiveBarrel.All.Where(b=>b&&b.transform.IsChildOf(game.World.transform)).ToArray();
     first=barrels.FirstOrDefault(b=>barrels.Any(other=>other!=b&&Vector3.Distance(other.transform.position,b.transform.position)<2f));
     Require(first,"The gorge has an authored barrel chain");
     second=barrels.Where(b=>b!=first).OrderBy(b=>(b.transform.position-first.transform.position).sqrMagnitude).First();
     Place(game,DeckApproach(first.transform.parent,first.transform.position,first.transform.parent.position,3));
     Face(game,first.transform.position);
     Advance(.65);break;
    case 2:
     Require(game.Player.Grounded,"The gorge camera is sampled from solid deck on the barrel approach");
     var args=new object[]{Vector3.zero};
     Require((bool)GorgeMethod.Invoke(game,args)&&Cue(game).Contains("chain"),"The barrel lane supplies both camera framing and the ranged chain hint");
     var viewport=Camera.main.WorldToViewportPoint((Vector3)args[0]);
     Require(viewport.z>0&&viewport.x>0&&viewport.x<1&&viewport.y>0&&viewport.y<1,"The camera includes the barrel from the approach");
     Capture("phase3-cindervein-barrel-lane.png");
     Advance(.22);break;
    case 3:
     first.Detonate();
     Advance(.55);break;
    case 4:
     Require(!ExplosiveBarrel.All.Contains(second),"The explosion reaches the next authored barrel using the existing chain delay");
     ClearEnemies(game);
     RestoreNode(game,game.Adventure.Nodes[0]);
     game.ActivateCheckpoint(game.World.Route[3]);
     game.Respawn();
     Require(game.Adventure.Nodes[0].Completed&&!ExplosiveBarrel.All.Contains(second),
      "Checkpoint retry keeps the restored ritual and expended barrel");
     foreach(var node in game.Adventure.Nodes.Where(node=>!node.Completed))RestoreNode(game,node);
     step=90;break;
   }
  }

  static void VerifyStorm(RealmGame game){
   switch(step){
    case 1:
     wind=game.World.GetComponentsInChildren<StormWindWindow>().First();
     var crossing=game.World.Exploration.Crossings.First(c=>c.Stops.Contains(wind.transform));
     var approach=crossing.Stops[crossing.Stops.IndexOf(wind.transform)-1];
     var toward=(wind.transform.position-approach.position).normalized;
     Place(game,wind.transform.position-toward*8f);
     Face(game,wind.transform.position);
     wind.PhaseOffset=2.65f-game.Elapsed;
     Advance(.38);break;
    case 2:
     Require(wind.Warning&&Cue(game).Contains("next calm"),"The rising wind warning is readable before entering the hazard");
     Capture("phase3-galeweaver-warning.png");
     Advance(.2);break;
    case 3:
     wind.PhaseOffset=6.6f-game.Elapsed;
     Advance(.32);break;
    case 4:
     Require(!wind.Gusting&&!wind.Warning&&Cue(game).Contains("wind is calm"),"The same crossing cue switches to the next calm window");
     Capture("phase3-galeweaver-calm.png");
     Advance(.22);break;
    case 5:
     var circuit=game.Storm.Circuits.First(c=>c.Guarded);
     Place(game,circuit.PadPosition(0,0));
     Advance(.32);break;
    case 6:
     Require(Cue(game).Contains("conductor guard"),"An occupied relay court points to a remaining guard");
     ClearEnemies(game);
     CollectKeys(game);
     Advance();break;
    case 7:
     foreach(var relayCourt in game.Storm.Circuits){
      if(relayCourt.Completed)continue;
      for(int relay=0;relay<relayCourt.Relays.Count;relay++)relayCourt.Turn(relay,relayCourt.CorrectFor(relay));
     }
     if(!game.GateOpen())return;
     game.ActivateCheckpoint(game.World.Exploration.Sites[1].transform.position);
     game.Respawn();
     Require(game.Storm.Completed==game.Storm.Circuits.Count&&game.World.Exploration.Keys==3,
      "Checkpoint retry preserves every powered circuit and key");
     step=90;break;
   }
  }

  static void VerifyMoonshard(RealmGame game){
   switch(step){
    case 1:
     moonRoute=game.Astral.Mechanisms[0];
     oracle=game.Enemies.First(e=>e&&e.Kind==30&&(e.transform.position-moonRoute.Courts[0].position).sqrMagnitude<36f);
     Place(game,DeckApproach(moonRoute.Courts[0],oracle.transform.position,moonRoute.transform.position,3.7f));
     Face(game,oracle.transform.position);
     oracle.enabled=true;
     Advance(.45);break;
    case 2:
     Require((Enemy)typeof(RealmGame).GetField("pilotOracle",Private).GetValue(game)==oracle,
      "The nearby Star Oracle receives healer priority in a mixed enemy court");
     Require(game.Player.Grounded&&(bool)OracleBounds.Invoke(game,new object[]{oracle,default(Rect)}),
      "The healer label is on screen from the grounded court approach");
     Capture("phase3-moonshard-healer.png");
     Advance(.24);break;
    case 3:
     ClearEnemies(game);
     int other=1-moonRoute.Side;
     Place(game,moonRoute.PadPosition(other));
     Advance(.31);break;
    case 4:
     if(!moonRoute.Shifting)return;
     Require(Cue(game).Contains("shifting to"),"The actual switch-pad dwell names the destination during bridge travel");
     Capture("phase3-moonshard-switch.png");
     Advance();break;
    case 5:
     if(moonRoute.Shifting)return;
     Require(Cue(game).Contains("aligned"),"The switch changes to aligned-court advice only after settling");
     CollectKeys(game);
     Advance();break;
    case 6:
     foreach(var route in game.Astral.Mechanisms){
      if(route.Attuned[0]&&route.Attuned[1])continue;
      if(route.Shifting)return;
      if(!route.Attuned[route.Side])route.Attune(route.Side);
      else route.RequestShift(1-route.Side);
     }
     if(!game.GateOpen())return;
     game.ActivateCheckpoint(game.World.Exploration.Sites[1].transform.position);
     game.Respawn();
     Require(game.Astral.Connected==game.Astral.Mechanisms.Count*2&&game.World.Exploration.Keys==3,
      "Checkpoint retry preserves both alignments at every observatory and all keys");
     step=90;break;
   }
  }

  static void VerifyExit(RealmGame game){
   if(step==90){
    if(portal.State!=GateState.Active)return;
    Map.SetValue(game,false);
    Place(game,portal.transform.position+Vector3.up*.55f);
    step=91;return;
   }
   if(game.Screen!=GameScreen.Complete)return;
   Require(game.Save.stars[game.Level-1]>0,"Chapter "+game.Level+" records a full clear through the live portal");
   if(hudTiming.Valid){
    var times=hudTiming.ToArray().Select(s=>s.Value).Where(v=>v>0).OrderBy(v=>v).ToArray();
    if(times.Length>=20)Write($"HUD {game.Level}: n={times.Length}, median={times[times.Length/2]/1000d:F1} us, p95={times[Mathf.CeilToInt(times.Length*.95f)-1]/1000d:F1} us");
    hudTiming.Dispose();
   }
   chapter++;
   if(chapter==Chapters.Length){Finish("PASS all Phase 3 encounter pilots");return;}
   step=0;next=EditorApplication.timeSinceStartup+.22;
  }

  static ExpansionNode Rampart(RealmGame game){
   object[] args={null};
   return (bool)RampartMethod.Invoke(game,args)?(ExpansionNode)args[0]:null;
  }

  static string Cue(RealmGame game){
   object[] args={null,null,null,0f};
   return (bool)CueMethod.Invoke(game,args)?(string)args[1]:string.Empty;
  }

  static void RestoreNode(RealmGame game,ExpansionNode node){
   game.Adventure.Complete(node);
   if(node.Completed)return;
   foreach(var foe in node.Guards)if(foe){foe.enabled=false;foe.Health=0;}
   game.Adventure.Complete(node);
  }
  static void CollectKeys(RealmGame game){
   var world=game.World.Exploration;
   foreach(var find in world.Finds)if(find&&find.Key)world.Collect(find);
  }
  static void ClearEnemies(RealmGame game){
   foreach(var foe in game.Enemies)if(foe){foe.enabled=false;foe.Health=0;}
  }
  static void Place(RealmGame game,Vector3 point)=>game.Player.Warp(point+Vector3.up*.05f);
  static Vector3 DeckApproach(Transform island,Vector3 landmark,Vector3 toward,float distance){
   Vector3 heading=Vector3.ProjectOnPlane(toward-landmark,Vector3.up).normalized;
   foreach(float angle in new[]{0f,30f,-30f,60f,-60f,90f,-90f,180f})
    for(float reach=distance;reach>=2;reach-=.35f){
     Vector3 point=landmark+Quaternion.AngleAxis(angle,Vector3.up)*heading*reach;
     if(!ChapterLayout.Supported(island,null,new Bounds(point,new Vector3(.65f,.1f,.65f)),out float height))continue;
     point.y=height;
     if(!Physics.CheckSphere(point+Vector3.up*.76f,.45f,~0,QueryTriggerInteraction.Ignore))return point;
    }
   throw new InvalidOperationException("No grounded approach found on "+island.name);
  }
  static void Face(RealmGame game,Vector3 point){
   Vector3 direction=point-game.Player.transform.position;
   game.CameraRig.Yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
  }
  static void Advance(double delay=0){step++;next=EditorApplication.timeSinceStartup+delay;}
  static void Capture(string file)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/"+file));
  static void Require(bool condition,string result){
   if(!condition)throw new InvalidOperationException(result);
   Write("PASS "+result);
  }
  static void Write(string message)=>File.AppendAllText(Log,message+Environment.NewLine);
  static void Finish(string text){
   Write(text);
   if(hudTiming.Valid)hudTiming.Dispose();
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Session,false);
   EditorApplication.update-=Tick;
   EditorApplication.ExitPlaymode();
  }
 }
}
