using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LostRealms {
 // Lightweight blob contact shadow visible on Low/Balanced tiers where realtime directional shadows turn off.
 // Lives on host; spawns its quad outside host's hierarchy so character GetComponentsInChildren<Renderer>() checks stay clean.
 public sealed class ContactShadow : MonoBehaviour {
  static readonly List<ContactShadow> Active = new List<ContactShadow>();
  static Texture2D blobTex;
  static Material blobMat;
  static MaterialPropertyBlock mpb;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetStatics() {
   Active.Clear();
   blobTex = null;
   blobMat = null;
   mpb = null;
  }

  float baseRadius = 1f;
  GameObject quadObj;
  MeshRenderer mr;
  Hero ownerHero;
  Enemy ownerEnemy;

  public bool IsVisible => mr && mr.enabled;

  public static ContactShadow Attach(GameObject host, float radius) {
   if (!host) return null;
   var cs = host.GetComponent<ContactShadow>();
   if (!cs) cs = host.AddComponent<ContactShadow>();
   cs.baseRadius = Mathf.Max(.4f, radius);
   cs.EnsureQuad();
   cs.SyncVisibility();
   return cs;
  }

  public static void RefreshAll() {
   for (int i = Active.Count - 1; i >= 0; i--) {
    var cs = Active[i];
    if (!cs) { Active.RemoveAt(i); continue; }
    cs.SyncVisibility();
   }
  }

  void EnsureQuad() {
   ownerHero = ownerHero ? ownerHero : GetComponent<Hero>();
   ownerEnemy = ownerEnemy ? ownerEnemy : GetComponent<Enemy>();
   if (quadObj) return;
   quadObj = new GameObject("ContactShadowQuad");
   quadObj.layer = 2; // Ignore Raycast
   var parent = RealmGame.I ? RealmGame.I.transform : transform.parent;
   if (parent) quadObj.transform.SetParent(parent, false);
   quadObj.transform.position = transform.position + Vector3.up * .035f;
   quadObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
   quadObj.transform.localScale = new Vector3(baseRadius, baseRadius, 1f);

   var mf = quadObj.AddComponent<MeshFilter>();
   mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
   mr = quadObj.AddComponent<MeshRenderer>();
   mr.sharedMaterial = SharedMaterial();
   mr.shadowCastingMode = ShadowCastingMode.Off;
   mr.receiveShadows = false;
  }

  static Material SharedMaterial() {
   if (blobMat) return blobMat;
   if (!blobTex) {
    const int size = 64;
    blobTex = new Texture2D(size, size, TextureFormat.RGBA32, false) {
     name = "ContactShadowBlob",
     wrapMode = TextureWrapMode.Clamp,
     filterMode = FilterMode.Bilinear
    };
    var px = new Color[size * size];
    for (int y = 0; y < size; y++) {
     for (int x = 0; x < size; x++) {
      float dx = (x + .5f) / size * 2f - 1f;
      float dy = (y + .5f) / size * 2f - 1f;
      float d = Mathf.Sqrt(dx * dx + dy * dy);
      float a = Mathf.Clamp01(1f - d);
      a = a * a * (3f - 2f * a) * .48f;
      px[y * size + x] = new Color(0f, 0f, 0f, a);
     }
    }
    blobTex.SetPixels(px);
    blobTex.Apply(false, true);
   }
   var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent");
   blobMat = new Material(shader) {
    name = "ContactShadowMat",
    mainTexture = blobTex,
    color = Color.white,
    renderQueue = 2455
   };
   return blobMat;
  }

  void OnEnable() {
   if (!Active.Contains(this)) Active.Add(this);
   SyncVisibility();
  }

  void OnDisable() {
   Active.Remove(this);
   if (mr) mr.enabled = false;
  }

  void OnDestroy() {
   Active.Remove(this);
   if (quadObj) Destroy(quadObj);
  }

  public void SyncVisibility() {
   if (!mr) return;
   bool alive = gameObject.activeInHierarchy && (ownerEnemy == null || ownerEnemy.Health > 0f);
   mr.enabled = alive && RealmGraphics.Current <= RealmGraphics.Tier.Balanced;
  }

  void LateUpdate() {
   if (!mr || !quadObj) return;
   bool alive = gameObject.activeInHierarchy && (ownerEnemy == null || ownerEnemy.Health > 0f);
   bool shouldShow = alive && RealmGraphics.Current <= RealmGraphics.Tier.Balanced;
   if (mr.enabled != shouldShow) mr.enabled = shouldShow;
   if (!shouldShow) return;

   float drop = 0f;
   bool grounded = ownerHero ? ownerHero.Grounded : (ownerEnemy == null || ownerEnemy.Grounded);
   if (!grounded) {
    Vector3 origin = transform.position + Vector3.up * .4f;
    if (Physics.Raycast(origin, Vector3.down, out var hit, 8f, ~(1 << 2), QueryTriggerInteraction.Ignore)) {
     drop = Mathf.Max(0f, transform.position.y - hit.point.y);
    } else {
     mr.enabled = false;
     return;
    }
   }

   quadObj.transform.position = transform.position + Vector3.up * (.035f - drop);
   quadObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
   float fade = Mathf.Clamp01(1f - drop / 7.5f);
   float s = baseRadius * Mathf.Lerp(.45f, 1f, fade);
   quadObj.transform.localScale = new Vector3(s, s, 1f);
   if (mpb == null) mpb = new MaterialPropertyBlock();
   mpb.SetColor("_Color", new Color(1f, 1f, 1f, fade));
   mr.SetPropertyBlock(mpb);
  }
 }
}
