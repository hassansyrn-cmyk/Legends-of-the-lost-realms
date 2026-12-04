using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // Ground scorch/dirt marks left by heavy impacts, spell detonations and
 // deaths. Capped ring buffer so decals never accumulate on mobile.
 public static class ImpactMarks {
  static readonly List<ImpactMark> live=new List<ImpactMark>();
  static Material scorchMat;static Texture2D scorchTex;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics(){live.Clear();scorchMat=null;scorchTex=null;}
  public static void Place(Vector3 pos,float size,Color tint,int max=14){
   var g=RealmGame.I;if(g==null||g.World==null)return;
   if(!scorchTex)scorchTex=Resources.Load<Texture2D>("VFX/Textures/scorch_01");if(!scorchTex)return;
   if(!scorchMat){scorchMat=new Material(Shader.Find("Sprites/Default")){name="Impact mark shared",mainTexture=scorchTex,renderQueue=3000};}
   var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Impact mark";
   var col=quad.GetComponent<Collider>();if(col)Object.Destroy(col);
   quad.transform.SetParent(g.World.transform,false);
   quad.transform.position=pos+Vector3.up*.03f;
   quad.transform.rotation=Quaternion.Euler(90f,0f,Random.Range(0f,360f));
   quad.transform.localScale=Vector3.one*size;
   var mr=quad.GetComponent<MeshRenderer>();
   mr.sharedMaterial=scorchMat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
   var mark=quad.AddComponent<ImpactMark>();mark.Init(mr,tint);live.Add(mark);
   while(live.Count>max){var old=live[0];live.RemoveAt(0);if(old)Object.Destroy(old.gameObject);}
  }
 }
 public sealed class ImpactMark:MonoBehaviour {
  static readonly int ColorId=Shader.PropertyToID("_Color");
  MeshRenderer mr;MaterialPropertyBlock mpb;Color tint;float age;const float Life=7f;
  public void Init(MeshRenderer renderer,Color c){mr=renderer;tint=c;mpb=new MaterialPropertyBlock();Apply(.5f);}
  void Apply(float alpha){if(!mr)return;mpb.SetColor(ColorId,new Color(tint.r,tint.g,tint.b,alpha));mr.SetPropertyBlock(mpb);}
  void Update(){
   age+=Time.deltaTime;
   Apply(.5f*(1f-age/Life));
   if(age>=Life)Destroy(gameObject);
  }
 }
}
