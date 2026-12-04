using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LostRealms {
 // Aspect-preserving 1280x720 safe-area viewport + uGUI/TextMeshPro overlay host for banners & star celebrations.
 public sealed class ResponsiveUi : MonoBehaviour {
  public const float VirtualWidth = 1280f, VirtualHeight = 720f;
  static ResponsiveUi instance;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() { instance = null; }

  Canvas canvas;
  CanvasScaler scaler;
  RectTransform safeRoot, bannerGroup;
  CanvasGroup bannerAlpha;
  Image bannerBg, bannerAccent;
  TextMeshProUGUI bannerTmp;
  Text bannerLegacyText;
  readonly List<RectTransform> starNodes = new List<RectTransform>();
  float bannerUntil, bannerDuration, starUntil;
  Rect lastSafe;

  public static Rect SafeArea {
   get {
    Rect s = Screen.safeArea;
    if (s.width <= 1f || s.height <= 1f) return new Rect(0f, 0f, Screen.width, Screen.height);
    return s;
   }
  }

  // IMGUI uses top-left origin whereas Screen.safeArea uses bottom-left origin.
  public static float Scale {
   get {
    Rect s = SafeArea;
    return Mathf.Max(0.01f, Mathf.Min(s.width / VirtualWidth, s.height / VirtualHeight));
   }
  }

  public static float OffsetX {
   get {
    Rect s = SafeArea;
    return s.x + (s.width - VirtualWidth * Scale) * 0.5f;
   }
  }

  public static float OffsetY {
   get {
    Rect s = SafeArea;
    float topInset = Screen.height - (s.y + s.height);
    return topInset + (s.height - VirtualHeight * Scale) * 0.5f;
   }
  }

  public static Rect ViewportRect => new Rect(OffsetX, OffsetY, VirtualWidth * Scale, VirtualHeight * Scale);

  public static float TextScale => RealmGame.I != null && RealmGame.I.Save != null
   ? Mathf.Clamp(RealmGame.I.Save.uiTextScale, 0.9f, 1.3f) : 1f;

  public static bool CanvasReady => instance != null && instance.canvas != null && instance.scaler != null;
  public static CanvasScaler Scaler => instance ? instance.scaler : null;

  public static void Ensure() {
   if (instance) return;
   var go = new GameObject("ResponsiveUiHost");
   DontDestroyOnLoad(go);
   instance = go.AddComponent<ResponsiveUi>();
   instance.BuildCanvas();
  }

  public static void ApplyGuiMatrix() {
   GUI.matrix = Matrix4x4.TRS(new Vector3(OffsetX, OffsetY, 0f), Quaternion.identity, new Vector3(Scale, Scale, 1f));
  }

  // Convert top-left screen coordinates (x, Screen.height - touch.y) into 1280x720 virtual space matching ApplyGuiMatrix().
  public static Vector2 ScreenToVirtual(Vector2 screenTopLeftPx) {
   float sc = Mathf.Max(0.001f, Scale);
   return new Vector2((screenTopLeftPx.x - OffsetX) / sc, (screenTopLeftPx.y - OffsetY) / sc);
  }

  public static void ShowBanner(string text, Color accent, float duration = 2.6f) {
   if (string.IsNullOrEmpty(text)) return;
   Ensure();
   if (!instance) return;
   instance.SetBanner(text, accent, duration);
  }

  public static void TriggerStarCascade(int stars) {
   Ensure();
   if (!instance) return;
   instance.StartStars(Mathf.Clamp(stars, 1, 3));
  }

  void BuildCanvas() {
   canvas = gameObject.AddComponent<Canvas>();
   canvas.renderMode = RenderMode.ScreenSpaceOverlay;
   canvas.sortingOrder = 20;

   scaler = gameObject.AddComponent<CanvasScaler>();
   scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
   scaler.referenceResolution = new Vector2(VirtualWidth, VirtualHeight);
   scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
   scaler.matchWidthOrHeight = 0.5f;

   var rootGo = new GameObject("SafeRoot");
   rootGo.transform.SetParent(transform, false);
   safeRoot = rootGo.AddComponent<RectTransform>();
   SyncSafeRoot();

   // Crisp uGUI/TMP Spring Banner
   var bGo = new GameObject("BannerToast");
   bGo.transform.SetParent(safeRoot, false);
   bannerGroup = bGo.AddComponent<RectTransform>();
   bannerGroup.anchorMin = new Vector2(0.5f, 1f);
   bannerGroup.anchorMax = new Vector2(0.5f, 1f);
   bannerGroup.pivot = new Vector2(0.5f, 1f);
   bannerGroup.anchoredPosition = new Vector2(0f, -24f);
   bannerGroup.sizeDelta = new Vector2(540f, 52f);
   bannerAlpha = bGo.AddComponent<CanvasGroup>();
   bannerAlpha.alpha = 0f;
   bannerAlpha.blocksRaycasts = false;

   bannerBg = bGo.AddComponent<Image>();
   bannerBg.color = new Color(0.03f, 0.05f, 0.11f, 0.88f);
   bannerBg.raycastTarget = false;

   var accGo = new GameObject("AccentBar");
   accGo.transform.SetParent(bannerGroup, false);
   var accRt = accGo.AddComponent<RectTransform>();
   accRt.anchorMin = new Vector2(0f, 0f);
   accRt.anchorMax = new Vector2(1f, 0f);
   accRt.pivot = new Vector2(0.5f, 0f);
   accRt.sizeDelta = new Vector2(0f, 3f);
   bannerAccent = accGo.AddComponent<Image>();
   bannerAccent.color = new Color(0.95f, 0.80f, 0.35f, 1f);
   bannerAccent.raycastTarget = false;

   var txtGo = new GameObject("BannerText");
   txtGo.transform.SetParent(bannerGroup, false);
   var txtRt = txtGo.AddComponent<RectTransform>();
   txtRt.anchorMin = Vector2.zero;
   txtRt.anchorMax = Vector2.one;
   txtRt.offsetMin = new Vector2(16f, 6f);
   txtRt.offsetMax = new Vector2(-16f, -6f);

   if (Resources.Load<TMP_Settings>("TMP Settings") != null && TMP_Settings.defaultFontAsset != null) {
    bannerTmp = txtGo.AddComponent<TextMeshProUGUI>();
    bannerTmp.fontSize = 22f;
    bannerTmp.alignment = TextAlignmentOptions.Center;
    bannerTmp.color = new Color(0.97f, 0.94f, 0.86f, 1f);
    bannerTmp.raycastTarget = false;
   } else {
    bannerLegacyText = txtGo.AddComponent<Text>();
    bannerLegacyText.font = Resources.Load<Font>("UI/Fonts/Cinzel-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    bannerLegacyText.fontSize = 20;
    bannerLegacyText.alignment = TextAnchor.MiddleCenter;
    bannerLegacyText.color = new Color(0.97f, 0.94f, 0.86f, 1f);
    bannerLegacyText.raycastTarget = false;
   }

   for (int i = 0; i < 3; i++) {
    var sGo = new GameObject("StarBadge_" + i);
    sGo.transform.SetParent(safeRoot, false);
    var srt = sGo.AddComponent<RectTransform>();
    srt.anchorMin = new Vector2(0.5f, 0.5f);
    srt.anchorMax = new Vector2(0.5f, 0.5f);
    srt.anchoredPosition = new Vector2((i - 1) * 78f, 155f);
    srt.sizeDelta = new Vector2(54f, 54f);
    var img = sGo.AddComponent<Image>();
    var starTex = Resources.Load<Texture2D>("UI/FantasyMenu/icon_star");
    if (starTex) img.sprite = Sprite.Create(starTex, new Rect(0, 0, starTex.width, starTex.height), new Vector2(0.5f, 0.5f));
    else img.color = new Color(1f, 0.84f, 0.32f, 1f);
    img.raycastTarget = false;
    sGo.SetActive(false);
    starNodes.Add(srt);
   }
  }

  void SetBanner(string text, Color accent, float duration) {
   if (bannerTmp) bannerTmp.text = text;
   if (bannerLegacyText) bannerLegacyText.text = text;
   if (bannerAccent) bannerAccent.color = accent;
   bannerDuration = Mathf.Max(0.5f, duration);
   bannerUntil = Time.unscaledTime + bannerDuration;
  }

  void StartStars(int stars) {
   starUntil = Time.unscaledTime + 2.4f;
   for (int i = 0; i < starNodes.Count; i++) {
    if (!starNodes[i]) continue;
    starNodes[i].gameObject.SetActive(i < stars);
    starNodes[i].localScale = Vector3.zero;
   }
  }

  void SyncSafeRoot() {
   if (!safeRoot) return;
   Rect s = SafeArea;
   if (s == lastSafe && Screen.width > 0 && Screen.height > 0) return;
   lastSafe = s;
   float w = Mathf.Max(1f, Screen.width), h = Mathf.Max(1f, Screen.height);
   safeRoot.anchorMin = new Vector2(s.xMin / w, s.yMin / h);
   safeRoot.anchorMax = new Vector2(s.xMax / w, s.yMax / h);
   safeRoot.offsetMin = Vector2.zero;
   safeRoot.offsetMax = Vector2.zero;
  }

  void Update() {
   SyncSafeRoot();
   if (bannerAlpha && bannerGroup) {
    float remain = bannerUntil - Time.unscaledTime;
    if (remain <= 0f) {
     bannerAlpha.alpha = 0f;
    } else {
     float age = bannerDuration - remain;
     float easeIn = Mathf.Clamp01(age / 0.18f);
     float easeOut = Mathf.Clamp01(remain / 0.25f);
     bannerAlpha.alpha = Mathf.Min(easeIn, easeOut);
     float pop = Mathf.Lerp(0.92f, 1.0f, 1f - Mathf.Pow(1f - easeIn, 3f));
     bannerGroup.localScale = Vector3.one * pop;
    }
   }
   float starRemain = starUntil - Time.unscaledTime;
   for (int i = 0; i < starNodes.Count; i++) {
    var st = starNodes[i];
    if (!st || !st.gameObject.activeSelf) continue;
    if (starRemain <= 0f) { st.gameObject.SetActive(false); continue; }
    float elapsed = 2.4f - starRemain - i * 0.16f;
    float s = elapsed <= 0f ? 0f : Mathf.Sin(Mathf.Clamp01(elapsed / 0.28f) * Mathf.PI * 0.5f) * (1f + 0.14f * Mathf.Sin(elapsed * 8f));
    st.localScale = Vector3.one * Mathf.Max(0f, s);
   }
  }
 }
}
