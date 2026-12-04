using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LostRealms {
 // Foreground D3D11 GPU shader validation for Phase 4 shaders & HDR post-processing
 // (batch -quit never compiles shader variants — real rendering proves 0% magenta).
 public static class PostProbe {
  public static void Diagnose() {
   var sb = new StringBuilder();
   var shader = Resources.Load<Shader>("Shaders/RealmPost");
   sb.AppendLine("shader=" + (shader ? "OK" : "NULL"));
   if (!shader) { Write(sb); EditorApplication.Exit(0); return; }

   var mat = new Material(shader);
   var cam = new GameObject("postprobe").AddComponent<Camera>();
   cam.clearFlags = CameraClearFlags.SolidColor;
   cam.backgroundColor = new Color(.4f, .5f, .6f);
   cam.gameObject.AddComponent<RealmPostFx>();

   // SDR render check
   cam.allowHDR = false;
   var rt = new RenderTexture(128, 72, 24);
   cam.targetTexture = rt;
   cam.Render();
   sb.AppendLine("magenta%=" + MagentaPercent(rt).ToString("0.0"));

   // HDR + ACES tonemap render check
   cam.allowHDR = true;
   var rtHdr = new RenderTexture(128, 72, 24, RenderTextureFormat.DefaultHDR);
   cam.targetTexture = rtHdr;
   cam.Render();
   sb.AppendLine("hdr_magenta%=" + MagentaPercent(rtHdr).ToString("0.0"));

   // Validate all Phase 4 custom shaders compile and render cleanly with 0% magenta
   string[] checkShaders = {
    "Shaders/RealmPost",
    "Shaders/RealmPanoramicSky",
    "Shaders/FoliageWind",
    "Shaders/Weathered",
    "Shaders/VfxAdditive",
    "Shaders/RealmLiquid",
    "Shaders/RealmAurora"
   };
   foreach (var sPath in checkShaders) {
    var sh = Resources.Load<Shader>(sPath);
    string sName = System.IO.Path.GetFileNameWithoutExtension(sPath);
    bool ok = sh && sh.isSupported && !ShaderUtil.ShaderHasError(sh);
    sb.AppendLine(sName + "_ok=" + (ok ? "YES" : "NO"));
   }

   // Real GPU render pass of RealmLiquid and RealmAurora
   RenderQuadShader(sb, "RealmLiquid", "Shaders/RealmLiquid");
   RenderQuadShader(sb, "RealmAurora", "Shaders/RealmAurora");

   RenderTexture.active = null;
   cam.targetTexture = null;
   Object.DestroyImmediate(rt);
   Object.DestroyImmediate(rtHdr);
   Object.DestroyImmediate(cam.gameObject);
   Object.DestroyImmediate(mat);
   Write(sb);
   Debug.Log("POST_PROBE_DONE\n" + sb);
   EditorApplication.Exit(0);
  }

  static void RenderQuadShader(StringBuilder sb, string label, string shaderPath) {
   var sh = Resources.Load<Shader>(shaderPath);
   if (!sh) { sb.AppendLine(label + "_magenta%=100.0"); return; }
   var mat = new Material(sh);
   var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
   quad.transform.position = Vector3.zero;
   quad.transform.localScale = Vector3.one * 3f;
   quad.GetComponent<Renderer>().sharedMaterial = mat;
   var cam = new GameObject("shaderprobe_" + label).AddComponent<Camera>();
   cam.clearFlags = CameraClearFlags.SolidColor;
   cam.backgroundColor = new Color(.05f, .07f, .12f);
   cam.transform.position = new Vector3(0f, 0f, -2.5f);
   cam.transform.LookAt(Vector3.zero);
   var rt = new RenderTexture(128, 72, 24, RenderTextureFormat.DefaultHDR);
   cam.targetTexture = rt;
   cam.Render();
   sb.AppendLine(label + "_magenta%=" + MagentaPercent(rt).ToString("0.0"));
   RenderTexture.active = null;
   cam.targetTexture = null;
   Object.DestroyImmediate(rt);
   Object.DestroyImmediate(cam.gameObject);
   Object.DestroyImmediate(quad);
   Object.DestroyImmediate(mat);
  }

  static float MagentaPercent(RenderTexture rt) {
   RenderTexture.active = rt;
   var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
   tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
   tex.Apply();
   RenderTexture.active = null;
   var px = tex.GetPixels();
   Object.DestroyImmediate(tex);
   int mag = 0;
   foreach (var c in px) if (c.r > .75f && c.g < .35f && c.b > .75f) mag++;
   return (float)mag / px.Length * 100f;
  }

  static void Write(StringBuilder sb) {
   string outDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Validation"));
   System.IO.Directory.CreateDirectory(outDir);
   System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "post-probe.txt"), sb.ToString());
  }
 }
}
