using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 public enum ColorblindMode { Standard, Deuteranopia, Protanopia, Tritanopia }

 // Accessibility helpers: colorblind-safe element palettes, geometric symbols,
 // and off-screen directional visual sound indicators.
 public static class AccessibilityUi {
  struct SoundCue {
   public Vector3 WorldPos;
   public string Label;
   public Color Color;
   public float ExpiresAt;
  }

  static readonly List<SoundCue> cues = new List<SoundCue>(12);

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { cues.Clear(); }

  public static int ActiveCueCount {
   get {
    Prune();
    return cues.Count;
   }
  }

  public static ColorblindMode Mode => RealmGame.I != null && RealmGame.I.Save != null
   ? (ColorblindMode)Mathf.Clamp(RealmGame.I.Save.colorblindMode, 0, 3) : ColorblindMode.Standard;

  public static string ModeName(int mode) => mode switch {
   1 => "DEUTERANOPIA",
   2 => "PROTANOPIA",
   3 => "TRITANOPIA",
   _ => "STANDARD"
  };

  public static string ElementSymbol(int element) => element switch {
   0 => "▲",
   1 => "◆",
   _ => "◎"
  };

  public static string ElementLabel(int element) => element switch {
   0 => "▲ EMBER",
   1 => "◆ FROST",
   _ => "◎ GALE"
  };

  public static Color ElementColor(int element, ColorblindMode? overrideMode = null) {
   int el = Mathf.Clamp(element, 0, 2);
   var m = overrideMode ?? Mode;
   switch (m) {
    case ColorblindMode.Deuteranopia:
     return el == 0 ? new Color(0.95f, 0.58f, 0.08f) : el == 1 ? new Color(0.24f, 0.72f, 0.98f) : new Color(0.96f, 0.92f, 0.34f);
    case ColorblindMode.Protanopia:
     return el == 0 ? new Color(0.92f, 0.68f, 0.14f) : el == 1 ? new Color(0.20f, 0.62f, 0.98f) : new Color(0.76f, 0.90f, 0.96f);
    case ColorblindMode.Tritanopia:
     return el == 0 ? new Color(1.00f, 0.34f, 0.36f) : el == 1 ? new Color(0.18f, 0.88f, 0.88f) : new Color(0.96f, 0.78f, 0.86f);
    default:
     return RealmGame.ElementColors[el];
   }
  }

  public static void ReportSoundCue(Vector3 worldPos, string soundName) {
   var g = RealmGame.I;
   if (g == null || g.Save == null || !g.Save.visualSoundCues) return;
   string tag = soundName.Contains("dart") ? "DART"
    : soundName.Contains("warning") || soundName.Contains("boss") ? "THREAT"
    : soundName.Contains("boulder") || soundName.Contains("crush") || soundName.Contains("trap") ? "TRAP"
    : "SOUND";
   Color col = tag == "THREAT" ? new Color(1f, 0.32f, 0.25f)
    : tag == "TRAP" || tag == "DART" ? new Color(1f, 0.72f, 0.24f)
    : new Color(0.45f, 0.86f, 1f);
   Report(worldPos, tag, col, 1.15f);
  }

  public static void Report(Vector3 worldPos, string label, Color color, float duration = 1.1f) {
   Prune();
   for (int i = 0; i < cues.Count; i++) {
    if ((cues[i].WorldPos - worldPos).sqrMagnitude < 4f && cues[i].Label == label) {
     var c = cues[i];
     c.ExpiresAt = Time.unscaledTime + duration;
     cues[i] = c;
     return;
    }
   }
   if (cues.Count >= 8) cues.RemoveAt(0);
   cues.Add(new SoundCue {
    WorldPos = worldPos,
    Label = label,
    Color = color,
    ExpiresAt = Time.unscaledTime + Mathf.Max(0.2f, duration)
   });
  }

  static void Prune() {
   float now = Time.unscaledTime;
   for (int i = cues.Count - 1; i >= 0; i--) {
    if (cues[i].ExpiresAt <= now) cues.RemoveAt(i);
   }
  }

  public static void DrawIndicators(RealmGame g, GUIStyle tinyStyle) {
   if (g == null || g.Save == null || !g.Save.visualSoundCues || !g.Player || !Camera.main) return;
   Prune();
   if (cues.Count == 0) return;

   var cam = Camera.main;
   Vector3 playerPos = g.Player.transform.position;
   Color oldColor = GUI.color;
   Matrix4x4 oldMat = GUI.matrix;

   for (int i = 0; i < cues.Count; i++) {
    var cue = cues[i];
    if (Vector3.Distance(playerPos, cue.WorldPos) > 28f) continue;
    Vector3 v = cam.WorldToViewportPoint(cue.WorldPos + Vector3.up * 0.8f);
    bool behind = v.z < 0f;
    float vx = behind ? 1f - v.x : v.x;
    float vy = behind ? 1f - v.y : v.y;
    if (!behind && vx > 0.08f && vx < 0.92f && vy > 0.10f && vy < 0.90f) continue;

    float sx = Mathf.Clamp(vx, 0.07f, 0.93f) * ResponsiveUi.VirtualWidth;
    float sy = (1f - Mathf.Clamp(vy, 0.11f, 0.89f)) * ResponsiveUi.VirtualHeight;
    float remain = Mathf.Clamp01(cue.ExpiresAt - Time.unscaledTime);
    Color col = cue.Color;
    col.a = Mathf.Clamp01(remain * 1.4f);

    float ang = Mathf.Atan2(sy - 360f, sx - 640f) * Mathf.Rad2Deg;
    GUI.color = new Color(0.03f, 0.05f, 0.10f, col.a * 0.85f);
    GUI.DrawTexture(new Rect(sx - 30f, sy - 12f, 60f, 24f), Texture2D.whiteTexture);
    GUI.color = col;
    GUIUtility.RotateAroundPivot(ang + 45f, new Vector2(sx - 20f, sy));
    GUI.DrawTexture(new Rect(sx - 25f, sy - 5f, 10f, 10f), Texture2D.whiteTexture);
    GUI.matrix = oldMat;
    GameLanguage.Label(new Rect(sx - 12f, sy - 10f, 42f, 20f), cue.Label, tinyStyle);
   }

   GUI.matrix = oldMat;
   GUI.color = oldColor;
  }
 }
}
