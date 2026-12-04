using System;
using UnityEngine;

namespace LostRealms {
 // 6-Boss Guardian Gauntlet + Single Guardian Rematch Practice with selectable Difficulty Vows.
 public sealed class PantheonBossRush : MonoBehaviour {
  public static PantheonBossRush ActiveInstance { get; private set; }
  public static PantheonVow CurrentVows { get; private set; }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { ActiveInstance = null; CurrentVows = PantheonVow.None; }

  public struct BossEntry {
   public int Kind, Realm, ChapterRef;
   public string Title, RealmName;
   public BossEntry(int k, int r, int ch, string t, string rn) { Kind = k; Realm = r; ChapterRef = ch; Title = t; RealmName = rn; }
  }

  public static readonly BossEntry[] Guardians = {
   new BossEntry(8, 0, 4, "Heartwood Colossus", "VERDANT KINGDOM"),
   new BossEntry(9, 1, 7, "Lava Golem", "BURNING DUNES"),
   new BossEntry(10, 2, 10, "Whiteout Guardian", "FROZEN PEAKS"),
   new BossEntry(21, 3, 15, "Emberfall Warden", "EMBERFALL"),
   new BossEntry(28, 4, 20, "Tempest Regent", "STORMVEIL EXPANSE"),
   new BossEntry(31, 5, 25, "Fracture Keeper", "ASTRAL RUINS")
  };

  public bool Active { get; private set; }
  public bool IsRematch { get; private set; }
  public int RematchIndex { get; private set; }
  public int CurrentBossIndex { get; private set; }
  public Enemy CurrentBoss { get; private set; }
  public bool Completed { get; private set; }
  public int Score { get; private set; }
  public int RewardShards { get; private set; }
  public int RewardEssence { get; private set; }
  public int RewardGold { get; private set; }
  public float RunElapsed { get; private set; }

  Transform arenaRoot;
  bool waitingNextBoss;
  float nextBossAt, nextChaosAt;
  int chaosElement;
  public Vector3 SpawnPoint => new Vector3(0f, 0.08f, -7.5f);

  public static PantheonBossRush Begin(RealmGame g, PantheonVow vows, int rematchBossIndex = -1) {
   var go = new GameObject("PantheonBossRush");
   var rush = go.AddComponent<PantheonBossRush>();
   ActiveInstance = rush;
   CurrentVows = vows;
   rush.Setup(g, vows, rematchBossIndex);
   return rush;
  }

  void Setup(RealmGame g, PantheonVow vows, int rematchBossIndex) {
   Active = true;
   IsRematch = rematchBossIndex >= 0 && rematchBossIndex < Guardians.Length;
   RematchIndex = IsRematch ? rematchBossIndex : -1;
   CurrentBossIndex = IsRematch ? RematchIndex : 0;
   Completed = false;
   waitingNextBoss = false;
   Score = RewardShards = RewardEssence = RewardGold = 0;
   RunElapsed = 0f;
   chaosElement = 0;
   nextChaosAt = 10f;

   var heroGo = new GameObject("Aster");
   heroGo.transform.SetParent(transform, false);
   heroGo.transform.position = SpawnPoint;
   g.Player = heroGo.AddComponent<Hero>();
   g.Checkpoint = SpawnPoint;
   g.Elapsed = 0f;
   g.Coins = g.Gems = g.Kills = g.DamageTaken = 0;

   SpawnBossArena(g);

   if (g.CameraRig) {
    g.CameraRig.Target = g.Player.transform;
    g.CameraRig.Snap();
   }
   g.Screen = GameScreen.Playing;
   Time.timeScale = 1f;
  }

  void SpawnBossArena(RealmGame g) {
   if (arenaRoot) {
    arenaRoot.gameObject.SetActive(false);
    Destroy(arenaRoot.gameObject);
   }
   g.Enemies.Clear();

   var entry = Guardians[Mathf.Clamp(CurrentBossIndex, 0, Guardians.Length - 1)];
   g.Realm = entry.Realm;
   g.Level = entry.ChapterRef;

   var rootGo = new GameObject($"PantheonArena_{entry.Realm}");
   rootGo.transform.SetParent(transform, false);
   arenaRoot = rootGo.transform;

   var sun = new GameObject("PantheonSun").AddComponent<Light>();
   sun.transform.SetParent(arenaRoot, false);
   sun.type = LightType.Directional;
   sun.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
   sun.color = entry.Realm == 1 ? new Color(1f, 0.82f, 0.60f) : entry.Realm == 3 ? new Color(1f, 0.56f, 0.38f) : new Color(0.90f, 0.94f, 1f);
   sun.intensity = 1.25f;

   Color fogCol = entry.Realm == 0 ? new Color(0.13f, 0.25f, 0.28f)
    : entry.Realm == 1 ? new Color(0.44f, 0.25f, 0.22f)
    : entry.Realm == 2 ? new Color(0.22f, 0.35f, 0.50f)
    : entry.Realm == 3 ? new Color(0.32f, 0.18f, 0.20f)
    : entry.Realm == 4 ? new Color(0.16f, 0.22f, 0.36f)
    : new Color(0.14f, 0.10f, 0.24f);
   RenderSettings.fog = true;
   RenderSettings.fogColor = fogCol;
   RenderSettings.fogDensity = 0.008f;
   if (Camera.main) Camera.main.backgroundColor = fogCol;

   Color deckCol = Color.Lerp(fogCol, new Color(0.26f, 0.28f, 0.34f), 0.55f);
   Art.Shape("PantheonDeck", PrimitiveType.Cylinder, new Vector3(0f, -0.4f, 0f), new Vector3(26f, 0.8f, 26f), deckCol, arenaRoot, false);
   var colHost = new GameObject("PantheonWalkableDeck");
   colHost.transform.SetParent(arenaRoot, false);
   var col = colHost.AddComponent<BoxCollider>();
   col.center = new Vector3(0f, -0.5f, 0f);
   col.size = new Vector3(25f, 1.0f, 25f);

   Color trim = RealmGame.Accents[entry.Realm];
   for (int i = 0; i < 8; i++) {
    float a = i * Mathf.PI / 4f;
    Vector3 pp = new Vector3(Mathf.Cos(a) * 11.8f, 1.6f, Mathf.Sin(a) * 11.8f);
    Art.Shape("PantheonObelisk_" + i, PrimitiveType.Cube, pp, new Vector3(1.0f, 3.2f, 1.0f), Color.Lerp(deckCol, trim, 0.35f), arenaRoot, true);
   }
   Physics.SyncTransforms();

   if (g.Player) {
    g.Player.Warp(SpawnPoint);
    g.Checkpoint = SpawnPoint;
   }

   var bossGo = new GameObject("PantheonGuardian_" + entry.Title);
   bossGo.transform.SetParent(arenaRoot, false);
   bossGo.transform.position = new Vector3(0f, 0.1f, 6.0f);
   CurrentBoss = bossGo.AddComponent<Enemy>();
   CurrentBoss.Configure(entry.Kind, true, Vector3.zero, new Vector2(22f, 22f));
   if ((CurrentVows & PantheonVow.ElementalChaos) != 0) CurrentBoss.OverrideWeakElement = chaosElement;

   string track = entry.Realm == 5 ? "astral_guardian_theme" : entry.Realm == 4 ? "storm_guardian_theme" : "boss_battle_theme";
   if (g.Audio) g.Audio.SetTrack(track);
   g.Tell(IsRematch ? $"REMATCH: {entry.Title.ToUpper()}" : $"PANTHEON {CurrentBossIndex + 1}/6 — {entry.Title.ToUpper()}", 4f);
  }

  void Update() {
   var g = RealmGame.I;
   if (!Active || !g || g.Screen != GameScreen.Playing) return;
   if (g.Player && g.Player.transform.position.y < -6f && g.Player.Health > 0) g.Player.Warp(SpawnPoint);
   if (Completed) return;

   RunElapsed += Time.deltaTime;
   if ((CurrentVows & PantheonVow.ElementalChaos) != 0 && CurrentBoss && CurrentBoss.Health > 0 && RunElapsed >= nextChaosAt) {
    nextChaosAt = RunElapsed + 10f;
    chaosElement = (chaosElement + 1) % 3;
    CurrentBoss.OverrideWeakElement = chaosElement;
    g.Tell($"ELEMENTAL CHAOS: GUARDIAN WEAK TO {(chaosElement == 0 ? "EMBER" : chaosElement == 1 ? "FROST" : "GALE")}!", 2.8f);
   }

   if (waitingNextBoss) {
    if (Time.unscaledTime >= nextBossAt) {
     waitingNextBoss = false;
     CurrentBossIndex++;
     if (g.Player) {
      float healPct = (CurrentVows & PantheonVow.GlassCannon) != 0 ? 0.25f : 0.45f;
      g.Player.Health = Mathf.Min(g.Player.MaxHealth, g.Player.Health + Mathf.Max(1, Mathf.RoundToInt(g.Player.MaxHealth * healPct)));
      g.Player.Energy = 100f;
     }
     SpawnBossArena(g);
    }
    return;
   }

   if (CurrentBoss && CurrentBoss.Health <= 0) {
    OnGuardianDefeated(g);
   }
  }

  void OnGuardianDefeated(RealmGame g) {
   float mult = EndgameSystem.VowRewardMultiplier(CurrentVows);
   Score += Mathf.RoundToInt(1000f * mult);
   if (g.Save != null) {
    g.Save.NormalizeEndgame();
    g.Save.pantheonBossesCleared[Mathf.Clamp(CurrentBossIndex, 0, 5)] = true;
   }

   if (IsRematch || CurrentBossIndex >= Guardians.Length - 1) {
    Completed = true;
    int noHitBonus = g.DamageTaken == 0 ? 1500 : 0;
    int speedBonus = Mathf.Max(0, Mathf.RoundToInt((300f - RunElapsed) * 6f));
    Score += Mathf.RoundToInt((noHitBonus + speedBonus) * mult);
    RewardShards = Mathf.RoundToInt((IsRematch ? 6 : 28) * mult);
    RewardEssence = Mathf.RoundToInt((IsRematch ? 6 : 30) * mult);
    RewardGold = Mathf.RoundToInt((IsRematch ? 180 : 900) * mult);
    if (g.Save != null) {
     g.Save.realmShards += RewardShards;
     g.Save.sovereignEssence += RewardEssence;
     g.Save.coins += RewardGold;
     if (!IsRematch) {
      g.Save.pantheonClears++;
      g.Save.pantheonBestScore = Mathf.Max(g.Save.pantheonBestScore, Score);
     }
     g.Persist();
    }
    g.Sound("complete");
    ResponsiveUi.ShowBanner(IsRematch ? "GUARDIAN DEFEATED!" : "PANTHEON CONQUERED!", new Color(1f, 0.85f, 0.35f), 3.4f);
   } else {
    waitingNextBoss = true;
    nextBossAt = Time.unscaledTime + 2.2f;
    g.Tell("GUARDIAN FELLED! Summoning next Guardian...", 2.2f);
   }
  }

  public void ExitPantheon(RealmGame g, GameScreen next = GameScreen.Menu) {
   Active = false;
   if (ActiveInstance == this) { ActiveInstance = null; CurrentVows = PantheonVow.None; }
   if (g) {
    g.Enemies.Clear();
    g.Player = null;
    if (next != GameScreen.Playing) g.Screen = next;
    Time.timeScale = 1f;
   }
   Destroy(gameObject);
  }

  void OnDestroy() {
   Active = false;
   if (ActiveInstance == this) { ActiveInstance = null; CurrentVows = PantheonVow.None; }
  }

  public void DrawHUD(RealmGame g, GUIStyle titleC, GUIStyle smallC, GUIStyle tinyC) {
   if (!Active || !g) return;
   if (!Completed && GUI.Button(new Rect(1035, 78, 225, 36), "LEAVE PANTHEON", tinyC)) {
    ExitPantheon(g, GameScreen.Menu);
    return;
   }

   if (Completed) {
    float vowMult = EndgameSystem.VowRewardMultiplier(CurrentVows);
    GUI.color = new Color(0.01f, 0.02f, 0.05f, 0.84f);
    GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
    GUI.color = new Color(0.04f, 0.07f, 0.14f, 0.96f);
    GUI.DrawTexture(new Rect(310, 150, 660, 410), Texture2D.whiteTexture);
    GUI.color = Color.white;
    GameLanguage.Label(new Rect(330, 175, 620, 46), IsRematch ? "REMATCH VICTORY!" : "PANTHEON CONQUERED!", titleC);
    GameLanguage.Label(new Rect(330, 240, 620, 100),
     $"Final Score: {Score}   •   Time: {RealmGame.Clock(RunElapsed)}\n" +
     $"Rewards Earned: +{RewardShards} Shards  •  +{RewardEssence} Essence  •  +{RewardGold} Gold\n" +
     $"Vow Multiplier: ×{vowMult:0.00}", smallC);
    if (GUI.Button(new Rect(360, 385, 270, 52), "PLAY AGAIN", smallC)) {
     PantheonVow vows = CurrentVows;
     int rematchIdx = RematchIndex;
     g.StartPantheon(vows, rematchIdx);
     return;
    }
    if (GUI.Button(new Rect(650, 385, 270, 52), "RETURN TO MENU", smallC)) {
     ExitPantheon(g, GameScreen.Menu);
    }
   }
  }
 }
}
