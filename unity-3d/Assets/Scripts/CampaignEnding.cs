using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Real-time 3D Epilogue stage ("Heart Unbound"): six realm sky-bridges ignite around Aster & Lyra.
 public sealed class EpilogueStage : MonoBehaviour {
  public int BridgeCount { get; private set; }
  Transform heartCrystal;
  readonly List<LineRenderer> bridges = new List<LineRenderer>();
  readonly List<Transform> nodes = new List<Transform>();
  float startTime;

  public static EpilogueStage Build(RealmGame g) {
   var go = new GameObject("EpilogueStage");
   go.transform.position = new Vector3(0, 62f, 0);
   var stage = go.AddComponent<EpilogueStage>();
   stage.Setup(g);
   return stage;
  }

  void Setup(RealmGame g) {
   startTime = Time.unscaledTime;
   // Floating Astral Sanctuary dais
   var dais = AstralArt.Place("Terrace", transform, Vector3.zero, new Vector3(16f, 1f, 16f), false);
   if (!dais) Art.Shape("Epilogue dais", PrimitiveType.Cylinder, Vector3.down * .3f, new Vector3(14f, .6f, 14f), new Color(.14f, .16f, .28f), transform, false);

   // Aster & Lyra silhouettes
   var aster = CharacterVisual.Create(SkinCatalog.Get(g.Save.VisualSkinIndex).PrefabName, transform, 1.8f, new Color(.35f, .65f, .85f));
   if (aster) {
    aster.transform.localPosition = new Vector3(-1.3f, .05f, -1.6f);
    aster.transform.localRotation = Quaternion.Euler(0, 20f, 0);
   }
   var lyra = CharacterVisual.Create("Characters/StarOracle", transform, 1.9f, new Color(.65f, .72f, 1f));
   if (lyra) {
    lyra.transform.localPosition = new Vector3(1.3f, .05f, -1.4f);
    lyra.transform.localRotation = Quaternion.Euler(0, -24f, 0);
   }

   // The Unbound Heart floating above center
   var heartRoot = new GameObject("Unbound Heart");
   heartRoot.transform.SetParent(transform, false);
   heartRoot.transform.localPosition = Vector3.up * 2.2f;
   RelicArt.Gem(heartRoot.transform, new Color(1f, .84f, .35f));
   heartCrystal = heartRoot.transform;

   // Six realm piers & star-bridges radiating out in 60-degree steps
   for (int i = 0; i < 6; i++) {
    float ang = i * Mathf.PI / 3f;
    Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
    Vector3 pierPos = dir * 13.5f + Vector3.up * .4f;
    var pier = Art.Shape("Realm pier " + i, PrimitiveType.Cylinder, pierPos, new Vector3(2.2f, .8f, 2.2f), RealmGame.Accents[i], transform);
    if (pier) nodes.Add(pier.transform);
    var bGo = new GameObject("Realm SkyBridge " + i);
    bGo.transform.SetParent(transform, false);
    var lr = bGo.AddComponent<LineRenderer>();
    lr.useWorldSpace = true;
    lr.positionCount = 2;
    lr.SetPosition(0, transform.position + dir * 2.4f + Vector3.up * 1.4f);
    lr.SetPosition(1, transform.position + pierPos + Vector3.up * 1.1f);
    lr.startWidth = .38f;
    lr.endWidth = .22f;
    var mat = new Material(Shader.Find("Sprites/Default"));
    mat.color = RealmGame.Accents[i];
    lr.sharedMaterial = mat;
    lr.startColor = RealmGame.Accents[i];
    lr.endColor = Color.Lerp(RealmGame.Accents[i], Color.white, .45f);
    bridges.Add(lr);
   }
   BridgeCount = bridges.Count;

   if (Camera.main) {
    Camera.main.transform.position = transform.position + new Vector3(0f, 5.4f, -13.5f);
    Camera.main.transform.LookAt(transform.position + Vector3.up * 1.6f);
   }
  }

  void Update() {
   float elapsed = Time.unscaledTime - startTime;
   if (heartCrystal) {
    heartCrystal.localPosition = new Vector3(0f, 2.2f + Mathf.Sin(elapsed * 2.1f) * .22f, 0f);
    heartCrystal.Rotate(0f, 38f * Time.unscaledDeltaTime, 0f, Space.World);
   }
   for (int i = 0; i < bridges.Count; i++) {
    float reveal = Mathf.Clamp01((elapsed - i * .35f) * 1.4f);
    if (bridges[i]) {
     Color c = RealmGame.Accents[i];
     c.a = Mathf.Max(.2f, reveal);
     bridges[i].startColor = c;
     bridges[i].endColor = Color.Lerp(c, Color.white, .35f);
    }
   }
   if (Camera.main) {
    float ang = elapsed * .14f;
    Vector3 offset = new Vector3(Mathf.Sin(ang) * 14f, 5.4f + Mathf.Sin(elapsed * .4f) * .5f, -Mathf.Cos(ang) * 14f);
    Camera.main.transform.position = transform.position + offset;
    Camera.main.transform.LookAt(transform.position + Vector3.up * 1.6f);
   }
  }
 }

 public partial class RealmGame {
  bool showEnding, showCredits;
  EpilogueStage epilogueStage;
  public EpilogueStage ActiveEpilogue => epilogueStage;

  public void ShowEnding() {
   if (Save.stars.Length < 25 || Save.stars[24] <= 0) return;
   Save.NormalizeBuild();
   Save.campaignCompleted = true;
   ChronicleArchive.Unlock(this, 13, true);
   Persist();
   showEnding = true;
   showCredits = false;
   Screen = GameScreen.Complete;
   SetMusic("astral_theme");
   CleanupEpilogueStage();
   if (worldRoot) worldRoot.gameObject.SetActive(false);
   epilogueStage = EpilogueStage.Build(this);
  }

  public void CleanupEpilogueStage() {
   if (epilogueStage) {
    Destroy(epilogueStage.gameObject);
    epilogueStage = null;
   }
  }

  void EndingView() {
   if (showCredits) {
    Panel(240, 70, 800, 560);
    Text(280, 96, 720, 40, "THE HEART UNBOUND  —  CREDITS", titleC);
    Text(280, 160, 720, 290,
     "ASTRAL SANCTUM EDITION\n\n" +
     "Aster, Wayfarer of the Six Crossings  •  Player\n" +
     "Archivist Lyra  •  Keeper of the Chronicles\n" +
     "Six Realms Restored: Verdant Kingdom, Burning Dunes, Frozen Peaks,\n" +
     "Emberfall, Stormveil Expanse & Astral Ruins\n\n" +
     "Thank you for uniting the sky bridges and bringing light back to the Fracture.\n\n" +
     $"Bestiary Discovered: {Codex.Discovered(Save)}/{Codex.Kinds}   •   Chronicles: {ChronicleArchive.Discovered(Save)}/{ChronicleArchive.Count}\n" +
     $"Campaign Stars: {TotalStars()}/{Campaign.Stars}   •   Weapons: {Save.weapons.Count}/{WeaponCatalog.MaxId + 1}", smallC);
    if (MenuButton(new Rect(490, 535, 300, 50), "BACK TO EPILOGUE", primary: true)) showCredits = false;
    return;
   }

   // Lower-third cinematic overlay so the 3D Epilogue stage shines behind the story panel
   Panel(140, 412, 1000, 286);
   Text(180, 426, 920, 36, "The Heart Unbound  •  Ascended Mode & Boss Rush Ready", titleC);
   Text(180, 468, 920, 98,
    "The six fractured sky bridges ignite in unison as the Unbound Heart settles above the Astral Sanctum.\n" +
    "LYRA: \"Every realm breathes beneath one open sky again. Rest in our Sanctum—or test your mastery in Ascended trials ahead.\"", smallC);
   if (MenuButton(new Rect(180, 580, 220, 48), "3D SANCTUM", iconSanctuary, primary: true, smallBtn: true, st: tinyC)) {
    showEnding = false; CleanupEpilogueStage(); EnterSanctumHub();
   }
   if (MenuButton(new Rect(416, 580, 220, 48), "REALM ATLAS", iconAtlas, smallBtn: true, st: tinyC)) {
    showEnding = false; CleanupEpilogueStage(); Screen = GameScreen.Map; atlasPage = 1;
   }
   if (MenuButton(new Rect(652, 580, 210, 48), "CREDITS", smallBtn: true, st: tinyC)) {
    showCredits = true; Sound("power_select");
   }
   if (MenuButton(new Rect(878, 580, 220, 48), "SANCTUARY MENU", smallBtn: true, st: tinyC)) {
    showEnding = false; CleanupEpilogueStage(); Screen = GameScreen.Settings;
   }
  }
 }
}
