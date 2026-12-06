using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class VerdantPilotExitProbe {
  const string Session="LostRealms.VerdantPilotExitProbe";
  const string Report="Logs/phase1-verdant-exit.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Guidance=typeof(RealmGame).GetMethod("GetVerdantGuidance",Private);
  static readonly MethodInfo MapButton=typeof(RealmGame).GetMethod("VerdantMapButton",Private);
  static readonly FieldInfo FieldMap=typeof(RealmGame).GetField("fieldMap",Private);
  static TeleportGateController portal;
  static ExpansionNode shrine;
  static bool oldArabic;
  static int step;
  static double deadline,next;

  static VerdantPilotExitProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Probes/Verdant Pilot Exit")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / Phase 1 integrated exit / Unity Play Mode\n");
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
      typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
      game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
      Campaign.Normalize(game.Save);
      game.LoadLevel(1);
      typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
      foreach(var foe in game.Enemies)if(foe)foe.enabled=false;
      shrine=game.Adventure.Nodes[0];
      portal=game.World.GetComponentInChildren<TeleportGateController>();
      Require(portal&&!game.GateOpen(),"A fresh pilot starts with the authored gate sealed");
      CheckMapCaptions(game);
      game.ActivateCheckpoint(game.World.Route[1]);
      foreach(var guard in shrine.Guards)if(guard)guard.Health=0;
      game.Player.Warp(shrine.transform.position+Vector3.right*.75f+Vector3.up*.12f);
      step=1;
      break;
     case 1:
      if(!shrine.Completed)return;
      Require(State(game,out var destination)=="Gate"&&destination==portal.transform.position,
       "Live shrine restoration hands the objective to the same run's portal");
      Require(!game.Adventure.RewardClaimed,"The optional cache remains available to skip");
      game.Respawn();
      Require(game.GateOpen()&&State(game,out _)=="Gate","Checkpoint retry preserves restored shrine and gate tracking");
      step=2;
      break;
     case 2:
      if(portal.State!=GateState.Active)return;
      game.Player.Warp(portal.transform.position+Vector3.back*4.4f+Vector3.up*.2f);
      FieldMap.SetValue(game,true);
      step=3;
      next=now+.6;
      break;
     case 3:
      Capture("verdant-pilot-exit-map-ar.png");
      step=4;
      next=now+.2;
      break;
     case 4:
      FieldMap.SetValue(game,false);
      game.Player.Warp(portal.transform.position+Vector3.up*.65f);
      step=5;
      break;
     case 5:
      if(game.Screen!=GameScreen.Complete)return;
      Require(!game.Adventure.RewardClaimed&&game.Save.stars[0]>0&&game.Save.unlocked>=2,
       "Entering the live portal completes Chapter 1 and records progression without the optional cache");
      Require(State(game,out _)=="Inactive","The gameplay objective clears on the results screen");
      step=6;
      next=now+.9;
      break;
     case 6:
      Capture("verdant-pilot-exit-results.png");
      step=7;
      next=now+.2;
      break;
     case 7:
      Finish("PASS Verdant Phase 1 exit",0);
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static void CheckMapCaptions(RealmGame game){
   GameLanguage.SetArabic(false,false);
   InputBindings.Rebind(game.Save,GameAction.FieldMap,KeyCode.N);
   Require(Caption(game,InputDeviceKind.Keyboard).Contains("[N]"),"The map button shows the changed keyboard binding");
   Require(Caption(game,InputDeviceKind.Touch)=="Field map","Touch uses a text label without a key hint");
   GameLanguage.SetArabic(true,false);
   FieldMap.SetValue(game,true);
   var controller=Caption(game,InputDeviceKind.Xbox);
   Require(controller.Contains("[VIEW]")&&GameLanguage.ContainsArabic(controller),"The Arabic close button keeps the Xbox binding");
   Require(GameLanguage.ContainsArabic(Caption(game,InputDeviceKind.Touch)),"The touch close label resolves in Arabic");
   FieldMap.SetValue(game,false);
  }

  static string Caption(RealmGame game,InputDeviceKind device)=>(string)MapButton.Invoke(game,new object[]{device});
  static string State(RealmGame game,out Vector3 position){
   object[] args={Vector3.zero};
   var state=Guidance.Invoke(game,args).ToString();
   position=(Vector3)args[0];
   return state;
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
