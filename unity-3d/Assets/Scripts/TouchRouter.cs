using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // A finger owns its initial control until release, including when it crosses another control.
 public sealed class TouchRouter {
  public enum Role { Ignored, Move, Camera, Dodge, Power, Blade, Jump, Parry, Spell, Grapple, Lock }
  readonly Dictionary<int, Role> owners = new Dictionary<int, Role>();
  Vector2 origin;
  public Vector2 Move;
  public float Yaw, Pitch;
  public bool Jump, Dodge, Power, BladePressed, BladeReleased, BladeHeld, Parry, Spell, SpellReleased, SpellHeld, Grapple, LockPressed, GrappleVisible;

  static float customScale = 1f;
  static bool customLeftHanded;
  static readonly float[] customOffX = new float[8];
  static readonly float[] customOffY = new float[8];

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { ResetLayout(); }

  public static void Configure(float scale, bool leftHanded, float[] offX, float[] offY) {
   customScale = Mathf.Clamp(scale <= 0f ? 1f : scale, 0.8f, 1.3f);
   customLeftHanded = leftHanded;
   for (int i = 0; i < 8; i++) {
    customOffX[i] = offX != null && i < offX.Length ? Mathf.Clamp(offX[i], -260f, 260f) : 0f;
    customOffY[i] = offY != null && i < offY.Length ? Mathf.Clamp(offY[i], -220f, 120f) : 0f;
   }
  }

  public static void ResetLayout() => Configure(1f, false, null, null);

  public static bool LeftHanded => customLeftHanded;
  public static float ScaleFactor => customScale;

  public static Vector2 StickCenter() => customLeftHanded ? new Vector2(1130f, 612f) : new Vector2(150f, 612f);

  public static Rect BaseActionRect(int index) => index == 2 ? new Rect(1082, 530, 160, 160) // Blade (primary)
   : index == 3 ? new Rect(964, 605, 100, 100)  // Jump
   : index == 0 ? new Rect(856, 608, 88, 88)    // Dodge
   : index == 1 ? new Rect(758, 614, 80, 80)    // Power
   : index == 4 ? new Rect(964, 495, 84, 84)    // Parry
   : index == 5 ? new Rect(1059, 425, 88, 88)   // Spell
   : index == 6 ? new Rect(1152, 412, 76, 76)   // Contextual Grapple
   : new Rect(964, 396, 72, 72);                // Lock-on toggle

  // Returns exact default coordinates when scale=1, leftHanded=false, and offsets=0.
  public static Rect ActionRect(int index) {
   Rect r = BaseActionRect(index);
   int idx = Mathf.Clamp(index, 0, 7);
   if (!customLeftHanded && Mathf.Approximately(customScale, 1f) && Mathf.Approximately(customOffX[idx], 0f) && Mathf.Approximately(customOffY[idx], 0f))
    return r;

   Vector2 anchor = new Vector2(1020f, 560f);
   Vector2 c = r.center;
   if (customLeftHanded) {
    c.x = ResponsiveUi.VirtualWidth - c.x;
    anchor.x = ResponsiveUi.VirtualWidth - anchor.x;
   }
   c = anchor + (c - anchor) * customScale;
   float w = r.width * customScale, h = r.height * customScale;
   c.x += customOffX[idx];
   c.y += customOffY[idx];
   return new Rect(Mathf.Clamp(c.x - w * 0.5f, 8f, ResponsiveUi.VirtualWidth - w - 8f),
    Mathf.Clamp(c.y - h * 0.5f, 80f, ResponsiveUi.VirtualHeight - h - 8f), w, h);
  }

  public void BeginFrame() {
   Move = Vector2.zero; Yaw = 0; Pitch = 0;
   Jump = Dodge = Power = BladePressed = BladeReleased = BladeHeld = Parry = Spell = SpellReleased = SpellHeld = Grapple = LockPressed = false;
  }

  public void Reset() { owners.Clear(); BeginFrame(); }

  public void Sample(int id, Vector2 p, Vector2 delta, TouchPhase phase) {
   if (phase == TouchPhase.Began) {
    InputBindings.NoteTouchInput();
    Role role = Role.Ignored;
    for (int i = 0; i < 8; i++) {
     if (i == 6 && !GrappleVisible) continue;
     if (ActionRect(i).Contains(p)) role = (Role)((int)Role.Dodge + i);
    }
    bool inMoveZone = customLeftHanded ? (p.x > 860f && p.y > 380f) : (p.x < 420f && p.y > 380f);
    if (role == Role.Ignored && inMoveZone && !owners.ContainsValue(Role.Move)) { role = Role.Move; origin = p; }
    bool inCamZone = customLeftHanded ? (p.x < 840f && p.y > 180f && p.y < 530f) : (p.x > 440f && p.y > 180f && p.y < 530f);
    if (role == Role.Ignored && inCamZone && !owners.ContainsValue(Role.Camera)) role = Role.Camera;
    owners[id] = role;
   }
   if (!owners.TryGetValue(id, out var owned)) return;
   bool ended = phase == TouchPhase.Ended || phase == TouchPhase.Canceled, began = phase == TouchPhase.Began;
   switch (owned) {
    case Role.Move: if (!ended) Move = Vector2.ClampMagnitude(new Vector2(p.x - origin.x, origin.y - p.y) / 65f, 1f); break;
    case Role.Camera: if (phase == TouchPhase.Moved) { Yaw += Mathf.Clamp(delta.x * .13f, -8f, 8f); Pitch += Mathf.Clamp(-delta.y * .10f, -6f, 6f); } break;
    case Role.Jump: Jump |= began; break;
    case Role.Dodge: Dodge |= began; break;
    case Role.Power: Power |= began; break;
    case Role.Blade: BladePressed |= began; BladeHeld |= !ended; BladeReleased |= phase == TouchPhase.Ended; break;
    case Role.Parry: Parry |= began; break;
    case Role.Spell: Spell |= began; SpellHeld |= !ended; SpellReleased |= phase == TouchPhase.Ended; break;
    case Role.Grapple: Grapple |= began; break;
    case Role.Lock: LockPressed |= began; break;
   }
   if (ended) owners.Remove(id);
  }
 }
}
