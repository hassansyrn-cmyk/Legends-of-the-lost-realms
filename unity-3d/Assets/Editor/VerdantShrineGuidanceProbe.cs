using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class VerdantShrineGuidanceProbe {
  const string Session="LostRealms.VerdantShrineGuidanceProbe";
  const string Report="Logs/phase1-verdant-shrine-guidance.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Instruction=typeof(RealmGame).GetMethod("VerdantShrineInstruction",Private);
  static readonly MethodInfo ProgressAtShrine=typeof(ExpansionNode).GetMethod("RestorationProgress",Private);
  static ExpansionNode shrine;
  static Vector3 dwellSpot;
  static float heldProgress;
  static int step,frame;
  static double deadline,next;
  static bool oldArabic;

  static VerdantShrineGuidanceProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Probes/Verdant Crossing Shrine Guidance")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / shrine recovery cues / Unity Play Mode\n");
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
   if(deadline==0)deadline=now+55;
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
      shrine=game.Adventure.Nodes[0];
      foreach(var guard in shrine.Guards)if(guard)guard.Health=0;
      shrine.DwellTime=3f;
      dwellSpot=shrine.transform.position+Vector3.right*.75f+Vector3.up*.12f;
      game.ActivateCheckpoint(game.World.Route[1]);
      game.Player.Warp(dwellSpot+Vector3.right*2.5f);
      Require(Cue(game,out float outside,out _)=="Move closer to the shrine."&&outside==0,
       "Aster is near the shrine but outside its interaction radius");
      step=1;
      next=EditorApplication.timeSinceStartup+.6;
      break;
     case 1:
      Capture("verdant-shrine-approach.png");
      step=2;
      next=now+.15;
      break;
     case 2:
      game.Player.Warp(dwellSpot);
      step=3;
      break;
     case 3:
      if(!game.Player.Grounded)return;
      string active=Cue(game,out heldProgress,out _);
      if(heldProgress<.18f)return;
      Require(active=="Restoring the trail shrine…"&&heldProgress<1,
       "The live timer fills while Aster stays still");
      game.Player.Boost(Vector3.right*.75f);
      Require(Cue(game,out float movingProgress,out bool movementPause)=="Stand still beside the shrine."&&
       movementPause&&Mathf.Approximately(movingProgress,heldProgress),
       "Movement changes the instruction and holds progress");
      game.Player.Warp(dwellSpot+Vector3.up*.8f);
      frame=Time.frameCount;
      step=4;
      break;
     case 4:
      if(Time.frameCount<=frame||game.Player.Grounded)return;
      Require(Cue(game,out float airProgress,out bool airPause)=="Land beside the shrine."&&
       airPause&&Mathf.Abs(airProgress-heldProgress)<.04f,
       "Airborne interruption pauses the live timer inside the radius");
      GameLanguage.SetArabic(true,false);
      Require(Arabic("Land beside the shrine.")&&Arabic("Move closer to the shrine.")&&Arabic("Restoring the trail shrine…"),
       "The three new shrine cues resolve in Arabic");
      Capture("verdant-shrine-paused-ar.png");
      step=5;
      break;
     case 5:
      if(!game.Player.Grounded)return;
      if(Cue(game,out float resumed,out _)=="Restoring the trail shrine…"&&resumed>heldProgress+.03f){
       Write("PASS Landing resumes the timer from stored progress");
       game.Player.Warp(dwellSpot+Vector3.right*2.5f);
       frame=Time.frameCount;
       step=6;
      }
      break;
     case 6:
      if(Time.frameCount<=frame+1)return;
      Require((float)ProgressAtShrine.Invoke(shrine,new object[]{game.Save})==0,
       "Two live updates outside the interaction radius reset the timer");
      game.Player.Warp(dwellSpot+Vector3.up*.8f);
      frame=Time.frameCount;
      step=7;
      break;
     case 7:
      if(Time.frameCount<=frame||game.Player.Grounded)return;
      Require(Cue(game,out float reentered,out bool reentryPause)=="Land beside the shrine."&&reentered==0&&!reentryPause,
       "Re-entering without prior progress shows an empty bar");
      Finish("PASS Verdant shrine guidance",0);
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static string Cue(RealmGame game,out float progress,out bool paused){
   object[] args={0f,false};
   string prompt=(string)Instruction.Invoke(game,args);
   progress=(float)args[0];
   paused=(bool)args[1];
   return prompt;
  }

  static bool Arabic(string text)=>GameLanguage.ContainsArabic(GameLanguage.Translate(text));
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
