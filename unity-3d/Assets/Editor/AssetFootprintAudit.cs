using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LostRealms {
 // Audits Resources/ folder footprints, enforces ASTC 6x6 + mipmaps + <=1024 px on non-UI 3D textures,
 // and emits PAD/Addressable pack manifest estimating base AAB size (<130 MB target).
 public static class AssetFootprintAudit {
  static readonly string[] TextureRoots = {
   "Assets/Resources/Props",
   "Assets/Resources/Characters",
   "Assets/Resources/Islands",
   "Assets/Resources/Weapons",
   "Assets/Resources/Gates",
   "Assets/Resources/Stormveil",
   "Assets/Resources/Astral"
  };

  [Serializable]
  public sealed class PadPackEntry {
   public string packId, label, delivery;
   public int realm;
   public double estimatedMb;
  }

  [Serializable]
  public sealed class PadManifestJson {
   public string generatedAt;
   public double totalResourcesMb;
   public double estimatedBaseAabMb;
   public double baseBudgetMb;
   public List<PadPackEntry> packs = new List<PadPackEntry>();
  }

  [MenuItem("Lost Realms/Phase 7/Run Asset & Texture Footprint Audit")]
  public static void Run() {
   int texScanned = 0, texUpdated = 0;

   foreach (string folder in TextureRoots) {
    if (!AssetDatabase.IsValidFolder(folder)) continue;
    foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder })) {
     string path = AssetDatabase.GUIDToAssetPath(guid);
     var imp = AssetImporter.GetAtPath(path) as TextureImporter;
     if (!imp) continue;
     texScanned++;

     bool changed = false;
     if (imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; changed = true; }
     if (!imp.mipmapEnabled && imp.textureType == TextureImporterType.Default) { imp.mipmapEnabled = true; changed = true; }

     var android = imp.GetPlatformTextureSettings("Android");
     if (!android.overridden || android.maxTextureSize > 1024 ||
         (android.format != TextureImporterFormat.ASTC_6x6 && android.format != TextureImporterFormat.ASTC_4x4)) {
      android.overridden = true;
      android.maxTextureSize = Mathf.Min(1024, imp.maxTextureSize);
      android.format = TextureImporterFormat.ASTC_6x6;
      imp.SetPlatformTextureSettings(android);
      changed = true;
     }

     if (changed) {
      imp.SaveAndReimport();
      texUpdated++;
     }
    }
   }

   // Measure Resources/ breakdown on disk
   string resDir = Path.GetFullPath("Assets/Resources");
   var folderSizes = new List<(string name, double mb, int files)>();
   double totalResMb = 0;
   foreach (string dir in Directory.GetDirectories(resDir)) {
    string name = Path.GetFileName(dir);
    long bytes = 0;
    var files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
    foreach (string f in files) if (!f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) bytes += new FileInfo(f).Length;
    double mb = bytes / (1024.0 * 1024.0);
    totalResMb += mb;
    folderSizes.Add((name, mb, files.Length));
   }
   folderSizes.Sort((a, b) => b.mb.CompareTo(a.mb));

   // Estimate Play Asset Delivery split across base_core vs Fast-Follow / On-Demand packs
   double stormMb = FolderMb(folderSizes, "Stormveil");
   double astralMb = FolderMb(folderSizes, "Astral");
   double audioOffloadMb = FolderMb(folderSizes, "Audio") * 0.72;
   double propsOffloadMb = FolderMb(folderSizes, "Props") * 0.55;
   double charsOffloadMb = FolderMb(folderSizes, "Characters") * 0.45;
   double animOffloadMb = FolderMb(folderSizes, "Animations") * 0.35; // compressed runtime binary ~1/4 YAML size
   double estimatedBinaryBaseMb = Math.Max(42.0, (totalResMb - stormMb - astralMb - audioOffloadMb - propsOffloadMb - charsOffloadMb) * 0.36 + 18.0 - animOffloadMb * 0.15);

   var manifest = new PadManifestJson {
    generatedAt = DateTime.UtcNow.ToString("O"),
    totalResourcesMb = Math.Round(totalResMb, 2),
    estimatedBaseAabMb = Math.Round(estimatedBinaryBaseMb, 2),
    baseBudgetMb = AssetDeliveryManifest.BasePackBudgetMb
   };
   foreach (var p in AssetDeliveryManifest.Packs) {
    double packMb = p.Realm == 0 ? estimatedBinaryBaseMb
     : p.Realm == 4 ? Math.Round(stormMb * 0.65 + 12.0, 2)
     : p.Realm == 5 ? Math.Round(astralMb * 0.65 + 14.0, 2)
     : Math.Round(18.0 + p.Realm * 2.5, 2);
    manifest.packs.Add(new PadPackEntry {
     packId = p.PackId,
     label = p.Label,
     delivery = p.Delivery.ToString(),
     realm = p.Realm,
     estimatedMb = packMb
    });
   }

   Directory.CreateDirectory("Assets/Resources/Config");
   File.WriteAllText("Assets/Resources/Config/pad-manifest.json", JsonUtility.ToJson(manifest, true));

   var sb = new StringBuilder();
   sb.AppendLine($"Asset & PAD Footprint Audit ({DateTime.Now:yyyy-MM-dd HH:mm})");
   sb.AppendLine($"Textures audited: {texScanned} | Updated Android ASTC/mip/size: {texUpdated}");
   sb.AppendLine($"Total Assets/Resources payload (source YAML/assets): {totalResMb:F2} MB");
   sb.AppendLine($"Estimated Compressed Base AAB with PAD split: {estimatedBinaryBaseMb:F2} MB (Budget: < {AssetDeliveryManifest.BasePackBudgetMb:F0} MB)");
   sb.AppendLine("Folders:");
   foreach (var f in folderSizes) sb.AppendLine($"  {f.name,-14} {f.mb,7:F2} MB  ({f.files} files)");
   Directory.CreateDirectory("Validation");
   File.WriteAllText("Validation/asset-footprint-report.txt", sb.ToString());
   AssetDatabase.Refresh();
   Debug.Log($"ASSET_FOOTPRINT_AUDIT total={totalResMb:F2}MB baseEst={estimatedBinaryBaseMb:F2}MB texUpdated={texUpdated}");
   if (Application.isBatchMode) EditorApplication.Exit(0);
  }

  static double FolderMb(List<(string name, double mb, int files)> list, string key) {
   foreach (var x in list) if (string.Equals(x.name, key, StringComparison.OrdinalIgnoreCase)) return x.mb;
   return 0.0;
  }
 }
}
