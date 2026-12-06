using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // One-shot spawner for the imported particle VFX packs. Prefabs were
 // relocated into Resources/VFX (GabrielAguiar BIRP = ga_*, Eric VFX =
 // eric_*, Mayker slash = mayker_*) so every effect is optional at build
 // time: if a prefab is missing, Play() silently returns null.
 public static class Vfx {
  // Shared tinted sprite materials for projectile trails. Each bolt used to make
  // (and leak) its own material plus a Shader.Find per shot.
  static readonly System.Collections.Generic.Dictionary<(Texture,Color32),Material> tinted=new System.Collections.Generic.Dictionary<(Texture,Color32),Material>();static Shader sprite;
  public static Material TintedSprite(Texture texture,Color color){var key=(texture,(Color32)color);if(tinted.TryGetValue(key,out var m)&&m)return m;if(!sprite)sprite=Shader.Find("Sprites/Default");m=new Material(sprite){name="Shared tinted sprite",mainTexture=texture,color=color};tinted[key]=m;return m;}
  static readonly Dictionary<string,GameObject> cache=new Dictionary<string,GameObject>();
  static readonly Dictionary<string,float> prefabLife=new Dictionary<string,float>();
  static int accentFrame=-1,accentCount,puffFrame=-1,puffCount;
  static readonly Dictionary<Material,Material> repairedMaterials=new Dictionary<Material,Material>();
  // Each prefab is loaded and repaired ONCE into a hidden template; Play/Attach clone the
  // template, so a hit no longer re-walks every particle system and renderer (and allocates).
  static Transform templates;
  public static GameObject Preload(string key)=>Load(key);
  static GameObject Load(string key){
   if(cache.TryGetValue(key,out var prefab)){if(prefab)return prefab;if(ReferenceEquals(prefab,null))return null;}
   var source=Resources.Load<GameObject>("VFX/"+key);
   if(source){
    if(!templates){var root=new GameObject("VFX templates");root.SetActive(false);if(Application.isPlaying)Object.DontDestroyOnLoad(root);else root.hideFlags=HideFlags.DontSave;templates=root.transform;}
    prefab=Object.Instantiate(source,templates);prefab.name=key;Repair(prefab);
    prefabLife[key]=LifeOf(prefab);
   }
   cache[key]=prefab;return prefab;
  }
  public static GameObject Play(string key,Vector3 pos,Quaternion rotation=default,float scale=1f,Transform parent=null){
   var prefab=Load(key);if(!prefab)return null;
   Transform host=parent?parent:(RealmGame.I?RealmGame.I.SceneRoot:null);
   if(rotation==default)rotation=Quaternion.identity;
   var go=Object.Instantiate(prefab,pos,rotation,host);
   go.transform.localScale=Vector3.one*scale;
   var kill=go.AddComponent<VfxKill>();
   kill.Life=prefabLife[key];
   return go;
  }
  // Mother a looping weapon trail to the hero so it follows the draw/swing.
  public static GameObject Attach(string key,Transform parent,Vector3 localPos,Vector3 localScale){
   var prefab=Load(key);if(!prefab)return null;
   var go=Object.Instantiate(prefab,parent);
   go.transform.localPosition=localPos;
   go.transform.localScale=new Vector3(localScale.x,localScale.y,localScale.z);
   var kill=go.AddComponent<VfxKill>();
   kill.Life=prefabLife[key];
   return go;
  }
  static bool CompactBudget=>Application.isMobilePlatform||QualitySettings.GetQualityLevel()<=1;
  static bool NearCamera(Vector3 position){
   var camera=Camera.main;
   float range=CompactBudget?23f:34f;
   return !camera||(camera.transform.position-position).sqrMagnitude<=range*range;
  }
  public static GameObject PlayAccent(string key,Vector3 position,Quaternion rotation,float scale){
   if(!NearCamera(position))return null;
   if(accentFrame!=Time.frameCount){accentFrame=Time.frameCount;accentCount=0;}
   if(accentCount>=(CompactBudget?3:6))return null;
   accentCount++;
   return Play(key,position,rotation,scale);
  }
  internal static int AllowPuffs(Vector3 position,int requested){
   if(!NearCamera(position)||requested<=0)return 0;
   if(puffFrame!=Time.frameCount){puffFrame=Time.frameCount;puffCount=0;}
   int allowed=Mathf.Min(requested,Mathf.Max(0,(CompactBudget?20:36)-puffCount));
   puffCount+=allowed;
   return allowed;
  }
  // Asset-store VFX shipped for other pipelines: (a) some velocity/force curves
  // mix modes ("Velocity curves must all be in the same mode" spam) and (b) some
  // shaders render opaque black on device. Normalise both so effects always
  // render: same-mode curves, and a Sprite material keyed to the original map.
  // Public so raw (non-VfxKill) instantiates like the rain volumes can use it.
  public static void Repair(GameObject go){
   foreach(var ps in go.GetComponentsInChildren<ParticleSystem>(true)){
    var vel=ps.velocityOverLifetime;
    if(vel.enabled&&(vel.x.mode!=vel.y.mode||vel.x.mode!=vel.z.mode)){vel.x=PairedCurves(vel.x);vel.y=PairedCurves(vel.y);vel.z=PairedCurves(vel.z);}
    var force=ps.forceOverLifetime;
    if(force.enabled&&(force.x.mode!=force.y.mode||force.x.mode!=force.z.mode)){force.x=PairedCurves(force.x);force.y=PairedCurves(force.y);force.z=PairedCurves(force.z);}
   }
   foreach(var r in go.GetComponentsInChildren<Renderer>(true)){var m=r.sharedMaterial;if(m)r.sharedMaterial=RepairedMaterial(m);}
  }
  public static Material RepairedMaterial(Material m){
    if(!m)return m;if(repairedMaterials.TryGetValue(m,out var known)&&known)return known;var sh=m.shader;string n=sh?sh.name:"";
    if(n.StartsWith("Sprites/")||n.StartsWith("Unlit/")||n.StartsWith("LostRealms/VfxAdditive"))return m;
    Texture tex=m.HasProperty("_MainTex")?m.GetTexture("_MainTex"):(m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):null);
    Color col=m.HasProperty("_TintColor")?m.GetColor("_TintColor"):(m.HasProperty("_Color")?m.GetColor("_Color"):(m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.white));
    bool isAdd=n.IndexOf("Additive",System.StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Add",System.StringComparison.OrdinalIgnoreCase)>=0||m.name.IndexOf("Additive",System.StringComparison.OrdinalIgnoreCase)>=0||m.name.IndexOf("glow",System.StringComparison.OrdinalIgnoreCase)>=0||m.name.IndexOf("beam",System.StringComparison.OrdinalIgnoreCase)>=0||m.name.IndexOf("flame",System.StringComparison.OrdinalIgnoreCase)>=0||m.name.IndexOf("decal",System.StringComparison.OrdinalIgnoreCase)>=0||m.name.IndexOf("ring",System.StringComparison.OrdinalIgnoreCase)>=0||n.StartsWith("Eric/");
    if(!repairedMaterials.TryGetValue(m,out var nm)||!nm){
     var addShader=Shader.Find("LostRealms/VfxAdditive")??Shader.Find("Mobile/Particles/Additive");
     if(isAdd&&addShader){
      nm=new Material(addShader){name=n+" -> additive"};
      nm.mainTexture=tex;
      if(nm.HasProperty("_TintColor"))nm.SetColor("_TintColor",col);
      else nm.color=col;
     }else{
      nm=new Material(Shader.Find("Sprites/Default")){name=n+" -> sprite"};
      nm.mainTexture=tex;nm.color=col;
     }
     repairedMaterials[m]=nm;
    }
    return nm;
  }
  static ParticleSystem.MinMaxCurve PairedCurves(ParticleSystem.MinMaxCurve source){
   if(source.mode==ParticleSystemCurveMode.TwoCurves)return source;
   if(source.mode==ParticleSystemCurveMode.Curve)return new ParticleSystem.MinMaxCurve(source.curveMultiplier,source.curve,source.curve);
   float min=source.mode==ParticleSystemCurveMode.Constant?source.constant:source.constantMin;
   float max=source.mode==ParticleSystemCurveMode.Constant?source.constant:source.constantMax;
   return new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Constant(0,1,min),AnimationCurve.Constant(0,1,max));
  }
  // Blade-slash effect matching the current element (0 ember / 1 frost / 2 gale).
  public static string Slash(int power){
   return power==0?"mayker_Slash Fire VFX":power==1?"mayker_Slash Water VFX":power==2?"mayker_Slash Eletric VFX":"mayker_Slash VFX";
  }
  static float LifeOf(GameObject go){
   float longest=0f;
   foreach(var ps in go.GetComponentsInChildren<ParticleSystem>(true)){
    var main=ps.main;float d=main.startDelay.constantMax+main.duration+Mathf.Max(main.startLifetime.constantMax,main.startLifetime.curveMultiplier);
    if(ps.main.loop){d=2.5f;}
    if(d>longest)longest=d;
   }
   return Mathf.Clamp(longest+1.2f,1.4f,15f);
  }
 }
 public sealed class VfxKill:MonoBehaviour {
  public float Life=3f;float age;
  void Update(){age+=Time.unscaledDeltaTime;if(age>=Life)Destroy(gameObject);}
 }
 // Code-built sprite puff burst on the Kenney smoke texture (no prefab).
 // Used for projectile impacts and other small soft bursts a shared VFX key
 // would be overkill for. Missing texture degrades to a no-op like Vfx.Play.
 public sealed class KenneyPuff:MonoBehaviour {
  static Mesh quad;static Texture2D smoke;static Material sharedMat;static readonly int ColorId=Shader.PropertyToID("_Color");
  Vector3 vel;float age,life,grow;Color color;MeshRenderer mr;MaterialPropertyBlock mpb;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics(){sharedMat=null;smoke=null;}
  static Mesh Quad(){
   if(quad)return quad;
   var m=new Mesh{name="Puff quad"};
   m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
   m.triangles=new[]{0,1,2,0,2,3};m.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
   m.RecalculateNormals();m.RecalculateBounds();quad=m;return m;
  }
  public static void Burst(Vector3 pos,Color color,int count=10,float scale=1f){
   count=Vfx.AllowPuffs(pos,count);
   if(count==0)return;
   if(!smoke)smoke=Resources.Load<Texture2D>("VFX/Textures/smoke_04");
   if(!smoke||!Camera.main)return;
   if(!sharedMat){sharedMat=new Material(Shader.Find("Sprites/Default")){name="Kenney puff shared",mainTexture=smoke};}
   for(int i=0;i<count;i++){
    var go=new GameObject("Kenney puff");go.transform.SetParent(RealmGame.I?RealmGame.I.SceneRoot:null,false);go.transform.position=pos+Random.insideUnitSphere*.25f*scale;
    var p=go.AddComponent<KenneyPuff>();p.life=Random.Range(.45f,.8f);p.grow=Random.Range(1.2f,2.2f)*scale;
    p.vel=Vector3.up*Random.Range(.6f,1.8f)+Random.insideUnitSphere*Random.Range(.8f,2f)*scale;
    p.color=color;p.mpb=new MaterialPropertyBlock();
    go.AddComponent<MeshFilter>().sharedMesh=Quad();
    var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=sharedMat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
    p.mr=mr;p.ApplyAlpha(.85f);
    go.transform.localScale=Vector3.one*Random.Range(.35f,.6f)*scale;
    go.transform.rotation=Camera.main.transform.rotation;
   }
  }
  void ApplyAlpha(float alpha){
   if(!mr)return;
   mpb.SetColor(ColorId,new Color(color.r,color.g,color.b,alpha));
   mr.SetPropertyBlock(mpb);
  }
  void Update(){
   age+=Time.deltaTime;if(age>=life){Destroy(gameObject);return;}
   transform.position+=vel*Time.deltaTime;vel*=1f-Time.deltaTime*2.2f;
   transform.localScale+=Vector3.one*grow*Time.deltaTime;
   if(Camera.main)transform.rotation=Camera.main.transform.rotation;
   ApplyAlpha(.85f*(1f-age/life));
  }
 }
}
