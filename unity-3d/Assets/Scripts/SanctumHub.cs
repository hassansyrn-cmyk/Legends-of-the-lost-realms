using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Live DPS, Poise Break, Elemental Reaction & Sparring trainer attached to the Sanctum Training Golem.
 public sealed class TrainingGolem : MonoBehaviour {
  Enemy enemy;
  float lastHp = 9999f;
  float windowStart = -1f, windowDmg;
  int lastBreaks, lastReactions;

  public bool Sparring { get; set; }
  public float TotalDamage { get; private set; }
  public float PeakHit { get; private set; }
  public float Dps { get; private set; }
  public int Hits { get; private set; }
  public int Breaks { get; private set; }
  public int Reactions { get; private set; }

  public void ResetStats() {
   TotalDamage = PeakHit = Dps = windowDmg = 0f;
   Hits = Breaks = Reactions = 0;
   windowStart = -1f;
   if (enemy) {
    lastBreaks = Enemy.Breaks;
    lastReactions = Enemy.ReactionCount;
    enemy.Health = enemy.MaxHealth = 9999f;
    lastHp = 9999f;
   }
  }

  void Awake() {
   enemy = GetComponent<Enemy>();
   if (enemy) {
    enemy.Health = enemy.MaxHealth = 9999f;
    lastHp = 9999f;
    lastBreaks = Enemy.Breaks;
    lastReactions = Enemy.ReactionCount;
   }
  }

  void LateUpdate() {
   if (!enemy) return;
   float now = Time.unscaledTime;
   if (enemy.Health < lastHp) {
    float dealt = lastHp - enemy.Health;
    Hits++;
    TotalDamage += dealt;
    if (dealt > PeakHit) PeakHit = dealt;
    if (windowStart < 0f || now - windowStart > 4.5f) {
     windowStart = now;
     windowDmg = dealt;
    } else {
     windowDmg += dealt;
    }
    Dps = windowDmg / Mathf.Max(.5f, now - windowStart);
   }
   if (Enemy.Breaks > lastBreaks) {
    Breaks += Enemy.Breaks - lastBreaks;
    lastBreaks = Enemy.Breaks;
   }
   if (Enemy.ReactionCount > lastReactions) {
    Reactions += Enemy.ReactionCount - lastReactions;
    lastReactions = Enemy.ReactionCount;
   }
   enemy.Health = enemy.MaxHealth = 9999f;
   lastHp = 9999f;
   if (!Sparring && !enemy.Broken) enemy.Stun(.5f);
  }
 }

 // Playable 3D Astral Sanctum Hub: walkable home island with Lyra NPC, Training Golem, Forge, Wardrobe & Hall of Trophies.
 public sealed class SanctumHub : MonoBehaviour {
  public bool Active { get; private set; }
  public Transform LyraTransform { get; private set; }
  public TrainingGolem Golem { get; private set; }
  public Vector3 SpawnPoint => new Vector3(0f, .08f, -6f);

  static readonly Vector3 OrreryPos = new Vector3(0f, .05f, 0f);
  static readonly Vector3 LyraPos = new Vector3(-7.5f, .05f, 5.5f);
  static readonly Vector3 GolemPos = new Vector3(7.5f, .08f, 5.5f);
  static readonly Vector3 ForgePos = new Vector3(-7.8f, .05f, -5.2f);
  static readonly Vector3 TrophyPos = new Vector3(7.8f, .05f, -5.2f);
  static readonly Vector3 RiftPos = new Vector3(0f, .05f, 8.8f);

  public static SanctumHub Build(RealmGame g) {
   var go = new GameObject("SanctumHub");
   var hub = go.AddComponent<SanctumHub>();
   hub.Setup(g);
   return hub;
  }

  public string LyraGreeting(Progress s) {
   int cleared = 0;
   if (s != null && s.stars != null) for (int i = 0; i < s.stars.Length; i++) if (s.stars[i] > 0) cleared++;
   if (s != null && s.campaignCompleted) return "All six crossings shine again, Aster. Use the Training Courtyard or inspect any Chronicle you recovered along the way.";
   if (cleared >= 20) return "The Fracture awaits atop the Astral Reach. Balance your Relics and Aspect Sets before confronting the Keeper.";
   if (cleared >= 15) return "Stormveil's copper conductors hold the key to higher realms. Tempering your favorite blade to +5 will serve you well.";
   if (cleared >= 1) return "The Astral Sanctum stands steady between realms. Speak to me anytime for your Wayfinder commission or discovered Chronicles.";
   return "Welcome home, Aster. Test your combos on the Training Golem, forge runes, or step to the Celestial Orrery to launch a chapter.";
  }

  void Setup(RealmGame g) {
   Active = true;
   var sun = new GameObject("Sanctum sunlight").AddComponent<Light>();
   sun.transform.SetParent(transform, false);
   sun.type = LightType.Directional;
   sun.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
   sun.color = new Color(.92f, .88f, 1f);
   sun.intensity = 1.15f;

   RenderSettings.fog = true;
   RenderSettings.fogColor = new Color(.16f, .12f, .24f);
   RenderSettings.fogDensity = .0075f;
   if (Camera.main) {
    Camera.main.backgroundColor = RenderSettings.fogColor;
   }

   // Main Sanctum terrace + guaranteed flat walkable deck collider
   var deckModel = AstralArt.Place("Terrace", transform, Vector3.zero, new Vector3(28f, 1f, 28f), false);
   if (!deckModel) Art.Shape("Sanctum deck", PrimitiveType.Cylinder, Vector3.down * .3f, new Vector3(28f, .6f, 28f), new Color(.15f, .17f, .28f), transform, false);
   var colHost = new GameObject("Sanctum WalkableDeck");
   colHost.transform.SetParent(transform, false);
   var deckCol = colHost.AddComponent<BoxCollider>();
   deckCol.center = new Vector3(0f, -.25f, 0f);
   deckCol.size = new Vector3(26f, .5f, 26f);
   Physics.SyncTransforms();

   // Central Celestial Orrery (Atlas portal)
   var orrery = AstralArt.Place("Orrery", transform, OrreryPos, Vector3.one * 2.2f, false);
   if (!orrery) Art.Shape("Orrery", PrimitiveType.Sphere, OrreryPos + Vector3.up * 1.4f, Vector3.one * 1.6f, new Color(.7f, .55f, 1f), transform);
   HubLabel(OrreryPos + Vector3.up * 2.7f, "CELESTIAL ORRERY  •  ATLAS", new Color(.82f, .72f, 1f));

   // Archivist Lyra NPC
   var lyraGo = new GameObject("Archivist Lyra");
   lyraGo.transform.SetParent(transform, false);
   lyraGo.transform.position = LyraPos;
   var lyraVis = CharacterVisual.Create("Characters/StarOracle", lyraGo.transform, 1.9f, new Color(.65f, .78f, 1f));
   if (!lyraVis) Art.Shape("Lyra body", PrimitiveType.Capsule, Vector3.up * .95f, new Vector3(.65f, .95f, .65f), new Color(.65f, .78f, 1f), lyraGo.transform);
   LyraTransform = lyraGo.transform;
   HubLabel(LyraPos + Vector3.up * 2.35f, "ARCHIVIST LYRA  •  CHRONICLES", new Color(1f, .86f, .45f));

   // Blacksmith Forge & Wardrobe Station
   var forge = AstralArt.Place("WardFocus", transform, ForgePos, Vector3.one * 1.3f, false);
   if (!forge) Art.Shape("Forge anvil", PrimitiveType.Cube, ForgePos + Vector3.up * .55f, new Vector3(1.4f, 1.1f, 1f), new Color(1f, .48f, .18f), transform);
   HubLabel(ForgePos + Vector3.up * 2.15f, "BLACKSMITH FORGE & WARDROBE", new Color(1f, .62f, .28f));

   // Hall of Trophies Pedestals
   int trophies = (g.Save != null && g.Save.relics != null ? g.Save.relics.Count : 0) + (g.Save != null ? g.Save.bossKills : 0);
   var plinth = Art.Shape("Trophy Plinth", PrimitiveType.Cylinder, TrophyPos + Vector3.up * .35f, new Vector3(2.4f, .7f, 2.4f), new Color(.22f, .24f, .34f), transform, true);
   var crown = new GameObject("Trophy Crystal");
   crown.transform.SetParent(transform, false);
   crown.transform.position = TrophyPos + Vector3.up * 1.15f;
   RelicArt.Gem(crown.transform, trophies > 0 ? new Color(1f, .84f, .32f) : new Color(.45f, .52f, .68f));
   HubLabel(TrophyPos + Vector3.up * 2.25f, $"HALL OF TROPHIES  ({g.Save.relics.Count}/20 RELICS)", new Color(1f, .88f, .4f));

   // Training Courtyard & Live Training Golem
   var golemObj = new GameObject("Training Golem");
   golemObj.transform.SetParent(transform, false);
   golemObj.transform.position = GolemPos;
   var foe = golemObj.AddComponent<Enemy>();
   foe.Configure(19, false, GolemPos, new Vector2(10f, 10f));
   foe.Affix = 0;
   foe.DisplayName = "TRAINING GOLEM";
   Golem = golemObj.AddComponent<TrainingGolem>();
   HubLabel(GolemPos + Vector3.up * 2.45f, "TRAINING GOLEM", new Color(.4f, .92f, 1f));

   // Fractured Spire Portal (Phase 6 Endgame Hub)
   Art.Shape("Rift Spire Plinth", PrimitiveType.Cylinder, RiftPos + Vector3.up * .25f, new Vector3(2.2f, .5f, 2.2f), new Color(.16f, .14f, .28f), transform, true);
   var riftCrystal = new GameObject("Rift Spire Crystal");
   riftCrystal.transform.SetParent(transform, false);
   riftCrystal.transform.position = RiftPos + Vector3.up * 1.35f;
   RelicArt.Gem(riftCrystal.transform, new Color(.78f, .46f, 1f));
   HubLabel(RiftPos + Vector3.up * 2.55f, "FRACTURED RIFT  •  PANTHEON", new Color(.84f, .58f, 1f));
  }

  void HubLabel(Vector3 pos, string text, Color col) {
   var go = new GameObject("Hub Label");
   go.transform.SetParent(transform, false);
   go.transform.position = pos;
   var tm = go.AddComponent<TextMesh>();
   LocalizedWorldText.Set(tm, text);
   tm.fontSize = 36;
   tm.characterSize = .034f;
   tm.anchor = TextAnchor.MiddleCenter;
   tm.color = col;
   var font = Resources.Load<Font>("UI/Fonts/Cinzel-Bold");
   if (font) {
    tm.font = font;
    go.GetComponent<Renderer>().sharedMaterial = font.material;
   }
   go.AddComponent<ExpansionBillboard>();
  }

  void Update() {
   var g = RealmGame.I;
   if (!Active || !g || !g.Player || g.Screen != GameScreen.Playing) return;
   if (LyraTransform) {
    Vector3 to = g.Player.transform.position - LyraTransform.position;
    to.y = 0f;
    if (to.sqrMagnitude > .05f) LyraTransform.rotation = Quaternion.Slerp(LyraTransform.rotation, Quaternion.LookRotation(to.normalized), Time.deltaTime * 4f);
   }
   // Keep player safely inside Sanctum platform bounds
   Vector3 p = g.Player.transform.position;
   if (p.y < -4f) g.Player.Warp(SpawnPoint);
  }

  public void DrawHUD(RealmGame g, GUIStyle small, GUIStyle tiny, Color gold, Color blue) {
   if (!Active || !g || !g.Player || g.Screen != GameScreen.Playing) return;

   // Top quick-bar preserving 1-tap mobile convenience
   float bx = 418f, bw = 98f;
   (string label, System.Action act)[] nav = {
    ("BLESSINGS", () => g.ExitSanctumHub(GameScreen.Settings)),
    ("FORGE", () => g.OpenBuild(3)),
    ("MASTERY", () => g.OpenBuild(0)),
    ("WARDROBE", () => { g.Pause(); g.OpenWardrobeFromHub(); }),
    ("CHRONICLE", () => { g.Pause(); g.OpenChronicleFromHub(); }),
    ("RIFT", () => { g.Pause(); g.OpenEndgame(0); }),
    ("ATLAS", () => { g.ExitSanctumHub(GameScreen.Map); }),
    ("MENU", () => { g.ExitSanctumHub(GameScreen.Menu); })
   };
   for (int i = 0; i < nav.Length; i++) {
    Rect r = new Rect(bx + i * (bw + 5f), 14f, bw, 36f);
    GUI.color = new Color(.05f, .09f, .16f, .92f);
    GUI.DrawTexture(r, Texture2D.whiteTexture);
    GUI.color = i == 7 ? new Color(.9f, .45f, .35f) : i == 5 ? new Color(.78f, .48f, 1f) : gold;
    GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), Texture2D.whiteTexture);
    GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), Texture2D.whiteTexture);
    GUI.color = Color.white;
    if (GUI.Button(r, nav[i].label, small)) nav[i].act();
   }

   // Training Golem Telemetry panel on right
   if (Golem) {
    Rect card = new Rect(978, 126, 280, 174);
    GUI.color = new Color(.03f, .06f, .11f, .88f);
    GUI.DrawTexture(card, Texture2D.whiteTexture);
    GUI.color = blue;
    GUI.DrawTexture(new Rect(card.x, card.y, card.width, 2f), Texture2D.whiteTexture);
    GUI.color = Color.white;
    GUIStyle hdr = new GUIStyle(small) { alignment = TextAnchor.UpperLeft };
    hdr.normal.textColor = gold;
    GameLanguage.Label(new Rect(card.x + 12, card.y + 8, 256, 22), "TRAINING COURTYARD", hdr);
    GUIStyle info = new GUIStyle(tiny) { alignment = TextAnchor.UpperLeft, wordWrap = true };
    info.normal.textColor = new Color(.9f, .93f, .98f);
    GameLanguage.Label(new Rect(card.x + 12, card.y + 32, 256, 94),
     $"DPS: {Golem.Dps:0.0}   •   Peak Hit: {Golem.PeakHit:0.0}\n" +
     $"Total DMG: {Golem.TotalDamage:0.0}  ({Golem.Hits} hits)\n" +
     $"Poise Breaks: {Golem.Breaks}   •   Reactions: {Golem.Reactions}\n" +
     $"Spar Mode: {(Golem.Sparring ? "ACTIVE (Strikes Back)" : "PASSIVE")}", info);
    if (GUI.Button(new Rect(card.x + 12, card.y + 132, 140, 32), Golem.Sparring ? "SPAR: ON" : "SPAR: OFF", tiny)) {
     Golem.Sparring = !Golem.Sparring;
     g.Sound("power_select");
    }
    if (GUI.Button(new Rect(card.x + 160, card.y + 132, 108, 32), "RESET", tiny)) {
     Golem.ResetStats();
     g.Sound("power_select");
    }
   }

   // Proximity action prompt
   Vector3 hp = g.Player.transform.position;
   if (Vector3.Distance(hp, LyraPos) < 3.4f) {
    if (GUI.Button(new Rect(490, 496, 300, 40), "SPEAK WITH LYRA", small)) {
     DialogueCard.Show("Archivist Lyra", LyraGreeting(g.Save), "ASTRAL SANCTUM", 6.5f);
     g.Sound("power_select");
    }
   } else if (Vector3.Distance(hp, ForgePos) < 3.4f) {
    if (GUI.Button(new Rect(490, 496, 300, 40), "OPEN BLACKSMITH FORGE", small)) g.OpenBuild(3);
   } else if (Vector3.Distance(hp, RiftPos) < 3.6f) {
    if (GUI.Button(new Rect(470, 496, 340, 40), "ENTER FRACTURED RIFT / PANTHEON", small)) { g.Pause(); g.OpenEndgame(0); }
   } else if (Vector3.Distance(hp, OrreryPos) < 3.4f) {
    if (GUI.Button(new Rect(490, 496, 300, 40), "OPEN REALM ATLAS", small)) g.ExitSanctumHub(GameScreen.Map);
   }
  }
 }

 public partial class RealmGame {
  public SanctumHub Hub { get; private set; }
  public bool InSanctumHub => Hub && Hub.Active;

  public void EnterSanctumHub() {
   Save.NormalizeBuild();
   Save.NormalizeForge();
   CleanupEpilogueStage();
   if (worldRoot) {
    worldRoot.gameObject.SetActive(false);
    Destroy(worldRoot.gameObject);
    worldRoot = null;
   }
   World = null;
   Adventure = null;
   Storm = null;
   Astral = null;
   Crypt = null;
   Enemies.Clear();
   if (Hub) Destroy(Hub.gameObject);
   Hub = SanctumHub.Build(this);
   var hero = new GameObject("Aster");
   hero.transform.SetParent(Hub.transform, false);
   hero.transform.position = Hub.SpawnPoint;
   Player = hero.AddComponent<Hero>();
   Checkpoint = Hub.SpawnPoint;
   Elapsed = 0f;
   if (CameraRig) {
    CameraRig.Target = Player.transform;
    CameraRig.Snap();
   }
   Screen = GameScreen.Playing;
   Time.timeScale = 1f;
   showBuild = showArsenal = showSkins = showVault = showCodex = showAchievements = showEnding = false;
   SetMusic("astral_theme");
   DialogueCard.Show("Archivist Lyra", Hub.LyraGreeting(Save), "ASTRAL SANCTUM", 6f);
  }

  public void ExitSanctumHub(GameScreen nextScreen = GameScreen.Menu) {
   if (Hub) {
    Destroy(Hub.gameObject);
    Hub = null;
   }
   Player = null;
   Enemies.Clear();
   DialogueCard.Dismiss();
   if (nextScreen != GameScreen.Playing) {
    Screen = nextScreen;
    Time.timeScale = 1f;
   }
  }

  public void OpenWardrobeFromHub() {
   showSkins = true;
   skinPage = Save.equippedSkin / 5;
   skinReturn = GameScreen.Paused;
   Sound("power_select");
  }

  public void OpenChronicleFromHub() {
   showCodex = true;
   codexTab = 1;
   codexPage = 0;
   codexReturn = GameScreen.Paused;
   Sound("power_select");
  }
 }
}
