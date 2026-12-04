using UnityEngine;
namespace LostRealms {
 // Graphics tiers + frame governor, ported from the open-world game's
 // OpenWorldGraphics / OpenWorldAdaptiveResolution policy:
 //  - phones default to BALANCED (0.8 render scale, hard shadows, one
 //    per-pixel light, no depth pre-pass); desktop defaults to HIGH.
 //  - the project has no per-platform quality default, so before this every
 //    phone ran the "Ultra" slot (4 pixel lights, 4 cascades, MSAA, soft
 //    particles) at native resolution, pinned at 60 FPS — the lag and heat.
 //  - heat-first governor (mobile only): sustained frame misses or Android
 //    thermal status >= Moderate drop the cap 60 -> 30; it climbs back only
 //    after a long clean, cool window, doubling the wait after each failure.
 public sealed class RealmGraphics:MonoBehaviour {
  public enum Tier{Low,Balanced,High,Ultra}
  public static Tier Current{get;private set;}=Tier.High;
  public static string Label=>Current==Tier.Ultra?"ULTRA":Current==Tier.High?"HIGH":Current==Tier.Balanced?"BALANCED":"LOW";
  public static bool PostEnabled=>Current!=Tier.Low&&(RealmGame.I==null||RealmGame.I.Save.postFx);
  public static bool DepthFog=>Current>=Tier.High;
  public static bool HdrEnabled=>Current>=Tier.High;
  public static float ShadowDistance=>Current==Tier.Low?0f:Current==Tier.Balanced?22f:28f;
  public static Tier DeviceDefault=>Application.isMobilePlatform?Tier.Balanced:Tier.High;
  public static bool ThirtyHeld=>instance&&instance.dropped;
  public static int TargetFps=>Current==Tier.Low?30:(instance&&instance.dropped?30:60);
  static RealmGraphics instance;static int nativeW,nativeH;
  float windowTime,windowFrames,missTime,cleanTime,restoreAfter=90f,nextThermal;bool dropped;int thermal;

  public static void Apply(int saved){
   Tier tier=saved<0||saved>3?DeviceDefault:(Tier)saved;Current=tier;
   if(!instance){var go=new GameObject("Realm graphics");DontDestroyOnLoad(go);instance=go.AddComponent<RealmGraphics>();}
   int[] lights={0,1,2,4};QualitySettings.pixelLightCount=lights[(int)tier];
   QualitySettings.shadows=tier==Tier.Low?ShadowQuality.Disable:tier==Tier.Balanced?ShadowQuality.HardOnly:ShadowQuality.All;
   QualitySettings.shadowResolution=tier<=Tier.Balanced?ShadowResolution.Low:tier==Tier.High?ShadowResolution.Medium:ShadowResolution.High;
   QualitySettings.shadowCascades=tier==Tier.Ultra?4:tier==Tier.High?2:1;
   QualitySettings.shadowDistance=Mathf.Max(1f,ShadowDistance);
   QualitySettings.antiAliasing=tier==Tier.Ultra?2:0;
   QualitySettings.softParticles=tier==Tier.Ultra;
   QualitySettings.realtimeReflectionProbes=tier>=Tier.High;
   QualitySettings.lodBias=tier==Tier.Low?.5f:tier==Tier.Balanced?.8f:tier==Tier.High?1.2f:1.8f;
   QualitySettings.skinWeights=tier<=Tier.Balanced?SkinWeights.TwoBones:SkinWeights.FourBones;
   QualitySettings.anisotropicFiltering=tier>=Tier.High?AnisotropicFiltering.Enable:AnisotropicFiltering.Disable;
   QualitySettings.globalTextureMipmapLimit=tier==Tier.Low?1:0;
   QualitySettings.particleRaycastBudget=tier<=Tier.Balanced?64:256;
   ApplyResolution();ApplyFrameRate();ApplyCamera();ContactShadow.RefreshAll();
  }
  public static void ApplyCamera(){
   var cam=Camera.main;if(!cam)return;
   // Depth is only needed by the height fog; on BIRP forward it costs a full
   // extra depth pass of every opaque object.
   if(DepthFog)cam.depthTextureMode|=DepthTextureMode.Depth;else cam.depthTextureMode&=~DepthTextureMode.Depth;
   cam.allowMSAA=Current==Tier.Ultra;cam.allowHDR=HdrEnabled;
   // A disabled post component lets the camera render straight to the backbuffer
   // (an enabled OnRenderImage forces an intermediate target + full-screen copy).
   var post=cam.GetComponent<RealmPostFx>();if(post&&post.enabled!=PostEnabled)post.enabled=PostEnabled;
   ContactShadow.RefreshAll();
  }
  static void ApplyResolution(){
   if(!Application.isMobilePlatform)return;
   if(nativeW==0){nativeW=Mathf.Max(Display.main.systemWidth,Display.main.systemHeight);nativeH=Mathf.Min(Display.main.systemWidth,Display.main.systemHeight);}
   float[] scale={.65f,.8f,.9f,1f};float s=scale[(int)Current];
   // Never render above ~1080p-class height on a phone: tiny UI pixels cost the same as big ones.
   s=Mathf.Min(s,1200f/Mathf.Max(1,nativeH));
   Screen.SetResolution(Mathf.RoundToInt(nativeW*s),Mathf.RoundToInt(nativeH*s),true);
  }
  static void ApplyFrameRate(){
   if(RealmGame.Testing&&!Application.isMobilePlatform)return;
   Application.targetFrameRate=TargetFps;
  }
  void Update(){
   if(!Application.isMobilePlatform||Current==Tier.Low)return;
   float now=Time.realtimeSinceStartup,dt=Time.unscaledDeltaTime;
   if(dt>.25f)return; // loading hitches are not a sustained miss
   windowTime+=dt;windowFrames++;
   if(now>=nextThermal){nextThermal=now+2f;thermal=ThermalStatus();}
   if(windowTime<1f)return;
   float fps=windowFrames/windowTime;windowTime=windowFrames=0;
   if(!dropped){
    missTime=fps<52f?missTime+1f:Mathf.Max(0,missTime-1f);
    if(missTime>=6f||thermal>=2){dropped=true;missTime=cleanTime=0;ApplyFrameRate();Debug.Log("RealmGraphics: holding 30 FPS ("+(thermal>=2?"thermal "+thermal:"frame misses")+")");}
   }else{
    // At 30 the phone has lots of headroom, so frame time can't tell us if 60 would hold;
    // only climb back after a long cool window, and wait twice as long next time.
    cleanTime=thermal<=1?cleanTime+1f:0;
    if(cleanTime>=restoreAfter){dropped=false;cleanTime=0;restoreAfter=Mathf.Min(restoreAfter*2f,600f);ApplyFrameRate();}
   }
  }
  // 0 none,1 light,2 moderate,3 severe+ (Android 10+); 0 elsewhere.
  static int ThermalStatus(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{
    if(sdk<0)using(var version=new AndroidJavaClass("android.os.Build$VERSION"))sdk=version.GetStatic<int>("SDK_INT");if(sdk<29)return 0;
    if(power==null){using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))power=activity.Call<AndroidJavaObject>("getSystemService","power");}
    return power!=null?Mathf.Min(3,power.Call<int>("getCurrentThermalStatus")):0;
   }catch{return 0;}
#else
   return 0;
#endif
  }
#if UNITY_ANDROID && !UNITY_EDITOR
  static AndroidJavaObject power;static int sdk=-1;
#endif
 }
}
