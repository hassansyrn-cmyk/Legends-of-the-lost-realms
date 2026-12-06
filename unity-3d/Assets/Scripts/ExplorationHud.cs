using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Unified 25-chapter minimap + expandable field map overlay across linear & exploration realms.
 public partial class RealmGame {
  bool fieldMap;

  void UnifiedMapHud(VerdantStep step, Vector3 destination) {
   if (!World || !Player) return;
   var explore = World.Exploration;
   string mapBtn = step!=VerdantStep.Inactive ? VerdantMapButton(InputBindings.ActiveDevice)
    : (fieldMap ? "CLOSE MAP " : "MAP ") + InputBindings.Prompt(GameAction.FieldMap, Save);

   if (explore != null) {
    if (HudButton(new Rect(1035, 78, 225, 36), mapBtn)) fieldMap = !fieldMap;
    if (!fieldMap) {
     DrawCompactMinimap(new Rect(1028, 120, 232, 134), explore);
     return;
    }
    DrawExpandedExplorationMap(new Rect(850, 124, 410, 290), explore);
    return;
   }

   if (HudButton(new Rect(1035, 78, 225, 34), mapBtn)) fieldMap = !fieldMap;
   if (NavigationRoute.Count < 2) return;
   if (!fieldMap) {
    DrawCompactRouteMinimap(new Rect(1028, 118, 232, 136), step, destination);
   } else {
    DrawExpandedRouteMap(new Rect(850, 124, 410, 290), step, destination);
   }
  }

  void DrawCompactMinimap(Rect panel, RealmExploration explore) {
   Panel(panel.x, panel.y, panel.width, panel.height);
   Rect map = new Rect(panel.x + 8, panel.y + 8, panel.width - 16, panel.height - 16);
   PlotExploration(map, explore, false);
  }

  void DrawExpandedExplorationMap(Rect panel, RealmExploration explore) {
   Panel(panel.x, panel.y, panel.width, panel.height);
   bool narrow=panel.width<300;
   float plotTop=narrow?47:14;
   Rect map = new Rect(panel.x + 16, panel.y + plotTop, panel.width - 32, panel.height - plotTop - (narrow?22:32));
   PlotExploration(map, explore, true);
   if(narrow)Text(panel.x+16,panel.y+18,panel.width-32,26,HasCampaignCue?campaignHeading:"FIELD MAP",smallC);
   else Text(panel.x + 16, panel.yMax - 26, panel.width - 32, 19,
    HasCampaignCue ? campaignHeading : "GOLD: GOAL   BLUE: VISITED   GREEN: YOU", tinyC);
  }

  void PlotExploration(Rect map, RealmExploration explore, bool showLinks) {
   float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
   foreach (var site in explore.Sites) {
    if (!site) continue;
    var p = site.transform.position;
    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
    minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
   }
   float scale = Mathf.Min(map.width / Mathf.Max(20f, maxX - minX + 20f), map.height / Mathf.Max(20f, maxZ - minZ + 20f));
   Vector2 Project(Vector3 p) => new Vector2(map.center.x + (p.x - (minX + maxX) * 0.5f) * scale, map.center.y - (p.z - (minZ + maxZ) * 0.5f) * scale);

   if (showLinks) {
    foreach (var link in explore.Links) {
     var a = explore.Sites[link.x]; var b = explore.Sites[link.y];
     if (!a || !b || (!a.Visited && !b.Visited)) continue;
     Vector2 from = Project(a.transform.position), to = Project(b.transform.position);
     int dots = Mathf.CeilToInt(Vector2.Distance(from, to) / 5f);
     for (int i = 0; i <= dots; i++) {
      var p = Vector2.Lerp(from, to, i / (float)Mathf.Max(1, dots));
      Box(new Rect(p.x - 1, p.y - 1, 2, 2), new Color(0.3f, 0.53f, 0.66f, 0.75f));
     }
    }
   }
   foreach (var site in explore.Sites) {
    if (!site || !site.Visited) continue;
    var p = Project(site.transform.position);
    Box(new Rect(p.x - 4, p.y - 4, 8, 8), site.Objective ? new Color(0.95f, 0.76f, 0.35f) : new Color(0.3f, 0.7f, 0.86f));
   }
   foreach (var find in explore.Finds) {
    if (!find || find.Claimed) continue;
    var site = find.GetComponentInParent<ExplorationSite>();
    if (!site || !site.Visited) continue;
    var p = Project(find.transform.position);
    Text(p.x - 10, p.y - 14, 20, 22, find.Key ? "K" : "+", tinyC);
   }
   if (explore.GateRevealed) {
    var p = Project(explore.GatePosition);
    Text(p.x - 25, p.y - 15, 50, 22, "GATE", tinyC);
   }
   if (Crypt && Crypt.Entrance) {
    var dp = Project(Crypt.Entrance.position);
    Box(new Rect(dp.x - 3, dp.y - 3, 6, 6), new Color(0.45f, 0.96f, 0.72f));
   }
   if(HasCampaignCue)DrawCampaignMapMarker(map,Project(campaignTarget.position));
   var hero = Project(Player.transform.position);
   Box(new Rect(hero.x - 3.5f, hero.y - 3.5f, 7, 7), new Color(0.35f, 1f, 0.5f));
   var tip = Project(Player.transform.position + Player.transform.forward * 4f);
   Box(new Rect(tip.x - 1.5f, tip.y - 1.5f, 3, 3), Color.white);
  }

  void DrawCompactRouteMinimap(Rect panel, VerdantStep step, Vector3 destination) {
   Panel(panel.x, panel.y, panel.width, panel.height);
   Text(panel.x + 12, panel.y + 8, 160, 16, Crypt && Crypt.Active ? "DUNGEON MAP" : "REALM MAP", tinyC);
   Rect map = new Rect(panel.x + 10, panel.y + 24, panel.width - 20, panel.height - 32);
   PlotRouteMap(map, false, step, destination);
  }

  void DrawExpandedRouteMap(Rect panel, VerdantStep step, Vector3 destination) {
   Panel(panel.x, panel.y, panel.width, panel.height);
   bool narrow = panel.width < 300;
   float headerY = narrow ? 23 : 10;
   float plotTop = narrow ? 53 : 34;
   float footer = narrow ? 42 : 24;
   Text(panel.x + 20, panel.y + headerY, Mathf.Min(260,panel.width - 40), 24, $"{Titles[Level - 1]} - FIELD MAP", narrow ? smallC : small);
   Rect map = new Rect(panel.x + 16, panel.y + plotTop, panel.width - 32, panel.height - plotTop - footer - 6);
   PlotRouteMap(map, true, step, destination);
   if (step != VerdantStep.Inactive) {
    if (Trial) Text(panel.x + 20, panel.yMax - footer, 135, 18, "CYAN: TRIAL", tinyC);
   } else if (HasCampaignCue) {
    Text(panel.x + 16, panel.yMax - 24, panel.width - 32, 18, campaignHeading, tinyC);
   } else {
    Text(panel.x + 16, panel.yMax - 24, panel.width - 32, 18, "GOLD: OBJECTIVE   CYAN: TRIAL   VIOLET: PUZZLE   WHITE: GATE", tinyC);
   }
  }

  void PlotRouteMap(Rect rect, bool detailed, VerdantStep step, Vector3 destination) {
   float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
   foreach (var n in NavigationRoute) {
    minX = Mathf.Min(minX, n.x); maxX = Mathf.Max(maxX, n.x);
    minZ = Mathf.Min(minZ, n.z); maxZ = Mathf.Max(maxZ, n.z);
   }
   if (Adventure && Adventure.Branch) {
    Vector3 bp = Adventure.Branch.position;
    minX = Mathf.Min(minX, bp.x); maxX = Mathf.Max(maxX, bp.x);
    minZ = Mathf.Min(minZ, bp.z); maxZ = Mathf.Max(maxZ, bp.z);
   }
   minX -= 4f; maxX += 4f; minZ -= 4f; maxZ += 6f;
   float spanX = Mathf.Max(1f, maxX - minX), spanZ = Mathf.Max(1f, maxZ - minZ);
   float scale = Mathf.Min(rect.width / spanX, rect.height / spanZ);
   float ox = rect.x + rect.width * 0.5f, oz = rect.y + rect.height * 0.5f;
   Vector2 ToPad(Vector3 w) => new Vector2(ox + (w.x - (minX + maxX) * 0.5f) * scale, oz + (w.z - (minZ + maxZ) * 0.5f) * scale);

   for (int i = 0; i < NavigationRoute.Count; i++) {
    Vector2 p = ToPad(NavigationRoute[i]);
    Box(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), new Color(1f, 0.8f, 0.3f, 0.72f));
   }
   if (Adventure) {
    foreach (var node in Adventure.Nodes) {
     if (!node) continue;
     Vector2 np = ToPad(node.transform.position);
     Box(new Rect(np.x - 3.5f, np.y - 3.5f, 7, 7), node.Completed ? new Color(0.35f, 0.9f, 0.5f) : new Color(1f, 0.78f, 0.25f));
    }
    if (Adventure.Branch) {
     Vector2 bp = ToPad(Adventure.Branch.position);
     Box(new Rect(bp.x - 3.5f, bp.y - 3.5f, 7, 7), new Color(1f, 0.65f, 0.25f));
    }
   }
   if (Trial) {
    Vector2 tp = ToPad(Trial.ShrinePosition);
    Box(new Rect(tp.x - 3f, tp.y - 3f, 6, 6), new Color(0.35f, 0.9f, 1f));
   }
   foreach (var pz in RealmPuzzles.Sites) {
    if (!pz) continue;
    Vector2 zp = ToPad(pz.Center);
    Box(new Rect(zp.x - 3f, zp.y - 3f, 6, 6), pz.IsSolved ? new Color(0.35f, 0.9f, 0.5f) : new Color(0.76f, 0.48f, 1f));
   }
   if (Crypt && Crypt.Entrance) {
    Vector2 dp = ToPad(Crypt.Entrance.position);
    Box(new Rect(dp.x - 3.5f, dp.y - 3.5f, 7, 7), new Color(0.45f, 0.96f, 0.72f));
   }

   if (step != VerdantStep.Gate) {
    Vector3 gatePos = NavigationRoute[NavigationRoute.Count - 1]; gatePos.z += 5f;
    Vector2 gp = ToPad(gatePos);
    bool sealedVerdantGate = step != VerdantStep.Inactive;
    Box(new Rect(gp.x - 4, gp.y - 4, 8, 8), sealedVerdantGate ? new Color(.65f,.68f,.69f) : new Color(.95f,.95f,1f));
    if (detailed) {
     if (sealedVerdantGate) Text(gp.x - 56, gp.y + 5, 112, 16, "Sealed gate", tinyC);
     else Text(gp.x - 23, gp.y + 8, 50, 16, Crypt && Crypt.Active ? "OATH" : "GATE", tinyC);
    }
   }

   foreach (var foe in Enemies) {
    if (!foe || !foe.gameObject.activeInHierarchy || foe.Health <= 0 || Vector3.Distance(foe.transform.position, Player.transform.position) > 60f) continue;
    Vector2 ep = ToPad(foe.transform.position);
    Box(new Rect(ep.x - 2, ep.y - 2, 4, 4), foe.Boss ? new Color(1, 0.3f, 0.3f) : new Color(1, 0.5f, 0.5f, 0.9f));
   }
   if (TryGetVerdantCache(step, out var cache)) DrawVerdantCacheMap(rect, ToPad(cache), detailed);
   if (TryBrimstoneRampart(out var rampart)&&Event.current.type==EventType.Repaint) {
    var p=ToPad(rampart.transform.position);
    Box(new Rect(p.x-8,p.y-8,16,16),new Color(.05f,.03f,.03f,.96f));
    Box(new Rect(p.x-6,p.y-6,12,12),new Color(1f,.65f,.36f));
    Box(new Rect(p.x-3,p.y-3,6,6),Color.white);
    if(detailed)Text(p.x+12,p.y-10,110,20,GameLanguage.FormatKey("pilot.rampart.number","Rampart {0}",rampart.Order+1),tinyC);
   }
   if (step != VerdantStep.Inactive) DrawVerdantMapTarget(rect, ToPad(destination), detailed, step);
   else if(HasCampaignCue)DrawCampaignMapMarker(rect,ToPad(campaignTarget.position));
   Vector2 pp = ToPad(Player.transform.position);
   Box(new Rect(pp.x - 4, pp.y - 4, 8, 8), new Color(0.35f, 1f, 0.5f));
   Vector3 fwd = Player.transform.forward; fwd.y = 0;
   if (fwd.sqrMagnitude > 0.01f) {
    Vector2 hp = ToPad(Player.transform.position + fwd.normalized * 2.2f);
    Box(new Rect(hp.x - 1.5f, hp.y - 1.5f, 3, 3), Color.white);
   }
  }

  void DrawCampaignMapMarker(Rect map,Vector2 point) {
   if(Event.current.type!=EventType.Repaint)return;
   float x=Mathf.Clamp(point.x,map.xMin+8,map.xMax-8), y=Mathf.Clamp(point.y,map.yMin+8,map.yMax-8);
   Box(new Rect(x-8,y-8,16,16),new Color(.05f,.04f,.06f,.95f));
   Box(new Rect(x-6,y-6,12,12),MenuGold);
   Box(new Rect(x-3,y-3,6,6),Color.white);
  }
 }
}
