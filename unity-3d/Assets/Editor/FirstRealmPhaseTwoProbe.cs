using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class FirstRealmPhaseTwoProbe {
  const string Key="LostRealms.FirstRealmPhaseTwoProbe";
  const string Log="Logs/phase2-first-realm.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo CrossingHint=typeof(RealmGame).GetMethod("VerdantCrossingInstruction",Private);
  static readonly MethodInfo SigilCue=typeof(RealmGame).GetMethod("VerdantSigilWindup",Private);
  static readonly MethodInfo Parry=typeof(Hero).GetMethod("Parry",Private);
  static readonly MethodInfo Waiting=typeof(RealmGame).GetMethod("HeartwoodIsWaiting",Private);
  static readonly PropertyInfo Melee=typeof(Enemy).GetProperty("UsesMeleeStrike",Private);
  static readonly FieldInfo Warning=typeof(Enemy).GetField("warning",Private);
  static readonly FieldInfo RevealUntil=typeof(RealmGame).GetField("heartwoodRevealUntil",Private);
  static Enemy opponent,guardian;
  static float beforeParry;
  static int parries,step;
  static double deadline,next;
  static bool oldArabic;

  static FirstRealmPhaseTwoProbe(){
   if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Probes/First Realm Phase 2")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Log,"First realm / Phase 2 / Unity Play Mode\n");
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   SessionState.SetBool(Key,true);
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
   if(deadline==0)deadline=now+65;
   if(now>deadline){Finish("FAIL timed out in step "+step);return;}
   if(now<next)return;
   try{
    switch(step){
     case 0:
      oldArabic=GameLanguage.IsArabic;
      GameLanguage.SetArabic(false,false);
      typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
      game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
      Campaign.Normalize(game.Save);
      Load(game,1);
      foreach(var foe in game.Enemies)if(foe)foe.enabled=false;
      step=1;next=EditorApplication.timeSinceStartup+.55;break;
     case 1:
      if(!game.Player.Grounded)return;
      string movement=Hint(game);
      Require(movement.Contains("edge"),"A fresh landing tutorial starts with movement");
      Capture("phase2-verdant-movement.png");
      step=2;next=now+.20;break;
     case 2:
      game.Player.Warp(game.World.Spawn+Vector3.forward*2.4f+Vector3.up*.04f);
      Require(!Hint(game).Contains("edge"),"Approaching the ledge switches to the jump instruction");
      RestoreVerdantAndPlaceAtCache(game);
      step=3;break;
     case 3:
      if(!game.Adventure.RewardClaimed)return;
      Require(game.Save.relics.Count(relic=>relic==0)==1&&BuildProgression.Has(game.Save,0),
       "The cache unlocks one Dawn Sigil and equips it in a vacant slot");
      Capture("phase2-verdant-sigil.png");
      step=4;next=now+.25;break;
     case 4:
      game.Respawn();
      Require(game.Adventure.RewardClaimed&&game.Save.relics.Count(relic=>relic==0)==1,
       "Checkpoint retry preserves the sigil and its claimed cache");
      PlaceAtPracticeOpponent(game);
      step=5;break;
     case 5:
      if(!(bool)SigilCue.Invoke(game,null))return;
      var warning=(GameObject)Warning.GetValue(opponent);
      if(!warning||warning.GetComponent<CombatTelegraph>().Progress<.82f)return;
      parries=game.Save.lifetimeParries;
      game.Player.Energy=beforeParry=15;
      Parry.Invoke(game.Player,null);
      step=6;break;
     case 6:
      if(game.Save.lifetimeParries==parries)return;
      Require(game.Player.Energy>=beforeParry+33&&game.Player.CounterReady,
       "A live patrol parry grants the normal 25 Energy plus Dawn Sigil's 8 and opens the counter");
      Require(!(bool)SigilCue.Invoke(game,null),"The relic practice cue ends after a successful parry");
      step=7;next=now+.18;break;
     case 7:
      Load(game,4);
      guardian=game.Enemies.Find(foe=>foe&&foe.Boss&&foe.Kind==8);
      Require(guardian&&GuardianWaiting(game),"Heartwood waits for the seals without a spawn cinematic");
      foreach(var foe in game.Enemies)if(foe&&foe!=guardian){foe.enabled=false;foe.Health=0;}
      step=8;next=EditorApplication.timeSinceStartup+.55;break;
     case 8:
      Capture("phase2-heartwood-seals.png");
      foreach(var node in game.Adventure.Nodes)game.Adventure.Complete(node);
      Require(GuardianWaiting(game)&&!game.GateOpen(),"Restoring the seals still requires reaching the arena and defeating Heartwood");
      step=9;next=now+.22;break;
     case 9:
      var route=game.World.Route;
      game.Player.Warp(route[route.Count-1]+Vector3.back*2.7f+Vector3.up*.23f);
      game.CameraRig.Yaw=0;
      step=10;break;
     case 10:
      if((float)RevealUntil.GetValue(game)<=Time.unscaledTime)return;
      Require(GuardianWaiting(game)&&!guardian.Telegraphing,"The arena approach starts a reveal before the first enemy windup");
      step=11;next=now+.51;break;
     case 11:
      Capture("phase2-heartwood-reveal.png");
      step=12;break;
     case 12:
      if(GuardianWaiting(game)||!guardian.Telegraphing)return;
      Require(guardian.BossPhase==1,"Heartwood resumes its live opening windup after the reveal");
      Capture("phase2-heartwood-windup.png");
      step=13;next=now+.23;break;
     case 13:
      guardian.Health=guardian.MaxHealth*.59f;
      step=14;break;
     case 14:
      if(guardian.BossPhase<2)return;
      Require(!game.GateOpen(),"Heartwood phase two retains the sealed exit");
      guardian.Health=guardian.MaxHealth*.26f;
      step=15;break;
     case 15:
      if(guardian.BossPhase<3)return;
      Require(!game.GateOpen(),"Heartwood phase three retains the sealed exit");
      guardian.Hit(guardian.MaxHealth*2,0,false);
      Require(game.GateOpen(),"Defeating Heartwood with both seals restored opens the exit");
      step=16;break;
     case 16:
      var portal=game.World.GetComponentInChildren<TeleportGateController>();
      if(portal.State!=GateState.Active)return;
      game.Player.Warp(portal.transform.position+Vector3.up*.65f);
      step=17;break;
     case 17:
      if(game.Screen!=GameScreen.Complete)return;
      Require(game.Save.stars[3]>0&&game.Save.unlocked>=5,"The real portal records the Elder Grove clear and unlocks Chapter 5");
      Finish("PASS first realm Phase 2");
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message);}
  }

  static void RestoreVerdantAndPlaceAtCache(RealmGame game){
   var shrine=game.Adventure.Nodes[0];
   foreach(var guard in shrine.Guards)if(guard)guard.Health=0;
   game.Adventure.Complete(shrine);
   Require(game.GateOpen()&&!game.Adventure.RewardClaimed&&!game.Save.relics.Contains(0),
    "The main path is available before the optional reward");
   game.ActivateCheckpoint(game.World.Route[4]);
   game.Player.Warp(game.Adventure.SecretPosition+Vector3.up*.07f);
  }

  static void PlaceAtPracticeOpponent(RealmGame game){
   Vector3 cache=game.Adventure.SecretPosition;
   opponent=game.Enemies.Where(foe=>foe&&foe.Health>0&&(bool)Melee.GetValue(foe))
    .OrderBy(foe=>(foe.transform.position-cache).sqrMagnitude).FirstOrDefault();
   Require(opponent&&(opponent.transform.position-cache).sqrMagnitude<20f*20f,
    "An authored melee patrol near the cache gives an immediate practice opportunity");
   var point=opponent.transform.position;
   var towardCache=Vector3.ProjectOnPlane(cache-point,Vector3.up).normalized;
   game.Player.Warp(point+towardCache*1.75f+Vector3.up*.08f);
   opponent.enabled=true;
  }

  static string Hint(RealmGame game)=>(string)CrossingHint.Invoke(game,null);
  static bool GuardianWaiting(RealmGame game)=>(bool)Waiting.Invoke(game,new object[]{guardian});
  static void Load(RealmGame game,int chapter){
   game.LoadLevel(chapter);
   typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
  }
  static void Capture(string file)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/"+file));
  static void Require(bool condition,string message){
   if(!condition)throw new InvalidOperationException(message);
   Write("PASS "+message);
  }
  static void Write(string message)=>File.AppendAllText(Log,message+Environment.NewLine);
  static void Finish(string result){
   Write(result);
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Key,false);
   EditorApplication.update-=Tick;
   EditorApplication.ExitPlaymode();
  }
 }
}
