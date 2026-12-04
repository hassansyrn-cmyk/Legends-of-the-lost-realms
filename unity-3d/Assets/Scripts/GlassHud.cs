using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // Glass touch HUD, ported from the open-world game (OpenWorldMobileHudGlass + the SDF glyph kit in
 // OpenWorldUITheme): a dark see-through disc, one thin warm-white rim, one white icon, no painted art and no
 // caption. The attack keeps a gold ring, SPELL/POWER wear the element colour when there is energy for them
 // and go grey when not, a pressed button lights up and its icon dips, and after 4 s without a touch, out of
 // a fight, the controls ease to 70 % opacity.
 //
 // Drawing only. Input stays in TouchRouter (its ActionRects remain the single source of truth for hit
 // areas); circles are drawn round at each rect's centre with the rect's height, so on wide phones they are
 // no longer stretched into ellipses by the 1280x720 IMGUI matrix. The project has no uGUI package, so this
 // renders with GUI.DrawTexture from textures generated once at startup (12 small textures, ~200 KB).
 public static class GlassHud {
  public static bool On=true; // false = the painted Legends buttons (RealmGame keeps that path as the fallback)
  public static readonly Color Fill=new Color(.03f,.05f,.08f,.36f),FillLit=new Color(1f,.96f,.88f,.3f),
   Rim=new Color(1f,.95f,.84f,.62f),Icon=new Color(1f,.98f,.94f,.96f),IconDim=new Color(.78f,.8f,.84f,.55f),
   Gold=new Color(1f,.8f,.38f,.9f);
  public const float IdleDimAfter=4f,IdleDimFactor=.7f;
  static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
  static float lastUse=-100f,alpha=1f,combatUntil=-100f,nextFoeScan;
  public static float CustomOpacity=1f;
  public static float Alpha=>alpha*Mathf.Clamp(CustomOpacity,.35f,1f);

  public static void NoteUse(){lastUse=Time.unscaledTime;}
  public static bool Ready{get{if(!On)return false;try{return Tex("circle")&&Tex("ringThin");}catch{On=false;return false;}}}

  // Once per frame from RealmGame.Update: ease the controls between full and the calm dim.
  public static void Tick(RealmGame g){
   float now=Time.unscaledTime;
   if(g.Player&&now>=nextFoeScan){
    nextFoeScan=now+.25f;Vector3 p=g.Player.transform.position;
    for(int i=0;i<g.Enemies.Count;i++){var e=g.Enemies[i];if(e&&e.Health>0&&(e.transform.position-p).sqrMagnitude<22f*22f){combatUntil=now+3f;break;}}
   }
   bool calm=now-lastUse>IdleDimAfter&&now>combatUntil;
   float target=calm?IdleDimFactor:1f;
   alpha=Mathf.MoveTowards(alpha,target,Time.unscaledDeltaTime*(target>alpha?6f:1.1f));
  }

  // Map a 1280x720 virtual rect to a round screen-pixel square inside ResponsiveUi safe-area (GUI.matrix must be identity).
  static Rect Round(Rect v,float scale=1f){
   float sc=ResponsiveUi.Scale;
   float d=v.height*sc*scale;
   Vector2 c=new Vector2(ResponsiveUi.OffsetX+v.center.x*sc,ResponsiveUi.OffsetY+v.center.y*sc);
   return new Rect(c.x-d*.5f,c.y-d*.5f,d,d);
  }

  public static void Button(Rect virtualRect,string glyph,bool pressed,Color? iconColor=null,float iconScale=.5f,bool goldRing=false){
   var saved=GUI.matrix;var savedColor=GUI.color;GUI.matrix=Matrix4x4.identity;
   Rect r=Round(virtualRect);
   if(pressed){float pad=r.width*.035f;r=new Rect(r.x+pad,r.y+pad,r.width-pad*2,r.height-pad*2);}
   Draw(r,"circle",pressed?FillLit:Fill);
   Draw(r,"ringThin",goldRing?Gold:Rim);
   if(goldRing){var inner=Inset(r,.12f);Draw(inner,"ringThin",new Color(Gold.r,Gold.g,Gold.b,pressed?.75f:.28f));}
   if(!string.IsNullOrEmpty(glyph)){
    float s=iconScale*(pressed?.9f:1f);
    Draw(Inset(r,(1f-s)*.5f),glyph,iconColor??Icon);
   }
   GUI.matrix=saved;GUI.color=savedColor;
  }

  // REALM BURST gauge (Round 12): a ring of beads around a round button, filled clockwise from the top;
  // pulses gold with an outer halo when the burst is ready.
  public static void GaugeRing(Rect virtualRect,float fraction,Color color,bool ready){
   var saved=GUI.matrix;var savedColor=GUI.color;GUI.matrix=Matrix4x4.identity;
   Rect r=Round(virtualRect);float rad=r.width*.56f;Vector2 c=r.center;
   const int n=30;float dot=Mathf.Max(3f,r.width*.075f);float pulse=.6f+.4f*Mathf.Sin(Time.unscaledTime*6.5f);
   for(int i=0;i<n;i++){
    float k=(i+.5f)/n;bool on=ready||k<=fraction;float a=-Mathf.PI*.5f+k*Mathf.PI*2f;
    Vector2 p=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rad;
    Color col=!on?new Color(1f,1f,1f,.13f):ready?new Color(Gold.r,Gold.g,Gold.b,pulse):new Color(color.r,color.g,color.b,.9f);
    Draw(new Rect(p.x-dot*.5f,p.y-dot*.5f,dot,dot),"circle",col);
   }
   if(ready){var halo=new Rect(r.x-r.width*.2f,r.y-r.height*.2f,r.width*1.4f,r.height*1.4f);Draw(halo,"ringThin",new Color(Gold.r,Gold.g,Gold.b,.35f+.45f*pulse));}
   GUI.matrix=saved;GUI.color=savedColor;
  }

  // The stick: a see-through ring, a faint inner ring and a soft knob with a white rim.
  public static void Stick(Vector2 virtualCenter,float virtualRadius,Vector2 move,float travel){
   var saved=GUI.matrix;var savedColor=GUI.color;GUI.matrix=Matrix4x4.identity;
   var baseRect=Round(new Rect(virtualCenter.x-virtualRadius,virtualCenter.y-virtualRadius,virtualRadius*2,virtualRadius*2));
   Draw(baseRect,"circle",new Color(.03f,.05f,.08f,.26f));
   Draw(baseRect,"ringThin",new Color(1f,.95f,.84f,.5f));
   Draw(Inset(baseRect,.25f),"ringThin",new Color(1f,.95f,.84f,.16f));
   float px=baseRect.width/(virtualRadius*2);float knob=baseRect.width*.34f;
   Vector2 c=baseRect.center+new Vector2(move.x,-move.y)*travel*px;
   var k=new Rect(c.x-knob*.5f,c.y-knob*.5f,knob,knob);
   Draw(k,"circle",new Color(1f,.97f,.9f,.42f));Draw(k,"ringThin",new Color(1f,1f,1f,.85f));
   GUI.matrix=saved;GUI.color=savedColor;
  }

  // A small round glass icon button (top-right PAUSE). Hit area = the virtual rect, as before.
  public static bool IconButton(Rect virtualRect,string glyph){
   bool hover=virtualRect.Contains(Event.current.mousePosition);
   var saved=GUI.matrix;var savedColor=GUI.color;GUI.matrix=Matrix4x4.identity;
   float a=alpha;alpha=1f; // the menu button never dims
   Rect r=Round(virtualRect);
   Draw(r,"circle",hover?FillLit:new Color(.03f,.05f,.08f,.5f));Draw(r,"ringThin",Rim);Draw(Inset(r,.25f),glyph,Icon);
   alpha=a;GUI.matrix=saved;GUI.color=savedColor;
   return GUI.Button(virtualRect,GUIContent.none,GUIStyle.none);
  }

  // ---- top HUD (glass panels, meters, pills): drawn in the 1280x720 virtual space, GUI.matrix untouched ----
  public static readonly Color PanelFill=new Color(.03f,.05f,.08f,.64f),PanelRim=new Color(1f,.95f,.84f,.4f),Track=new Color(0f,0f,0f,.45f);
  static void Rounded(Rect r,Color c,float radius,float border=0f){
   radius=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);if(r.width<=.5f||r.height<=.5f)return;
   GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,c,new Vector4(border,border,border,border),new Vector4(radius,radius,radius,radius));
  }
  public static void Panel(Rect r,float radius=14f,bool lit=false){
   var saved=GUI.color;GUI.color=Color.white;
   Rounded(r,lit?new Color(.1f,.12f,.15f,.66f):PanelFill,radius);Rounded(r,PanelRim,radius,1.2f);
   GUI.color=saved;
  }
  public static void Meter(Rect r,float fraction,Color fill,float lag=0f){
   var saved=GUI.color;GUI.color=Color.white;float h=r.height;
   Rounded(r,Track,h*.5f);
   Rect inner=new Rect(r.x+2,r.y+2,r.width-4,r.height-4);
   if(lag>fraction)Rounded(new Rect(inner.x,inner.y,inner.width*Mathf.Clamp01(lag),inner.height),new Color(1f,.64f,.3f,.7f),inner.height*.5f);
   Rounded(new Rect(inner.x,inner.y,inner.width*Mathf.Clamp01(fraction),inner.height),fill,inner.height*.5f);
   Rounded(r,new Color(1f,.95f,.84f,.28f),h*.5f,1f);
   GUI.color=saved;
  }
  // Rounded glass frame for a portrait.
  public static void Frame(Rect r){var saved=GUI.color;GUI.color=Color.white;Rounded(r,new Color(1f,.95f,.84f,.55f),10f,1.5f);GUI.color=saved;}

  static Rect Inset(Rect r,float f){float d=r.width*f;return new Rect(r.x+d,r.y+d,r.width-d*2,r.height-d*2);}
  static void Draw(Rect r,string kind,Color c){
   var t=Tex(kind);if(!t)return;
   c.a*=alpha*Mathf.Clamp(CustomOpacity,.35f,1f);GUI.color=c;GUI.DrawTexture(r,t,ScaleMode.ScaleToFit,true);
  }

  // ---- SDF glyph kit (from OpenWorldUITheme.BuildShape / Distance) ----
  static Texture2D Tex(string kind){
   if(textures.TryGetValue(kind,out var t)&&t)return t;
   int size=kind=="circle"||kind.StartsWith("ring")?192:128;
   t=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Glass_"+kind,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,hideFlags=HideFlags.DontUnloadUnusedAsset};
   var px=new Color32[size*size];float scale=size*.5f;
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    // IMGUI draws textures with v=0 at the bottom, same as the open-world sprites.
    var p=new Vector2((x+.5f)/scale-1f,(y+.5f)/scale-1f);
    float a=Mathf.Clamp01(.5f-Distance(kind,p)*scale);
    px[y*size+x]=new Color32(255,255,255,(byte)(a*255f));
   }
   t.SetPixels32(px);t.Apply(false,true);textures[kind]=t;return t;
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){textures.Clear();lastUse=-100f;alpha=1f;combatUntil=-100f;nextFoeScan=0;}

  static float Distance(string kind,Vector2 p){
   float ang=Mathf.Atan2(p.y,p.x),len=p.magnitude;
   switch(kind){
    case "circle":return len-.98f;
    case "ringThin":return Mathf.Abs(len-.955f)-.028f;
    case "g_sword":{
      Vector2 d=new Vector2(.7071f,.7071f),n=new Vector2(-.7071f,.7071f);
      Vector2 b0=d*-.3f,tip=d*.86f;
      float blade=Poly(p,new[]{b0+n*.12f,tip-d*.22f+n*.12f,tip,tip-d*.22f-n*.12f,b0-n*.12f});
      blade=Mathf.Max(blade,-Seg(p,d*-.18f,d*.5f,.025f));
      Vector2 g=d*-.36f;
      float guard=Seg(p,g+n*.36f,g-n*.36f,.075f),grip=Seg(p,d*-.42f,d*-.7f,.07f),pommel=(p-d*-.82f).magnitude-.11f;
      return Mathf.Min(Mathf.Min(blade,guard),Mathf.Min(grip,pommel));
     }
    case "g_dash":{
      float d=Seg(p,new Vector2(-.08f,.5f),new Vector2(.34f,0f),.1f);
      d=Mathf.Min(d,Seg(p,new Vector2(.34f,0f),new Vector2(-.08f,-.5f),.1f));
      d=Mathf.Min(d,Seg(p,new Vector2(.3f,.5f),new Vector2(.72f,0f),.1f));
      d=Mathf.Min(d,Seg(p,new Vector2(.72f,0f),new Vector2(.3f,-.5f),.1f));
      d=Mathf.Min(d,Seg(p,new Vector2(-.86f,.3f),new Vector2(-.4f,.3f),.065f));
      d=Mathf.Min(d,Seg(p,new Vector2(-.96f,0f),new Vector2(-.3f,0f),.065f));
      return Mathf.Min(d,Seg(p,new Vector2(-.86f,-.3f),new Vector2(-.4f,-.3f),.065f));
     }
    case "g_jump":{
      float d=Seg(p,new Vector2(-.46f,.14f),new Vector2(0f,.64f),.1f);
      d=Mathf.Min(d,Seg(p,new Vector2(0f,.64f),new Vector2(.46f,.14f),.1f));
      d=Mathf.Min(d,Seg(p,new Vector2(0f,.56f),new Vector2(0f,-.3f),.09f));
      return Mathf.Min(d,Seg(p,new Vector2(-.62f,-.68f),new Vector2(.62f,-.68f),.075f));
     }
    case "g_shield":{
      float s=Poly(p,new[]{new Vector2(-.62f,.64f),new Vector2(0f,.82f),new Vector2(.62f,.64f),new Vector2(.58f,.02f),new Vector2(0f,-.88f),new Vector2(-.58f,.02f)});
      float d=Mathf.Abs(s)-.075f;
      d=Mathf.Min(d,Seg(p,new Vector2(0f,.6f),new Vector2(0f,-.62f),.07f));
      return Mathf.Min(d,Seg(p,new Vector2(-.42f,.18f),new Vector2(.42f,.18f),.07f));
     }
    case "g_spark":return Mathf.Min(Sparkle(p-new Vector2(-.1f,-.1f),.8f),Sparkle(p-new Vector2(.56f,.56f),.3f));
    case "g_burst":{
      float k=Mathf.Cos(4f*ang);
      float r=.26f+.66f*Mathf.Pow(Mathf.Max(0f,k),10f)+.36f*Mathf.Pow(Mathf.Max(0f,-k),10f);
      return (len-r)*.6f;
     }
    case "g_flame":{
      float body=(p-new Vector2(0f,-.32f)).magnitude-.44f;
      float tip=Poly(p,new[]{new Vector2(-.4f,-.16f),new Vector2(.42f,-.16f),new Vector2(.08f,.9f)});
      float inner=Mathf.Min((p-new Vector2(.02f,-.42f)).magnitude-.17f,Poly(p,new[]{new Vector2(-.15f,-.38f),new Vector2(.17f,-.38f),new Vector2(.04f,.02f)}));
      return Mathf.Max(Mathf.Min(body,tip),-inner);
     }
    case "g_frost":{
      float d=9f;
      for(int i=0;i<6;i++){
       float a=i*60f*Mathf.Deg2Rad+Mathf.PI*.5f;var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
       d=Mathf.Min(d,Seg(p,Vector2.zero,dir*.86f,.065f));
       var m=dir*.52f;var l=new Vector2(Mathf.Cos(a+.75f),Mathf.Sin(a+.75f))*.26f;var rr=new Vector2(Mathf.Cos(a-.75f),Mathf.Sin(a-.75f))*.26f;
       d=Mathf.Min(d,Mathf.Min(Seg(p,m,m+l,.055f),Seg(p,m,m+rr,.055f)));
      }
      return d;
     }
    case "g_gale":{
      float d=Seg(p,new Vector2(-.82f,.36f),new Vector2(.22f,.36f),.07f);
      d=Mathf.Min(d,Arc(p,new Vector2(.22f,.56f),.2f,.07f,-90f,180f));
      d=Mathf.Min(d,Seg(p,new Vector2(-.62f,0f),new Vector2(.7f,0f),.07f));
      d=Mathf.Min(d,Seg(p,new Vector2(-.82f,-.36f),new Vector2(.12f,-.36f),.07f));
      return Mathf.Min(d,Arc(p,new Vector2(.12f,-.56f),.2f,.07f,-180f,90f));
     }
    case "g_pause":return Mathf.Min(Seg(p,new Vector2(-.3f,-.55f),new Vector2(-.3f,.55f),.12f),Seg(p,new Vector2(.3f,-.55f),new Vector2(.3f,.55f),.12f));
    case "g_grapple":{
      float tip=Poly(p,new[]{new Vector2(.42f,.82f),new Vector2(.82f,.42f),new Vector2(.18f,.18f)});
      float shaft=Seg(p,new Vector2(-.72f,-.72f),new Vector2(.32f,.32f),.09f);
      float ring=Mathf.Abs((p-new Vector2(-.54f,-.54f)).magnitude-.22f)-.07f;
      return Mathf.Min(tip,Mathf.Min(shaft,ring));
     }
    case "g_lock":{
      float ring=Mathf.Abs(len-.66f)-.07f;
      float c=Mathf.Min(Seg(p,new Vector2(-.86f,0f),new Vector2(-.42f,0f),.07f),Seg(p,new Vector2(.42f,0f),new Vector2(.86f,0f),.07f));
      c=Mathf.Min(c,Mathf.Min(Seg(p,new Vector2(0f,-.86f),new Vector2(0f,-.42f),.07f),Seg(p,new Vector2(0f,.42f),new Vector2(0f,.86f),.07f)));
      return Mathf.Min(Mathf.Min(ring,c),len-.18f);
     }
    default:return 1f;
   }
  }
  static float Sparkle(Vector2 p,float r){float s=Mathf.Sqrt(Mathf.Abs(p.x))+Mathf.Sqrt(Mathf.Abs(p.y));return (s*s-r)*.42f;}
  static float Seg(Vector2 p,Vector2 a,Vector2 b,float w){Vector2 pa=p-a,ba=b-a;float h=Mathf.Clamp01(Vector2.Dot(pa,ba)/Mathf.Max(1e-6f,Vector2.Dot(ba,ba)));return (pa-ba*h).magnitude-w;}
  static float Arc(Vector2 p,Vector2 c,float r,float w,float a0,float a1){
   var q=p-c;float a=Mathf.Atan2(q.y,q.x)*Mathf.Rad2Deg;float mid=(a0+a1)*.5f,half=(a1-a0)*.5f;
   if(Mathf.Abs(Mathf.DeltaAngle(mid,a))<=half)return Mathf.Abs(q.magnitude-r)-w;
   var e0=c+new Vector2(Mathf.Cos(a0*Mathf.Deg2Rad),Mathf.Sin(a0*Mathf.Deg2Rad))*r;var e1=c+new Vector2(Mathf.Cos(a1*Mathf.Deg2Rad),Mathf.Sin(a1*Mathf.Deg2Rad))*r;
   return Mathf.Min((p-e0).magnitude,(p-e1).magnitude)-w;
  }
  static float Poly(Vector2 p,Vector2[] v){
   float d=Vector2.Dot(p-v[0],p-v[0]),s=1f;
   for(int i=0,j=v.Length-1;i<v.Length;j=i,i++){
    Vector2 e=v[j]-v[i],w=p-v[i];Vector2 b=w-e*Mathf.Clamp01(Vector2.Dot(w,e)/Vector2.Dot(e,e));
    d=Mathf.Min(d,Vector2.Dot(b,b));bool c1=p.y>=v[i].y,c2=p.y<v[j].y,c3=e.x*w.y>e.y*w.x;
    if((c1&&c2&&c3)||(!c1&&!c2&&!c3))s=-s;
   }
   return s*Mathf.Sqrt(d);
  }
 }
}
