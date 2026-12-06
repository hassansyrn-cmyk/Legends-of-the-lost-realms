using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class VerdantIntroProbe {
  const string Session="LostRealms.VerdantIntroProbe";
  const string Log="Logs/phase1-verdant-intro.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Bounds=typeof(RealmGame).GetMethod("TryGetVerdantIntroBounds",Private);
  static readonly MethodInfo NoticeBounds=typeof(RealmGame).GetMethod("TryGetVerdantNoticeBounds",Private);
  static readonly MethodInfo Guidance=typeof(RealmGame).GetMethod("GetVerdantGuidance",Private);
  static readonly FieldInfo Map=typeof(RealmGame).GetField("fieldMap",Private);
  static bool oldArabic;
  static int step;
  static double next;

  static VerdantIntroProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Verify Verdant Crossing Intro")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Log,"Verdant Crossing / opening dialogue / Unity Play Mode\n");
   SessionState.SetBool(Session,true);
   step=0;
   next=0;
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   var game=RealmGame.I;
   if(!EditorApplication.isPlaying||!game||EditorApplication.timeSinceStartup<next)return;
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
      if(RealmGame.Testing){
       var intro=ChapterBlueprints.Get(1);
       DialogueCard.Show(intro.IntroSpeaker,intro.IntroLine,"",5.5f,true);
      }
      Require(game.Player&&DialogueCard.Active,"Lyra's authored opening loads in live Chapter 1");
      Require(Intro(game,out var left)&&left.x==24,"Default opening docks beneath the objective");
      Require(ControlsClear(left),"Default card avoids the touch controls");
      foreach(var enemy in game.Enemies)if(enemy)enemy.enabled=false;
      step=1;next=EditorApplication.timeSinceStartup+.8;break;
     case 1:
      ShowOpeningFixture();
      Require(Intro(game,out _),"Opening is visible after the scene settles");
      Capture("verdant-intro-en.png");
      step=2;next=EditorApplication.timeSinceStartup+.3;break;
     case 2:
      GameLanguage.SetArabic(true,false);
      game.Save.leftHandedHud=true;
      game.Save.touchScale=1.3f;
      game.Save.uiTextScale=1.3f;
      TouchRouter.Configure(1.3f,true,null,null);
      ShowOpeningFixture();
      Require(GameLanguage.ContainsArabic(GameLanguage.Translate(ChapterBlueprints.Get(1).IntroLine))&&
       GameLanguage.Translate("Lyra")=="ليرا","The speaker and authored line are localized");
      Require(Intro(game,out var right)&&right.x==892&&ControlsClear(right),"Large left-handed controls keep the card clear on the right");
      var noticeArgs=new object[]{right,default(Rect)};
      Require((bool)NoticeBounds.Invoke(game,noticeArgs)&&ControlsClear((Rect)noticeArgs[1])&&
       !right.Overlaps((Rect)noticeArgs[1]),"The event notice stacks below the dialogue and clears the controls");
      Capture("verdant-intro-ar-left-handed.png");
      step=3;next=EditorApplication.timeSinceStartup+.3;break;
     case 3:
      ShowOpeningFixture();
      Map.SetValue(game,true);
      Require(!Intro(game,out _),"The expanded field map takes priority");
      Map.SetValue(game,false);
      VerifyCombatPriority(game);
      game.Player.Warp(game.World.Route[1]+Vector3.up*.12f);
      step=4;break;
     case 4:
      if(!game.Player.Grounded)return;
      step=5;next=EditorApplication.timeSinceStartup+.1;break;
     case 5:
      Require(!Intro(game,out _),"The introductory card yields once the first crossing is reached");
      DialogueCard.Dismiss();
      Require(!DialogueCard.Active,"The shared dismiss handler clears the opening");
      Finish("PASS Verdant intro",0);break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static void ShowOpeningFixture(){
   var intro=ChapterBlueprints.Get(1);
   DialogueCard.Show(intro.IntroSpeaker,intro.IntroLine,"",5.5f,true);
  }

  static void VerifyCombatPriority(RealmGame game){
   var foe=game.Enemies.Find(item=>item&&item.Health>0);
   Require(foe,"A patrol enemy is available for the presentation check");
   var state=typeof(Enemy).GetField("state",Private);
   var previous=state.GetValue(foe);
   var position=foe.transform.position;
   try{
    foe.transform.position=game.Player.transform.position+Vector3.forward*8f;
    state.SetValue(foe,Enum.Parse(state.FieldType,"Windup"));
    Require(!Intro(game,out _),"A nearby windup takes priority over the dialogue");
   }finally{
    foe.transform.position=position;
    state.SetValue(foe,previous);
   }
  }

  static bool Intro(RealmGame game,out Rect card){
   var state=Guidance.Invoke(game,new object[]{Vector3.zero});
   object[] args={state,default(Rect)};
   bool shown=(bool)Bounds.Invoke(game,args);
   card=(Rect)args[1];
   return shown;
  }
  static bool ControlsClear(Rect card){
   for(int i=0;i<8;i++)if(card.Overlaps(TouchRouter.ActionRect(i)))return false;
   return true;
  }
  static void Capture(string name)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/"+name));
  static void Require(bool condition,string text){
   if(!condition)throw new InvalidOperationException(text);
   Write("PASS "+text);
  }
  static void Write(string text)=>File.AppendAllText(Log,text+Environment.NewLine);
  static void Finish(string text,int exitCode){
   Write(text);
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Session,false);
   EditorApplication.update-=Tick;
   if(Application.isBatchMode)EditorApplication.Exit(exitCode);
   else EditorApplication.ExitPlaymode();
  }
 }
}
