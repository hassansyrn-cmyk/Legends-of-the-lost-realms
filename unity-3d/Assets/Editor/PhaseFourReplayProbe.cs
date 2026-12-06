using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostRealms {
 [InitializeOnLoad]
 static class PhaseFourReplayProbe {
  const string Session = "LostRealms.PhaseFourReplayProbe";
  const string Log = "Logs/phase4-replay.txt";
  const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
  const int Chapter = 12;
  const int SampleFrames = 240;
  static readonly MethodInfo Parry = typeof(Hero).GetMethod("Parry", Private);
  static readonly MethodInfo Attack = typeof(Hero).GetMethod("Attack", Private);
  static readonly MethodInfo Tactic = typeof(RealmGame).GetMethod("ReplayTactic", BindingFlags.Static | BindingFlags.NonPublic);
  static int step, parries, startFrame, spins;
  static float health, poise, parryReadyAt;
  static double deadline, next;
  static int previousFrameRate, previousVsync;
  static bool profiling;
  static bool previousArabic, setup;
  static Enemy guard;
  static TeleportGateController portal;
  static EditorWindow gameView;
  static ProfilerRecorder mainThread, batches, particles;

  static PhaseFourReplayProbe() {
   if (SessionState.GetBool(Session, false)) EditorApplication.update += Tick;
  }

  public static void RunBatch() => Run();

  [MenuItem("Lost Realms/Probes/Phase 4 Replay")]
  static void Run() {
   if (EditorApplication.isPlayingOrWillChangePlaymode) return;
   Directory.CreateDirectory("Logs");
   File.WriteAllText(Log, "Phase 4 / Brimstone Rampart / disposable progress\n");
   if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/Main.unity")
    EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
   step = parries = 0;
   deadline = next = 0;
   setup = false;
   profiling = false;
   SessionState.SetBool(Session, true);
   EditorApplication.update -= Tick;
   EditorApplication.update += Tick;
   EditorApplication.EnterPlaymode();
  }

  static void Tick() {
   var game = RealmGame.I;
   if (!EditorApplication.isPlaying || !game) return;
   var now = EditorApplication.timeSinceStartup;
   if (deadline == 0) deadline = now + 150;
   if (now > deadline) { Finish("FAIL timed out at step " + step); return; }
   if (gameView) gameView.Repaint();
   if (now < next) return;
   try { Verify(game); }
   catch (Exception ex) { Finish($"FAIL step {step}: {ex.GetBaseException().Message}"); }
  }

  static void Verify(RealmGame game) {
   var save = game.Save;
   switch (step) {
    case 0:
     Setup(game);
     Load(game, 0);
     game.Pause();
     game.OpenBuild(4);
     Advance(.65);
     break;
    case 1:
     ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/phase4-loadouts.png"));
     Advance(.35);
     break;
    case 2:
     game.Resume();
     StageGuard(game);
     game.Trial.Begin();
     Advance(.6);
     break;
    case 3:
     if (game.Elapsed < parryReadyAt) return;
     Check(game.Player.Grounded, "Aster is grounded for the counter drill");
     game.Player.Energy = 0;
     Parry.Invoke(game.Player, null);
     int goldBeforeParry = game.Coins;
     int gemsBeforeParry = game.Gems;
     Check(!game.Player.Damage(1, guard.transform.position) && game.Player.CounterReady &&
      game.Trial.Count == parries + 1 && game.Player.Energy >= 33,
      $"Blade parry {parries + 1} opens riposte, advances trial and restores Dawn Sigil Energy");
     parryReadyAt = game.Elapsed + .56f;
     if (++parries < 3) return;
     Check(game.Trial.Completed && game.Coins - goldBeforeParry == game.Trial.GoldReward &&
      game.Gems - gemsBeforeParry == 2 && !save.relics.Contains(2),
      $"Trial accrues currency and reserves the relic for chapter clear (gold +{game.Coins - goldBeforeParry}, gems +{game.Gems - gemsBeforeParry})");
     health = guard.Health;
     // A charged blade strike uses the riposte window even when the parries open an execution.
     Attack.Invoke(game.Player, new object[] { true });
     Advance(.4);
     break;
    case 4:
     if (game.Player.PendingStrikes > 0) return;
     Check(!game.Player.CounterReady, $"Blade attack consumes the riposte window (V2 active: {game.Player.CombatV2Active})");
     Check(guard.Health < health, $"Blade riposte damages the authored rampart guard ({health:F2} to {guard.Health:F2} HP)");
     int goldBeforeRetry = game.Coins;
     int gemsBeforeRetry = game.Gems;
     game.Trial.PerfectDefense();
     Check(game.Coins == goldBeforeRetry && game.Gems == gemsBeforeRetry, "Extra defense cannot pay the same trial twice");
     game.ActivateCheckpoint(game.World.Route[9]);
     game.Respawn();
     Check(game.Trial.Completed && !save.relics.Contains(2) && game.Coins == goldBeforeRetry && game.Gems == gemsBeforeRetry,
      "Checkpoint retry retains trial progress and currency without banking the relic");
     PrepareExit(game);
     Advance();
     break;
    case 5:
    case 10:
     if (portal.State != GateState.Active) return;
     game.Player.Warp(portal.transform.position + Vector3.up * .6f);
     Advance();
     break;
    case 6:
     if (game.Screen != GameScreen.Complete) return;
     Check(save.stars[Chapter - 1] > 0 && game.Trial.RelicBanked && save.relics.Count(id => id == 2) == 1 &&
      save.coins >= game.Trial.GoldReward && save.gems >= 2, "Live portal banks Duelist Knot and trial currency with the chapter clear");
     var restored = JsonUtility.FromJson<Progress>(JsonUtility.ToJson(save));
     Campaign.Normalize(restored);
     Check(restored.relics.Count(id => id == 2) == 1 && restored.loadouts[0].relicA == 0 &&
      restored.loadouts[1].relicA == 1, "Relic and both saved builds survive a Progress JSON round trip");
     Load(game, 1);
     StageGuard(game);
     Advance(.6);
     break;
    case 7:
     health = guard.Health;
     poise = guard.Poise;
     spins = Hero.ChargedSpins;
     Attack.Invoke(game.Player, new object[] { true });
     Advance(.35);
     break;
    case 8:
     if (game.Player.PendingStrikes > 0) return;
     Check(Hero.ChargedSpins > spins && guard.Health < health && (guard.Poise < poise || guard.Health <= 0),
      $"Ember Heavy spin damages the same authored guard ({health:F2} to {guard.Health:F2} HP, {poise:F2} to {guard.Poise:F2} poise)");
     game.Trial.Begin();
     int replayGold = game.Coins;
     int replayGems = game.Gems;
     for (int i = 0; i < game.Trial.Goal; i++) game.Trial.PerfectDefense();
     Check(game.Trial.Completed && game.Coins == replayGold + game.Trial.GoldReward && game.Gems == replayGems + 2,
      "Replay can earn the trial currency again");
     PrepareExit(game);
     step = 10;
     break;
    case 11:
     if (game.Screen != GameScreen.Complete) return;
     Check(!game.Trial.RelicBanked && save.relics.Count(id => id == 2) == 1, "Replay through the live portal leaves exactly one Duelist Knot");
     UnityEngine.Random.InitState(120025 + Chapter);
     Load(game, 1);
     game.CameraRig.Yaw = 330.02f;
     game.Player.Warp(new Vector3(2.5f, 2.36f, 64.9f));
     game.Player.enabled = false;
     typeof(Hero).GetField("immuneUntil", Private).SetValue(game.Player, float.MaxValue);
     previousFrameRate = Application.targetFrameRate;
     previousVsync = QualitySettings.vSyncCount;
     profiling = true;
     Application.targetFrameRate = -1;
     QualitySettings.vSyncCount = 0;
     startFrame = Time.frameCount;
     Advance();
     break;
    case 12:
     if (Time.frameCount - startFrame < 60) return;
     CheckBudgets();
     startFrame = Time.frameCount;
     Advance();
     break;
    case 13:
     if (Time.frameCount - startFrame < 120) return;
     mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", SampleFrames);
     batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", SampleFrames);
     particles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Particle Count", SampleFrames);
     startFrame = Time.frameCount;
     Write($"Dense live encounter / {Screen.width}x{Screen.height} / {QualitySettings.names[QualitySettings.GetQualityLevel()]} / {SystemInfo.graphicsDeviceType} / {game.Enemies.Count(e => e && e.Health > 0 && e.enabled)} enabled enemies in chapter");
     Advance();
     break;
    case 14:
     if (Time.frameCount - startFrame < SampleFrames) return;
     Summarize(mainThread, "Main thread", 1e6, "ms");
     Summarize(batches, "Batches", 1, "");
     Summarize(particles, "Render particle counter", 1, "");
     Finish("PASS Phase 4 replay Editor verification");
     break;
   }
  }

  static void Setup(RealmGame game) {
   previousArabic = GameLanguage.IsArabic;
   setup = true;
   GameLanguage.SetArabic(false, false);
   typeof(RealmGame).GetField("developerOriginalSave", Private).SetValue(game, game.Save);
   var save = new Progress { equippedWeapon = (int)WeaponId.SwordShort };
   game.Save = save;
   Campaign.Normalize(save);
   save.weapons.Add((int)WeaponId.SwordShort);
   save.weapons.Add((int)WeaponId.AxeIron);
   save.relics.Add(0);
   save.relics.Add(1);
   save.stars[1] = 1;
   save.masteryChoices[0] = 1;
   save.masteryXp[1] = 160;
   save.masteryTier2[1] = 1;
   BuildProgression.Equip(save, 0, 0);
   BuildProgression.SaveLoadout(save, 0, "Counter Blade");
   save.equippedWeapon = (int)WeaponId.AxeIron;
   BuildProgression.Equip(save, 1, 0);
   BuildProgression.SaveLoadout(save, 1, "Ember Heavy");
   var blade = (string)Tactic.Invoke(null, new object[] { save, save.loadouts[0].weapon, 0, -1, -1, -1 });
   var heavy = (string)Tactic.Invoke(null, new object[] { save, save.loadouts[1].weapon, 1, -1, -1, -1 });
   Check(blade.Contains("riposte") && heavy.Contains("ignite"), "Saved builds describe distinct tactics using equipped relics and Mastery");
   gameView = Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w => w.GetType().Name == "GameView");
  }

  static void Load(RealmGame game, int preset) {
   game.LoadLevel(Chapter);
   typeof(CampaignPacing).GetProperty("Current").SetValue(game.Pacing, null);
   Check(BuildProgression.ApplyLoadout(game, preset) &&
    game.Save.equippedWeapon == game.Save.loadouts[preset].weapon && game.Save.relicA == preset,
    $"Applied saved build {game.Save.loadouts[preset].name}");
  }

  static void StageGuard(RealmGame game) {
   foreach (var enemy in game.Enemies) if (enemy) enemy.enabled = false;
   guard = game.Adventure.Nodes[0].Guards.First(e => e && e.Health > 0);
   var arena = ChapterLayout.IslandOf(guard.transform, game.World.transform);
   var forward = Vector3.ProjectOnPlane(arena.position - guard.transform.position, Vector3.up).normalized;
   if (forward.sqrMagnitude < .01f) forward = Vector3.back;
   foreach (var angle in new[] { 0, 45, -45, 90, -90, 180 }) {
    var position = guard.transform.position + Quaternion.AngleAxis(angle, Vector3.up) * forward * 1.65f;
    if (!ChapterLayout.Supported(arena, null, new Bounds(position, new Vector3(.55f, .1f, .55f)), out float y)) continue;
    position.y = y + .1f;
    if (Physics.CheckSphere(position + Vector3.up * .68f, .32f, ~0, QueryTriggerInteraction.Ignore)) continue;
    game.Player.Warp(position);
    var heading = Vector3.ProjectOnPlane(guard.transform.position - position, Vector3.up);
    game.Player.transform.rotation = Quaternion.LookRotation(heading);
    game.CameraRig.Yaw = game.Player.transform.eulerAngles.y;
    return;
   }
   throw new InvalidOperationException("No supported approach to the rampart guard");
  }

  static void PrepareExit(RealmGame game) {
   foreach (var enemy in game.Enemies) if (enemy) { enemy.enabled = false; enemy.Health = 0; }
   foreach (var node in game.Adventure.Nodes) {
    game.Adventure.Complete(node);
    if (node.Completed) continue;
    foreach (var enemy in node.Guards) if (enemy) { enemy.enabled = false; enemy.Health = 0; }
    game.Adventure.Complete(node);
   }
   portal = game.World.GetComponentInChildren<TeleportGateController>();
   Check(portal && game.GateOpen(), "Rampart completion fixture allows a live portal clear");
  }

  static void CheckBudgets() {
   bool compact = Application.isMobilePlatform || QualitySettings.GetQualityLevel() <= 1;
   var near = Camera.main.transform.position + Camera.main.transform.forward * 8;
   var far = Camera.main.transform.position + Camera.main.transform.forward * 75;
   const string key = "ga_vfx_Sparks_01";
   bool farCulled = !Vfx.PlayAccent(key, far, Quaternion.identity, 1);
   int accepted = 0;
   for (int i = 0; i < 12; i++) if (Vfx.PlayAccent(key, near, Quaternion.identity, 1)) accepted++;
   Check(accepted > 0 && accepted <= (compact ? 3 : 6) && farCulled,
    $"Nearby accent requests are capped ({accepted}/12); distant accents are skipped");
   var allow = typeof(Vfx).GetMethod("AllowPuffs", BindingFlags.Static | BindingFlags.NonPublic);
   int Allow(Vector3 point) => (int)allow.Invoke(null, new object[] { point, 99 });
   Check(Allow(far) == 0 && Allow(near) <= (compact ? 20 : 36) && Allow(near) == 0, "Puff requests honor distance and exhaust the per-frame budget");
   Check(Vfx.Play(key, near, Quaternion.identity, 1), "Primary effects still spawn after the accent budget is exhausted");
  }

  static void Summarize(ProfilerRecorder recorder, string name, double divisor, string units) {
   var values = recorder.Valid ? recorder.ToArray().Select(s => s.Value).Where(v => v > 0).OrderBy(v => v).ToArray() : Array.Empty<long>();
   if (values.Length == 0) { Write(name + " unavailable"); return; }
   Write($"{name}: n={values.Length}, median={values[values.Length / 2] / divisor:F2}{units}, p95={values[Mathf.CeilToInt(values.Length * .95f) - 1] / divisor:F2}{units}");
  }

  static void Advance(double delay = 0) { step++; next = EditorApplication.timeSinceStartup + delay; }
  static void Check(bool passed, string message) {
   if (!passed) throw new InvalidOperationException(message);
   Write("PASS " + message);
  }
  static void Write(string message) => File.AppendAllText(Log, message + Environment.NewLine);
  static void Finish(string result) {
   Write(result);
   if (mainThread.Valid) mainThread.Dispose();
   if (batches.Valid) batches.Dispose();
   if (particles.Valid) particles.Dispose();
   if (profiling) {
    Application.targetFrameRate = previousFrameRate;
    QualitySettings.vSyncCount = previousVsync;
   }
   if (setup) GameLanguage.SetArabic(previousArabic, false);
   SessionState.SetBool(Session, false);
   EditorApplication.update -= Tick;
   if (Application.isBatchMode) {
    EditorApplication.Exit(result.StartsWith("PASS", StringComparison.Ordinal) ? 0 : 1);
    return;
   }
   EditorApplication.ExitPlaymode();
  }
 }
}
