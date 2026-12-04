using System;
using UnityEngine;

namespace LostRealms {
 public partial class Progress {
  public int realmShards, sovereignEssence, goldenPity, epicPity, sovereignPity;
  public int visualSkin = -1;
  public int[] weaponLevels = new int[64];
  public int[] weaponRunes;

  public void NormalizeForge() {
   int minLen = Math.Max(64, WeaponCatalog.MaxId + 1);
   if (weaponLevels == null || weaponLevels.Length < minLen) {
    var old = weaponLevels;
    weaponLevels = new int[minLen];
    if (old != null) Array.Copy(old, weaponLevels, Math.Min(old.Length, minLen));
   }
   if (weaponRunes == null || weaponRunes.Length < minLen) {
    var old = weaponRunes;
    int oldLen = old != null ? old.Length : 0;
    weaponRunes = new int[minLen];
    if (old != null) Array.Copy(old, weaponRunes, Math.Min(oldLen, minLen));
    for (int i = oldLen; i < minLen; i++) weaponRunes[i] = -1;
   }
   for (int i = 0; i < weaponLevels.Length; i++) weaponLevels[i] = Mathf.Clamp(weaponLevels[i], 0, BlacksmithSystem.EffectiveMaxTemper(this));
   for (int i = 0; i < weaponRunes.Length; i++) weaponRunes[i] = Mathf.Clamp(weaponRunes[i], -1, BlacksmithSystem.RuneCount - 1);
   realmShards = Mathf.Max(0, realmShards);
   sovereignEssence = Mathf.Max(0, sovereignEssence);
   goldenPity = Mathf.Clamp(goldenPity, 0, ChestSystem.GoldenPityLimit);
   epicPity = Mathf.Clamp(epicPity, 0, ChestSystem.EpicPityLimit);
   sovereignPity = Mathf.Clamp(sovereignPity, 0, ChestSystem.SovereignPityLimit);
   if (visualSkin >= 0 && (skins == null || !skins.Contains(visualSkin) || visualSkin >= SkinCatalog.Count)) visualSkin = -1;
  }

  public int VisualSkinIndex => (visualSkin >= 0 && skins != null && skins.Contains(visualSkin)) ? visualSkin : equippedSkin;
 }

 // Blacksmith tempering (+0..+5 standard, +6..+10 Master Ascended) and elemental rune socketing.
 // Temper scaling and runes apply across melee, poise, and reach without replacing
 // base WeaponCatalog stats, so every weapon silhouette remains endgame-viable.
 public static class BlacksmithSystem {
  public const int MaxTemper = 5;
  public const int AscendedMaxTemper = 10;
  public const int RuneCount = 5;
  public static int EffectiveMaxTemper(Progress p) => EndgameSystem.IsAscendedUnlocked(p) ? AscendedMaxTemper : MaxTemper;
  public static readonly int[] TemperGoldCosts = { 60, 120, 200, 320, 480, 700, 980, 1320, 1750, 2300 };
  public static readonly int[] TemperShardCosts = { 2, 4, 7, 11, 16, 24, 34, 46, 62, 80 };
  public const int RuneGoldCost = 100, RuneShardCost = 4;
  public static readonly string[] RuneNames = { "Ember Rune", "Frost Rune", "Gale Rune", "Aether Rune", "Poise Rune" };
  public static readonly string[] RuneEffects = {
   "Infuses weapon with Ember affinity (+15% vs Ember-weak)",
   "Infuses weapon with Frost affinity (+15% vs Frost-weak)",
   "Infuses weapon with Gale affinity (+15% vs Gale-weak)",
   "+6 Aether restored on every kill",
   "+22% Poise damage on weapon strikes"
  };

  public static int GetLevel(Progress p, WeaponId id) {
   int i = (int)id;
   if (p == null || i < 0 || p.weaponLevels == null || i >= p.weaponLevels.Length) return 0;
   return Mathf.Clamp(p.weaponLevels[i], 0, EffectiveMaxTemper(p));
  }

  public static int GetRune(Progress p, WeaponId id) {
   int i = (int)id;
   if (p == null || i < 0 || p.weaponRunes == null || i >= p.weaponRunes.Length) return -1;
   return Mathf.Clamp(p.weaponRunes[i], -1, RuneCount - 1);
  }

  public static float DamageMult(Progress p, WeaponId id) => 1f + GetLevel(p, id) * 0.08f;
  public static float PoiseMult(Progress p, WeaponId id) => (1f + GetLevel(p, id) * 0.06f) * (GetRune(p, id) == 4 ? 1.22f : 1f);
  public static float ReachMult(Progress p, WeaponId id) => 1f + GetLevel(p, id) * 0.025f;

  public static int NextGoldCost(Progress p, WeaponId id) {
   int lv = GetLevel(p, id);
   return lv >= EffectiveMaxTemper(p) || lv >= TemperGoldCosts.Length ? 0 : TemperGoldCosts[lv];
  }

  public static int NextShardCost(Progress p, WeaponId id) {
   int lv = GetLevel(p, id);
   return lv >= EffectiveMaxTemper(p) || lv >= TemperShardCosts.Length ? 0 : TemperShardCosts[lv];
  }

  public static bool CanTemper(Progress p, WeaponId id) {
   if (p == null || (int)id < 0 || p.weapons == null || !p.weapons.Contains((int)id)) return false;
   int lv = GetLevel(p, id);
   int maxLv = EffectiveMaxTemper(p);
   if (lv >= maxLv || lv >= TemperGoldCosts.Length) return false;
   return p.coins >= TemperGoldCosts[lv] && p.realmShards >= TemperShardCosts[lv];
  }

  public static bool Temper(Progress p, WeaponId id) {
   if (!CanTemper(p, id)) return false;
   p.NormalizeForge();
   int i = (int)id;
   int lv = p.weaponLevels[i];
   p.coins -= TemperGoldCosts[lv];
   p.realmShards -= TemperShardCosts[lv];
   p.weaponLevels[i] = lv + 1;
   return true;
  }

  public static bool CanSocketRune(Progress p, WeaponId id, int rune) {
   if (p == null || (int)id < 0 || p.weapons == null || !p.weapons.Contains((int)id)) return false;
   if (rune < -1 || rune >= RuneCount) return false;
   p.NormalizeForge();
   if (p.weaponRunes[(int)id] == rune) return false;
   if (rune < 0) return true;
   return p.coins >= RuneGoldCost && p.realmShards >= RuneShardCost;
  }

  public static bool SocketRune(Progress p, WeaponId id, int rune) {
   if (!CanSocketRune(p, id, rune)) return false;
   p.NormalizeForge();
   if (rune >= 0) {
    p.coins -= RuneGoldCost;
    p.realmShards -= RuneShardCost;
   }
   p.weaponRunes[(int)id] = rune;
   return true;
  }
 }
}
