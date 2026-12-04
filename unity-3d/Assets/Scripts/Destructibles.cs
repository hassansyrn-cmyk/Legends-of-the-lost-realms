using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // Breakable crates/barrels: hit them with the blade and they burst into
 // physics debris and dust puffs, sometimes dropping a coin. Registered in a
 // static list so Hero.Attack can test reach without scene-wide searches.
 public sealed class BreakableCrate:MonoBehaviour {
  public static readonly List<BreakableCrate> All=new List<BreakableCrate>();
  Color shardColor;bool broken;
  public static void Place(Transform island,Vector3 localPos,Color color,bool barrel=false){
   var go=new GameObject(barrel?"Breakable barrel":"Breakable crate");
   go.transform.SetParent(island,false);go.transform.localPosition=localPos;
   var b=go.AddComponent<BreakableCrate>();b.shardColor=color;
   RealmProps.Container(go.transform,barrel,.72f);
   var col=go.AddComponent<BoxCollider>();col.center=Vector3.up*.36f;col.size=barrel?new Vector3(.7f,.72f,.7f):Vector3.one*.7f;
   All.Add(b);
  }
  void OnDestroy(){All.Remove(this);}
  public void Break(){
   var g=RealmGame.I;if(g==null||broken)return;broken=true;All.Remove(this);
   var collider=GetComponent<Collider>();if(collider)collider.enabled=false;
   if(Random.value<.55f)g.Collect(false);
   g.Sound("impact");
   KenneyPuff.Burst(transform.position+Vector3.up*.3f,shardColor,10,.85f);
   ImpactMarks.Place(transform.position,.7f,new Color(.4f,.34f,.26f));
   Destroy(gameObject);
  }
 }
 // Pushable block: a real rigidbody the CharacterController shoves via
 // Hero.OnControllerColliderHit. Rotation is frozen so it slides like a crate.
 public sealed class PushableBlock:MonoBehaviour {
  Rigidbody body;Collider shape;float nextCrushAt;
  public void ApplyGaleImpulse(Vector3 dir){if(!body||body.isKinematic)return;dir.y=0;if(dir.sqrMagnitude>.01f)body.AddForce(dir.normalized*7.5f,ForceMode.VelocityChange);}
  void Start(){
   body=GetComponent<Rigidbody>();shape=GetComponent<Collider>();
   body.useGravity=true;body.linearDamping=0f;
   // Hidden traversal slabs are intentionally forgiving for Aster. Loose
   // physics props must land on the visible mesh instead of those rectangles.
   var world=GetComponentInParent<RealmWorld>();
   if(world)foreach(var c in world.GetComponentsInChildren<Collider>()){
    if(c is MeshCollider||c.isTrigger||c.attachedRigidbody)continue;
    var r=c.GetComponent<Renderer>();
    if(r&&!r.enabled)Physics.IgnoreCollision(shape,c);
   }
  }
  void FixedUpdate(){
   var g=RealmGame.I;if(!body||body.isKinematic||(g&&g.Screen!=GameScreen.Playing))return;
   // Sliding resistance belongs to the deck; vertical gravity stays undamped.
   var velocity=body.linearVelocity;
   float drag=Mathf.Exp(-5f*Time.fixedDeltaTime);
   velocity.x*=drag;velocity.z*=drag;body.linearVelocity=velocity;
   float hSpd=new Vector2(velocity.x,velocity.z).magnitude;
   if(hSpd>1.6f&&Time.time>=nextCrushAt){
    var foes=g.RentEnemySnapshot();
    try{for(int i=0;i<foes.Count;i++){
     var e=foes[i];if(!e||e.Health<=0)continue;
     Vector3 d=e.transform.position-transform.position;if(Mathf.Abs(d.y)>1.6f)continue;d.y=0;
     if(d.magnitude<=1.25f+e.Radius){
      e.Hit(4.5f,-1,false,new Vector3(velocity.x,0,velocity.z).normalized,true);
      if(!e.Boss)e.Stun(1.2f);
      DamageTip.Show(e.transform.position+Vector3.up*1.9f,"CRUSHED!",new Color(1f,.75f,.3f));
      nextCrushAt=Time.time+.6f;break;
     }
    }}finally{g.ReturnEnemySnapshot(foes);}
   }
   bool supported=false;
   foreach(var hit in Physics.RaycastAll(body.position+Vector3.up*.08f,Vector3.down,.2f,~0,QueryTriggerInteraction.Ignore)){
    if(hit.collider==shape||Physics.GetIgnoreCollision(shape,hit.collider)||hit.normal.y<.5f)continue;
    supported=true;break;
   }
   if(!supported){
    body.WakeUp();
    // Once airborne it must not be carried sideways by its former ferry.
    if(g&&g.World&&transform.parent!=g.World.transform)transform.SetParent(g.World.transform,true);
   }
  }
  public static void Place(Transform island,Vector3 localPos,Color color){
   var go=new GameObject("Pushable block");go.transform.SetParent(island,false);go.transform.localPosition=localPos;
   RealmProps.Container(go.transform,false,.8f,true);
   var col=go.AddComponent<BoxCollider>();col.center=Vector3.up*.4f;col.size=new Vector3(.85f,.8f,.85f);
   var rb=go.AddComponent<Rigidbody>();rb.mass=9f;rb.useGravity=true;rb.linearDamping=0f;rb.angularDamping=8f;
   rb.constraints=RigidbodyConstraints.FreezeRotation;
   rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   go.AddComponent<RealmPhysicsProp>();
   go.AddComponent<PushableBlock>();
  }
 }
 // Props freeze with the game state, and debris is reclaimed when a realm unloads.
 public sealed class RealmPhysicsProp:MonoBehaviour {
  public float Lifetime;Rigidbody body;Vector3 linear,angular;bool paused;float age;
  void Awake(){body=GetComponent<Rigidbody>();}
  void FixedUpdate(){
   var g=RealmGame.I;bool stop=g&&g.Screen!=GameScreen.Playing;
   if(stop!=paused){
    paused=stop;
    if(stop){linear=body.linearVelocity;angular=body.angularVelocity;body.isKinematic=true;}
    else{body.isKinematic=false;body.linearVelocity=linear;body.angularVelocity=angular;}
   }
   if(stop)return;age+=Time.fixedDeltaTime;
   if((Lifetime>0&&age>=Lifetime)||transform.position.y<-18)Destroy(gameObject);
  }
 }
 // Converted static lanterns into a gentle pendulum.
 public sealed class LanternSwing:MonoBehaviour {
  Transform pivot;float phase;
  public void Bind(Transform p){pivot=p;phase=Random.value*6.283f;}
  void Update(){
   if(!pivot)return;var g=RealmGame.I;if(g&&g.Screen!=GameScreen.Playing)return;
   pivot.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.timeSinceLevelLoad*1.5f+phase)*9f);
  }
 }
}
