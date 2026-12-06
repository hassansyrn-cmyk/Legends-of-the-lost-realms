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
 static class VerdantCombatProbe {
  const string Session="LostRealms.VerdantCombatProbe";
  const string Report="Logs/phase1-verdant-combat.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static Enemy guard;
  static CombatTelegraph warning;
  static bool oldArabic,placed,captured,parried;
  static float health;
  static int parries;
  static double deadline;
  static ProfilerRecorder hudRecorder;
  static readonly MethodInfo Cue=typeof(RealmGame).GetMethod("VerdantParryCueActive",Private);
  static readonly MethodInfo Instruction=typeof(RealmGame).GetMethod("VerdantInputInstruction",Private);

  static VerdantCombatProbe(){
   if(SessionState.GetBool(Session,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Verify Verdant Crossing Combat Cue")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Report,"Verdant Crossing / authored shrine patrol / Unity Play Mode\n");
   placed=captured=parried=false;
   deadline=0;
   SessionState.SetBool(Session,true);
   if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   EditorApplication.update-=Tick;
   EditorApplication.update+=Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick(){
   var game=RealmGame.I;
   if(!EditorApplication.isPlaying||!game)return;
   if(deadline==0)deadline=EditorApplication.timeSinceStartup+22;
   try{
    if(EditorApplication.timeSinceStartup>deadline)
     throw new InvalidOperationException($"Timed out: placed={placed}, captured={captured}, parried={parried}, player={game.Player?.transform.position}, guard={guard?.transform.position}");

    if(!placed){
     oldArabic=GameLanguage.IsArabic;
     GameLanguage.SetArabic(false,false);
     typeof(RealmGame).GetField("developerOriginalSave",Private).SetValue(game,game.Save);
     game.Save=new Progress{equippedWeapon=(int)WeaponId.SwordShort};
     Campaign.Normalize(game.Save);
     game.LoadLevel(1);
     typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing,null);
     var shrine=game.Adventure.Nodes[0];
     guard=shrine.Guards.Find(foe=>foe&&foe.Kind==0);
     Require(guard,"Chapter 1 contains an authored melee shrine guard");
     foreach(var foe in game.Enemies)if(foe&&foe!=guard)foe.enabled=false;
     var position=guard.transform.position;
     var offset=shrine.transform.position-position;
     offset.y=0;
     if(offset.sqrMagnitude<.1f)offset=Vector3.forward;
     var spot=position+offset.normalized*1.85f;
     game.Player.Warp(spot+Vector3.up*.05f);
     DialogueCard.Dismiss();
     Require(!CueActive(game),"No parry cue while the guard is idle");
     CheckBindings(game);
     health=game.Player.Health;
     parries=game.Save.lifetimeParries;
     hudRecorder=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"Lost Realms.Verdant Guidance HUD",128);
     placed=true;
     return;
    }

    if(!captured){
     if(!CueActive(game))return;
     var warningObject=(GameObject)typeof(Enemy).GetField("warning",Private).GetValue(guard);
     warning=warningObject.GetComponent<CombatTelegraph>();
     Require(warning&&guard.Telegraphing,"The authored guard generates a real windup and warning ring");
     Require((game.Save.tipsSeen&1)==0,"The old hardcoded tutorial was not raised");
     ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/verdant-real-windup.png"));
     captured=true;
     return;
    }
    if(!parried){
     if(!warning||!guard.Telegraphing)throw new InvalidOperationException("The warning ended before the parry sample");
     if(warning.Progress<.84f)return;
     typeof(Hero).GetMethod("Parry",Private).Invoke(game.Player,null);
     parried=true;
     return;
    }
    if(game.Save.lifetimeParries==parries)return;
    Require(game.Player.Health==health&&game.Player.CounterReady,"The existing parry prevents damage and opens the counter");
    Require(!CueActive(game),"The parry cue clears as soon as the guard leaves windup");
    Require(!game.GateOpen(),"A successful parry alone does not unlock the shrine gate");
    Finish("PASS Verdant combat cue",0);
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message,1);}
  }

  static void CheckBindings(RealmGame game){
   var device=typeof(InputBindings).GetProperty("ActiveDevice");
   var previous=InputBindings.ActiveDevice;
   try{
    device.SetValue(null,InputDeviceKind.Keyboard);
    InputBindings.Rebind(game.Save,GameAction.Parry,KeyCode.P);
    Require(Prompt(game).Contains("[P]"),"The cue shows the rebound key");
    device.SetValue(null,InputDeviceKind.Xbox);
    Require(Prompt(game).Contains("[LB]"),"The cue shows the controller binding");
    device.SetValue(null,InputDeviceKind.Touch);
    Require(Prompt(game)=="Tap Parry just before impact.","The cue names the touch action");
    device.SetValue(null,InputDeviceKind.Xbox);
    GameLanguage.SetArabic(true,false);
    string arabic=Prompt(game);
    Require(GameLanguage.ContainsArabic(arabic)&&arabic.Contains("[LB]"),"Arabic text preserves the controller glyph");
   }finally{
    GameLanguage.SetArabic(false,false);
    InputBindings.Rebind(game.Save,GameAction.Parry,KeyCode.L);
    device.SetValue(null,previous);
   }
  }

  static bool CueActive(RealmGame game)=>(bool)Cue.Invoke(game,null);
  static string Prompt(RealmGame game)=>(string)Instruction.Invoke(game,new object[]{GameAction.Parry});
  static void Require(bool condition,string message){
   if(!condition)throw new InvalidOperationException(message);
   Write("PASS "+message);
  }
  static void Write(string line)=>File.AppendAllText(Report,line+Environment.NewLine);
  static void Finish(string message,int code){
   if(hudRecorder.Valid){
    var samples=hudRecorder.ToArray().Where(sample=>sample.Value>0).Select(sample=>sample.Value).OrderBy(value=>value).ToArray();
    if(samples.Length>0)Write($"HUD repaint around the windup: n={samples.Length}, median={samples[samples.Length/2]/1000d:F1} us, p95={samples[Mathf.CeilToInt(samples.Length*.95f)-1]/1000d:F1} us");
    hudRecorder.Dispose();
   }
   Write(message);
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Session,false);
   EditorApplication.update-=Tick;
   if(Application.isBatchMode)EditorApplication.Exit(code);
   else EditorApplication.ExitPlaymode();
  }
 }
}
