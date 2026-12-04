using UnityEngine;
namespace LostRealms {
 // Lightweight BIRP HDR + ACES filmic post layer: dual-pyramid bloom, height fog,
 // vignette and damage pulse. Toggleable from the Sanctuary (Save.postFx).
 public sealed class RealmPostFx:MonoBehaviour {
  Material mat;Color tint=Color.white;float bloom=.3f,kick;
  float fogDensity,fogSeaY=-2f;Color fogTint=new Color(.4f,.5f,.6f);
  void OnEnable(){
   if(!mat){var shader=Resources.Load<Shader>("Shaders/RealmPost");if(shader)mat=new Material(shader);}
   RealmGraphics.ApplyCamera();
  }
  public void Configure(Color t,float bloomAmount=.55f){tint=t;bloom=bloomAmount;if(mat){mat.SetColor("_Tint",tint);mat.SetFloat("_Bloom",bloom);}}
  // Height-fog parameters: tint follows the realm fog colour so the wash
  // blends with the horizon; sea level sits just under the island deck.
  public void ConfigureFog(Color fogColor,float density,float seaY){fogTint=fogColor;fogDensity=density;fogSeaY=seaY;}
  public void Kick(float amount){
   if(RealmGame.I&&RealmGame.I.Save!=null&&RealmGame.I.Save.reducedFlash)amount*=.25f;
   kick=Mathf.Max(kick,Mathf.Clamp(amount,0,.3f));
  }
  void OnRenderImage(RenderTexture src,RenderTexture dst){
   var g=RealmGame.I;
   if(!mat||g==null||!RealmGraphics.PostEnabled){Graphics.Blit(src,dst);return;}
   kick=Mathf.MoveTowards(kick,0,Time.unscaledDeltaTime*.8f);
   bool hdr=RealmGraphics.HdrEnabled&&(src.format==RenderTextureFormat.DefaultHDR||src.format==RenderTextureFormat.ARGBHalf||src.format==RenderTextureFormat.RGB111110Float);
   mat.SetColor("_Tint",tint);mat.SetFloat("_Bloom",bloom+kick);
   mat.SetFloat("_Tonemap",hdr?1f:.35f);
   mat.SetFloat("_Threshold",hdr?1.02f:.78f);
   mat.SetFloat("_Sat",g.Realm==3?.94f:1.02f);
   // Below 30% HP the edges wash red with an unscaled-time pulse, so the
   // warning keeps breathing even through HitStop.
   float damage=0f;
   var p=g.Player;
   if(p&&g.Screen==GameScreen.Playing){
    float frac=Mathf.Clamp01((float)p.Health/p.MaxHealth);
    if(frac<.3f)damage=(.3f-frac)/.3f*(.5f+.18f*Mathf.Sin(Time.unscaledTime*5.5f));
   }
   mat.SetFloat("_Damage",damage);
   // Height fog uniforms + far-plane corner rays for the depth→world rebuild.
   mat.SetFloat("_HeightFog",RealmGraphics.DepthFog?fogDensity:0f);mat.SetFloat("_HeightFogY",fogSeaY);
   mat.SetColor("_FogTint",fogTint);
   var cam=GetComponent<Camera>();
   if(cam){
    float far=cam.farClipPlane;
    float halfH=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*far;
    float halfW=halfH*cam.aspect;
    var fwd=cam.transform.forward;var up=cam.transform.up;var right=cam.transform.right;
    mat.SetVector("_RayTL",fwd*far-right*halfW+up*halfH);
    mat.SetVector("_RayTR",fwd*far+right*halfW+up*halfH);
    mat.SetVector("_RayBL",fwd*far-right*halfW-up*halfH);
    mat.SetVector("_RayBR",fwd*far+right*halfW-up*halfH);
   }
   // Dual-pyramid quarter + eighth resolution bloom preserves soft wide halos in HDR.
   int w1=Mathf.Max(1,src.width/4),h1=Mathf.Max(1,src.height/4);
   int w2=Mathf.Max(1,w1/2),h2=Mathf.Max(1,h1/2);
   var bright=RenderTexture.GetTemporary(w1,h1,0,src.format);
   var blur1=RenderTexture.GetTemporary(w1,h1,0,src.format);
   var wide=RenderTexture.GetTemporary(w2,h2,0,src.format);
   var blur2=RenderTexture.GetTemporary(w2,h2,0,src.format);
   bright.filterMode=blur1.filterMode=wide.filterMode=blur2.filterMode=FilterMode.Bilinear;
   try{
    Graphics.Blit(src,bright,mat,1);
    mat.SetVector("_BlurDirection",new Vector4(1,0,0,0));Graphics.Blit(bright,blur1,mat,2);
    mat.SetVector("_BlurDirection",new Vector4(0,1,0,0));Graphics.Blit(blur1,bright,mat,2);
    Graphics.Blit(bright,wide);
    mat.SetVector("_BlurDirection",new Vector4(1,0,0,0));Graphics.Blit(wide,blur2,mat,2);
    mat.SetVector("_BlurDirection",new Vector4(0,1,0,0));Graphics.Blit(blur2,wide,mat,2);
    mat.SetTexture("_BloomTex",bright);mat.SetTexture("_BloomTex2",wide);
    Graphics.Blit(src,dst,mat,0);
   }finally{
    RenderTexture.ReleaseTemporary(bright);RenderTexture.ReleaseTemporary(blur1);
    RenderTexture.ReleaseTemporary(wide);RenderTexture.ReleaseTemporary(blur2);
   }
  }
  void OnDestroy(){if(mat)Destroy(mat);}
 }
}
