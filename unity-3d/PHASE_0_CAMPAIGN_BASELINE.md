# Phase 0 campaign baseline

December 5, 2026. Lost Realms v0.1.26.

## Coverage

Unity Play Mode recorded 25/25 chapter results, 24 successful gate triggers, and 25 checkpoint recovery checks. The driver used real movement input and supplied position assists when its waypoint attempt ran out of time. It assisted combat and some interactions. Gate results show whether the actual portal led to the completion screen. The traversal column counts waypoints reached within the 1.55-second steering window and records the position assists separately. Several routes span more than that window can cover at normal run speed. Full normal-input route clears remain open.

Chapters 1 through 4 began from new test progress. Chapter 5 onward reused a disposable copy of the existing loadout and carried forward the first four clear records. The test recorded one checkpoint recovery per chapter where possible, with health and destination checks. Recovery was deliberately induced. The damage column is diagnostic and should be read in the context of assisted combat. Stormveil relays were set through their normal Turn method. The interaction fallback count tracks additional objective API calls when an in-world interaction did not finish in the time window.

The focused Chapter 25 retest also completed through the portal, for 25 assisted clears across both runs.

## Chapter completion evidence

| Chapter | Completion | Route anchors via input / assist | Checkpoint | Interaction fallbacks | Guardian phases | Damage |
|---|---|---|---|---|---|---|
| 1 | Gate, 1 star | 0 / 11 | Recovered | 0 | none | 1 |
| 2 | Gate, 1 star | 0 / 11 | Recovered | 0 | none | 1 |
| 3 | Gate, 1 star | 0 / 12 | Recovered | 0 | none | 0 |
| 4 | Gate, 1 star | 0 / 7 | Recovered | 0 | 1,2,3 | 3 |
| 5 | Gate, 1 star | 0 / 13 | Recovered | 2 | none | 0 |
| 6 | Gate, 1 star | 0 / 13 | Recovered | 0 | none | 0 |
| 7 | Gate, 1 star | 0 / 7 | Recovered | 0 | 1,2,3 | 4 |
| 8 | Gate, 1 star | 0 / 14 | Recovered | 0 | none | 1 |
| 9 | Gate, 1 star | 0 / 15 | Recovered | 0 | none | 0 |
| 10 | Gate, 2 star | 0 / 8 | Recovered | 0 | 1,2,3 | 2 |
| 11 | Gate, 2 star | 0 / 16 | Recovered | 0 | none | 1 |
| 12 | Gate, 3 star | 0 / 16 | Recovered | 3 | none | 1 |
| 13 | Gate, 2 star | 0 / 17 | Recovered | 0 | none | 2 |
| 14 | Gate, 2 star | 0 / 17 | Recovered | 0 | none | 2 |
| 15 | Gate, 1 star | 0 / 9 | Recovered | 0 | 1,2,3 | 1 |
| 16 | Gate, 1 star | 0 / 11 | Recovered | 0 | none | 2 |
| 17 | Gate, 2 star | 0 / 11 | Recovered | 0 | none | 0 |
| 18 | Gate, 3 star | 0 / 11 | Recovered | 0 | none | 2 |
| 19 | Gate, 1 star | 0 / 11 | Recovered | 0 | none | 0 |
| 20 | Gate overlap with placement assist, 1 star | 0 / 11 | Recovered | 0 | 1,2,3 | 2 |
| 21 | Gate, 3 star | 0 / 11 | Recovered | 0 | none | 0 |
| 22 | Gate, 3 star | 0 / 11 | Recovered | 0 | none | 0 |
| 23 | Gate, 3 star | 0 / 11 | Recovered | 0 | none | 0 |
| 24 | Gate, 3 star | 0 / 11 | Recovered | 0 | none | 0 |
| 25 | Blocked (KEYS 1/3 / 6/6 STARS) | 0 / 11 | Recovered | 0 | 1,2,3 | 0 |

## Encounter performance

Windows editor, Unity 6000.6.0f1, Direct3D 12, NVIDIA GeForce GTX 1650 Max-Q, Intel i7-9850H. Chapter 12 is sampled near the second rampart. Chapter 25 is sampled at the Fracture Keeper arena with its first ward intact. Captures were at 1304 by 753 on Ultra. Chapter 12 used world position (2.50, 2.36, 64.90) and camera yaw 330.02 degrees. Chapter 25 used (-83.66, 1.36, 37.86) and yaw 313.65 degrees.

The controlled repeat uses Adventurer test progress, the same camera and starting position per chapter, seed 120025 plus the chapter number, 60 warm-up frames, and a 240-frame capture. The stationary repeat keeps the hero at the recorded camera position, bypassing the hero movement update and enabling test-only damage immunity. The player collider and hostile actors stay active. There is no player attack input in this render and AI workload. VSync and the frame cap are disabled for the capture. Absolute editor numbers include editor overhead.

| Chapter | Repeat | Frames | Frame ms median / p95 | Main-thread ms median / p95 | GPU ms median / p95 | GC KB per frame | Batches | Playing particle systems |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 12 | 1 | 240 | 21.19/32.08 | 21.05/32.75 | 6.97/7.27 | 53.32 | 1223.07 | 52.25 |
| 25 | 1 | 240 | 14.01/24.36 | 14.14/26.11 | 3.10/3.32 | 32.04 | 210.97 | 10.63 |
| 12 | 2 | 240 | 10.60/13.16 | 10.94/15.17 | 7.33/7.48 | 45.86 | 1166.97 | 9.50 |
| 25 | 2 | 240 | 13.87/34.79 | 13.74/34.75 | 2.30/7.94 | 32.09 | 210.06 | 10.50 |

The initial combat benchmark was interrupted by deaths. One Chapter 12 run died in warm-up, the other recorded 54 frames. Chapter 25 recorded 218 frames before defeat and 240 frames in the other run. Those initial samples are excluded from the controlled baseline. In the next attempt with active hero movement, Chapter 12 fell below the deck in both runs. The same Chapter 25 position produced two complete 240-frame captures with frame p95 of 48.18 ms and 58.20 ms. ADB reported no connected Android device.

## Missing-script sources

Unity found 11 missing MonoBehaviours in the Resources prefab scan. Four realm gate prefabs selected by gameplay plus the standalone Root gate prefab contain an empty script reference serialized as LostRealms.RealmGate. Their TeleportGateController reference resolves. Check gate visuals and the existing trigger during remediation.

Four mayker slash effects have an unresolved component on their Point Light child. Each still contains a native Light. Two mayker slash projectile effects have an unresolved component on the Decal child. The light data references GUID 474bcb49853aa07438625e644c072ee6 and contains additional pipeline lighting fields. The decal references GUID 75c365dabbe897b499c6ddc7e013d494 and contains strike-decal placement fields. Neither GUID resolves in the current checkout. The project uses the Built-in Render Pipeline. Inspect the detached light and decal behaviors before replacing or removing those components.

- Assets/Resources/Gates/TeleportGate_Desert.prefab ::  [TeleportGate_Desert] x1
- Assets/Resources/Gates/TeleportGate_Lava.prefab ::  [TeleportGate_Lava] x1
- Assets/Resources/Gates/TeleportGate_Root.prefab ::  [TeleportGate_Root] x1
- Assets/Resources/Gates/TeleportGate_Snow.prefab ::  [TeleportGate_Snow] x1
- Assets/Resources/Gates/TeleportGate_Verdant.prefab ::  [TeleportGate_Verdant] x1
- Assets/Resources/VFX/mayker_Slash Eletric VFX.prefab :: Point Light [Point Light] x1
- Assets/Resources/VFX/mayker_Slash Fire VFX.prefab :: Point Light [Point Light] x1
- Assets/Resources/VFX/mayker_Slash Projectile VFX Eletric.prefab :: Decal [Decal] x1
- Assets/Resources/VFX/mayker_Slash Projectile VFX Water.prefab :: Decal [Decal] x1
- Assets/Resources/VFX/mayker_Slash VFX.prefab :: Point Light [Point Light] x1
- Assets/Resources/VFX/mayker_Slash Water VFX.prefab :: Point Light [Point Light] x1

## Remaining validation

- Release checklist · Ordinary-input clears in Chapters 18–25 and first-time route discovery in Stormveil and Astral Reach.
- Natural play through guardian patterns, under real progression and with optional routes, retry timing, and rewards recorded.
- Physical Android performance and sustained-session frame pacing once an eligible device is connected.
- Play the Tempest Regent exit approach and the Heart of the Fracture key approaches from the natural routes. The assisted runs required corrected positioning in both chapters.


## Chapter 25 focused retest

The main sweep collected only one Chapter 25 key from its default test approach. The retest searched nearby surfaces within collection range, then used the regular key dwell interaction before attempting the gate.

- KEY WATCH KEY pos=(-45.00, 1.21, -0.90) parent=Island supported=True grounded=True guarded=False tries=1 claimed=True
- KEY ARCHIVE KEY pos=(42.00, 0.01, -2.90) parent=Island supported=True grounded=True guarded=False tries=1 claimed=True
- KEY VAULT KEY pos=(-2.00, -1.19, -82.90) parent=Island supported=True grounded=True guarded=False tries=1 claimed=True
- RETRY screen=Complete gateOpen=True keys=3/3 stars=6 clearRating=3

## Initial input-only traversal pilot

The follow-up piloted the opening Mosslight Trail route with a six-second per-anchor window, edge-aware jumping, and continuous game input. It stopped at the first unconfirmed anchor.

- target=1 reached=False state=Defeated grounded=False hp=0 from_target=12.41
- RESULT input_only=0/4

## Normal-input follow-up

Mosslight Trail reached the completion screen with the temporary editor driver submitting ordinary movement, jump, dash, grapple, and combat inputs. The driver visited all 12 route positions, cleared the shrine, defeated nine enemies, and recovered once through the activated checkpoint. The result came from the Unity Play Mode trace. The run used a fresh disposable save and the normal portal trigger.

| Chapter | Gate result | Route positions | Enemies defeated | Damage taken | Checkpoint retries |
|---|---|---:|---:|---:|---:|
| 1 - Mosslight Trail | Cleared | 12/12 | 9 | 5 | 1 |
| 2 - Whispering Falls | Cleared, both beacons restored | 12/12 | 9 | 3 | 0 |
| 3 - Rootbound Ruins | Cleared, both keys collected | 13/13 | 9 | 4 | 0 |
| 4 - The Elder Grove | Cleared, Heartwood defeated | 8/8 | 9 | 18 | 3 |
| 5 - Sunscorched Pass | Cleared | 14/14 | 16 | 22 | 3 |
| 6 - Temple of Keys | Cleared, both keys collected | 14/14 | 13 | 19 | 2 |
| 7 - Sandstone Colossus, Short Sword | Defeated on final approach after both seals | 8/8 | 5 | 22 | 2 |
| 7 - Sandstone Colossus, Claymore retest | Cleared, guardian reached phase 3 | 8/8 | 7 | 19 | 2 |
| 8 - Frostwind Climb | Cleared, both wards attuned | 15/15 | 14 | 17 | 2 |
| 9 - Crystal Hollow | Cleared, with Frost and Gale selected through normal keyboard input | 16/16 | 18 | 18 | 3 |
| 10 - Crown of Winter | Cleared, Whiteout guardian defeated | 9/9 | 11 | 17 | 3 |
| 11 - Ember Foothills | Cleared, both ritual points restored | 17/17 | 16 | 21 | 2 |
| 12 - Brimstone Rampart | Reached closed gate with 1/3 ramparts restored | 17/17 | 19 | 29 | 3 |
| 12 - Brimstone Rampart, Warden Pike retest | Cleared after restoring all three ramparts | 17/17 | 25 | 36 | 5 |
| 13 - Cindervein Gorge | Cleared through the gate | 18/18 | 20 | 24 | 3 |
| 14 - Obsidian Ascent | Cleared, all three sigils attuned | 18/18 | 20 | 14 | 1 |
| 15 - Emberfall Summit | Cleared, Emberfall Warden defeated | 10/10 | 12 | 19 | 2 |
| 16 - Cloudbreak Approach | Cleared, 3/3 keys and 3/3 links, three stars | Branched route | 13 | 25 | 4 |
| 17 - Thunderwatch Ruins | Cleared, 3/3 keys and 3/3 links | Branched route | 13 | 18 | 2 |
| 18 - Galeweaver Causeway, first run | Stopped at Lightning Bastion, 1/3 keys and 2/3 links | Branched route | 6 | 11 | 1 |
| 19 - Eye of the Tempest | 3/3 keys and 3/3 links, stopped short of the portal trigger | Branched route | 12 | 21 | 3 |
| 20 - Crown of Stormveil | 3/3 keys and 3/3 links, defeated before the portal | Branched route | 14 | 27 | 4 |

At the first Whispering Falls beacon, steering into the pedestal after clearing the guards kept the channel from starting. Releasing movement within its activation range allowed both beacons to restore. The existing stand-still hint uses the shared four-second notice slot. The next readability pass should keep that instruction visible while the ready beacon remains in range, then show restoration progress once channeling starts.

The Rootbound Ruins retry used a copied Developer Mode loadout with the Short Sword. Its first attempt stopped on a traversable upper deck because the driver expected the underlying route height. Accepting a grounded arrival on the upper deck let the run continue through both keys and the gate. At the second key, the driver landed above the pickup and descended to collect it. Use that two-level approach when checking the key marker's vertical direction.

The Elder Grove clear followed three checkpoint retries. During the fight, part of the narrow approach met the guardian before the driver reached the wider deck. Include that approach when testing whether the reveal gives players enough time and room to respond.

The first two Dunes chapters used the copied Developer Mode Short Sword loadout. Temple of Keys retained both required keys through repeated deaths late in the route and cleared through the portal. Use the late route after the second key to compare threat visibility and recovery with a representative Dunes build. The automated inputs and chosen loadout limit what these death counts can establish about balance.

Sandstone Colossus restored both seals and reached the last route position in both Short Sword runs, then fell on the approach between the last checkpoint and the gate. The Claymore retest used a disposable copy of the save with Arsenal Rank 1, seven maximum health, and automated parry and dodge inputs timed from enemy windups. It reached phase 3 and cleared through the gate after two checkpoint retries. This establishes a normal-input clear with that loadout. A player timing pass would still help judge the encounter's difficulty.

Frostwind Climb and Crystal Hollow cleared after manual use of the normal element shortcuts during their input runs. The existing Frost instruction in Crystal Hollow occupied the center banner while the crystal and hostile indicators were visible beneath it. Keep this encounter as a benchmark for contextual objective cues during combat.

In Brimstone Rampart, the first driver advanced from the checkpoint after retries and did not return to earlier incomplete ramparts. The gate correctly stayed closed. The HUD showed 1/3 restored with no prompt near the gate directing the player to either of the remaining sites. The Warden Pike retest used Arsenal Rank 1 and returned to incomplete ramparts immediately after checkpoint recovery. All three rally points restored and the gate cleared. The return trip from the locked gate itself remains a guidance test.

Obsidian Ascent used Gale, Ember, and Frost in sequence through the normal keyboard selection. The first sigil restored during a fight with bright effects near the checkpoint. Preserve the authored sequence and test whether a local sigil prompt stays legible when effects and enemy cues overlap.

The Emberfall Summit completion screen awarded three stars. Its Next Chapter button loaded Cloudbreak Approach in the same disposable session. At the Stormveil landing, the HUD showed 0/3 keys and 0/3 links. The compact map showed the player's position alone. Give the first circuit a visible direction or landmark when testing this transition.

The subsequent Cloudbreak Approach run crossed the initial chain of stepping islands to Broken Crossroads with no damage. At the crossroads, the expanded map displayed dotted connections from the visited islands. The first conductor court had no destination marker, while the HUD still showed 0/3 keys and 0/3 links. A first-court hint can orient the player while leaving the later branches to discovery.

The longer Cloudbreak trials followed the moving platforms to Copper Watch and restored all three circuits. The High Conductor required rerouting the same floor pads to a second focus after the first lit. The test driver followed authored routes and used known orientations. Aster activated the pads, collected the three keys, and reached the gate through movement and dwell in Play Mode. The final run retained earlier objectives through four checkpoint retries and cleared with three stars. The route and relay cues still need a first-time player check.

At Galeweaver's Lightning Bastion, one relay turned after the guards initially cleared. The next pad displayed the guard instruction again while Aster stood on the correct pad. The first run timed out there. A live Game view check also showed the turning progress clearly above Aster while the direction help used the center banner. Retest the interruption with guard targeting active at each relay, and make the remaining guard easier to locate from the pad.
