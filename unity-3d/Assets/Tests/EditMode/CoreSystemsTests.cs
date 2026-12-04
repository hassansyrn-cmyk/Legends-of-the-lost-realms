using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace LostRealms.Tests {
 public sealed class CoreSystemsTests {
  string tempRoot;

  [SetUp]
  public void SetUp() {
   tempRoot = Path.Combine(Path.GetTempPath(), "LostRealmsEditTests_" + Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(tempRoot);
   AtomicSaveStore.CustomRootDirectory = tempRoot;
  }

  [TearDown]
  public void TearDown() {
   AtomicSaveStore.CustomRootDirectory = null;
   RealmEventBus.Clear();
   IslandSpatialMap.Clear();
   PlayerPrefs.DeleteKey("LostRealms3D.IAP." + LocalStoreService.SupporterSku);
   PlayerPrefs.Save();
   PlatformServices.RegisterStore(null);
   if (!string.IsNullOrEmpty(tempRoot) && Directory.Exists(tempRoot)) {
    try { Directory.Delete(tempRoot, true); } catch { }
   }
  }

  [Test]
  public void AtomicSaveStore_WritesVerifiesAndRecoversBackupOnTamper() {
   string v1 = "{\"unlocked\":3,\"coins\":120}";
   string v2 = "{\"unlocked\":7,\"coins\":540}";

   Assert.IsTrue(AtomicSaveStore.Save(0, v1));
   Assert.IsTrue(AtomicSaveStore.Save(0, v2));

   Assert.IsTrue(AtomicSaveStore.TryLoad(0, out string loaded, out bool recovered));
   Assert.IsFalse(recovered);
   Assert.AreEqual(v2, loaded);

   // Corrupt primary save file and verify SHA-256 tamper guard falls back to backup v1
   File.WriteAllText(AtomicSaveStore.PrimaryPath(0), "{\"version\":1,\"slot\":0,\"sha256\":\"deadbeef\",\"payload\":\"{}\"}");
   Assert.IsTrue(AtomicSaveStore.TryLoad(0, out string recoveredPayload, out bool usedBackup));
   Assert.IsTrue(usedBackup);
   Assert.AreEqual(v1, recoveredPayload);

   var summary = AtomicSaveStore.GetSlotSummary(0);
   Assert.IsTrue(summary.Exists && !summary.Corrupted);
  }

  [Test]
  public void AtomicSaveStore_IsolatesThreeSaveSlots() {
   AtomicSaveStore.Save(0, "{\"slot\":0}");
   AtomicSaveStore.Save(1, "{\"slot\":1}");
   AtomicSaveStore.Save(2, "{\"slot\":2}");

   Assert.IsTrue(AtomicSaveStore.TryLoad(0, out string s0, out _));
   Assert.IsTrue(AtomicSaveStore.TryLoad(1, out string s1, out _));
   Assert.IsTrue(AtomicSaveStore.TryLoad(2, out string s2, out _));
   Assert.AreEqual("{\"slot\":0}", s0);
   Assert.AreEqual("{\"slot\":1}", s1);
   Assert.AreEqual("{\"slot\":2}", s2);

   AtomicSaveStore.DeleteSlot(1);
   Assert.IsFalse(AtomicSaveStore.GetSlotSummary(1).Exists);
   Assert.IsTrue(AtomicSaveStore.GetSlotSummary(2).Exists);
  }

  [Test]
  public void RealmEventBus_DeliversAndUnsubscribesCleanly() {
   int calls = 0, lastCh = 0;
   void Handler(ChapterLoadedEvent e) { calls++; lastCh = e.Chapter; }

   RealmEventBus.Subscribe<ChapterLoadedEvent>(Handler);
   RealmEventBus.Publish(new ChapterLoadedEvent(14, 3, 0.42f));
   Assert.AreEqual(1, calls);
   Assert.AreEqual(14, lastCh);

   RealmEventBus.Unsubscribe<ChapterLoadedEvent>(Handler);
   RealmEventBus.Publish(new ChapterLoadedEvent(15, 3, 0.30f));
   Assert.AreEqual(1, calls);
  }

  [Test]
  public void IslandSpatialMap_CachesDeckCellsAndResetsCleanly() {
   var go = new GameObject("TestIsland");
   try {
    int samplerCalls = 0;
    (bool, float) Sampler(float lx, float lz) { samplerCalls++; return (true, 1.25f); }

    Assert.IsTrue(IslandSpatialMap.TryGetDeckY(go.transform, 1.02f, -2.04f, Sampler, out float y1));
    Assert.IsTrue(IslandSpatialMap.TryGetDeckY(go.transform, 1.05f, -2.01f, Sampler, out float y2));
    Assert.AreEqual(1, samplerCalls);
    Assert.AreEqual(1, IslandSpatialMap.CacheHits);
    Assert.AreEqual(1.25f, y1, 0.001f);
    Assert.AreEqual(1.25f, y2, 0.001f);

    IslandSpatialMap.Clear();
    Assert.AreEqual(0, IslandSpatialMap.SampleCount);
   } finally {
    UnityEngine.Object.DestroyImmediate(go);
   }
  }

  [Test]
  public void AssetDeliveryManifest_MapsChaptersToExpectedRealmPacks() {
   Assert.AreEqual("base_core", AssetDeliveryManifest.PackForChapter(1));
   Assert.AreEqual("base_core", AssetDeliveryManifest.PackForChapter(4));
   Assert.AreEqual("pack_realm_2_dunes", AssetDeliveryManifest.PackForChapter(5));
   Assert.AreEqual("pack_realm_5_storm", AssetDeliveryManifest.PackForChapter(18));
   Assert.AreEqual("pack_realm_6_astral", AssetDeliveryManifest.PackForChapter(25));
  }

  [Test]
  public void PlatformServices_HandlesConsentStoreCloudAndAchievements() {
   var prevConsent = PlatformServices.Consent.State;
   PlatformServices.Consent.SetConsent(ConsentState.NonPersonalized);
   Assert.IsTrue(PlatformServices.Consent.HasDecision);
   Assert.AreEqual(ConsentState.NonPersonalized, PlatformServices.Consent.State);
   PlatformServices.Consent.SetConsent(prevConsent);

   bool bought = false;
   PlatformServices.Store.Purchase(LocalStoreService.SupporterSku, ok => bought = ok);
   Assert.IsTrue(bought);
   Assert.IsTrue(PlatformServices.Store.IsOwned(LocalStoreService.SupporterSku));

   PlatformServices.CloudSave.Upload(0, "{\"cloud\":true}");
   Assert.IsTrue(PlatformServices.CloudSave.TryDownload(0, out string dl) && dl.Contains("cloud"));

   int before = PlatformServices.Achievements.SyncedCount;
   PlatformServices.Achievements.UnlockAchievement("test_phase7_ach_" + Guid.NewGuid().ToString("N"));
   Assert.AreEqual(before + 1, PlatformServices.Achievements.SyncedCount);
  }
 }
}
