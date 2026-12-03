using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Motion set V2 (Round 12): Aster's open-world motion library, copied from the sister project's Phase 1
 // motion baker output (Resources/Animations/AsterMotion). The Aster model FBX and prefab are byte-identical
 // in both projects, so the humanoid clips and their side-car data apply unchanged. Every RootT curve in
 // these clips is constant 0 (the same root flattening as the original Phase 1 set), so the walk-glitch fix
 // still holds; the side-car's body-height curve puts crouches and landings back on the ground instead.
 // The original 28 clips in Animations/Aster stay untouched and remain the fallback:
 // CharacterVisual.MotionV2=false restores them exactly.
 [Serializable] public sealed class MotionClipMeta {
  public string state;
  public string source;
  public float length;
  public bool loop;
  public float stride;      // planted-foot speed (m/s) of a locomotion cycle at playback rate 1
  public float plant=-1f;   // normalised time the left foot plants (keeps walk/run in phase)
  public float strideNorm;
  public float[] strikes;   // impact frames, seconds
  public float[] height;    // body height offset (m) sampled at Rate; empty = none
 }
 [Serializable] public sealed class MotionMetaFile {public int version;public MotionClipMeta[] clips;}

 public static class AsterMotion {
  public const string Folder="Animations/AsterMotion";
  public const float Rate=30f;
  // Every state the V2 driver can play. Missing files are skipped (Available needs only the core set).
  public static readonly string[] States={
   "idle","idle_2","idle_to2","idle_from2","walk","run","sprint","dash","jump","double_jump","fall","land","land_hard",
   "attack_1","attack_2","attack_3","attack_4","charged","chop_1","chop_2","chop_3","chop_4","charged_chop",
   "spear_1","spear_2","spear_3","spear_4","charged_spear","unarmed_1","unarmed_2","unarmed_3","unarmed_4","charged_unarmed",
   "block","cast","cast_ember","cast_frost","cast_gale","burst","dodge","roll","hit","hit_2","hit_3","hit_4","hit_5",
   "death","knockdown","getup","combat_idle","combat_idle_1h","combat_idle_2h","combat_idle_polearm"
  };
  static readonly string[] Core={"idle","walk","run","jump","attack_1","attack_2","attack_3","attack_4","charged","roll","hit","death"};
  static Dictionary<string,AnimationClip> clips;
  static Dictionary<string,MotionClipMeta> meta;
  static bool loaded,available;
  public static bool Available{get{Load();return available;}}
  public static int ClipCount{get{Load();return clips.Count;}}
  static void Load(){
   if(loaded)return;loaded=true;
   clips=new Dictionary<string,AnimationClip>();meta=new Dictionary<string,MotionClipMeta>();
   foreach(var s in States){var c=Resources.Load<AnimationClip>(Folder+"/"+s);if(c)clips[s]=c;}
   var text=Resources.Load<TextAsset>(Folder+"/motion_meta");
   if(text){
    try{var file=JsonUtility.FromJson<MotionMetaFile>(text.text);if(file!=null&&file.clips!=null)foreach(var c in file.clips)if(c!=null&&!string.IsNullOrEmpty(c.state))meta[c.state]=c;}
    catch(Exception e){Debug.LogWarning("[AsterMotion] meta unreadable: "+e.Message);}
   }
   available=true;foreach(var s in Core)if(!clips.ContainsKey(s)){available=false;Debug.LogWarning("[AsterMotion] missing core state "+s+": using the original Phase 1 set");break;}
  }
  public static AnimationClip Clip(string state){Load();return state!=null&&clips.TryGetValue(state,out var c)?c:null;}
  public static MotionClipMeta Meta(string state){Load();return state!=null&&meta.TryGetValue(state,out var m)?m:null;}
  // The styled clip for a logical state: attack_N + chop = chop_N, charged + spear = charged_spear, ...
  public static string Styled(string state,string style){
   if(string.IsNullOrEmpty(style)||style=="slash")return state;
   if(state.StartsWith("attack_",StringComparison.Ordinal)){string s=style+"_"+state.Substring(7);return Clip(s)?s:state;}
   if(state=="charged"){string s="charged_"+style;return Clip(s)?s:state;}
   return state;
  }
  public static float Length(string clipState){var c=Clip(clipState);return c?c.length:0f;}
  static readonly float[] NoStrikes=new float[0];
  public static float[] Strikes(string clipState){var m=Meta(clipState);return m!=null&&m.strikes!=null?m.strikes:NoStrikes;}
  // First baked impact frame at or after the start offset (seconds at playback rate 1).
  public static float FirstStrike(string clipState,float start){
   var strikes=Strikes(clipState);
   foreach(var s in strikes)if(s>=start+.06f)return s;
   float len=Length(clipState);
   return Mathf.Max(start+.12f,strikes.Length>0?strikes[strikes.Length-1]:len*.4f);
  }
  public static float Height(MotionClipMeta c,float t,bool loop){
   if(c==null||c.height==null||c.height.Length==0)return 0f;
   float len=Mathf.Max(.01f,c.length);
   t=loop?Mathf.Repeat(t,len):Mathf.Clamp(t,0f,len);
   float f=t*Rate;int i=Mathf.Clamp(Mathf.FloorToInt(f),0,c.height.Length-1);
   int j=loop?(i+1)%c.height.Length:Mathf.Min(c.height.Length-1,i+1);
   return Mathf.Lerp(c.height[i],c.height[j],f-Mathf.Floor(f));
  }
 }
}
