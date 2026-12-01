using UnityEngine;
using UnityEngine.Rendering;
namespace LostRealms {
 // Ambient life, ported from the open world's OpenWorldAmbientLife: pooled procedural particles that make each
 // realm feel inhabited. Butterflies, drifting leaves and fireflies in the Verdant Kingdom, dust in the Dunes,
 // spindrift off the Frozen Peaks, ash and sparks over Emberfall, torn leaves in the Stormveil gale, violet wisps in
 // the Astral Ruins. Everything is emitted into a few shared world-space systems every 2 s around Aster (islands
 // float over a void, so bursts sit at Aster's height instead of a sampled ground), scaled by graphics tier and
 // off entirely on LOW. The systems live under the chapter world and die with it.
 public sealed class RealmAmbientLife:MonoBehaviour {
  public static bool Enabled=true;
  public static int Emitted{get;private set;}
  int realm;float next;
  ParticleSystem flutter,glow,drift,dust;
  static Texture2D dotTex,leafTex;static Material dotMat,leafMat;
  public static void Attach(GameObject world,int realm){
   if(!Enabled)return;
   var life=world.AddComponent<RealmAmbientLife>();life.realm=realm;life.Build();
  }
  float Tier=>RealmGraphics.Current==RealmGraphics.Tier.Low?0f:RealmGraphics.Current==RealmGraphics.Tier.Balanced?.6f:1f;
  void Build(){
   if(!dotTex)dotTex=Soft(64,1.6f);if(!leafTex)leafTex=Soft(64,.55f);
   var sprite=Shader.Find("Sprites/Default");if(!sprite)return;
   if(!dotMat)dotMat=new Material(sprite){name="Ambient life dot",mainTexture=dotTex,hideFlags=HideFlags.DontUnloadUnusedAsset};
   if(!leafMat)leafMat=new Material(sprite){name="Ambient life leaf",mainTexture=leafTex,hideFlags=HideFlags.DontUnloadUnusedAsset};
   flutter=NewSystem("Butterflies",40,leafMat,0f,true);
   glow=NewSystem("Fireflies",48,dotMat,0f,false);
   drift=NewSystem("Leaves",56,leafMat,.04f,false);
   dust=NewSystem("Dust",72,dotMat,0f,false);
   var col=glow.colorOverLifetime;col.enabled=true;var g=new Gradient();
   g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
    new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.3f),new GradientAlphaKey(.15f,.6f),new GradientAlphaKey(1f,.8f),new GradientAlphaKey(0f,1f)});
   col.color=new ParticleSystem.MinMaxGradient(g);
   foreach(var ps in new[]{flutter,drift,dust}){var fade=ps.colorOverLifetime;fade.enabled=true;var f=new Gradient();
    f.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.15f),new GradientAlphaKey(1f,.8f),new GradientAlphaKey(0f,1f)});fade.color=new ParticleSystem.MinMaxGradient(f);}
  }
  void Update(){
   var g=RealmGame.I;if(!g||!g.Player||g.Screen!=GameScreen.Playing||!flutter)return;
   if(Time.unscaledTime<next)return;next=Time.unscaledTime+2f;
   float t=Tier;if(t<=0f)return;
   var hero=g.Player.transform.position;
   switch(realm){
    case 0:
     Burst(flutter,hero,5f,15f,N(4,t),new Color(1f,.96f,.75f),new Color(1f,.72f,.4f),.13f,3.6f,1.4f);
     Burst(drift,hero,4f,14f,N(3,t),new Color(.55f,.74f,.3f),new Color(.78f,.62f,.25f),.16f,5.2f,.4f);
     if(Random.value<.5f)Burst(glow,hero,4f,13f,N(5,t),new Color(.72f,1f,.8f),new Color(.5f,1f,.72f),.08f,5f,.25f);
     break;
    case 1:Burst(dust,hero,6f,18f,N(8,t),new Color(.85f,.7f,.45f,.55f),new Color(.8f,.62f,.38f,.45f),.45f,3.2f,.6f);break;
    case 2:Burst(dust,hero,5f,16f,N(8,t),new Color(.95f,.97f,1f,.8f),new Color(.88f,.93f,1f,.7f),.3f,2.6f,.8f);break;
    case 3:
     Burst(drift,hero,4f,14f,N(4,t),new Color(.2f,.18f,.17f),new Color(.34f,.3f,.28f),.12f,5f,.35f);
     Burst(glow,hero,4f,12f,N(5,t),new Color(1f,.55f,.2f),new Color(1f,.35f,.15f),.07f,3.4f,.3f);
     break;
    case 4:Stream(drift,hero,new Vector3(1f,0f,.35f).normalized,N(10,t),new Color(.36f,.48f,.26f),new Color(.5f,.44f,.3f),.16f,2.6f,7f);break;
    default:Burst(glow,hero,4f,14f,N(6,t),new Color(.75f,.55f,1f),new Color(.5f,.75f,1f),.09f,5.5f,.3f);break;
   }
  }
  static int N(int baseCount,float tier)=>Mathf.Max(1,Mathf.RoundToInt(baseCount*tier));
  void Burst(ParticleSystem ps,Vector3 hero,float minR,float maxR,int count,Color a,Color b,float size,float life,float speed){
   if(!ps||count<=0)return;
   Vector2 d=Random.insideUnitCircle.normalized*Random.Range(minR,maxR);
   var p=hero+new Vector3(d.x,Random.Range(.4f,1.8f),d.y);
   var ep=new ParticleSystem.EmitParams();
   for(int i=0;i<count;i++){
    ep.position=p+new Vector3(Random.Range(-2.2f,2.2f),Random.Range(0f,1.2f),Random.Range(-2.2f,2.2f));
    ep.velocity=new Vector3(Random.Range(-speed,speed),Random.Range(-.2f,.4f),Random.Range(-speed,speed));
    ep.startLifetime=life*Random.Range(.7f,1.25f);ep.startSize=size*Random.Range(.7f,1.4f);
    ep.startColor=Color.Lerp(a,b,Random.value);ep.rotation=Random.Range(0f,360f);ep.angularVelocity=Random.Range(-160f,160f);
    ps.Emit(ep,1);Emitted++;
   }
  }
  // Particles released upwind of Aster, all travelling downwind past them (Stormveil gale).
  void Stream(ParticleSystem ps,Vector3 hero,Vector3 wind,int count,Color a,Color b,float size,float life,float speed){
   var across=new Vector3(-wind.z,0f,wind.x);var origin=hero-wind*(speed*life*.45f);
   var ep=new ParticleSystem.EmitParams();
   for(int i=0;i<count;i++){
    ep.position=origin+across*Random.Range(-8f,8f)+wind*Random.Range(-3f,3f)+Vector3.up*Random.Range(.2f,2.2f);
    ep.velocity=wind*(speed*Random.Range(.75f,1.2f))+new Vector3(0f,Random.Range(-.1f,.6f),0f)+across*Random.Range(-.6f,.6f);
    ep.startLifetime=life*Random.Range(.75f,1.2f);ep.startSize=size*Random.Range(.7f,1.35f);
    ep.startColor=Color.Lerp(a,b,Random.value);ep.rotation=Random.Range(0f,360f);ep.angularVelocity=Random.Range(-260f,260f);
    ps.Emit(ep,1);Emitted++;
   }
  }
  ParticleSystem NewSystem(string name,int max,Material mat,float gravity,bool wander){
   var go=new GameObject("Ambient "+name);go.transform.SetParent(transform,false);
   var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.playOnAwake=false;main.maxParticles=max;main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.startSpeed=0f;main.startLifetime=1f;main.startSize=1f;main.gravityModifier=gravity;
   var em=ps.emission;em.rateOverTime=0f;var shape=ps.shape;shape.enabled=false;
   if(wander){var n=ps.noise;n.enabled=true;n.strength=1.1f;n.frequency=.9f;n.quality=ParticleSystemNoiseQuality.Low;n.scrollSpeed=.6f;}
   var r=go.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Billboard;r.sharedMaterial=mat;
   r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
   ps.Play();return ps;
  }
  // Soft round dot (fireflies, dust) or a squashed petal (butterflies, leaves).
  static Texture2D Soft(int size,float power){
   var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Ambient life "+power,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontUnloadUnusedAsset};
   var px=new Color32[size*size];float c=(size-1)*.5f;
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    float dx=(x-c)/c,dy=(y-c)/c;if(power<1f)dy*=2.1f;
    float a=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),power);px[y*size+x]=new Color32(255,255,255,(byte)(a*255f));
   }
   tex.SetPixels32(px);tex.Apply(false,true);return tex;
  }
 }
}
