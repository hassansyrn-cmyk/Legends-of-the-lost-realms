using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LostRealms {
 // Only the visual follows the animated soles. The existing collision body
 // supplies gravity, platform movement, knockback and abyss deaths unchanged.
 //
 // Perf (Dec 2026): this used to SkinnedMeshRenderer.BakeMesh() the whole
 // ~20k-tri body for every enemy every frame (12-15 ms/frame of main-thread
 // CPU skinning in the frame-cost census, more on phones). It now skins only
 // the sampled sole vertices by hand (same linear-blend formula BakeMesh uses:
 // world = sum w * bone.localToWorld * bindpose * v), and refreshes every
 // other frame on screen / every 10th frame off screen. The correction is
 // incremental and nothing else resets the visual height, so a skipped frame
 // simply keeps the last correction.
 [DefaultExecutionOrder(100)]
 public sealed class EnemyGroundPose:MonoBehaviour {
  SkinnedMeshRenderer skin;Transform actor;CharacterVisual visual;Vector3[] vertices;int[] samples,bodySamples;bool stoneBrute;
  Transform[] bones;Matrix4x4[] bindposes,skinning;int[] usedBones;BoneWeight[] weights;int frameOffset;static int nextOffset;
  public IReadOnlyList<int> SoleVertices=>samples;
  public void Setup(Transform root,SkinnedMeshRenderer renderer){
   actor=root;skin=renderer;skin.quality=SkinQuality.Bone4;visual=GetComponent<CharacterVisual>();var mesh=skin.sharedMesh;vertices=mesh.vertices;
   stoneBrute=visual&&visual.name.Contains("StoneBrute");
   // AccuRig can weight boots entirely to the calf, leaving the Foot and Toe
   // bones without mesh weights. Select the actual lowest sole geometry.
   var rest=vertices.Select(p=>skin.transform.TransformPoint(p)).ToArray();float centerX=skin.bounds.center.x;
   var ordered=Enumerable.Range(0,vertices.Length).OrderBy(i=>rest[i].y).ToArray();
   samples=ordered.Where(i=>rest[i].x<centerX).Take(128).Concat(ordered.Where(i=>rest[i].x>=centerX).Take(128)).Distinct().ToArray();
   if(samples.Length==0)Debug.LogError("No sole vertices for "+skin.name);
   // Whole-body floor (death / rock brute): an even stride over the mesh plus the soles.
   int stride=Mathf.Max(1,vertices.Length/1500);
   bodySamples=Enumerable.Range(0,vertices.Length).Where(i=>i%stride==0).Concat(samples).Distinct().ToArray();
   bones=skin.bones;bindposes=mesh.bindposes;weights=mesh.boneWeights;skinning=new Matrix4x4[bones.Length];
   var used=new HashSet<int>();
   foreach(int i in bodySamples){var w=weights[i];used.Add(w.boneIndex0);used.Add(w.boneIndex1);used.Add(w.boneIndex2);used.Add(w.boneIndex3);}
   usedBones=used.Where(b=>b>=0&&b<bones.Length&&b<bindposes.Length).ToArray();
   frameOffset=(nextOffset++)%10;
  }
  void LateUpdate(){
   int every=skin&&skin.isVisible?2:10;
   if((Time.frameCount+frameOffset)%every==0)SnapPose();
  }
  public void SnapPose(){
   if(!skin||!actor||samples==null||samples.Length==0||!RealmGame.I||RealmGame.I.Screen!=GameScreen.Playing)return;
   if(weights==null||weights.Length!=vertices.Length){SnapByBake();return;}
   foreach(int b in usedBones){var t=bones[b];skinning[b]=t?t.localToWorldMatrix*bindposes[b]:skin.transform.localToWorldMatrix;}
   bool body=stoneBrute||(visual&&visual.CurrentState=="death");
   // Whole-body poses (death, the rock brute) keep the exact original full bake: a vertex sample can miss a
   // low extremity on a large boss. They are short-lived (death) or a single boss, so the cost stays small.
   if(body){SnapByBake();return;}
   float floor=float.PositiveInfinity;
   foreach(int i in body?bodySamples:samples){
    var w=weights[i];var v=vertices[i];
    float y=w.weight0*Y(skinning[w.boneIndex0],v)+w.weight1*Y(skinning[w.boneIndex1],v)+w.weight2*Y(skinning[w.boneIndex2],v)+w.weight3*Y(skinning[w.boneIndex3],v);
    if(y<floor)floor=y;
   }
   if(float.IsInfinity(floor)||float.IsNaN(floor))return;
   transform.position+=Vector3.up*(actor.position.y-floor+.005f);
  }
  static float Y(Matrix4x4 m,Vector3 v)=>m.m10*v.x+m.m11*v.y+m.m12*v.z+m.m13;
  // Fallback for meshes without legacy 4-bone weights: the original exact path.
  Mesh posedMesh;readonly List<Vector3> posedVertices=new List<Vector3>();
  void SnapByBake(){
   if(!posedMesh)posedMesh=new Mesh{name="Enemy sole pose"};
   skin.BakeMesh(posedMesh,false);posedMesh.GetVertices(posedVertices);
   float floor=float.PositiveInfinity;var m=skin.transform.localToWorldMatrix;
   if(stoneBrute||(visual&&visual.CurrentState=="death")){foreach(var p in posedVertices)floor=Mathf.Min(floor,m.MultiplyPoint3x4(p).y);}
   else foreach(int i in samples)floor=Mathf.Min(floor,m.MultiplyPoint3x4(posedVertices[i]).y);
   transform.position+=Vector3.up*(actor.position.y-floor+.005f);
  }
  void OnDestroy(){if(posedMesh){if(Application.isPlaying)Destroy(posedMesh);else DestroyImmediate(posedMesh);}}
 }
}
