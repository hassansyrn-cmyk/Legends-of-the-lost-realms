using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public partial class Progress {
  [Serializable]
  public struct LoadoutPreset {
   public bool saved;
   public string name;
   public int weapon, skin, visualSkin, relicA, relicB, relicC, relicD;
  }

  public int[] masteryChoices = new int[4];
  public int[] masteryXp = new int[4];
  public int[] masteryTier2 = new int[4];
  public int[] masteryTier3 = new int[4];
  public List<int> relics = new List<int>();
  public int relicA = -1, relicB = -1, relicC = -1, relicD = -1, wayfinderQuest, cryptRoom;
  public bool cryptCleared, campaignCompleted;
  public int[] dungeonRooms = new int[6];
  public bool[] dungeonsCleared = new bool[6];
  public int[] dungeonReplayCount = new int[6];
  public List<int> chronicles = new List<int>();
  public LoadoutPreset[] loadouts = new LoadoutPreset[3];

  public void NormalizeBuild() {
   if (masteryChoices == null || masteryChoices.Length != 4) { var old = masteryChoices; masteryChoices = new int[4]; if (old != null) Array.Copy(old, masteryChoices, Math.Min(4, old.Length)); }
   if (masteryXp == null || masteryXp.Length != 4) { var old = masteryXp; masteryXp = new int[4]; if (old != null) Array.Copy(old, masteryXp, Math.Min(4, old.Length)); }
   if (masteryTier2 == null || masteryTier2.Length != 4) { var old = masteryTier2; masteryTier2 = new int[4]; if (old != null) Array.Copy(old, masteryTier2, Math.Min(4, old.Length)); }
   if (masteryTier3 == null || masteryTier3.Length != 4) { var old = masteryTier3; masteryTier3 = new int[4]; if (old != null) Array.Copy(old, masteryTier3, Math.Min(4, old.Length)); }
   for (int i = 0; i < 4; i++) {
    masteryChoices[i] = Mathf.Clamp(masteryChoices[i], 0, 2);
    masteryXp[i] = Mathf.Max(0, masteryXp[i]);
    masteryTier2[i] = Mathf.Clamp(masteryTier2[i], 0, 2);
    masteryTier3[i] = Mathf.Clamp(masteryTier3[i], 0, 2);
   }
   if (relics == null) relics = new List<int>();
   for (int i = relics.Count - 1; i >= 0; i--)
    if (relics[i] < 0 || relics[i] >= BuildProgression.RelicCount || relics.IndexOf(relics[i]) != i) relics.RemoveAt(i);
   if (stars != null && stars.Length > 0 && stars[0] > 0 && !relics.Contains(0)) relics.Add(0);
   if (!relics.Contains(relicA)) relicA = -1;
   if (!relics.Contains(relicB) || relicB == relicA) relicB = -1;
   int maxSlots = BuildProgression.UnlockedRelicSlots(this);
   if (maxSlots < 3 || !relics.Contains(relicC) || relicC == relicA || relicC == relicB) relicC = -1;
   if (maxSlots < 4 || !relics.Contains(relicD) || relicD == relicA || relicD == relicB || relicD == relicC) relicD = -1;
   if (loadouts == null || loadouts.Length != 3) {
    var old = loadouts; loadouts = new LoadoutPreset[3];
    if (old != null) Array.Copy(old, loadouts, Math.Min(3, old.Length));
   }
   if (dungeonRooms == null || dungeonRooms.Length != 6) { var old = dungeonRooms; dungeonRooms = new int[6]; if (old != null) Array.Copy(old, dungeonRooms, Math.Min(6, old.Length)); }
   if (dungeonsCleared == null || dungeonsCleared.Length != 6) { var old = dungeonsCleared; dungeonsCleared = new bool[6]; if (old != null) Array.Copy(old, dungeonsCleared, Math.Min(6, old.Length)); }
   if (dungeonReplayCount == null || dungeonReplayCount.Length != 6) { var old = dungeonReplayCount; dungeonReplayCount = new int[6]; if (old != null) Array.Copy(old, dungeonReplayCount, Math.Min(6, old.Length)); }
   if (cryptCleared) dungeonsCleared[0] = true;
   if (dungeonsCleared[0]) { cryptCleared = true; cryptRoom = 5; dungeonRooms[0] = 5; }
   else if (cryptRoom > dungeonRooms[0]) dungeonRooms[0] = cryptRoom;
   for (int i = 0; i < 6; i++) {
    dungeonRooms[i] = dungeonsCleared[i] ? 5 : Mathf.Clamp(dungeonRooms[i], 0, 5);
    dungeonReplayCount[i] = Mathf.Max(0, dungeonReplayCount[i]);
   }
   cryptRoom = dungeonRooms[0];
   if (chronicles == null) chronicles = new List<int>();
   for (int i = chronicles.Count - 1; i >= 0; i--)
    if (chronicles[i] < 0 || chronicles[i] >= ChronicleArchive.Count || chronicles.IndexOf(chronicles[i]) != i) chronicles.RemoveAt(i);
   if (stars != null && stars.Length >= 25 && stars[24] > 0) campaignCompleted = true;
   wayfinderQuest = Mathf.Clamp(wayfinderQuest, 0, 5);
  }
 }

 public static class BuildProgression {
  public const int RelicCount = 20;
  public const int Tier2Xp = 120, Tier3Xp = 280, CapstoneXp = 420;

  public static readonly string[] Paths = { "BLADE", "HEAVY", "POLEARM", "UNARMED" };
  public static readonly string[,] Perks = {
   { "Duelist", "Flow" },
   { "Rupture", "Resolve" },
   { "Precision", "Conduit" },
   { "Pressure", "Meditation" }
  };
  public static readonly string[,] Descriptions = {
   { "Ripostes deal +25% damage.", "Combo finisher swings restore 8 Energy." },
   { "Charged melee hits stagger non-guardians for 0.45s.", "Perfect defense restores 1 HP; 8s cooldown." },
   { "Outer-reach melee hits deal +20% damage.", "Spells cost 3 less Energy while using a polearm." },
   { "Combo finisher strikes deal +25% damage.", "Perfect defense restores 12 extra Energy." }
  };

  public static readonly string[,] Tier2Perks = {
   { "Keen Edge", "Quickstep" },
   { "Crushing Weight", "Steadfast" },
   { "Long Reach", "Lance Flow" },
   { "Swift Combo", "Spirit Pulse" }
  };
  public static readonly string[,] Tier2Desc = {
   { "+12% Blade weapon damage.", "+0.08s Parry window." },
   { "+20% Heavy Poise damage.", "-15% Damage Taken while hyper-armored." },
   { "+12% Polearm attack reach.", "+15% Burst gained with Polearms." },
   { "+10% Unarmed attack speed.", "+15% Spell damage." }
  };
  public static readonly string[,] Tier3Perks = {
   { "Executioner Edge", "Dancing Blade" },
   { "Titan Might", "Shatter Force" },
   { "Sky Piercer", "Gale Thrust" },
   { "Iron Fists", "Inner Storm" }
  };
  public static readonly string[,] Tier3Desc = {
   { "+20% Execution & Riposte damage.", "+8% Move speed & +15% Burst gain." },
   { "+15% Charged & Finisher damage.", "+25% Poise break vs bosses." },
   { "+18% Air combo & Plunge damage.", "+20% Poise & +3/s Aether regen." },
   { "+16% Unarmed & Slam damage.", "+20% Burst gain & +4/s Aether regen." }
  };
  public static readonly string[] CapstoneNames = { "Shadow Step", "Earthbreaker", "Skewer Vault", "Tempest Flurry" };
  public static readonly string[] CapstoneDesc = {
   "Perfect Dodge readies an instant 4th-hit Finisher.",
   "Breaking enemy Poise unleashes a 4.2m radial shockwave.",
   "Charged Spear thrust launches foes & vaults Aster skyward.",
   "Every 6th Unarmed hit fires an elemental surging wave."
  };

  public static readonly string[] RelicNames = {
   "Dawn Sigil", "Ember Seal", "Duelist Knot", "Skyglass",
   "Wardstone", "Siphon Shard", "Frost Emblem", "Wayfinder Heart",
   "Cinder Core", "Rime Lens", "Gale Pinion", "Bastion Plate",
   "Brimstone Heart", "Permafrost Band", "Iron Oath", "Pyre Feather",
   "Nimbus Signet", "Hailstone Crest", "Starlight Lens", "Fracture Crown"
  };
  public static readonly string[] RelicEffects = {
   "Perfect parry restores 8 extra Energy.",
   "Charged melee hits inflict a 3s burn.",
   "Ripostes deal +15% damage.",
   "Airborne spells after a double jump cost 5 less Energy.",
   "Perfect dodge restores 1 HP; 8s cooldown.",
   "Defeating a foe restores 6 Energy.",
   "Matching-weakness melee hits deal +10% damage.",
   "Restore and ritual channels finish 25% faster.",
   "Fire explosions deal +15% damage.",
   "Frozen enemies take +12% shatter damage.",
   "Air combos deal +14% extra damage.",
   "Reduces damage taken during swings by 12%.",
   "Burning enemies suffer faster ember ticks.",
   "Frost freezes last +25% longer.",
   "Parrying inflicts +10 bonus poise break.",
   "Charged finishers grant +4 bonus Burst.",
   "Air dashes reach further & boost dodge burst.",
   "Frost hits pierce +20% enemy poise.",
   "Spells & Special-Hold strikes deal +12% damage.",
   "REALM BURST fills 15% faster from combat."
  };
  public static readonly string[] RelicSources = {
   "Find the Explorer's Cache or finish Mosslight Trail.",
   "Defeat the Waterfall Sentinel in chapter 2.",
   "Defeat the Rootbound Duelist or bank Brimstone's Trial of Resolve.",
   "Defeat the Burial Chamber Warden in chapter 6.",
   "Defeat the Crystal Sentinel in chapter 9.",
   "Defeat the Rampart Hexer in chapter 12.",
   "Clear the Oathkeeper's Crypt.",
   "Complete Lyra's Wayfinder quest.",
   "Defeat the Sandstorm Colossus in chapter 7.",
   "Defeat the Whiteout Guardian in chapter 10.",
   "Clear Galeweaver Causeway (chapter 18).",
   "Defeat the Heartwood Colossus in chapter 4.",
   "Clear Brimstone Rampart (chapter 12).",
   "Clear Crystal Hollow (chapter 9).",
   "Clear Obsidian Ascent (chapter 14).",
   "Defeat the Emberfall Warden in chapter 15.",
   "Defeat the Tempest Regent in chapter 20.",
   "Clear Thunderwatch Ruins (chapter 17).",
   "Clear The Broken Orrery (chapter 22).",
   "Defeat the Fracture Keeper in chapter 25."
  };

  // Aspect Sets (5 sets of 4 relics each)
  public static readonly string[] SetNames = { "Sunfire", "Glacier", "Zephyr", "Vanguard", "Astral" };
  public static readonly Color[] SetColors = {
   new Color(1f, .45f, .15f), new Color(.28f, .86f, 1f), new Color(.35f, 1f, .62f),
   new Color(1f, .82f, .32f), new Color(.72f, .52f, 1f)
  };
  public static readonly int[] RelicSets = {
   3, 0, 3, 2,
   2, 4, 1, 4,
   0, 1, 2, 3,
   0, 1, 3, 0,
   2, 1, 4, 4
  };
  public static readonly string[] Set2Desc = {
   "MELT & FIRESTORM reactions deal +30% DMG and scorch nearby foes.",
   "Frost freeze lasts +0.8s and ICE SHATTER deals +25% DMG.",
   "+10% Move Speed and +15% Air Combo damage.",
   "Perfect Parry sends a +30% Poise shockwave around Aster.",
   "+20% Burst gain and +15% Spell & Special-Hold damage."
  };
  public static readonly string[] Set4Desc = {
   "All combo finishers ignite struck enemies for 3s.",
   "STEAM BURST freezes all enemies stunned in the blast.",
   "Air-dashing unleashes a cutting gale burst around Aster.",
   "+2 Max HP and Hyper-Armor on all charged swings.",
   "Unleashing REALM BURST restores +40 Energy and +1 HP."
  };

  public static int SetOf(int relicId) => (relicId >= 0 && relicId < RelicSets.Length) ? RelicSets[relicId] : -1;

  public static int UnlockedRelicSlots(Progress p) {
   if (p == null || p.stars == null) return 2;
   int slots = 2;
   if (p.stars.Length > 9 && p.stars[9] > 0) slots++;
   if (p.stars.Length > 19 && p.stars[19] > 0) slots++;
   return slots;
  }

  public static int GetSlot(Progress p, int slot) {
   if (p == null) return -1;
   switch (slot) {
    case 0: return p.relicA;
    case 1: return p.relicB;
    case 2: return p.relicC;
    case 3: return p.relicD;
    default: return -1;
   }
  }

  public static void SetSlot(Progress p, int slot, int id) {
   if (p == null) return;
   switch (slot) {
    case 0: p.relicA = id; break;
    case 1: p.relicB = id; break;
    case 2: p.relicC = id; break;
    case 3: p.relicD = id; break;
   }
  }

  public static int SetCount(Progress p, int setId) {
   if (p == null || setId < 0 || setId >= SetNames.Length) return 0;
   int count = 0;
   int slots = UnlockedRelicSlots(p);
   for (int s = 0; s < slots; s++) {
    int rid = GetSlot(p, s);
    if (rid >= 0 && SetOf(rid) == setId) count++;
   }
   return count;
  }
  public static bool HasSet2(Progress p, int setId) => SetCount(p, setId) >= 2;
  public static bool HasSet4(Progress p, int setId) => SetCount(p, setId) >= 4;

  public static bool MasteryUnlocked(Progress p) => p.stars != null && p.stars.Length > 1 && p.stars[1] > 0;
  public static int Path(WeaponDefinition w) { string style = WeaponCatalog.AttackStyle(w); return style == "chop" ? 1 : style == "spear" ? 2 : style == "unarmed" ? 3 : 0; }
  public static bool Perk(Progress p, int path, int choice, WeaponDefinition w) => p != null && p.masteryChoices != null && Path(w) == path && p.masteryChoices[path] == choice;
  public static bool HasTierPerk(Progress p, int path, int tier, int choice, WeaponDefinition w) {
   if (p == null || Path(w) != path) return false;
   if (tier == 1) return Perk(p, path, choice, w);
   if (tier == 2) return p.masteryXp != null && p.masteryXp[path] >= Tier2Xp && p.masteryTier2 != null && p.masteryTier2[path] == choice;
   if (tier == 3) return p.masteryXp != null && p.masteryXp[path] >= Tier3Xp && p.masteryTier3 != null && p.masteryTier3[path] == choice;
   return false;
  }
  public static bool HasCapstone(Progress p, int path, WeaponDefinition w) {
   if (p == null || Path(w) != path || p.masteryXp == null || p.masteryChoices == null || p.masteryTier2 == null || p.masteryTier3 == null) return false;
   return p.masteryXp[path] >= CapstoneXp && p.masteryChoices[path] > 0 && p.masteryTier2[path] > 0 && p.masteryTier3[path] > 0;
  }
  public static void AddMasteryXp(Progress p, WeaponDefinition w, int xp) {
   if (p == null || xp <= 0) return;
   p.NormalizeBuild();
   int path = Path(w);
   p.masteryXp[path] = Mathf.Min(9999, p.masteryXp[path] + xp);
  }

  public static bool Has(Progress p, int id) => p != null && (p.relicA == id || p.relicB == id || (UnlockedRelicSlots(p) >= 3 && p.relicC == id) || (UnlockedRelicSlots(p) >= 4 && p.relicD == id));
  public const int AscendRelicGoldCost = 250, AscendRelicShardCost = 12;
  public static bool IsAscendedRelic(Progress p, int id) => p != null && id >= 0 && p.ascendedRelics != null && id < p.ascendedRelics.Length && p.ascendedRelics[id];
  public static float RelicBonusScale(Progress p, int id) => Has(p, id) ? (IsAscendedRelic(p, id) ? 1.35f : 1f) : 0f;
  public static bool CanAscendRelic(Progress p, int id) {
   if (p == null || !EndgameSystem.IsAscendedUnlocked(p) || id < 0 || id >= RelicCount) return false;
   if (p.relics == null || !p.relics.Contains(id) || IsAscendedRelic(p, id)) return false;
   return p.coins >= AscendRelicGoldCost && p.realmShards >= AscendRelicShardCost;
  }
  public static bool AscendRelic(Progress p, int id) {
   if (!CanAscendRelic(p, id)) return false;
   p.NormalizeEndgame();
   p.coins -= AscendRelicGoldCost;
   p.realmShards -= AscendRelicShardCost;
   p.ascendedRelics[id] = true;
   return true;
  }

  public static bool Choose(Progress p, int path, int choice) {
   if (path < 0 || path > 3 || choice < 1 || choice > 2 || !MasteryUnlocked(p)) return false;
   p.NormalizeBuild();
   int current = p.masteryChoices[path]; if (current == choice) return true;
   int cost = current == 0 ? 0 : 25; if (p.coins < cost) return false;
   p.coins -= cost; p.masteryChoices[path] = choice; return true;
  }

  public static bool ChooseTier(Progress p, int path, int tier, int choice) {
   if (tier == 1) return Choose(p, path, choice);
   if (p == null || path < 0 || path > 3 || choice < 1 || choice > 2 || !MasteryUnlocked(p)) return false;
   p.NormalizeBuild();
   int reqXp = tier == 2 ? Tier2Xp : tier == 3 ? Tier3Xp : CapstoneXp;
   if (p.masteryXp[path] < reqXp) return false;
   var arr = tier == 2 ? p.masteryTier2 : p.masteryTier3;
   if (arr[path] == choice) return true;
   int cost = arr[path] == 0 ? 0 : 35;
   if (p.coins < cost) return false;
   p.coins -= cost; arr[path] = choice; return true;
  }

  public static bool Equip(Progress p, int id, int slot) {
   if (p == null || slot < 0 || slot > 3 || id < -1 || id >= RelicCount) return false;
   if (id >= 0 && (slot >= UnlockedRelicSlots(p) || p.relics == null || !p.relics.Contains(id))) return false;
   if (id >= 0) {
    for (int s = 0; s < 4; s++) if (s != slot && GetSlot(p, s) == id) return false;
   }
   SetSlot(p, slot, id);
   return true;
  }

  public static bool Unlock(RealmGame g, int id) {
   if (g == null || id < 0 || id >= RelicCount || g.Save.relics.Contains(id)) return false;
   g.Save.relics.Add(id); g.Persist();
   g.Tell("RELIC DISCOVERED: " + RelicNames[id] + ". Equip it in Sanctuary / Mastery & Relics.", 5f);
   g.Sound("upgrade");
   return true;
  }

  // Preserves exact original multiplier contract tested by ExpansionStage3Checks.cs
  public static float DamageMultiplier(Progress p, WeaponDefinition w, bool riposte, int combo, bool outer, bool weakness) {
   float factor = 1f;
   if (riposte && Perk(p, 0, 1, w)) factor *= 1.25f;
   if (riposte && Has(p, 2)) factor *= 1f + 0.15f * RelicBonusScale(p, 2);
   if ((combo == 3 || combo == 4) && Perk(p, 3, 1, w)) factor *= 1.25f;
   if (outer && Perk(p, 2, 1, w)) factor *= 1.2f;
   if (weakness && Has(p, 6)) factor *= 1f + 0.10f * RelicBonusScale(p, 6);
   float cap = (IsAscendedRelic(p, 2) || IsAscendedRelic(p, 6)) ? 1.85f : 1.6f;
   return Mathf.Min(cap, factor);
  }

  // Additional Tier 2/3 & Relic 8..19 damage scaling applied cleanly in combat
  public static float ExtraCombatDamageMultiplier(Progress p, WeaponDefinition w, bool riposte, bool charged, bool finisher, bool airHit) {
   if (p == null) return 1f;
   float m = 1f;
   if (HasTierPerk(p, 0, 2, 1, w)) m *= 1.12f;
   if (riposte && HasTierPerk(p, 0, 3, 1, w)) m *= 1.20f;
   if ((charged || finisher) && HasTierPerk(p, 1, 3, 1, w)) m *= 1.15f;
   if (airHit && HasTierPerk(p, 2, 3, 1, w)) m *= 1.18f;
   if (HasTierPerk(p, 3, 3, 1, w)) m *= 1.16f;
   if (airHit && Has(p, 10)) m *= 1f + 0.14f * RelicBonusScale(p, 10);
   if (airHit && HasSet2(p, 2)) m *= 1.15f;
   return m;
  }

  public static float PoiseMultiplier(Progress p, WeaponDefinition w, bool bossTarget) {
   if (p == null) return 1f;
   float m = 1f;
   if (HasTierPerk(p, 1, 2, 1, w)) m *= 1.20f;
   if (bossTarget && HasTierPerk(p, 1, 3, 2, w)) m *= 1.25f;
   if (HasTierPerk(p, 2, 3, 2, w)) m *= 1.20f;
   if (Has(p, 17)) m *= 1f + 0.20f * RelicBonusScale(p, 17);
   return m;
  }

  public static float BurstMultiplier(Progress p, WeaponDefinition w) {
   if (p == null) return 1f;
   float m = 1f;
   if (HasTierPerk(p, 2, 2, 2, w)) m *= 1.15f;
   if (HasTierPerk(p, 0, 3, 2, w)) m *= 1.15f;
   if (HasTierPerk(p, 3, 3, 2, w)) m *= 1.20f;
   if (Has(p, 19)) m *= 1f + 0.15f * RelicBonusScale(p, 19);
   if (HasSet2(p, 4)) m *= 1.20f;
   return m;
  }

  public static float SpellDamageMultiplier(Progress p, WeaponDefinition w) {
   if (p == null) return 1f;
   float m = 1f;
   if (HasTierPerk(p, 3, 2, 2, w)) m *= 1.15f;
   if (Has(p, 18)) m *= 1f + 0.12f * RelicBonusScale(p, 18);
   if (HasSet2(p, 4)) m *= 1.15f;
   return m;
  }

  public static float SpellCost(Progress p, WeaponDefinition w, float baseline, bool doubleJump) {
   float cost = baseline;
   if (Perk(p, 2, 2, w)) cost -= 3f;
   if (doubleJump && Has(p, 3)) cost -= 5f;
   return Mathf.Max(7f, cost);
  }
  public static float ChannelMultiplier(Progress p) => Has(p, 7) ? .75f : 1f;

  public static void SaveLoadout(Progress p, int index, string name = null) {
   if (p == null || index < 0 || index > 2) return;
   p.NormalizeBuild();
   p.loadouts[index] = new Progress.LoadoutPreset {
    saved = true,
    name = string.IsNullOrEmpty(name) ? ("LOADOUT " + (index + 1)) : name,
    weapon = p.equippedWeapon,
    skin = p.equippedSkin,
    visualSkin = p.visualSkin,
    relicA = p.relicA,
    relicB = p.relicB,
    relicC = p.relicC,
    relicD = p.relicD
   };
  }

  public static bool ApplyLoadout(RealmGame g, int index) {
   if (g == null || g.Save == null || index < 0 || index > 2) return false;
   var p = g.Save;
   p.NormalizeBuild(); p.NormalizeWeapons(); p.NormalizeSkins();
   var l = p.loadouts[index];
   if (!l.saved) return false;
   if (l.weapon >= 0 && p.weapons.Contains(l.weapon)) g.EquipWeapon((WeaponId)l.weapon);
   else if (l.weapon < 0) g.UnequipWeapon();
   if (l.skin >= 0 && p.skins.Contains(l.skin)) p.equippedSkin = l.skin;
   p.visualSkin = (l.visualSkin >= 0 && p.skins.Contains(l.visualSkin)) ? l.visualSkin : -1;
   p.relicA = -1; p.relicB = -1; p.relicC = -1; p.relicD = -1;
   Equip(p, l.relicA, 0);
   Equip(p, l.relicB, 1);
   Equip(p, l.relicC, 2);
   Equip(p, l.relicD, 3);
   if (g.Player) g.Player.ApplySkin(SkinCatalog.Get(p.equippedSkin));
   g.Persist();
   return true;
  }

  public static void OnSecret(RealmGame g, int chapter) {
   int relic = chapter == 2 ? 1 : chapter == 3 ? 2 : chapter == 6 ? 3 : chapter == 9 ? 4 : chapter == 12 ? 5 : -1;
   if (relic >= 0) Unlock(g, relic);
   int memId = ChapterBlueprints.Get(chapter).MemoryChronicleId;
   if (memId >= 0) ChronicleArchive.Unlock(g, memId, false);
   if (chapter == 2 && g.Save.wayfinderQuest == 1) { g.Save.wayfinderQuest = 2; g.Persist(); g.Tell("Lyra: The lost map names the Temple of Keys. Recover both keys in chapter 6.", 6f); }
  }
  public static void OnObjective(RealmGame g, int chapter, int completed) {
   if (chapter == 6 && completed == 2 && g.Save.wayfinderQuest == 2) { g.Save.wayfinderQuest = g.Save.cryptCleared ? 4 : 3; g.Persist(); g.Tell("Lyra: The cipher reveals the Oathkeeper's Crypt. Find its entrance in chapter 3's optional clearing.", 6f); }
  }
  public static void OnBossDefeated(RealmGame g, int kind, int realm) {
   if (g == null || g.Save == null) return;
   int relic = realm == 0 ? 11 : realm == 1 ? 8 : realm == 2 ? 9 : realm == 3 ? 15 : realm == 4 ? 16 : 19;
   Unlock(g, relic);
   ChronicleArchive.Unlock(g, realm < 5 ? 20 + realm : 13, true);
  }
  public static void OnChapterCleared(RealmGame g, int level) {
   if (g == null || g.Save == null) return;
   int relic = level == 9 ? 13 : level == 12 ? 12 : level == 14 ? 14 : level == 17 ? 17 : level == 18 ? 10 : level == 22 ? 18 : -1;
   if (relic >= 0) Unlock(g, relic);
  }

  public static string QuestObjective(Progress p) => p.wayfinderQuest == 0 ? "Archivist Lyra needs help tracing a vanished wayfinder. Accept her commission." : p.wayfinderQuest == 1 ? "Recover the lost map: defeat the Waterfall Sentinel in chapter 2." : p.wayfinderQuest == 2 ? "Decode the map: recover both temple keys in chapter 6." : p.wayfinderQuest == 3 ? "Honor the oath: clear the Oathkeeper's Crypt off chapter 3." : p.wayfinderQuest == 4 ? "Return to Lyra here to receive the Wayfinder Heart and 200 Gold." : "The wayfinder's trail is restored. Lyra's commission is complete.";
  public static bool QuestAction(RealmGame g) { if (g.Save.wayfinderQuest == 0) { g.Save.wayfinderQuest = 1; g.Persist(); return true; } if (g.Save.wayfinderQuest != 4) return false; g.Save.wayfinderQuest = 5; g.Save.coins += 200; Unlock(g, 7); g.Persist(); return true; }
 }

 public sealed class HeroBuildEffects : MonoBehaviour {
  float nextResolve, nextWard;
  public void PerfectDefense(bool parry) {
   var g = RealmGame.I; var h = g.Player; var p = g.Save;
   int energy = (parry && BuildProgression.Has(p, 0) ? 8 : 0) + (BuildProgression.Perk(p, 3, 2, g.CurrentWeapon) ? 12 : 0);
   h.Energy = Mathf.Min(100, h.Energy + energy);
   bool heal = false;
   if (BuildProgression.Perk(p, 1, 2, g.CurrentWeapon) && g.Elapsed >= nextResolve) { nextResolve = g.Elapsed + 8f; heal = true; }
   if (!parry && BuildProgression.Has(p, 4) && g.Elapsed >= nextWard) { nextWard = g.Elapsed + 8f; heal = true; }
   if (heal && h.Health < h.MaxHealth) { h.Health = Mathf.Min(h.MaxHealth, h.Health + 1); DamageTip.Show(h.transform.position + Vector3.up * 1.8f, "+1 HP", new Color(.5f, 1f, .75f)); }
  }
 }
}
