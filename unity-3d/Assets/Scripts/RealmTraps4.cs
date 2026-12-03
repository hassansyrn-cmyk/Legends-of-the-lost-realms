using UnityEngine;

namespace LostRealms {
 // Fourth trap generation (Round 12): two rhythm traps you beat by jumping, not by waiting.
 //  - FireBar (chapter 3+): a stone post swinging a chain of fireballs at knee-to-chest height. Jump the chain.
 //  - ArcaneLaser (chapter 6+): a floating crystal sweeps an arcane beam at shin height around the pylon; it rests
 //    and flickers (telegraph) between sweeps. Jump the beam.
 // Conventions as every trap generation: static Place(), reserves its footprint (TrapArt.Reserve), solid post
 // collider, 1 damage through Hero.Damage (dodge i-frames and parry apply). Player-only: foes never die to
 // them by themselves (the "creatures dying by themselves" playtest note),
 // freezes while not Playing.
 public sealed class FireBar:MonoBehaviour {
  public static int Count{get;private set;}
  public static int PlayerHits{get;private set;}
  Transform arm;Transform[] balls;float speed,angle,length,armY=.82f,cooldown;
  static Material ballMat,postMat;static Mesh sphere;
  public static FireBar Place(Transform island,Vector3 local,Color accent,int level,System.Random rnd){
   var go=new GameObject("Fire bar");go.transform.SetParent(island,false);go.transform.localPosition=local;
   var t=go.AddComponent<FireBar>();Count++;
   int n=4+(level>=8?1:0)+(level>=13?1:0);const float spacing=.6f;t.length=n*spacing;
   t.speed=(68f+Mathf.Min(40f,level*2.4f))*(rnd.NextDouble()<.5?-1f:1f);t.angle=(float)rnd.NextDouble()*360f;
   if(!postMat){postMat=new Material(Shader.Find("Standard")){name="Fire bar post",color=new Color(.24f,.21f,.2f)};postMat.SetFloat("_Glossiness",.25f);}
   if(!ballMat){ballMat=new Material(Shader.Find("Standard")){name="Fire bar ball",color=new Color(.95f,.32f,.06f)};ballMat.EnableKeyword("_EMISSION");ballMat.SetColor("_EmissionColor",new Color(1.25f,.38f,.06f));ballMat.SetFloat("_Glossiness",.6f);}
   if(!sphere)sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
   // Post: base, column and a glowing hub (one solid capsule for collision).
   Part(go.transform,"Post base",new Vector3(0,.12f,0),new Vector3(.9f,.12f,.9f),postMat,Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"));
   Part(go.transform,"Post column",new Vector3(0,.5f,0),new Vector3(.36f,.42f,.36f),postMat,Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"));
   Part(go.transform,"Post hub",new Vector3(0,t.armY,0),Vector3.one*.42f,ballMat,sphere);
   var col=go.AddComponent<CapsuleCollider>();col.radius=.3f;col.height=1.05f;col.center=new Vector3(0,.52f,0);
   t.arm=new GameObject("Arm").transform;t.arm.SetParent(go.transform,false);t.arm.localPosition=Vector3.up*t.armY;
   t.balls=new Transform[n];var flare=Resources.Load<Texture2D>("VFX/Textures/flare_01");
   for(int i=0;i<n;i++){
    float d=(i+1)*spacing;
    var b=Part(t.arm,"Fireball",new Vector3(0,0,d),Vector3.one*(.27f+(i==n-1?.07f:0f)),ballMat,sphere);t.balls[i]=b;
    var glow=new GameObject("Glow");glow.transform.SetParent(b,false);glow.transform.localScale=Vector3.one*2.1f;
    glow.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");var gr=glow.AddComponent<MeshRenderer>();gr.sharedMaterial=VfxAdditive.Material(flare);gr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var mpb=new MaterialPropertyBlock();mpb.SetColor("_TintColor",new Color(.38f,.15f,.03f,.32f));gr.SetPropertyBlock(mpb);glow.AddComponent<Billboard>();
   }
   // Ember trail: the swinging chain sheds sparks in world space, so its sweep reads at a glance.
   if(RealmGraphics.Current!=RealmGraphics.Tier.Low){
    var trail=new GameObject("Ember trail");trail.transform.SetParent(t.arm,false);trail.transform.localPosition=new Vector3(0,0,t.length*.55f);
    var ps=trail.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    var main=ps.main;main.loop=true;main.startLifetime=.5f;main.startSpeed=.25f;main.startSize=new ParticleSystem.MinMaxCurve(.12f,.3f);main.maxParticles=70;main.simulationSpace=ParticleSystemSimulationSpace.World;
    main.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,.5f,.12f),new Color(1f,.82f,.32f));main.gravityModifier=-.2f;
    var em=ps.emission;em.rateOverTime=RealmGraphics.Current==RealmGraphics.Tier.Balanced?16f:28f;
    var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(.2f,.2f,t.length*.9f);
    var fade=ps.colorOverLifetime;fade.enabled=true;var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(new Color(1f,.75f,.3f),0f),new GradientColorKey(new Color(.85f,.2f,.05f),1f)},new[]{new GradientAlphaKey(.85f,0f),new GradientAlphaKey(0f,1f)});fade.color=grad;
    var sz=ps.sizeOverLifetime;sz.enabled=true;sz.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,1,1,.15f));
    trail.GetComponent<ParticleSystemRenderer>().sharedMaterial=VfxAdditive.Material(FlareFx.Glow);ps.Play();
   }
   if(RealmGraphics.Current>=RealmGraphics.Tier.High){var l=new GameObject("Fire bar light");l.transform.SetParent(t.arm,false);l.transform.localPosition=new Vector3(0,0,t.length);var light=l.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1f,.55f,.2f);light.range=3.5f;light.intensity=1.4f;light.shadows=LightShadows.None;}
   TrapArt.Reserve(island,local,t.length+.5f);
   return t;
  }
  static Transform Part(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat,Mesh mesh){
   var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=scale;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return go.transform;
  }
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   float dt=Time.deltaTime;angle+=speed*dt;arm.localRotation=Quaternion.Euler(0f,angle,0f);
   cooldown-=dt;
   Vector3 a=arm.position,dir=arm.forward;
   var p=g.Player.transform.position;
   if(cooldown<=0f&&(p-a).sqrMagnitude<(length+2f)*(length+2f)&&Touches(p,1.75f,.34f,a,dir)){
    Vector3 hit=a+dir*Mathf.Clamp(Vector3.Dot(p-a,dir),0f,length);
    if(g.Player.Damage(1,hit)){PlayerHits++;DamageTip.Show(p+Vector3.up*1.7f,"-1",new Color(1,.3f,.24f));KenneyPuff.Burst(hit,new Color(1f,.5f,.15f),8,.8f);g.TrapSound("trap_fire",hit,3f,14f,.9f);}
    cooldown=.55f;
   }
  }
  // Capsule body (feet at p, height h) vs the arm segment at the hub height.
  bool Touches(Vector3 p,float h,float r,Vector3 a,Vector3 dir){
   if(p.y>a.y+.28f||p.y+h<a.y-.28f)return false; // jumped over / far below
   float along=Vector3.Dot(p-a,dir);if(along<.25f||along>length+.3f)return false;
   Vector3 closest=a+dir*along;closest.y=p.y;Vector3 flat=p-closest;
   return flat.magnitude<r+.22f;
  }
 }

 public sealed class ArcaneLaser:MonoBehaviour {
  public static int Count{get;private set;}
  public static int PlayerHits{get;private set;}
  Transform crystal;LineRenderer beam;float speed,angle,reach,beamY=.42f,phase,cooldown,flick;Color tint;Transform spark;
  enum Mode{Sweep,Rest,Warn}Mode mode=Mode.Sweep;float modeT;
  static Material pylonMat,crystalMat;static Mesh shard;
  public static ArcaneLaser Place(Transform island,Vector3 local,Color accent,int level,float reach,System.Random rnd){
   var go=new GameObject("Arcane laser");go.transform.SetParent(island,false);go.transform.localPosition=local;
   var t=go.AddComponent<ArcaneLaser>();Count++;
   t.reach=Mathf.Clamp(reach,2.2f,4.6f);t.speed=(52f+Mathf.Min(34f,level*1.6f))*(rnd.NextDouble()<.5?-1f:1f);t.angle=(float)rnd.NextDouble()*360f;t.modeT=(float)rnd.NextDouble()*2f;
   t.tint=Color.Lerp(new Color(.85f,.35f,1f),accent,.25f);
   if(!pylonMat){pylonMat=new Material(Shader.Find("Standard")){name="Laser pylon",color=new Color(.2f,.19f,.24f)};pylonMat.SetFloat("_Glossiness",.4f);}
   if(!crystalMat){crystalMat=new Material(Shader.Find("Standard")){name="Laser crystal",color=new Color(.85f,.55f,1f)};crystalMat.EnableKeyword("_EMISSION");crystalMat.SetColor("_EmissionColor",new Color(1.4f,.5f,2.2f));crystalMat.SetFloat("_Glossiness",.9f);}
   if(!shard){shard=new Mesh{name="Laser crystal"};shard.vertices=new[]{new Vector3(0,.6f,0),new Vector3(.28f,0,0),new Vector3(0,0,.28f),new Vector3(-.28f,0,0),new Vector3(0,0,-.28f),new Vector3(0,-.6f,0)};shard.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};shard.RecalculateNormals();shard.RecalculateBounds();}
   var basePart=new GameObject("Pylon base");basePart.transform.SetParent(go.transform,false);basePart.transform.localPosition=new Vector3(0,.2f,0);basePart.transform.localScale=new Vector3(.8f,.2f,.8f);
   basePart.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");basePart.AddComponent<MeshRenderer>().sharedMaterial=pylonMat;
   var col=go.AddComponent<CapsuleCollider>();col.radius=.36f;col.height=1.1f;col.center=new Vector3(0,.55f,0);
   t.crystal=new GameObject("Crystal").transform;t.crystal.SetParent(go.transform,false);t.crystal.localPosition=new Vector3(0,.95f,0);
   t.crystal.gameObject.AddComponent<MeshFilter>().sharedMesh=shard;t.crystal.gameObject.AddComponent<MeshRenderer>().sharedMaterial=crystalMat;
   var b=new GameObject("Beam");b.transform.SetParent(go.transform,false);
   t.beam=b.AddComponent<LineRenderer>();t.beam.useWorldSpace=true;t.beam.positionCount=2;t.beam.widthMultiplier=.22f;t.beam.numCapVertices=2;
   t.beam.sharedMaterial=VfxAdditive.Material(Resources.Load<Texture2D>("VFX/Textures/light_02"));t.beam.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;t.beam.receiveShadows=false;
   var sp=new GameObject("Beam spark");sp.transform.SetParent(go.transform,false);sp.transform.localScale=Vector3.one*.7f;
   sp.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");var sr=sp.AddComponent<MeshRenderer>();sr.sharedMaterial=VfxAdditive.Material(Resources.Load<Texture2D>("VFX/Textures/flare_01"));
   var mpb=new MaterialPropertyBlock();mpb.SetColor("_TintColor",new Color(t.tint.r*.5f,t.tint.g*.5f,t.tint.b*.5f,.5f));sr.SetPropertyBlock(mpb);sp.AddComponent<Billboard>();t.spark=sp.transform;
   TrapArt.Reserve(island,local,t.reach+.4f);
   return t;
  }
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   float dt=Time.deltaTime;modeT+=dt;phase+=dt;cooldown-=dt;
   crystal.localRotation=Quaternion.Euler(0f,phase*90f,0f);crystal.localPosition=new Vector3(0,.95f+Mathf.Sin(phase*2f)*.06f,0);
   switch(mode){
    case Mode.Sweep:if(modeT>4.2f){mode=Mode.Rest;modeT=0f;}break;
    case Mode.Rest:if(modeT>1.1f){mode=Mode.Warn;modeT=0f;g.TrapSound("trap_warning",transform.position,3f,14f,.6f);}break;
    case Mode.Warn:if(modeT>.65f){mode=Mode.Sweep;modeT=0f;}break;
   }
   bool live=mode==Mode.Sweep;
   if(live)angle+=speed*dt;
   Vector3 origin=transform.position+Vector3.up*beamY;Vector3 dir=Quaternion.Euler(0f,angle,0f)*Vector3.forward;
   float len=reach;
   if(Physics.Raycast(origin+dir*.45f,dir,out var wall,reach-.45f,~0,QueryTriggerInteraction.Ignore)&&!wall.collider.GetComponentInParent<Hero>()&&!wall.collider.GetComponentInParent<Enemy>())len=.45f+wall.distance;
   Vector3 end=origin+dir*len;
   beam.SetPosition(0,origin+dir*.3f);beam.SetPosition(1,end);
   flick=mode==Mode.Warn?(Mathf.Sin(modeT*55f)>0f?.55f:.1f):live?1f:0f;
   beam.enabled=flick>0f;
   Color c=new Color(Mathf.Min(1f,tint.r*.8f),Mathf.Min(1f,tint.g*.8f),Mathf.Min(1f,tint.b*.8f),.8f*flick);beam.startColor=c;beam.endColor=c*.8f;beam.widthMultiplier=live?.22f+Mathf.Sin(phase*30f)*.03f:.08f;
   spark.gameObject.SetActive(live);if(live)spark.position=end;
   if(!live)return;
   var p=g.Player.transform.position;
   if(cooldown<=0f&&Crosses(p,.3f,origin,dir,len)){
    if(g.Player.Damage(1,end)){PlayerHits++;DamageTip.Show(p+Vector3.up*1.7f,"-1",new Color(1,.3f,.24f));SwingFx.ImpactFlash(p+Vector3.up*.4f,2,false);g.TrapSound("trap_dart",p,3f,14f,.8f);}
    cooldown=.6f;
   }
  }
  // Feet below the beam (with a little grace) and the body within the beam's line.
  bool Crosses(Vector3 p,float r,Vector3 origin,Vector3 dir,float len){
   if(p.y>origin.y+.08f||p.y+1.6f<origin.y)return false;
   Vector3 flat=p-origin;flat.y=0;float along=Vector3.Dot(flat,dir);if(along<.3f||along>len)return false;
   Vector3 off=flat-dir*along;return off.magnitude<r+.12f;
  }
 }
}
