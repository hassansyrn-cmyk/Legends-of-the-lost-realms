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
 static class VerdantGateGuidanceProbe {
  const string Session="LostRealms.VerdantGateGuidanceProbe";
  const string Report="Logs/phase1-verdant-gate-guidance.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Guidance=typeof(RealmGame).GetMethod("GetVerdantGuidance",Private);
  static readonly MethodInfo Instruction=typeof(RealmGame).GetMethod("VerdantGateInstruction",Private);
  static readonly FieldInfo Map=typeof(RealmGame).GetField("fieldMap",Private);
  static TeleportGateController portal;
  static double deadline,next,profileDeadline;
  static int step;
  static bool oldArabic;
  static ProfilerRecorder recorder;
  static EditorWindow gameView;

  static VerdantGateGuidanceProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Verify Verdant Crossing Gate Guidance")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / gate guidance / Unity Play Mode\n");
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   SessionState.SetBool(Session,true);
   step=0;
   deadline=next=0;
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   var game=RealmGame.I;
   if(!EditorApplication.isPlaying||!game)return;
   double now=EditorApplication.timeSinceStartup;
   if(deadline==0)deadline=now+60;
   if(now>deadline){Finish("FAIL timed out in step "+step,1);return;}
   if(now<next)return;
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
      foreach(var enemy in game.Enemies)if(enemy)enemy.enabled=false;
      portal=game.World.GetComponentInChildren<TeleportGateController>();
      Require(portal,"Chapter 1 has an authored portal");
      step=1;
      next=EditorApplication.timeSinceStartup+.8;
      break;
     case 1:
      Require(portal.State==GateState.Locked&&State(game,out _)!="Gate","The sealed portal is excluded from active tracking");
      game.Adventure.Nodes[0].Completed=true;
      Require(State(game,out var gatePosition)=="Gate"&&gatePosition==portal.transform.position,
       "Tracking switches to the authored portal when the shrine is restored");
      Require(Prompt(game)=="Gate marked on the field map.","Far guidance points to the field map");
      Map.SetValue(game,true);
      Capture("verdant-open-gate-map-en.png");
      recorder=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"Lost Realms.Verdant Map Objective",80);
      gameView=Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(window=>window.GetType().Name=="GameView");
      profileDeadline=now+8;
      step=2;
      break;
     case 2:
      if(gameView)gameView.Repaint();
      if((recorder.Count<65&&now<profileDeadline)||portal.State!=GateState.Active)return;
      ReportProfile();
      GameLanguage.SetArabic(true,false);
      Require(GameLanguage.ContainsArabic(GameLanguage.Translate(Prompt(game)))&&
       GameLanguage.ContainsArabic(GameLanguage.Translate("Realm gate")),
       "The map hint and gate label resolve in Arabic");
      Capture("verdant-open-gate-map-ar.png");
      step=3;
      next=now+.2;
      break;
     case 3:
      Map.SetValue(game,false);
      game.Player.Warp(portal.transform.position+Vector3.back*4.4f+Vector3.up*.2f);
      Require(Prompt(game)=="Step into the open portal.","Near guidance tells the player to enter once active");
      Require(GameLanguage.ContainsArabic(GameLanguage.Translate(Prompt(game))),"The entry cue resolves in Arabic");
      portal.SetState(GateState.Activating);
      Require(Prompt(game)=="The portal is opening.","Near guidance distinguishes the activation beat from entry");
      portal.SetState(GateState.Active);
      step=4;
      next=now+.25;
      break;
     case 4:
      Capture("verdant-open-gate-entry-ar.png");
      step=5;
      next=now+.2;
      break;
     case 5:
      Finish("PASS Verdant gate guidance",0);
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static string State(RealmGame game,out Vector3 position){
   object[] args={Vector3.zero};
   string state=Guidance.Invoke(game,args).ToString();
   position=(Vector3)args[0];
   return state;
  }

  static string Prompt(RealmGame game)=>(string)Instruction.Invoke(game,new object[]{portal.transform.position});
  static void Capture(string name)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/"+name));

  static void ReportProfile(){
   var times=recorder.ToArray().Select(sample=>sample.Value).Where(value=>value>0).OrderBy(value=>value).ToArray();
   if(times.Length<30)Write($"Expanded map gate marker: only {times.Length} repaint samples");
   else Write($"Expanded map gate marker at {Screen.width} x {Screen.height}: {times.Length} samples, median={times[times.Length/2]/1000d:F2} us, p95={times[Mathf.CeilToInt(times.Length*.95f)-1]/1000d:F2} us");
   recorder.Dispose();
  }

  static void Require(bool condition,string result){
   if(!condition)throw new InvalidOperationException(result);
   Write("PASS "+result);
  }
  static void Write(string message)=>File.AppendAllText(Report,message+Environment.NewLine);
  static void Finish(string message,int exitCode){
   Write(message);
   if(recorder.Valid)recorder.Dispose();
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Session,false);
   EditorApplication.update-=Tick;
   if(Application.isBatchMode)EditorApplication.Exit(exitCode);
   else EditorApplication.ExitPlaymode();
  }
 }
}
