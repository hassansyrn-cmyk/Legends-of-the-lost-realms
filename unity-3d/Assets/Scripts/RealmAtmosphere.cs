using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LostRealms {
 /// <summary>Phase 4 lighting, reflection probe, aurora, liquid basin, storm lightning & silhouette horizons.</summary>
 public sealed class RealmAtmosphere:MonoBehaviour {
  readonly List<Transform> motes=new List<Transform>();
  readonly List<Transform> islets=new List<Transform>();readonly List<float> isletBase=new List<float>();
  readonly List<GameObject> rain=new List<GameObject>();
  readonly List<Transform> aurora=new List<Transform>();readonly List<Color> auroraTint=new List<Color>();
  int realm;Color accent;Material moteMaterial,cloudMaterial,auroraMaterial,liquidMaterial,horizonMaterial;
  Light fillLight;Color fillBaseColor;float fillBaseIntensity,nextLightning,lightningUntil;
  static Material[] skyMats=new Material[6];float moteTime;
  public ReflectionProbe Probe {get;private set;}
  public GameObject BasinObject {get;private set;}
  public int HorizonCount=>islets.Count;
  public int AuroraCount=>aurora.Count;

  public static void Apply(RealmWorld world,int realm){
   var atmosphere=world.gameObject.AddComponent<RealmAtmosphere>();
   atmosphere.realm=realm;atmosphere.accent=RealmGame.Accents[realm];atmosphere.Build();
   RealmAmbientLife.Attach(world.gameObject,realm);
  }

  void Build(){
   Color[] sunColors={new Color(1f,.94f,.82f),new Color(1f,.86f,.69f),new Color(.82f,.91f,1f),new Color(1f,.83f,.72f),new Color(.82f,.9f,1f),new Color(.92f,.87f,1f)};
   Color[] fogColors={new Color(.24f,.39f,.34f),new Color(.47f,.29f,.21f),new Color(.32f,.49f,.63f),new Color(.28f,.16f,.22f),new Color(.23f,.29f,.39f),new Color(.17f,.11f,.25f)};
   Color[] skyColors={new Color(.34f,.48f,.48f),new Color(.48f,.48f,.52f),new Color(.42f,.57f,.72f),new Color(.38f,.40f,.51f),new Color(.25f,.34f,.47f),new Color(.24f,.16f,.36f)};
   var sun=transform.Find("Realm sunlight");
   if(sun){var light=sun.GetComponent<Light>();if(light){light.color=sunColors[realm];light.intensity=1.1f;light.shadows=LightShadows.Soft;light.shadowStrength=.58f;light.shadowBias=.045f;light.shadowNormalBias=.25f;}}
   var fillObject=new GameObject("Cool realm fill");fillObject.transform.SetParent(transform,false);
   fillObject.transform.localRotation=Quaternion.Euler(35,145,0);
   fillLight=fillObject.AddComponent<Light>();fillLight.type=LightType.Directional;
   fillBaseColor=new Color(.65f,.79f,1f);fillBaseIntensity=realm==3?.3f:.18f;
   fillLight.color=fillBaseColor;fillLight.intensity=fillBaseIntensity;fillLight.shadows=LightShadows.None;
   if(realm==4)nextLightning=Time.unscaledTime+Random.Range(6f,11f);

   RenderSettings.ambientMode=AmbientMode.Trilight;
   RenderSettings.ambientSkyColor=Color.Lerp(skyColors[realm],Color.white,.28f);
   RenderSettings.ambientEquatorColor=Color.Lerp(fogColors[realm],Color.white,.12f);
   RenderSettings.ambientGroundColor=Color.Lerp(skyColors[realm],Color.black,.32f);
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=fogColors[realm];RenderSettings.fogDensity=realm==2?.0073f:realm==3?.012f:.0085f;
   QualitySettings.shadowDistance=Mathf.Max(1f,RealmGraphics.ShadowDistance);if(RealmGraphics.Current==RealmGraphics.Tier.High)QualitySettings.shadowResolution=ShadowResolution.Medium;QualitySettings.shadowProjection=ShadowProjection.StableFit;
   if(Camera.main){Camera.main.clearFlags=CameraClearFlags.Skybox;Camera.main.backgroundColor=fogColors[realm];Camera.main.allowHDR=RealmGraphics.HdrEnabled;}
   CreateSky(fogColors[realm]);CreateReflectionProbe();CreateHorizon(skyColors[realm],fogColors[realm]);CreateRouteLandmarks();CreateAmbientMotes();
   CreateCloudSea();CreateFloatingIslets();CreateRealmBasin();
   if(realm==2){CreateAurora();CreateRain();CreateSnow();}
   if(realm==4)CreateRain();
   if(Camera.main){
    var post=Camera.main.GetComponent<RealmPostFx>();
    Color[] postTints={new Color(.99f,1f,.99f),new Color(1.02f,1f,.97f),new Color(.97f,1f,1.03f),new Color(1.01f,.99f,1.02f),new Color(.96f,1f,1.04f),new Color(1.01f,.97f,1.04f)};
    float[] postBloom={.28f,.3f,.32f,.26f,.24f,.28f};
    // Height fog per realm: the cloud sea below the route reads as thick
    // atmosphere; dunes haze lighter, frozen air crisper.
    float[] fogDensity={.13f,.10f,.17f,.14f,.16f,.12f};
    if(post){
     post.Configure(postTints[realm],postBloom[realm]);
     post.ConfigureFog(RenderSettings.fogColor,fogDensity[realm],-2f);
    }
   }
   CreateAmbience();
  }

  void CreateReflectionProbe(){
   if(RealmGraphics.Current==RealmGraphics.Tier.Low)return;
   var go=new GameObject("Realm reflection probe");
   go.transform.SetParent(transform,false);
   go.transform.localPosition=new Vector3(0f,10f,50f);
   Probe=go.AddComponent<ReflectionProbe>();
   Probe.mode=ReflectionProbeMode.Realtime;
   Probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
   Probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
   Probe.resolution=64;
   Probe.cullingMask=0; // Skybox reflection only (<0.2ms, crisp realm color sheen on weapons/armor)
   Probe.clearFlags=ReflectionProbeClearFlags.Skybox;
   Probe.size=new Vector3(500f,300f,500f);
   Probe.intensity=realm==5?1.15f:.85f;
   Probe.RenderProbe();
  }

  // Frozen-realm aurora ribbons: animated glowing curtains overhead using RealmAurora shader.
  void CreateAurora(){
   if(realm!=2)return;
   var shader=Resources.Load<Shader>("Shaders/RealmAurora")??Shader.Find("Sprites/Default");
   auroraMaterial=new Material(shader){name="Aurora Curtain"};
   if(auroraMaterial.HasProperty("_ColorA"))auroraMaterial.SetColor("_ColorA",new Color(.28f,.95f,.72f,.26f));
   if(auroraMaterial.HasProperty("_ColorB"))auroraMaterial.SetColor("_ColorB",new Color(.35f,.62f,1f,.22f));
   if(auroraMaterial.HasProperty("_Speed"))auroraMaterial.SetFloat("_Speed",.45f);
   if(auroraMaterial.HasProperty("_Intensity"))auroraMaterial.SetFloat("_Intensity",RealmGraphics.HdrEnabled?1.75f:1.1f);
   for(int i=0;i<5;i++){
    var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Aurora ribbon";
    var col=quad.GetComponent<Collider>();if(col)Destroy(col);
    quad.transform.SetParent(transform,false);
    quad.transform.localPosition=new Vector3(-16+i*8f,18+i%2*3f,36+i*18f);
    quad.transform.localRotation=Quaternion.Euler(14f,-20f+i*10f,88f+8f*Mathf.Sin(i));
    quad.transform.localScale=new Vector3(38,8+2*(i%3),1);
    var r=quad.GetComponent<Renderer>();
    r.sharedMaterial=auroraMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    aurora.Add(quad.transform);auroraTint.Add(Color.white);
   }
  }

  void CreateRealmBasin(){
   if(RealmGraphics.Current==RealmGraphics.Tier.Low)return;
   var shader=Resources.Load<Shader>("Shaders/RealmLiquid");if(!shader||!shader.isSupported)return;
   Color[] shallow={new Color(.16f,.52f,.48f,.78f),new Color(.68f,.44f,.18f,.62f),new Color(.38f,.68f,.84f,.76f),new Color(.96f,.36f,.12f,.88f),new Color(.18f,.30f,.46f,.82f),new Color(.26f,.14f,.48f,.84f)};
   Color[] deep={new Color(.04f,.16f,.20f,.92f),new Color(.34f,.18f,.10f,.82f),new Color(.12f,.24f,.38f,.90f),new Color(.42f,.08f,.04f,.95f),new Color(.06f,.11f,.22f,.94f),new Color(.05f,.03f,.14f,.94f)};
   Color[] foam={new Color(.62f,.95f,.86f,1f),new Color(1f,.84f,.48f,1f),new Color(.82f,.96f,1f,1f),new Color(1f,.72f,.22f,1f),new Color(.65f,.86f,1f,1f),new Color(.82f,.62f,1f,1f)};
   float[] emis={.35f,.3f,.4f,1.45f,.45f,1.25f};
   liquidMaterial=new Material(shader){name="RealmLiquid_"+realm};
   liquidMaterial.SetColor("_ShallowColor",shallow[realm]);
   liquidMaterial.SetColor("_DeepColor",deep[realm]);
   liquidMaterial.SetColor("_FoamColor",foam[realm]);
   liquidMaterial.SetFloat("_Speed",realm==4?.42f:.22f);
   liquidMaterial.SetFloat("_WaveScale",realm==3?.06f:.08f);
   liquidMaterial.SetFloat("_Emission",RealmGraphics.HdrEnabled?emis[realm]:emis[realm]*.6f);
   var go=new GameObject("Realm liquid basin");
   go.transform.SetParent(transform,false);
   go.transform.localPosition=new Vector3(0f,-24f,realm>=4?0f:55f);
   go.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   go.transform.localScale=new Vector3(340f,340f,1f);
   var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
   var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=liquidMaterial;
   mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
   BasinObject=go;
  }

  // Embers (desert) and snow motes (frozen) drifting on the breeze.
  void CreateAmbience(){
   var tex=Resources.Load<Texture2D>("VFX/Textures/smoke_04");if(!tex)return;
   Color tint=realm==5?new Color(.66f,.44f,1f):realm==4?new Color(.5f,.7f,1f):realm==0?new Color(.7f,1f,.55f):realm==1?new Color(1,.55f,.18f):realm==2?new Color(.85f,.95f,1f):new Color(1f,.45f,.2f);
   var go=new GameObject("Realm ambience");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,6,55);
   var ps=go.AddComponent<ParticleSystem>();
   var main=ps.main;main.playOnAwake=false;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   main.loop=true;main.duration=30;main.startLifetime=9f;main.startSpeed=.6f;main.startSize=realm==1?.16f:.1f;main.maxParticles=60;main.startColor=tint;main.simulationSpace=ParticleSystemSimulationSpace.World;
   var em=ps.emission;em.rateOverTime=realm==0?2f:realm==1?6f:8f;
   var vel=ps.velocityOverLifetime;vel.enabled=true;
   // All three axes must share one curve mode or Unity logs "Particle Velocity
   // curves must all be in the same mode" every simulation frame (device spam).
   vel.x=new ParticleSystem.MinMaxCurve(-.35f,.35f);vel.y=new ParticleSystem.MinMaxCurve(0f,realm==1?.7f:realm==3?.8f:.35f);vel.z=new ParticleSystem.MinMaxCurve(0f,0f);
   var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(26,2,120);
   var pr=go.GetComponent<ParticleSystemRenderer>();var am=new Material(Shader.Find("Sprites/Default"));am.mainTexture=tex;am.color=tint;pr.material=am;
   ps.Play();
  }

  // Frozen realm weather: looping rain volumes along the route (raw
  // instantiates, no VfxKill — they live as long as the level does).
  void CreateRain(){
   var prefab=Resources.Load<GameObject>("VFX/ga_vfx_Rain_01");if(!prefab)return;
   for(int i=0;i<3;i++){
    var go=Object.Instantiate(prefab,new Vector3(0,13,20+i*40),Quaternion.identity,transform);
    go.transform.localScale=Vector3.one*2.5f;
    Vfx.Repair(go);
    rain.Add(go);
   }
  }
  void CreateSnow(){
   if(!FindAnyObjectByType<SnowFollowCamera>()){
    var target=Camera.main?Camera.main.transform:(RealmGame.I&&RealmGame.I.Player?RealmGame.I.Player.transform:null);
    SnowFollowCamera.Create(transform,target);
   }
  }

  // Gradient skybox + sun + stars so the islands read as floating in open sky.
  // The horizon band matches the fog color, hiding the seam with far geometry.
  static Material SkyFor(int r,Color horizon){
   if(skyMats[r]&&skyMats[r])return skyMats[r];
   if(r>=4){
    var panorama=Resources.Load<Shader>("Shaders/RealmPanoramicSky");var texture=Resources.Load<Texture2D>("Art/Realm"+(r==4?0:2)+"_Sky360");
    if(panorama&&texture){var material=new Material(panorama){name=r==4?"Stormveil cloud archipelago":"Astral moonlit horizon"};material.SetTexture("_MainTex",texture);material.SetColor("_Tint",r==4?new Color(.68f,.8f,.98f):new Color(.64f,.52f,.94f));material.SetFloat("_Exposure",r==4?.95f:.85f);material.SetFloat("_Rotation",r==4?90:215);skyMats[r]=material;return material;}
   }
   var tex=Resources.Load<Texture2D>("Art/Realm"+r+"_Sky360");
   var panoShader=Resources.Load<Shader>("Shaders/RealmPanoramicSky")??Shader.Find("LostRealms/RealmPanoramicSky");
   if(tex&&panoShader){
    var pm=new Material(panoShader){name="Realm "+r+" Panoramic Sky"};
    pm.SetTexture("_MainTex",tex);
    if(pm.HasProperty("_Exposure")){
     float[] exposures={1.05f,1.05f,1.05f,1.05f};
     pm.SetFloat("_Exposure",r<exposures.Length?exposures[r]:1.05f);
    }
    if(pm.HasProperty("_Rotation")){
     float[] rotations={90f,240f,215f,255f};
     pm.SetFloat("_Rotation",r<rotations.Length?rotations[r]:0f);
    }
    skyMats[r]=pm;return pm;
   }
   var shader=Resources.Load<Shader>("Shaders/RealmSkyBox")??Shader.Find("LostRealms/RealmSkyBox");if(!shader)return null;
   Color[] tops={new Color(.13f,.38f,.52f),new Color(.25f,.45f,.70f),new Color(.05f,.12f,.28f),new Color(.22f,.12f,.18f),new Color(.08f,.14f,.28f),new Color(.035f,.015f,.1f)};
   Color[] grounds={new Color(.10f,.16f,.16f),new Color(.35f,.22f,.15f),new Color(.08f,.12f,.20f),new Color(.55f,.30f,.22f),new Color(.12f,.17f,.25f),new Color(.12f,.07f,.2f)};
   Color[] suns={new Color(1,.93f,.75f),new Color(1,.8f,.55f),new Color(.85f,.92f,1f),new Color(1f,.6f,.4f),new Color(.75f,.85f,1f),new Color(.84f,.65f,1f)};
   float[] stars={.25f,.12f,.85f,.5f,.4f,.95f};
   var m=new Material(shader){name="Realm sky "+r};
   m.SetColor("_TopColor",tops[r]);m.SetColor("_HorizonColor",horizon);m.SetColor("_GroundColor",grounds[r]);
   m.SetColor("_SunColor",suns[r]);m.SetVector("_SunDir",Quaternion.Euler(48,-35,0)*Vector3.back);
   m.SetFloat("_StarAmount",stars[r]);skyMats[r]=m;return m;
  }
  void CreateSky(Color fog){
   var sky=SkyFor(realm,fog);
   if(sky){RenderSettings.skybox=sky;if(Camera.main)Camera.main.clearFlags=CameraClearFlags.Skybox;}
  }

  // A single drifting particle cloud sea far below the route (one draw call).
  void CreateCloudSea(){
   var tex=Resources.Load<Texture2D>("VFX/Textures/smoke_04");if(!tex)return;
   var go=new GameObject("Cloud sea");go.transform.SetParent(transform,false);go.transform.localPosition=realm>=4?new Vector3(0,-13,0):new Vector3(0,-10,55);
   var ps=go.AddComponent<ParticleSystem>();
   var main=ps.main;main.playOnAwake=false;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   main.loop=true;main.duration=40;main.startLifetime=38;main.startSpeed=.5f;main.startSize=15f;main.maxParticles=34;main.simulationSpace=ParticleSystemSimulationSpace.World;
   Color[] tints={new Color(.85f,.95f,.88f),new Color(.98f,.9f,.78f),new Color(.82f,.9f,.98f),new Color(.95f,.8f,.7f),new Color(.65f,.72f,.83f),new Color(.55f,.42f,.72f)};
   main.startColor=tints[realm];
   var em=ps.emission;em.rateOverTime=1.1f;
   var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=realm>=4?new Vector3(260,5,260):new Vector3(80,4,140);
   var sz=ps.sizeOverLifetime;sz.enabled=true;sz.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0,0),new Keyframe(.25f,1),new Keyframe(1,1.4f)));
   var col=ps.colorOverLifetime;col.enabled=true;
   var grad=new Gradient();
   grad.SetKeys(new[]{new GradientColorKey(Color.white,0)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.55f,.2f),new GradientAlphaKey(.55f,.8f),new GradientAlphaKey(0,1)});
   col.color=new ParticleSystem.MinMaxGradient(grad);
   var pr=go.GetComponent<ParticleSystemRenderer>();
   cloudMaterial=new Material(Shader.Find("Sprites/Default")){name="Cloud sea"};cloudMaterial.mainTexture=tex;cloudMaterial.color=Color.white;
   pr.material=cloudMaterial;
   if(realm>=4)ps.Simulate(24,true,true);ps.Play();
  }

  // Distant floating rock silhouettes ringing the horizon for parallax depth (no colliders, instanced).
  void CreateFloatingIslets(){
   if(RealmGraphics.Current==RealmGraphics.Tier.Low||!horizonMaterial)return;
   string[] cragPaths={"Islands/Island_Crag","Islands/R1_Island_Crag","Islands/R2_Island_Crag","Islands/R3_Island_Crag","Islands/R2_Island_Crag","Islands/R2_Island_Crag"};
   var prefab=Resources.Load<GameObject>(cragPaths[Mathf.Clamp(realm,0,cragPaths.Length-1)]);
   for(int i=0;i<12;i++){
    float ang=i*(Mathf.PI*2f/12f)+.25f;
    float dist=84f+(i%3)*18f;
    float y=-8f+(i%4)*5.5f;
    Vector3 pos=new Vector3(Mathf.Cos(ang)*dist,y,(realm>=4?0f:55f)+Mathf.Sin(ang)*dist);
    GameObject isle;
    if(prefab){
     isle=Object.Instantiate(prefab,transform,false);
     isle.name="Distant horizon silhouette";
     foreach(var c in isle.GetComponentsInChildren<Collider>(true)){c.enabled=false;Destroy(c);}
     float sc=1.4f+(i%4)*.45f;isle.transform.localScale=Vector3.one*sc;
     isle.transform.localRotation=Quaternion.Euler(0,i*43f,0);
    }else{
     isle=GameObject.CreatePrimitive(PrimitiveType.Cube);
     isle.name="Distant horizon silhouette";
     var c=isle.GetComponent<Collider>();if(c)Destroy(c);
     isle.transform.SetParent(transform,false);
     isle.transform.localScale=new Vector3(14f+(i%3)*4f,10f+(i%2)*4f,12f);
     isle.transform.localRotation=Quaternion.Euler(0,i*37f,0);
    }
    isle.transform.localPosition=pos;
    foreach(var r in isle.GetComponentsInChildren<Renderer>(true)){
     r.sharedMaterial=horizonMaterial;
     r.shadowCastingMode=ShadowCastingMode.Off;
     r.receiveShadows=false;
    }
    islets.Add(isle.transform);
    isletBase.Add(pos.y);
   }
  }

  void CreateHorizon(Color sky,Color fog){
   if(RealmGraphics.Current==RealmGraphics.Tier.Low)return;
   horizonMaterial=new Material(Shader.Find("Standard")){
    name="HorizonSilhouette_"+realm,
    color=Color.Lerp(fog,sky,.42f),
    enableInstancing=true
   };
   horizonMaterial.SetFloat("_Glossiness",.08f);
   horizonMaterial.SetFloat("_Metallic",0f);
  }

  void CreateRouteLandmarks(){
   for(int i=0;i<3;i++){
    float z=20+i*32;float side=i%2==0?-1:1;var root=new GameObject("Realm route landmark");root.transform.SetParent(transform,false);root.transform.localPosition=new Vector3(side*12.5f,-.2f,z);
    Color stone=realm==0?new Color(.15f,.28f,.2f):realm==1?new Color(.35f,.21f,.14f):realm==2?new Color(.22f,.38f,.52f):new Color(.24f,.16f,.19f);
    var pillar=Art.Shape("Landmark monolith",PrimitiveType.Cylinder,Vector3.up*3.3f,new Vector3(1.15f,3.3f,1.15f),stone,root.transform);SetDecorative(pillar);
    var crown=Art.Shape("Landmark lens",PrimitiveType.Sphere,Vector3.up*6.55f,Vector3.one*.63f,Color.Lerp(accent,Color.white,.28f),root.transform);SetDecorative(crown);
    var ring=Art.Ring(Vector3.up*6.25f,1.05f,accent,root.transform);foreach(Transform piece in ring.transform)SetDecorative(piece.gameObject);
    var pr=pillar.GetComponent<Renderer>();if(pr)pr.enabled=false;
    var cr=crown.GetComponent<Renderer>();if(cr)cr.enabled=false;
    foreach(var r in ring.GetComponentsInChildren<Renderer>(true))r.enabled=false;
   }
  }

  void CreateAmbientMotes(){
   moteMaterial=new Material(Shader.Find("Sprites/Default"));moteMaterial.name="Realm ambient mote";moteMaterial.color=Color.Lerp(accent,Color.white,.42f);moteMaterial.renderQueue=3000;
   int count=realm==0?22:realm==1?18:realm==2?24:28;
   var random=new System.Random(realm*977+41);
   for(int i=0;i<count;i++){
    float x=(float)(random.NextDouble()-.5)*24f;float y=.45f+(float)random.NextDouble()*4.7f;float z=-9+(float)random.NextDouble()*126f;
    var mote=Art.Shape("Ambient mote",PrimitiveType.Sphere,new Vector3(x,y,z),Vector3.one*(realm==1?.045f:.065f),Color.white,transform);
    var renderer=mote.GetComponent<Renderer>();renderer.sharedMaterial=moteMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    motes.Add(mote.transform);
   }
  }

  static void SetDecorative(GameObject go){var renderer=go.GetComponent<Renderer>();if(renderer){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}}

  void Update(){
   if(!RealmGame.I||RealmGame.I.Screen!=GameScreen.Playing||!RealmGame.I.Player)return;
   if(realm>=4){for(int r=0;r<rain.Count;r++)if(rain[r])rain[r].transform.position=RealmGame.I.Player.transform.position+new Vector3((r-1)*15,13,0);}
   moteTime+=Time.deltaTime;
   for(int i=0;i<motes.Count;i++)if(motes[i]){
    var mote=motes[i];float phase=i*.73f+moteTime*(realm==1?.42f:.6f);Vector3 p=mote.localPosition;
    p.x+=Mathf.Sin(phase)*Time.deltaTime*(realm==1?.72f:.24f);p.y+=Mathf.Cos(phase*1.7f)*Time.deltaTime*.09f;
    if(p.x>14)p.x=-14;if(p.x<-14)p.x=14;if(p.y>5.7f)p.y=.35f;mote.localPosition=p;
    float pulse=.55f+Mathf.Sin(phase*2.2f)*.32f;mote.localScale=Vector3.one*(realm==1?.035f:.047f)*(1f+pulse);
   }
   for(int i=0;i<islets.Count;i++)if(islets[i]){
    var isle=islets[i];Vector3 p=isle.localPosition;
    p.y=isletBase[i]+Mathf.Sin(moteTime*.45f+i*1.7f)*.65f;isle.localPosition=p;
   }
   for(int i=0;i<aurora.Count;i++)if(aurora[i]){
    var band=aurora[i];
    float pulse=.5f+.5f*Mathf.Sin(moteTime*.5f+i*1.3f);
    band.localPosition=new Vector3(band.localPosition.x+Mathf.Sin(moteTime*.2f+i)*Time.deltaTime*.35f,band.localPosition.y,band.localPosition.z);
    band.localScale=new Vector3(38,8+2*(i%3)+pulse*2.5f,1);
   }
   // Stormveil dynamic lightning flashes (skip on Low tier).
   if(realm==4&&fillLight&&RealmGraphics.Current!=RealmGraphics.Tier.Low){
    float now=Time.unscaledTime;
    if(now>=nextLightning){
     lightningUntil=now+.22f;
     nextLightning=now+Random.Range(7f,15f);
     var post=Camera.main?Camera.main.GetComponent<RealmPostFx>():null;
     if(post)post.Kick(.14f);
     var g=RealmGame.I;
     if(g&&g.Audio)g.Audio.PlaySpatial("boss",g.Player.transform.position+Random.onUnitSphere*11f,4f,18f,.22f);
    }
    if(now<lightningUntil){
     float t=1f-(lightningUntil-now)/.22f;
     float flash=t<.3f?1f:(t<.55f?.15f:.75f);
     bool rf=RealmGame.I&&RealmGame.I.Save!=null&&RealmGame.I.Save.reducedFlash;
     fillLight.intensity=Mathf.Lerp(fillBaseIntensity,rf?fillBaseIntensity+.28f:1.65f,flash);
     fillLight.color=Color.Lerp(fillBaseColor,new Color(.82f,.92f,1f),flash);
    }else{
     fillLight.intensity=fillBaseIntensity;
     fillLight.color=fillBaseColor;
    }
   }
  }

  void OnDestroy(){
   if(moteMaterial)Destroy(moteMaterial);
   if(cloudMaterial)Destroy(cloudMaterial);
   if(auroraMaterial)Destroy(auroraMaterial);
   if(liquidMaterial)Destroy(liquidMaterial);
   if(horizonMaterial)Destroy(horizonMaterial);
   foreach(var r in rain)if(r)Destroy(r);
  }
 }
}
