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
 static class VerdantPhaseOneProbe {
  const string RunKey="LostRealms.VerdantPhaseOne.ShouldRun";
  const string Report="Logs/phase1-verdant-review.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static int step,frame;
  static double deadline,next;
  static bool oldArabic,hasRecorder,ownsPlayMode;
  static ProfilerRecorder recorder;
  static ExpansionNode shrine;
  static readonly object[] Destination=new object[1];
  static readonly MethodInfo Guidance=typeof(RealmGame).GetMethod("GetVerdantGuidance",Private);

  static VerdantPhaseOneProbe(){
   if(SessionState.GetBool(RunKey,false)){
    ownsPlayMode=true;
    EditorApplication.update+=Tick;
   }
  }

  [MenuItem("Lost Realms/Verify Verdant Crossing Phase 1")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / Chapter 1 / Unity Play Mode\n");
   SessionState.SetBool(RunKey,true);
   ownsPlayMode=true;
   step=frame=0;
   deadline=next=0;
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   if(!SessionState.GetBool(RunKey,false))return;
   if(!EditorApplication.isPlaying||!RealmGame.I)return;
   var game=RealmGame.I;
   if(deadline==0)deadline=EditorApplication.timeSinceStartup+50;
   if(EditorApplication.timeSinceStartup<next)return;
   if(EditorApplication.timeSinceStartup>deadline){Finish("FAIL timed out",1);return;}
   try{
    switch(step){
     case 0:
      oldArabic=GameLanguage.IsArabic;
      GameLanguage.SetArabic(false,false);
      typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
      game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
      Campaign.Normalize(game.Save);
      game.LoadLevel(1);
      typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
      Require(game.Screen==GameScreen.Playing&&game.Player&&game.Adventure,"Chapter 1 loads");
      shrine=game.Adventure.Nodes[0];
      foreach(var enemy in game.Enemies)if(enemy)enemy.enabled=false;
      Require(Check(game,"Crossing")==game.World.Route[1],"Spawn target is the first landing");
      Require(!game.NoticeActive,"No duplicate opening notice");
      game.Level=2;
      Check(game,"Inactive");
      game.Level=1;
      step=1;next=EditorApplication.timeSinceStartup+1;break;
     case 1:
      Capture("opening-en");
      recorder=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"Lost Realms.Verdant Guidance HUD",128);
      hasRecorder=true;frame=Time.frameCount;step=2;break;
     case 2:
      if(Time.frameCount-frame<128)return;
      var ns=recorder.ToArray().Where(sample=>sample.Value>0).Select(sample=>sample.Value).OrderBy(value=>value).ToArray();
      Write(ns.Length==0?"HUD marker unavailable in this run":$"HUD repaint marker: n={ns.Length} median={ns[ns.Length/2]/1000d:F2} us p95={ns[Mathf.CeilToInt(ns.Length*.95f)-1]/1000d:F2} us");
      Write($"Game View rendered at {Screen.width} x {Screen.height}");
      game.Player.Warp(game.World.Route[1]+Vector3.up*.12f);
      step=20;break;
     case 20:
      if(!game.Player.Grounded||CheckState(game)=="Crossing")return;
      Check(game,"Shrine");
      game.Player.Warp(shrine.transform.position+Vector3.up*.12f+Vector3.right*.75f);
      game.CameraRig.Snap();
      Check(game,"Guards");
      Require(!game.GateOpen(),"Guarded shrine keeps gate sealed");
      AddCombatCue(game);
      step=3;next=EditorApplication.timeSinceStartup+.25;break;
     case 3:
      Capture("guarded-en");
      step=4;next=EditorApplication.timeSinceStartup+.2;break;
     case 4:
      foreach(var guard in shrine.Guards)if(guard)guard.Health=0;
      Check(game,"Channel");
      GameLanguage.SetArabic(true,false);
      Require(GameLanguage.Translate("Stand still beside the shrine.")=="قف ساكنًا بجوار المزار.","Arabic shrine instruction");
      var localizedJump=GameLanguage.FormatKey("verdant.jump.hint","Press {0} twice to jump.","[A]");
      Require(localizedJump.Contains("[A]")&&GameLanguage.ContainsArabic(localizedJump),"Arabic jump hint preserves the controller prompt");
      step=5;break;
     case 5:
      if(!shrine.TryGetComponent<InteractionCountdown>(out var channel)||!channel.Visible)return;
      Require(game.Player.Grounded&&game.Player.HorizontalSpeed<.5f,"Shrine dwell uses normal grounded stillness");
      Capture("channel-ar");
      step=6;break;
     case 6:
      if(!shrine.Completed)return;
      Require(game.GateOpen(),"Live shrine dwell opens the gate");
      var gate=game.World.GetComponentInChildren<TeleportGateController>();
      Require(gate&&Check(game,"Gate")==gate.transform.position,"Gate cue targets the live portal");
      GameLanguage.SetArabic(false,false);
      step=7;next=EditorApplication.timeSinceStartup+.2;break;
     case 7:
      Capture("gate-en");
      step=8;next=EditorApplication.timeSinceStartup+.3;break;
     case 8:
      Finish("PASS Verdant Crossing",0);break;
    }
   }catch(Exception error){Finish("FAIL "+error.Message,1);}
  }

  static string CheckState(RealmGame game) => Guidance.Invoke(game,Destination).ToString();

  static Vector3 Check(RealmGame game,string expected){
   Require(Guidance.Invoke(game,Destination).ToString()==expected,"Guidance state "+expected);
   return (Vector3)Destination[0];
  }
  static void Require(bool passed,string description){
   if(!passed)throw new InvalidOperationException(description);
   Write("PASS "+description);
  }
  static void Capture(string name)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/verdant-"+name+".png"));
  static void AddCombatCue(RealmGame game){
   game.Tell("Checkpoint restored. Your trail is safe.",4f);
   CombatTelegraph.Create(game.Player.transform.position+Vector3.forward*2.4f,1.8f,2.5f,game.World.transform);
  }
  static void Write(string line)=>File.AppendAllText(Report,line+Environment.NewLine);
  static void Finish(string message,int code){
   Write(message);
   EditorApplication.update-=Tick;
   if(hasRecorder){recorder.Dispose();hasRecorder=false;}
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(RunKey,false);
   if(Application.isBatchMode){EditorApplication.Exit(code);return;}
   if(ownsPlayMode){ownsPlayMode=false;EditorApplication.ExitPlaymode();}
  }
 }
}
