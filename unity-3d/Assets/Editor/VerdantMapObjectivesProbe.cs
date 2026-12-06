using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class VerdantMapObjectivesProbe {
  const string Session="LostRealms.VerdantMapObjectivesProbe";
  const string Report="Logs/phase1-verdant-map-objectives.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Guidance=typeof(RealmGame).GetMethod("GetVerdantGuidance",Private);
  static readonly MethodInfo Label=typeof(RealmGame).GetMethod("VerdantMapLabel",BindingFlags.Static|BindingFlags.NonPublic);
  static readonly FieldInfo Map=typeof(RealmGame).GetField("fieldMap",Private);
  static double deadline,next;
  static int step;
  static bool oldArabic;
  static float pausedElapsed;
  static Vector3 pausedPosition;

  static VerdantMapObjectivesProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Probes/Verdant Map Objectives")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / map objectives / Unity Play Mode\n");
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   SessionState.SetBool(Session,true);
   deadline=next=0;
   step=0;
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   var game=RealmGame.I;
   if(!EditorApplication.isPlaying||!game)return;
   double now=EditorApplication.timeSinceStartup;
   if(deadline==0)deadline=now+45;
   if(now>deadline){Finish("FAIL timed out in step "+step,1);return;}
   if(now<next)return;
   try{
    switch(step){
     case 0:
      oldArabic=GameLanguage.IsArabic;
      GameLanguage.SetArabic(false,false);
      typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
      game.Save=new Progress();
      Campaign.Normalize(game.Save);
      game.LoadLevel(1);
      typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
      foreach(var foe in game.Enemies)if(foe)foe.enabled=false;
      Map.SetValue(game,true);
      step=1;
      next=EditorApplication.timeSinceStartup+.8;
      break;
     case 1:
      Require(Objective(game,out var landing)=="First landing"&&landing==game.World.Route[1],
       "The field map tracks the first landing from spawn");
      Require(!game.GateOpen(),"The gate is sealed while the landing is tracked");
      Capture("verdant-map-landing-en.png");
      step=2;
      next=now+.25;
      break;
     case 2:
      game.ActivateCheckpoint(game.World.Route[1]);
      game.Player.Warp(game.World.Route[1]+Vector3.up*.12f);
      Require(Objective(game,out var shrine)=="Trail shrine"&&shrine==game.Adventure.Nodes[0].transform.position,
       "The next map objective is the authored trail shrine");
      GameLanguage.SetArabic(true,false);
      foreach(string caption in new[]{"First landing","Trail shrine","Sealed gate"})
       Require(GameLanguage.ContainsArabic(GameLanguage.Translate(caption)),"Arabic label resolves for "+caption);
      step=3;
      next=now+.3;
      break;
     case 3:
      Capture("verdant-map-shrine-ar.png");
      step=4;
      next=now+.3;
      break;
     case 4:
      Map.SetValue(game,false);
      game.Pause();
      pausedElapsed=game.Elapsed;
      pausedPosition=game.Player.transform.position;
      Require(Objective(game,out var pausedShrine)=="Trail shrine"&&pausedShrine==game.Adventure.Nodes[0].transform.position,
       "The pause map uses the same shrine objective with the in-game map closed");
      step=5;
      next=now+.45;
      break;
     case 5:
      Require(game.Screen==GameScreen.Paused&&game.Elapsed==pausedElapsed&&game.Player.transform.position==pausedPosition,
       "Reading the pause map keeps Aster and the journey clock frozen");
      Capture("verdant-pause-map-ar.png");
      step=6;
      next=now+.3;
      break;
     case 6:
      game.Resume();
      Require(game.Screen==GameScreen.Playing&&!(bool)Map.GetValue(game),
       "Resume returns to the compact map");
      game.Level=2;
      Require(Objective(game,out _)==null,"The Verdant tracker is inactive outside Chapter 1");
      game.Level=1;
      Finish("PASS Verdant map objectives",0);
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static string Objective(RealmGame game,out Vector3 position){
   object[] args={Vector3.zero};
   object state=Guidance.Invoke(game,args);
   position=(Vector3)args[0];
   return (string)Label.Invoke(null,new[]{state});
  }

  static void Capture(string name)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/"+name));
  static void Require(bool condition,string result){
   if(!condition)throw new InvalidOperationException(result);
   Write("PASS "+result);
  }
  static void Write(string message)=>File.AppendAllText(Report,message+Environment.NewLine);
  static void Finish(string message,int exitCode){
   Write(message);
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Session,false);
   EditorApplication.update-=Tick;
   if(Application.isBatchMode)EditorApplication.Exit(exitCode);
   else EditorApplication.ExitPlaymode();
  }
 }
}
