#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
namespace LostRealms {
 // Headless per-chapter frame-cost census. Run in play mode with -perfProbe
 // (Editor: -batchmode -force-d3d11 -executeMethod LostRealms.QualityValidation.Run -perfProbe).
 // Writes Validation/frame-cost.txt. Editor CPU times include editor overhead:
 // compare chapters against each other and before/after, not against a phone.
 public sealed class FrameCostProbe:MonoBehaviour {
  public static bool Requested=>Array.IndexOf(Environment.GetCommandLineArgs(),"-perfProbe")>=0;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void StartIfRequested(){if(Requested)new GameObject("Frame cost probe").AddComponent<FrameCostProbe>();}
  static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0&&i+1<a.Length?a[i+1]:fallback;}
  IEnumerator Start(){
   var report=new StringBuilder("Frame cost census ("+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+", quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]+", tag="+Arg("-perfTag","run")+")\n");
   report.AppendLine("chapter | cpu ms avg/p95 | batches | setpass | tris k | GC KB/frame | renderers(active) | skinned | animators | lights rt/shadow | particle sys playing | colliders | behaviours | GOs | materials(load→+10s) | GOs(+10s)");
   yield return null;yield return null;
   var g=RealmGame.I;if(!g){Debug.LogError("FRAME_COST_NO_GAME");Quit(1);yield break;}
   Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
   var chapters=Arg("-perfChapters","1,3,4,6,9,12,15,16,19,21,24,25").Split(',').Select(int.Parse);
   var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",15);
   var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
   var setpass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
   var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
   var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
   foreach(int chapter in chapters){
    g.LoadLevel(chapter);
    if(g.ChapterLoadError!=null){report.AppendLine(chapter+" | LOAD FAILED");continue;}
    for(int i=0;i<30;i++)yield return null;
    int materials0=Resources.FindObjectsOfTypeAll<Material>().Length,gos0=FindObjectsByType<Transform>(FindObjectsSortMode.None).Length;
    var frames=new List<float>();double b=0,s=0,t=0,a=0;int n=0;float until=Time.realtimeSinceStartup+10f;
    while(Time.realtimeSinceStartup<until){
     yield return null;frames.Add(Time.unscaledDeltaTime*1000f);
     b+=batches.LastValue;s+=setpass.LastValue;t+=tris.LastValue;a+=gc.LastValue;n++;
    }
    frames.Sort();float avg=frames.Average(),p95=frames[(int)(frames.Count*.95f)];
    double bAvg=b/n,sAvg=s/n,tAvgK=t/n/1000.0;
    if(Camera.main&&bAvg<1.0){
     var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();
     var prevTarget=Camera.main.targetTexture;Camera.main.targetTexture=rt;
     yield return null;
     double gb=0,gs=0,gt=0;const int gFrames=8;
     for(int gi=0;gi<gFrames;gi++){
      yield return null;
      long rb=batches.LastValue,rs=setpass.LastValue,rtri=tris.LastValue;
#if UNITY_EDITOR
      if(rb==0&&UnityEditor.UnityStats.drawCalls>0){rb=UnityEditor.UnityStats.drawCalls;rs=UnityEditor.UnityStats.setPassCalls;rtri=UnityEditor.UnityStats.triangles;}
#endif
      gb+=rb;gs+=rs;gt+=rtri;
     }
     Camera.main.targetTexture=prevTarget;rt.Release();Destroy(rt);
     bAvg=gb/gFrames;sAvg=gs/gFrames;tAvgK=gt/gFrames/1000.0;
    }
    var rends=FindObjectsByType<Renderer>(FindObjectsSortMode.None);
    var lights=FindObjectsByType<Light>(FindObjectsSortMode.None);
    var ps=FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
    report.AppendLine(chapter+" | "+avg.ToString("F2")+"/"+p95.ToString("F2")+" | "+bAvg.ToString("F0")+" | "+sAvg.ToString("F0")+" | "+tAvgK.ToString("F0")+" | "+(a/n/1024).ToString("F1")
     +" | "+rends.Length+"("+rends.Count(r=>r.enabled&&r.isVisible)+" visible)"
     +" | "+rends.Count(r=>r is SkinnedMeshRenderer)+" | "+FindObjectsByType<Animator>(FindObjectsSortMode.None).Length
     +" | "+lights.Count(l=>l.enabled)+"/"+lights.Count(l=>l.enabled&&l.shadows!=LightShadows.None)
     +" | "+ps.Count(p=>p.isPlaying)+"/"+ps.Length
     +" | "+FindObjectsByType<Collider>(FindObjectsSortMode.None).Length
     +" | "+FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Length
     +" | "+gos0
     +" | "+materials0+"→"+Resources.FindObjectsOfTypeAll<Material>().Length
     +" | "+FindObjectsByType<Transform>(FindObjectsSortMode.None).Length);
    if(chapter==chapters.First())report.AppendLine(TopBehaviours());
    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-perfDetail")>=0)yield return Markers(report);
    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-perfAB")>=0)yield return FixedAB(report);
    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-perfGC")>=0)yield return GcAB(report);
   }
   bool prevAr=GameLanguage.IsArabic;var prevScr=g.Screen;
   GameLanguage.SetArabic(true);g.Screen=GameScreen.Menu;
   double arGc=0;int arN=0;
   for(int ai=0;ai<20;ai++){yield return null;arGc+=gc.LastValue;arN++;}
   GameLanguage.SetArabic(prevAr);g.Screen=prevScr;
   report.AppendLine("GPU driver MB="+(UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver()/(1024f*1024f)).ToString("F2"));
   report.AppendLine("Arabic menu GC avg="+(arN>0?arGc/arN/1024.0:0.0).ToString("F1")+" KB/frame");
   report.AppendLine("Main-thread recorder last="+(main.LastValue/1e6).ToString("F2")+"ms");
   main.Dispose();batches.Dispose();setpass.Dispose();tris.Dispose();gc.Dispose();
   System.IO.Directory.CreateDirectory("Validation");System.IO.File.WriteAllText("Validation/frame-cost-"+Arg("-perfTag","run")+".txt",report.ToString());
   Debug.Log("FRAME_COST_DONE\n"+report);Quit(0);
  }
  // Per-marker timing: every Scripts-category marker (MonoBehaviour Update/OnGUI/etc.) plus key engine markers.
  static IEnumerator Markers(StringBuilder report){
   var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
   var recs=new List<(string name,ProfilerRecorder r)>();
   foreach(var h in handles){var d=ProfilerRecorderHandle.GetDescription(h);string n=d.Name;
    bool want=d.Category==ProfilerCategory.Scripts||n.Contains("OnGUI")||n.StartsWith("Physics.")||n=="Physics.Simulate"||n.Contains("Animator")||n.Contains("ParticleSystem.")||n.Contains("GC.Collect")||n.Contains("GUI.")||n.Contains("Skinning")||n.Contains("BehaviourUpdate")||n.Contains("FixedBehaviourUpdate")||n.Contains("LateBehaviourUpdate");
    if(!want||d.UnitType!=ProfilerMarkerDataUnit.TimeNanoseconds)continue;
    recs.Add((n,ProfilerRecorder.StartNew(d.Category,n,1)));}
   var sum=new double[recs.Count];int frames=0;float until=Time.realtimeSinceStartup+6f;
   while(Time.realtimeSinceStartup<until){yield return null;frames++;for(int i=0;i<recs.Count;i++)sum[i]+=recs[i].r.LastValue;}
   var order=Enumerable.Range(0,recs.Count).OrderByDescending(i=>sum[i]).Take(28);
   report.AppendLine("  top markers (ms/frame over "+frames+" frames, "+recs.Count+" markers):");
   foreach(int i in order)if(sum[i]>0)report.AppendLine("    "+(sum[i]/frames/1e6).ToString("F3")+"  "+recs[i].name);
   foreach(var x in recs)x.r.Dispose();
  }
  // Disable one FixedUpdate-owning type at a time and watch FixedBehaviourUpdate.
  static IEnumerator FixedAB(StringBuilder report){
   var rec=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"FixedBehaviourUpdate",1);
   var phys=ProfilerRecorder.StartNew(ProfilerCategory.Physics,"Physics.Simulate",1);
   double fu=0,ps=0;int n=0;
   IEnumerator Sample(){fu=ps=0;n=0;float until=Time.realtimeSinceStartup+3f;while(Time.realtimeSinceStartup<until){yield return null;fu+=rec.LastValue;ps+=phys.LastValue;n++;}}
   yield return Sample();report.AppendLine("  A/B baseline FixedBehaviourUpdate="+(fu/n/1e6).ToString("F2")+"ms physics="+(ps/n/1e6).ToString("F2")+"ms");
   foreach(string type in new[]{"MovingIsland","Enemy","Hero","ExplorationPhysicsStep","PushableBlock","RealmPhysicsProp","StormCrossing"}){
    var set=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m=>m.GetType().Name==type&&m.enabled).ToArray();if(set.Length==0)continue;
    foreach(var m in set)m.enabled=false;yield return Sample();foreach(var m in set)if(m)m.enabled=true;
    report.AppendLine("  without "+type+"x"+set.Length+": FixedBehaviourUpdate="+(fu/n/1e6).ToString("F2")+"ms physics="+(ps/n/1e6).ToString("F2")+"ms");
    yield return null;
   }
   rec.Dispose();phys.Dispose();
  }
  // Disable one behaviour type at a time and watch managed allocations per frame.
  static IEnumerator GcAB(StringBuilder report){
   var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);double a=0;int n=0;
   IEnumerator Sample(){a=0;n=0;float until=Time.realtimeSinceStartup+2f;while(Time.realtimeSinceStartup<until){yield return null;a+=gc.LastValue;n++;}}
   yield return Sample();double baseKb=a/n/1024;report.AppendLine("  GC baseline "+baseKb.ToString("F1")+" KB/frame");
   var types=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Select(m=>m.GetType()).Where(t=>t!=typeof(FrameCostProbe)&&t!=typeof(RealmGame)).Distinct().ToArray();
   var rows=new List<(string,double)>();
   foreach(var type in types){
    var set=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m=>m&&m.GetType()==type&&m.enabled).ToArray();if(set.Length==0)continue;
    foreach(var m in set)m.enabled=false;yield return Sample();foreach(var m in set)if(m)m.enabled=true;yield return null;
    rows.Add((type.Name+"x"+set.Length,baseKb-a/n/1024));
   }
   foreach(var r in rows.OrderByDescending(r=>r.Item2).Take(12))report.AppendLine("    "+r.Item2.ToString("F1")+" KB/frame  "+r.Item1);
   gc.Dispose();
  }
  static string TopBehaviours(){
   var counts=FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).GroupBy(m=>m.GetType().Name).OrderByDescending(x=>x.Count()).Take(18);
   return "  behaviour types: "+string.Join(", ",counts.Select(c=>c.Key+"×"+c.Count()));
  }
  static void Quit(int code){
#if UNITY_EDITOR
   UnityEditor.EditorApplication.Exit(code);
#else
   Application.Quit(code);
#endif
  }
 }
}
#endif
