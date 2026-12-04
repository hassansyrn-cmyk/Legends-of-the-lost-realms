using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LostRealms {
 // Play Asset Delivery (PAD) / Addressable-ready realm pack registry & on-demand AssetBundle unloader.
 public static class AssetDeliveryManifest {
  public const float BasePackBudgetMb = 130f;

  public enum DeliveryKind { InstallTime = 0, FastFollow = 1, OnDemand = 2 }

  public readonly struct PackInfo {
   public readonly string PackId, Label;
   public readonly DeliveryKind Delivery;
   public readonly int Realm;
   public PackInfo(string packId, string label, DeliveryKind delivery, int realm) {
    PackId = packId; Label = label; Delivery = delivery; Realm = realm;
   }
  }

  public static readonly PackInfo[] Packs = {
   new PackInfo("base_core", "Core Engine + Verdant Kingdom", DeliveryKind.InstallTime, 0),
   new PackInfo("pack_realm_2_dunes", "Burning Dunes (Ch 5-7)", DeliveryKind.InstallTime, 1),
   new PackInfo("pack_realm_3_frozen", "Frozen Peaks (Ch 8-10)", DeliveryKind.FastFollow, 2),
   new PackInfo("pack_realm_4_ember", "Emberfall (Ch 11-15)", DeliveryKind.FastFollow, 3),
   new PackInfo("pack_realm_5_storm", "Stormveil Expanse (Ch 16-20)", DeliveryKind.OnDemand, 4),
   new PackInfo("pack_realm_6_astral", "Astral Ruins & Endgame (Ch 21-25)", DeliveryKind.OnDemand, 5)
  };

  static readonly Dictionary<string, AssetBundle> mountedBundles = new Dictionary<string, AssetBundle>();

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { mountedBundles.Clear(); }

  public static int MountedCount => mountedBundles.Count;

  public static string PackForRealm(int realm) {
   int r = Mathf.Clamp(realm, 0, Packs.Length - 1);
   return Packs[r].PackId;
  }

  public static string PackForChapter(int chapter) {
   int realm = chapter <= 4 ? 0 : chapter <= 7 ? 1 : chapter <= 10 ? 2 : chapter <= 15 ? 3 : chapter <= 20 ? 4 : 5;
   return PackForRealm(realm);
  }

  public static IEnumerator MountRealmPackAsync(int realm) {
   string packId = PackForRealm(realm);
   if (mountedBundles.ContainsKey(packId)) yield break;

   string streamingCandidate = Path.Combine(Application.streamingAssetsPath, "AssetPacks", packId + ".bundle");
   string persistentCandidate = Path.Combine(Application.persistentDataPath, "AssetPacks", packId + ".bundle");
   string bundlePath = File.Exists(persistentCandidate) ? persistentCandidate : (File.Exists(streamingCandidate) ? streamingCandidate : null);

   if (string.IsNullOrEmpty(bundlePath)) yield break;

   var req = AssetBundle.LoadFromFileAsync(bundlePath);
   while (!req.isDone) yield return null;
   if (req.assetBundle != null) mountedBundles[packId] = req.assetBundle;
  }

  public static void UnloadUnusedRealmPacks(int keepRealm) {
   string keepId = PackForRealm(keepRealm);
   var toRemove = new List<string>();
   foreach (var kv in mountedBundles) {
    if (kv.Key != "base_core" && kv.Key != keepId) {
     if (kv.Value) kv.Value.Unload(true);
     toRemove.Add(kv.Key);
    }
   }
   for (int i = 0; i < toRemove.Count; i++) mountedBundles.Remove(toRemove[i]);
  }
 }
}
