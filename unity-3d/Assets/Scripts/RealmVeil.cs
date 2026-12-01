using UnityEngine;
namespace LostRealms {
 // Ink veil that hides a jump of place, ported from the open world's OpenWorldTransition (deep navy ink).
 //  - Reveal(): called on the frame of a warp (chapter load, checkpoint respawn). The screen is covered on that
 //    frame and opens over ~0.5 s, so the world never pops in. Gameplay is never delayed: warps still happen at once.
 //  - Dip(seconds): darkens ahead of a known jump; a later Reveal opens it again.
 // Unscaled time (works while paused), drawn on top of every IMGUI layer (GUI.depth), never eats input.
 // RealmVeil.Enabled=false restores the old hard cuts.
 public sealed class RealmVeil:MonoBehaviour {
  public static bool Enabled=true;
  public static int Reveals{get;private set;}
  public static float Alpha=>inst?inst.alpha:0f;
  static readonly Color Ink=new Color(.012f,.027f,.05f,1f);
  static RealmVeil inst;
  float alpha,from,to,start,duration;
  static RealmVeil Ensure(){
   if(inst)return inst;
   var go=new GameObject("Transition veil");DontDestroyOnLoad(go);
   inst=go.AddComponent<RealmVeil>();inst.useGUILayout=false;return inst;
  }
  public static void Reveal(float hold=.12f,float fade=.48f){
   if(!Enabled||RealmGame.Testing)return;
   var v=Ensure();Reveals++;v.alpha=1f;v.Fade(1f,0f,fade,Time.unscaledTime+hold);
  }
  public static void Dip(float seconds){
   if(!Enabled||RealmGame.Testing)return;
   var v=Ensure();v.Fade(v.alpha,1f,seconds,Time.unscaledTime);
  }
  void Fade(float a,float b,float d,float at){from=a;to=b;duration=Mathf.Max(.01f,d);start=at;enabled=true;}
  void Update(){
   float now=Time.unscaledTime;if(now<start)return;
   float k=Mathf.Clamp01((now-start)/duration);
   alpha=Mathf.Lerp(from,to,k*k*(3f-2f*k));
   if(k>=1f&&alpha<=.001f)enabled=false;
  }
  void OnGUI(){
   GUI.depth=-1000;
   if(alpha<=.001f||Event.current.type!=EventType.Repaint)return;
   var c=GUI.color;GUI.color=new Color(Ink.r,Ink.g,Ink.b,alpha);
   GUI.DrawTexture(new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height),Texture2D.whiteTexture);
   GUI.color=c;
  }
  void OnDestroy(){if(inst==this)inst=null;}
 }
}
