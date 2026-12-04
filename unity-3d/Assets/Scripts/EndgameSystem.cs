using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public enum DifficultyTier { Story = 0, Adventurer = 1, Sovereign = 2, Ascended = 3 }

 [Flags]
 public enum PantheonVow { None = 0, NoRevives = 1, FastBosses = 2, GlassCannon = 4, ElementalChaos = 8 }

 public enum SpeedrunMedal { None = 0, Bronze = 1, Silver = 2, Gold = 3, Astral = 4 }

 public enum RiftMode { Endless = 0, Daily = 1, Weekly = 2 }

 public enum RiftTrailId { None = 0, AstralComet = 1, SolarFlare = 2, VoidPrism = 3, SovereignGold = 4 }

 public partial class Progress {
  public int difficultyTier = 1;
  public bool difficultyInit = true;
  public bool[] noHitChapters = new bool[Campaign.Chapters];
  public bool[] fullCollectChapters = new bool[Campaign.Chapters];
  public bool[] ascendedRelics = new bool[BuildProgression.RelicCount];
  public int riftBestFloor, riftDailyBestFloor, riftWeeklyBestFloor, riftDailyDayStamp, riftWeeklyWeekStamp;
  public int equippedRiftTrail;
  public List<int> unlockedRiftTrails = new List<int>();
  public int pantheonBestScore, pantheonClears, activeVows;
  public bool[] pantheonBossesCleared = new bool[6];

  public void NormalizeEndgame() {
   if (!difficultyInit && difficultyTier == 0) difficultyTier = 1;
   difficultyInit = true;
   if (noHitChapters == null || noHitChapters.Length != Campaign.Chapters) {
    var old = noHitChapters;
    noHitChapters = new bool[Campaign.Chapters];
    if (old != null) Array.Copy(old, noHitChapters, Math.Min(old.Length, Campaign.Chapters));
   }
   if (fullCollectChapters == null || fullCollectChapters.Length != Campaign.Chapters) {
    var old = fullCollectChapters;
    fullCollectChapters = new bool[Campaign.Chapters];
    if (old != null) Array.Copy(old, fullCollectChapters, Math.Min(old.Length, Campaign.Chapters));
   }
   if (ascendedRelics == null || ascendedRelics.Length != BuildProgression.RelicCount) {
    var old = ascendedRelics;
    ascendedRelics = new bool[BuildProgression.RelicCount];
    if (old != null) Array.Copy(old, ascendedRelics, Math.Min(old.Length, BuildProgression.RelicCount));
   }
   if (pantheonBossesCleared == null || pantheonBossesCleared.Length != 6) {
    var old = pantheonBossesCleared;
    pantheonBossesCleared = new bool[6];
    if (old != null) Array.Copy(old, pantheonBossesCleared, Math.Min(old.Length, 6));
   }
   if (unlockedRiftTrails == null) unlockedRiftTrails = new List<int>();
   for (int i = unlockedRiftTrails.Count - 1; i >= 0; i--) {
    int id = unlockedRiftTrails[i];
    if (id < 1 || id > 4 || unlockedRiftTrails.IndexOf(id) != i) unlockedRiftTrails.RemoveAt(i);
   }
   if (equippedRiftTrail < 0 || equippedRiftTrail > 4 || (equippedRiftTrail > 0 && !unlockedRiftTrails.Contains(equippedRiftTrail)))
    equippedRiftTrail = 0;

   riftBestFloor = Mathf.Max(0, riftBestFloor);
   riftDailyBestFloor = Mathf.Max(0, riftDailyBestFloor);
   riftWeeklyBestFloor = Mathf.Max(0, riftWeeklyBestFloor);
   pantheonBestScore = Mathf.Max(0, pantheonBestScore);
   pantheonClears = Mathf.Max(0, pantheonClears);
   activeVows = Mathf.Clamp(activeVows, 0, 15);
   difficultyTier = Mathf.Clamp(difficultyTier, 0, EndgameSystem.IsAscendedUnlocked(this) ? 3 : 2);
  }
 }

 public static class EndgameSystem {
  public static bool AllowDifficultyInTests;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { AllowDifficultyInTests = false; }

  public static bool IsAscendedUnlocked(Progress p) =>
   p != null && (p.campaignCompleted || (p.stars != null && p.stars.Length >= 25 && p.stars[24] > 0));

  public static DifficultyTier EffectiveDifficulty(Progress p) {
   if (p == null) return DifficultyTier.Adventurer;
   if (RealmGame.Testing && !AllowDifficultyInTests) return DifficultyTier.Adventurer;
   int tier = Mathf.Clamp(p.difficultyTier, 0, IsAscendedUnlocked(p) ? 3 : 2);
   return (DifficultyTier)tier;
  }

  public static PantheonVow ActiveRunVows =>
   PantheonBossRush.ActiveInstance && PantheonBossRush.ActiveInstance.Active
    ? PantheonBossRush.CurrentVows
    : PantheonVow.None;

  public static float PlayerDamageTakenMult(Progress p) {
   float mult = EffectiveDifficulty(p) switch {
    DifficultyTier.Story => 0.65f,
    DifficultyTier.Sovereign => 1.35f,
    DifficultyTier.Ascended => 1.65f,
    _ => 1f
   };
   if ((ActiveRunVows & PantheonVow.GlassCannon) != 0) mult *= 2.0f;
   return mult;
  }

  public static float PlayerDamageDealtMult(Progress p) {
   float mult = 1f;
   if ((ActiveRunVows & PantheonVow.GlassCannon) != 0) mult *= 1.5f;
   return mult;
  }

  public static float ParryWindowDelta(Progress p) => EffectiveDifficulty(p) switch {
   DifficultyTier.Story => 0.12f,
   DifficultyTier.Sovereign => -0.02f,
   DifficultyTier.Ascended => -0.03f,
   _ => 0f
  };

  public static float EnemyHealthMult(Progress p) => EffectiveDifficulty(p) switch {
   DifficultyTier.Story => 0.80f,
   DifficultyTier.Sovereign => 1.25f,
   DifficultyTier.Ascended => 1.55f,
   _ => 1f
  };

  public static float EnemySpeedMult(Progress p, bool boss) {
   float mult = EffectiveDifficulty(p) switch {
    DifficultyTier.Story => 0.90f,
    DifficultyTier.Sovereign => 1.12f,
    DifficultyTier.Ascended => 1.18f,
    _ => 1f
   };
   if (boss && (ActiveRunVows & PantheonVow.FastBosses) != 0) mult *= 1.50f;
   return mult;
  }

  public static float EnemyTelegraphMult(Progress p, bool boss) {
   float mult = EffectiveDifficulty(p) switch {
    DifficultyTier.Story => 1.20f,
    DifficultyTier.Sovereign => 0.82f,
    DifficultyTier.Ascended => 0.76f,
    _ => 1f
   };
   if (boss && (ActiveRunVows & PantheonVow.FastBosses) != 0) mult *= 0.67f;
   return mult;
  }

  public static int MaxMeleeTokens(Progress p) => EffectiveDifficulty(p) switch {
   DifficultyTier.Story => 1,
   DifficultyTier.Sovereign => 3,
   DifficultyTier.Ascended => 3,
   _ => 2
  };

  public static float DualAffixChance(Progress p, int level) {
   var tier = EffectiveDifficulty(p);
   if (tier == DifficultyTier.Ascended && level >= 2) return 0.70f;
   if (tier == DifficultyTier.Sovereign && level >= 3) return 0.50f;
   return level >= 12 ? 0.35f : 0f;
  }

  public static bool RevivesAllowed(Progress p) => (ActiveRunVows & PantheonVow.NoRevives) == 0;

  public static float VowRewardMultiplier(PantheonVow vows) {
   float mult = 1f;
   if ((vows & PantheonVow.NoRevives) != 0) mult *= 1.35f;
   if ((vows & PantheonVow.FastBosses) != 0) mult *= 1.45f;
   if ((vows & PantheonVow.GlassCannon) != 0) mult *= 1.50f;
   if ((vows & PantheonVow.ElementalChaos) != 0) mult *= 1.30f;
   return mult;
  }

  public static float ParTimeSeconds(int chapter) {
   int ch = Mathf.Clamp(chapter, 1, Campaign.Chapters);
   int realm = Campaign.RealmFor(ch);
   bool boss = ch == 4 || ch == 7 || ch == 10 || ch == 15 || ch == 20 || ch == 25;
   return boss ? 85f + realm * 16f : 100f + realm * 14f + (ch >= 16 ? 20f : 0f);
  }

  public static SpeedrunMedal MedalFor(int chapter, float bestSeconds) {
   if (bestSeconds <= 0f) return SpeedrunMedal.None;
   float par = ParTimeSeconds(chapter);
   if (bestSeconds <= par) return SpeedrunMedal.Astral;
   if (bestSeconds <= par * 1.25f) return SpeedrunMedal.Gold;
   if (bestSeconds <= par * 1.60f) return SpeedrunMedal.Silver;
   return SpeedrunMedal.Bronze;
  }

  public static string MedalName(SpeedrunMedal m) => m switch {
   SpeedrunMedal.Astral => "ASTRAL",
   SpeedrunMedal.Gold => "GOLD",
   SpeedrunMedal.Silver => "SILVER",
   SpeedrunMedal.Bronze => "BRONZE",
   _ => "—"
  };

  public static Color MedalColor(SpeedrunMedal m) => m switch {
   SpeedrunMedal.Astral => new Color(0.55f, 0.90f, 1.00f),
   SpeedrunMedal.Gold => new Color(1.00f, 0.84f, 0.30f),
   SpeedrunMedal.Silver => new Color(0.78f, 0.84f, 0.92f),
   SpeedrunMedal.Bronze => new Color(0.82f, 0.54f, 0.32f),
   _ => Color.gray
  };

  public static string DifficultyName(DifficultyTier t) => t switch {
   DifficultyTier.Story => "STORY",
   DifficultyTier.Sovereign => "SOVEREIGN",
   DifficultyTier.Ascended => "ASCENDED (NG+)",
   _ => "ADVENTURER"
  };

  public static string DifficultySummary(DifficultyTier t) => t switch {
   DifficultyTier.Story => "0.65× DMG taken • +0.12s parry window • 0.80× foe HP",
   DifficultyTier.Sovereign => "1.35× DMG taken • faster telegraphs • 3 squad tokens • +3 Shards",
   DifficultyTier.Ascended => "NG+ remix in early realms • 1.55× foe HP • +6 Shards & 5 Essence",
   _ => "Standard balanced action-RPG challenge"
  };

  public static string TrailName(int id) => ((RiftTrailId)Mathf.Clamp(id, 0, 4)) switch {
   RiftTrailId.AstralComet => "Astral Comet Trail",
   RiftTrailId.SolarFlare => "Solar Flare Trail",
   RiftTrailId.VoidPrism => "Void Prism Trail",
   RiftTrailId.SovereignGold => "Sovereign Gold Trail",
   _ => "Default Weapon Trail"
  };

  public static Color TrailColor(int id) => ((RiftTrailId)Mathf.Clamp(id, 0, 4)) switch {
   RiftTrailId.AstralComet => new Color(0.45f, 0.82f, 1.00f),
   RiftTrailId.SolarFlare => new Color(1.00f, 0.62f, 0.18f),
   RiftTrailId.VoidPrism => new Color(0.84f, 0.34f, 1.00f),
   RiftTrailId.SovereignGold => new Color(1.00f, 0.90f, 0.42f),
   _ => new Color(0.85f, 0.92f, 1.00f)
  };

  public static bool UnlockTrail(Progress p, RiftTrailId id) {
   int raw = (int)id;
   if (p == null || raw < 1 || raw > 4) return false;
   p.NormalizeEndgame();
   if (p.unlockedRiftTrails.Contains(raw)) return false;
   p.unlockedRiftTrails.Add(raw);
   if (p.equippedRiftTrail == 0) p.equippedRiftTrail = raw;
   return true;
  }
 }
}
