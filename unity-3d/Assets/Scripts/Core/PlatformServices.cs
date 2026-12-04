using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public enum ConsentState { Unknown = 0, Personalized = 1, NonPersonalized = 2 }

 public interface IConsentService {
  ConsentState State { get; }
  bool HasDecision { get; }
  void SetConsent(ConsentState state);
 }

 public readonly struct StoreProduct {
  public readonly string Id, Title, PriceLabel, Description;
  public StoreProduct(string id, string title, string priceLabel, string description) {
   Id = id; Title = title; PriceLabel = priceLabel; Description = description;
  }
 }

 public interface IStorePurchaseService {
  bool IsAvailable { get; }
  StoreProduct[] Catalog { get; }
  bool IsOwned(string sku);
  void Purchase(string sku, Action<bool> onComplete);
  void RestorePurchases(Action<string[]> onRestored);
 }

 public interface ICloudSaveProvider {
  bool IsConnected { get; }
  string LastSyncStatus { get; }
  void Upload(int slot, string payloadJson);
  bool TryDownload(int slot, out string payloadJson);
 }

 public interface IPlatformAchievements {
  int SyncedCount { get; }
  void UnlockAchievement(string achievementId);
 }

 public sealed class LocalConsentService : IConsentService {
  const string PrefKey = "LostRealms3D.Consent";
  public ConsentState State => (ConsentState)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
  public bool HasDecision => State != ConsentState.Unknown;
  public void SetConsent(ConsentState state) {
   PlayerPrefs.SetInt(PrefKey, (int)state);
   PlayerPrefs.Save();
   RealmEventBus.Publish(new ConsentUpdatedEvent((int)state));
  }
 }

 public sealed class LocalStoreService : IStorePurchaseService {
  public const string SupporterSku = "remove_ads_supporter_crown";
  public const string AstralBundleSku = "astral_cosmetic_bundle";

  static readonly StoreProduct[] DefaultCatalog = {
   new StoreProduct(SupporterSku, "Supporter Crown & Ad-Free Vault", "$2.99", "Grants instant Free Chests without ads + permanent Supporter bonus"),
   new StoreProduct(AstralBundleSku, "Astral Wayfinder Pack", "$4.99", "Cosmetic bundle: 500 Gems + 20 Realm Shards + Exclusive Crown")
  };

  readonly HashSet<string> owned = new HashSet<string>();
  public bool IsAvailable => true;
  public StoreProduct[] Catalog => DefaultCatalog;
  public bool IsOwned(string sku) => owned.Contains(sku) || PlayerPrefs.GetInt("LostRealms3D.IAP." + sku, 0) == 1;

  public void Purchase(string sku, Action<bool> onComplete) {
   if (string.IsNullOrEmpty(sku)) { onComplete?.Invoke(false); return; }
   owned.Add(sku);
   PlayerPrefs.SetInt("LostRealms3D.IAP." + sku, 1);
   PlayerPrefs.Save();
   onComplete?.Invoke(true);
  }

  public void RestorePurchases(Action<string[]> onRestored) {
   var list = new List<string>();
   foreach (var p in DefaultCatalog) if (IsOwned(p.Id)) list.Add(p.Id);
   onRestored?.Invoke(list.ToArray());
  }
 }

 public sealed class LocalCloudSaveProvider : ICloudSaveProvider {
  readonly Dictionary<int, string> remoteMirror = new Dictionary<int, string>();
  public bool IsConnected => true;
  public string LastSyncStatus { get; private set; } = "Synced Local Mirror";

  public void Upload(int slot, string payloadJson) {
   if (string.IsNullOrEmpty(payloadJson)) return;
   remoteMirror[slot] = payloadJson;
   LastSyncStatus = $"Slot {slot + 1} Synced ({payloadJson.Length} B)";
  }

  public bool TryDownload(int slot, out string payloadJson) => remoteMirror.TryGetValue(slot, out payloadJson);
 }

 public sealed class LocalPlatformAchievements : IPlatformAchievements {
  readonly HashSet<string> unlocked = new HashSet<string>();
  public int SyncedCount => unlocked.Count;
  public void UnlockAchievement(string achievementId) {
   if (!string.IsNullOrEmpty(achievementId)) unlocked.Add(achievementId);
  }
 }

 // Service locator allowing clean drop-in registration of AdMob UMP, Unity IAP, GPGS, and Steamworks adapters.
 public static class PlatformServices {
  static IConsentService consent;
  static IStorePurchaseService store;
  static ICloudSaveProvider cloudSave;
  static IPlatformAchievements achievements;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() {
   consent = null;
   store = null;
   cloudSave = null;
   achievements = null;
  }

  public static IConsentService Consent => consent ??= new LocalConsentService();
  public static IStorePurchaseService Store => store ??= new LocalStoreService();
  public static ICloudSaveProvider CloudSave => cloudSave ??= new LocalCloudSaveProvider();
  public static IPlatformAchievements Achievements => achievements ??= new LocalPlatformAchievements();

  public static void RegisterConsent(IConsentService impl) => consent = impl;
  public static void RegisterStore(IStorePurchaseService impl) => store = impl;
  public static void RegisterCloudSave(ICloudSaveProvider impl) => cloudSave = impl;
  public static void RegisterAchievements(IPlatformAchievements impl) => achievements = impl;
 }
}
