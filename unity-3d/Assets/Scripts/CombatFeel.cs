using UnityEngine;

namespace LostRealms {
 // Weight-scaled impact feedback (hit-stop, camera kick, sparks) and the soft lock-on.
 // Purely a feedback/assist layer: it never moves Aster, never touches her animation
 // clips and never changes enemy AI or stats.
 public static class CombatFeel {
  // Heavier blows (more damage relative to the target's toughness) freeze longer and kick harder.
  public static void OnEnemyHit(Enemy e,float damage,bool weak,bool guardBreak,Vector3 dir){
   var g=RealmGame.I;
   if(!e||g==null||g.Screen!=GameScreen.Playing||!g.Player||!g.CameraRig)return;
   if((e.transform.position-g.Player.transform.position).sqrMagnitude>18f*18f)return; // trap hits far away stay silent
   bool kill=e.Health<=0;
   float w=Mathf.Clamp01(damage/(e.Boss?7f:3.2f));
   float stop=Mathf.Lerp(.026f,.062f,w);
   if(weak)stop+=.012f;
   if(guardBreak)stop+=.01f;
   float scale=Mathf.Lerp(.32f,.12f,w);
   if(kill){stop=e.Boss?.12f:.075f;scale=e.Boss?.03f:.06f;}
   else if(e.Boss)stop*=.7f; // boss fights keep their pace
   g.HitStopFeel(stop,scale);
   if(dir.sqrMagnitude<.001f)dir=e.transform.position-g.Player.transform.position;
   dir.y=0;
   g.CameraRig.Kick(dir,Mathf.Lerp(.04f,.2f,w)*(kill?1.5f:1f));
   if(kill)g.CameraRig.Shake=Mathf.Max(g.CameraRig.Shake,e.Boss?.45f:.2f);
   if((kill||e.Boss||w>.75f)&&g.Audio)g.Audio.Duck(e.Boss&&kill?.42f:.62f,kill?.5f:.28f);
   int sparks=4+Mathf.RoundToInt(10f*w)+(kill?8:0);
   HitSpark.Burst(e.transform.position+Vector3.up*(e.Boss?1.5f:.95f),-dir,weak?new Color(1f,.95f,.55f):new Color(1f,.9f,.75f),sparks);
   if(w>.6f||kill)g.Haptic();
  }

  public static void OnEnemyKilled(Enemy e){
   var g=RealmGame.I;if(!e||g==null||g.Save==null)return;
   if(g.Player&&BuildProgression.Has(g.Save,5))g.Player.Energy=Mathf.Min(100,g.Player.Energy+6);
   if(g.Player){
    int bonusWeapon=WeaponCatalog.EffectiveAetherOnKill(g.Save,g.CurrentWeapon.Id);
    int bonusSkin=SkinCatalog.Get(g.Save.equippedSkin).BonusAetherOnKill;
    int totalBonus=bonusWeapon+bonusSkin;
    if(totalBonus>0){
     g.Player.Energy=Mathf.Min(100,g.Player.Energy+totalBonus);
     Vfx.Play("ga_vfx_Sparks_01",e.transform.position+Vector3.up*.8f,Quaternion.identity,.7f);
    }
    BuildProgression.AddMasteryXp(g.Save,g.CurrentWeapon,e.Boss?40:12);
   }
   if(Codex.Record(g.Save,e.Kind,e.Boss)){
    int k=Mathf.Clamp(e.Kind,0,Codex.Kinds-1);
    g.Tell("Bestiary updated: "+Codex.Entries[k].Name,3f);
   }
  }
 }

 // Soft + Hard lock-on: picks a sticky target in front of Aster (or holds a manual locked target),
 // draws a reticle, and widens attack facing assist.
 public sealed class SoftLock:MonoBehaviour {
  void Awake(){useGUILayout=false;} // no GUILayout here: skip the extra Layout OnGUI pass
  public static Enemy Target{get;private set;}
  public static bool HardLocked{get;private set;}
  static Enemy hardTarget;
  public const float AcquireRange=13f,KeepRange=16f,AssistRange=5.5f;
  float nextPick;
  static Texture2D tex;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void ResetLockStatics(){HardLocked=false;hardTarget=null;Target=null;tex=null;}

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Boot(){var go=new GameObject("Soft lock");DontDestroyOnLoad(go);go.AddComponent<SoftLock>();}

  static bool Active(RealmGame g)=>g!=null&&g.Save!=null&&g.Save.softLock&&g.Screen==GameScreen.Playing&&g.Player&&g.Player.Health>0;

  public static void ClearHardLock(){HardLocked=false;hardTarget=null;}

  public static bool ToggleHardLock(){
   var g=RealmGame.I;
   if(HardLocked){ClearHardLock();return false;}
   if(g==null||!g.Player||g.Screen!=GameScreen.Playing)return false;
   Vector3 pos=g.Player.transform.position,fwd=g.Player.transform.forward;fwd.y=0;
   fwd=fwd.sqrMagnitude<.01f?Vector3.forward:fwd.normalized;
   Enemy best=null;float bestScore=float.MaxValue;
   foreach(var e in g.Enemies){
    if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;
    float d=Vector3.Distance(pos,e.transform.position);
    if(d>KeepRange+2f)continue;
    float s=Score(pos,fwd,e.transform.position,false);
    if(s==float.MaxValue)s=d+20f;
    if(s<bestScore){bestScore=s;best=e;}
   }
   if(!best)return false;
   hardTarget=best;Target=best;HardLocked=true;return true;
  }

  public static bool CycleHardLock(int dir){
   var g=RealmGame.I;
   if(!HardLocked||g==null||!g.Player)return false;
   Vector3 pos=g.Player.transform.position,refDir=hardTarget?(hardTarget.transform.position-pos):g.Player.transform.forward;
   refDir.y=0;if(refDir.sqrMagnitude<.01f)refDir=Vector3.forward;refDir.Normalize();
   Enemy best=null;float bestKey=float.MaxValue;
   foreach(var e in g.Enemies){
    if(!e||e==hardTarget||e.Health<=0||!e.gameObject.activeInHierarchy)continue;
    Vector3 to=e.transform.position-pos;to.y=0;
    float d=to.magnitude;if(d>KeepRange+2f||d<.05f)continue;
    float ang=Vector3.SignedAngle(refDir,to/d,Vector3.up);
    float key=dir>=0?(ang>=0f?ang:ang+360f):(ang<=0f?-ang:360f-ang);
    if(key<bestKey){bestKey=key;best=e;}
   }
   if(!best)return false;
   hardTarget=best;Target=best;return true;
  }

  // Target Aster should face when she swings, or null for the old nearest-in-front assist.
  public static Enemy Assist(Hero hero){
   var g=RealmGame.I;var t=HardLocked?hardTarget:Target;
   if(!t||t.Health<=0)return null;
   if(HardLocked){
    Vector3 hd=t.transform.position-hero.transform.position;hd.y=0;
    return hd.magnitude<=AssistRange+2.5f?t:null;
   }
   if(!Active(g))return null;
   Vector3 d=t.transform.position-hero.transform.position;d.y=0;
   if(d.magnitude>AssistRange||d.sqrMagnitude<.0001f)return null;
   return Vector3.Dot(hero.transform.forward,d.normalized)>-.1f?t:null;
  }

  // Pure scoring helper (kept static so the headless probe can exercise it).
  public static float Score(Vector3 heroPos,Vector3 heroFwd,Vector3 enemyPos,bool current){
   Vector3 d=enemyPos-heroPos;d.y=0;float dist=d.magnitude;
   if(dist>AcquireRange)return float.MaxValue;
   float dot=dist<.01f?1f:Vector3.Dot(heroFwd,d/dist);
   if(dot<.15f&&dist>2.5f)return float.MaxValue; // behind Aster and not close
   float score=dist*(1.6f-dot*.6f);
   return current?score*.75f:score; // stickiness: don't flicker between similar targets
  }

  void Update(){
   var g=RealmGame.I;
   if(g==null||g.Screen!=GameScreen.Playing||!g.Player||g.Player.Health<=0){ClearHardLock();Target=null;return;}
   if(HardLocked){
    Vector3 p=g.Player.transform.position;
    if(!hardTarget||hardTarget.Health<=0||!hardTarget.gameObject.activeInHierarchy||(hardTarget.transform.position-p).magnitude>KeepRange+4f){
     Enemy nearest=null;float bestD=KeepRange+2f;
     foreach(var e in g.Enemies){if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;float d=(e.transform.position-p).magnitude;if(d<bestD){bestD=d;nearest=e;}}
     hardTarget=nearest;if(!hardTarget)HardLocked=false;
    }
    Target=hardTarget;
    if(HardLocked)return;
   }
   if(!Active(g)){Target=null;return;}
   if(Target&&(Target.Health<=0||(Target.transform.position-g.Player.transform.position).magnitude>KeepRange))Target=null;
   if(Time.unscaledTime<nextPick)return;
   nextPick=Time.unscaledTime+.15f;
   Vector3 pos=g.Player.transform.position;Vector3 fwd=g.Player.transform.forward;fwd.y=0;
   fwd=fwd.sqrMagnitude<.01f?Vector3.forward:fwd.normalized;
   Enemy best=null;float bestScore=float.MaxValue;
   foreach(var e in g.Enemies){
    if(!e||e.Health<=0||!e.gameObject.activeInHierarchy)continue;
    float s=Score(pos,fwd,e.transform.position,e==Target);
    if(s<bestScore){bestScore=s;best=e;}
   }
   Target=best;
  }

  void OnGUI(){
   if(Event.current.type!=EventType.Repaint)return;
   var g=RealmGame.I;var t=Target;
   if(g==null||g.Screen!=GameScreen.Playing||!g.Player||g.Player.Health<=0||!t||t.Health<=0||g.HeartwoodIsWaiting(t))return;
   if(!HardLocked&&(!Active(g)||g.IsMarkedPilotOracle(t)))return;
   var cam=Camera.main;if(!cam)return;
   Vector3 p=cam.WorldToScreenPoint(t.transform.position+Vector3.up*(t.Boss?2.4f:1.5f));
   if(p.z<=0)return;
   if(!tex){tex=Texture2D.whiteTexture;}
   float x=p.x,y=Screen.height-p.y;
   float half=Mathf.Clamp(Screen.height*.028f,14f,30f)*(1f+.06f*Mathf.Sin(Time.unscaledTime*6f));
   float th=Mathf.Max(2f,Screen.height*.004f);
   var old=GUI.color;var oldMatrix=GUI.matrix;
   GUI.color=HardLocked?new Color(1f,.92f,.4f,.98f):t.Boss?new Color(1f,.85f,.3f,.95f):new Color(1f,.38f,.28f,.92f);
   GUIUtility.RotateAroundPivot(45f,new Vector2(x,y));
   GUI.DrawTexture(new Rect(x-half,y-half,half*2,th),tex);
   GUI.DrawTexture(new Rect(x-half,y+half-th,half*2,th),tex);
   GUI.DrawTexture(new Rect(x-half,y-half,th,half*2),tex);
   GUI.DrawTexture(new Rect(x+half-th,y-half,th,half*2),tex);
   if(HardLocked){
    float inner=half*.55f;
    GUI.color=new Color(1f,1f,1f,.95f);
    GUI.DrawTexture(new Rect(x-inner,y-inner,inner*2,th),tex);
    GUI.DrawTexture(new Rect(x-inner,y+inner-th,inner*2,th),tex);
    GUI.DrawTexture(new Rect(x-inner,y-inner,th,inner*2),tex);
    GUI.DrawTexture(new Rect(x+inner-th,y-inner,th,inner*2),tex);
   }
   GUI.matrix=oldMatrix;
   if(HardLocked&&!t.Boss){
    float bw=Mathf.Max(56f,half*3.2f),bh=Mathf.Max(5f,th*1.4f),by=y+half*1.55f;
    GUI.color=new Color(.04f,.06f,.09f,.86f);
    GUI.DrawTexture(new Rect(x-bw*.5f,by,bw,bh+4f),tex);
    GUI.color=RealmGame.ElementColors[Mathf.Clamp(t.WeakElement,0,2)];
    GUI.DrawTexture(new Rect(x-bw*.5f+1f,by+1f,(bw-2f)*Mathf.Clamp01(t.Health/t.MaxHealth),bh-1f),tex);
    if(Enemy.PoiseSystem&&t.MaxPoise>0f){
     GUI.color=t.Broken?new Color(1f,.82f,.3f,.95f):new Color(.95f,.93f,.86f,.85f);
     GUI.DrawTexture(new Rect(x-bw*.5f+1f,by+bh+1f,(bw-2f)*(t.Broken?1f:Mathf.Clamp01(t.Poise/t.MaxPoise)),2f),tex);
    }
   }
   GUI.color=old;
  }
 }
}
