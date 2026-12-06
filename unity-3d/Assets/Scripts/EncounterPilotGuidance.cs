using Unity.Profiling;
using UnityEngine;

namespace LostRealms {
 public partial class RealmGame {
  static readonly ProfilerMarker EncounterPilotMarker=new ProfilerMarker("Lost Realms.Encounter Pilot HUD");
  StormWindWindow[] pilotWinds;
  StormWindWindow pilotWind;
  StormCircuit pilotCircuit;
  AstralRoute pilotRoute;
  ExplosiveBarrel pilotBarrel;
  Enemy pilotOracle;
  float nextPilotScan;
  Transform campaignGate, campaignTarget;
  string campaignHeading, campaignInstruction;
  bool HasCampaignCue=>campaignTarget&&!(Crypt&&Crypt.Active);

  void BindEncounterPilot(){
   pilotWinds=Storm?World.GetComponentsInChildren<StormWindWindow>():null;
   pilotWind=null;
   pilotCircuit=null;
   pilotRoute=null;
   pilotBarrel=null;
   pilotOracle=null;
   var portal=World.GetComponentInChildren<TeleportGateController>();
   campaignGate=portal?portal.transform:null;
   campaignTarget=null;
   nextPilotScan=0;
  }

  void UpdateEncounterPilot(){
   if(Elapsed<nextPilotScan||!Player)return;
   nextPilotScan=Elapsed+.18f;
   Vector3 pos=Player.transform.position;
   UpdateCampaignObjective(pos);
   if(Level==13){
    pilotBarrel=null;
    float best=100f;
    foreach(var barrel in ExplosiveBarrel.All){
     if(!barrel||!barrel.EncounterLane||!barrel.transform.IsChildOf(World.transform))continue;
     Vector3 offset=barrel.transform.position-pos;
     if(Mathf.Abs(offset.y)>3||offset.sqrMagnitude>=best)continue;
     best=offset.sqrMagnitude;pilotBarrel=barrel;
    }
   }
   if(Storm){
    pilotCircuit=null;
    float best=100f;
    foreach(var circuit in Storm.Circuits){
     float distance=(circuit.transform.position-pos).sqrMagnitude;
     if(circuit.Completed||distance>=best)continue;
     pilotCircuit=circuit;best=distance;
    }
    pilotWind=null;best=float.MaxValue;
    if(pilotWinds!=null)foreach(var wind in pilotWinds){
     if(!wind||!wind.ReadableFrom(pos))continue;
     float distance=(wind.transform.position-pos).sqrMagnitude;
     if(distance>=best)continue;
     pilotWind=wind;best=distance;
    }
   }
   if(Astral){
    pilotRoute=null;
    float best=14f*14f;
    foreach(var route in Astral.Mechanisms){
     float distance=(route.transform.position-pos).sqrMagnitude;
     if(distance>=best||(!route.Shifting&&route.Attuned[0]&&route.Attuned[1]))continue;
     pilotRoute=route;best=distance;
    }
    pilotOracle=null;best=14f*14f;
    foreach(var foe in Enemies){
     if(!foe||foe.Kind!=30||foe.Health<=0||!foe.gameObject.activeInHierarchy)continue;
     float distance=(foe.transform.position-pos).sqrMagnitude;
     if(distance>=best)continue;
     pilotOracle=foe;best=distance;
    }
   }
  }

  internal bool TryBrimstoneRampart(out ExpansionNode pending){
   pending=null;
   if(Level!=12||!Adventure||!Player||(Crypt&&Crypt.Active))return false;
   float best=float.MaxValue;
   Vector3 origin=Player.transform.position;
   foreach(var node in Adventure.Nodes){
    if(!node||node.Completed)continue;
    float distance=(node.transform.position-origin).sqrMagnitude;
    if(distance>=best)continue;
    pending=node;best=distance;
   }
   return pending;
  }

  internal bool TryGorgeCameraFocus(out Vector3 position){
   position=default;
   if(Level!=13||Screen!=GameScreen.Playing||!pilotBarrel||!Player)return false;
   position=pilotBarrel.transform.position;
   return !(Crypt&&Crypt.Active);
  }

  internal bool IsMarkedPilotOracle(Enemy foe)=>TryPilotOracleBounds(foe,out _);
  internal bool IsPilotAstralShift(Transform target)=>
   pilotRoute&&target==pilotRoute.Bridge;
  bool EncounterPilotHasCue=>Level==12||Level==13&&pilotBarrel||Storm&&(pilotCircuit||pilotWind)||Astral&&(pilotRoute||pilotOracle);

  bool TryPilotOracleBounds(Enemy foe,out Rect bounds){
   bounds=default;
   if(!foe||foe!=pilotOracle||foe.Health<=0||fieldMap||!Camera.main)return false;
   var point=Camera.main.WorldToViewportPoint(foe.transform.position+Vector3.up*2.9f);
   if(point.z<=0||point.x<.33f||point.x>.74f||point.y<.25f||point.y>.76f)return false;
   bounds=new Rect(point.x*1280-64,(1-point.y)*720-25,128,27);
   return VerdantClearsTouchControls(bounds);
  }

  bool TryPilotCue(out string heading,out string instruction,out Vector3? direction,out float timer){
   heading=instruction=null;direction=null;timer=-1f;
   if(Level==12&&TryBrimstoneRampart(out var rampart)){
    heading=GameLanguage.FormatKey("pilot.rampart.number","Rampart {0}",rampart.Order+1);
    instruction=Vector3.Distance(Player.transform.position,rampart.transform.position)>7f
     ?"Find the marked rampart on the map.":Adventure.CanActivate(rampart)
     ?"Stand still beside the banner.":"Clear the rampart defenders.";
    direction=rampart.transform.position;return true;
   }
   if(Level==13&&pilotBarrel){
    heading="Powder barrel lane";
    instruction="Hit a barrel from range to chain the blast.";
    direction=pilotBarrel.transform.position;return true;
   }
   if(Storm){
    if(pilotCircuit&&pilotCircuit.TryBlockingGuard(Player.transform.position,out var guard)){
     heading="Relay blocked";
     instruction="Defeat the marked conductor guard.";
     direction=guard.transform.position;return true;
    }
    if(pilotWind){
     heading=pilotWind.Gusting?"Gust crossing":pilotWind.Warning?"Wind rising":"Calm crossing";
     instruction=pilotWind.Gusting?"Wait on the terrace.":pilotWind.Warning?"Hold for the next calm.":"Cross while the wind is calm.";
     timer=pilotWind.SecondsToChange/(pilotWind.Warning?1.5f:pilotWind.Gusting?2.5f:4f);return true;
    }
   }
   if(pilotRoute){
    var route=pilotRoute;
    heading="Sun and Moon bridge";
    if(route.Shifting){
     instruction=route.Occupied?"Bridge occupied. Wait for it to clear."
      :route.RequestedSide==0?"Bridge shifting to Moon. Wait here.":"Bridge shifting to Sun. Wait here.";
     timer=route.ShiftRemaining;
     return true;
    }
    if(route.SelectedPad>=0&&route.SelectedPad!=route.Side&&route.Occupied){
     instruction="Bridge occupied. Wait for it to clear.";return true;
    }
    if(route.Attuned[0]&&route.Attuned[1])return false;
    if(route.Attuned[route.Side]){
     instruction=route.Occupied?"Bridge occupied. Wait for it to clear."
      :route.Side==0?"Stand on Sun to reach its court.":"Stand on Moon to reach its court.";
     direction=route.PadPosition(1-route.Side);
    }else{
     Vector3 focus=route.Focuses[route.Side].position;
     bool guarded=(focus-Player.transform.position).sqrMagnitude<64f&&route.Guarded(route.Side);
     instruction=guarded?"Clear the court guards before attuning.":
      route.Side==0?"Moon aligned. Reconnect its focus.":"Sun aligned. Reconnect its focus.";
     direction=focus;
    }
    return true;
   }
   return false;
  }

  void UpdateCampaignObjective(Vector3 origin){
   campaignTarget=null;
   if(!World||Level==1||Level==12||InSanctumHub||(Crypt&&Crypt.Active))return;
   float nearest=float.PositiveInfinity;
   if(World.Exploration){
    // A ward or boss cue should take priority when the player enters the arena.
    var boss=World.IsBoss?Enemies.Find(foe=>foe&&foe.Boss&&foe.Health>0):null;
    if(boss&&(boss.transform.position-origin).sqrMagnitude<30f*30f){
     if(Astral&&boss.AstralWard&&boss.BossPhase>=1&&boss.BossPhase<=Astral.Seals.Count){
      int element=boss.BossPhase-1;
      TrackObjective(Astral.Seals[element],WardNames[element],"Match the ward's element and stand at its focus.",origin,ref nearest);
     }else if(Storm&&Storm.ConductorReady){
      foreach(var rod in Storm.ArenaRods)TrackObjective(rod,"Storm conductor","Stand beside the conductor to ground lightning.",origin,ref nearest);
     }else TrackObjective(boss.transform,"Guardian","Strike during the guardian's recovery.",origin,ref nearest);
     return;
    }
    if(Storm)foreach(var court in Storm.Circuits)if(court&&!court.Completed)
     TrackObjective(court.transform,"Conductor court","Follow the court marker on the field map.",origin,ref nearest);
    if(Astral)foreach(var route in Astral.Mechanisms)if(route&&(!route.Attuned[0]||!route.Attuned[1]))
     TrackObjective(route.transform,"Observatory","Find the marked Sun and Moon bridge.",origin,ref nearest);
    if(campaignTarget)return;
    foreach(var find in World.Exploration.Finds)if(find&&find.Key&&!find.Claimed)
     TrackObjective(find.transform,find.Title,"Find the next gate key on the field map.",origin,ref nearest);
    if(campaignTarget)return;
    if(boss){TrackObjective(boss.transform,"Guardian","Follow the guardian marker to the arena.",origin,ref nearest);return;}
   }else if(Adventure){
    foreach(var node in Adventure.Nodes){
     if(!node||node.Completed||(Adventure.Definition.Ordered&&node.Order!=Adventure.CompletedCount))continue;
     string heading=node.Element>=0?WardNames[node.Element]:Adventure.Definition.Label;
     string instruction=node.Element>=0&&Player.Power!=node.Element?"Match the element of the marked objective.":
      (node.transform.position-origin).sqrMagnitude>49f?"Follow the marked objective on the field map.":
      Adventure.CanActivate(node)?"Stand still beside the objective.":"Clear the defenders before restoring it.";
     TrackObjective(node.transform,heading,instruction,origin,ref nearest);
    }
    if(campaignTarget)return;
    if(World.IsBoss){
     var boss=Enemies.Find(foe=>foe&&foe.Boss&&foe.Health>0);
     if(boss){TrackObjective(boss.transform,"Guardian","Follow the guardian marker to the arena.",origin,ref nearest);return;}
    }
   }
   if(GateOpen())TrackObjective(campaignGate,"Realm gate","Follow the gate marker and step through.",origin,ref nearest);
  }

  void TrackObjective(Transform target,string heading,string instruction,Vector3 origin,ref float nearest){
   if(!target)return;
   float distance=(target.position-origin).sqrMagnitude;
   if(distance>=nearest)return;
   nearest=distance;
   campaignTarget=target;
   campaignHeading=heading;
   campaignInstruction=instruction;
  }

  void DrawEncounterPilot(){
   if(Event.current.type!=EventType.Repaint||(!EncounterPilotHasCue&&!HasCampaignCue)||!Player||(Crypt&&Crypt.Active))return;
   using var sample=EncounterPilotMarker.Auto();
   bool rtl=GameLanguage.IsArabic;
   bool contextual=TryPilotCue(out var heading,out var instruction,out var direction,out float timer);
   if(contextual||(HasCampaignCue&&!(heartwoodGuardian&&heartwoodGuardian.Health>0))){
    if(!contextual){heading=campaignHeading;instruction=campaignInstruction;direction=campaignTarget.position;}
    Rect card=TouchRouter.LeftHanded&&!fieldMap?new Rect(892,262,364,70):new Rect(24,224,364,70);
    if(VerdantClearsTouchControls(card)){
     Panel(card.x,card.y,card.width,card.height);
     Box(new Rect(rtl?card.xMax-3:card.x,card.y+9,3,52),Accent);
     float x=rtl?card.x+43:card.x+15;
     Text(x,card.y+6,306,24,heading,label);
     Text(x,card.y+32,306,26,instruction,label);
     if(direction.HasValue&&CameraRig){
      Vector3 delta=direction.Value-Player.transform.position;
      if(delta.sqrMagnitude>1)DrawVerdantDirection(new Vector2(rtl?card.x+23:card.xMax-21,card.center.y),delta,Accent);
     }
     if(timer>=0){
      float width=306*Mathf.Clamp01(timer);
      Box(new Rect(x,card.y+60,306,4),new Color(.035f,.06f,.10f,.95f));
      Box(new Rect(rtl?x+306-width:x,card.y+60,width,4),Accent);
     }
    }
   }
   if(TryPilotOracleBounds(pilotOracle,out var labelBounds)){
    Panel(labelBounds.x,labelBounds.y,labelBounds.width,labelBounds.height);
    Text(labelBounds.x+3,labelBounds.y,122,24,"HEALER",tinyC);
    Box(new Rect(labelBounds.x+12,labelBounds.yMax-2,104,4),new Color(.03f,.05f,.09f,.95f));
    Box(new Rect(labelBounds.x+12,labelBounds.yMax-2,104*Mathf.Clamp01(pilotOracle.Health/pilotOracle.MaxHealth),4),new Color(.55f,.87f,1f));
   }
  }
 }
}
