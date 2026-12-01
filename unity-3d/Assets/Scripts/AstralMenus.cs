using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // "Astral Sanctum" menu theme, ported from Antigravity's design in the open-world game
 // (Assets/Scripts/UI/AstralSanctum/OpenWorldAstralTheme.cs there): deep twilight-lapis boards with a fine
 // champagne-gold double border, chamfered navy tabs, a bronze "selected" tab, a cinnabar call-to-action,
 // recessed pills for currencies, the medallion rule under titles. The 17 textures in
 // Resources/UI/AstralSanctum are Antigravity's procedural (pure C#) bakes, copied unchanged.
 // The open-world theme is uGUI; this draws the same art through IMGUI 9-slicing, so every existing menu keeps
 // its logic and hit areas. AstralUI.On=false falls back to the previous Legends art.
 public static class AstralUI {
  public static bool On=true;
  public static readonly Color Veil=new Color(.024f,.042f,.078f,.86f),LapisDeep=new Color(.051f,.082f,.141f,.98f),
   GoldBright=new Color(.96f,.85f,.58f),GoldWarm=new Color(.86f,.72f,.44f),GoldHairline=new Color(.84f,.71f,.44f,.36f),
   Cyan=new Color(.38f,.84f,.96f),Cinnabar=new Color(.84f,.27f,.23f),Ivory=new Color(.96f,.95f,.91f),Silver=new Color(.76f,.82f,.9f),Muted=new Color(.54f,.61f,.72f);
  static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
  static readonly Dictionary<string,GUIStyle> slices=new Dictionary<string,GUIStyle>();
  public static Texture2D Tex(string name){
   if(textures.TryGetValue(name,out var t)&&t)return t;
   t=Resources.Load<Texture2D>("UI/AstralSanctum/"+name);textures[name]=t;return t;
  }
  public static bool Ready=>On&&Tex("sanctum_board")&&Tex("sanctum_border")&&Tex("sanctum_tab_off")&&Tex("sanctum_tab_on")&&Tex("sanctum_cta");
  // Slice borders exactly as OpenWorldAstralTheme.SliceBorderFor.
  static RectOffset Border(string name)=>name=="sanctum_board"||name=="sanctum_border"?new RectOffset(64,64,64,64)
   :name=="sanctum_card"||name=="sanctum_card_sel"||name=="sanctum_recess"?new RectOffset(22,22,22,22)
   :name=="sanctum_tab_off"||name=="sanctum_tab_on"||name=="sanctum_cta"?new RectOffset(28,28,22,22):new RectOffset(0,0,0,0);
  static GUIStyle Style(string name){
   if(slices.TryGetValue(name,out var s)&&s.normal.background)return s;
   s=new GUIStyle{border=Border(name)};s.normal.background=Tex(name);slices[name]=s;return s;
  }
  // 9-slice draw. ppu shrinks the border art like the open-world Image.pixelsPerUnitMultiplier (1.15), and grows
  // automatically so the corners never overlap on short buttons.
  public static void Slice(Rect r,string name,Color tint,float ppu=1.15f){
   if(Event.current.type!=EventType.Repaint||r.width<=1||r.height<=1)return;
   var s=Style(name);if(!s.normal.background)return;var b=s.border;
   ppu=Mathf.Max(ppu,(b.top+b.bottom)/(r.height*.9f),(b.left+b.right)/(r.width*.9f));
   var m=GUI.matrix;var c=GUI.color;GUI.color=tint;
   GUIUtility.ScaleAroundPivot(Vector2.one/ppu,r.position);
   s.Draw(new Rect(r.x,r.y,r.width*ppu,r.height*ppu),false,false,false,false);
   GUI.matrix=m;GUI.color=c;
  }
  public static void Board(Rect r){Slice(r,"sanctum_board",Color.white);Slice(r,"sanctum_border",Color.white);}
  public static void Card(Rect r,bool selected,bool dim=false){
   // The selected glow art distorts on wide, short rows: there it becomes the plain card with a gold outline.
   if(selected&&r.height<100f){Slice(r,"sanctum_card",Color.white);if(Event.current.type==EventType.Repaint)GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,GoldWarm,new Vector4(1.6f,1.6f,1.6f,1.6f),new Vector4(9f,9f,9f,9f));return;}
   Slice(r,selected?"sanctum_card_sel":"sanctum_card",dim?new Color(.7f,.7f,.7f,.85f):Color.white);
  }
  // Gold-rimmed medallion holding an icon (rank pips, completion badges).
  public static void Medallion(Rect r,Texture icon,bool lit){var m=Tex(lit?"medallion_gold":"medallion_normal");if(m)GUI.DrawTexture(r,m,ScaleMode.ScaleToFit);if(lit&&icon){float p=r.width*.22f;GUI.DrawTexture(new Rect(r.x+p,r.y+p,r.width-2*p,r.height-2*p),icon,ScaleMode.ScaleToFit);}}
  public static void Recess(Rect r){Slice(r,"sanctum_recess",Color.white);}
  public static void Rule(Rect r){var t=Tex("sanctum_rule");if(t&&Event.current.type==EventType.Repaint)GUI.DrawTexture(r,t,ScaleMode.StretchToFill,true);}
  // Faint champagne hairline that replaces the old divider art (the medallion rule sits under titles).
  static Texture2D hairline;
  public static Texture2D Hairline{get{if(hairline)return hairline;hairline=new Texture2D(256,4,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontUnloadUnusedAsset};for(int x=0;x<256;x++){float a=Mathf.Sin(Mathf.PI*x/255f)*.35f;for(int y=0;y<4;y++)hairline.SetPixel(x,y,new Color(.84f,.71f,.44f,y==1||y==2?a:0f));}hairline.Apply(false,true);return hairline;}}
  // Horizontal veil that keeps the key art readable on the left and darkens toward the menu card.
  static Texture2D fade;
  public static Texture2D Fade{get{
   if(fade)return fade;fade=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontUnloadUnusedAsset};
   for(int x=0;x<256;x++){float u=x/255f;fade.SetPixel(x,0,new Color(.024f,.042f,.078f,Mathf.Lerp(.12f,.82f,Mathf.SmoothStep(0f,1f,(u-.3f)/.45f))));}
   fade.Apply(false,true);return fade;}}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){textures.Clear();slices.Clear();}
 }
}
