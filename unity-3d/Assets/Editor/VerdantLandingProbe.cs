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
 static class VerdantLandingProbe {
  const string Session="LostRealms.VerdantLandingProbe";
  const string Report="Logs/phase1-verdant-landing.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Guidance=typeof(RealmGame).GetMethod("GetVerdantGuidance",Private);
  static readonly MethodInfo LandingPin=typeof(RealmGame).GetMethod("TryGetVerdantLandingPin",Private);
  static readonly FieldInfo FieldMap=typeof(RealmGame).GetField("fieldMap",Private);
  static ProfilerRecorder hud;
  static int step, startFrame;
  static double deadline, next;

  static VerdantLandingProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Verify Verdant Crossing Landing")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / first landing / Unity Play Mode\n");
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   SessionState.SetBool(Session,true);
   step=0;
   next=deadline=0;
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   var game=RealmGame.I;
   if(!EditorApplication.isPlaying||!game)return;
   double now=EditorApplication.timeSinceStartup;
   if(deadline==0)deadline=now+55;
   if(now>deadline){Finish("FAIL timed out during step "+step,1);return;}
   if(now<next)return;
   try{
    switch(step){
     case 0:
      typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
      game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
      Campaign.Normalize(game.Save);
      game.LoadLevel(1);
      typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
      foreach(var enemy in game.Enemies)if(enemy)enemy.enabled=false;
      step=1;
      next=EditorApplication.timeSinceStartup+.8;
      break;
     case 1:
      VerifyMarker(game);
      ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/verdant-first-landing.png"));
      hud=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"Lost Realms.Verdant Guidance HUD",80);
      startFrame=Time.frameCount;
      step=2;
      break;
     case 2:
      if(Time.frameCount-startFrame<80)return;
      LogProfile();
      game.Player.Warp(game.World.Route[1]+Vector3.up*3f);
      step=3;
      next=now+.10;
      break;
     case 3:
      Require(!game.Player.Grounded&&State(game)=="Crossing","Crossing stays active above the first landing");
      step=4;
      break;
     case 4:
      if(!game.Player.Grounded||State(game)=="Crossing")return;
      Require(State(game)=="Shrine","Physical touchdown advances to shrine guidance");
      game.Player.Warp(game.Player.transform.position+Vector3.up*2f);
      step=5;
      next=now+.10;
      break;
     case 5:
      Require(!game.Player.Grounded&&State(game)=="Shrine","Jumping again keeps the shrine objective");
      Require(!game.CheckpointActive,"The first landing is before the restored checkpoint");
      game.Respawn();
      Require(State(game)=="Crossing","A pre-checkpoint retry restores first-landing guidance");
      Finish("PASS Verdant landing",0);
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static void VerifyMarker(RealmGame game){
   Require(State(game)=="Crossing","Chapter 1 starts with first-landing guidance");
   Require(PinVisible(game),"The opening camera frames the landing marker");
   FieldMap.SetValue(game,true);
   Require(!PinVisible(game),"The expanded map hides the landing marker");
   FieldMap.SetValue(game,false);
   var camera=Camera.main;
   var rotation=camera.transform.rotation;
   try{
    camera.transform.rotation=Quaternion.AngleAxis(180,Vector3.up)*rotation;
    Require(!PinVisible(game),"The marker hides when the landing is behind the camera");
   }finally{camera.transform.rotation=rotation;}
  }

  static bool PinVisible(RealmGame game)=>
   (bool)LandingPin.Invoke(game,new object[]{game.World.Route[1],default(Vector2)});

  static string State(RealmGame game)=>
   Guidance.Invoke(game,new object[]{Vector3.zero}).ToString();

  static void LogProfile(){
   var values=hud.ToArray().Select(sample=>sample.Value).Where(value=>value>0).OrderBy(value=>value).ToArray();
   if(values.Length==0)Write("HUD repaint marker unavailable");
   else Write($"HUD repaint {Screen.width} x {Screen.height}: n={values.Length}, median={values[values.Length/2]/1000d:F2} us, p95={values[Mathf.CeilToInt(values.Length*.95f)-1]/1000d:F2} us");
  }

  static void Require(bool condition,string result){
   if(!condition)throw new InvalidOperationException(result);
   Write("PASS "+result);
  }
  static void Write(string message)=>File.AppendAllText(Report,message+Environment.NewLine);
  static void Finish(string message,int exitCode){
   Write(message);
   if(hud.Valid)hud.Dispose();
   SessionState.SetBool(Session,false);
   EditorApplication.update-=Tick;
   if(Application.isBatchMode)EditorApplication.Exit(exitCode);
   else EditorApplication.ExitPlaymode();
  }
 }
}
