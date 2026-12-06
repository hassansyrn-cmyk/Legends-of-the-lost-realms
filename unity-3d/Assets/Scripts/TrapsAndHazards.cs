using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // =========================================================================
 // 1. RETRACTABLE FLOOR SPIKE TRAP
 // =========================================================================
 public sealed class SpikeTrap:MonoBehaviour {
  Transform spikeRoot;Color trapColor;
  float timer,phaseOffset;enum State{Dormant,Telegraph,Active,Retract}State state=State.Dormant;
  Vector3 baseLocal;
  float thrustHeight=2.3f;
  static Material baseMatInst;
  public static Material GetBaseMaterial(){
   if(!baseMatInst){
    var tex=Resources.Load<Texture2D>("Props/Textures/ColorPaletteRED");
    baseMatInst=new Material(Shader.Find("Standard")){name="GrateTrap_Mat",color=Color.white};
    if(tex)baseMatInst.mainTexture=tex;
    baseMatInst.SetFloat("_Metallic",.45f);baseMatInst.SetFloat("_Glossiness",.45f);
   }
   return baseMatInst;
  }
  public static Material GetSpikesMaterial(Color accent){
   var tex=Resources.Load<Texture2D>("Props/Textures/ColorPaletteRED");
   var mat=new Material(Shader.Find("Standard")){name="SpikeTrap_Mat",color=Color.Lerp(Color.white,accent,.25f)};
   if(tex)mat.mainTexture=tex;
   mat.SetFloat("_Metallic",.75f);mat.SetFloat("_Glossiness",.6f);
   return mat;
  }

  public static SpikeTrap Place(Transform parent,Vector3 localPos,Color accent){
   var go=new GameObject("Spike Trap");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
   var gratePrefab=Resources.Load<GameObject>("Props/GrateTrapD");
   var spearPrefab=Resources.Load<GameObject>("Props/SpearD");
   var trap=go.AddComponent<SpikeTrap>();
   trap.trapColor=accent;trap.phaseOffset=Random.value*1.5f;

   if(gratePrefab&&spearPrefab){
    var grateObj=Instantiate(gratePrefab,go.transform,false);
    grateObj.name="GrateFrame";
    grateObj.transform.localPosition=Vector3.zero;
    grateObj.transform.localRotation=Quaternion.identity;
    var bMat=GetBaseMaterial();
    foreach(var r in grateObj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=bMat;

    var spikes=new GameObject("Spikes");spikes.transform.SetParent(go.transform,false);
    spikes.transform.localPosition=new Vector3(0,-2.1f,0);
    var sMat=GetSpikesMaterial(accent);

    Vector2[] spearPositions=new Vector2[]{
     new Vector2(-0.70f, 0.67f),
     new Vector2( 0.00f, 0.67f),
     new Vector2( 0.68f, 0.67f),
     new Vector2(-0.70f, 0.00f),
     new Vector2( 0.68f, 0.00f),
     new Vector2(-0.70f,-0.67f),
     new Vector2( 0.00f,-0.67f),
     new Vector2( 0.68f,-0.67f)
    };

     foreach(var p in spearPositions){
      var sp=Instantiate(spearPrefab,spikes.transform,false);
      sp.name="Spear";
      sp.transform.localPosition=new Vector3(p.x,0,p.y);
      sp.transform.localRotation=Quaternion.Euler(0,-90f,0);
      foreach(var r in sp.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=sMat;
     }

    trap.spikeRoot=spikes.transform;trap.baseLocal=spikes.transform.localPosition;
    trap.thrustHeight=2.3f;
   }else{
    // Fallback if 3D assets not present
    Art.Shape("TrapRim",PrimitiveType.Cube,new Vector3(0,.04f,0),new Vector3(2.1f,.12f,2.1f),new Color(.18f,.18f,.2f),go.transform);
    Art.Shape("TrapGrate",PrimitiveType.Cube,new Vector3(0,.05f,0),new Vector3(1.75f,.1f,1.75f),new Color(.08f,.08f,.1f),go.transform);
    var spikes=new GameObject("Spikes");spikes.transform.SetParent(go.transform,false);spikes.transform.localPosition=new Vector3(0,-.35f,0);
    Color spikeCol=Color.Lerp(Color.gray,accent,.35f);
    for(int x=-1;x<=1;x++){
     for(int z=-1;z<=1;z++){
      var tip=Art.Shape("SpikeTip",PrimitiveType.Cube,new Vector3(x*.55f,.42f,z*.55f),new Vector3(.12f,.75f,.12f),spikeCol,spikes.transform);
      tip.transform.localRotation=Quaternion.Euler(4,x*15+z*10,4);
     }
    }
    trap.spikeRoot=spikes.transform;trap.baseLocal=spikes.transform.localPosition;
    trap.thrustHeight=1.05f;
    }
    TrapArt.Reserve(parent,localPos,1.2f);
    return trap;
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   timer+=Time.deltaTime;
   switch(state){
    case State.Dormant:
     spikeRoot.localPosition=baseLocal;
     if(timer>=2.2f+phaseOffset){state=State.Telegraph;timer=0;phaseOffset=0;}
     break;
    case State.Telegraph:
     // Rattle spikes and warn with sound/sparks
     float shake=Mathf.Sin(timer*45f)*.02f;
     spikeRoot.localPosition=baseLocal+Vector3.up*(thrustHeight*.18f+shake);
     if(timer<.05f)g.TrapSound("trap_warning",transform.position,2.5f,13f,0.6f);
     if(timer>=.65f){
      state=State.Active;timer=0;g.TrapSound("trap_spikes",transform.position,3f,15f,1.0f);
     }
     break;
    case State.Active:
     // Fully thrust upward
     spikeRoot.localPosition=baseLocal+Vector3.up*thrustHeight;
     // Damage player if in range
     Vector3 pPos=g.Player.transform.position;
     Vector3 delta=pPos-transform.position;
     if(Mathf.Abs(delta.x)<1.05f&&Mathf.Abs(delta.z)<1.05f&&delta.y>-.2f&&delta.y<1.3f){
      g.Player.Damage(1,transform.position);
     }
     // Damage enemies walking into the trap
     if(g.Enemies!=null){
      foreach(var foe in g.Enemies){
       if(!foe||foe.Health<=0)continue;
       Vector3 fd=foe.transform.position-transform.position;
       if(Mathf.Abs(fd.x)<1.1f&&Mathf.Abs(fd.z)<1.1f&&Mathf.Abs(fd.y)<1.3f){
        foe.HitByTrap(2f,0,false,Vector3.up);
       }
      }
     }
     if(timer>=1.1f){state=State.Retract;timer=0;}
     break;
    case State.Retract:
     float t=Mathf.Clamp01(timer/.35f);
     spikeRoot.localPosition=Vector3.Lerp(baseLocal+Vector3.up*thrustHeight,baseLocal,t);
     if(timer>=.35f){state=State.Dormant;timer=0;}
     break;
   }
  }
 }

 // =========================================================================
 // 2. TRAVERSING SAW BLADE TRAP
 // =========================================================================
 public sealed class SawTrap:MonoBehaviour {
  Transform carriage;
  Transform bladeSpinRoot;
  AudioSource audioSource;
  float halfLength;
  float speed=2.8f;
  bool forward=true;
  float pauseTimer;
  float curX;

  public static SawTrap Place(Transform parent,Vector3 startLocal,Vector3 endLocal,Color accent){
   Vector3 mid=(startLocal+endLocal)*.5f;
   // If parent is World root, find the island under mid so the trap is parented to the moving platform
   if(parent&&parent.GetComponent<RealmWorld>()!=null){
    RaycastHit rh;
    Vector3 worldMid=parent.TransformPoint(mid);
    if(Physics.Raycast(worldMid+Vector3.up*8f,Vector3.down,out rh,16f,~0,QueryTriggerInteraction.Ignore)){
     Transform t=rh.transform;
     while(t!=null&&t!=parent){
      if(t.name=="Island"){
       startLocal=t.InverseTransformPoint(parent.TransformPoint(startLocal));
       endLocal=t.InverseTransformPoint(parent.TransformPoint(endLocal));
       mid=(startLocal+endLocal)*.5f;
       parent=t;
       break;
      }
      t=t.parent;
     }
    }
   }

   var go=new GameObject("Saw Trap");
   go.transform.SetParent(parent,false);
   go.transform.localPosition=mid;

   Vector3 dir=endLocal-startLocal;
   float length=dir.magnitude;
   if(length<0.2f){length=3.2f;dir=Vector3.right;}
    Vector3 normDir=dir.normalized;
    go.transform.localRotation=Quaternion.FromToRotation(Vector3.right,normDir);
    // Claim the whole rail so props never scatter onto the track and later
    // traps steer clear of the carriage lane.
    TrapArt.Reserve(parent,startLocal,1.2f);
    TrapArt.Reserve(parent,mid,1.2f);
    TrapArt.Reserve(parent,endLocal,1.2f);

   // 1. Runic rail/track along local X
   var trackPrefab=Resources.Load<GameObject>("Props/RunicTrack");
   if(trackPrefab){
    var tr=Instantiate(trackPrefab,go.transform,false);
    tr.name="RunicTrack";
    tr.transform.localPosition=Vector3.zero;
    tr.transform.localRotation=Quaternion.identity;
    tr.transform.localScale=new Vector3(length/4.4f,1f,1f);
    var tTex=Resources.Load<Texture2D>("Props/Textures/RunicTrack_basecolor");
    if(tTex){
     var tmat=new Material(Shader.Find("Standard")){name="RunicTrack_Mat"};
     tmat.mainTexture=tTex;tmat.SetFloat("_Glossiness",.3f);
     foreach(var r in tr.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=tmat;
    }
   }else{
    Art.Shape("SawTrack",PrimitiveType.Cube,Vector3.zero,new Vector3(length,.08f,.35f),new Color(.12f,.12f,.15f),go.transform);
   }
   var trackCol=go.AddComponent<BoxCollider>();
   trackCol.center=new Vector3(0,.13f,0);
   trackCol.size=new Vector3(length,.26f,.95f);

   // 2. Carriage traversing along local X inside track groove (local Z = 0)
   // Formula: minPos = -halfRail + bladeRadius + safetyMargin; maxPos = halfRail - bladeRadius - safetyMargin
   float halfRail=length*.5f;
   float bladeRadius=.925f;
   float safetyMargin=.15f;
   float halfLen=Mathf.Max(.2f,halfRail-bladeRadius-safetyMargin);

   var carriageObj=new GameObject("SawCarriage");
   carriageObj.transform.SetParent(go.transform,false);
   carriageObj.transform.localPosition=new Vector3(-halfLen,.40f,0f);

   // 3. Saw blade spinning root (spins around local Z axis - its true axle)
   var bladeSpin=new GameObject("BladeSpinRoot");
   bladeSpin.transform.SetParent(carriageObj.transform,false);
   bladeSpin.transform.localPosition=Vector3.zero;
   bladeSpin.transform.localRotation=Quaternion.identity;

   var sawPrefab=Resources.Load<GameObject>("Props/RunicSaw")??Resources.Load<GameObject>("Props/SawBlade");
   if(sawPrefab){
    var sawObj=Instantiate(sawPrefab,bladeSpin.transform,false);
    sawObj.name="RunicSawMesh";
    sawObj.transform.localPosition=Vector3.zero;
    sawObj.transform.localRotation=Quaternion.identity;
    sawObj.transform.localScale=Vector3.one;
    var sTex=Resources.Load<Texture2D>("Props/Textures/RunicSaw_basecolor");
    if(sTex){
     var smat=new Material(Shader.Find("Standard")){name="RunicSaw_Mat"};
     smat.mainTexture=sTex;smat.SetFloat("_Glossiness",.45f);
     foreach(var r in sawObj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=smat;
    }
   }else{
    var disc=Art.Shape("BladeDisc",PrimitiveType.Cylinder,Vector3.zero,new Vector3(1.35f,.05f,1.35f),Color.Lerp(Color.white,accent,.25f),bladeSpin.transform);
    disc.transform.localRotation=Quaternion.Euler(90f,0,0);
    var hub=Art.Shape("BladeHub",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.45f,.12f,.45f),new Color(.2f,.2f,.22f),bladeSpin.transform);
    hub.transform.localRotation=Quaternion.Euler(90f,0,0);
    for(int i=0;i<6;i++){
     float ang=i*60f*Mathf.Deg2Rad;
     var tooth=Art.Shape("Tooth",PrimitiveType.Cube,new Vector3(Mathf.Cos(ang)*.65f,Mathf.Sin(ang)*.65f,0f),new Vector3(.24f,.04f,.24f),Color.white,bladeSpin.transform);
     tooth.transform.localRotation=Quaternion.Euler(0,0,i*60f+25f);
    }
   }

   var st=go.AddComponent<SawTrap>();
   st.carriage=carriageObj.transform;
   st.bladeSpinRoot=bladeSpin.transform;
   st.halfLength=halfLen;
   st.curX=-halfLen;

   var audio=go.AddComponent<AudioSource>();
   var clip=Resources.Load<AudioClip>("Audio/sfx_trap_saw_loop");
   if(clip){
    audio.clip=clip;audio.loop=true;audio.playOnAwake=false;
    audio.spatialBlend=1f;audio.minDistance=2.5f;audio.maxDistance=14f;
    audio.rolloffMode=AudioRolloffMode.Linear;audio.volume=0f;audio.pitch=0.88f;
   }
   st.audioSource=audio;
   return st;
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player){if(audioSource&&audioSource.isPlaying)audioSource.Pause();return;}
   // Spin around local Z (the circular blade's axle)
   float spinDir=forward?-1f:1f;
   if(bladeSpinRoot)bladeSpinRoot.Rotate(0,0,spinDir*840f*Time.deltaTime,Space.Self);

   // Distance-attenuated continuous sound: only audible when close, fades smoothly with distance
   if(audioSource&&audioSource.clip){
    if(!g.Save.sound||g.Screen!=GameScreen.Playing){
     if(audioSource.isPlaying)audioSource.Pause();
    }else{
     float d=Vector3.Distance(carriage?carriage.position:transform.position,g.Player.transform.position);
     if(d>=14f){
      if(audioSource.isPlaying)audioSource.Pause();
     }else{
      float t=Mathf.Clamp01(1f-(d-2.5f)/11.5f);
      audioSource.volume=t*t*0.35f;
      if(!audioSource.isPlaying)audioSource.Play();
     }
    }
   }

   if(pauseTimer>0){pauseTimer-=Time.deltaTime;return;}

   // Move carriage strictly along local X between -halfLength and +halfLength
   float targetX=forward?halfLength:-halfLength;
   curX=Mathf.MoveTowards(curX,targetX,speed*Time.deltaTime);
   if(carriage)carriage.localPosition=new Vector3(curX,.40f,0f);

   if(Mathf.Abs(curX-targetX)<.02f){
    forward=!forward;pauseTimer=.35f;
    Vector3 sparkPos=carriage?carriage.position:transform.position;
    HitSpark.Burst(sparkPos+Vector3.up*.2f,Vector3.up,new Color(1f,.85f,.3f),8);
    g.TrapSound("impact",sparkPos,3f,14f,0.5f);
   }

   // Hazard damage in world space
   Vector3 hitPos=carriage?carriage.position:transform.position;
   Vector3 pPos=g.Player.transform.position;
   if(Vector3.Distance(hitPos,pPos+Vector3.up*.8f)<1.2f){
    Vector3 knock=pPos-hitPos;knock.y=0;
    if(g.Player.Damage(1,hitPos)){
     HitSpark.Burst(pPos+Vector3.up*.8f,knock.normalized,new Color(1f,.9f,.4f),12);
     g.TrapSound("impact",hitPos,3f,15f,0.8f);
    }
   }
   if(g.Enemies!=null){
    foreach(var foe in g.Enemies){
     if(!foe||foe.Health<=0)continue;
     Vector3 fPos=foe.transform.position;
     if(Vector3.Distance(hitPos,fPos+Vector3.up*.8f)<1.2f){
      Vector3 fKnock=fPos-hitPos;fKnock.y=0;
      foe.HitByTrap(2f,0,false,fKnock.normalized);
     }
    }
   }
  }
 }

 // =========================================================================
 // 3. VOLCANIC MAGMA / STEAM FIRE GEYSER
 // =========================================================================
 public sealed class FireGeyser:MonoBehaviour {
  GameObject plume;Light plumeLight;float timer,cycleOffset;
  enum Phase{Dormant,Warning,Erupting}Phase phase=Phase.Dormant;
  Color geyserCol;
   public static FireGeyser Place(Transform parent,Vector3 localPos,Color accent){
    var go=new GameObject("Fire Geyser");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
    TrapArt.Reserve(parent,localPos,1.4f);
    // Volcanic stone crater
    var ventPrefab=Resources.Load<GameObject>("Props/LavaVent");
    if(ventPrefab){
     var vent=Instantiate(ventPrefab,go.transform,false);
     vent.name="LavaVentVisual";vent.transform.localPosition=Vector3.zero;
     vent.transform.localScale=Vector3.one;
     var vTex=Resources.Load<Texture2D>("Props/Textures/LavaVent_basecolor");
     if(vTex){
      var vmat=new Material(Shader.Find("Standard")){name="LavaVent_Mat"};
      vmat.mainTexture=vTex;
      foreach(var vr in vent.GetComponentsInChildren<Renderer>(true))vr.sharedMaterial=vmat;
     }
    }else{
     Art.Shape("CraterRim",PrimitiveType.Cylinder,new Vector3(0,.06f,0),new Vector3(1.8f,.14f,1.8f),new Color(.22f,.18f,.16f),go.transform);
     Art.Shape("VentCenter",PrimitiveType.Cylinder,new Vector3(0,.08f,0),new Vector3(1.1f,.12f,1.1f),new Color(.4f,.12f,.05f),go.transform);
    }
   // Flame column (deactivated by default)
   var p=Art.Shape("FlameColumn",PrimitiveType.Cylinder,Vector3.up*1.75f,new Vector3(.85f,3.5f,.85f),new Color(1f,.45f,.12f),go.transform);
   var r=p.GetComponent<Renderer>();
   var mat=new Material(Shader.Find("Sprites/Default"));mat.color=new Color(1f,.55f,.15f,.65f);r.sharedMaterial=mat;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   var lgo=new GameObject("FlameLight");lgo.transform.SetParent(go.transform,false);lgo.transform.localPosition=Vector3.up*1.8f;
   var light=lgo.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1f,.5f,.1f);light.range=6f;light.intensity=0f;
   p.SetActive(false);
   var fg=go.AddComponent<FireGeyser>();
   fg.plume=p;fg.plumeLight=light;fg.geyserCol=accent;fg.cycleOffset=Random.value*1.8f;
   return fg;
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   timer+=Time.deltaTime;
   switch(phase){
    case Phase.Dormant:
     if(plume.activeSelf)plume.SetActive(false);
     if(plumeLight.intensity>0)plumeLight.intensity=0;
     if(timer>=2.6f+cycleOffset){phase=Phase.Warning;timer=0;cycleOffset=0;}
     break;
    case Phase.Warning:
     // Smoke/rumble telegraph
     if(timer<.05f){g.TrapSound("impact",transform.position,3f,14f,0.7f);}
     if(timer>=.8f){
      phase=Phase.Erupting;timer=0;
      plume.SetActive(true);plumeLight.intensity=1.8f;
      g.TrapSound("trap_fire",transform.position,3.5f,16f,1.0f);
      Vfx.Play("ga_vfx_FireBall_01",transform.position+Vector3.up*1.5f,Quaternion.Euler(-90,0,0),1.1f);
     }
     break;
    case Phase.Erupting:
     // Swirling column and pulse
     plume.transform.localScale=new Vector3(.85f+Mathf.Sin(timer*25f)*.15f,3.5f,.85f+Mathf.Cos(timer*25f)*.15f);
     plume.transform.Rotate(0,360f*Time.deltaTime,0,Space.Self);
     Vector3 pPos=g.Player.transform.position;
     Vector3 d=pPos-transform.position;
     if(Mathf.Abs(d.x)<1.1f&&Mathf.Abs(d.z)<1.1f&&d.y>-0.2f&&d.y<3.8f){
      if(g.Player.Damage(1,transform.position)){
       g.Player.Bounce(9.2f);
      }
     }
     if(g.Enemies!=null){
      foreach(var foe in g.Enemies){
       if(!foe||foe.Health<=0)continue;
       Vector3 fd=foe.transform.position-transform.position;
       if(Mathf.Abs(fd.x)<1.2f&&Mathf.Abs(fd.z)<1.2f&&fd.y>-0.2f&&fd.y<3.8f){
        foe.HitByTrap(3f,0,false,Vector3.up);
       }
      }
     }
     if(timer>=1.2f){phase=Phase.Dormant;timer=0;}
     break;
   }
  }
 }

 // =========================================================================
 // 4. SWINGING PENDULUM GUILLOTINE
 // =========================================================================
 public sealed class PendulumTrap:MonoBehaviour {
  Transform pivot,blade;float phase,speed=2.4f,maxAngle=55f;bool wasCenter;
   public static PendulumTrap Place(Transform parent,Vector3 localPos,float width,Color accent){
    var go=new GameObject("Pendulum Trap");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
    // Claim the swing corridor so crates never land in the blade's path.
    TrapArt.Reserve(parent,localPos,1.3f);
    TrapArt.Reserve(parent,localPos+new Vector3(2f,0,0),1.3f);
    TrapArt.Reserve(parent,localPos+new Vector3(-2f,0,0),1.3f);
   // Overhead archway placed on Ignore Raycast layer (2) so FollowCamera is never blocked!
   var archRoot=new GameObject("Archway");archRoot.transform.SetParent(go.transform,false);
   archRoot.layer=2;
   var archPrefab=Resources.Load<GameObject>("Props/CelticArch");
   if(archPrefab){
    var arch=Instantiate(archPrefab,archRoot.transform,false);
    arch.name="CelticArch";arch.transform.localPosition=Vector3.zero;
    arch.transform.localScale=new Vector3(width/4.6f,1f,1f);
    var aTex=Resources.Load<Texture2D>("Props/Textures/CelticArch_basecolor");
    if(aTex){
     var amat=new Material(Shader.Find("Standard")){name="CelticArch_Mat"};
     amat.mainTexture=aTex;amat.SetFloat("_Glossiness",.25f);
     foreach(var r in arch.GetComponentsInChildren<Renderer>(true)){r.sharedMaterial=amat;r.gameObject.layer=2;}
    }
   }else{
    for(int side=-1;side<=1;side+=2){
     var col=Art.Shape("ArchPillar",PrimitiveType.Cube,new Vector3(side*(width*.5f),2.5f,0),new Vector3(.65f,5.0f,.65f),new Color(.2f,.22f,.25f),archRoot.transform);
     col.layer=2;
    }
    var lintel=Art.Shape("ArchLintel",PrimitiveType.Cube,new Vector3(0,5.0f,0),new Vector3(width+1.1f,.6f,.8f),new Color(.16f,.18f,.2f),archRoot.transform);
    lintel.layer=2;
   }
   // Swinging pendulum rod & blade mounted at top pivot
   var pivotGo=new GameObject("Pivot");pivotGo.transform.SetParent(go.transform,false);pivotGo.transform.localPosition=new Vector3(0,4.2f,0);
   Transform bladeHitPoint=null;
   var bladePrefab=Resources.Load<GameObject>("Props/GuillotineBlade");
   if(bladePrefab){
    var bladeObj=Instantiate(bladePrefab,pivotGo.transform,false);
    bladeObj.name="GuillotineBladeVisual";
    bladeObj.transform.localPosition=Vector3.zero;
    bladeObj.transform.localRotation=Quaternion.identity;
    bladeObj.transform.localScale=Vector3.one;
    var bTex=Resources.Load<Texture2D>("Props/Textures/GuillotineBlade_basecolor");
    if(bTex){
     var bmat=new Material(Shader.Find("Standard")){name="Guillotine_Mat"};
     bmat.mainTexture=bTex;bmat.SetFloat("_Glossiness",.35f);
     foreach(var r in bladeObj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=bmat;
    }
    var anchor=new GameObject("BladeHitAnchor");anchor.transform.SetParent(pivotGo.transform,false);
    anchor.transform.localPosition=new Vector3(0,-3.2f,0);
    bladeHitPoint=anchor.transform;
   }else{
    Art.Shape("PivotRod",PrimitiveType.Cylinder,new Vector3(0,-2.1f,0),new Vector3(.14f,4.2f,.14f),new Color(.3f,.3f,.34f),pivotGo.transform);
    var bladeGo=Art.Shape("PendulumBlade",PrimitiveType.Cube,new Vector3(0,-4.15f,0),new Vector3(1.8f,.75f,.16f),Color.Lerp(Color.white,accent,.35f),pivotGo.transform);
    bladeGo.transform.localRotation=Quaternion.Euler(0,0,15);
    bladeHitPoint=bladeGo.transform;
   }
   var pt=go.AddComponent<PendulumTrap>();
   pt.pivot=pivotGo.transform;pt.blade=bladeHitPoint;pt.phase=Random.value*6.28f;
   return pt;
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   float angle=Mathf.Sin((Time.time+phase)*speed)*maxAngle;
   if(pivot)pivot.localRotation=Quaternion.Euler(0,0,angle);
   bool center=Mathf.Abs(angle)<14f;
   if(center&&!wasCenter){
    g.TrapSound("trap_blade",blade?blade.position:transform.position,3f,14f,0.65f);
   }
   wasCenter=center;
   // Hazardous at lowest point of swing
   if(blade&&Mathf.Abs(angle)<32f){
    Vector3 bPos=blade.position;
    // Check Aster
    if(g.Player){
     Vector3 pPos=g.Player.transform.position+Vector3.up*.9f;
     if(Vector3.Distance(bPos,pPos)<1.65f){
      Vector3 knock=pPos-bPos;knock.y=0;
      if(g.Player.Damage(1,bPos)){
       HitSpark.Burst(pPos,knock.normalized,new Color(1f,.85f,.4f),14);
       g.TrapSound("impact",bPos,3f,15f);
      }
     }
    }
    // Check nearby enemies crossing the bridge
    if(g.Enemies!=null){
     foreach(var foe in g.Enemies){
      if(!foe||foe.Health<=0)continue;
      Vector3 fPos=foe.transform.position+Vector3.up*.8f;
      if(Vector3.Distance(bPos,fPos)<1.8f){
       Vector3 knock=fPos-bPos;knock.y=0.25f;
       foe.HitByTrap(3f,0,false,knock.normalized);
       HitSpark.Burst(fPos,knock.normalized,new Color(1f,.4f,.2f),14);
      }
     }
    }
   }
  }
 }

 // =========================================================================
 // 5. RUNIC BOUNCE PAD (LAUNCHER)
 // =========================================================================
 public sealed class BouncePad:MonoBehaviour {
  Transform padVisual;Vector3 baseScale=Vector3.one;float squish;Color padColor;
  public static BouncePad Place(Transform parent,Vector3 localPos,Color accent){
   var go=new GameObject("Bounce Pad");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
   // Pads are world-placed: reserve on the island below so props don't grow
   // through the pad (same island lookup as SawTrap).
   Transform risland=parent;Vector3 rlocal=localPos;
   if(parent&&parent.GetComponent<RealmWorld>()!=null){
    RaycastHit rh;
    if(Physics.Raycast(parent.TransformPoint(localPos)+Vector3.up*8f,Vector3.down,out rh,16f,~0,QueryTriggerInteraction.Ignore)){
     Transform t=rh.transform;
     while(t!=null&&t!=parent){if(t.name=="Island"){risland=t;rlocal=t.InverseTransformPoint(parent.TransformPoint(localPos));break;}t=t.parent;}
    }
   }
   TrapArt.Reserve(risland,rlocal,1.2f);
   // Ancient runic celestial dais
   var daisPrefab=Resources.Load<GameObject>("Props/CelestialDais");
   Transform padCore=null;
   if(daisPrefab){
    var dais=Instantiate(daisPrefab,go.transform,false);
    dais.name="CelestialDaisVisual";dais.transform.localPosition=Vector3.zero;
    dais.transform.localScale=Vector3.one;
    var dTex=Resources.Load<Texture2D>("Props/Textures/CelestialDais_basecolor");
    if(dTex){
     var dmat=new Material(Shader.Find("Standard")){name="CelestialDais_Mat"};
     dmat.mainTexture=dTex;dmat.SetFloat("_Glossiness",.35f);
     foreach(var r in dais.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=dmat;
    }
    padCore=dais.transform;
   }else{
    Art.Shape("DaisBase",PrimitiveType.Cylinder,new Vector3(0,.05f,0),new Vector3(2.3f,.1f,2.3f),new Color(.18f,.2f,.24f),go.transform);
    var core=Art.Shape("DaisCore",PrimitiveType.Cylinder,new Vector3(0,.09f,0),new Vector3(1.7f,.08f,1.7f),accent*.85f,go.transform);
    padCore=core.transform;
    Art.Ring(new Vector3(0,.12f,0),.7f,Color.white,go.transform);
    for(int i=0;i<4;i++){
     float ang=i*90f*Mathf.Deg2Rad;
     Art.Crystal(new Vector3(Mathf.Cos(ang)*.95f,.35f,Mathf.Sin(ang)*.95f),.45f,accent,go.transform);
    }
   }
   var bp=go.AddComponent<BouncePad>();
   bp.padVisual=padCore;bp.padColor=accent;
   return bp;
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   // Spring bounce back
   if(squish>0){
    squish-=Time.deltaTime*5f;
    float s=1f-Mathf.Sin(squish*Mathf.PI)*.35f;
    padVisual.localScale=new Vector3(baseScale.x*s,baseScale.y,baseScale.z*s);
   }
   Vector3 pPos=g.Player.transform.position;
   Vector3 d=pPos-transform.position;
   if(Mathf.Abs(d.x)<1.1f&&Mathf.Abs(d.z)<1.1f&&d.y>-.2f&&d.y<1.1f){
    // Trigger bounce
    squish=1f;
    g.Player.Bounce(15.2f);
    g.TrapSound("double_jump",transform.position,3.5f,16f);
    Vfx.Play("ga_vfx_Portal_01",transform.position+Vector3.up*.5f,Quaternion.identity,1.2f);
    KenneyPuff.Burst(transform.position+Vector3.up*.2f,padColor,12,1.2f);
   }
  }
 }

 // =========================================================================
 // 6. CRUMBLING FALLING PLATFORM
 // =========================================================================
 public sealed class CrumblePlatform:MonoBehaviour {
  public static readonly List<CrumblePlatform> All=new List<CrumblePlatform>();
  Vector3 initialOrigin,shakeOrigin;Quaternion initialRot;float shakeTimer;
  float startFallY;
  enum State{Idle,Shaking,Falling,Fallen}State state=State.Idle;
  Renderer[] renderers;Collider[] colliders;float fallVelocity;
  void OnEnable(){if(!All.Contains(this))All.Add(this);}
  void OnDisable(){All.Remove(this);}
  public static CrumblePlatform Attach(GameObject island){
   var cp=island.AddComponent<CrumblePlatform>();
   cp.initialOrigin=island.transform.position;
   cp.initialRot=island.transform.rotation;
   cp.renderers=island.GetComponentsInChildren<Renderer>();
   cp.colliders=island.GetComponentsInChildren<Collider>();
   return cp;
  }

  public void ResetPlatform(){
   transform.position=initialOrigin;transform.rotation=initialRot;
   var mi=GetComponent<MovingIsland>();
   if(mi){mi.Origin=initialOrigin;mi.enabled=true;}
   SetVisible(true);state=State.Idle;fallVelocity=0;shakeTimer=0;
  }

  public static void ResetAll(){
   for(int i=All.Count-1;i>=0;i--)if(All[i])All[i].ResetPlatform();
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   switch(state){
    case State.Idle:
     // Detect player landing on platform
     bool onIt=IsPlayerOn(g.Player);
     if(onIt){
      var mi=GetComponent<MovingIsland>();
      if(mi)mi.enabled=false;
      shakeOrigin=transform.position;
      state=State.Shaking;shakeTimer=0;
      g.TrapSound("trap_warning",transform.position,3f,13f,0.7f);
     }
     break;
    case State.Shaking:
     shakeTimer+=Time.deltaTime;
     float sx=Mathf.Sin(shakeTimer*50f)*.06f;float sz=Mathf.Cos(shakeTimer*45f)*.06f;
     transform.position=shakeOrigin+new Vector3(sx,0,sz);
     if(shakeTimer>=.75f){
      state=State.Falling;fallVelocity=0;startFallY=transform.position.y;
      g.TrapSound("impact",transform.position,3.5f,15f,0.9f);
      KenneyPuff.Burst(transform.position+Vector3.up*.2f,new Color(.6f,.55f,.45f),12,1.2f);
     }
     break;
    case State.Falling:
     fallVelocity+=28f*Time.deltaTime;
     Vector3 delta=Vector3.down*fallVelocity*Time.deltaTime;
     transform.position+=delta;
     if(g.Enemies!=null){
      foreach(var foe in g.Enemies){
       if(!foe||foe.Health<=0)continue;
       if(Physics.Raycast(foe.transform.position+Vector3.up*.5f,Vector3.down,out var fhit,1.6f,~0,QueryTriggerInteraction.Ignore)&&fhit.transform.IsChildOf(transform)){
        foe.CarryByPlatform(delta);
        if(foe.transform.position.y<startFallY-12f)foe.HitByTrap(999f,0,false,Vector3.down);
       }
      }
     }
     if(transform.position.y<startFallY-18f){
      SetVisible(false);state=State.Fallen;
     }
     break;
    case State.Fallen:
     // Permanently fallen: does not go back up while player is in stage
     break;
   }
  }

  void SetVisible(bool v){
   if(renderers!=null)foreach(var r in renderers)if(r)r.enabled=v;
   if(colliders!=null)foreach(var c in colliders)if(c)c.enabled=v;
  }
  bool IsPlayerOn(Hero player){
   if(!player||!player.Controller)return false;
   Vector3 foot=player.transform.position;
   var hits=Physics.RaycastAll(foot+Vector3.up*.6f,Vector3.down,1.2f,~0,QueryTriggerInteraction.Ignore);
   for(int i=0;i<hits.Length;i++){
    var h=hits[i];
    if(h.collider==player.Controller||h.transform==player.transform||h.transform.IsChildOf(player.transform))continue;
    if(h.transform==transform||h.transform.IsChildOf(transform)){
     if(foot.y>=h.point.y-.35f&&foot.y<=h.point.y+.85f)return true;
    }
   }
   Vector3 lf=transform.InverseTransformPoint(foot);
   if(Mathf.Abs(lf.x)<=2.3f&&Mathf.Abs(lf.z)<=2.3f&&lf.y>=-0.45f&&lf.y<=0.85f)return true;
   return false;
  }
 }

 // =========================================================================
 // 7. AETHER SPEED RING (MID-AIR BOOST)
 // =========================================================================
 public sealed class SpeedRing:MonoBehaviour {
  Vector3 boostDir;float cooldown;
  public static SpeedRing Place(Transform parent,Vector3 localPos,Vector3 direction,Color accent){
   var go=new GameObject("Aether Speed Ring");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
   go.transform.rotation=Quaternion.LookRotation(direction);
   TrapArt.Reserve(parent,localPos,3.2f);
   var ringPrefab=Resources.Load<GameObject>("Props/RunicSpeedRing");
   if(ringPrefab){
    var ring=Instantiate(ringPrefab,go.transform,false);
    ring.name="RunicRingVisual";ring.transform.localPosition=Vector3.zero;
    ring.transform.localScale=Vector3.one;
    var rTex=Resources.Load<Texture2D>("Props/Textures/RunicSpeedRing_basecolor");
    if(rTex){
     var rmat=new Material(Shader.Find("Standard")){name="RunicRing_Mat"};
     rmat.mainTexture=rTex;rmat.SetFloat("_Glossiness",.35f);
     foreach(var r in ring.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=rmat;
    }
   }else{
    Art.Ring(Vector3.zero,1.4f,accent,go.transform);
    Art.Ring(Vector3.zero,1.6f,Color.white*.8f,go.transform);
   }
   var sr=go.AddComponent<SpeedRing>();sr.boostDir=direction.normalized;
   return sr;
  }

  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player)return;
   transform.Rotate(0,0,45f*Time.deltaTime,Space.Self);
   if(cooldown>0){cooldown-=Time.deltaTime;return;}
   if(Vector3.Distance(transform.position,g.Player.transform.position+Vector3.up*.9f)<1.6f){
    cooldown=1.5f;
    g.Player.Boost(boostDir*13f);
    g.Player.Energy=Mathf.Min(100,g.Player.Energy+35f);
    g.Sound("player_dash");
    Vfx.Play("ga_vfx_Hyperdrive_01",transform.position,Quaternion.LookRotation(boostDir),1.1f);
   }
  }
 }

 // =========================================================================
 // 8. EXPLOSIVE ELEMENTAL BARREL
 // =========================================================================
 public sealed class ExplosiveBarrel:MonoBehaviour {
  public static readonly List<ExplosiveBarrel> All=new List<ExplosiveBarrel>();
  internal bool EncounterLane {get;private set;}
  Color barrelColor;bool exploded;float chainAt=-1f;
  public static void Place(Transform parent,Vector3 localPos)=>Place(parent,localPos,new Color(1f,.42f,.14f));
  public static void Place(Transform parent,Vector3 localPos,Color color,bool encounterLane=false){
   var go=new GameObject("Explosive barrel");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
   var b=go.AddComponent<ExplosiveBarrel>();b.barrelColor=color;b.EncounterLane=encounterLane;
   Art.Shape("BarrelBody",PrimitiveType.Cylinder,Vector3.up*.4f,new Vector3(.48f,.4f,.48f),new Color(.55f,.2f,.12f),go.transform);
   Art.Shape("IronBand",PrimitiveType.Cylinder,Vector3.up*.4f,new Vector3(.52f,.09f,.52f),new Color(.2f,.2f,.2f),go.transform);
   Art.Ring(Vector3.up*.42f,.3f,new Color(1f,.6f,.1f),go.transform);
   var col=go.AddComponent<BoxCollider>();col.center=Vector3.up*.4f;col.size=new Vector3(.7f,.8f,.7f);
   All.Add(b);
  }
  void OnDestroy(){All.Remove(this);}
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||exploded)return;
   if(chainAt>0f&&Time.time>=chainAt){chainAt=-1f;Detonate(true);return;}
   // Explode on weapon blade slash near barrel
   if(g.Player&&g.Player.Attacking&&Vector3.Distance(transform.position,g.Player.transform.position)<2.2f){
    Detonate(true);
   }
  }
  public void TriggerDelayed(float delay){if(!exploded&&chainAt<0f)chainAt=Time.time+delay;}
  public void Explode()=>Detonate(false);
  public void Detonate(bool byPlayer=true){
   if(exploded)return;exploded=true;All.Remove(this);
   var g=RealmGame.I;
   Vector3 at=transform.position;
   if(g)g.TrapSound("impact",at,4f,20f,1.0f);
   if(g&&g.CameraRig)g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.3f);
   Vfx.Play("ga_vfx_FireBall_01",at+Vector3.up*.5f,Quaternion.identity,1.4f);
   Pulse.Create(at+Vector3.up*.18f,4.5f,new Color(1f,.42f,.12f),.38f);
   KenneyPuff.Burst(at+Vector3.up*.4f,new Color(1f,.45f,.15f),16,1.3f);
   ImpactMarks.Place(at,1.4f,new Color(.15f,.1f,.08f));
   // AoE blast + chain ignition to enemies
   if(g&&g.Enemies!=null){
    var foes=g.RentEnemySnapshot();
    try{for(int i=0;i<foes.Count;i++){
     var foe=foes[i];if(!foe||foe.Health<=0)continue;
     Vector3 d=foe.transform.position-at;if(Mathf.Abs(d.y)>3f)continue;d.y=0;
     float dist=d.magnitude;
     if(dist<4.5f+foe.Radius){
      Vector3 dir=dist>.05f?d/dist:Vector3.forward;
      if(byPlayer){foe.Hit(5.5f,0,true,dir,true);foe.PoiseHit(4f);foe.IgniteRelic();if(foe.Health>0&&!foe.Boss)foe.Launch(dir,7.2f,1.4f);}
      else foe.HitByTrap(3.5f,0,false,dir);
     }
    }}finally{g.ReturnEnemySnapshot(foes);}
   }
   for(int i=All.Count-1;i>=0;i--){
    var other=All[i];
    if(other&&!other.exploded&&Vector3.Distance(other.transform.position,at)<=4.6f)other.TriggerDelayed(.12f);
   }
   for(int i=BreakableCrate.All.Count-1;i>=0;i--){
    var c=BreakableCrate.All[i];
    if(c&&Vector3.Distance(c.transform.position,at)<=4.2f)c.Break();
   }
   // Push player back only when triggered externally (trap detonation)
   if(!byPlayer&&g&&g.Player){
    float pdist=Vector3.Distance(at,g.Player.transform.position);
    if(pdist<3.2f)g.Player.Damage(1,at);
   }
   Destroy(gameObject);
  }
 }

 // =========================================================================
 // 9. ROTATING FLOOR BLADE TRAP (FALSE WISP)
 // =========================================================================
 public sealed class FloorBladeTrap:MonoBehaviour {
  Transform bladeRoot;Color trapColor;float timer;
  AudioSource audioSource;
   public static FloorBladeTrap Place(Transform parent,Vector3 localPos,Color accent){
    var go=new GameObject("Floor Blade Trap");go.transform.SetParent(parent,false);go.transform.localPosition=localPos;
    // Claim the disc so props and later trap lanes steer clear of the blades.
    TrapArt.Reserve(parent,localPos,1.6f);
   var prefab=Resources.Load<GameObject>("Props/FloorBladeTrap");
   var fb=go.AddComponent<FloorBladeTrap>();
   fb.trapColor=accent;
   if(prefab){
    // Identity-rotation pivot spins the blades; the model child keeps its
    // imported root rotation (GLB->FBX bakes (270,0,0) which is what lays the
    // fan flat — resetting it to identity stands the disk on edge). Same
    // pattern as the serpent aim pivot in RealmTraps3.
    var pivot=new GameObject("BladePivot");pivot.transform.SetParent(go.transform,false);
    pivot.transform.localPosition=Vector3.zero;pivot.transform.localRotation=Quaternion.identity;
    var obj=Instantiate(prefab,pivot.transform,false);
    obj.transform.localPosition=Vector3.zero;
    // Preserve the imported scale: the FBX stores centimeters with a x100
    // node scale (world-correct 2.2 m). Forcing scale 1 shrinks it to 2 cm.
    var tex=Resources.Load<Texture2D>("Props/Textures/FloorBladeTrap_0");
    if(!tex)tex=Resources.Load<Texture2D>("Props/Textures/FloorBladeTrap_basecolor");
    if(tex){
     var mat=new Material(Shader.Find("Standard")){name="FloorBlade_Mat",color=Color.white};
     mat.mainTexture=tex;mat.SetFloat("_Metallic",.4f);mat.SetFloat("_Glossiness",.5f);
     var nrm=Resources.Load<Texture2D>("Props/Textures/FloorBladeTrap_1");
     if(nrm){mat.SetTexture("_BumpMap",nrm);mat.SetFloat("_BumpScale",1f);mat.EnableKeyword("_NORMALMAP");}
     foreach(var r in obj.GetComponentsInChildren<Renderer>(true))r.sharedMaterial=mat;
    }
    fb.bladeRoot=pivot.transform;
   }
   var audio=go.AddComponent<AudioSource>();
   var clip=Resources.Load<AudioClip>("Audio/sfx_trap_fan_loop");
   if(clip){
    audio.clip=clip;audio.loop=true;audio.playOnAwake=false;
    audio.spatialBlend=1f;audio.minDistance=2.5f;audio.maxDistance=13f;
    audio.rolloffMode=AudioRolloffMode.Linear;audio.volume=0f;audio.pitch=1.15f;
   }
   fb.audioSource=audio;
   return fb;
  }
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing||!g.Player){if(audioSource&&audioSource.isPlaying)audioSource.Pause();return;}
   timer+=Time.deltaTime;
   if(bladeRoot)bladeRoot.Rotate(0,360f*Time.deltaTime,0,Space.Self);
   if(audioSource&&audioSource.clip){
    if(!g.Save.sound||g.Screen!=GameScreen.Playing||!g.Player){
     if(audioSource.isPlaying)audioSource.Pause();
    }else{
     float dist=Vector3.Distance(transform.position,g.Player.transform.position);
     if(dist>=13f){
      if(audioSource.isPlaying)audioSource.Pause();
     }else{
      float t=Mathf.Clamp01(1f-(dist-2.5f)/10.5f);
      audioSource.volume=t*t*0.35f;
      if(!audioSource.isPlaying)audioSource.Play();
     }
    }
   }
   Vector3 pPos=g.Player.transform.position;
   Vector3 d=pPos-transform.position;
   if(Mathf.Abs(d.x)<1.1f&&Mathf.Abs(d.z)<1.1f&&d.y>-.2f&&d.y<1.2f){
    if(g.Player.Damage(1,transform.position)){
     HitSpark.Burst(pPos+Vector3.up*.8f,Vector3.up,Color.red,12);
     g.TrapSound("impact",pPos,3f,14f,0.7f);
    }
   }
   if(g.Enemies!=null){
    foreach(var foe in g.Enemies){
     if(!foe||foe.Health<=0)continue;
     Vector3 fd=foe.transform.position-transform.position;
     if(Mathf.Abs(fd.x)<1.1f&&Mathf.Abs(fd.z)<1.1f&&Mathf.Abs(fd.y)<1.2f){
      foe.HitByTrap(1.5f,0,false,Vector3.up);
     }
    }
   }
  }
 }
}
