#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace LostRealms {
 // Grip V2 audit (-realmTest -gripFocused): every weapon held at a swing's impact frame and in the combat stance,
 // rendered as hand close-ups and full-body shots into contact sheets under Validation/WeaponGrips, plus checks that
 // the measured handle sits in the palm frame and the fist actually closes.
 public static class WeaponHoldChecks {
  const string Folder="Validation/WeaponGrips";const int Cell=300,Cols=8;
  static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  public static IEnumerator Run(Action<bool,string> check){
   var g=RealmGame.I;Directory.CreateDirectory(Folder);
   g.LoadLevel(1);yield return new WaitForSeconds(.5f);
   var deck=new GameObject("Island");deck.transform.SetParent(g.World.transform);deck.transform.position=new Vector3(1200,40,0);
   Art.Shape("Grip test floor",PrimitiveType.Cube,Vector3.down*.25f,new Vector3(10,.5f,10),new Color(.35f,.35f,.35f),deck.transform,true);
   foreach(var e in g.Enemies.ToArray())if(e)UnityEngine.Object.Destroy(e.gameObject);
   var hero=g.Player;hero.Warp(deck.transform.position+Vector3.up*.05f);hero.transform.rotation=Quaternion.identity;hero.enabled=false;
   int count=0;for(int id=0;id<=WeaponCatalog.MaxId;id++)if(!string.IsNullOrEmpty(WeaponCatalog.Get(id).Resource))count++;
   int rows=(count+Cols-1)/Cols;
   var handSheet=new Texture2D(Cols*Cell,rows*Cell,TextureFormat.RGB24,false);var bodySheet=new Texture2D(Cols*Cell,rows*Cell,TextureFormat.RGB24,false);var stanceSheet=new Texture2D(Cols*Cell,rows*Cell,TextureFormat.RGB24,false);var closeSheet=new Texture2D(Cols*Cell,rows*Cell,TextureFormat.RGB24,false);
   var log=new System.Text.StringBuilder();int index=0,seated=0;
   for(int id=0;id<=WeaponCatalog.MaxId;id++){
    var def=WeaponCatalog.Get(id);if(string.IsNullOrEmpty(def.Resource))continue;
    g.EquipWeapon((WeaponId)id);yield return null;
    var eq=hero.GetComponentInChildren<EquippedWeapon>();var anim=hero.Visual.animator;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    typeof(EquippedWeapon).GetField("draw",Private).SetValue(eq,1f);typeof(EquippedWeapon).GetField("drawnUntil",Private).SetValue(eq,Time.time+30f);
    string style=WeaponCatalog.AttackStyle(def);
    // Impact frame of the first swing, held still.
    float strike=hero.Visual.FirstStrikeV2("attack_1",style,0f);
    hero.Visual.PlayAt("attack_1",style,0f,strike,.01f);yield return null;yield return null;yield return null;
    eq.SendMessage("LateUpdate");
    bool v2=eq.GripV2;
    if(v2&&id!=(int)WeaponId.MoonChakram){
     WeaponGrip.HandFrame(anim,out var palm,out var rot,out _);
     var grip=WeaponGrip.For((WeaponId)id);var model=eq.transform.GetChild(0);
     Vector3 gripWorld=model.TransformPoint(grip.grip);
     float off=Vector3.Distance(gripWorld,palm);float ang=Vector3.Angle(model.TransformDirection(grip.blade),rot*Vector3.forward);
     log.AppendLine(string.Format("{0,-18} {1,-7} gripOffset={2:F3} bladeAngle={3:F1} curl={4:F0}",def.Name,style,off,ang,WeaponGrip.MiddleCurl(anim)));
     check(off<.02f&&ang<3f,def.Name+": the measured handle sits in the fist ("+off.ToString("F3")+" m, "+ang.ToString("F1")+" deg)");
     check(WeaponGrip.MiddleCurl(anim)>=40f,def.Name+": the fingers are closed round the handle ("+WeaponGrip.MiddleCurl(anim).ToString("F0")+" deg)");
     seated++;
    }else log.AppendLine(def.Name+" legacy hold");
    int cx=index%Cols,cy=rows-1-index/Cols;
    Close(hero,anim,eq,def.Name,Array.IndexOf(Detail,(WeaponId)id)>=0,closeSheet,cx,cy);
    Shot(hero,anim,true,handSheet,cx,cy);Shot(hero,anim,false,bodySheet,cx,cy);
    // Combat stance with the weapon drawn.
    hero.Visual.Play(style=="chop"?"combat_idle_2h":style=="spear"?"combat_idle_polearm":"combat_idle_1h");yield return new WaitForSeconds(.3f);eq.SendMessage("LateUpdate");
    Shot(hero,anim,false,stanceSheet,cx,cy);
    index++;
   }
   handSheet.Apply();bodySheet.Apply();stanceSheet.Apply();closeSheet.Apply();File.WriteAllBytes(Path.Combine(Folder,"held-close.png"),closeSheet.EncodeToPNG());
   File.WriteAllBytes(Path.Combine(Folder,"held-hands.png"),handSheet.EncodeToPNG());
   File.WriteAllBytes(Path.Combine(Folder,"held-body.png"),bodySheet.EncodeToPNG());
   File.WriteAllBytes(Path.Combine(Folder,"held-stance.png"),stanceSheet.EncodeToPNG());
   File.WriteAllText(Path.Combine(Folder,"held-report.txt"),log.ToString());
   check(seated>=count-1,"Grip V2 seats every weapon but the chakram ("+seated+"/"+count+")");
   hero.enabled=true;g.LoadLevel(1);yield return new WaitForSeconds(.3f);
  }
  static readonly WeaponId[] Detail={WeaponId.AstersBlade,WeaponId.Axe,WeaponId.BlinkSpear,WeaponId.PureHammer,WeaponId.SwordClaymore,WeaponId.HalberdA,WeaponId.RiftDagger,WeaponId.SageStaff};
  // Large close-up framing the fist and the whole weapon, seen square-on to the blade's flat.
  static void Close(Hero hero,Animator anim,EquippedWeapon eq,string name,bool file,Texture2D sheet,int cx,int cy){
   var renderers=hero.GetComponentsInChildren<Renderer>();var layers=new int[renderers.Length];
   for(int i=0;i<renderers.Length;i++){layers[i]=renderers[i].gameObject.layer;renderers[i].gameObject.layer=30;}
   var w=eq.GetComponentInChildren<Renderer>();var h=anim.GetBoneTransform(HumanBodyBones.RightHand);
   Bounds b=w?w.bounds:new Bounds(h.position,Vector3.one*.3f);b.Encapsulate(h.position);
   var markers=new System.Collections.Generic.List<GameObject>();
   void Mark(Vector3 p,Color c){var m=GameObject.CreatePrimitive(PrimitiveType.Sphere);UnityEngine.Object.Destroy(m.GetComponent<Collider>());m.transform.position=p;m.transform.localScale=Vector3.one*.035f;m.layer=30;var mr=m.GetComponent<Renderer>();mr.material.color=c;markers.Add(m);}
   if(WeaponGrip.HandFrame(anim,out var gp,out _,out _))Mark(gp,Color.red);
   Mark(h.position,Color.yellow);
   var go=new GameObject("Grip close camera");var cam=go.AddComponent<Camera>();cam.cullingMask=1<<30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.18f,.22f);cam.orthographic=true;cam.orthographicSize=Mathf.Max(b.extents.x,Mathf.Max(b.extents.y,b.extents.z))*1.15f+.12f;
   Vector3 view=eq.transform.right;if(Vector3.Dot(view,hero.transform.right)<0f)view=-view; // look at the flat of the blade
   cam.transform.position=b.center+view*4f;cam.transform.LookAt(b.center,Vector3.up);
   var lamp=new GameObject("Grip close light");var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.6f;light.cullingMask=1<<30;lamp.transform.rotation=Quaternion.LookRotation(-view+Vector3.down*.3f);
   var rt=RenderTexture.GetTemporary(640,640,24);cam.targetTexture=rt;cam.Render();var prev=RenderTexture.active;RenderTexture.active=rt;
   var tex=new Texture2D(640,640,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,640,640),0,0);tex.Apply();
   if(file)File.WriteAllBytes(Path.Combine(Folder,"close-"+name.Replace(" ","_").Replace("'","")+".png"),tex.EncodeToPNG());
   var small=RenderTexture.GetTemporary(Cell,Cell,0);Graphics.Blit(rt,small);RenderTexture.active=small;sheet.ReadPixels(new Rect(0,0,Cell,Cell),cx*Cell,cy*Cell);RenderTexture.ReleaseTemporary(small);
   RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(go);UnityEngine.Object.Destroy(lamp);
   foreach(var m in markers)UnityEngine.Object.Destroy(m);
   for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].gameObject.layer=layers[i];
  }
  static void Shot(Hero hero,Animator anim,bool hand,Texture2D sheet,int cx,int cy){
   var renderers=hero.GetComponentsInChildren<Renderer>();var layers=new int[renderers.Length];
   for(int i=0;i<renderers.Length;i++){layers[i]=renderers[i].gameObject.layer;renderers[i].gameObject.layer=30;}
   var go=new GameObject("Grip camera");var cam=go.AddComponent<Camera>();cam.cullingMask=1<<30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.18f,.22f);cam.orthographic=true;
   var lamp=new GameObject("Grip light");var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.6f;light.cullingMask=1<<30;
   Vector3 focus;Vector3 side=hero.transform.right;
   if(hand){var h=anim.GetBoneTransform(HumanBodyBones.RightHand);focus=h?h.position:hero.transform.position+Vector3.up;cam.orthographicSize=.42f;cam.transform.position=focus+side*2f+hero.transform.forward*.6f+Vector3.up*.25f;}
   else{focus=hero.transform.position+Vector3.up*1f;cam.orthographicSize=1.35f;cam.transform.position=focus+side*4f+hero.transform.forward*1.8f+Vector3.up*.6f;}
   cam.transform.LookAt(focus);lamp.transform.rotation=Quaternion.LookRotation(cam.transform.forward+Vector3.down*.4f);
   var rt=RenderTexture.GetTemporary(Cell,Cell,24);cam.targetTexture=rt;cam.Render();var prev=RenderTexture.active;RenderTexture.active=rt;
   sheet.ReadPixels(new Rect(0,0,Cell,Cell),cx*Cell,cy*Cell);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
   UnityEngine.Object.Destroy(go);UnityEngine.Object.Destroy(lamp);
   for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].gameObject.layer=layers[i];
  }
 }
}
#endif
