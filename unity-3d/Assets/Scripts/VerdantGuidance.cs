using Unity.Profiling;
using UnityEngine;

namespace LostRealms {
 public partial class RealmGame {
  internal enum VerdantStep { Inactive, Crossing, Shrine, Guards, Channel, Gate }

  static readonly ProfilerMarker VerdantGuidanceMarker = new ProfilerMarker("Lost Realms.Verdant Guidance HUD");
  static readonly ProfilerMarker VerdantMapObjectiveMarker = new ProfilerMarker("Lost Realms.Verdant Map Objective");
  bool verdantLanded,verdantSigilPracticed;
  static readonly Color VerdantCacheColor=new Color(.77f,.65f,1f);
  internal bool VerdantGuidanceActive => Screen==GameScreen.Playing&&VerdantRouteAvailable;
  bool VerdantRouteAvailable => Level==1&&World&&Player&&Adventure&&
   !(Crypt&&Crypt.Active)&&!InSanctumHub;

  internal VerdantStep GetVerdantGuidance(out Vector3 destination) {
   destination=default;
   if((Screen!=GameScreen.Playing&&Screen!=GameScreen.Paused)||!VerdantRouteAvailable||
    Adventure.Nodes.Count==0||World.Route.Count<2)return VerdantStep.Inactive;
   if(Adventure.Ready) {
    var gate=World.transform.Find("Realm gate");
    destination=gate?gate.position:World.Route[World.Route.Count-1];
    return VerdantStep.Gate;
   }

   if(!CheckpointActive&&!verdantLanded) {
    destination=World.Route[1];
    return VerdantStep.Crossing;
   }

   var shrine=Adventure.Nodes[0];
   destination=shrine.transform.position;
   if(!ExpansionChapter.NearPointOrModel(Player.transform.position,shrine.transform,6f))return VerdantStep.Shrine;
   return Adventure.CanActivate(shrine)?VerdantStep.Channel:VerdantStep.Guards;
  }

  void UpdateVerdantLanding() {
   if(verdantLanded||!VerdantGuidanceActive||!Player.Grounded||World.Route.Count<2)return;
   Vector3 origin=World.Route[0];
   Vector3 crossing=Vector3.ProjectOnPlane(World.Route[1]-origin,Vector3.up);
   verdantLanded=Vector3.Dot(Player.transform.position-origin,crossing)>=crossing.sqrMagnitude*.76f;
  }

  void ResetVerdantJourney(){
   verdantLanded=false;
   verdantSigilPracticed=false;
  }

  internal void RegisterVerdantPractice(){
   if(VerdantGuidanceActive&&Adventure.RewardClaimed&&BuildProgression.Has(Save,0))
    verdantSigilPracticed=true;
  }

  internal string VerdantCrossingInstruction(){
   var fromSpawn=Player.transform.position-World.Spawn;
   fromSpawn.y=0;
   if(fromSpawn.sqrMagnitude>=1.65f*1.65f||!Player.Grounded)return VerdantInputInstruction(GameAction.Jump);
   return InputBindings.ActiveDevice switch {
    InputDeviceKind.Touch=>"Use the movement stick to reach the edge.",
    InputDeviceKind.Keyboard=>"Use WASD to reach the edge.",
    _=>"Use the left stick to reach the edge."
   };
  }

  bool VerdantSigilWindup(){
   if(verdantSigilPracticed||!Adventure.RewardClaimed||!BuildProgression.Has(Save,0))return false;
   foreach(var foe in Enemies)
    if(foe&&foe.Health>0&&foe.isActiveAndEnabled&&foe.HasMeleeWarning&&
     (foe.transform.position-Player.transform.position).sqrMagnitude<=9f)return true;
   return false;
  }

  internal bool IsVerdantTrackedShrine(Transform target) => VerdantGuidanceActive&&Adventure.Nodes.Count>0&&
   Adventure.Nodes[0].transform==target;

  internal bool UsesVerdantDefenseCue(Enemy foe) => foe&&foe.UsesMeleeStrike&&VerdantGuidanceActive&&
   Adventure.Nodes.Count>0&&Adventure.Nodes[0].Guards.Contains(foe)&&
   ExpansionChapter.NearPointOrModel(Player.transform.position,Adventure.Nodes[0].transform,6f);

  internal bool VerdantParryCueActive() {
   foreach(var guard in Adventure.Nodes[0].Guards) {
    if(!guard||guard.Health<=0||!guard.isActiveAndEnabled||!guard.HasMeleeWarning)continue;
    if((guard.transform.position-Player.transform.position).sqrMagnitude<=9f)return true;
   }
   return false;
  }

  internal bool TryGetVerdantIntroBounds(VerdantStep step,out Rect card) {
   card=default;
   if(step!=VerdantStep.Crossing||!DialogueCard.Active||fieldMap||(Trial&&(Trial.Active||Trial.Completed)))return false;
   foreach(var foe in Enemies) {
    if(foe&&foe.Health>0&&foe.Telegraphing&&(foe.transform.position-Player.transform.position).sqrMagnitude<144f)return false;
   }

   card=new Rect(TouchRouter.LeftHanded?892:24,298,364,92);
   if(VerdantClearsTouchControls(card))return true;
   card.x=ResponsiveUi.VirtualWidth-card.xMax;
   if(VerdantClearsTouchControls(card))return true;
   card=default;
   return false;
  }

  internal bool TryGetVerdantCache(VerdantStep step,out Vector3 position) {
   position=default;
   if(step!=VerdantStep.Gate||!VerdantRouteAvailable||Adventure.RewardClaimed||!Adventure.Branch)return false;
   position=Adventure.SecretPosition;
   return true;
  }

  void DrawVerdantCacheHint(VerdantStep step) {
   if(Event.current.type!=EventType.Repaint||fieldMap||(Trial&&(Trial.Active||Trial.Completed))||
    !TryGetVerdantCache(step,out var position))return;
   if((position-Player.transform.position).sqrMagnitude>324f)return;
   foreach(var foe in Enemies)
    if(foe&&foe.Health>0&&foe.Telegraphing&&(foe.transform.position-Player.transform.position).sqrMagnitude<144f)return;
   var card=new Rect(TouchRouter.LeftHanded?892:24,298,364,48);
   if(!VerdantClearsTouchControls(card))return;
   Panel(card.x,card.y,card.width,card.height);
   bool rtl=GameLanguage.IsArabic;
   Box(new Rect(rtl?card.xMax-3:card.x,card.y+7,3,34),VerdantCacheColor);
   float textX=rtl?card.x+43:card.x+15;
   Text(textX,card.y+3,306,20,"Optional: Explorer’s Cache",small);
   Text(textX,card.y+24,306,20,Save.relics.Contains(0)?"Gold and gems on the side island.":"Dawn Sigil, gold and gems.",small);
   if(CameraRig)DrawVerdantDirection(new Vector2(rtl?card.x+23:card.xMax-21,card.center.y),position-Player.transform.position,VerdantCacheColor);
  }

  void DrawVerdantCacheMap(Rect map,Vector2 point,bool detailed) {
   if(Event.current.type!=EventType.Repaint)return;
   Box(new Rect(point.x-5,point.y-5,10,10),new Color(.03f,.04f,.08f,.94f));
   Box(new Rect(point.x-3,point.y-3,6,6),VerdantCacheColor);
   if(detailed) {
    float x=point.x-109;
    if(x<map.xMin)x=point.x+9;
    Text(x,point.y-10,100,20,"Explorer’s Cache",tinyC);
   }
  }

  internal bool TryGetVerdantNoticeBounds(Rect intro,out Rect notice) {
   if(intro.width>0) {
    notice=new Rect(intro.x,intro.yMax+8,364,57);
    return VerdantClearsTouchControls(notice);
   }
   notice=new Rect(TouchRouter.LeftHanded?892:24,352,364,57);
   if(VerdantClearsTouchControls(notice))return true;
   notice.x=ResponsiveUi.VirtualWidth-notice.xMax;
   return VerdantClearsTouchControls(notice);
  }

  static bool VerdantClearsTouchControls(Rect card) {
   if(!Application.isMobilePlatform&&!Application.isEditor)return true;
   for(int i=0;i<8;i++)if(card.Overlaps(TouchRouter.ActionRect(i)))return false;
   return true;
  }

  void DrawVerdantIntro(Rect card) {
   if(!DialogueCard.TryGetActiveLine(out var speaker,out var line))return;
   Panel(card.x,card.y,card.width,card.height);
   bool rtl=GameLanguage.IsArabic;
   Box(new Rect(rtl?card.xMax-3:card.x,card.y+12,3,card.height-24),MenuGold);
   float speakerX=rtl?card.x+104:card.x+15;
   GUI.color=MenuGold;
   Text(speakerX,card.y+10,card.width-119,28,speaker,small);
   GUI.color=Color.white;
   Text(card.x+15,card.y+40,card.width-30,42,line,small);
   float buttonX=rtl?card.x+12:card.xMax-88;
   if(HudButton(new Rect(buttonX,card.y+7,76,32),"CLOSE"))DialogueCard.Dismiss();
  }

  void DrawVerdantGuidance(VerdantStep step,Vector3 destination) {
   if(Event.current.type!=EventType.Repaint)return;
   using(VerdantGuidanceMarker.Auto()) {
    var titleText=step switch {
     VerdantStep.Crossing=>"Cross to the next island",
     VerdantStep.Guards=>"Clear the shrine patrol",
     VerdantStep.Gate=>"Reach the realm gate",
     _=>"Restore the trail shrine"
    };
    bool sigilCue=step==VerdantStep.Gate&&VerdantSigilWindup();
    bool parryCue=sigilCue||(step==VerdantStep.Guards&&VerdantParryCueActive());
    if(sigilCue)titleText="Try the Dawn Sigil";
    float restoration=0;
    bool paused=false;
    var instruction=step switch {
     VerdantStep.Crossing=>VerdantCrossingInstruction(),
     VerdantStep.Guards=>parryCue?VerdantInputInstruction(GameAction.Parry):"Watch for red attack rings.",
     VerdantStep.Channel=>VerdantShrineInstruction(out restoration,out paused),
     VerdantStep.Gate=>sigilCue?VerdantInputInstruction(GameAction.Parry):VerdantGateInstruction(destination),
     _=>"Follow the trail to the shrine."
    };

    const float x=24,y=211,width=364;
    Panel(x,y,width,78);
    bool rtl=GameLanguage.IsArabic;
    Box(new Rect(rtl?x+width-3:x,y+12,3,54),parryCue?new Color(1f,.72f,.41f):Accent);
    float textX=rtl?x+43:x+15;
    Text(textX,y+10,306,24,titleText,label);
    Text(textX,y+36,306,30,instruction,small);

    if(step==VerdantStep.Channel) {
     Box(new Rect(textX,y+65,306,6),new Color(.04f,.10f,.09f,.94f));
     float fillWidth=306*restoration;
     if(fillWidth>0)Box(new Rect(rtl?textX+306-fillWidth:textX,y+65,fillWidth,6),paused?MenuGold:Accent);
    }
    if(parryCue||!CameraRig)return;
    Vector3 direction=destination-Player.transform.position;
    direction.y=0;
    if(direction.sqrMagnitude<2.25f)return;
    DrawVerdantDirection(new Vector2(rtl?x+23:x+width-21,y+37),direction,Accent);

    if(step==VerdantStep.Crossing&&TryGetVerdantLandingPin(destination,out var pin)) {
     var savedMatrix=GUI.matrix;
     var outline=new Color(.02f,.09f,.08f,.95f);
     Box(new Rect(pin.x-3,pin.y+8,6,16),outline);
     Box(new Rect(pin.x-1,pin.y+8,2,13),Accent);
     GUI.matrix=savedMatrix*RotationAt(pin,45f);
     Box(new Rect(pin.x-12,pin.y-12,24,24),outline);
     Box(new Rect(pin.x-9,pin.y-9,18,18),Accent);
     Box(new Rect(pin.x-6,pin.y-6,12,12),outline);
     Box(new Rect(pin.x-2.5f,pin.y-2.5f,5,5),Color.white);
     GUI.matrix=savedMatrix;
    }
   }
  }

  void DrawVerdantDirection(Vector2 pivot,Vector3 direction,Color color) {
   float angle=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg-CameraRig.Yaw;
   var savedMatrix=GUI.matrix;
   var arrow=savedMatrix*RotationAt(pivot,angle);
   GUI.matrix=arrow;
   Box(new Rect(pivot.x-1,pivot.y-2,2,10),color);
   GUI.matrix=arrow*RotationAt(new Vector2(pivot.x,pivot.y-6),45f);
   Box(new Rect(pivot.x-5,pivot.y-11,8,2),color);
   Box(new Rect(pivot.x-5,pivot.y-11,2,8),color);
   GUI.matrix=savedMatrix;
  }

  internal string VerdantShrineInstruction(out float restoration,out bool paused) {
   restoration=0;
   paused=false;
   var shrine=Adventure.Nodes[0];
   if(!shrine.InRestorationRange(Player))return "Move closer to the shrine.";
   restoration=shrine.RestorationProgress(Save);
   if(!ExpansionNode.SteadyForRestoration(Player)) {
    paused=restoration>0;
    return Player.Grounded?"Stand still beside the shrine.":"Land beside the shrine.";
   }
   return "Restoring the trail shrine…";
  }

  internal string VerdantGateInstruction(Vector3 destination) {
   const string direction="Gate marked on the field map.";
   if((Player.transform.position-destination).sqrMagnitude>36f)return direction;
   var gate=World.transform.Find("Realm gate");
   if(!gate||!gate.TryGetComponent<TeleportGateController>(out var portal))return direction;
   return portal.State switch {
    GateState.Locked or GateState.Activating=>"The portal is opening.",
    GateState.Active=>"Step into the open portal.",
    _=>direction
   };
  }

  internal static string VerdantMapLabel(VerdantStep step)=>step switch {
   VerdantStep.Inactive=>null,
   VerdantStep.Crossing=>"First landing",
   VerdantStep.Gate=>"Realm gate",
   _=>"Trail shrine"
  };

  internal string VerdantMapButton(InputDeviceKind device) {
   if(device==InputDeviceKind.Touch)
    return GameLanguage.Translate(fieldMap?"Close field map":"Field map");
   var binding=InputBindings.Prompt(GameAction.FieldMap,Save,device);
   return fieldMap
    ? GameLanguage.FormatKey("verdant.map.close.binding","Close map {0}",binding)
    : GameLanguage.FormatKey("verdant.map.open.binding","Map {0}",binding);
  }

  void DrawVerdantMapTarget(Rect map,Vector2 point,bool detailed,VerdantStep step) {
   if(Event.current.type!=EventType.Repaint)return;
   using var marker=VerdantMapObjectiveMarker.Auto();
   var savedMatrix=GUI.matrix;
   GUI.matrix=savedMatrix*RotationAt(point,45f);
   float radius=detailed?8:5;
   Box(new Rect(point.x-radius-2,point.y-radius-2,2*radius+4,2*radius+4),new Color(.02f,.09f,.08f,.95f));
   Box(new Rect(point.x-radius,point.y-radius,2*radius,2*radius),MenuGold);
   Box(new Rect(point.x-2,point.y-2,4,4),Color.white);
   GUI.matrix=savedMatrix;
   if(!detailed)return;
   float y=point.y-11;
   float width=map.width<300?96:118;
   float left=point.x-16-width,right=point.x+16;
   float labelX=(GameLanguage.IsArabic&&left>=map.xMin)||right+width>map.xMax?left:right;
   labelX=Mathf.Clamp(labelX,map.xMin,map.xMax-width);
   Panel(labelX,y,width,22);
   Text(labelX+4,y,width-8,22,VerdantMapLabel(step),tinyC);
  }

  internal bool TryGetVerdantLandingPin(Vector3 destination,out Vector2 pin) {
   pin=default;
   var camera=Camera.main;
   if(fieldMap||!camera)return false;
   Vector3 approach=Vector3.ProjectOnPlane(destination-World.Route[0],Vector3.up).normalized;
   Vector3 point=destination-approach*2.5f+Vector3.up*1.25f;
   var screenPoint=camera.WorldToScreenPoint(point);
   pin=ResponsiveUi.ScreenToVirtual(new Vector2(screenPoint.x,UnityEngine.Screen.height-screenPoint.y));
   return screenPoint.z>0&&pin.x>=410&&pin.x<=970&&pin.y>=145&&pin.y<=455&&
    VerdantClearsTouchControls(new Rect(pin.x-18,pin.y-18,36,42));
  }

  static Matrix4x4 RotationAt(Vector2 pivot,float angle) =>
   Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-pivot);

  internal string VerdantInputInstruction(GameAction action) {
   bool parry=action==GameAction.Parry;
   var device=InputBindings.ActiveDevice;
   if(device==InputDeviceKind.Touch)return parry?"Tap Parry just before impact.":"Tap Jump twice to cross.";
   var binding=InputBindings.KeyFor(Save,action);
   if(verdantInputHint!=null&&action==verdantHintAction&&device==verdantHintDevice&&binding==verdantHintBinding&&GameLanguage.Version==verdantHintLanguage)
    return verdantInputHint;
   verdantHintAction=action;
   verdantHintDevice=device;
   verdantHintBinding=binding;
   verdantHintLanguage=GameLanguage.Version;
   string prompt=InputBindings.Prompt(action,Save,device);
   verdantInputHint=parry?GameLanguage.FormatKey("verdant.parry.hint","Parry {0} just before impact.",prompt)
    :GameLanguage.FormatKey("verdant.jump.hint","Press {0} twice to jump.",prompt);
   return verdantInputHint;
  }
  string verdantInputHint;
  GameAction verdantHintAction;
  InputDeviceKind verdantHintDevice;
  KeyCode verdantHintBinding;
  int verdantHintLanguage;
 }
}
