using System.Text;
using UnityEditor;
using UnityEngine;
namespace LostRealms {
 // Real GPU check for LostRealms/FoliageWind (batch -quit never compiles shader variants, which is how a magenta
 // screen once shipped). Renders a real foliage prop with the wind material through a camera, lit by a directional
 // light with shadows, at two moments of wind time, and counts magenta pixels plus how much the silhouette moved.
 // Run with the editor closed: -batchmode -force-d3d11 -executeMethod LostRealms.FoliageProbe.Diagnose
 // -> Validation/foliage-probe.txt (needs magenta%=0.0 and moved%>0).
 public static class FoliageProbe {
  public static void Diagnose(){
   var sb=new StringBuilder();
   var shader=Resources.Load<Shader>("Shaders/FoliageWind");
   sb.AppendLine("load="+(shader?"OK":"NULL"));
   if(shader){
    sb.AppendLine("isSupported="+(shader.isSupported?"YES":"NO"));
    sb.AppendLine("hasErrors="+(ShaderUtil.ShaderHasError(shader)?"YES":"NO"));
    var tex=Resources.Load<Texture2D>("Props/Textures/Nature_basecolor");
    var mat=new Material(shader){mainTexture=tex};mat.SetFloat("_Sway",.6f);mat.SetFloat("_Flutter",.08f);
    var source=Resources.Load<GameObject>("Props/Nature/Tree_01");
    var prop=source?Object.Instantiate(source):GameObject.CreatePrimitive(PrimitiveType.Cylinder);
    prop.transform.position=Vector3.zero;
    foreach(var r in prop.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;
    var b=prop.GetComponentInChildren<Renderer>().bounds;foreach(var r in prop.GetComponentsInChildren<Renderer>())b.Encapsulate(r.bounds);
    sb.AppendLine("prop="+(source?"Tree_01":"cylinder")+" size="+b.size);
    var sun=new GameObject("probe sun").AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(50,-30,0);
    var cam=new GameObject("probe cam").AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.fieldOfView=50;
    float d=Mathf.Max(b.size.x,b.size.y,b.size.z)*1.6f+1f;cam.transform.position=b.center+new Vector3(0,0,-d);cam.transform.LookAt(b.center);
    // Unity rewrites _Time on every render, so the second shot flips the wind direction instead.
    mat.SetVector("_WindDir",new Vector4(1,0,0,0));
    var a=Shoot(cam,out string first);
    mat.SetVector("_WindDir",new Vector4(-1,0,0,0));
    var c=Shoot(cam,out string second);
    int moved=0,lit=0;for(int i=0;i<a.Length;i++){bool on1=a[i].r+a[i].g+a[i].b>.05f,on2=c[i].r+c[i].g+c[i].b>.05f;if(on1)lit++;if(on1!=on2)moved++;}
    sb.AppendLine("t0 "+first);sb.AppendLine("t1 "+second);
    sb.AppendLine("covered%="+(lit*100f/a.Length).ToString("0.0")+" moved%="+(moved*100f/a.Length).ToString("0.00"));
    Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);Object.DestroyImmediate(prop);Object.DestroyImmediate(mat);
   }
   System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../Validation/foliage-probe.txt")),sb.ToString());
   Debug.Log("FOLIAGE_PROBE_DONE\n"+sb);
   EditorApplication.Exit(0);
  }
  static Color[] Shoot(Camera cam,out string stats){
   var rt=new RenderTexture(256,256,24);cam.targetTexture=rt;cam.Render();
   RenderTexture.active=rt;var tex=new Texture2D(256,256,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,256,256),0,0);tex.Apply();
   RenderTexture.active=null;cam.targetTexture=null;Object.DestroyImmediate(rt);
   var px=tex.GetPixels();Object.DestroyImmediate(tex);
   int mag=0;foreach(var p in px)if(p.r>.75f&&p.g<.35f&&p.b>.75f)mag++;
   stats="magenta%="+(mag*100f/px.Length).ToString("0.0");return px;
  }
 }
}
