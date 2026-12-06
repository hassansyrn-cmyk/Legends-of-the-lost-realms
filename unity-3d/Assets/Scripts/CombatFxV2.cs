using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Combat VFX V2 (Round 12; swing shapes from the open world's OpenWorldWeaponFx, rebuilt procedurally):
 //  - Swing(): the swing reads as its weapon. Sword = a glowing crescent that follows the combo (rising diagonal,
 //    backhand, flat, then a wide double-layered finisher); axe/hammer = a vertical overhead crescent; spear = a
 //    thrust streak to the tip with a tip burst; fists = short punch arcs. The imported Mayker slash still layers in.
 //  - ImpactFlash(): a bright element-tinted flare at the contact point (pooled).
 //  - GroundSlam(): shockwave + dust + a radial crack decal on heavy blows, plunges and bursts.
 //  - Execution() / BurstCharge() / BurstImpact(): the two spectacle moves.
 // Shared meshes and materials, a MaterialPropertyBlock per instance: no per-swing material or mesh allocation.
 // Switch: SwingFx.Enabled (default ON). OFF = the old flat SlashArc + Mayker slash.
 public static class SwingFx {
  public static bool Enabled=true;
  public static int Swings{get;private set;}
  public static int Slams{get;private set;}
  public static string LastShape{get;private set;}="";
  static Mesh crescent,thrust;static Texture2D bladeTex;
  static Color Elem(int power)=>RealmGame.ElementColors[Mathf.Clamp(power,0,2)];
  static Texture2D BladeTexture(){
   if(bladeTex)return bladeTex;
   const int W=64,H=32;bladeTex=new Texture2D(W,H,TextureFormat.RGBA32,false){name="Blade crescent",wrapMode=TextureWrapMode.Clamp};
   var px=new Color[W*H];
   for(int y=0;y<H;y++){float v=y/(H-1f);
    // Bright leading edge near the outer rim, soft glow inward.
    float edge=Mathf.Exp(-Mathf.Pow((v-.8f)/.13f,2f));float glow=Mathf.SmoothStep(0f,1f,v)*.8f;float a=Mathf.Clamp01(edge+glow*(1f-v*.4f));
    for(int x=0;x<W;x++){float u=x/(W-1f);float ends=Mathf.Clamp01(Mathf.Sin(u*Mathf.PI)*1.4f);float c=Mathf.Lerp(.55f,1f,edge);px[y*W+x]=new Color(c,c,c,a*ends);}
   }
   bladeTex.SetPixels(px);bladeTex.Apply(false,true);return bladeTex;
  }
  // A crescent in the XZ plane facing +Z: thick in the middle, tapering to points at both ends.
  static Mesh Crescent(){
   if(crescent)return crescent;
   const int seg=28;var v=new Vector3[(seg+1)*2];var uv=new Vector2[v.Length];var t=new int[seg*6];
   for(int i=0;i<=seg;i++){float k=i/(float)seg;float a=Mathf.Lerp(-75f,75f,k)*Mathf.Deg2Rad;Vector3 d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
    float thick=.44f*Mathf.Sin(k*Mathf.PI);v[i*2]=d*(1f-thick);v[i*2+1]=d;uv[i*2]=new Vector2(k,0);uv[i*2+1]=new Vector2(k,1);
    if(i<seg){int b=i*2,o=i*6;t[o]=b;t[o+1]=b+1;t[o+2]=b+2;t[o+3]=b+2;t[o+4]=b+1;t[o+5]=b+3;}}
   crescent=new Mesh{name="Swing crescent",vertices=v,uv=uv,triangles=t};crescent.RecalculateBounds();return crescent;
  }
  // A long tapered streak along +Z (0..1), for spear thrusts.
  static Mesh Thrust(){
   if(thrust)return thrust;
   var v=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.18f,0,1),new Vector3(.18f,0,1),new Vector3(0,0,1.12f)};
   var uv=new[]{new Vector2(0,.3f),new Vector2(1,.3f),new Vector2(0,.85f),new Vector2(1,.85f),new Vector2(.5f,1)};
   thrust=new Mesh{name="Thrust streak",vertices=v,uv=uv,triangles=new[]{0,2,1,1,2,3,2,4,3}};thrust.RecalculateBounds();return thrust;
  }
  public static void Swing(Hero hero,string style,int step,bool charged,bool finisher,int power,float reach,bool riposte){
   if(!hero)return;
   Vector3 fwd=hero.transform.forward;fwd.y=0;if(fwd.sqrMagnitude<.01f)fwd=Vector3.forward;fwd.Normalize();
   Vector3 chest=hero.transform.position+Vector3.up*.95f;
   Color c=Elem(power);if(riposte)c=Color.Lerp(c,new Color(1f,.85f,.3f),.6f);
   if(!Enabled){SlashArc.Create(chest-Vector3.up*.1f,fwd,Mathf.Clamp(step,1,3),charged,power);Vfx.Play(Vfx.Slash(power),chest-Vector3.up*.1f+fwd*.45f,Quaternion.LookRotation(fwd),charged?1.25f:.95f);return;}
   Swings++;
   float r=Mathf.Clamp(reach*.82f,1.4f,4.2f);
   switch(style){
    case "spear":{
     LastShape="thrust";
     float len=Mathf.Max(1.8f,reach*1.02f);float w=charged||finisher?.55f:.36f;
     Spawn(Thrust(),chest+fwd*.3f,Quaternion.LookRotation(fwd),new Vector3(w,1f,len),c,charged||finisher?.22f:.15f,0f,1.08f);
     if(charged||finisher){Vector3 tip=chest+fwd*len;Vfx.Play("ga_vfx_Impact_01",tip,Quaternion.identity,.8f);Pulse.Create(tip-Vector3.up*.85f,1.3f,c,.25f);}
     break;}
    case "chop":{
     LastShape="overhead";
     Quaternion rot=Quaternion.LookRotation(fwd)*Quaternion.Euler(0f,0f,90f)*Quaternion.Euler(0f,0f,step%2==0?-12f:12f);
     Spawn(Crescent(),chest+fwd*.25f,rot,Vector3.one*r*(finisher||charged?1.15f:1f),c,.2f,-38f,1.12f);
     Vfx.PlayAccent(Vfx.Slash(power),chest+fwd*.45f,Quaternion.LookRotation(fwd)*Quaternion.Euler(0,0,90f),finisher?1.2f:.95f);
     break;}
    case "unarmed":{
     LastShape="punch";
     Quaternion rot=Quaternion.LookRotation(fwd)*Quaternion.Euler(0f,0f,step%2==0?-30f:30f);
     Spawn(Crescent(),chest+fwd*.2f,rot,Vector3.one*1.25f*(finisher?1.35f:1f),c,.13f,step%2==0?-45f:45f,1.1f);
     if(finisher)Pulse.Create(chest+fwd*1.1f-Vector3.up*.8f,1.6f,c,.3f);
     break;}
    default:{
     LastShape=finisher?"finisher arc":charged?"charged arc":"arc";
     float roll=charged?0f:step==1?-28f:step==2?152f:step==3?6f:-8f;
     float sweep=step==2?-55f:55f;
     Quaternion rot=Quaternion.LookRotation(fwd)*Quaternion.Euler(0f,0f,roll);
     float size=r*(finisher?1.25f:charged?1.3f:1f);
     Spawn(Crescent(),chest+fwd*.15f,rot,Vector3.one*size,c,finisher||charged?.24f:.17f,sweep,1.12f);
     if(finisher||charged)Spawn(Crescent(),chest+fwd*.15f+Vector3.up*.08f,rot*Quaternion.Euler(0f,0f,10f),Vector3.one*size*.82f,Color.Lerp(c,Color.white,.55f),.2f,sweep*1.15f,1.08f);
     Vfx.PlayAccent(Vfx.Slash(power),chest+fwd*.45f,Quaternion.LookRotation(fwd)*Quaternion.Euler(0,0,roll),finisher||charged?1.25f:.95f);
     break;}
   }
  }
  public static void Spin(Hero hero,int power,float reach,bool final){
   if(!hero)return;Swings++;LastShape="spin";
   Vector3 chest=hero.transform.position+Vector3.up*.85f;Color c=Elem(power);
   float r=Mathf.Clamp(reach*.95f,1.6f,4.4f);
   Quaternion rot=Quaternion.LookRotation(hero.transform.forward)*Quaternion.Euler(0f,Random.Range(0f,360f),0f);
   Spawn(Crescent(),chest,rot,Vector3.one*r,c,.18f,140f,1.05f);
   Spawn(Crescent(),chest,rot*Quaternion.Euler(0,180f,0),Vector3.one*r*.9f,Color.Lerp(c,Color.white,.4f),.18f,140f,1.05f);
   KenneyPuff.Burst(hero.transform.position+Vector3.up*.15f,new Color(.7f,.66f,.58f),final?14:6,final?1.2f:.7f);
   if(final)Vfx.Play("ga_vfx_Tornado_01",hero.transform.position,Quaternion.identity,.8f);
  }
  static void Spawn(Mesh mesh,Vector3 pos,Quaternion rot,Vector3 scale,Color color,float life,float sweep,float grow){
   var g=RealmGame.I;if(!g||!g.SceneRoot)return;
   var go=new GameObject("Swing fx");go.transform.SetParent(g.SceneRoot,false);go.transform.SetPositionAndRotation(pos,rot*Quaternion.Euler(0f,-sweep*.5f,0f));go.transform.localScale=scale*.9f;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=VfxAdditive.Material(BladeTexture());mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
   var fx=go.AddComponent<SweepFx>();fx.Setup(mr,color,life,sweep,scale,grow);
  }
  // ---- impacts ----
  public static void ImpactFlash(Vector3 at,int power,bool heavy){
   if(!Enabled)return;
   Color c=Color.Lerp(Elem(power),Color.white,.45f);
   FlareFx.Spawn(at,c,heavy?1.05f:.72f,heavy?.15f:.1f);
  }
  public static void GroundSlam(Vector3 at,int power,float scale){
   Slams++;
   var g=RealmGame.I;if(!g||!g.SceneRoot)return;
   Vector3 ground=at;if(Physics.Raycast(at+Vector3.up*1.2f,Vector3.down,out var hit,3.5f,~0,QueryTriggerInteraction.Ignore)&&!hit.collider.GetComponentInParent<Enemy>()&&!hit.collider.GetComponentInParent<Hero>())ground=hit.point;
   Vfx.Play("ga_vfx_Shockwave_01",ground+Vector3.up*.12f,Quaternion.identity,1.1f*scale);
   KenneyPuff.Burst(ground+Vector3.up*.1f,new Color(.66f,.6f,.5f),Mathf.RoundToInt(12*scale),1.1f*scale);
   CrackDecal.Place(ground,hit.collider?hit.normal:Vector3.up,1.3f*scale,Elem(power));
   Pulse.Create(ground+Vector3.up*.05f,2.2f*scale,Elem(power),.32f);
   if(g.CameraRig)g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,.18f*scale);
  }
  public static void Execution(Vector3 at,Vector3 dir,int power,bool boss){
   float s=boss?1.5f:1f;Vector3 chest=at+Vector3.up*(boss?1.8f:1f);
   Vfx.Play("ga_vfx_Sparks_01",chest,Quaternion.identity,1.2f*s);
   Vfx.Play("eric_FX_LightPillar",at,Quaternion.identity,.9f*s);
   Vfx.Play("ga_vfx_Shockwave_01",at+Vector3.up*.15f,Quaternion.identity,1.4f*s);
   FlareFx.Spawn(chest,new Color(1f,.85f,.45f),2.2f*s,.28f);
   KenneyPuff.Burst(chest,new Color(1f,.78f,.35f),18,1.4f*s);
   CrackDecal.Place(at,Vector3.up,1.6f*s,new Color(1f,.78f,.35f));
   Pulse.Create(at+Vector3.up*.05f,3.4f*s,new Color(1f,.8f,.35f),.4f);
  }
  public static void BurstCharge(Hero hero,int power,float time){
   Vector3 p=hero.transform.position;Color c=Elem(power);
   Vfx.Play("ga_vfx_Implosion_01",p+Vector3.up*1.1f,Quaternion.identity,1.6f);
   Vfx.Play("eric_FX_LightPillar",p,Quaternion.identity,1.3f);
   Pulse.Create(p+Vector3.up*.08f,4.5f,c,Mathf.Max(.3f,time));
   var lightGo=new GameObject("Burst light");lightGo.transform.SetParent(hero.transform,false);lightGo.transform.localPosition=Vector3.up*1.4f;
   var l=lightGo.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=11f;l.intensity=0f;
   lightGo.AddComponent<LightRamp>().Setup(l,time,4.5f);
  }
  public static void BurstImpact(Vector3 c,int power,float radius){
   Color col=Elem(power);
   Vfx.Play("ga_vfx_Shockwave_01",c+Vector3.up*.15f,Quaternion.identity,3.2f);
   Vfx.Play("ga_vfx_Shockwave_01",c+Vector3.up*.25f,Quaternion.identity,2.1f);
   if(power==0)Vfx.Play("ga_vfx_Explosion_01",c+Vector3.up*.8f,Quaternion.identity,2.2f);
   FlareFx.Spawn(c+Vector3.up*1.2f,Color.Lerp(col,Color.white,.5f),4.6f,.45f);
   KenneyPuff.Burst(c+Vector3.up*.3f,new Color(.75f,.7f,.62f),36,2.6f);
   CrackDecal.Place(c,Vector3.up,3.6f,col);
   Pulse.Create(c+Vector3.up*.06f,radius,col,.55f);
   if(power==0){
    Vfx.Play("ga_vfx_MeteorRain_01",c+Vector3.up*2f,Quaternion.identity,1.7f);
    for(int i=0;i<6;i++){float a=i*60f*Mathf.Deg2Rad;Vfx.Play("ga_vfx_Flames_01",c+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*4.2f+Vector3.up*.3f,Quaternion.identity,1.1f);}
   }else if(power==1){
    IceSpikes.Ring(c,radius*.78f,16);
    Vfx.Play("ga_vfx_Explosion_02",c+Vector3.up*.6f,Quaternion.identity,1.8f);
    KenneyPuff.Burst(c+Vector3.up*1f,new Color(.85f,.95f,1f),30,2.4f);
   }else{
    Vfx.Play("ga_vfx_Tornado_01",c,Quaternion.identity,2.3f);
    for(int i=0;i<4;i++){float a=(45f+i*90f)*Mathf.Deg2Rad;Vfx.Play("ga_vfx_Tornado_01",c+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*4.6f,Quaternion.identity,1.1f);}
    Vfx.Play("ga_vfx_Lightning_02",c+Vector3.up*1.5f,Quaternion.identity,1.6f);
   }
  }
 }

 // Additive particle material from the project's Resources shader (survives build stripping), cached per texture.
 public static class VfxAdditive {
  static readonly Dictionary<Texture,Material> cache=new Dictionary<Texture,Material>();static Shader shader;static Material noTex;
  public static Material Material(Texture tex){
   if(!tex){if(noTex)return noTex;}else if(cache.TryGetValue(tex,out var m)&&m)return m;
   if(!shader)shader=Resources.Load<Shader>("Shaders/VfxAdditive")??Shader.Find("Mobile/Particles/Additive");
   var mat=new Material(shader?shader:Shader.Find("Sprites/Default")){name="V2 additive"};if(tex)mat.mainTexture=tex;
   if(mat.HasProperty("_TintColor"))mat.SetColor("_TintColor",new Color(.5f,.5f,.5f,.5f));
   if(tex)cache[tex]=mat;else noTex=mat;return mat;
  }
 }

 // One swing crescent: sweeps through its arc, grows slightly and fades (property block, shared material).
 public sealed class SweepFx:MonoBehaviour {
  MeshRenderer mr;MaterialPropertyBlock mpb;Color color;float life,age,sweep,grow;Vector3 baseScale;Quaternion startRot;
  static readonly int TintId=Shader.PropertyToID("_TintColor"),ColorId=Shader.PropertyToID("_Color");
  public void Setup(MeshRenderer r,Color c,float l,float s,Vector3 scale,float g){mr=r;color=c;life=Mathf.Max(.05f,l);sweep=s;baseScale=scale;grow=g;startRot=transform.rotation;mpb=new MaterialPropertyBlock();Apply(0f);}
  void Update(){
   var g=RealmGame.I;if(g&&g.Screen!=GameScreen.Playing&&g.Screen!=GameScreen.Defeated)return;
   age+=Time.deltaTime;float k=Mathf.Clamp01(age/life);
   float sweepK=1f-Mathf.Pow(1f-Mathf.Clamp01(k*2.2f),3f);
   transform.rotation=startRot*Quaternion.Euler(0f,sweep*sweepK,0f);
   transform.localScale=baseScale*Mathf.Lerp(.9f,grow,sweepK);
   Apply(k);
   if(age>=life)Destroy(gameObject);
  }
  void Apply(float k){
   float a=k<.25f?1f:Mathf.Clamp01(1f-(k-.25f)/.75f);
   Color c=new Color(color.r*.75f,color.g*.75f,color.b*.75f,.75f*a);
   mpb.SetColor(TintId,c);mpb.SetColor(ColorId,c);mr.SetPropertyBlock(mpb);
  }
 }

 // Pooled additive flare billboard (impacts, executions, bursts).
 public sealed class FlareFx:MonoBehaviour {
  static readonly List<FlareFx> pool=new List<FlareFx>();static Texture2D tex;
  MeshRenderer mr;MaterialPropertyBlock mpb;Color color;float size,life,age;
  static readonly int TintId=Shader.PropertyToID("_TintColor");
  public static Texture2D Glow=>tex?tex:(tex=SoftGlow());
  public static void Spawn(Vector3 at,Color c,float size,float life){
   var g=RealmGame.I;if(!g||!g.SceneRoot)return;
   FlareFx f=null;for(int i=0;i<pool.Count;i++){if(!pool[i]){pool.RemoveAt(i);i--;continue;}if(!pool[i].gameObject.activeSelf){f=pool[i];break;}}
   if(!f){
    if(pool.Count>=14){f=pool[0];pool.RemoveAt(0);pool.Add(f);}
    else{
     var go=new GameObject("Impact flare");go.transform.SetParent(g.SceneRoot,false);
     go.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
     f=go.AddComponent<FlareFx>();f.mr=go.AddComponent<MeshRenderer>();f.mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;f.mr.receiveShadows=false;
     if(!tex)tex=SoftGlow();
     f.mr.sharedMaterial=VfxAdditive.Material(tex);f.mpb=new MaterialPropertyBlock();pool.Add(f);
    }
   }
   if(f.transform.parent!=g.SceneRoot)f.transform.SetParent(g.SceneRoot,false);
   f.transform.position=at;f.color=c;f.size=size;f.life=Mathf.Max(.04f,life);f.age=0f;f.gameObject.SetActive(true);f.Tick();
  }
  void Update(){var g=RealmGame.I;if(g&&g.Screen!=GameScreen.Playing)return;age+=Time.deltaTime;if(age>=life){gameObject.SetActive(false);return;}Tick();}
  void Tick(){
   var cam=Camera.main;if(cam)transform.rotation=cam.transform.rotation;
   float k=age/life;float s=size*(k<.25f?Mathf.Lerp(.35f,1f,k/.25f):Mathf.Lerp(1f,1.25f,(k-.25f)/.75f));
   transform.localScale=Vector3.one*s;float a=k<.25f?1f:1f-(k-.25f)/.75f;
   mpb.SetColor(TintId,new Color(color.r*.42f,color.g*.42f,color.b*.42f,.42f*a));mr.SetPropertyBlock(mpb);
  }
  // Uncompressed gaussian glow with a hot core and star streaks: no banding when the additive shader doubles it.
  public static Texture2D SoftGlow(){
   const int N=128;var t=new Texture2D(N,N,TextureFormat.RGBA32,true){name="V2 soft glow",wrapMode=TextureWrapMode.Clamp};var px=new Color[N*N];
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){float dx=(x+.5f)/N*2f-1f,dy=(y+.5f)/N*2f-1f;float r2=dx*dx+dy*dy;
    float core=Mathf.Exp(-r2*22f),halo=Mathf.Exp(-r2*5.5f)*.45f,streak=(Mathf.Exp(-dx*dx*900f)+Mathf.Exp(-dy*dy*900f))*Mathf.Exp(-r2*3f)*.35f;
    float a=Mathf.Clamp01(core+halo+streak)*Mathf.Clamp01((1f-Mathf.Sqrt(r2))*3f);px[y*N+x]=new Color(1f,1f,1f,a);}
   t.SetPixels(px);t.Apply(true,true);return t;
  }
 }

 // Radial ground crack decal (procedural texture, capped, fades out).
 public sealed class CrackDecal:MonoBehaviour {
  static readonly List<CrackDecal> live=new List<CrackDecal>();static Texture2D tex;static Material mat;
  public static int Placed{get;private set;}
  MeshRenderer mr;MaterialPropertyBlock mpb;float age,life=4.5f;Color glow;
  static readonly int ColorId=Shader.PropertyToID("_Color");
  public static void Place(Vector3 at,Vector3 normal,float size,Color glow){
   var g=RealmGame.I;if(!g||!g.SceneRoot)return;
   if(RealmGraphics.Current==RealmGraphics.Tier.Low&&size<2f)return;
   live.RemoveAll(d=>!d);
   if(live.Count>=8){var old=live[0];live.RemoveAt(0);if(old)Destroy(old.gameObject);}
   var go=new GameObject("Ground crack");go.transform.SetParent(g.SceneRoot,false);
   go.transform.position=at+normal*.03f;go.transform.rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(90f,Random.Range(0f,360f),0f);
   go.transform.localScale=Vector3.one*size*2f;
   go.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
   var d=go.AddComponent<CrackDecal>();d.mr=go.AddComponent<MeshRenderer>();d.mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;d.mr.receiveShadows=false;
   if(!mat){mat=new Material(Shader.Find("Sprites/Default")){name="Ground crack",mainTexture=Texture()};}
   d.mr.sharedMaterial=mat;d.mpb=new MaterialPropertyBlock();d.glow=glow;live.Add(d);Placed++;d.Apply();
  }
  void Update(){var g=RealmGame.I;if(g&&g.Screen!=GameScreen.Playing)return;age+=Time.deltaTime;if(age>=life){live.Remove(this);Destroy(gameObject);return;}Apply();}
  void Apply(){
   float hot=Mathf.Clamp01(1f-age/.6f);float a=age<life-1.2f?1f:Mathf.Clamp01((life-age)/1.2f);
   Color c=Color.Lerp(new Color(.08f,.07f,.06f),glow*1.3f,hot*.85f);c.a=.92f*a;
   mpb.SetColor(ColorId,c);mr.SetPropertyBlock(mpb);
  }
  static Texture2D Texture(){
   if(tex)return tex;const int N=128;tex=new Texture2D(N,N,TextureFormat.RGBA32,false){name="Crack decal",wrapMode=TextureWrapMode.Clamp};
   var px=new Color32[N*N];var rnd=new System.Random(7);
   void Dot(float x,float y,float r){int x0=Mathf.Max(0,(int)(x-r-1)),x1=Mathf.Min(N-1,(int)(x+r+1)),y0=Mathf.Max(0,(int)(y-r-1)),y1=Mathf.Min(N-1,(int)(y+r+1));for(int yy=y0;yy<=y1;yy++)for(int xx=x0;xx<=x1;xx++){float d=Mathf.Sqrt((xx-x)*(xx-x)+(yy-y)*(yy-y));float a=Mathf.Clamp01(r+.5f-d);int i=yy*N+xx;byte b=(byte)Mathf.Max(px[i].a,a*255f);px[i]=new Color32(255,255,255,b);}}
   int rays=9;
   for(int r=0;r<rays;r++){
    float ang=r*Mathf.PI*2f/rays+(float)rnd.NextDouble()*.5f;float x=N/2f,y=N/2f;float w=3.2f;
    for(int s=0;s<26;s++){ang+=((float)rnd.NextDouble()-.5f)*.5f;x+=Mathf.Cos(ang)*2.2f;y+=Mathf.Sin(ang)*2.2f;w=Mathf.Max(.6f,w*.93f);Dot(x,y,w);
     if(s==9&&rnd.NextDouble()<.6){float bx=x,by=y,ba=ang+((float)rnd.NextDouble()<.5f?.8f:-.8f);for(int q=0;q<10;q++){bx+=Mathf.Cos(ba)*2f;by+=Mathf.Sin(ba)*2f;Dot(bx,by,Mathf.Max(.5f,w*.7f));}}}
   }
   for(int i=0;i<12;i++)Dot(N/2f+((float)rnd.NextDouble()-.5f)*10f,N/2f+((float)rnd.NextDouble()-.5f)*10f,4f);
   tex.SetPixels32(px);tex.Apply(false,true);return tex;
  }
 }

 // Frost burst: ice spikes erupt in a ring, hold, then sink.
 public sealed class IceSpikes:MonoBehaviour {
  static Material mat;static Mesh spike;float age;Vector3 full;
  public static void Ring(Vector3 c,float radius,int count){
   var g=RealmGame.I;if(!g||!g.SceneRoot)return;
   if(!spike){spike=new Mesh{name="Ice spike"};var v=new[]{new Vector3(0,1,0),new Vector3(.5f,0,0),new Vector3(0,0,.5f),new Vector3(-.5f,0,0),new Vector3(0,0,-.5f)};spike.vertices=v;spike.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4};spike.RecalculateNormals();spike.RecalculateBounds();}
   if(!mat){mat=new Material(Shader.Find("Standard")){name="Ice spike",color=new Color(.62f,.88f,1f)};mat.SetFloat("_Glossiness",.9f);mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(.18f,.45f,.7f));}
   for(int ring=0;ring<2;ring++){
    float r=radius*(ring==0?.55f:1f);int n=ring==0?count/2:count;
    for(int i=0;i<n;i++){
     float a=(i+(ring*.5f))*Mathf.PI*2f/n;Vector3 p=c+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r;
     if(Physics.Raycast(p+Vector3.up*2.5f,Vector3.down,out var hit,5f,~0,QueryTriggerInteraction.Ignore)&&!hit.collider.GetComponentInParent<Enemy>()&&!hit.collider.GetComponentInParent<Hero>())p=hit.point;else continue;
     var go=new GameObject("Ice spike");go.transform.SetParent(g.SceneRoot,false);go.transform.position=p;
     go.transform.rotation=Quaternion.Euler(Random.Range(-18f,18f),Random.Range(0f,360f),Random.Range(-18f,18f));
     go.AddComponent<MeshFilter>().sharedMesh=spike;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
     var s=go.AddComponent<IceSpikes>();float h=Random.Range(1.3f,2.4f)*(ring==0?1.2f:1f);s.full=new Vector3(h*.42f,h,h*.42f);go.transform.localScale=Vector3.zero;s.age=-ring*.06f-i*.008f;
    }
   }
  }
  void Update(){
   var g=RealmGame.I;if(g&&g.Screen!=GameScreen.Playing)return;
   age+=Time.deltaTime;
   float k=age<0f?0f:age<.12f?age/.12f:age<1.5f?1f:Mathf.Clamp01(1f-(age-1.5f)/.5f);
   transform.localScale=full*k;
   if(age>2f)Destroy(gameObject);
  }
 }

 public sealed class LightRamp:MonoBehaviour {
  Light l;float up,peak,age;
  public void Setup(Light light,float rise,float intensity){l=light;up=Mathf.Max(.1f,rise);peak=intensity;}
  void Update(){age+=Time.deltaTime;if(!l){Destroy(gameObject);return;}l.intensity=age<up?Mathf.Lerp(0f,peak,age/up):Mathf.Lerp(peak*1.6f,0f,(age-up)/.6f);if(age>up+.6f)Destroy(gameObject);}
 }

 // Travelling crescent fired by a charged sword swing: hits each foe once along its path, stops on scenery.
 public sealed class CrescentWave:MonoBehaviour {
  public static int Fired{get;private set;}
  Vector3 dir;float speed=15f,life=.55f,age,damage;int power;WeaponDefinition weapon;readonly HashSet<Enemy> struck=new HashSet<Enemy>();MeshRenderer mr;MaterialPropertyBlock mpb;Color color;
  static readonly int TintId=Shader.PropertyToID("_TintColor");
  // skipWithin: foes the blade arc already covered (within that distance of `origin`) are not struck again.
  public static void Fire(Vector3 at,Vector3 direction,float damage,int power,WeaponDefinition weapon,Vector3 origin=default,float skipWithin=0f){
   var g=RealmGame.I;if(!g||!g.SceneRoot)return;direction.y=0;if(direction.sqrMagnitude<.01f)return;direction.Normalize();
   var go=new GameObject("Crescent wave");go.transform.SetParent(g.SceneRoot,false);go.transform.position=at;go.transform.rotation=Quaternion.LookRotation(direction)*Quaternion.Euler(0f,0f,-12f);go.transform.localScale=Vector3.one*1.9f;
   go.AddComponent<MeshFilter>().sharedMesh=CrescentMesh();
   var w=go.AddComponent<CrescentWave>();w.mr=go.AddComponent<MeshRenderer>();w.mr.sharedMaterial=VfxAdditive.Material(Resources.Load<Texture2D>("VFX/Textures/light_02"));w.mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   w.dir=direction;w.damage=damage;w.power=power;w.weapon=weapon;w.color=Color.Lerp(RealmGame.ElementColors[Mathf.Clamp(power,0,2)],Color.white,.25f);w.mpb=new MaterialPropertyBlock();Fired++;
   if(skipWithin>0f)foreach(var e in g.Enemies){if(!e||e.Health<=0)continue;Vector3 d=e.transform.position-origin;d.y=0;if(d.magnitude<skipWithin+e.Radius)w.struck.Add(e);}
  }
  static Mesh mesh;
  static Mesh CrescentMesh(){
   if(mesh)return mesh;const int seg=20;var v=new Vector3[(seg+1)*2];var uv=new Vector2[v.Length];var t=new int[seg*6];
   for(int i=0;i<=seg;i++){float k=i/(float)seg;float a=Mathf.Lerp(-70f,70f,k)*Mathf.Deg2Rad;Vector3 d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)-1f);float th=.3f*Mathf.Sin(k*Mathf.PI);v[i*2]=d+new Vector3(0,0,-th);v[i*2+1]=d;uv[i*2]=new Vector2(k,0);uv[i*2+1]=new Vector2(k,1);if(i<seg){int b=i*2,o=i*6;t[o]=b;t[o+1]=b+1;t[o+2]=b+2;t[o+3]=b+2;t[o+4]=b+1;t[o+5]=b+3;}}
   mesh=new Mesh{name="Crescent wave",vertices=v,uv=uv,triangles=t};mesh.RecalculateBounds();return mesh;
  }
  void Update(){
   var g=RealmGame.I;if(!g||g.Screen!=GameScreen.Playing)return;
   float dt=Time.deltaTime;age+=dt;float step=speed*dt;
   if(Physics.Raycast(transform.position,dir,out var wall,step+.2f,~0,QueryTriggerInteraction.Ignore)&&!wall.collider.GetComponentInParent<Enemy>()&&!wall.collider.GetComponentInParent<Hero>()&&wall.normal.y<.5f){Burst();return;}
   transform.position+=dir*step;
   var waveFoes=g.RentEnemySnapshot();
   try{for(int wi=0;wi<waveFoes.Count;wi++){
    var e=waveFoes[wi];if(!e||e.Health<=0||struck.Contains(e))continue;Vector3 d=e.transform.position-transform.position;if(Mathf.Abs(d.y+.9f)>2.4f)continue;d.y=0;
    if(d.magnitude<1.6f+e.Radius){struck.Add(e);float prior=e.Health;e.Hit(damage,power,false,dir,false);e.PoiseHit(damage*.8f);if(g.Player&&e.Health<prior){g.Player.AddBurst(Mathf.Min(8f,(prior-e.Health)*2f));CombatStyle.Record("charged",12f);}SwingFx.ImpactFlash(e.transform.position+Vector3.up*1f,power,true);}
   }}finally{g.ReturnEnemySnapshot(waveFoes);}
   float a=age<life*.7f?1f:Mathf.Clamp01((life-age)/(life*.3f));
   mpb.SetColor(TintId,new Color(color.r*.55f,color.g*.55f,color.b*.55f,.5f*a));mr.SetPropertyBlock(mpb);
   transform.localScale=Vector3.one*Mathf.Lerp(1.9f,2.6f,age/life);
   if(age>=life)Destroy(gameObject);
  }
  void Burst(){SwingFx.ImpactFlash(transform.position,power,false);Destroy(gameObject);}
 }

 // Full-screen IMGUI overlays: flash, coloured vignette, speed lines and the big move title. Unscaled time;
 // drawn under the transition veil; never eats input. Halved on the LOW graphics tier.
 public sealed class ScreenFx:MonoBehaviour {
  public static bool Enabled=true;
  static ScreenFx inst;static Texture2D vignette,lines;static GUIStyle titleStyle,shadowStyle;
  Color flashC,vigC,lineC,titleC;float flashA,flashStart,flashLen,vigA,vigStart,vigLen,lineStart,lineLen,titleStart,titleLen;string title="";
  public static int Flashes{get;private set;}
  static ScreenFx Ensure(){if(inst)return inst;var go=new GameObject("Screen fx");DontDestroyOnLoad(go);inst=go.AddComponent<ScreenFx>();inst.useGUILayout=false;return inst;}
  static float Scale=>RealmGraphics.Current==RealmGraphics.Tier.Low?.5f:1f;
  public static void Flash(Color c,float alpha,float seconds){if(!Enabled)return;var s=Ensure();s.flashC=c;s.flashA=alpha*Scale;s.flashStart=Time.unscaledTime;s.flashLen=Mathf.Max(.05f,seconds);Flashes++;}
  public static void Vignette(Color c,float alpha,float seconds){if(!Enabled)return;var s=Ensure();s.vigC=c;s.vigA=alpha;s.vigStart=Time.unscaledTime;s.vigLen=Mathf.Max(.1f,seconds);}
  public static void SpeedLines(Color c,float seconds){if(!Enabled)return;var s=Ensure();s.lineC=c;s.lineStart=Time.unscaledTime;s.lineLen=Mathf.Max(.1f,seconds);}
  public static void Title(string text,Color c,float seconds){if(!Enabled)return;var s=Ensure();s.title=text;s.titleC=c;s.titleStart=Time.unscaledTime;s.titleLen=seconds;}
  void OnGUI(){
   if(Event.current.type!=EventType.Repaint)return;
   var g=RealmGame.I;if(!g||(g.Screen!=GameScreen.Playing&&g.Screen!=GameScreen.Defeated))return;
   GUI.depth=-900;float now=Time.unscaledTime;var full=new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height);var keep=GUI.color;
   float vk=(now-vigStart)/vigLen;if(vk>=0f&&vk<1f){if(!vignette)vignette=MakeVignette();float a=vigA*(vk<.15f?vk/.15f:1f-(vk-.15f)/.85f);GUI.color=new Color(vigC.r,vigC.g,vigC.b,a);GUI.DrawTexture(full,vignette,ScaleMode.StretchToFill,true);}
   float lk=(now-lineStart)/lineLen;if(lk>=0f&&lk<1f){if(!lines)lines=MakeLines();float a=.7f*(1f-lk);float grow=1f+lk*.35f;var r=new Rect(full.center.x-full.width*grow*.5f,full.center.y-full.width*grow*.5f,full.width*grow,full.width*grow);GUI.color=new Color(lineC.r,lineC.g,lineC.b,a);GUI.DrawTexture(r,lines,ScaleMode.StretchToFill,true);}
   float fk=(now-flashStart)/flashLen;if(fk>=0f&&fk<1f){GUI.color=new Color(flashC.r,flashC.g,flashC.b,flashA*(1f-fk)*(1f-fk));GUI.DrawTexture(full,Texture2D.whiteTexture,ScaleMode.StretchToFill,true);}
   float tk=(now-titleStart)/Mathf.Max(.1f,titleLen);
   if(tk>=0f&&tk<1f&&!string.IsNullOrEmpty(title)){
    if(titleStyle==null){titleStyle=new GUIStyle{alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};shadowStyle=new GUIStyle(titleStyle);}
    float u=Mathf.Min(full.width/1280f,full.height/720f);int size=Mathf.RoundToInt(64f*u);titleStyle.fontSize=size;shadowStyle.fontSize=size;
    float pop=tk<.12f?Mathf.Lerp(1.6f,1f,tk/.12f):1f;float a=tk<.12f?tk/.12f:tk>.75f?1f-(tk-.75f)/.25f:1f;
    string text=GameLanguage.Translate(title);
    var m=GUI.matrix;var rr=new Rect(0,full.height*.22f,full.width,size*1.6f);GUIUtility.ScaleAroundPivot(Vector2.one*pop,rr.center);
    shadowStyle.normal.textColor=new Color(0,0,0,.65f*a);GUI.Label(new Rect(rr.x+3*u,rr.y+4*u,rr.width,rr.height),text,shadowStyle);
    titleStyle.normal.textColor=new Color(Mathf.Lerp(titleC.r,1f,.35f),Mathf.Lerp(titleC.g,1f,.35f),Mathf.Lerp(titleC.b,1f,.35f),a);GUI.Label(rr,text,titleStyle);
    GUI.matrix=m;
   }
   GUI.color=keep;
  }
  static Texture2D MakeVignette(){const int N=128;var t=new Texture2D(N,N,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="V2 vignette"};var px=new Color[N*N];for(int y=0;y<N;y++)for(int x=0;x<N;x++){float dx=(x-N/2f)/(N/2f),dy=(y-N/2f)/(N/2f);float d=Mathf.Sqrt(dx*dx+dy*dy);float a=Mathf.Clamp01((d-.55f)/.6f);px[y*N+x]=new Color(1,1,1,a*a);}t.SetPixels(px);t.Apply(false,true);return t;}
  static Texture2D MakeLines(){const int N=256;var t=new Texture2D(N,N,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="V2 speed lines"};var px=new Color[N*N];var rnd=new System.Random(3);float[] ang=new float[48];float[] wid=new float[48];for(int i=0;i<48;i++){ang[i]=(float)rnd.NextDouble()*Mathf.PI*2f;wid[i]=.004f+(float)rnd.NextDouble()*.012f;}
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){float dx=(x-N/2f)/(N/2f),dy=(y-N/2f)/(N/2f);float d=Mathf.Sqrt(dx*dx+dy*dy);if(d<.42f){px[y*N+x]=Color.clear;continue;}float a=Mathf.Atan2(dy,dx);float best=0f;for(int i=0;i<48;i++){float da=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,ang[i]*Mathf.Rad2Deg))*Mathf.Deg2Rad;float v=Mathf.Clamp01(1f-da/wid[i]);if(v>best)best=v;}px[y*N+x]=new Color(1,1,1,best*Mathf.Clamp01((d-.42f)/.35f));}
   t.SetPixels(px);t.Apply(false,true);return t;}
 }
}
