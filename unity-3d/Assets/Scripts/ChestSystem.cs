using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public enum ChestType {
  Normal = 0,
  Golden = 1,
  Epic = 2
 }

 public enum RewardRarity {
  Common = 0,
  Rare = 1,
  Epic = 2,
  Legendary = 3
 }

 public enum ChestRewardType {
  Resources = 0,
  Weapon = 1,
  Skin = 2
 }

 public sealed class ChestReward {
  public ChestRewardType Type;
  public RewardRarity Rarity;
  public int Gold;
  public int Gems;
  public int Shards;
  public int Essence;
  public WeaponId Weapon;
  public SkinId Skin;
  public bool IsDuplicate;
  public string Title;
  public string Subtitle;

  public static ChestReward MakeResources(int gold, int gems, RewardRarity rarity, string title = null) {
   return new ChestReward {
    Type = ChestRewardType.Resources,
    Rarity = rarity,
    Gold = gold,
    Gems = gems,
    Title = title ?? (gems > 0 ? $"{gold} Gold  +  {gems} Gems" : $"{gold} Gold"),
    Subtitle = "Treasure Cache"
   };
  }

  public static ChestReward MakeWeapon(WeaponId weapon, bool isDuplicate, int dupGold, int dupGems, RewardRarity rarity, int dupShards = 0) {
   var def = WeaponCatalog.Get(weapon);
   return new ChestReward {
    Type = ChestRewardType.Weapon,
    Rarity = rarity,
    Weapon = weapon,
    IsDuplicate = isDuplicate,
    Gold = isDuplicate ? dupGold : 0,
    Gems = isDuplicate ? dupGems : 0,
    Shards = isDuplicate ? dupShards : 0,
    Title = def.Name,
    Subtitle = isDuplicate ? $"Duplicate Refund: +{dupGold} Gold" + (dupGems > 0 ? $" +{dupGems} Gems" : "") + (dupShards > 0 ? $" +{dupShards} Shards" : "") : def.Summary
   };
  }

  public static ChestReward MakeSkin(SkinId skin, bool isDuplicate, int dupGold, int dupGems, int dupShards = 0) {
   var def = SkinCatalog.Get((int)skin);
   return new ChestReward {
    Type = ChestRewardType.Skin,
    Rarity = SkinCatalog.IsLegendary(skin) ? RewardRarity.Legendary : RewardRarity.Epic,
    Skin = skin,
    IsDuplicate = isDuplicate,
    Gold = isDuplicate ? dupGold : 0,
    Gems = isDuplicate ? dupGems : 0,
    Shards = isDuplicate ? dupShards : 0,
    Title = def.Name + " (" + def.Title + ")",
    Subtitle = isDuplicate ? $"Duplicate Refund: +{dupGold} Gold + {dupGems} Gems" + (dupShards > 0 ? $" + {dupShards} Shards" : "") : def.StatSummary
   };
  }
 }

 public static class ChestSystem {
  // Costs & Fair Pity thresholds (Phase 2)
  public const int NormalGoldCost = 150;
  public const int GoldenGoldCost = 600;
  public const int GoldenGemCost = 10;
  public const int EpicGemCost = 35;
  public const int GoldenPityLimit = 5;
  public const int EpicPityLimit = 10;
  public const int SovereignPityLimit = 25;
  public const int SovereignCraftCost = 100;
  public const int EpicChestEssence = 5;

  // Curated list of in-level world drops
  public static readonly WeaponId[] WorldDrops = {
   WeaponId.Axe,
   WeaponId.CurvedSword,
   WeaponId.AxeIron,
   WeaponId.SwordShort
  };

  // Curated gameplay unlocks: Guardian Boss Trophies (6), Realm Exploration Caches (12), Dungeon Treasures (6)
  public static readonly WeaponId[] BossTrophyWeapons = {
   WeaponId.SwordClaymore,
   WeaponId.FierySword,
   WeaponId.FrostHalberd,
   WeaponId.Executioner,
   WeaponId.WardenPike,
   WeaponId.AstralStaff
  };
  public static readonly WeaponId[] RealmCacheWeapons = {
   WeaponId.BrassFangs, WeaponId.PureSword1H,
   WeaponId.EmberKnuckles, WeaponId.HalberdA,
   WeaponId.FrostCestus, WeaponId.MoonChakram,
   WeaponId.GaleTalons, WeaponId.RiftDagger,
   WeaponId.AstralGauntlets, WeaponId.HovlMoon,
   WeaponId.TitanCaestus, WeaponId.SageStaff
  };
  public static readonly WeaponId[] DungeonTreasureWeapons = {
   WeaponId.PureScythe, WeaponId.GlacierMaul, WeaponId.OrnateCurvedBlade,
   WeaponId.FantasyGreatsword, WeaponId.VoidReaper, WeaponId.Maul
  };

  public static bool GrantCuratedWeapon(RealmGame g, WeaponId id, string source) {
   if (g == null || g.Save == null || (int)id < 0 || (int)id > WeaponCatalog.MaxId) return false;
   g.Save.NormalizeWeapons();
   g.Save.NormalizeForge();
   var def = WeaponCatalog.Get(id);
   if (!g.Save.weapons.Contains((int)id)) {
    g.Save.weapons.Add((int)id);
    g.Persist();
    g.Tell("TROPHY UNLOCKED: " + def.Name + " (" + source + ")!", 5f);
    g.Sound("weapon_pickup");
    return true;
   }
   g.Save.realmShards += 4;
   g.Save.coins += 80;
   g.Persist();
   return false;
  }

  // Special-hold weapons (11 weapons)
  public static readonly WeaponId[] RareHoldWeapons = {
   WeaponId.PureScythe,
   WeaponId.WardenPike,
   WeaponId.EmberTorch,
   WeaponId.SageStaff,
   WeaponId.FantasyGreatsword,
   WeaponId.FierySword,
   WeaponId.OrnateCurvedBlade,
   WeaponId.AstralStaff,
   WeaponId.GlacierMaul,
   WeaponId.VoidReaper,
   WeaponId.FrostHalberd
  };

  public static readonly WeaponId[] EpicHoldWeapons = { WeaponId.PureScythe, WeaponId.WardenPike, WeaponId.EmberTorch, WeaponId.SageStaff, WeaponId.FantasyGreatsword, WeaponId.FierySword, WeaponId.OrnateCurvedBlade, WeaponId.AstralStaff, WeaponId.GlacierMaul, WeaponId.VoidReaper, WeaponId.FrostHalberd, WeaponId.Duskblade, WeaponId.Soulreaper };

  // The outfit category remains 15% of Epic Chests. Within it, one of 30
  // equally likely tickets grants the premium skin: 15% / 30 = 0.5%.
  // The other 29 tickets split uniformly across the original five: 2.9% each.
  public const int PremiumSkinTickets = 30;
  public const float PremiumSkinChancePercent = 0.5f;
  // Standard unlockable skins; the legendary outfit has its own rarer ticket.
  public static readonly SkinId[] UnlockableSkins = {
   SkinId.ShadowAssassin,
   SkinId.RoyalKnight,
   SkinId.ArmoredJuggernaut,
   SkinId.ValhallaViking,
   SkinId.DesertWarrior
  };

  static List<WeaponId> standardWeaponsCache;

  public static List<WeaponId> GetStandardWeapons() {
   if (standardWeaponsCache != null) return standardWeaponsCache;
   standardWeaponsCache = new List<WeaponId>();
   for (int i = 0; i <= WeaponCatalog.MaxId; i++) {
    var wid = (WeaponId)i;
    if (!WeaponCatalog.HasSpecialHold(wid)) {
     standardWeaponsCache.Add(wid);
    }
   }
   return standardWeaponsCache;
  }

  public static bool CanOpen(ChestType type, Progress save, bool useGemsForGolden = false) {
   if (save == null) return false;
   switch (type) {
    case ChestType.Normal:
     return save.coins >= NormalGoldCost;
    case ChestType.Golden:
     return useGemsForGolden ? save.gems >= GoldenGemCost : save.coins >= GoldenGoldCost;
    case ChestType.Epic:
     return save.gems >= EpicGemCost;
    default:
     return false;
   }
  }

  public static void DeductCost(ChestType type, Progress save, bool useGemsForGolden = false) {
   if (save == null) return;
   switch (type) {
    case ChestType.Normal:
     save.coins = Mathf.Max(0, save.coins - NormalGoldCost);
     break;
    case ChestType.Golden:
     if (useGemsForGolden) save.gems = Mathf.Max(0, save.gems - GoldenGemCost);
     else save.coins = Mathf.Max(0, save.coins - GoldenGoldCost);
     break;
    case ChestType.Epic:
     save.gems = Mathf.Max(0, save.gems - EpicGemCost);
     break;
   }
  }

  static WeaponId PickPreferUnowned(WeaponId[] pool, Progress save, System.Random rng) {
   var unowned = new List<WeaponId>();
   foreach (var w in pool) if (save.weapons == null || !save.weapons.Contains((int)w)) unowned.Add(w);
   return unowned.Count > 0 ? unowned[rng.Next(0, unowned.Count)] : pool[rng.Next(0, pool.Length)];
  }

  public static ChestReward Open(ChestType type, Progress save, System.Random rng = null) {
   if (rng == null) rng = new System.Random();
   if (save == null) save = new Progress();
   save.NormalizeWeapons();
   save.NormalizeSkins();
   save.NormalizeForge();

   int roll = rng.Next(0, 100);

   if (type == ChestType.Normal) {
    // Normal Chest: 65% Resources, 35% Standard Weapon
    if (roll < 65) {
     int gold = rng.Next(50, 151);
     int gems = rng.Next(0, 100) < 25 ? rng.Next(1, 3) : 0;
     save.coins += gold;
     save.gems += gems;
     return ChestReward.MakeResources(gold, gems, RewardRarity.Common);
    } else {
     var std = GetStandardWeapons();
     var wid = std[rng.Next(0, std.Count)];
     bool has = save.weapons != null && save.weapons.Contains((int)wid);
     if (has) {
      int dupGold = 100, dupGems = 1, dupShards = 2;
      save.coins += dupGold;
      save.gems += dupGems;
      save.realmShards += dupShards;
      return ChestReward.MakeWeapon(wid, true, dupGold, dupGems, RewardRarity.Common, dupShards);
     } else {
      save.weapons.Add((int)wid);
      return ChestReward.MakeWeapon(wid, false, 0, 0, RewardRarity.Common);
     }
    }
   } else if (type == ChestType.Golden) {
    save.goldenPity++;
    bool pityRare = save.goldenPity >= GoldenPityLimit;
    // Golden Chest: 30% Resources, 50% Standard Weapon, 20% Rare Special-Hold Weapon (guaranteed every 5 pulls)
    if (!pityRare && roll < 30) {
     int gold = rng.Next(200, 451);
     int gems = rng.Next(3, 7);
     save.coins += gold;
     save.gems += gems;
     return ChestReward.MakeResources(gold, gems, RewardRarity.Rare, $"{gold} Gold  +  {gems} Gems");
    } else if (!pityRare && roll < 80) {
     var std = GetStandardWeapons();
     var wid = std[rng.Next(0, std.Count)];
     bool has = save.weapons != null && save.weapons.Contains((int)wid);
     if (has) {
      int dupGold = 150, dupGems = 2, dupShards = 2;
      save.coins += dupGold;
      save.gems += dupGems;
      save.realmShards += dupShards;
      return ChestReward.MakeWeapon(wid, true, dupGold, dupGems, RewardRarity.Common, dupShards);
     } else {
      save.weapons.Add((int)wid);
      return ChestReward.MakeWeapon(wid, false, 0, 0, RewardRarity.Common);
     }
    } else {
     save.goldenPity = 0;
     var wid = pityRare ? PickPreferUnowned(RareHoldWeapons, save, rng) : RareHoldWeapons[rng.Next(0, RareHoldWeapons.Length)];
     RewardRarity rar = RewardRarity.Rare;
     bool has = save.weapons != null && save.weapons.Contains((int)wid);
     if (has) {
      int dupGold = 350, dupGems = 4, dupShards = 4;
      save.coins += dupGold;
      save.gems += dupGems;
      save.realmShards += dupShards;
      return ChestReward.MakeWeapon(wid, true, dupGold, dupGems, rar, dupShards);
     } else {
      save.weapons.Add((int)wid);
      return ChestReward.MakeWeapon(wid, false, 0, 0, rar);
     }
    }
   } else {
    save.sovereignEssence += EpicChestEssence;
    save.epicPity++;
    save.sovereignPity++;
    bool hardSovereign = save.sovereignPity >= SovereignPityLimit && (save.skins == null || !save.skins.Contains((int)SkinId.AetherSovereign));
    bool epicPityHit = save.epicPity >= EpicPityLimit;
    if (hardSovereign) {
     save.sovereignPity = 0;
     save.epicPity = 0;
     save.skins.Add((int)SkinId.AetherSovereign);
     var reward = ChestReward.MakeSkin(SkinId.AetherSovereign, false, 0, 0);
     reward.Essence = EpicChestEssence;
     return reward;
    }
    // Epic Chest: 15% Resources, 35% Standard Weapon, 35% Rare/Epic Special-Hold Weapon, 15% Epic Character Skin
    if (!epicPityHit && roll < 15) {
     int gold = rng.Next(500, 1001);
     int gems = rng.Next(8, 16);
     save.coins += gold;
     save.gems += gems;
     var r = ChestReward.MakeResources(gold, gems, RewardRarity.Epic, $"{gold} Gold  +  {gems} Gems");
     r.Essence = EpicChestEssence;
     return r;
    } else if (!epicPityHit && roll < 50) {
     var std = GetStandardWeapons();
     var wid = std[rng.Next(0, std.Count)];
     bool has = save.weapons != null && save.weapons.Contains((int)wid);
     if (has) {
      int dupGold = 200, dupGems = 3, dupShards = 3;
      save.coins += dupGold;
      save.gems += dupGems;
      save.realmShards += dupShards;
      var r = ChestReward.MakeWeapon(wid, true, dupGold, dupGems, RewardRarity.Common, dupShards);
      r.Essence = EpicChestEssence;
      return r;
     } else {
      save.weapons.Add((int)wid);
      var r = ChestReward.MakeWeapon(wid, false, 0, 0, RewardRarity.Common);
      r.Essence = EpicChestEssence;
      return r;
     }
    } else if (roll < 85) {
     save.epicPity = 0;
     var wid = epicPityHit ? PickPreferUnowned(EpicHoldWeapons, save, rng) : EpicHoldWeapons[rng.Next(0, EpicHoldWeapons.Length)];
     RewardRarity rar = WeaponCatalog.IsEpic(wid) ? RewardRarity.Epic : RewardRarity.Rare;
     bool has = save.weapons != null && save.weapons.Contains((int)wid);
     if (has) {
      int dupGold = 450, dupGems = 5, dupShards = 6;
      save.coins += dupGold;
      save.gems += dupGems;
      save.realmShards += dupShards;
      var r = ChestReward.MakeWeapon(wid, true, dupGold, dupGems, rar, dupShards);
      r.Essence = EpicChestEssence;
      return r;
     } else {
      save.weapons.Add((int)wid);
      var r = ChestReward.MakeWeapon(wid, false, 0, 0, rar);
      r.Essence = EpicChestEssence;
      return r;
     }
    } else {
     save.epicPity = 0;
     var sid = rng.Next(0, PremiumSkinTickets) == 0
      ? SkinId.AetherSovereign
      : UnlockableSkins[rng.Next(0, UnlockableSkins.Length)];
     if (sid == SkinId.AetherSovereign) save.sovereignPity = 0;
     bool has = save.skins != null && save.skins.Contains((int)sid);
     if (has) {
      int dupGold = 600, dupGems = 8, dupShards = 6;
      save.coins += dupGold;
      save.gems += dupGems;
      save.realmShards += dupShards;
      var r = ChestReward.MakeSkin(sid, true, dupGold, dupGems, dupShards);
      r.Essence = EpicChestEssence;
      return r;
     } else {
      save.skins.Add((int)sid);
      var r = ChestReward.MakeSkin(sid, false, 0, 0);
      r.Essence = EpicChestEssence;
      return r;
     }
    }
   }
  }
 }
}
