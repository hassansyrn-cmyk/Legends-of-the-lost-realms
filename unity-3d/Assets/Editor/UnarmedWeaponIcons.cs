#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LostRealms {
 public static class UnarmedWeaponIcons {
  struct IconSpec {
   public string name;public Color baseCol,trimCol,glowCol;public int claws;
   public IconSpec(string n,Color b,Color t,Color g,int c){name=n;baseCol=b;trimCol=t;glowCol=g;claws=c;}
  }
  static readonly IconSpec[] Specs={
   new IconSpec("BrassFangs",new Color(.62f,.42f,.18f),new Color(.95f,.76f,.36f),new Color(1f,.82f,.35f),2),
   new IconSpec("EmberKnuckles",new Color(.24f,.18f,.16f),new Color(.75f,.32f,.14f),new Color(1f,.42f,.1f),3),
   new IconSpec("FrostCestus",new Color(.22f,.38f,.52f),new Color(.68f,.9f,1f),new Color(.25f,.88f,1f),2),
   new IconSpec("GaleTalons",new Color(.18f,.38f,.28f),new Color(.56f,.92f,.68f),new Color(.25f,1f,.62f),3),
   new IconSpec("AstralGauntlets",new Color(.22f,.18f,.44f),new Color(.68f,.56f,1f),new Color(.72f,.48f,1f),3),
   new IconSpec("TitanCaestus",new Color(.22f,.22f,.26f),new Color(.88f,.68f,.26f),new Color(1f,.72f,.2f),0)
  };

  [MenuItem("Lost Realms/Phase 1/Generate Unarmed Weapon Icons")]
  public static void Generate(){
   const int S=256;
   string folder="Assets/Resources/Weapons/Icons";
   Directory.CreateDirectory(folder);
   var tex=new Texture2D(S,S,TextureFormat.RGBA32,false);
   var px=new Color[S*S];
   foreach(var spec in Specs){
    for(int y=0;y<S;y++){
     float ny=(y/(S-1f))*2f-1f;
     for(int x=0;x<S;x++){
      float nx=(x/(S-1f))*2f-1f;
      // Rotate diagonally at ~32 deg like other weapon icons
      float ca=Mathf.Cos(-.45f),sa=Mathf.Sin(-.45f);
      float rx=nx*ca-ny*sa,ry=nx*sa+ny*ca;
      Color col=Color.clear;
      // Radial subtle backdrop glow
      float r=Mathf.Sqrt(nx*nx+ny*ny);
      if(r<.82f){
       float bg=Mathf.Pow(Mathf.Clamp01(1f-r/.82f),2.2f)*.26f;
       col=new Color(spec.glowCol.r,spec.glowCol.g,spec.glowCol.b,bg);
      }
      // Cuff / vambrace
      float dCuff=Box(new Vector2(rx,ry-(-.36f)),new Vector2(.24f,.24f),.05f);
      // Fist gauntlet body
      float dFist=Box(new Vector2(rx,ry-.02f),new Vector2(.29f,.20f),.07f);
      // Knuckle guard bar
      float dKnuckle=Box(new Vector2(rx,ry-.19f),new Vector2(.32f,.065f),.025f);
      // Rune gem inside cuff
      float dGem=Mathf.Sqrt(rx*rx+(ry+.30f)*(ry+.30f))-.07f;
      // Claws extending upward from knuckle guard
      float dClaw=1f;
      if(spec.claws>0){
       for(int c=0;c<spec.claws;c++){
        float cx=(spec.claws==1?0f:Mathf.Lerp(-.20f,.20f,c/(float)(spec.claws-1)));
        float tipY=.58f+(c==1&&spec.claws==3?.1f:0f);
        float w=Mathf.Lerp(.048f,.005f,Mathf.Clamp01((ry-.22f)/(tipY-.22f)));
        if(ry>=.18f&&ry<=tipY){
         float cd=Mathf.Abs(rx-cx)-w;
         if(cd<dClaw)dClaw=cd;
        }
       }
      }else{
       // Titan Caestus heavy piston spikes
       float dLeft=Box(new Vector2(rx+.15f,ry-.30f),new Vector2(.08f,.09f),.02f);
       float dMid=Box(new Vector2(rx,ry-.33f),new Vector2(.10f,.11f),.02f);
       float dRight=Box(new Vector2(rx-.15f,ry-.30f),new Vector2(.08f,.09f),.02f);
       dClaw=Mathf.Min(dLeft,Mathf.Min(dMid,dRight));
      }
      float shade=Mathf.Clamp01(.55f+(ry+.5f)*.35f-rx*.35f);
      if(dCuff<0f)col=Shade(spec.baseCol*.85f,spec.trimCol,shade,dCuff);
      if(dFist<0f)col=Shade(spec.baseCol,spec.trimCol,shade,dFist);
      if(dKnuckle<0f)col=Shade(spec.trimCol,Color.white,shade*.85f,dKnuckle);
      if(dClaw<0f)col=Shade(spec.trimCol*1.05f,Color.Lerp(Color.white,spec.glowCol,.45f),shade,dClaw);
      if(dGem<0f)col=Color.Lerp(spec.glowCol,Color.white,Mathf.Clamp01(-dGem/.07f));
      else if(dGem<.03f){float ring=1f-dGem/.03f;col=Color.Lerp(col,spec.glowCol,ring*.7f);}
      px[y*S+x]=col;
     }
    }
    tex.SetPixels(px);tex.Apply();
    string assetPath=Path.Combine(folder,spec.name+".png").Replace('\\','/');
    File.WriteAllBytes(assetPath,tex.EncodeToPNG());
   }
   UnityEngine.Object.DestroyImmediate(tex);
   AssetDatabase.Refresh();
   foreach(var spec in Specs){
    string assetPath=Path.Combine(folder,spec.name+".png").Replace('\\','/');
    var ti=AssetImporter.GetAtPath(assetPath) as TextureImporter;
    if(ti!=null){
     ti.mipmapEnabled=false;
     ti.alphaIsTransparency=true;
     ti.textureType=TextureImporterType.Default;
     ti.SaveAndReimport();
    }
   }
   Debug.Log("UNARMED_ICONS_GENERATED 6");
  }
  static float Box(Vector2 p,Vector2 b,float r){Vector2 q=new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.y))-b+new Vector2(r,r);return (new Vector2(Mathf.Max(q.x,0f),Mathf.Max(q.y,0f))).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0f)-r;}
  static Color Shade(Color baseC,Color hiC,float shade,float dist){
   Color c=Color.Lerp(baseC*.65f,hiC,shade);
   if(dist>-.025f)c=Color.Lerp(c,Color.black,.35f);
   c.a=1f;return c;
  }
 }
}
#endif
