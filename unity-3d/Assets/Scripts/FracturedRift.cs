using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public enum RiftBoonId {
  Stormstep = 0,
  GaleVortex = 1,
  ExecutionSurge = 2,
  EmberCascade = 3,
  GlacialShatter = 4,
  AetherOverflow = 5,
  VampiricEdge = 6,
  Skybreaker = 7,
  TitanResolve = 8,
  PrismaticFury = 9
 }

 // Seeded Roguelite Endless Spire (Daily, Weekly & Endless Custom runs) across all 6 realms.
 public sealed class FracturedRift : MonoBehaviour {
  public static FracturedRift ActiveInstance { get; private set; }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { ActiveInstance = null; }

  public struct BoonDef {
   public RiftBoonId Id;
   public string Name, Summary;
   public Color Accent;
   public BoonDef(RiftBoonId id, string name, string summary, Color accent) {
    Id = id; Name = name; Summary = summary; Accent = accent;
   }
  }

  public static readonly BoonDef[] Boons = {
   new BoonDef(RiftBoonId.Stormstep, "STORMSTEP", "Perfect Dodges strike nearby foes with lightning", new Color(0.45f, 0.85f, 1.00f)),
   new BoonDef(RiftBoonId.GaleVortex, "GALE VORTEX", "Gale spells pull enemies inward into melee range", new Color(0.35f, 1.00f, 0.62f)),
   new BoonDef(RiftBoonId.ExecutionSurge, "EXECUTION SURGE", "Executions restore +35% Burst & +15 Aether", new Color(1.00f, 0.82f, 0.30f)),
   new BoonDef(RiftBoonId.EmberCascade, "EMBER CASCADE", "Heavy strikes ignite & blast nearby enemies", new Color(1.00f, 0.48f, 0.18f)),
   new BoonDef(RiftBoonId.GlacialShatter, "GLACIAL SHATTER", "+35% shatter damage vs Frost-frozen enemies", new Color(0.32f, 0.90f, 1.00f)),
   new BoonDef(RiftBoonId.AetherOverflow, "AETHER OVERFLOW", "+55% Aether regen & -25% Spell energy cost", new Color(0.62f, 0.72f, 1.00f)),
   new BoonDef(RiftBoonId.VampiricEdge, "VAMPIRIC EDGE", "Slaying foes siphons HP & +10 Aether", new Color(0.95f, 0.30f, 0.42f)),
   new BoonDef(RiftBoonId.Skybreaker, "SKYBREAKER", "+28% airborne combo & plunge strike damage", new Color(0.48f, 0.95f, 0.92f)),
   new BoonDef(RiftBoonId.TitanResolve, "TITAN RESOLVE", "+2 Max HP immediately & +10 Aether on parry", new Color(0.92f, 0.78f, 0.38f)),
   new BoonDef(RiftBoonId.PrismaticFury, "PRISMATIC FURY", "+14% all combat damage & bonus Burst on defense", new Color(0.82f, 0.52f, 1.00f))
  };

  static readonly int[] MobPool = { 0, 2, 3, 5, 11, 14, 15, 16, 17, 18, 19, 20, 22, 23, 24, 25, 26, 27, 29, 30 };
  static readonly int[] GuardianKinds = { 8, 9, 10, 21, 28, 31 };
  static readonly Color[] DeckColors = {
   new Color(0.16f, 0.34f, 0.25f),
   new Color(0.56f, 0.34f, 0.18f),
   new Color(0.52f, 0.68f, 0.76f),
   new Color(0.28f, 0.19f, 0.23f),
   new Color(0.20f, 0.26f, 0.38f),
   new Color(0.15f, 0.14f, 0.26f)
  };
  static readonly Color[] FogColors = {
   new Color(0.13f, 0.25f, 0.28f),
   new Color(0.44f, 0.25f, 0.22f),
   new Color(0.22f, 0.35f, 0.50f),
   new Color(0.32f, 0.18f, 0.20f),
   new Color(0.16f, 0.22f, 0.36f),
   new Color(0.14f, 0.10f, 0.24f)
  };

  public bool Active { get; private set; }
  public RiftMode Mode { get; private set; }
  public int Seed { get; private set; }
  public int Floor { get; private set; }
  public int FloorRealm { get; private set; }
  public bool IsBossFloor => Floor % 3 == 0;
  public bool AwaitingBoonDraft { get; private set; }
  public bool RunEnded { get; private set; }
  public int BankedShards { get; private set; }
  public int BankedEssence { get; private set; }
  public int BankedGold { get; private set; }
  public int BankedGems { get; private set; }
  public int KillsInRun { get; private set; }
  public float RunElapsed { get; private set; }
  public readonly RiftBoonId[] OfferedBoons = new RiftBoonId[3];
  public readonly Dictionary<RiftBoonId, int> ActiveBoons = new Dictionary<RiftBoonId, int>();

  Transform arenaRoot;
  int vampKillCounter;
  bool cashedOut;
  System.Random rng;
  public Vector3 SpawnPoint => new Vector3(0f, 0.08f, -6.5f);

  public static int DailyStamp() {
   var d = DateTime.UtcNow;
   return d.Year * 10000 + d.Month * 100 + d.Day;
  }

  public static int WeeklyStamp() {
   var d = DateTime.UtcNow;
   int week = (d.DayOfYear - 1) / 7 + 1;
   return d.Year * 100 + week;
  }

  public static int DailySeed() => 73019 + DailyStamp() * 31;
  public static int WeeklySeed() => 91043 + WeeklyStamp() * 137;

  public int BoonStacks(RiftBoonId id) => ActiveBoons.TryGetValue(id, out int s) ? s : 0;

  public static FracturedRift Begin(RealmGame g, RiftMode mode, int? customSeed = null) {
   var go = new GameObject("FracturedRift");
   var rift = go.AddComponent<FracturedRift>();
   ActiveInstance = rift;
   rift.Setup(g, mode, customSeed);
   return rift;
  }

  void Setup(RealmGame g, RiftMode mode, int? customSeed) {
   Active = true;
   Mode = mode;
   Seed = customSeed ?? (mode == RiftMode.Daily ? DailySeed() : mode == RiftMode.Weekly ? WeeklySeed() : (int)(DateTime.UtcNow.Ticks & 0x7FFFFFFF));
   if (Seed <= 0) Seed = 424242;
   rng = new System.Random(Seed);
   Floor = 1;
   AwaitingBoonDraft = false;
   RunEnded = false;
   cashedOut = false;
   BankedShards = BankedEssence = BankedGold = BankedGems = KillsInRun = 0;
   RunElapsed = 0f;
   vampKillCounter = 0;
   ActiveBoons.Clear();

   var heroGo = new GameObject("Aster");
   heroGo.transform.SetParent(transform, false);
   heroGo.transform.position = SpawnPoint;
   g.Player = heroGo.AddComponent<Hero>();
   g.Checkpoint = SpawnPoint;
   g.Elapsed = 0f;
   g.Coins = g.Gems = g.Kills = g.DamageTaken = 0;

   BuildFloor(g);

   if (g.CameraRig) {
    g.CameraRig.Target = g.Player.transform;
    g.CameraRig.Snap();
   }
   g.Screen = GameScreen.Playing;
   Time.timeScale = 1f;
   g.Tell($"FRACTURED RIFT — FLOOR 1  (SEED {Seed})", 4.5f);
  }

  void BuildFloor(RealmGame g) {
   AwaitingBoonDraft = false;
   if (arenaRoot) {
    arenaRoot.gameObject.SetActive(false);
    Destroy(arenaRoot.gameObject);
   }
   g.Enemies.Clear();

   int guardianIdx = ((Floor / 3) - 1 + Mathf.Abs(Seed)) % GuardianKinds.Length;
   FloorRealm = IsBossFloor ? guardianIdx : Mathf.Abs(Seed + Floor * 5) % 6;
   g.Realm = FloorRealm;
   g.Level = Mathf.Clamp(Floor * 2 + 2, 1, Campaign.Chapters);

   var rootGo = new GameObject($"RiftFloor_{Floor}");
   rootGo.transform.SetParent(transform, false);
   arenaRoot = rootGo.transform;

   // Lighting & Atmosphere
   var sun = new GameObject("RiftSun").AddComponent<Light>();
   sun.transform.SetParent(arenaRoot, false);
   sun.type = LightType.Directional;
   sun.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
   sun.color = FloorRealm == 1 ? new Color(1f, 0.85f, 0.65f) : FloorRealm == 3 ? new Color(1f, 0.58f, 0.42f) : new Color(0.90f, 0.94f, 1f);
   sun.intensity = 1.2f;

   RenderSettings.fog = true;
   RenderSettings.fogColor = FogColors[FloorRealm];
   RenderSettings.fogDensity = 0.0085f;
   if (Camera.main) Camera.main.backgroundColor = FogColors[FloorRealm];

   // Circular 22m playable island deck with guaranteed solid BoxCollider
   var deck = Art.Shape("RiftDeck", PrimitiveType.Cylinder, new Vector3(0f, -0.4f, 0f), new Vector3(22f, 0.8f, 22f), DeckColors[FloorRealm], arenaRoot, false);
   var colHost = new GameObject("RiftWalkableDeck");
   colHost.transform.SetParent(arenaRoot, false);
   var col = colHost.AddComponent<BoxCollider>();
   col.center = new Vector3(0f, -0.5f, 0f);
   col.size = new Vector3(21f, 1.0f, 21f);

   // Perimeter pillars outside melee lane
   Color trim = RealmGame.Accents[FloorRealm];
   for (int i = 0; i < 6; i++) {
    float a = i * Mathf.PI / 3f + 0.35f;
    Vector3 pp = new Vector3(Mathf.Cos(a) * 9.8f, 1.4f, Mathf.Sin(a) * 9.8f);
    Art.Shape("RiftPillar_" + i, PrimitiveType.Cube, pp, new Vector3(0.9f, 2.8f, 0.9f), Color.Lerp(DeckColors[FloorRealm], trim, 0.28f), arenaRoot, true);
   }
   Physics.SyncTransforms();

   if (g.Player) {
    g.Player.Warp(SpawnPoint);
    g.Checkpoint = SpawnPoint;
   }

   // Spawn seeded wave or Realm Guardian
   if (IsBossFloor) {
    int bossKind = GuardianKinds[guardianIdx];
    SpawnRiftEnemy(new Vector3(0f, 0.1f, 5.5f), bossKind, true);
    int escortKind = MobPool[rng.Next(0, MobPool.Length)];
    SpawnRiftEnemy(new Vector3(-4.2f, 0.1f, 4.0f), escortKind, false);
    g.Tell($"FLOOR {Floor} GUARDIAN AWAKENS!", 4f);
   } else {
    int waveCount = Mathf.Clamp(2 + Floor / 2, 2, 6);
    for (int i = 0; i < waveCount; i++) {
     float ang = (-0.85f + (i / (float)Mathf.Max(1, waveCount - 1)) * 1.7f);
     float rad = 4.5f + (i % 2) * 2.5f;
     Vector3 ep = new Vector3(Mathf.Sin(ang) * rad, 0.1f, 2.0f + Mathf.Cos(ang) * (rad * 0.65f));
     int kind = MobPool[rng.Next(0, MobPool.Length)];
     SpawnRiftEnemy(ep, kind, false);
    }
   }

   string track = FloorRealm == 5 ? "astral_theme" : FloorRealm == 4 ? "stormveil_theme" : FloorRealm == 0 ? "verdant_theme" : FloorRealm == 1 ? "desert_exploration_theme" : FloorRealm == 2 ? "frozen_exploration_theme" : "emberfall_exploration_theme";
   if (g.Audio) g.Audio.SetTrack(track);
  }

  void SpawnRiftEnemy(Vector3 pos, int kind, bool boss) {
   var go = new GameObject($"RiftFoe_{kind}");
   go.transform.SetParent(arenaRoot, false);
   go.transform.position = pos;
   var e = go.AddComponent<Enemy>();
   e.Configure(kind, boss, Vector3.zero, new Vector2(18f, 18f));
   e.MaxHealth *= 1f + (Floor - 1) * 0.08f;
   e.Health = e.MaxHealth;
  }

  void Update() {
   var g = RealmGame.I;
   if (!Active || !g || g.Screen != GameScreen.Playing) return;
   if (g.Player && g.Player.transform.position.y < -6f && g.Player.Health > 0) {
    g.Player.Warp(SpawnPoint);
   }
   if (RunEnded || AwaitingBoonDraft) return;
   RunElapsed += Time.deltaTime;

   for (int i = 0; i < g.Enemies.Count; i++) {
    var e = g.Enemies[i];
    if (e && e.Health > 0) return;
   }
   CompleteCurrentFloor(g);
  }

  public void CompleteCurrentFloor(RealmGame g) {
   if (AwaitingBoonDraft || RunEnded) return;
   AwaitingBoonDraft = true;
   int mult = IsBossFloor ? 2 : 1;
   BankedShards += (2 + Floor) * mult;
   BankedEssence += Floor >= 3 ? (3 + Floor) * (IsBossFloor ? 2 : 1) : 0;
   BankedGold += 35 * Floor * mult;
   BankedGems += Floor % 2 == 0 || IsBossFloor ? 2 : 1;

   if (g && g.Save != null) {
    g.Save.NormalizeEndgame();
    g.Save.riftBestFloor = Mathf.Max(g.Save.riftBestFloor, Floor);
    if (Mode == RiftMode.Daily) {
     int stamp = DailyStamp();
     if (g.Save.riftDailyDayStamp != stamp) { g.Save.riftDailyDayStamp = stamp; g.Save.riftDailyBestFloor = 0; }
     g.Save.riftDailyBestFloor = Mathf.Max(g.Save.riftDailyBestFloor, Floor);
    } else if (Mode == RiftMode.Weekly) {
     int stamp = WeeklyStamp();
     if (g.Save.riftWeeklyWeekStamp != stamp) { g.Save.riftWeeklyWeekStamp = stamp; g.Save.riftWeeklyBestFloor = 0; }
     g.Save.riftWeeklyBestFloor = Mathf.Max(g.Save.riftWeeklyBestFloor, Floor);
    }
    if (Floor >= 3 && EndgameSystem.UnlockTrail(g.Save, RiftTrailId.AstralComet)) g.Tell("UNLOCKED TRAIL: Astral Comet!", 4f);
    if (Floor >= 6 && EndgameSystem.UnlockTrail(g.Save, RiftTrailId.SolarFlare)) g.Tell("UNLOCKED TRAIL: Solar Flare!", 4f);
    if (Floor >= 10 && EndgameSystem.UnlockTrail(g.Save, RiftTrailId.VoidPrism)) g.Tell("UNLOCKED TRAIL: Void Prism!", 4f);
    if (Floor >= 15 && EndgameSystem.UnlockTrail(g.Save, RiftTrailId.SovereignGold)) g.Tell("UNLOCKED TRAIL: Sovereign Gold!", 4f);
    g.Persist();
   }

   OfferBoons();
   if (g) g.Sound("complete");
  }

  void OfferBoons() {
   var draftRng = new System.Random(Seed + Floor * 97);
   var pool = new List<int>();
   for (int i = 0; i < Boons.Length; i++) pool.Add(i);
   for (int slot = 0; slot < 3; slot++) {
    int pickIdx = draftRng.Next(0, pool.Count);
    OfferedBoons[slot] = (RiftBoonId)pool[pickIdx];
    pool.RemoveAt(pickIdx);
   }
  }

  public void PickBoon(int choiceIndex) {
   if (!AwaitingBoonDraft || choiceIndex < 0 || choiceIndex >= 3) return;
   var g = RealmGame.I;
   RiftBoonId picked = OfferedBoons[choiceIndex];
   ActiveBoons[picked] = BoonStacks(picked) + 1;
   if (g && g.Player) {
    if (picked == RiftBoonId.TitanResolve) g.Player.MaxHealth += 2;
    g.Player.Health = Mathf.Min(g.Player.MaxHealth, g.Player.Health + (picked == RiftBoonId.TitanResolve ? 3 : 2));
    g.Player.Energy = 100f;
   }
   Floor++;
   if (g) {
    g.Sound("upgrade");
    BuildFloor(g);
    g.Tell($"BOON GRANTED: {Boons[(int)picked].Name}  —  FLOOR {Floor}", 4f);
   }
  }

  public void CashOutAndExit(RealmGame g, GameScreen next = GameScreen.Menu) {
   if (!cashedOut && g && g.Save != null) {
    cashedOut = true;
    g.Save.NormalizeEndgame();
    g.Save.realmShards += BankedShards;
    g.Save.sovereignEssence += BankedEssence;
    g.Save.coins += BankedGold;
    g.Save.gems += BankedGems;
    g.Persist();
   }
   Active = false;
   if (ActiveInstance == this) ActiveInstance = null;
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
   if (ActiveInstance == this) ActiveInstance = null;
  }

  // ---- Combat & Boon Static Hooks (fast no-op outside Fractured Rift) ----
  public static float DamageMultiplier(bool airHit) {
   var r = ActiveInstance;
   if (!r || !r.Active) return 1f;
   float m = 1f + r.BoonStacks(RiftBoonId.PrismaticFury) * 0.14f;
   if (airHit) m *= 1f + r.BoonStacks(RiftBoonId.Skybreaker) * 0.28f;
   return m;
  }

  public static float SpellCostMultiplier() {
   var r = ActiveInstance;
   if (!r || !r.Active) return 1f;
   int st = r.BoonStacks(RiftBoonId.AetherOverflow);
   return st > 0 ? Mathf.Pow(0.75f, st) : 1f;
  }

  public static float RegenMultiplier() {
   var r = ActiveInstance;
   if (!r || !r.Active) return 1f;
   int st = r.BoonStacks(RiftBoonId.AetherOverflow);
   return 1f + st * 0.55f;
  }

  public static void OnPerfectDodge(Hero hero, Vector3 source) {
   var r = ActiveInstance;
   var g = RealmGame.I;
   if (!r || !r.Active || !g || !hero) return;
   int pf = r.BoonStacks(RiftBoonId.PrismaticFury);
   if (pf > 0) hero.AddBurst(4f * pf);

   int st = r.BoonStacks(RiftBoonId.Stormstep);
   if (st <= 0) return;
   Vector3 c = hero.transform.position;
   Vfx.Play("ga_vfx_Lightning_02", c + Vector3.up * 0.6f, Quaternion.identity, 1.3f);
   Pulse.Create(c + Vector3.up * 0.3f, 5f, new Color(0.45f, 0.88f, 1f), 0.45f);
   DamageTip.Show(c + Vector3.up * 2.2f, "STORMSTEP!", new Color(0.45f, 0.88f, 1f));
   var snap = g.RentEnemySnapshot();
   try {
    for (int i = 0; i < snap.Count; i++) {
     var e = snap[i];
     if (!e || e.Health <= 0) continue;
     if (Vector3.Distance(c, e.transform.position) <= 5.2f)
      e.Hit(3.0f * st, 2, true, (e.transform.position - c).normalized);
    }
   } finally { g.ReturnEnemySnapshot(snap); }
  }

  public static void OnExecution(Hero hero) {
   var r = ActiveInstance;
   if (!r || !r.Active || !hero) return;
   int st = r.BoonStacks(RiftBoonId.ExecutionSurge);
   if (st <= 0) return;
   hero.AddBurst(35f * st);
   hero.Energy = Mathf.Min(100f, hero.Energy + 15f * st);
   DamageTip.Show(hero.transform.position + Vector3.up * 2.4f, $"EXECUTION SURGE +{35 * st}% BURST", new Color(1f, 0.85f, 0.3f));
  }

  public static void OnParry(Hero hero, Enemy foe) {
   var r = ActiveInstance;
   if (!r || !r.Active || !hero) return;
   int tr = r.BoonStacks(RiftBoonId.TitanResolve);
   if (tr > 0) {
    hero.Energy = Mathf.Min(100f, hero.Energy + 10f * tr);
    if (foe && foe.Health > 0) foe.PoiseHit(2.5f * tr);
   }
   int pf = r.BoonStacks(RiftBoonId.PrismaticFury);
   if (pf > 0) hero.AddBurst(5f * pf);
  }

  public static void OnGaleImpact(Vector3 center, Hero hero) {
   var r = ActiveInstance;
   var g = RealmGame.I;
   if (!r || !r.Active || !g) return;
   int st = r.BoonStacks(RiftBoonId.GaleVortex);
   if (st <= 0) return;
   Vector3 pullTarget = hero ? hero.transform.position + hero.transform.forward * 2.2f : center;
   Pulse.Create(center + Vector3.up * 0.4f, 6.2f, new Color(0.35f, 1f, 0.65f), 0.4f);
   DamageTip.Show(center + Vector3.up * 1.9f, "GALE VORTEX!", new Color(0.35f, 1f, 0.65f));
   var snap = g.RentEnemySnapshot();
   try {
    for (int i = 0; i < snap.Count; i++) {
     var e = snap[i];
     if (!e || e.Health <= 0 || e.Boss) continue;
     Vector3 d = pullTarget - e.transform.position; d.y = 0f;
     float dist = d.magnitude;
     if (dist > 0.6f && dist <= 7.0f) e.PushBack(d.normalized, Mathf.Min(dist - 0.5f, 3.2f * st), 0.25f);
    }
   } finally { g.ReturnEnemySnapshot(snap); }
  }

  public static void OnHeavyStrike(Vector3 hitPos, Hero hero) {
   var r = ActiveInstance;
   var g = RealmGame.I;
   if (!r || !r.Active || !g) return;
   int ec = r.BoonStacks(RiftBoonId.EmberCascade);
   int gs = r.BoonStacks(RiftBoonId.GlacialShatter);
   if (ec > 0) {
    Pulse.Create(hitPos + Vector3.up * 0.4f, 3.5f, new Color(1f, 0.45f, 0.12f), 0.35f);
    var snap = g.RentEnemySnapshot();
    try {
     for (int i = 0; i < snap.Count; i++) {
      var e = snap[i];
      if (!e || e.Health <= 0) continue;
      if (Vector3.Distance(hitPos, e.transform.position) <= 3.5f) {
       e.Hit(1.8f * ec, 0, true, (e.transform.position - hitPos).normalized);
       if (e.Health > 0) e.IgniteRelic();
      }
     }
    } finally { g.ReturnEnemySnapshot(snap); }
   }
   if (gs > 0) {
    var snap = g.RentEnemySnapshot();
    try {
     for (int i = 0; i < snap.Count; i++) {
      var e = snap[i];
      if (e && e.Health > 0 && e.Frozen && Vector3.Distance(hitPos, e.transform.position) <= 3.2f)
       e.Hit(2.4f * gs, 1, true, Vector3.zero);
     }
    } finally { g.ReturnEnemySnapshot(snap); }
   }
  }

  public static void OnEnemyKilled(Hero player) {
   var r = ActiveInstance;
   if (!r || !r.Active) return;
   r.KillsInRun++;
   if (!player) return;
   int ve = r.BoonStacks(RiftBoonId.VampiricEdge);
   if (ve > 0) {
    r.vampKillCounter++;
    int every = Mathf.Max(1, 3 - ve);
    if (r.vampKillCounter >= every) {
     r.vampKillCounter = 0;
     player.Health = Mathf.Min(player.MaxHealth, player.Health + 1);
    }
    player.Energy = Mathf.Min(100f, player.Energy + 10f * ve);
   }
  }

  public void DrawHUD(RealmGame g, GUIStyle titleC, GUIStyle smallC, GUIStyle tinyC) {
   if (!Active || !g) return;
   if (!AwaitingBoonDraft && GUI.Button(new Rect(1035, 78, 225, 36), "CASH OUT & EXIT RIFT", tinyC)) {
    CashOutAndExit(g, GameScreen.Menu);
    return;
   }

   // Active boons chips
   if (ActiveBoons.Count > 0) {
    float bx = 24f, by = 176f;
    foreach (var kv in ActiveBoons) {
     string label = $"{Boons[(int)kv.Key].Name} x{kv.Value}";
     GUI.color = new Color(0.05f, 0.09f, 0.16f, 0.82f);
     GUI.DrawTexture(new Rect(bx, by, 190, 24), Texture2D.whiteTexture);
     GUI.color = Boons[(int)kv.Key].Accent;
     GameLanguage.Label(new Rect(bx + 6, by + 2, 178, 20), label, tinyC);
     GUI.color = Color.white;
     by += 28f;
     if (by > 420f) break;
    }
   }

   // Boon Draft overlay
   if (AwaitingBoonDraft) {
    GUI.color = new Color(0.01f, 0.02f, 0.05f, 0.82f);
    GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
    GUI.color = new Color(0.04f, 0.07f, 0.14f, 0.96f);
    GUI.DrawTexture(new Rect(160, 110, 960, 490), Texture2D.whiteTexture);
    GUI.color = Color.white;
    GameLanguage.Label(new Rect(180, 130, 920, 40), $"FLOOR {Floor} CLEARED  —  CHOOSE A RIFT BOON", titleC);
    GameLanguage.Label(new Rect(180, 174, 920, 24), $"Banked Loot: {BankedShards} Shards • {BankedEssence} Essence • {BankedGold} Gold • {BankedGems} Gems", smallC);
    for (int i = 0; i < 3; i++) {
     var def = Boons[(int)OfferedBoons[i]];
     Rect cr = new Rect(195 + i * 305, 220, 280, 245);
     GUI.color = new Color(0.07f, 0.11f, 0.20f, 0.96f);
     GUI.DrawTexture(cr, Texture2D.whiteTexture);
     GUI.color = def.Accent;
     GUI.DrawTexture(new Rect(cr.x, cr.y, cr.width, 4), Texture2D.whiteTexture);
     GUI.color = Color.white;
     GameLanguage.Label(new Rect(cr.x + 14, cr.y + 22, cr.width - 28, 30), def.Name, smallC);
     int curStacks = BoonStacks(def.Id);
     if (curStacks > 0) GameLanguage.Label(new Rect(cr.x + 14, cr.y + 52, cr.width - 28, 20), $"RANK {curStacks} → {curStacks + 1}", tinyC);
     GameLanguage.Label(new Rect(cr.x + 14, cr.y + 84, cr.width - 28, 90), def.Summary, tinyC);
     if (GUI.Button(new Rect(cr.x + 28, cr.yMax - 54, cr.width - 56, 40), "CHOOSE BOON", smallC)) {
      PickBoon(i);
      return;
     }
    }
    if (GUI.Button(new Rect(440, 505, 400, 48), "CASH OUT & RETURN TO MENU", smallC)) {
     CashOutAndExit(g, GameScreen.Menu);
    }
   }
  }
 }
}
