using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Local rehearsal of the CI release build (RealmRelease.AndroidBundle): same IL2CPP / ARM64 / AAB / stripping
// settings, but signed with Unity's debug key so no passwords are involved, written outside Builds/, and every
// PlayerSettings value it touches is restored. Use it to catch player-only compile errors (code that compiles in the
// editor but not for Android, e.g. a missing built-in module) before spending a CI run.
//   Unity -batchmode -projectPath unity-3d -executeMethod ReleaseDryRun.AndroidBundle -dryRunOut <file.aab> -quit
public static class ReleaseDryRun {
 public static void AndroidBundle(){
  string output=Path.GetFullPath("Temp/ReleaseDryRun/LostRealms3D.aab");
  var args=System.Environment.GetCommandLineArgs();
  for(int i=0;i<args.Length-1;i++)if(args[i]=="-dryRunOut")output=Path.GetFullPath(args[i+1]);
  var target=NamedBuildTarget.Android;
  var backend=PlayerSettings.GetScriptingBackend(target);var arch=PlayerSettings.Android.targetArchitectures;
  var strip=PlayerSettings.GetManagedStrippingLevel(target);bool minify=PlayerSettings.Android.minifyRelease;
  bool custom=PlayerSettings.Android.useCustomKeystore;bool bundle=EditorUserBuildSettings.buildAppBundle;bool dev=EditorUserBuildSettings.development;
  int exit=1;
  try{
   PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);
   PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
   PlayerSettings.SetManagedStrippingLevel(target,ManagedStrippingLevel.Medium);
   PlayerSettings.Android.minifyRelease=true;PlayerSettings.Android.useCustomKeystore=false;
   EditorUserBuildSettings.buildAppBundle=true;EditorUserBuildSettings.development=false;
   Directory.CreateDirectory(Path.GetDirectoryName(output));
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.None});
   Debug.Log("RELEASE_DRY_RUN "+result.summary.result+" errors="+result.summary.totalErrors+" size="+result.summary.totalSize+" out="+output);
   exit=result.summary.result==BuildResult.Succeeded?0:1;
  }finally{
   PlayerSettings.SetScriptingBackend(target,backend);PlayerSettings.Android.targetArchitectures=arch;
   PlayerSettings.SetManagedStrippingLevel(target,strip);PlayerSettings.Android.minifyRelease=minify;
   PlayerSettings.Android.useCustomKeystore=custom;EditorUserBuildSettings.buildAppBundle=bundle;EditorUserBuildSettings.development=dev;
   AssetDatabase.SaveAssets();
  }
  if(Application.isBatchMode)EditorApplication.Exit(exit);
 }
}
