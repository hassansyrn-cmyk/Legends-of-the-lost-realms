using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LostRealms {
 // Ported from the open-world game's OpenWorldWarmup: draw the combat VFX
 // materials off-screen a few per frame while the menu is up, so the first
 // spell/hit/explosion of a session doesn't stall on Resources.Load + shader
 // upload. It prepares material paths; it can't promise every device PSO.
 public static class RealmWarmup {
  public static readonly string[] CombatVfx={"ga_vfx_Shockwave_01","ga_vfx_Implosion_01","ga_vfx_LootDrop_01","ga_vfx_Impact_01","ga_vfx_Explosion_01","ga_vfx_Portal_01","ga_vfx_Hyperdrive_01","ga_vfx_Portal_02","ga_vfx_Electricity_01","eric_FX_LightPillar","ga_vfx_Sparks_01","ga_vfx_Explosion_02","ga_vfx_MuzzleFlash_01","ga_vfx_Heal_01","ga_vfx_Heal_02","ga_vfx_Flames_01","ga_vfx_FireBall_01","mayker_Slash Fire VFX","mayker_Slash Eletric VFX","mayker_Slash Water VFX","ga_vfx_Shield_01","eric_FX_LootDrop_Blue"};
  static bool done,running;
  public static bool Done=>done;
  struct Draw{public Mesh Mesh;public Material Material;public int Submesh;}
  public static IEnumerator Run(int perFrame=6){
   if(done||running)yield break;running=true;
   var draws=new List<Draw>();Mesh quad=null;GameObject host=null;RenderTexture target=null;CommandBuffer commands=null;
   try{
    foreach(string key in CombatVfx){
     var prefab=Vfx.Preload(key);if(!prefab)continue;
     foreach(var renderer in prefab.GetComponentsInChildren<Renderer>(true)){
      Mesh mesh=null;
      if(renderer is SkinnedMeshRenderer skin)mesh=skin.sharedMesh;
      else if(renderer is MeshRenderer){var filter=renderer.GetComponent<MeshFilter>();if(filter)mesh=filter.sharedMesh;}
      else if(renderer is ParticleSystemRenderer psr){mesh=psr.mesh;if(!mesh){if(!quad)quad=Quad();mesh=quad;}}
      if(!mesh)continue;
      foreach(var material in renderer.sharedMaterials)if(material)draws.Add(new Draw{Mesh=mesh,Material=Vfx.RepairedMaterial(material),Submesh=0});
     }
     yield return null; // one Resources.Load per frame keeps the menu smooth
    }
    host=new GameObject("Offscreen VFX warm-up",typeof(Camera));host.hideFlags=HideFlags.HideAndDontSave;
    var camera=host.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=1.2f;camera.nearClipPlane=.01f;camera.farClipPlane=10;
    target=RenderTexture.GetTemporary(64,64,24,RenderTextureFormat.ARGB32);
    commands=new CommandBuffer{name="VFX warm-up"};
    for(int start=0;start<draws.Count;start+=perFrame){
     commands.Clear();commands.SetRenderTarget(target);commands.ClearRenderTarget(true,true,Color.black);
     commands.SetViewProjectionMatrices(camera.worldToCameraMatrix,GL.GetGPUProjectionMatrix(camera.projectionMatrix,true));
     for(int i=start;i<Mathf.Min(start+perFrame,draws.Count);i++){
      var d=draws[i];if(!d.Material||!d.Mesh)continue;var b=d.Mesh.bounds;
      var matrix=Matrix4x4.TRS(Vector3.forward*4,Quaternion.identity,Vector3.one/Mathf.Max(.01f,b.extents.magnitude))*Matrix4x4.Translate(-b.center);
      for(int pass=0;pass<Mathf.Min(d.Material.passCount,2);pass++)commands.DrawMesh(d.Mesh,matrix,d.Material,d.Submesh,pass);
     }
     Graphics.ExecuteCommandBuffer(commands);
     yield return null;
    }
    done=true;
   }finally{
    if(commands!=null)commands.Release();
    if(target)RenderTexture.ReleaseTemporary(target);
    if(host)Object.Destroy(host);if(quad)Object.Destroy(quad);
    running=false;
   }
  }
  static Mesh Quad(){var m=new Mesh{name="Warm-up quad"};m.vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0),new Vector3(1,-1,0)};m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateBounds();return m;}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){done=running=false;}
 }
}
