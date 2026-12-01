using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace LostRealms {
 // Combat feel ported from the open-world game:
 //  - last-kill slow motion (OpenWorldEnemies.Feedback, "LastKillSlowMo"): the final foe of a fight of two or more,
 //    or an elite, falls in 0.3 s of real time at 0.35x; at most once every 12 s; never for guardians.
 //  - elemental deaths (OpenWorldEnemies.DeathStyle), applied in EnemyDeathFall: ember chars, frost freezes then
 //    shatters, gale swirls, the skeleton crumbles to bone dust. The platformer keeps its in-place ash finish
 //    (bodies never sink through the deck, per the death-fall rule).
 //  - dash afterimages (OpenWorldAfterimage), in DashAfterimage below.
 public static class CombatVfx {
  static float lastSlowMo=-100f;static readonly List<float> killTimes=new List<float>();
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){lastSlowMo=-100f;killTimes.Clear();}
  public static void OnKill(Enemy e){
   var g=RealmGame.I;if(!g||!g.Player||!e||e.Boss||RealmGame.Testing)return;
   float now=Time.unscaledTime;killTimes.Add(now);killTimes.RemoveAll(t=>now-t>8f);
   if(now-lastSlowMo<12f)return;
   bool worthy=killTimes.Count>=2||e.Kind==14||e.Affix!=0;if(!worthy)return;
   Vector3 p=g.Player.transform.position;
   foreach(var other in g.Enemies)if(other&&other!=e&&other.Health>0&&(other.transform.position-p).sqrMagnitude<14f*14f)return;
   lastSlowMo=now;g.SlowMo(.3f,.35f);
  }
  // Ash colour and VFX per killing element (-1 physical). Used by EnemyDeathFall.
  public static readonly Color[] DeathTint={new Color(.2f,.15f,.13f),new Color(.62f,.9f,1.15f),Color.white};
  public static Color AshColour(int element,bool undead)=>undead?new Color(.86f,.83f,.74f):element==0?new Color(.18f,.14f,.12f):element==1?new Color(.72f,.92f,1f):new Color(.4f,.34f,.3f);
 }

 // Additive ghost snapshots of Aster along a dash. Snapshot meshes are pooled (4 ghosts); BakeMesh runs only at
 // the three spawn moments of a dash (0.9 s cooldown), never per frame.
 public sealed class DashAfterimage:MonoBehaviour {
  const int Pool=4;const float Life=.32f;
  sealed class Ghost{public GameObject root;public readonly List<(Transform t,Mesh m,MeshRenderer r)> parts=new List<(Transform,Mesh,MeshRenderer)>();public float age=Life;public Color tint;}
  readonly Ghost[] ghosts=new Ghost[Pool];int next;static Material material;static MaterialPropertyBlock block;static readonly int TintId=Shader.PropertyToID("_TintColor");
  public void Burst(Color tint){if(isActiveAndEnabled)StartCoroutine(Spawn(tint));}
  IEnumerator Spawn(Color tint){yield return new WaitForSeconds(.05f);for(int i=0;i<3;i++){Snapshot(new Color(tint.r,tint.g,tint.b,.36f-.08f*i));yield return new WaitForSeconds(.07f);}}
  void Snapshot(Color tint){
   var hero=GetComponent<Hero>();if(!hero||!hero.Visual)return;
   if(!material){var shader=Resources.Load<Shader>("Shaders/VfxAdditive");if(!shader)return;material=new Material(shader){name="Dash afterimage"};}
   block??=new MaterialPropertyBlock();
   var skins=hero.Visual.GetComponentsInChildren<SkinnedMeshRenderer>();if(skins.Length==0)return;
   var g=ghosts[next]??=new Ghost();next=(next+1)%Pool;
   if(!g.root){g.root=new GameObject("Dash afterimage");g.parts.Clear();}
   var world=RealmGame.I&&RealmGame.I.World?RealmGame.I.World.transform:null;
   if(g.root.transform.parent!=world)g.root.transform.SetParent(world,false);
   while(g.parts.Count<skins.Length){var t=new GameObject("Ghost part").transform;t.SetParent(g.root.transform,false);var m=new Mesh{name="Afterimage"};t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;var r=t.gameObject.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;g.parts.Add((t,m,r));}
   for(int i=0;i<g.parts.Count;i++){
    var part=g.parts[i];bool use=i<skins.Length&&skins[i]&&skins[i].enabled&&skins[i].sharedMesh;part.t.gameObject.SetActive(use);if(!use)continue;
    var s=skins[i];s.BakeMesh(part.m);
    part.t.SetPositionAndRotation(s.transform.position,s.transform.rotation);part.t.localScale=Vector3.one;
    // BakeMesh(m) excludes the renderer's scale: reapply it relative to the ghost root.
    var ls=s.transform.lossyScale;part.t.localScale=new Vector3(ls.x,ls.y,ls.z);
    var mats=part.r.sharedMaterials;if(mats.Length!=part.m.subMeshCount){mats=new Material[part.m.subMeshCount];}for(int k=0;k<mats.Length;k++)mats[k]=material;part.r.sharedMaterials=mats;
   }
   g.root.SetActive(true);g.age=0;g.tint=tint;Apply(g);
  }
  void Apply(Ghost g){
   float a=Mathf.Clamp01(1f-g.age/Life);block.SetColor(TintId,new Color(g.tint.r,g.tint.g,g.tint.b,g.tint.a*a*a));
   foreach(var p in g.parts)if(p.r)p.r.SetPropertyBlock(block);
  }
  void Update(){
   float dt=Time.deltaTime;
   foreach(var g in ghosts){if(g==null||!g.root||!g.root.activeSelf)continue;g.age+=dt;if(g.age>=Life){g.root.SetActive(false);continue;}Apply(g);}
  }
  void OnDestroy(){foreach(var g in ghosts){if(g==null)continue;foreach(var p in g.parts)if(p.m)Destroy(p.m);if(g.root)Destroy(g.root);}}
 }
}
