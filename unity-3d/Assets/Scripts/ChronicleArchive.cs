using UnityEngine;

namespace LostRealms {
 public readonly struct ChronicleEntry {
  public readonly int Id;
  public readonly string Title;
  public readonly string RealmName;
  public readonly string Speaker;
  public readonly string Body;

  public ChronicleEntry(int id, string title, string realmName, string speaker, string body) {
   Id = id;
   Title = title;
   RealmName = realmName;
   Speaker = speaker;
   Body = body;
  }
 }

 // 25 discoverable world records archived in Bestiary / Chronicle & Lyra's Sanctuary desk.
 public static class ChronicleArchive {
  public const int Count = 25;

  public static readonly ChronicleEntry[] Entries = {
   new ChronicleEntry(0, "Elder Grove Memory", "Verdant Kingdom", "Lyra",
    "Before the Fracture, the Heartwood roots bound all six sky bridges together. Even severed, every root remembers the cadence of the wind."),
   new ChronicleEntry(1, "Sunscar Memory", "Burning Dunes", "Wayfinder's Log",
    "Beneath the dunes sleep the ancient forge conduits. We sealed the Ember altars hoping heat alone might mend what broke."),
   new ChronicleEntry(2, "Winter Memory", "Frozen Peaks", "Lyra",
    "Frost preserved the whiteout bells unchanged for centuries. Strike them softly—they still ring across the cloud sea."),
   new ChronicleEntry(3, "Last Warden Memory", "Emberfall", "Emberfall Warden",
    "If you climb this crater, stranger, carry our steel upward into Stormveil. The summit was never meant to be a tomb."),
   new ChronicleEntry(4, "Cloudbreak Witness", "Stormveil Expanse", "Lyra",
    "Above the ash clouds, copper towers once harvested lightning cleanly without scorching a single bridge."),
   new ChronicleEntry(5, "Watchkeeper Record", "Stormveil Expanse", "Watchkeeper",
    "The Regent locked our conductor courts in despair. Follow the blue current—amber arms carry no spark."),
   new ChronicleEntry(6, "Galeweaver's Song", "Stormveil Expanse", "Galeweaver",
    "Listen before leaping: when the grate glows white-green, run with the wind at your back; pause when scarlet bellows rise."),
   new ChronicleEntry(7, "Stormkeeper Record", "Stormveil Expanse", "Stormkeeper",
    "Grounding a lightning pylon drains the Regent's barrier long enough for any blade to bite deep."),
   new ChronicleEntry(8, "The Silver Crossing", "Stormveil Expanse", "Lyra",
    "With Stormveil's storm calmed, the silver bridge to the Astral Ruins shimmered into view above the spires."),
   new ChronicleEntry(9, "Observatory Ledger I", "Astral Ruins", "Lyra",
    "Neither Sun nor Moon court may carry the Astral weight alone. Shift the star bridges only when every deck lies clear."),
   new ChronicleEntry(10, "Fracture Chart", "Astral Ruins", "Astral Keeper",
    "Violet pulses warn seconds before a dimensional tear erupts—step wide or parry with wind-timed precision."),
   new ChronicleEntry(11, "Observatory Ledger II", "Astral Ruins", "Archivist",
    "Remember: a bridge bearing weight refuses the shift pad. Step back to the hub before aligning the opposite star court."),
   new ChronicleEntry(12, "Threefold Ward Note", "Astral Ruins", "Lyra",
    "The Fracture Keeper bound the Heart behind Ember, Frost, and Gale seals. Each phase yields to its own element."),
   new ChronicleEntry(13, "The Unbound Heart", "Astral Ruins", "Lyra",
    "All six realms breathe as one sky again. The Heart belongs not to one throne, but to the wayfarers who mend the crossings."),
   new ChronicleEntry(14, "Oathkeeper's Covenant", "Verdant Vault", "The Oathkeeper",
    "Three runes, one vow: guard the frost emblem until a traveler proves patient enough to learn every guard's rhythm."),
   new ChronicleEntry(15, "Sunken Sun Tablet", "Burns Vault", "Ashen Sentry",
    "Beneath the keystone oasis we hid our finest scythes and ember blades so no conqueror could claim them."),
   new ChronicleEntry(16, "Catacomb Etching", "Frostspire Vault", "Rime Sentinel",
    "Ice does not forget warmth; even frozen pillars shatter cleanly when struck with resolute timing."),
   new ChronicleEntry(17, "Foundry Manifest", "Cinder Vault", "Forge Warden",
    "Realm Shards forged beside black iron yield edges that endure far beyond the summit."),
   new ChronicleEntry(18, "Skybreaker Blueprint", "Stormveil Relay", "Tempest Prelate",
    "Before the storm broke loose, courier champions raced these hidden relays to carry messages between realms."),
   new ChronicleEntry(19, "Shattered Lens Script", "Astral Observatory", "Star Keeper",
    "Deep beneath the Eclipse terrace, unfractured starlight waits to empower weapons tempered to perfection."),
   new ChronicleEntry(20, "Chronicle of Roots", "Verdant Guardian", "Lyra",
    "When the Heartwood Colossus fell silent, saplings sprouted overnight along Mosslight Trail."),
   new ChronicleEntry(21, "Chronicle of Cinders", "Desert Guardian", "Lyra",
    "The Lava Golem was no tyrant—merely a kiln left burning centuries past its watch."),
   new ChronicleEntry(22, "Chronicle of Winter", "Frost Guardian", "Lyra",
    "Even the Whiteout's blizzard bowed once its frozen monoliths cracked in symphony."),
   new ChronicleEntry(23, "Chronicle of Emberfall", "Ember Guardian", "Lyra",
    "At last the fourth warden rests. His blade had guarded an empty crossing too long."),
   new ChronicleEntry(24, "Chronicle of the Gale", "Storm Guardian", "Lyra",
    "With the Tempest Regent humbled, clear starlight pierced Stormveil for the first time in an age.")
  };

  public static int Discovered(Progress p) {
   if (p == null || p.chronicles == null) return 0;
   return p.chronicles.Count;
  }

  public static bool Has(Progress p, int id) => p != null && p.chronicles != null && p.chronicles.Contains(id);

  public static bool Unlock(RealmGame g, int id, bool silent = false) {
   if (g == null || g.Save == null || id < 0 || id >= Count) return false;
   g.Save.NormalizeBuild();
   if (g.Save.chronicles.Contains(id)) return false;
   g.Save.chronicles.Add(id);
   g.Persist();
   if (!silent) {
    g.Tell("CHRONICLE DISCOVERED: " + Entries[id].Title, 4.5f);
    g.Sound("discover");
   }
   return true;
  }
 }
}
