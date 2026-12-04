using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LostRealms {
 // Procedural DSP WAV baker replacing all 51 Manus AI SFX clips in Resources/Audio/{Combat,Magic,Enemies,Traps}
 // with original, commercially clean 44.1 kHz 16-bit PCM SFX while preserving exact paths and .meta GUIDs.
 public static class CleanRoomAudioBaker {
  const int SampleRate = 44100;

  [MenuItem("Lost Realms/Phase 4/Bake Clean-Room SFX")]
  public static void BakeAll() {
   string audioRoot = Path.Combine(Application.dataPath, "Resources", "Audio");
   int count = 0;

   // ---- Combat (4) ----
   WriteWav(Path.Combine(audioRoot, "Combat/combat_sword_slash_04.wav"), Whoosh(0.28f, 1800f, 380f, 101)); count++;
   WriteWav(Path.Combine(audioRoot, "Combat/combat_sword_hit_monster_01.wav"), HeavyImpact(0.24f, 130f, 44f, 102)); count++;
   WriteWav(Path.Combine(audioRoot, "Combat/combat_sword_spar_01.wav"), MetallicClang(0.38f, 920f, 103)); count++;
   WriteWav(Path.Combine(audioRoot, "Combat/combat_sword_spar_02.wav"), MetallicClang(0.36f, 1080f, 104)); count++;

   // ---- Magic (10) ----
   WriteWav(Path.Combine(audioRoot, "Magic/magic_burst_01.wav"), MagicBurst(0.48f, 320f, 201)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_fireball_launch_01.wav"), FireLaunch(0.42f, 202)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_fire_ignite_01.wav"), FireIgnite(0.55f, 203)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_ice_storm_01.wav"), IceStorm(0.58f, 1400f, 204)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_ice_storm_02.wav"), IceStorm(0.66f, 1680f, 205)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_portal_soft_01.wav"), ChordShimmer(0.75f, new[] { 392f, 493.88f, 587.33f, 783.99f }, false, 206)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_reveal_epic_02.wav"), ChordShimmer(0.90f, new[] { 261.63f, 329.63f, 392f, 523.25f, 659.25f }, true, 207)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_shimmer_elegant_01.wav"), ChordShimmer(0.52f, new[] { 587.33f, 739.99f, 880f, 1174.66f }, false, 208)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_shimmer_pickup_01.wav"), Arpeggio(0.54f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 209)); count++;
   WriteWav(Path.Combine(audioRoot, "Magic/magic_wind_cast_01.wav"), Whoosh(0.48f, 650f, 2100f, 210)); count++;

   // ---- Enemies / Goblin (6) ----
   WriteWav(Path.Combine(audioRoot, "Enemies/Goblin/goblin_laugh_01.wav"), CreatureCackle(0.56f, 440f, 3, 301)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Goblin/goblin_laugh_02.wav"), CreatureCackle(0.58f, 490f, 4, 302)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Goblin/goblin_scream_01.wav"), CreatureScream(0.46f, 560f, 740f, 303)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Goblin/goblin_scream_02.wav"), CreatureScream(0.44f, 610f, 790f, 304)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Goblin/goblin_scream_03.wav"), CreatureScream(0.50f, 640f, 230f, 305)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Goblin/goblin_scream_04.wav"), CreatureScream(0.52f, 580f, 200f, 306)); count++;

   // ---- Enemies / Monster (6) ----
   WriteWav(Path.Combine(audioRoot, "Enemies/Monster/enemy_defeat_01.wav"), MonsterRoar(0.64f, 165f, 58f, 401)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Monster/enemy_defeat_02.wav"), MonsterRoar(0.68f, 145f, 52f, 402)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Monster/enemy_defeat_03.wav"), MonsterRoar(0.62f, 180f, 64f, 403)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Monster/monster_growl_guttural_01.wav"), MonsterRoar(0.76f, 105f, 82f, 404)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Monster/monster_growl_guttural_02.wav"), MonsterRoar(0.72f, 95f, 74f, 405)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Monster/monster_mini_roar_01.wav"), MonsterRoar(0.56f, 140f, 185f, 406)); count++;

   // ---- Enemies / Skeletons (13) ----
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_alert_a.wav"), BoneRattle(0.32f, 1100f, 3, 501)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_alert_b.wav"), BoneRattle(0.34f, 1240f, 3, 502)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_alert_c.wav"), BoneRattle(0.30f, 980f, 3, 503)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_death_collapse_a.wav"), BoneRattle(0.52f, 860f, 7, 504)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_death_collapse_b.wav"), BoneRattle(0.54f, 920f, 7, 505)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_death_collapse_c.wav"), BoneRattle(0.50f, 780f, 7, 506)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_undead_death_01.wav"), BoneRattle(0.62f, 720f, 8, 507)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_hurt_a.wav"), BoneRattle(0.20f, 1380f, 2, 508)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_hurt_b.wav"), BoneRattle(0.20f, 1480f, 2, 509)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_hurt_c.wav"), BoneRattle(0.20f, 1280f, 2, 510)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_shield_block_a.wav"), MetallicClang(0.30f, 1180f, 511)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_shield_block_b.wav"), MetallicClang(0.30f, 1260f, 512)); count++;
   WriteWav(Path.Combine(audioRoot, "Enemies/Skeletons/skel_shield_block_c.wav"), MetallicClang(0.30f, 1110f, 513)); count++;

   // ---- Traps (12) ----
   WriteWav(Path.Combine(audioRoot, "Traps/trap_boulder_release_a.wav"), BoulderRumble(0.54f, 66f, 601)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_boulder_release_b.wav"), BoulderRumble(0.54f, 58f, 602)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_boulder_release_c.wav"), BoulderRumble(0.52f, 72f, 603)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_dart_fire_a.wav"), DartShot(0.18f, 1450f, 604)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_dart_fire_b.wav"), DartShot(0.18f, 1580f, 605)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_dart_fire_c.wav"), DartShot(0.18f, 1340f, 606)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_spike_extend_a.wav"), SpikeExtend(0.26f, 760f, 607)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_spike_extend_b.wav"), SpikeExtend(0.26f, 830f, 608)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_spike_extend_c.wav"), SpikeExtend(0.26f, 690f, 609)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_telegraph_a.wav"), TelegraphTone(0.30f, 880f, 610)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_telegraph_b.wav"), TelegraphTone(0.30f, 940f, 611)); count++;
   WriteWav(Path.Combine(audioRoot, "Traps/trap_telegraph_c.wav"), TelegraphTone(0.30f, 820f, 612)); count++;

   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   Debug.Log($"CLEANROOM_AUDIO_BAKED count={count}");
  }

  static float NextNoise(ref uint state) {
   state = state * 1664525u + 1013904223u;
   return ((state >> 8) & 0xFFFF) / 32768f - 1f;
  }

  static float FadeEdges(int i, int len) {
   int fade = Mathf.Min(160, len / 6);
   float a = i < fade ? (float)i / fade : 1f;
   float b = i > len - fade ? (float)(len - i) / fade : 1f;
   return Mathf.Clamp01(Mathf.Min(a, b));
  }

  static float[] Normalize(float[] buf, float peakTarget = 0.88f) {
   float max = 0.0001f;
   for (int i = 0; i < buf.Length; i++) {
    float v = Math.Abs(buf[i]);
    if (v > max) max = v;
   }
   float g = peakTarget / max;
   for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i] * g * FadeEdges(i, buf.Length), -0.98f, 0.98f);
   return buf;
  }

  static float[] Whoosh(float dur, float f0, float f1, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float lp = 0f, prev = 0f, ph = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.4f);
    float f = Mathf.Lerp(f0, f1, u);
    float n = NextNoise(ref seed);
    float alpha = Mathf.Clamp(2f * Mathf.PI * f / SampleRate, 0.01f, 0.9f);
    lp += alpha * (n - lp);
    float bp = lp - prev * 0.85f; prev = lp;
    ph += 2f * Mathf.PI * (f * 0.28f) / SampleRate;
    buf[i] = (bp * 1.6f + Mathf.Sin(ph) * 0.25f) * env;
   }
   return Normalize(buf);
  }

  static float[] HeavyImpact(float dur, float f0, float f1, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float ph = 0f, lp = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float f = Mathf.Lerp(f0, f1, Mathf.Clamp01(t / 0.14f));
    ph += 2f * Mathf.PI * f / SampleRate;
    float thud = Mathf.Sin(ph) * Mathf.Exp(-t * 16f);
    float n = NextNoise(ref seed);
    lp += 0.28f * (n - lp);
    float snap = lp * Mathf.Exp(-t * 42f);
    buf[i] = thud * 0.78f + snap * 0.65f;
   }
   return Normalize(buf);
  }

  static float[] MetallicClang(float dur, float baseFreq, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float[] ratios = { 1f, 1.54f, 2.31f, 3.17f, 4.41f };
   float[] amps = { 0.45f, 0.35f, 0.24f, 0.18f, 0.12f };
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float sum = 0f;
    for (int k = 0; k < ratios.Length; k++) {
     float dec = Mathf.Exp(-t * (6f + k * 4.5f));
     sum += Mathf.Sin(2f * Mathf.PI * baseFreq * ratios[k] * t) * amps[k] * dec;
    }
    float trans = NextNoise(ref seed) * Mathf.Exp(-t * 110f) * 0.5f;
    buf[i] = sum + trans;
   }
   return Normalize(buf);
  }

  static float[] MagicBurst(float dur, float baseFreq, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float ph = 0f, lp = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float f = Mathf.Lerp(baseFreq * 1.9f, baseFreq * 0.45f, Mathf.Clamp01(t / 0.3f));
    ph += 2f * Mathf.PI * f / SampleRate;
    float pulse = Mathf.Sin(ph) * Mathf.Exp(-t * 8f);
    float shimmer = Mathf.Sin(2f * Mathf.PI * (baseFreq * 3.0f) * t) * Mathf.Exp(-t * 11f) * 0.35f;
    lp += 0.18f * (NextNoise(ref seed) - lp);
    buf[i] = pulse * 0.65f + shimmer + lp * Mathf.Exp(-t * 9f) * 0.55f;
   }
   return Normalize(buf);
  }

  static float[] FireLaunch(float dur, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float lp = 0f, ph = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float n = NextNoise(ref seed);
    float cut = Mathf.Lerp(0.35f, 0.08f, u);
    lp += cut * (n - lp);
    ph += 2f * Mathf.PI * Mathf.Lerp(260f, 85f, u) / SampleRate;
    buf[i] = (lp * 1.1f + Mathf.Sin(ph) * 0.32f) * Mathf.Exp(-u * 2.8f) * Mathf.Clamp01(u / 0.05f);
   }
   return Normalize(buf);
  }

  static float[] FireIgnite(float dur, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float lp = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float n = NextNoise(ref seed);
    lp += 0.16f * (n - lp);
    float crackle = Mathf.Abs(n) > 0.92f ? n * 0.55f : 0f;
    float bloom = Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 9f) * 0.3f;
    buf[i] = (lp * 0.8f + crackle + bloom) * Mathf.Exp(-u * 2.4f);
   }
   return Normalize(buf);
  }

  static float[] IceStorm(float dur, float freq, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float lp = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float c1 = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 6.5f);
    float c2 = Mathf.Sin(2f * Mathf.PI * (freq * 1.498f) * t) * Mathf.Exp(-t * 7.5f) * 0.7f;
    float c3 = Mathf.Sin(2f * Mathf.PI * (freq * 2.02f) * t) * Mathf.Exp(-t * 9f) * 0.45f;
    lp += 0.42f * (NextNoise(ref seed) - lp);
    float frost = lp * Mathf.Sin(u * Mathf.PI) * 0.55f;
    buf[i] = (c1 + c2 + c3) * 0.45f + frost;
   }
   return Normalize(buf);
  }

  static float[] ChordShimmer(float dur, float[] freqs, bool swell, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float env = swell ? Mathf.Sin(Mathf.Pow(u, 0.7f) * Mathf.PI) : Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-u * 3.0f);
    float s = 0f;
    for (int k = 0; k < freqs.Length; k++) {
     float f = freqs[k] * (1f + 0.004f * Mathf.Sin(t * (4f + k)));
     s += Mathf.Sin(2f * Mathf.PI * f * t) / freqs.Length;
     s += Mathf.Sin(4f * Mathf.PI * f * t) * 0.16f / freqs.Length;
    }
    s += NextNoise(ref seed) * 0.015f;
    buf[i] = s * env;
   }
   return Normalize(buf);
  }

  static float[] Arpeggio(float dur, float[] freqs, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float step = dur / (freqs.Length + 1.2f);
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float s = 0f;
    for (int k = 0; k < freqs.Length; k++) {
     float lt = t - k * step * 0.7f;
     if (lt < 0f) continue;
     float env = Mathf.Clamp01(lt / 0.01f) * Mathf.Exp(-lt * 7.5f);
     s += (Mathf.Sin(2f * Mathf.PI * freqs[k] * lt) + 0.35f * Mathf.Sin(4f * Mathf.PI * freqs[k] * lt)) * env * 0.4f;
    }
    s += NextNoise(ref seed) * 0.005f;
    buf[i] = s;
   }
   return Normalize(buf);
  }

  static float[] CreatureCackle(float dur, float baseFreq, int syllables, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float ph = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * syllables * Mathf.PI)), 1.4f);
    float f = baseFreq * (1f + 0.32f * Mathf.Sin(u * syllables * Mathf.PI * 2f) - 0.18f * u);
    ph += 2f * Mathf.PI * f / SampleRate;
    float formant = Mathf.Sin(ph) * 0.5f + Mathf.Sin(ph * 2.5f) * 0.32f + Mathf.Sin(ph * 4.1f) * 0.18f;
    buf[i] = (formant + NextNoise(ref seed) * 0.16f) * pulse * Mathf.Exp(-u * 0.7f);
   }
   return Normalize(buf);
  }

  static float[] CreatureScream(float dur, float f0, float f1, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float ph = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float vib = 1f + 0.06f * Mathf.Sin(t * 52f);
    float f = Mathf.Lerp(f0, f1, u) * vib;
    ph += 2f * Mathf.PI * f / SampleRate;
    float raw = Mathf.Sin(ph) * 0.55f + Mathf.Sin(ph * 2.02f) * 0.35f + Mathf.Sin(ph * 3.5f) * 0.2f;
    float grit = NextNoise(ref seed) * 0.18f;
    float env = Mathf.Clamp01(u / 0.08f) * Mathf.Exp(-u * 2.1f);
    buf[i] = (raw + grit) * env;
   }
   return Normalize(buf);
  }

  static float[] MonsterRoar(float dur, float f0, float f1, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float ph = 0f, lp = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float f = Mathf.Lerp(f0, f1, u) * (1f + 0.12f * Mathf.Sin(t * 28f));
    ph += 2f * Mathf.PI * f / SampleRate;
    float body = (float)Math.Tanh((Mathf.Sin(ph) + 0.65f * Mathf.Sin(ph * 1.5f) + 0.4f * Mathf.Sin(ph * 2.03f)) * 1.4f);
    lp += 0.14f * (NextNoise(ref seed) - lp);
    float env = Mathf.Clamp01(u / 0.09f) * Mathf.Exp(-u * 1.8f);
    buf[i] = (body * 0.68f + lp * 0.45f) * env;
   }
   return Normalize(buf);
  }

  static float[] BoneRattle(float dur, float baseFreq, int hits, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   for (int h = 0; h < hits; h++) {
    int start = (int)((h / (float)hits) * len * 0.78f);
    float pitch = baseFreq * (0.86f + ((h * 37) % 10) * 0.035f);
    for (int j = 0; j < SampleRate * 0.08f && start + j < len; j++) {
     float lt = (float)j / SampleRate;
     float env = Mathf.Exp(-lt * 62f);
     float click = (Mathf.Sin(2f * Mathf.PI * pitch * lt) * 0.55f +
                    Mathf.Sin(2f * Mathf.PI * (pitch * 1.62f) * lt) * 0.35f +
                    NextNoise(ref seed) * 0.38f) * env;
     buf[start + j] += click;
    }
   }
   return Normalize(buf);
  }

  static float[] BoulderRumble(float dur, float baseFreq, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float lp = 0f, ph = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float n = NextNoise(ref seed);
    lp += 0.03f * (n - lp);
    ph += 2f * Mathf.PI * Mathf.Lerp(baseFreq * 1.3f, baseFreq * 0.7f, u) / SampleRate;
    float tremor = 0.75f + 0.25f * Mathf.Sin(t * 24f);
    float env = Mathf.Clamp01(u / 0.06f) * Mathf.Exp(-u * 2.0f);
    buf[i] = (lp * 1.8f + Mathf.Sin(ph) * 0.45f) * tremor * env;
   }
   return Normalize(buf);
  }

  static float[] DartShot(float dur, float f0, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   float ph = 0f, lp = 0f;
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float f = Mathf.Lerp(f0, 280f, Mathf.Clamp01(t / 0.08f));
    ph += 2f * Mathf.PI * f / SampleRate;
    lp += 0.35f * (NextNoise(ref seed) - lp);
    float env = Mathf.Exp(-t * 26f);
    buf[i] = (Mathf.Sin(ph) * 0.65f + lp * 0.5f) * env;
   }
   return Normalize(buf);
  }

  static float[] SpikeExtend(float dur, float freq, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float scrape = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * freq * 1.73f * t)) * Mathf.Exp(-t * 18f);
    float impact = NextNoise(ref seed) * Mathf.Exp(-t * 55f) * 0.5f;
    buf[i] = scrape * 0.6f + impact;
   }
   return Normalize(buf);
  }

  static float[] TelegraphTone(float dur, float freq, uint seed) {
   int len = (int)(SampleRate * dur);
   var buf = new float[len];
   for (int i = 0; i < len; i++) {
    float t = (float)i / SampleRate;
    float u = t / dur;
    float f = Mathf.Lerp(freq * 0.85f, freq * 1.18f, u);
    float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.6f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.22f;
    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.2f);
    buf[i] = (s + NextNoise(ref seed) * 0.02f) * env;
   }
   return Normalize(buf);
  }

  static void WriteWav(string path, float[] samples) {
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
   using (var bw = new BinaryWriter(fs, Encoding.ASCII)) {
    int dataBytes = samples.Length * 2;
    bw.Write(Encoding.ASCII.GetBytes("RIFF"));
    bw.Write(36 + dataBytes);
    bw.Write(Encoding.ASCII.GetBytes("WAVE"));
    bw.Write(Encoding.ASCII.GetBytes("fmt "));
    bw.Write(16);
    bw.Write((short)1); // PCM
    bw.Write((short)1); // Mono
    bw.Write(SampleRate);
    bw.Write(SampleRate * 2);
    bw.Write((short)2);
    bw.Write((short)16);
    bw.Write(Encoding.ASCII.GetBytes("data"));
    bw.Write(dataBytes);
    for (int i = 0; i < samples.Length; i++) {
     short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
     bw.Write(pcm);
    }
   }
  }
 }
}
