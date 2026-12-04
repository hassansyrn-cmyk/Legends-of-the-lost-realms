using System;
using UnityEngine;

namespace LostRealms {
 public partial class RealmGame {
  public FracturedRift Rift { get; private set; }
  public PantheonBossRush Pantheon { get; private set; }
  bool showEndgame;
  int endgameTab, medalPage;

  public void OpenEndgame(int tab = 0) {
   Save?.NormalizeEndgame();
   endgameTab = Mathf.Clamp(tab, 0, 2);
   showEndgame = true;
   Sound("power_select");
  }

  public void StartFracturedRift(RiftMode mode, int? customSeed = null) {
   Save?.NormalizeEndgame();
   showEndgame = showBuild = showArsenal = showSkins = showVault = showCodex = showAchievements = showEnding = false;
   if (Hub) { Destroy(Hub.gameObject); Hub = null; }
   if (worldRoot) { worldRoot.gameObject.SetActive(false); Destroy(worldRoot.gameObject); worldRoot = null; }
   World = null; Trial = null; Adventure = null; Storm = null; Astral = null; Crypt = null;
   if (Pantheon) { Destroy(Pantheon.gameObject); Pantheon = null; }
   if (Rift) { Destroy(Rift.gameObject); Rift = null; }
   CleanupEpilogueStage();
   DialogueCard.Dismiss();
   Enemies.Clear();
   Rift = FracturedRift.Begin(this, mode, customSeed);
  }

  public void StartPantheon(PantheonVow vows, int rematchBossIndex = -1) {
   Save?.NormalizeEndgame();
   showEndgame = showBuild = showArsenal = showSkins = showVault = showCodex = showAchievements = showEnding = false;
   if (Hub) { Destroy(Hub.gameObject); Hub = null; }
   if (worldRoot) { worldRoot.gameObject.SetActive(false); Destroy(worldRoot.gameObject); worldRoot = null; }
   World = null; Trial = null; Adventure = null; Storm = null; Astral = null; Crypt = null;
   if (Rift) { Destroy(Rift.gameObject); Rift = null; }
   if (Pantheon) { Destroy(Pantheon.gameObject); Pantheon = null; }
   CleanupEpilogueStage();
   DialogueCard.Dismiss();
   Enemies.Clear();
   Pantheon = PantheonBossRush.Begin(this, vows, rematchBossIndex);
  }

  public void ExitEndgameModes() {
   if (Rift) { Destroy(Rift.gameObject); Rift = null; }
   if (Pantheon) { Destroy(Pantheon.gameObject); Pantheon = null; }
  }

  static readonly string[] EndgameTabNames = { "FRACTURED RIFT", "PANTHEON & VOWS", "DIFFICULTY & MEDALS" };

  void EndgameHubView() {
   Save.NormalizeEndgame();
   Panel(130, 34, 1020, 652);
   Text(170, 50, 600, 40, "Endgame & Challenge Modes", titleC);
   Text(760, 58, 350, 26, $"Shards {Save.realmShards}  •  Essence {Save.sovereignEssence}  •  Gold {Save.coins}", smallC);
   if (headerOrnament) GUI.DrawTexture(new Rect(440, 92, 400, 14), headerOrnament, ScaleMode.ScaleToFit);
   if (dividerLine) GUI.DrawTexture(new Rect(170, 110, 940, 8), dividerLine, ScaleMode.StretchToFill);

   for (int t = 0; t < 3; t++) {
    if (MenuButton(new Rect(170 + t * 316, 124, 308, 42), EndgameTabNames[t], primary: endgameTab == t, smallBtn: true, st: smallC)) {
     endgameTab = t;
     Sound("power_select");
    }
   }

   if (endgameTab == 0) DrawRiftTab();
   else if (endgameTab == 1) DrawPantheonTab();
   else DrawDifficultyAndMedalsTab();

   if (MenuButton(new Rect(930, 632, 180, 42), "BACK", iconBack, smallBtn: true, st: smallC)) {
    showEndgame = false;
    Sound("power_select");
   }
  }

  void DrawRiftTab() {
   MenuCard(new Rect(170, 180, 940, 108), true);
   Text(190, 188, 900, 26, "THE FRACTURED RIFT — SEEDED ENDLESS SPIRE", small);
   Text(190, 214, 900, 62,
    $"Climb infinite curated island arenas spanning all 6 realms. Draft 1 of 3 Rift Boons between every floor, fight a Realm Guardian every 3rd floor, and cash out Shards, Sovereign Essence, Gems, and Rift Weapon Trails.\nBest Endless Floor: {Save.riftBestFloor}   •   Daily Best: {Save.riftDailyBestFloor}   •   Weekly Best: {Save.riftWeeklyBestFloor}",
    tinyC);

   if (MenuButton(new Rect(170, 304, 304, 72), $"DAILY RIFT\nSeed {FracturedRift.DailySeed()}", primary: true, smallBtn: true, st: smallC)) {
    StartFracturedRift(RiftMode.Daily);
    return;
   }
   if (MenuButton(new Rect(488, 304, 304, 72), $"WEEKLY RIFT\nSeed {FracturedRift.WeeklySeed()}", primary: false, smallBtn: true, st: smallC)) {
    StartFracturedRift(RiftMode.Weekly);
    return;
   }
   if (MenuButton(new Rect(806, 304, 304, 72), "ENDLESS CUSTOM\nFresh Random Seed", primary: false, smallBtn: true, st: smallC)) {
    StartFracturedRift(RiftMode.Endless);
    return;
   }

   MenuCard(new Rect(170, 392, 940, 224));
   Text(190, 402, 900, 26, "RIFT COSMETIC WEAPON TRAILS  (UNLOCK AT FLOORS 3 / 6 / 10 / 15)", small);
   int[] floorReq = { 0, 3, 6, 10, 15 };
   for (int id = 0; id <= 4; id++) {
    float rx = 190 + (id % 3) * 304f;
    float ry = 438 + (id / 3) * 84f;
    bool owned = id == 0 || Save.unlockedRiftTrails.Contains(id);
    bool eq = Save.equippedRiftTrail == id;
    MenuCard(new Rect(rx, ry, 290, 74), eq);
    Box(new Rect(rx + 10, ry + 14, 18, 46), EndgameSystem.TrailColor(id));
    Text(rx + 36, ry + 10, 174, 24, EndgameSystem.TrailName(id), tinyC);
    Text(rx + 36, ry + 36, 174, 24, owned ? (eq ? "ACTIVE" : "UNLOCKED") : $"Reach Floor {floorReq[id]}", tinyC);
    if (owned && MenuButton(new Rect(rx + 214, ry + 18, 68, 38), eq ? "ON" : "USE", primary: eq, smallBtn: true, st: tinyC)) {
     Save.equippedRiftTrail = id;
     Persist();
     if (Player) { var ew = Player.GetComponentInChildren<EquippedWeapon>(); if (ew) EquippedWeapon.Equip(Player, (WeaponId)Save.equippedWeapon); }
     Sound("power_select");
    }
   }
  }

  void DrawPantheonTab() {
   bool unlocked = EndgameSystem.IsAscendedUnlocked(Save);
   PantheonVow vows = (PantheonVow)Save.activeVows;
   float mult = EndgameSystem.VowRewardMultiplier(vows);

   MenuCard(new Rect(170, 180, 940, 154), unlocked);
   Text(190, 188, 600, 26, $"PANTHEON OF GUARDIANS  •  BEST SCORE {Save.pantheonBestScore}  •  CLEARS {Save.pantheonClears}", small);
   Text(790, 188, 300, 26, $"VOW MULTIPLIER: ×{mult:0.00}", smallC);

   (PantheonVow flag, string name, string desc)[] vowDefs = {
    (PantheonVow.NoRevives, "NO REVIVES", "×1.35 Shards"),
    (PantheonVow.FastBosses, "SWIFT TITAN", "×1.45 (+50% speed)"),
    (PantheonVow.GlassCannon, "GLASS CANNON", "×1.50 (2× taken / 1.5× dealt)"),
    (PantheonVow.ElementalChaos, "ELEMENTAL CHAOS", "×1.30 (shifting weakness)")
   };
   for (int v = 0; v < vowDefs.Length; v++) {
    bool on = (vows & vowDefs[v].flag) != 0;
    Rect vr = new Rect(190 + v * 228, 222, 220, 48);
    if (MenuButton(vr, $"{vowDefs[v].name}\n{vowDefs[v].desc}", primary: on, smallBtn: true, st: tinyC)) {
     Save.activeVows = (int)(on ? (vows & ~vowDefs[v].flag) : (vows | vowDefs[v].flag));
     Persist();
     Sound("power_select");
    }
   }

   if (MenuButton(new Rect(190, 280, 900, 44),
    unlocked ? $"LAUNCH 6-BOSS PANTHEON GAUNTLET  (REWARD ×{mult:0.00})" : "FULL 6-BOSS PANTHEON LOCKED — CLEAR CHAPTER 25 FIRST (REMATCH AVAILABLE)",
    primary: unlocked, smallBtn: true, st: smallC)) {
    if (unlocked) { StartPantheon(vows, -1); return; }
    Sound("power_fail");
    Tell("Clear Chapter 25 to unlock the full 6-Boss Pantheon Gauntlet!", 3.5f);
   }

   Text(170, 344, 940, 24, "SINGLE GUARDIAN REMATCH PRACTICE  (UNLATCHED AFTER DEFEATING EACH GUARDIAN)", smallC);
   for (int i = 0; i < PantheonBossRush.Guardians.Length; i++) {
    var entry = PantheonBossRush.Guardians[i];
    bool canRematch = unlocked || (Save.stars != null && Save.stars.Length >= entry.ChapterRef && Save.stars[entry.ChapterRef - 1] > 0) || Save.pantheonBossesCleared[i];
    float gx = 170 + (i % 3) * 316f;
    float gy = 376 + (i / 3) * 124f;
    MenuCard(new Rect(gx, gy, 306, 112), canRematch);
    Text(gx + 14, gy + 12, 278, 24, entry.Title.ToUpper(), small);
    Text(gx + 14, gy + 38, 278, 20, $"{entry.RealmName}  •  {(Save.pantheonBossesCleared[i] ? "DEFEATED IN RUSH" : canRematch ? "READY" : $"CLEAR CH {entry.ChapterRef}")}", tinyC);
    if (MenuButton(new Rect(gx + 14, gy + 64, 278, 36), canRematch ? "CHALLENGE REMATCH" : "LOCKED", primary: canRematch, smallBtn: true, st: tinyC)) {
     if (canRematch) { StartPantheon(vows, i); return; }
     Sound("power_fail");
    }
   }
  }

  void DrawDifficultyAndMedalsTab() {
   bool ascUnlocked = EndgameSystem.IsAscendedUnlocked(Save);
   Text(170, 178, 940, 24, "SELECT CAMPAIGN DIFFICULTY TIER  (ASCENDED NG+ UNLOCKS AFTER CHAPTER 25)", smallC);
   for (int t = 0; t < 4; t++) {
    var tier = (DifficultyTier)t;
    bool avail = t < 3 || ascUnlocked;
    bool cur = Save.difficultyTier == t;
    Rect dr = new Rect(170 + t * 238, 208, 226, 86);
    MenuCard(dr, cur);
    if (MenuButton(new Rect(dr.x + 8, dr.y + 8, dr.width - 16, 36), EndgameSystem.DifficultyName(tier), primary: cur, smallBtn: true, st: tinyC)) {
     if (avail) {
      Save.difficultyTier = t;
      Persist();
      Sound("power_select");
      Tell($"Difficulty set to {EndgameSystem.DifficultyName(tier)}", 3f);
     } else {
      Sound("power_fail");
      Tell("Clear Chapter 25 to unlock Ascended (NG+)!", 3f);
     }
    }
    Text(dr.x + 8, dr.y + 48, dr.width - 16, 34, avail ? EndgameSystem.DifficultySummary(tier) : "Clear Chapter 25 to unlock NG+ Remix & +10 Forge", tinyC);
   }

   Text(170, 304, 940, 24, "CHAPTER SPEEDRUN MEDALS, NO-HIT & 100% COLLECTOR TRACKER", smallC);
   const int perPage = 8;
   int pages = (Campaign.Chapters + perPage - 1) / perPage;
   medalPage = Mathf.Clamp(medalPage, 0, pages - 1);
   int start = medalPage * perPage;
   for (int i = 0; i < perPage; i++) {
    int chIdx = start + i;
    if (chIdx >= Campaign.Chapters) break;
    float mx = 170 + (i % 2) * 476f;
    float my = 334 + (i / 2) * 70f;
    float best = Save.best != null && chIdx < Save.best.Length ? Save.best[chIdx] : 0f;
    float par = EndgameSystem.ParTimeSeconds(chIdx + 1);
    var medal = EndgameSystem.MedalFor(chIdx + 1, best);
    bool noHit = Save.noHitChapters != null && chIdx < Save.noHitChapters.Length && Save.noHitChapters[chIdx];
    bool fullCol = Save.fullCollectChapters != null && chIdx < Save.fullCollectChapters.Length && Save.fullCollectChapters[chIdx];

    MenuCard(new Rect(mx, my, 464, 62), medal >= SpeedrunMedal.Gold);
    Text(mx + 12, my + 8, 240, 22, $"CH {chIdx + 1:00}  •  {Titles[chIdx]}", tinyC);
    Text(mx + 12, my + 32, 240, 20, best > 0f ? $"PB {Clock(best)}  /  Par {Clock(par)}" : $"Par {Clock(par)}  •  Unrecorded", tinyC);
    GUI.color = EndgameSystem.MedalColor(medal);
    Text(mx + 258, my + 10, 96, 22, EndgameSystem.MedalName(medal), smallC);
    GUI.color = Color.white;
    Text(mx + 258, my + 34, 196, 18, $"{(noHit ? "★ NO-HIT " : "")}{(fullCol ? "★ 100%" : "")}", tinyC);
   }

   if (medalPage > 0 && MenuButton(new Rect(170, 632, 160, 42), "PREV", iconBack, smallBtn: true, st: tinyC)) { medalPage--; Sound("power_select"); }
   Text(340, 638, 160, 28, $"PAGE {medalPage + 1}/{pages}", smallC);
   if (medalPage < pages - 1 && MenuButton(new Rect(510, 632, 160, 42), "NEXT", iconContinue, smallBtn: true, st: tinyC)) { medalPage++; Sound("power_select"); }
  }
 }
}
