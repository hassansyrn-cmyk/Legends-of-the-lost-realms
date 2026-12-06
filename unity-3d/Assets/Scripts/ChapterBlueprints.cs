using System;
using UnityEngine;

namespace LostRealms {
 public enum SetPieceKind { None, RisingSpire, CollapsingBridge, ShortcutLift }

 public readonly struct ChapterBlueprint {
  public readonly int Chapter;
  public readonly string TopologyName;
  public readonly SetPieceKind SetPiece;
  public readonly string IntroSpeaker;
  public readonly string IntroLine;
  public readonly string BossLine;
  public readonly int MemoryChronicleId;

  public ChapterBlueprint(int chapter, string topologyName, SetPieceKind setPiece,
   string introSpeaker, string introLine, string bossLine, int memoryChronicleId = -1) {
   Chapter = chapter;
   TopologyName = topologyName;
   SetPiece = setPiece;
   IntroSpeaker = introSpeaker;
   IntroLine = introLine;
   BossLine = bossLine;
   MemoryChronicleId = memoryChronicleId;
  }
 }

 // Data-driven chapter blueprints & optional handcrafted set-pieces across all 25 chapters.
 public static class ChapterBlueprints {
  static readonly ChapterBlueprint[] All = {
   new ChapterBlueprint(1, "Verdant Crossing", SetPieceKind.None, "Lyra",
    "The emerald spans are waking again.", ""),
   new ChapterBlueprint(2, "Cascade Span", SetPieceKind.None, "Lyra",
    "Watch for the Waterfall Sentinel off the side clearing—the lost wayfinder left markings nearby.", ""),
   new ChapterBlueprint(3, "Rootbound Sunken Approach", SetPieceKind.None, "Lyra",
    "Beneath the southern clearing lies the Oathkeeper's Crypt. Strike down the duelist before descending.", ""),
   new ChapterBlueprint(4, "Elder Canopy", SetPieceKind.None, "Heartwood Colossus",
    "Ancient roots choke the gate seals. Shatter the grove wards to wake the Heartwood guardian.",
    "HEARTWOOD COLOSSUS: None cross the Elder Crown unbroken!", 0),
   new ChapterBlueprint(5, "Sunscar Ascent", SetPieceKind.RisingSpire, "Lyra",
    "The dunes are restless. Watch for powder kegs along the sandbar and an elevated cache spire above the ridge.", ""),
   new ChapterBlueprint(6, "Keystone Basin", SetPieceKind.None, "Lyra",
    "Two temple keys unlock the passage—and beneath this clearing sleeps the Sunken Sun Vault.", ""),
   new ChapterBlueprint(7, "Colossus Crater", SetPieceKind.None, "Lava Golem Guardian",
    "Break the outer seals to challenge the molten giant waiting in the crater.",
    "LAVA GOLEM GUARDIAN: Step into the hearth, cinder-born!", 1),
   new ChapterBlueprint(8, "Frostwind Steps", SetPieceKind.CollapsingBridge, "Lyra",
    "Match Frost and Ember powers cleanly. A swift wind-boost lane waits mid-ascent.", ""),
   new ChapterBlueprint(9, "Crystal Hollow", SetPieceKind.ShortcutLift, "Lyra",
    "Resonate all three elemental crystals—and search the side shrine for the Frostspire Catacomb.", ""),
   new ChapterBlueprint(10, "Winterspire Crown", SetPieceKind.None, "Whiteout Guardian",
    "Heavy frost slows reckless blows. shatter its ice monoliths when the storm rises.",
    "WHITEOUT GUARDIAN: Only the chill endures atop the peak!", 2),
   new ChapterBlueprint(11, "Ember Foothills", SetPieceKind.RisingSpire, "Lyra",
    "Foothill cults channel flame at their altars. Climb the obsidian bounce spire for extra shards.", ""),
   new ChapterBlueprint(12, "Brimstone Rampart", SetPieceKind.None, "Lyra",
    "Beneath the rampart battlements lies the Cinder Foundry—clear the Rampart Hexer to unseal it.", ""),
   new ChapterBlueprint(13, "Cindervein Gorge", SetPieceKind.CollapsingBridge, "Lyra",
    "Chain powder barrels across the gorge barricades before the Ember ritual completes.", ""),
   new ChapterBlueprint(14, "Obsidian Ascent", SetPieceKind.ShortcutLift, "Lyra",
    "Use the rune lift shortcut past the upper bastion and align the three element sigils.", ""),
   new ChapterBlueprint(15, "Emberfall Summit", SetPieceKind.None, "Emberfall Warden",
    "The fourth realm summit burns brightest before dawn. Bring down the last warden.",
    "EMBERFALL WARDEN: Prove your blade deserves the Stormveil crossing!", 3),
   new ChapterBlueprint(16, "Twin Spires", SetPieceKind.None, "Lyra",
    "Welcome to Stormveil Expanse—each sky island holds its own keys, circuits, and traps.", "", 4),
   new ChapterBlueprint(17, "Concentric Rings", SetPieceKind.None, "Lyra",
    "The Skybreaker Relay drops down from Watchkeeper's Rest. Bring three keys to open the gate.", "", 5),
   new ChapterBlueprint(18, "Collapsed Viaduct", SetPieceKind.None, "Lyra",
    "Listen to the Galeweaver vents—sprint across on the green calm between gusts.", "", 6),
   new ChapterBlueprint(19, "Vertical Ascent", SetPieceKind.None, "Lyra",
    "Ride the rising platforms across two vertical tiers to connect the eastern focus.", "", 7),
   new ChapterBlueprint(20, "Shattered Archipelago", SetPieceKind.None, "Tempest Regent",
    "Ground the four arena conductors whenever the Regent summons its storm!",
    "TEMPEST REGENT: Lightning answers no crown save mine!", 8),
   new ChapterBlueprint(21, "Twin Spires", SetPieceKind.None, "Lyra",
    "The Astral Reach floats in deep starlight. Shift Sun and Moon bridges at each hub.", "", 9),
   new ChapterBlueprint(22, "Concentric Rings", SetPieceKind.None, "Lyra",
    "Seek the Shattered Observatory entrance beside the eastern record.", "", 10),
   new ChapterBlueprint(23, "Collapsed Viaduct", SetPieceKind.None, "Lyra",
    "Star Oracles mend injured Sentinels—cut down the casters first.", "", 11),
   new ChapterBlueprint(24, "Vertical Ascent", SetPieceKind.None, "Lyra",
    "Every aligned star bridge brings us closer to the Fracture's heart.", "", 12),
   new ChapterBlueprint(25, "Shattered Archipelago", SetPieceKind.None, "Fracture Keeper",
    "Three elemental wards guard the Keeper. Ground Ember, Frost, and Gale in turn.",
    "FRACTURE KEEPER: All crossings stay severed—until your spark extinguishes!", 13)
  };

  public static ChapterBlueprint Get(int chapter) {
   int idx = Mathf.Clamp(chapter - 1, 0, All.Length - 1);
   return All[idx];
  }

  public static void BuildSetPiece(RealmWorld world, int stage) {
   if (!world || world.Route == null || world.Route.Count < 8) return;
   var bp = Get(stage);
   if (bp.SetPiece == SetPieceKind.None) return;

   int anchorIdx = Mathf.Clamp(bp.SetPiece == SetPieceKind.RisingSpire ? 4 : bp.SetPiece == SetPieceKind.CollapsingBridge ? 5 : 6, 2, world.Route.Count - 3);
   Vector3 anchor = world.Route[anchorIdx];
   Transform host = ExpansionChapter.Nearest(world, anchor);
   if (!host) return;

   if (bp.SetPiece == SetPieceKind.RisingSpire) {
    // Elevated bonus treasure perch reached via BouncePad beside the route island.
    Vector3 padPos = host.position + new Vector3(4.2f, .05f, 0f);
    if (!Physics.Raycast(padPos + Vector3.up * 2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < .5f) return;
    padPos.y = hit.point.y + .05f;
    Vector3 padLocal = host.InverseTransformPoint(padPos);
    BouncePad.Place(host, padLocal, new Color(.22f, .78f, .96f));

    Vector3 spireWorld = padPos + new Vector3(3.4f, 4.2f, 2.2f);
    var spire = world.AdventureIsland(spireWorld, 6100 + stage);
    var deck = new GameObject("Spire deck");
    deck.transform.SetParent(spire.transform, false);
    Art.Shape("Spire top", PrimitiveType.Cylinder, Vector3.down * .25f, new Vector3(4.2f, .5f, 4.2f), new Color(.36f, .34f, .44f), deck.transform, true);
    Physics.SyncTransforms();
    RealmPickup.Drop(spireWorld + Vector3.up * .75f, 3);
   } else if (bp.SetPiece == SetPieceKind.CollapsingBridge) {
    if(stage==13){BuildGorgeBarrelLane(world,anchorIdx);return;}
    // Optional high-tempo barrel combat strip on a clear side flank.
    Vector3 flank = host.position + new Vector3(-3.8f, .06f, 1.4f);
    if (!Physics.Raycast(flank + Vector3.up * 2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < .5f) return;
    flank.y = hit.point.y + .05f;
    Vector3 local = host.InverseTransformPoint(flank);
    TrapArt.Reserve(host, local, 1.8f);
    ExplosiveBarrel.Place(host, local + Vector3.forward * .7f);
    ExplosiveBarrel.Place(host, local + Vector3.back * .7f);
   } else if (bp.SetPiece == SetPieceKind.ShortcutLift) {
    // Interconnected return bounce rune linking back smoothly onto upper ridge.
    Vector3 liftPos = host.position + new Vector3(3.6f, .05f, -2.4f);
    if (!Physics.Raycast(liftPos + Vector3.up * 2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < .5f) return;
    liftPos.y = hit.point.y + .05f;
    Vector3 liftLocal = host.InverseTransformPoint(liftPos);
    BouncePad.Place(host, liftLocal, new Color(.25f, .86f, .76f));
   }
  }

  static void BuildGorgeBarrelLane(RealmWorld world,int anchorIndex){
   Physics.SyncTransforms();
   for(int route=anchorIndex;route<=Mathf.Min(anchorIndex+1,world.Route.Count-2);route++){
    var host=ExpansionChapter.Nearest(world,world.Route[route]);
    if(!host)continue;
    foreach(float x in new[]{-3f,-2f,3f,2f,-1.4f,1.4f})
     for(int z=-3;z<=3;z++){
      Vector3 a=host.position+new Vector3(x,0,z),b=a+Vector3.forward*1.45f;
      if(!GorgeBarrelSpot(world,host,ref a)||!GorgeBarrelSpot(world,host,ref b)||Mathf.Abs(a.y-b.y)>.4f)continue;
      var color=new Color(1f,.42f,.14f);
      foreach(var point in new[]{a,b}){
       var local=host.InverseTransformPoint(point);
       TrapArt.Reserve(host,local,.8f);
       ExplosiveBarrel.Place(host,local,color,true);
      }
      return;
     }
   }
  }

  static bool GorgeBarrelSpot(RealmWorld world,Transform host,ref Vector3 point){
   var footprint=new Bounds(point,new Vector3(.82f,.1f,.82f));
   if(!ChapterLayout.Supported(host,null,footprint,out float height))return false;
   point.y=height+.045f;
   return ExpansionChapter.ObjectiveSpotClear(point,world.transform,.5f)&&
    !Physics.CheckSphere(point+Vector3.up*.6f,.43f,~0,QueryTriggerInteraction.Ignore);
  }
 }
}
