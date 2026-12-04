using System;
using UnityEngine;

namespace LostRealms {
 public enum InputDeviceKind { Keyboard, Xbox, PlayStation, Touch }
 public enum GameAction { Jump, Dash, Attack, Power, Parry, Spell, Grapple, CycleElement, LockOn, FieldMap }

 // Unified Keyboard + Gamepad + Dynamic Prompt layer with custom key rebinding.
 public static class InputBindings {
  public const int ActionCount = 10;

  static readonly KeyCode[] DefaultKeys = {
   KeyCode.Space,     // Jump
   KeyCode.LeftShift, // Dash
   KeyCode.J,         // Attack
   KeyCode.K,         // Power
   KeyCode.L,         // Parry
   KeyCode.F,         // Spell
   KeyCode.G,         // Grapple
   KeyCode.Q,         // CycleElement
   KeyCode.Tab,       // LockOn
   KeyCode.M          // FieldMap
  };

  static readonly string[] ActionNames = {
   "JUMP", "DASH", "ATTACK", "POWER / BURST", "PARRY",
   "SPELL", "GRAPPLE", "ELEMENT", "LOCK-ON", "FIELD MAP"
  };

  static float nextPadPoll;
  static bool cachedPlayStation;
  public static InputDeviceKind ActiveDevice { get; private set; } = InputDeviceKind.Keyboard;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() {
   ActiveDevice = Application.isMobilePlatform ? InputDeviceKind.Touch : InputDeviceKind.Keyboard;
   nextPadPoll = 0f;
   cachedPlayStation = false;
  }

  public static string ActionLabel(GameAction action) => ActionNames[Mathf.Clamp((int)action, 0, ActionNames.Length - 1)];

  public static KeyCode DefaultKey(GameAction action) => DefaultKeys[Mathf.Clamp((int)action, 0, DefaultKeys.Length - 1)];

  public static KeyCode KeyFor(Progress save, GameAction action) {
   int i = Mathf.Clamp((int)action, 0, ActionCount - 1);
   if (save != null && save.keyBindings != null && save.keyBindings.Length == ActionCount && save.keyBindings[i] > 0)
    return (KeyCode)save.keyBindings[i];
   return DefaultKeys[i];
  }

  public static void EnsureDefaults(Progress save) {
   if (save == null) return;
   if (save.keyBindings == null || save.keyBindings.Length != ActionCount) save.keyBindings = new int[ActionCount];
   for (int i = 0; i < ActionCount; i++) {
    if (save.keyBindings[i] <= 0 || !Enum.IsDefined(typeof(KeyCode), save.keyBindings[i]))
     save.keyBindings[i] = (int)DefaultKeys[i];
   }
  }

  public static void Rebind(Progress save, GameAction action, KeyCode key) {
   if (save == null || key == KeyCode.None || key == KeyCode.Escape) return;
   EnsureDefaults(save);
   int idx = Mathf.Clamp((int)action, 0, ActionCount - 1);
   KeyCode prev = (KeyCode)save.keyBindings[idx];
   for (int i = 0; i < ActionCount; i++) {
    if (i != idx && save.keyBindings[i] == (int)key) save.keyBindings[i] = (int)prev;
   }
   save.keyBindings[idx] = (int)key;
  }

  public static void ResetDefaults(Progress save) {
   if (save == null) return;
   if (save.keyBindings == null || save.keyBindings.Length != ActionCount) save.keyBindings = new int[ActionCount];
   for (int i = 0; i < ActionCount; i++) save.keyBindings[i] = (int)DefaultKeys[i];
  }

  public static string ShortKey(KeyCode k) {
   switch (k) {
    case KeyCode.LeftShift:
    case KeyCode.RightShift: return "SHIFT";
    case KeyCode.LeftControl:
    case KeyCode.RightControl: return "CTRL";
    case KeyCode.Space: return "SPACE";
    case KeyCode.Return: return "ENTER";
    case KeyCode.Tab: return "TAB";
    default:
     string s = k.ToString().ToUpper();
     if (s.StartsWith("ALPHA")) s = s.Substring(5);
     return s;
   }
  }

  public static string Prompt(GameAction action, Progress save = null, InputDeviceKind? deviceOverride = null) {
   var dev = deviceOverride ?? ActiveDevice;
   if (dev == InputDeviceKind.Xbox) {
    return action switch {
     GameAction.Jump => "[A]",
     GameAction.Dash => "[B]",
     GameAction.Attack => "[X]",
     GameAction.Power => "[Y]",
     GameAction.Parry => "[LB]",
     GameAction.Spell => "[RB]",
     GameAction.Grapple => "[LT]",
     GameAction.CycleElement => "[D-UP]",
     GameAction.LockOn => "[RS]",
     GameAction.FieldMap => "[VIEW]",
     _ => "[?]"
    };
   }
   if (dev == InputDeviceKind.PlayStation) {
    return action switch {
     GameAction.Jump => "[×]",
     GameAction.Dash => "[○]",
     GameAction.Attack => "[□]",
     GameAction.Power => "[△]",
     GameAction.Parry => "[L1]",
     GameAction.Spell => "[R1]",
     GameAction.Grapple => "[L2]",
     GameAction.CycleElement => "[UP]",
     GameAction.LockOn => "[R3]",
     GameAction.FieldMap => "[SHARE]",
     _ => "[?]"
    };
   }
   if (dev == InputDeviceKind.Touch) return "TAP";
   return "[" + ShortKey(KeyFor(save ?? RealmGame.I?.Save, action)) + "]";
  }

  public static void NoteTouchInput() => ActiveDevice = InputDeviceKind.Touch;

  static void RefreshJoystickKind() {
   if (Time.unscaledTime < nextPadPoll) return;
   nextPadPoll = Time.unscaledTime + 2f;
   cachedPlayStation = false;
   try {
    var names = Input.GetJoystickNames();
    for (int i = 0; i < names.Length; i++) {
     if (string.IsNullOrEmpty(names[i])) continue;
     string n = names[i].ToLowerInvariant();
     if (n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("playstation") || n.Contains("ps4") || n.Contains("ps5") || n.Contains("wireless controller")) {
      cachedPlayStation = true;
      break;
     }
    }
   } catch { }
  }

  static bool PadDown(KeyCode k) { try { return Input.GetKeyDown(k); } catch { return false; } }
  static bool PadUp(KeyCode k) { try { return Input.GetKeyUp(k); } catch { return false; } }
  static bool PadHeld(KeyCode k) { try { return Input.GetKey(k); } catch { return false; } }
  static float SafeAxis(string axis) { try { return Input.GetAxisRaw(axis); } catch { return 0f; } }

  public static void SampleGameplayInput(RealmGame g, out Vector2 move, out float camYaw, out float camPitch,
   out bool jumpDown, out bool jumpHeld, out bool dashDown, out bool atkDown, out bool atkUp, out bool atkHeld,
   out bool pwrDown, out bool parryDown, out bool spellDown, out bool spellUp, out bool spellHeld,
   out bool grappleDown, out bool cycleElementDown, out bool lockDown, out bool mapDown) {
   Progress save = g ? g.Save : null;
   float kx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
   float ky = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
   Vector2 kbMove = new Vector2(kx, ky);
   if (kbMove.sqrMagnitude > 1f) kbMove.Normalize();

   KeyCode kJump = KeyFor(save, GameAction.Jump);
   KeyCode kDash = KeyFor(save, GameAction.Dash);
   KeyCode kAtk = KeyFor(save, GameAction.Attack);
   KeyCode kPwr = KeyFor(save, GameAction.Power);
   KeyCode kParry = KeyFor(save, GameAction.Parry);
   KeyCode kSpell = KeyFor(save, GameAction.Spell);
   KeyCode kGrap = KeyFor(save, GameAction.Grapple);
   KeyCode kElem = KeyFor(save, GameAction.CycleElement);
   KeyCode kLock = KeyFor(save, GameAction.LockOn);
   KeyCode kMap = KeyFor(save, GameAction.FieldMap);

   bool kbAction = Input.GetKeyDown(kJump) || Input.GetKeyDown(kDash) || Input.GetKeyDown(kAtk) || Input.GetKeyDown(kPwr) ||
    Input.GetKeyDown(kParry) || Input.GetKeyDown(kSpell) || Input.GetKeyDown(kGrap) || Input.GetKeyDown(kElem) ||
    Input.GetKeyDown(kLock) || Input.GetKeyDown(kMap) || kbMove.sqrMagnitude > 0.05f;
   if (kbAction) ActiveDevice = InputDeviceKind.Keyboard;

   // Standard Unity gamepad mapping (Xbox/PS/Switch/SteamDeck compatible)
   float jx = SafeAxis("Horizontal"), jy = SafeAxis("Vertical");
   Vector2 padMove = new Vector2(Mathf.Abs(jx) > 0.18f && Mathf.Abs(kx) < 0.1f ? jx : 0f,
    Mathf.Abs(jy) > 0.18f && Mathf.Abs(ky) < 0.1f ? jy : 0f);

   bool pJumpDown = PadDown(KeyCode.JoystickButton0), pJumpHeld = PadHeld(KeyCode.JoystickButton0);
   bool pDashDown = PadDown(KeyCode.JoystickButton1);
   bool pAtkDown = PadDown(KeyCode.JoystickButton2), pAtkUp = PadUp(KeyCode.JoystickButton2), pAtkHeld = PadHeld(KeyCode.JoystickButton2);
   bool pPwrDown = PadDown(KeyCode.JoystickButton3);
   bool pParryDown = PadDown(KeyCode.JoystickButton4);
   bool pSpellDown = PadDown(KeyCode.JoystickButton5), pSpellUp = PadUp(KeyCode.JoystickButton5), pSpellHeld = PadHeld(KeyCode.JoystickButton5);
   bool pMapDown = PadDown(KeyCode.JoystickButton6);
   bool pElemDown = PadDown(KeyCode.JoystickButton7);
   bool pGrapDown = PadDown(KeyCode.JoystickButton8);
   bool pLockDown = PadDown(KeyCode.JoystickButton9);

   if (pJumpDown || pDashDown || pAtkDown || pPwrDown || pParryDown || pSpellDown || pGrapDown || pElemDown || pLockDown || pMapDown || padMove.sqrMagnitude > 0.08f) {
    RefreshJoystickKind();
    ActiveDevice = cachedPlayStation ? InputDeviceKind.PlayStation : InputDeviceKind.Xbox;
   }

   move = Vector2.ClampMagnitude(kbMove + padMove, 1f);
   camYaw = 0f;
   camPitch = 0f;
   jumpDown = Input.GetKeyDown(kJump) || pJumpDown;
   jumpHeld = Input.GetKey(kJump) || pJumpHeld;
   dashDown = Input.GetKeyDown(kDash) || pDashDown;
   atkDown = Input.GetKeyDown(kAtk) || pAtkDown;
   atkUp = Input.GetKeyUp(kAtk) || pAtkUp;
   atkHeld = Input.GetKey(kAtk) || pAtkHeld;
   pwrDown = Input.GetKeyDown(kPwr) || pPwrDown;
   parryDown = Input.GetKeyDown(kParry) || pParryDown;
   spellDown = Input.GetKeyDown(kSpell) || pSpellDown;
   spellUp = Input.GetKeyUp(kSpell) || pSpellUp;
   spellHeld = Input.GetKey(kSpell) || pSpellHeld;
   grappleDown = Input.GetKeyDown(kGrap) || pGrapDown;
   cycleElementDown = Input.GetKeyDown(kElem) || pElemDown;
   lockDown = Input.GetKeyDown(kLock) || Input.GetMouseButtonDown(2) || pLockDown;
   mapDown = Input.GetKeyDown(kMap) || pMapDown;
  }

  public static bool SampleMenuNav(out int navY, out int navX, out bool confirm, out bool cancel) {
   navY = 0; navX = 0;
   if (Input.GetKeyDown(KeyCode.UpArrow)) navY = -1;
   else if (Input.GetKeyDown(KeyCode.DownArrow)) navY = 1;
   if (Input.GetKeyDown(KeyCode.LeftArrow)) navX = -1;
   else if (Input.GetKeyDown(KeyCode.RightArrow)) navX = 1;
   confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || PadDown(KeyCode.JoystickButton0);
   cancel = Input.GetKeyDown(KeyCode.Escape) || PadDown(KeyCode.JoystickButton1);
   if (confirm || PadDown(KeyCode.JoystickButton1)) {
    RefreshJoystickKind();
    if (PadDown(KeyCode.JoystickButton0) || PadDown(KeyCode.JoystickButton1))
     ActiveDevice = cachedPlayStation ? InputDeviceKind.PlayStation : InputDeviceKind.Xbox;
   }
   return navY != 0 || navX != 0 || confirm || cancel;
  }

  public static KeyCode PollAnyKeyDown() {
   if (!Input.anyKeyDown) return KeyCode.None;
   for (int k = (int)KeyCode.Backspace; k <= (int)KeyCode.RightAlt; k++) {
    var kc = (KeyCode)k;
    if (kc == KeyCode.Escape || kc == KeyCode.Mouse0 || kc == KeyCode.Mouse1 || kc == KeyCode.Mouse2) continue;
    if (Input.GetKeyDown(kc)) return kc;
   }
   return KeyCode.None;
  }
 }
}
