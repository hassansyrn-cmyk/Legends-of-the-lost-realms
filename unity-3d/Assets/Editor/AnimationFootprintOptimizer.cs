using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LostRealms {
 // Offline YAML keyframe & constant-scale curve optimizer reducing Resources/Animations/ footprint safely.
 // Strictly excludes Assets/Resources/Animations/Aster/*.anim per AGENTS.md guardrails.
 public static class AnimationFootprintOptimizer {
  [MenuItem("Lost Realms/Phase 7/Optimize Animation Footprint")]
  public static void Run() {
   const string rootFolder = "Assets/Resources/Animations";
   string[] guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { rootFolder });

   long bytesBefore = 0, bytesAfter = 0;
   long keysBefore = 0, keysAfter = 0;
   int scanned = 0, modifiedClips = 0, skippedAster = 0, strippedScaleCurves = 0;

   var paths = new List<string>(guids.Length);
   foreach (var g in guids) {
    string p = AssetDatabase.GUIDToAssetPath(g).Replace('\\', '/');
    if (!p.EndsWith(".anim", StringComparison.OrdinalIgnoreCase)) continue;
    if (p.IndexOf("/Animations/Aster/", StringComparison.OrdinalIgnoreCase) >= 0) {
     skippedAster++;
     if (File.Exists(p)) {
      long len = new FileInfo(p).Length;
      bytesBefore += len;
      bytesAfter += len;
     }
     continue;
    }
    paths.Add(p);
   }

   for (int i = 0; i < paths.Count; i++) {
    string p = paths[i];
    if (File.Exists(p)) bytesBefore += new FileInfo(p).Length;
    scanned++;
   }

   AssetDatabase.StartAssetEditing();
   try {
    foreach (string path in paths) {
     var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
     if (!clip) continue;

     bool isAsterMotion = path.IndexOf("/AsterMotion/", StringComparison.OrdinalIgnoreCase) >= 0;
     var bindings = AnimationUtility.GetCurveBindings(clip);
     bool dirty = false;

     foreach (var b in bindings) {
      var curve = AnimationUtility.GetEditorCurve(clip, b);
      if (curve == null || curve.length == 0) continue;
      int origLen = curve.length;
      keysBefore += origLen;

      // Strip constant identity scale curves
      if (b.propertyName.StartsWith("m_LocalScale", StringComparison.Ordinal) && IsConstantNear(curve, 1f, 0.002f)) {
       AnimationUtility.SetEditorCurve(clip, b, null);
       strippedScaleCurves++;
       dirty = true;
       continue;
      }

      // Preserve exact root trajectories in AsterMotion for stride-matching & foot grounding
      if (isAsterMotion && (b.propertyName.StartsWith("Root", StringComparison.Ordinal) ||
          b.propertyName.StartsWith("Motion", StringComparison.Ordinal) ||
          b.propertyName.StartsWith("m_LocalPosition", StringComparison.Ordinal))) {
       keysAfter += origLen;
       continue;
      }

      if (origLen <= 6) {
       keysAfter += origLen;
       continue;
      }

      float tol = isAsterMotion
       ? 0.0025f
       : (b.propertyName.StartsWith("RootT.", StringComparison.Ordinal) || b.propertyName.Contains("Position") ? 0.001f : 0.004f);

      var reduced = SimplifyCurve(curve, tol);
      if (reduced != null && reduced.length < origLen) {
       AnimationUtility.SetEditorCurve(clip, b, reduced);
       keysAfter += reduced.length;
       dirty = true;
      } else {
       keysAfter += origLen;
      }
     }

     if (dirty) {
      EditorUtility.SetDirty(clip);
      modifiedClips++;
     }
    }
   } finally {
    AssetDatabase.StopAssetEditing();
   }

   if (modifiedClips > 0) AssetDatabase.SaveAssets();

   foreach (string path in paths) {
    if (File.Exists(path)) bytesAfter += new FileInfo(path).Length;
   }

   double beforeMb = bytesBefore / (1024.0 * 1024.0);
   double afterMb = bytesAfter / (1024.0 * 1024.0);
   double savedMb = beforeMb - afterMb;

   Directory.CreateDirectory("Validation");
   var sb = new StringBuilder();
   sb.AppendLine($"Animation Footprint Report ({DateTime.Now:yyyy-MM-dd HH:mm})");
   sb.AppendLine($"Scanned non-Aster clips: {scanned} | Modified: {modifiedClips} | Skipped protected Aster clips: {skippedAster}");
   sb.AppendLine($"Constant scale curves stripped: {strippedScaleCurves}");
   sb.AppendLine($"Keyframes: {keysBefore:N0} -> {keysAfter:N0}");
   sb.AppendLine($"Total Size: {beforeMb:F2} MB -> {afterMb:F2} MB (Saved {savedMb:F2} MB)");
   File.WriteAllText("Validation/animation-footprint.txt", sb.ToString());
   Debug.Log($"ANIMATION_FOOTPRINT_OPTIMIZED before={beforeMb:F2}MB after={afterMb:F2}MB saved={savedMb:F2}MB modified={modifiedClips}");
   if (Application.isBatchMode) EditorApplication.Exit(0);
  }

  static bool IsConstantNear(AnimationCurve c, float target, float eps) {
   var keys = c.keys;
   for (int i = 0; i < keys.Length; i++) {
    if (Mathf.Abs(keys[i].value - target) > eps) return false;
   }
   return true;
  }

  static AnimationCurve SimplifyCurve(AnimationCurve src, float tolerance) {
   var keys = src.keys;
   int n = keys.Length;
   if (n <= 4) return src;

   bool[] keep = new bool[n];
   keep[0] = true;
   keep[n - 1] = true;
   RdpMark(keys, 0, n - 1, tolerance, keep);

   int kept = 0;
   for (int i = 0; i < n; i++) if (keep[i]) kept++;
   if (kept >= n) return src;

   var outKeys = new Keyframe[kept];
   int idx = 0;
   for (int i = 0; i < n; i++) {
    if (!keep[i]) continue;
    var k = keys[i];
    k.weightedMode = WeightedMode.None;
    outKeys[idx++] = k;
   }
   var result = new AnimationCurve(outKeys) {
    preWrapMode = src.preWrapMode,
    postWrapMode = src.postWrapMode
   };
   for (int i = 0; i < result.length; i++) AnimationUtility.SetKeyLeftTangentMode(result, i, AnimationUtility.TangentMode.ClampedAuto);
   return result;
  }

  static void RdpMark(Keyframe[] keys, int first, int last, float eps, bool[] keep) {
   if (last - first <= 1) return;
   float t0 = keys[first].time, v0 = keys[first].value;
   float dt = Mathf.Max(1e-5f, keys[last].time - t0);
   float dv = keys[last].value - v0;

   float maxErr = -1f;
   int maxIdx = -1;
   for (int i = first + 1; i < last; i++) {
    float frac = (keys[i].time - t0) / dt;
    float interp = v0 + dv * frac;
    float err = Mathf.Abs(keys[i].value - interp);
    if (err > maxErr) {
     maxErr = err;
     maxIdx = i;
    }
   }

   if (maxErr > eps && maxIdx > first && maxIdx < last) {
    keep[maxIdx] = true;
    RdpMark(keys, first, maxIdx, eps, keep);
    RdpMark(keys, maxIdx, last, eps, keep);
   }
  }
 }
}
