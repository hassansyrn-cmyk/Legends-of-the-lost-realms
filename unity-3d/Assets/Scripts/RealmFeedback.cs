using UnityEngine;
namespace LostRealms {
 // Reward feedback (ideas from the open world's OpenWorldRewardPresentation / OpenWorldUiMotion, redrawn in IMGUI):
 //  - Chapter-clear stars land one by one with a scale overshoot and a rising chime instead of appearing at once.
 //  - The HUD coin and gem counters pop (scale + warm flash) on every pickup.
 // Unscaled time; instant under -realmTest so captures and checks stay deterministic. RewardMotion=false = off.
 public partial class RealmGame {
  public static bool RewardMotion=true;
  float completedAt;int starsRevealed;
  int seenCoins=-1,seenGems=-1;float coinPopAt=-9f,gemPopAt=-9f;
  void BeginStarReveal(){completedAt=Time.unscaledTime;starsRevealed=0;}
  // Draws star index s of the clear screen; returns false while it has not landed yet.
  void DrawRevealedStar(Rect r,int s){
   if(!RewardMotion||Testing){GUI.DrawTexture(r,iconStar,ScaleMode.ScaleToFit);return;}
   float t=Time.unscaledTime-completedAt-.35f-s*.34f;if(t<0f)return;
   if(s>=starsRevealed&&Event.current.type==EventType.Repaint){starsRevealed=s+1;if(Audio)Audio.Play("gem",.9f,1f+.14f*s);}
   float k=Mathf.Clamp01(t/.32f);
   // Overshoot ease (back-out): lands big, settles to 1.
   float scale=1f+2.2f*Mathf.Pow(k-1f,3)+1.2f*Mathf.Pow(k-1f,2);scale=Mathf.Max(.01f,scale);
   var m=GUI.matrix;var c=GUI.color;GUI.color=new Color(1f,1f,1f,Mathf.Clamp01(k*2f));
   GUIUtility.ScaleAroundPivot(Vector2.one*scale,r.center);
   GUI.DrawTexture(r,iconStar,ScaleMode.ScaleToFit);
   GUI.matrix=m;GUI.color=c;
   // A soft glint ring as it lands.
   if(k<1f&&Event.current.type==EventType.Repaint){float g=1f-k;var gr=new Rect(r.center.x-r.width*(.6f+k*.6f),r.center.y-r.height*(.6f+k*.6f),r.width*(1.2f+k*1.2f),r.height*(1.2f+k*1.2f));
    GUI.DrawTexture(gr,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,new Color(1f,.86f,.45f,.45f*g),new Vector4(2f,2f,2f,2f),new Vector4(gr.width*.5f,gr.width*.5f,gr.width*.5f,gr.width*.5f));}
  }
  // Pops a HUD counter when its value changes: call around the counter's Text with the value it shows.
  float CounterPop(int value,ref int seen,ref float popAt){
   if(seen<0||value<seen)seen=value;
   if(value>seen){seen=value;popAt=Time.unscaledTime;}
   if(!RewardMotion)return 0f;
   float t=(Time.unscaledTime-popAt)/.35f;return t>=1f||t<0f?0f:Mathf.Sin(t*Mathf.PI)*(1f-t*.4f);
  }
  void PopText(float x,float y,float w,float h,string text,GUIStyle style,float pop){
   if(pop<=.001f){Text(x,y,w,h,text,style);return;}
   var m=GUI.matrix;var c=GUI.color;var r=new Rect(x,y,w,h);
   GUIUtility.ScaleAroundPivot(Vector2.one*(1f+.35f*pop),new Vector2(r.x+12f,r.center.y));
   GUI.color=Color.Lerp(Color.white,new Color(1f,.85f,.4f),pop);
   Text(x,y,w,h,text,style);
   GUI.matrix=m;GUI.color=c;
  }
 }
}
