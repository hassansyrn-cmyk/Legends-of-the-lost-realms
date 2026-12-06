using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class VerdantCacheProbe {
  const string Key="LostRealms.VerdantCacheProbe";
  const string Log="Logs/phase1-verdant-cache.txt";
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Target=typeof(RealmGame).GetMethod("TryGetVerdantCache",Private);
  static readonly FieldInfo Map=typeof(RealmGame).GetField("fieldMap",Private);
  static int step,coins,gems;
  static double next,deadline;
  static bool oldArabic;

  static VerdantCacheProbe(){
   if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;
  }

  [MenuItem("Lost Realms/Probes/Verdant Optional Cache")]
  public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Log,"Verdant Crossing / optional cache / Unity Play Mode\n");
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
   if(deadline==0)deadline=now+45;
   if(now>deadline){Finish("FAIL timed out in step "+step);return;}
   if(now<next)return;
   try{
    var adventure=game.Adventure;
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
      Require(!Cache(game,"Crossing",out _),"The optional marker waits until after the shrine");
      game.Adventure.Nodes[0].Completed=true;
      Require(game.GateOpen()&&!game.Adventure.RewardClaimed,"The gate is available without the cache");
      Require(Cache(game,"Gate",out var target)&&target==game.Adventure.SecretPosition,"The cache marker targets the authored reward");
      game.Player.Warp(game.World.Route[4]+Vector3.up*.08f);
      game.ActivateCheckpoint(game.World.Route[4]);
      step=1;
      next=EditorApplication.timeSinceStartup+.7;
      break;
     case 1:
      Capture("verdant-cache-approach.png");
      step=2;
      next=now+.2;
      break;
     case 2:
      Map.SetValue(game,true);
      GameLanguage.SetArabic(true,false);
      Require(GameLanguage.ContainsArabic(GameLanguage.Translate("Explorer’s Cache")),"The optional map label resolves in Arabic");
      Capture("verdant-cache-map-ar.png");
      step=3;
      next=now+.25;
      break;
     case 3:
      Map.SetValue(game,false);
      coins=game.Coins;
      gems=game.Gems;
      game.Player.Warp(adventure.SecretPosition+Vector3.up*.07f);
      step=4;
      break;
     case 4:
      if(!adventure.RewardClaimed)return;
      Require(game.Coins==coins+adventure.GoldReward&&game.Gems==gems+adventure.GemReward,"The original cache dwell awards its gold and gems");
      Require(!Cache(game,"Gate",out _),"Claiming the reward removes the optional marker");
      game.Respawn();
      game.Player.Warp(adventure.SecretPosition+Vector3.up*.07f);
      next=now+1.4;
      step=5;
      break;
     case 5:
      Require(!Cache(game,"Gate",out _)&&game.Coins==coins+adventure.GoldReward&&game.Gems==gems+adventure.GemReward,
       "Checkpoint retry neither restores the marker nor duplicates the reward");
      Finish("PASS Verdant cache");
      break;
    }
   }catch(Exception error){Finish("FAIL "+error.GetBaseException().Message);}
  }

  static bool Cache(RealmGame game,string name,out Vector3 position){
   object[] args={Enum.Parse(Target.GetParameters()[0].ParameterType,name),Vector3.zero};
   bool visible=(bool)Target.Invoke(game,args);
   position=(Vector3)args[1];
   return visible;
  }
  static void Capture(string name)=>ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/"+name));
  static void Require(bool condition,string text){
   if(!condition)throw new InvalidOperationException(text);
   Write("PASS "+text);
  }
  static void Write(string text)=>File.AppendAllText(Log,text+Environment.NewLine);
  static void Finish(string result){
   Write(result);
   GameLanguage.SetArabic(oldArabic,false);
   SessionState.SetBool(Key,false);
   EditorApplication.update-=Tick;
   EditorApplication.ExitPlaymode();
  }
 }
}
