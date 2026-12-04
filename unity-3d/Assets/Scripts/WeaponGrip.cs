using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Grip V2: every weapon sits in Aster's closed right fist the way a real hand holds it.
 //  - The weapon side comes from Resources/Weapons/weapon_grips.json (Editor: WeaponGripBake), measured on each mesh:
 //    the grip point on the handle axis, the handle->tip direction and the edge / axe-bit direction.
 //  - The hand side is rebuilt every frame from the finger bones (never from a bone's local axes, so any clip, rig or
 //    skin works): the handle runs across the palm from the little-finger knuckle toward the index knuckle (tilted a
 //    little forward), the edge faces the way the knuckles point, and the grip centre sits inside the curled fingers.
 //  - Fingers that an animation leaves open are curled into a fist round the handle (open world OpenWorldHandCurl).
 // Switch: WeaponGrip.Enabled (default ON). OFF = the per-weapon EquipEuler grip as before.
 public static class WeaponGrip {
  public static bool Enabled=true;
  public struct Data{public bool ok;public Vector3 grip,blade,edge;}
  [System.Serializable] class Entry{public int id;public Vector3 grip;public Vector3 blade;public Vector3 edge;}
  [System.Serializable] class Table{public List<Entry> grips;}
  static Dictionary<int,Data> table;
  public static Data For(WeaponId id){
   if(WeaponCatalog.IsUnarmedWeapon(id))return new Data{ok=true,grip=Vector3.zero,blade=Vector3.forward,edge=Vector3.up};
   if(table==null){
    table=new Dictionary<int,Data>();
    var text=Resources.Load<TextAsset>("Weapons/weapon_grips");
    if(text){try{var t=JsonUtility.FromJson<Table>(text.text);if(t!=null&&t.grips!=null)foreach(var e in t.grips)if(e.blade.sqrMagnitude>.5f&&e.edge.sqrMagnitude>.5f)table[e.id]=new Data{ok=true,grip=e.grip,blade=e.blade.normalized,edge=e.edge.normalized};}catch(System.Exception ex){Debug.LogWarning("[WeaponGrip] table unreadable: "+ex.Message);}}
   }
   return table.TryGetValue((int)id,out var d)?d:default;
  }
  // The weapon is placed so (model space) grip -> origin, blade -> +Z, edge -> +Y of the equip root.
  public static void Seat(Transform model,Data d){
   float s=model.localScale.x;
   var r=Quaternion.Inverse(Quaternion.LookRotation(d.blade,d.edge));
   model.localRotation=r;model.localPosition=-(r*(d.grip*s));
  }
  public const float ForwardTilt=15f,PalmDepth=.027f,KnuckleReach=.78f;
  // World grip centre and orientation (+Z out of the thumb side of the fist, +Y toward the knuckles).
  public static bool HandFrame(Animator a,out Vector3 position,out Quaternion rotation,out Vector3 palmNormal){
   position=default;rotation=Quaternion.identity;palmNormal=Vector3.zero;
   if(!a||!a.isHuman)return false;
   var hand=a.GetBoneTransform(HumanBodyBones.RightHand);var ip=a.GetBoneTransform(HumanBodyBones.RightIndexProximal);
   var mp=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);var rp=a.GetBoneTransform(HumanBodyBones.RightRingProximal);
   var lp=a.GetBoneTransform(HumanBodyBones.RightLittleProximal)??rp;
   var tp=a.GetBoneTransform(HumanBodyBones.RightThumbIntermediate)??a.GetBoneTransform(HumanBodyBones.RightThumbProximal);
   if(!hand||!ip||!mp||!lp)return false;
   Vector3 along=mp.position-hand.position;if(along.sqrMagnitude<1e-8f)return false;along.Normalize();
   Vector3 across=ip.position-lp.position;across-=along*Vector3.Dot(across,along);if(across.sqrMagnitude<1e-8f)return false;across.Normalize();
   Vector3 n=Vector3.Cross(along,across).normalized;
   if(tp&&Vector3.Dot(tp.position-hand.position,n)<0f)n=-n;
   Vector3 knuckles=(ip.position+mp.position+(rp?rp.position:mp.position)+lp.position)*.25f;
   float t=ForwardTilt*Mathf.Deg2Rad;Vector3 blade=(across*Mathf.Cos(t)+along*Mathf.Sin(t)).normalized;
   Vector3 edge=along-blade*Vector3.Dot(along,blade);
   position=Vector3.Lerp(hand.position,knuckles,KnuckleReach)+n*PalmDepth;
   rotation=Quaternion.LookRotation(blade,edge);palmNormal=n;
   return true;
  }

  // ---- fist (ported from the open world's OpenWorldHandCurl) ----
  static readonly HumanBodyBones[][] Fingers={
   new[]{HumanBodyBones.RightIndexProximal,HumanBodyBones.RightIndexIntermediate,HumanBodyBones.RightIndexDistal},
   new[]{HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightMiddleIntermediate,HumanBodyBones.RightMiddleDistal},
   new[]{HumanBodyBones.RightRingProximal,HumanBodyBones.RightRingIntermediate,HumanBodyBones.RightRingDistal},
   new[]{HumanBodyBones.RightLittleProximal,HumanBodyBones.RightLittleIntermediate,HumanBodyBones.RightLittleDistal}};
  static readonly float[] JointAngle={62f,78f,50f};
  public static int Curls{get;private set;}
  public static float MiddleCurl(Animator a){
   var hand=a.GetBoneTransform(HumanBodyBones.RightHand);var p=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
   var m=a.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate);var d=a.GetBoneTransform(HumanBodyBones.RightMiddleDistal);
   if(!hand||!p||!m||!d)return 90f;
   return Vector3.Angle(p.position-hand.position,d.position-m.position);
  }
  static readonly Transform[] saved=new Transform[16];static readonly Quaternion[] savedRot=new Quaternion[16];static int savedCount;
  // Curls the fingers round the handle when the current pose leaves them open; amount 0..1 follows the draw.
  public static void Fist(Animator a,Vector3 palmNormal,float amount){
   if(!a||amount<=.01f||palmNormal==Vector3.zero)return;
   float before=MiddleCurl(a);if(before>=50f)return;
   float k=Mathf.Clamp01(amount)*Mathf.Clamp01((50f-before)/40f);
   savedCount=0;
   foreach(var chain in Fingers)foreach(var b in chain){var t=a.GetBoneTransform(b);if(t&&savedCount<saved.Length){saved[savedCount]=t;savedRot[savedCount++]=t.localRotation;}}
   Curl(a,palmNormal,k);
   if(MiddleCurl(a)<before+10f*k){for(int i=0;i<savedCount;i++)if(saved[i])saved[i].localRotation=savedRot[i];Curl(a,-palmNormal,k);}
   Curls++;
  }
  static void Curl(Animator a,Vector3 n,float k){
   foreach(var chain in Fingers){
    for(int j=0;j<chain.Length;j++){
     var bone=a.GetBoneTransform(chain[j]);if(!bone)break;
     var next=j+1<chain.Length?a.GetBoneTransform(chain[j+1]):null;
     Vector3 dir=next?next.position-bone.position:bone.rotation*Vector3.forward;if(dir.sqrMagnitude<1e-10f)continue;
     var axis=Vector3.Cross(dir.normalized,n);if(axis.sqrMagnitude<1e-6f)continue;
     bone.rotation=Quaternion.AngleAxis(JointAngle[j]*k,axis.normalized)*bone.rotation;
    }
   }
   var thumbMid=a.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);var thumbTip=a.GetBoneTransform(HumanBodyBones.RightThumbDistal);
   if(thumbMid&&thumbTip){var dir=thumbTip.position-thumbMid.position;var axis=Vector3.Cross(dir.normalized,n);if(axis.sqrMagnitude>1e-6f)thumbMid.rotation=Quaternion.AngleAxis(30f*k,axis.normalized)*thumbMid.rotation;}
  }
 }
}
