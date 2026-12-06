using UnityEngine;

namespace LostRealms {
 // Non-blocking bottom-docked narrative card with speaker portrait & concise dialogue.
 public static class DialogueCard {
  static string currentSpeaker, currentLine, currentBadge;
  static float hideAt = -1f;

  public static bool Active => hideAt > Time.unscaledTime && !string.IsNullOrEmpty(currentLine);

  internal static bool TryGetActiveLine(out string speaker, out string line) {
   speaker = currentSpeaker;
   line = currentLine;
   return Active;
  }

  public static void Show(string speaker, string line, string badge = "", float duration = 5.5f, bool forceInTest = false) {
   if (string.IsNullOrEmpty(line)) return;
   if (RealmGame.Testing && !forceInTest) return;
   currentSpeaker = string.IsNullOrEmpty(speaker) ? "Lyra" : speaker;
   currentLine = line;
   currentBadge = badge ?? "";
   hideAt = Time.unscaledTime + Mathf.Max(1.5f, duration);
  }

  public static void Dismiss() {
   hideAt = -1f;
   currentSpeaker = currentLine = currentBadge = null;
  }

  public static void DrawGUI(RealmGame g, Texture2D portrait, GUIStyle small, GUIStyle tiny, Color gold, Color blue) {
   if (!Active || g == null) return;
   Rect card = new Rect(220, 548, 840, 134);
   Color old = GUI.color;
   GUI.color = new Color(.03f, .05f, .10f, .94f);
   GUI.DrawTexture(card, Texture2D.whiteTexture);
   GUI.color = gold;
   GUI.DrawTexture(new Rect(card.x, card.y, card.width, 2f), Texture2D.whiteTexture);
   GUI.DrawTexture(new Rect(card.x, card.yMax - 2f, card.width, 2f), Texture2D.whiteTexture);
   GUI.DrawTexture(new Rect(card.x, card.y, 2f, card.height), Texture2D.whiteTexture);
   GUI.DrawTexture(new Rect(card.xMax - 2f, card.y, 2f, card.height), Texture2D.whiteTexture);
   GUI.color = old;

   Rect port = new Rect(card.x + 16, card.y + 16, 102, 102);
   GUI.color = new Color(.07f, .11f, .18f, .96f);
   GUI.DrawTexture(port, Texture2D.whiteTexture);
   GUI.color = old;
   if (portrait) GUI.DrawTexture(new Rect(port.x + 4, port.y + 4, 94, 94), portrait, ScaleMode.ScaleAndCrop);

   GUIStyle spk = new GUIStyle(small) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
   spk.normal.textColor = gold;
   string header = string.IsNullOrEmpty(currentBadge) ? currentSpeaker.ToUpper() : $"{currentSpeaker.ToUpper()}  •  {currentBadge.ToUpper()}";
   GameLanguage.Label(new Rect(card.x + 134, card.y + 16, 590, 26), header, spk);

   GUIStyle body = new GUIStyle(small) { fontSize = 16, wordWrap = true, alignment = TextAnchor.UpperLeft };
   body.normal.textColor = new Color(.93f, .91f, .84f);
   GameLanguage.Label(new Rect(card.x + 134, card.y + 46, 676, 72), currentLine, body);

   GUIStyle dismiss = new GUIStyle(tiny) { alignment = TextAnchor.MiddleCenter };
   dismiss.normal.textColor = blue;
   if (GUI.Button(new Rect(card.xMax - 92, card.y + 12, 78, 24), "CLOSE", dismiss)) Dismiss();
  }
 }
}
