# CINDERPORT · Art Bible · 美術設定集 · 余烬港美术设定集

[English](#en) · [日本語](#ja) · [简体中文](#zh)

<a id="en"></a>
## English · Art Bible 01 · Chapter One, Lights and Homecoming

![A night view of the port. The traveler at lower right looks across the water toward the lighthouse.](Assets/StreamingAssets/Cinderport/Harbor.png)

**Show one light. Let the player wonder who is waiting for it.**

Two flashes carry Chapter One. Pip and Mum say goodnight across the bay. In the storm, the second flash never comes. Keep the same stretch of sea in the frame so the player can notice what has gone missing.

**Reading key.** “Existing” identifies a source image or import setting in this repository. “Direction” guides the next production pass. “Proposed” marks an unapproved design, color or specification. The Chapter One gallery covers seven main bosses, three hidden bosses, three companion trials and three sea encounters. Later regions, the cast size and the ending depend on the script.

**Open the [enemy reference PNG](Documentation/Art/Enemy-Reference.png) before drawing an enemy.** This sheet includes legacy and archived characters, field, sea and night enemies, elites, story guardians and every boss. Use the card ID to locate the design. The code after a location identifies a reused base sprite. Display size is normalized on the sheet. Check the scene for scale, lighting and movement.

[Visual language](#look-en) · [Cast](#cast-en) · [Storyboards](#story-en) · [Victory art](#aftermath-en) · [Readability](#play-en) · [Production](#make-en) · [Brief](#brief-en)

<a id="look-en"></a>
### 01　Visual language

| Existing · A letter in the woods | Existing · Traveler sheet |
|---|---|
| ![Letter delivery](Assets/StreamingAssets/Cinderport/Dispatch.png) | ![Traveler poses](Assets/StreamingAssets/Cinderport/Traveler.png) |
| Read the red wax, the handoff and the two faces, in that order. | At thumbnail size, look for the hair tips, scarf and pack. |

**Direction.** Keep the finely worked pixel illustration style. Anchor the corners with broad, dark leaves, give figures in the middle distance clear silhouettes and cool the distant air. Two or three tones describe folds. Reserve the brightest pixels for eyes, buckles and wicks. Keep faces free of stray dots that could read as extra eyes.

| Format | Read at first glance | Omit when needed |
|---|---|---|
| Top-down map | Who moves, where paths lead, what is dangerous | Folds, embroidery, small jewelry |
| Portrait or dialogue art | Gaze, expression, one identifying detail | Busy backgrounds, full kit |
| Recruitment | A distinct silhouette, a vocational gesture, the meeting place | Baked-in ranks, labels and frames |
| Chapter illustration | One action, one light source, one story question | Combat HUD, panels, explanatory text |

#### Map landmarks and paving

In the Hierarchy, open `Local landmarks` in the scene or on the relevant trial floor. Activity maps keep this layer under `Scenery` so it travels with the board. Keep images on that layer clear of buttons and leave Raycast Target off.

Follow the cart tracks from the forest to the market. The old crossing introduces the web pattern before the den. White flowers mark the ivy maze, and fallen petals mark the thorn maze. The eleven districts use paving emblems. In trials, count the small brass bars at the entrance or stairs to read the floor number.

In Cinderport, keep `Local landmarks` directly under `Harbor World`. The route guide uses the same polygon outlines as the dock furniture. Moor boats clear of bridges. In the three secret rooms, keep the sun and tide seals easy to tell apart both before and after activation.

On covered trails, keep the `Top` tilemap aligned with the paths. Set its parallax offset to zero. The canopy should fade when the traveler steps underneath and return to its original opacity on exit. Leave `Canopy shade` without colliders.

Use the point-filtered [stonework sprites](Assets/Cinderport/Art/Stonework) below actors. Keep floor emblems still and muted so moving warnings stand out. Check the entrance, the nearest usable object and the return path at playing size.

#### Working palette · Proposed

Start with these values and preserve their relative brightness. In night scenes, shift deep blue shadows toward violet to leave room for highlights.

| Name | Hex | Use |
|---|---|---|
| Harbor ink | `#0C122A` | Subtitle backing, deepest tree shadows |
| Midnight sea | `#253567` | Far shore, shaded roofs |
| Tidal teal | `#459DA3` | Shallows, horizon after the storm |
| Lantern gold | `#F6BD64` | Flames, current choice, homecoming signal |
| Letter white | `#FFF0CF` | Body text, paper boats, light on faces |
| Scarf violet | `#88458C` | Traveler identifier |
| Sealing-wax red | `#BE4941` | Small accents on letters and clues |

<a id="cast-en"></a>
### 02　The Chapter One party

#### Traveler · Existing model

![Traveler at rest](Assets/Cinderport/Art/Traveler_Rest.png)

- Tousled black hair, one cowlick and a violet tint in shadow. Carry the purple scarf, brown pack and gold pendant through every shot. From behind, read pack and scarf. From the front, keep the pendant visible.
- Check the letter scene above. The green hat and feather belong to the courier. Check ownership on reverse shots so the traveler never inherits the hat.
- Start with a slight forward lean and a hand on the strap. Draw the shoulders in during the storm. Relax the hands on the return. Let posture show how the traveler changes.
- The [guard-break sheet](Assets/StreamingAssets/Cinderport/TravelerBreak.png) holds 12 poses in four columns and three rows, played in 19 steps over 1.45 s. The shield cracks into six fragments. The traveler kneels, gasps, trembles at the shoulders, then stumbles upright. Keep the impact facing and ground the feet and shadow.
- The [sword counter sheet](Assets/StreamingAssets/Cinderport/TravelerCounter.png) runs side, front, back from top to bottom. Mirror the side view for left. Holding guard after a perfect block raises the sword. Attack steps into an immediate cut, lowers the tip and recovers to guard. The 0.3 s arc travels in gold along the cut. Slice around the tip where it crosses the regular cell edge.
- The other eleven weapons share the [grip sheet](Assets/StreamingAssets/Cinderport/TravelerCounterGrip.png). [CounterPoseArt](Assets/Cinderport/World/CounterPoseArt.cs) layers each weapon at its hand coordinates per frame. Check mirroring, vertical facings, the returning grip and clearance around the eyes. Bow recoil moves only the visible pose. The collider stays planted.
- Give the broadsword a broad silver arc, daggers crossed trails, the spear a straight thrust and the hammer an orange impact ring. Distinguish bow, Gold Gun and Scattergun by fletching, gold and five sparks in a fan. Staff light expands in violet. The grimoire sends three ice shards and the boomerang spins back to the hand. These counters resolve once per target. Oathblade resolves the close cut and crescent separately.

#### Three friends · Proposed designs, portraits pending approval

| Detail | Kael | Luna | Aria |
|---|---|---|---|
| Initial recruitment rank | R · Melee protection | SR · Ranged magic | SSR · Healing support |
| Silhouette | Broad shoulders, short coat, round shield | High ponytail, crossbody book bag, long staff | Bell-shaped capelet, low twin braids, handbell |
| Palette | Chestnut `#A34D35`, moss `#607747` | Indigo `#414579`, icy cyan `#8DDCE5` | Ivory `#F4E8CC`, sage `#71A995` |
| Face and hair | Short copper-brown hair, thick brows, toothy smile | Long dark blue hair, thin brows, one raised | Honey hair, round eyes that narrow with a smile |
| Habit | Peers ahead on tiptoe while waiting | Holds a page down with one fingertip while thinking | Clutches the clapper when nervous |
| Recruitment shot | Looks back at the forest ferry and offers a hand aboard | A star chart reflected in her eyes in a port loft | Bends over a bandage in the clinic after rain |
| Keep at small size | Shield rim | Gap between ponytail and staff tip | Cape hem and bell |

**Follower attacks · In game.** The [attack sheet](Assets/Resources/Companions/CompanionTechnique.png) has four drawings per row. Aria holds her bell to her chest, raises it, winds up and sweeps low. Kael crouches, lifts the shield, jumps and strikes the floor. Luna draws back, fires in midair, raises the staff and plants it. Match [faces and proportions](Assets/Resources/Companions/CompanionMotion.png) and [clothing, gear and light](Assets/Resources/Companions/AttackPoses.png). Use Point filtering at 236 pixels per unit. Anchor each drawing to the feet and mirror for left. Keep the shadow and collider on the floor when a pose lifts off.

**Group shots.** Start with four black silhouettes on a shared baseline. They must read without names or effects. Use the traveler’s head as a unit. Give each friend equal detail and let the UI show R, SR and SSR. Upgrades keep faces and key colors, changing clasps, trim or personal items first.

**Expressions.** Draw calm, joy, worry, anger, surprise and disappointment on one base. Lock head angle, hairline, shoulders and light. Adjust brows, eyes, mouth and slight cheek shading. Approve calm and worried first. Confirm the difference survives at icon size.

<a id="story-en"></a>
### 03　Locations and storyboards

**The Beginning.** Stage the [training pier](Assets/Scenes/The%20Beginning.unity) on the [quay](Assets/Cinderport/Art/Exploration/Ground-f44027164537.png). Keep [Linn](Assets/Cinderport/Art/Resident_0.png) left of the [practice post](Assets/Cinderport/Art/Trail_11.png), with two [bells](Assets/Cinderport/Art/FerryBell.png) at the south gate. The first spark lights a wick. The cyan ring closes to gold, one bell lights per landed counter, then the path opens. Keep Ember small and leave the aiming mark visible. Reuse the invitation as a memory before Pip rings the bell.

| 01 · The crossing stones | 03 · The invitation |
|---|---|
| ![Wet stepping stones](Assets/StreamingAssets/Cinderport/StoryTrail.png) | ![Linn hands over the bell](Assets/StreamingAssets/Cinderport/Dispatch.png) |
| The traveler's outstretched arms balance a high step. Let the ducklings cross below. | Hold the envelope and bell between Linn and the traveler. The hands set the scale for the promise at the end. |
| **06 · One flash** | **13 · Homecoming** |
| ![Storm](Assets/StreamingAssets/Cinderport/StoryStorm.png) | ![Reunion](Assets/StreamingAssets/Cinderport/StoryHome.png) |
| Darken the tower. Let the ship's one light pick out the rough sea. Keep the yellow hood visible. | Mum kneels and hugs Pip. The shell pin sets her apart from Mara. Keep the wet mailbag in view for the next shot. |
| **08 · A borrowed glove** | **09 · Fen's spare** |
| ![A borrowed glove](Assets/StreamingAssets/Cinderport/StoryCoal.png) | ![Fen's spare](Assets/StreamingAssets/Cinderport/StoryLens.png) |
| **10 · Clear glass** | **11 · The last turn** |
| ![Clear glass](Assets/StreamingAssets/Cinderport/StoryRinse.png) | ![The last turn](Assets/StreamingAssets/Cinderport/StoryFocus.png) |

**Chapter One sequence.** The [67 pictures in story order](Documentation/Chapter-One-Storyboard.md) include 35 main story illustrations (31 in one run), five replies and 27 side scenes. In 08–11, hold the shape of the brass rim and its three mounting holes as the glass changes from cracked to cloudy to clear. The old glass stays with Pip. Fen gives the traveler the spare. Keep all five pebbles above the caption in Orin's reply.

Five replies change the morning post. The wish determines which paper boat closes the chapter. Memories uses the story pictures. The victory gallery and loading art have their own sequences.

#### Loading illustration · Waiting at the pier

![The traveler sits on a wooden pier, watching a paper boat and the far lighthouse.](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)

**Existing · LoadingHarbor.** Seated at left, the traveler looks past the paper boat toward the lighthouse on the right shore. Leave dark water at bottom center for Unity’s location title and three pulsing diamonds.

| Reference to attach | Preserve across shots |
|---|---|
| [Traveler at left in Kael’s recruitment illustration](Assets/StreamingAssets/Cinderport/RecruitKael.png) | Large head, short body, round face, cowlick, warm whites and dark brown eyes with highlights |
| [Rear three-quarter view after the spider fight](Assets/StreamingAssets/Cinderport/AftermathSpider.png) | Knitted purple scarf, beige short sleeves, square brown pack, gold buckle and gold-rimmed diamond amethyst |
| [Port at night](Assets/StreamingAssets/Cinderport/Harbor.png) | Red-and-white lighthouse at right, gold beam pointing left, blue-violet sky and teal sea |

Supply a text-free 1672 × 941 image. Fit the whole frame proportionally at 4∶3, 16∶9 and 21∶9. Keep both hands, the paper boat and the top of the tower visible.

#### Loading illustrations · Actions along the road

Match the pier’s pixel density, face and costume. Choose the pose, center of gravity and gaze before designing the surroundings. At thumbnail size the traveler’s actions in consecutive shots should read by silhouette alone. Show both eyes when facing the camera. In laughter or sleep, closed eyes leave the brows and mouth to carry the expression.

| Destination and source | Shot and pose | Lighting reference |
|---|---|---|
| [Lantern Wood](Assets/StreamingAssets/Cinderport/LoadingWood.png) | Run in profile, palm chasing a firefly. | [Forest dusk](Assets/StreamingAssets/Cinderport/Woodland.png) |
| [Eastwatch](Assets/StreamingAssets/Cinderport/LoadingCoast.png) | Spread both arms and leap across spray between rocks. | [Coastal spray](Assets/StreamingAssets/Cinderport/AftermathSaltback.png) |
| [Sunken Grove](Assets/StreamingAssets/Cinderport/LoadingGrove.png) | Look up from the water as the traveler swings toward us with both hands on a vine, boot skimming the surface. | [Submerged arches](Assets/StreamingAssets/Cinderport/AftermathTide.png) |
| [Briar Hollow](Assets/StreamingAssets/Cinderport/LoadingBriar.png) | Peek around a trunk, eye to eye with a small purple slime. | [Slanting light through vines](Assets/StreamingAssets/Cinderport/AftermathBriar.png) |
| [Bell Ruins](Assets/StreamingAssets/Cinderport/LoadingRuins.png) | Brace on a stone step, lean back on the bell rope and startle white doves into flight. | [Chapel sunset](Assets/StreamingAssets/Cinderport/AftermathGhost.png) |
| [Ashen Causeway](Assets/StreamingAssets/Cinderport/LoadingForge.png) | Grip the brass rail with both hands and lift one knee to work the bellows. | [Kiln and copper pipes](Assets/StreamingAssets/Cinderport/AftermathKiln.png) |
| [Starfall Vault](Assets/StreamingAssets/Cinderport/LoadingStars.png) | Stand on tiptoe at a brass telescope, tracking a meteor. | [Moon and orrery](Assets/StreamingAssets/Cinderport/AftermathMoon.png) |
| [The Brass Mug](Assets/StreamingAssets/Cinderport/LoadingInn.png) | Flip a pancake in a pan and follow it up with the eyes. | [Supper on a rainy night](Assets/StreamingAssets/Cinderport/SupperShip.png) |
| [Reedwater Coast](Assets/StreamingAssets/Cinderport/LoadingReeds.png) | Lie on the bank, lift a net and laugh with eyes closed as a silver fish leaps out. | [Dawn among reeds](Assets/StreamingAssets/Cinderport/RecruitKael.png) |
| [Trail Camp](Assets/StreamingAssets/Cinderport/LoadingTrail.png) | Curl in a hammock with the pack as a pillow and a sleeping squirrel alongside. | [Fire and tents](Assets/StreamingAssets/Cinderport/Campfire.png) |
| [Last Watch Atoll](Assets/StreamingAssets/Cinderport/LoadingAtoll.png) | Brace one boot on the bow and look through a spyglass. Keep the stance distinct from [turning the wheel](Assets/StreamingAssets/Cinderport/StoryCastOff.png) and [jumping ashore](Assets/StreamingAssets/Cinderport/StoryAtoll.png). | Moonlight over the reef and a gold reflection from each buoy. |

Related destinations share art according to the [destination lookup](Assets/Cinderport/World/HarborPlaces.cs). Seven arenas with entrance banners keep them. Reserve a dark area at bottom center. Test the longest location name against bright props in game.

**Motion layer.** [Travel effects](Assets/Cinderport/UI/HarborLoadingMotion.cs) use the upper left of the full image as the origin on a 640 × 360 guide. Place motion between the still illustration and still captions. The beacon flashes twice, embers drift above forge and campfire, and water sprays from the boot on the vine swing. Recalibrate to wicks, water, window frames and characters after an art swap. With flashes off, keep movement and suppress starbursts and brightness changes.

#### Water and lava

Give ponds short slow ripples, rivers downstream streaks and the sea long horizontal reflections. Fountain jets fall into fine ripples. Lava rolls slowly in gold and orange. Keep decks, bank stones and arena floors motionless so landing warnings stay clear.

**Last Watch Atoll · B17.** Long highlights follow the swell offshore. Where the water meets the north quay, a short reflection runs back out. Draw the [breakers](Assets/Cinderport/Combat/WatchSurf.cs) at 16 pixels per unit. The lip overtakes the base, folds and falls in separate streams. Break the crest in patches. Spray and foam should reach each stretch of stone together. As the water drains, leave broken curls of foam in the channels beneath the next warning. Keep them inside the flooded area. Follow Bellmaw’s dive with bubbles that rise where she passed. Let the [spray](Assets/Cinderport/Combat/WatchWater.cs) fall in arcs and leave broken ripples. In phase three, deepen the blue between the highlights as the camera pulls back. Let the [swell](Assets/Cinderport/Combat/WatchStorm.cs) reach the nearest arch first. Split the spray at the feet of each pier.

**Tail sweep and framing.** Keep the first splash at the point where the flukes strike. Let the [shoulders](Assets/Cinderport/Combat/WatchMotion.cs) carry forward and dip behind a narrow rim of foam, then lift and settle. Keep this motion through a counter or a broken chain. As the second chain breaks, ease the camera back and hold it still before the first Twin tide warning.

Legacy `Water` and `Water Tiles_*` tiles inherit the source atlas contour. On new backgrounds choose the flow in [HarborCurrent](Assets/Cinderport/World/HarborCurrent.cs) and inspect the [water mask](Assets/Resources/HarborCurrent.shader). After replacement, lock the camera and compare banks, bridges and alignment before and after pause.

#### Nine guardians · Chapter One proposals

| Location | Distant silhouette | Environment and warning |
|---|---|---|
| West Kiln | Square shoulders and furnace core | Seams heat up and broken fissures appear on the floor. |
| Tide Shrine | Crescent edge, tidal markings | Water retreats before a white crest forms. |
| Slime King's Hall | Springy dome and small crown | Body compresses as the round landing shadow contracts. |
| Ghost Court | Hollow cloak with a broken hem | Flames lean together. An empty seal appears on the floor. |
| Crystal Keep | Two curved gold horns, wide ice-blue shoulders, crystal pincers and floating crystal tail. See [Crystal Knight.png](Assets/Sprites/Crystal%20Knight.png). | Facets glint in turn. A straight line lights on the ground. |
| Briar Keep | Fruit clusters and tangled vines | Leaves roll inward against a jagged danger outline. |
| Spider Den | Low body, radiating legs | Threads tighten and knots illuminate in sequence. |
| Prism Mine | Crystal crab, brass bell, stone pincers and rose quartz | A strip marks a charge and a circle marks a landing. |
| Moonvault | Silver moon wings and gold crescent crown | Avoid the impact. Enter the green halo at moonfall. |

Inspect the [kiln](Assets/StreamingAssets/Cinderport/Kiln.png), [tide](Assets/StreamingAssets/Cinderport/Tide.png) and [guardian sheet](Assets/StreamingAssets/Cinderport/Guardians.png). These are staging proposals. Synchronize motion and visible ranges with the actual hit checks.

<a id="aftermath-en"></a>
#### Seventeen wins, seventeen aftermaths

**Tone.** After the final hit, give the player a quiet moment. Lead the eye from evidence of the battle to one small event, an ember in a palm or a bud on a rim. The five inland fights can occur in any order, so show only the relic of this fight.

**Continuity.** Match the traveler in [Kael’s ferry](Assets/StreamingAssets/Cinderport/RecruitKael.png), [Luna’s chart](Assets/StreamingAssets/Cinderport/RecruitLuna.png) and [Aria’s clinic](Assets/StreamingAssets/Cinderport/RecruitAria.png). Give profiles warm eye whites, dark brown pupils and a pin of light. Group pixels under purple-black contours for hair, scarf weave and leather edges. Catch the ember, moon or prism light on the figures, with layers of value behind them.

##### 01 · West Kiln · A Flame to Carry

![The warden rests both fists on the ground. The traveler kneels to receive an ember.](Documentation/Art/Kiln-Warden-Aftermath.png)

> “I thought it would burn.”

**Plate 01.** Lower the camera to the furnace door. The iron fists that just came crashing down lie still. Thin smoke rises from twin stacks. Put the open door on the left and the traveler’s cupped hands on the right. One tiny ember lights both faces. Let the viewer decide whether the warden lost or chose to pass on the flame.

**Sound and transition.** Let the last clang decay into a low crackle. Give the ember a moment, then place the optional line on the dark stone floor. Keep the current objective on return. The lighthouse will need the ember. Tide Shrine is still next.

##### 02 · Tide Shrine · The Moon Held Still

![A crowned jellyfish lowers its tentacles. The traveler crouches on mossy stone before a perfect reflection of the moon.](Documentation/Art/Tide-Oracle-Aftermath.png)

> “The moon held still.”

**Plate 02 · Tide Oracle.** Skim the surface at the flooded shrine steps. At left the crowned jellyfish softens its expression and lowers its glowing tentacles. At right the traveler hugs their knees on a mossy stone and looks down. For the first time, the full moon beyond the arch comes together in the quiet ripples. Cool light answers the warmth of West Kiln.

##### 03 · Slime King’s Hall · It Almost Fits

![A tiny slime peeks out from a huge fallen crown. The traveler smiles, one hand suspended in midair.](Documentation/Art/Slime-King-Aftermath.png)

> “It almost fits.”

**Plate 03 · Tide-Crowned Slime King · Tidegel Crown.** Frame a low close-up of an enormous mossy crown tilted beside a puddle on stone tiles. A small blue slime peeks out with red eyes. On the right, the crouching traveler breaks into a smile, an outstretched hand hovering. Late golden sun through the old hall windows breaks the tension of the fight.

##### 04 · Ghost Court · Morning Watch

![The courtyard gates open to dawn. The ghost dissolves into the morning glow, leaving a gold seal on the threshold.](Documentation/Art/Dread-Magistrate-Aftermath.png)

> “Morning watch. At last.”

**Plate 04 · Dread Magistrate · Warden’s Seal.** Look past the dying candles in the courtyard through open wooden doors. Rose-gold dawn spreads over distant ruins. The long-serving ghost stretches, sighs and drifts into daylight as motes. A gold seal lies on the stone threshold, casting a long shadow. The traveler kneels at left to watch the ghost go.

##### 05 · Crystal Keep · It Followed Me Home

![The traveler lifts a heart-shaped prism. A red dot lands on their nose. The floating knight with two gold horns is reflected in crystal at right.](Documentation/Art/Crystal-Warden-Aftermath.png)

> “It followed me home.”

**Plate 05 · Crystal Warden · Prism Heart.** Focus close on the faceted heart in the traveler’s hands at left. A red pinpoint refracts onto their nose, anticipating the dot that crosses Mara’s desk back in port. Reflect the original sprite in the towering blue wall on the right, with two curved gold horns, ice-blue pauldrons and a hovering crystal tail in place of legs. Clear daylight enters through a crack in the cave roof.

##### 06 · Briar Keep · One Drop

![A purple and gold chalice catches a raindrop and sprouts among the vines. A top-hatted grape beast sleeps nearby.](Documentation/Art/Briar-Sovereign-Aftermath.png)

> “One drop. Then another.”

**Plate 06 · Briar Sovereign · Thorn Chalice.** Sunlight reaches the court through a trellis and old stone arches. At center, a first clear drop falls from a leaf into the purple and gold chalice. A tiny splash, a fresh green shoot on the rim. At left the purple grape boss sleeps against a pillar, a red band around its top hat. At right the traveler leans in to watch.

##### 07 · Spider Den · Wheels on the Road

![Webs hang loose at the cave entrance. Holding the astrolabe in their right hand, the traveler watches a cart cross the valley as the green spider retreats.](Documentation/Art/Brood-Weaver-Aftermath.png)

> “Wheels on the road again.”

**Plate 07 · Brood Weaver · Silk Astrolabe.** Look out from inside the dim cave. Torn webs hang on either side. At left, bend the traveler’s right elbow and show the back of the hand holding a ring at chest height. A little gold astrolabe and amethyst pendant hang in front of the knee. Follow the traveler’s gaze to a sunlit track in the valley and a cart bound for the morning market. At right the translucent green spider retreats quietly into the shadow of the wall.

##### 08 · Prism Mine · The Bell Below

![The traveler looks at a golden mainspring set down by the clockwork crab in the mine.](Documentation/Art/Copper-Heart-Aftermath.png)

> “The last tick sounded like a knock.”

**The Copper Heart.** The crystal crab’s hands overlap on the dial. Its eyes close. Hands on knees, the traveler bends to hear the spring touch the ground. Mine rails curve away toward orange lamps.

##### 09 · Moonvault · A Thread of Sky

![The traveler and the moth face each other across the water. A thread of moonlight glows between them.](Documentation/Art/Moon-Eater-Aftermath.png)

> “For one minute, every star went still.”

**Moon-Eater.** A silver thread drifts from the moons on the wings at right toward the traveler. Starlight reflects in the stone. The armillary sphere at left echoes the distant full moon. Keep the purple scarf and pack charm visible under the gold rim light.

##### 10 · Keelgrave · All Aboard

![Kael and the traveler sit on the ferry’s edge. The old copper diving helmet reflects a sail returning on the horizon.](Documentation/Art/Drowned-Captain-Aftermath.png)

> Kael counts the passengers twice. This time the captain makes it home.

##### 11 · Starfall Vault · An Open Sky

![Luna and the traveler lie in the grass, watching a giant ray woven from starlight swim past the broken dome.](Documentation/Art/Star-Eater-Aftermath.png)

> Luna closes her atlas. The last star finds its own way back.

##### 12 · Thornheart · The First Bloom

![Aria and the traveler stroke a white deer. White flowers bloom in its discarded thorn collar.](Documentation/Art/Thorn-Matron-Aftermath.png)

> Aria leaves the collar in the moss. The grove can breathe again.

##### 13 · Amber Shoals · True North

![A giant turtle carries amber across a sunlit bay.](Documentation/Art/Saltback-Aftermath.png)

> All three needles turn together. The old shell slips beneath the foam.

##### 14 · The Sunken Hold · Last Delivery

![The letter gull flies over a shipwreck.](Documentation/Art/The-Letter-Gull-Aftermath.png)

> One dry letter. The gull knows the way.

##### 15 · Starlit Breakwater · A Second Sky

![A star ray swims below the lighthouse.](Documentation/Art/Astral-Ray-Aftermath.png)

> The lamps go out one by one. The stars keep swimming.

##### 16 · The Last Ferry · Your Turn Now

![At the moonlit ferry the traveler raises a sword at left. At right the knight looks out from a brown hood. A candlelit paper boat drifts in front of the ferry.](Documentation/Art/Oathbound-Knight-Aftermath.png)

> His sister's note is folded into the boat. "I'm home, big brother. Your turn."

**Knight design.** L05 and B16 in the [enemy reference](Documentation/Art/Enemy-Reference.png) depict the same knight. For the standoff, flip the first [idle frame](Assets/Sprites/HoodedKnight/hooded%20knight%20idle.png) horizontally (100 × 100). For the sweep, use frame seven of the [attack sheet](Assets/Sprites/HoodedKnight/hooded%20knight%20attack.png). A small gold crown rests on a deep brown hood enclosing the head and cheeks. Only the square gray iron faceplate shows, with the middle of three slits slightly longer. Show one round shoulder plate, three dark chest clasps, black trousers from waist to gray boots, and a short loop of fine chain at the hip. A torn cape hangs behind to the rear foot. Leave the front of the waist bare. Avoid a full bucket helm or gold-trimmed robe.

**Composition.** On the right the knight bends his front knee and plants the rear foot. Both hands at the waist, silver blade angled up and left, tip just above his crown. At left, show the traveler from behind in partial profile, feet planted, sword raised in challenge. Use [Kael’s ferry](Assets/StreamingAssets/Cinderport/RecruitKael.png) for face, proportions, purple scarf and pack, the [sword counter sheet](Assets/StreamingAssets/Cinderport/TravelerCounter.png) for grip and length, and [Waiting at the pier](Assets/StreamingAssets/Cinderport/LoadingHarbor.png) for lighting and water. At 1672 × 941 leave ripples along the bottom for captions.

Frame the shallow flagstones of the [arena](Assets/Cinderport/Art/Exploration/LastFerry.png) with old pilings, mooring lines and willows. At half health four lamps fade in sequence. The reflection swings 0.34 s early. Blue lanes mark dashes, orange circles sweeps or rising cuts, purple double rings plunges. The reflection signals direction and timing only. A gold timing ring cues a perfect guard. A deflected ordinary attack produces a blue flash. Only successful counters show damage.

**Motion.** [Knight motion](Assets/Cinderport/Combat/KnightMotion.cs) takes the front armor from attack frame seven, the back, cape and silver blade from frame nine. Preserve 16 PPU, 180 × 100 slices and read access. Crouch and bring the sword to the hip before a dash. Wind the tip behind the shoulder before a sweep, lower it to the water before an upward cut. The B16 feint starts as an overhead chop and withdraws at shoulder level. Only a real chop gets gold and a guard sound. Both feet clear the ground in a leap. Leave the shadow on the stones. Up close the knight can vault over the traveler and turn in midair. Finish sidesteps, retreats and pursuit after a miss before the next warning.

**Twin moon cuts.** At 500 / 1,000 HP the knight’s eyes turn red. He kneels, holding his pendant. Silver-blue light climbs from palm to visor and flashes red at the eyes. He rises, draws back and fixes his tip low over the water. Fine moonbeams descend onto the ferry. Silver-white light runs from guard to point. Cut from below. The upper horn of the first crescent leads as sparks climb the curve. Hold the sword overhead, draw both hands back and cut down. The lower horn now leads and the sparks follow it down. Each wave leaves the blade as it passes horizontal. Hold the raised pose between cuts.

**Light and timing.** Lead with the white edge. Leave the ice-blue trail and reflection behind. Two thin lines of broken ripples show each path. Reserve gold for guarding. Gather light for 0.90 s on the rise and 0.72 s on the descent. At 200 HP these become 0.79 and 0.70 s.

**Scale.** Use 16 PPU and a fixed scene scale of 0.54 for idle, attacks, jumps and kneeling. Open the [twelve motion studies](Documentation/Art/Oathbound-Knight.html) locally in a browser. Step with the arrow keys. Use one magnification throughout and check the helmet and shoulder plate. When the sword reaches farther or the jump peaks, adjust only the framing.

**In battle.** The visor glows blue at first. Red eyes stay lit after half health, hidden by the hood when facing away. Waves and reflections stay silver-blue, guard cues gold. A first-phase break lights the cracks as he kneels on one knee, revealing a gold pendant. Remove the six posture pips during the oath. Once he rises, counters show sparks and damage while he continues his chain. Alternate the attack and counter cues under the health bar to keep the hands visible.

**Closing sequence.** Follow [the duel](Assets/Cinderport/Combat/KnightDuel.cs) and [its effects](Assets/Cinderport/Combat/KnightDuelArt.cs). Trace a real arc around the traveler before warning of a flank attack. Cracks on the water stay where they formed. Keep them distinct from the gold guard cue. For Eclipse, darken the landing as the blade gathers light for 1.46 s. Three cuts lead to one broad crescent. At 100 HP fracture the visor, trail the red eyes and bring in the drums. A landed counter gets a cross of sparks, a metallic note and 0.075 s of shared hitstop. Keep the knight at the same size. On the player’s third consecutive Oathblade counter, replace the usual wave with a larger one and show `FULL MOON!`.

**The Last Ferry · Farewell.** The [farewell animation](Assets/Cinderport/Combat/KnightFarewell.cs) keeps the B16 faceplate, cape and silver sword. Allow about three seconds after the last hit. He stumbles back, plants the point in the shallows and drops to his rear knee. The red eyes go dark. He lowers his head to the pendant and releases the hilt. Boots, cape and visor dissolve in order into silver-blue motes, the reflection fading with him. Keep the sword and its own reflection at their last angle and pixel position. The pendant’s glint goes out last. Relight the four lamps and dissolve through ripples into the first-victory scene. The traveler can then pull the blade from the water.

##### 17 · Last Watch Atoll · An unbroken voice

![Bellmaw · An unbroken voice](Documentation/Art/Bellmaw-Aftermath.png)

**Soundings in the Deep.** Use B17 for the indigo head, turquoise markings and coral. The bell and chain have come away. The traveler lies flat on the stone quay and touches her nose. Leave both closed eyes and the contact point above the captions. Match the aqueduct to the approach from the sea.

**Playback.** Pair the seventeen text-free illustrations in [Documentation/Art](Documentation/Art/) and [StreamingAssets](Assets/StreamingAssets/Cinderport/). Use two gallery pages with nine and eight records. The first nine keep existing clear records, 10–12 are companion trials, 13–15 are sea discoveries and 16 stays with the Oathbound Knight. Keep 17 anonymous until Bellmaw surfaces off the north quay. Save the first win before playback. Replay from Stories → Bosses in the pause menu or Victory gallery in the journal. Replays grant no rewards.

<a id="play-en"></a>
### 04 · Readability in play

**Speech above characters.** Show unvoiced English lines above companions during play. Keep the action and controls live. Use translucent Harbor Ink with Letter White text and a short tail to the speaker. Follow the character. Shift the box at screen edges, keeping the pointer in place. Skip off-screen chatter.

| Proposed timing | Speaker | Entering Ghost Court |
|---|---|---|
| 0.0–2.0 s | Kael | “Did that statue move?” |
| 2.2–4.2 s | Luna | “Only when you blink.” |
| 4.4–6.6 s | Aria | “Luna, please.” |

- One speaker and at most two lines. Combat cancels pending banter. Give healing priority. Avoid popups for routine attacks.
- In a crowded doorway keep faces, interaction prompts and hazards clear. Hide chatter if necessary. Keep one equipment row below and companion information at the side.
- Pair recruitment labels with symbols. Give R one green diamond, SR two violet and SSR three gold. The full portrait remains on the party page after skipping.
- Healing motes rise, shield arcs close, enemy boundaries converge. Check all three in grayscale.

<a id="make-en"></a>
### 05 · Production and acceptance

| Asset | Baseline or proposal | Delivery check |
|---|---|---|
| Chapter art | 35 story pictures including alternate endings, five replies and 27 side scenes as PNGs at 1672 × 941, about 16∶9 | Text-free. Check people, hands and tokens at 4∶3, 16∶9 and 21∶9 |
| Traveler idle | Current 202 × 282, 224 PPU, Point, mipmaps off | [Import settings](Assets/Cinderport/Art/Traveler_Rest.png.meta) give a pivot near (0.5495, 0.3708) specific to this sprite |
| Companion sprites | Proposed transparent PNG, front, side and back idle first | Match height and soles in scene. Check foot sliding, pale fringes, obscured faces and handedness frame by frame |
| Busts and icons | Proposed 1024² master, 256² icon | Crop the same drawing. Check gaze and identifying features at 48 × 48 |
| Recruitment portraits | Proposed 1536 × 2048 cutout, separate background | Include hair tips, hands, feet and props. Typeset name and rarity in Unity |

**Directories.** Existing illustrations and master sheets are in [StreamingAssets](Assets/StreamingAssets/Cinderport/), in-scene sprites in [Art](Assets/Cinderport/Art/). Start concepts outside the repository. Import only the files needed at runtime once approved. When replacing an asset keep its Unity metadata and GUID. Check slicing and runtime paths.

**First review sequence**

1. Line up four characters, front, side and back. Confirm silhouettes, clothing ownership and palette.
2. Make one small icon and idle sprite per character. Check under the trees of Lantern Wood, by the south pier lights and on a stormy night.
3. Once approved, add variants, locomotion and combat. Record all four crossing a bridge, entering a doorway, healing and talking in play.
4. Finish recruitment and group scenes last. If small sprites are hard to identify, improve silhouettes before producing more.

<a id="brief-en"></a>
### 06 · Shared illustration brief

**Enemy workflow.** Before designing, redrawing or adding any enemy or boss, open the [enemy reference PNG](Documentation/Art/Enemy-Reference.png). Choose the closest card number and check face, proportions, silhouette, palette and pixel size. Supply that sheet and the selected original with the request. Specify which image sets clothing, materials and ambient light. For new or revised designs, update [EnemyReference.cs](Assets/Cinderport/World/EnemyReference.cs) without changing existing numbers. Use `Cinderport → Export Enemy Reference` in Unity to replace the same PNG. Check and commit it with the change.

**Motion references.** For F01–04 and S01–03, pin the body in each of the eight [poses](Assets/Cinderport/Combat/FieldMotion.cs) before letting a wing or claw reach. Keep the size and outline of the resting body through the challenge. B08 uses CopperHeart, CopperRising and [AwakenCopper](Assets/StreamingAssets/Cinderport/AwakenCopper.png). Follow the clock hands to the raised pincers. B09 uses MoonEater, MoonUnfolding and [AwakenMoon](Assets/StreamingAssets/Cinderport/AwakenMoon.png). Open the wings against the eclipse. For B17 match [Bellmaw](Assets/StreamingAssets/Cinderport/Bellmaw.png), [the rise](Assets/StreamingAssets/Cinderport/BellmawRise.png) and [the call](Assets/StreamingAssets/Cinderport/BellmawCall.png) by the turquoise eye, brass bell and red coral. First show the whale off the north quay. Track her shadow beneath the waves, then frame the breach in white spray and catch the light on the bell as she sings. Keep all three poses at the same scale. Move the camera in for the close-up. Keep the safe lane and the mint circle clear of foam. For Tail sweep, lift the tail before the slap and tilt the chain and bell with the body. For Twin tide, let the two crests face each other and curl at slightly different rates. Both whitecaps turn gold together on each beat. A gold thread leads from a successful ranged counter to the bell. If this interrupts the second beat of Twin tide, send a gold ripple from the bell to the new crest and throw the foam to both sides.

**B17 · Farewell.** Pull the [chain](Assets/Cinderport/Combat/BellmawChain.cs) taut and let it shiver before each break. Release four links at the first phase change, three at the next and three at victory. The outermost link flies farthest. Give each landing its own small splash. Use [BellmawFreedom](Assets/StreamingAssets/Cinderport/BellmawFreedom.png) for the loose bell, open eye and lowered head. Keep the traveller in frame as Bellmaw turns back, closes her eye and slips under. Dissolve the last spray into [An unbroken voice](Documentation/Art/Bellmaw-Aftermath.png) over the final 0.28 seconds of the 2.1-second farewell.

Attach the actual reference images at each handoff. Label the one that sets the face, the one for clothes and the one for light. Change one variable per pass. Put approvals back on this page so the next artist can tell a proposal from an approved design.

> **Example · Kael, first concept pass**
> Draw a character sheet for Cinderport, an original top-down pixel RPG. Use the attached Traveler_Rest for proportions and outline weight only, Dispatch for pixel texture only. Kael is an eager childhood friend who gets nervous sometimes. Copper-brown short hair, thick brows, short moss-green coat, chestnut leather buckler. Show front, left and back, soles level, with a gap between shield and chin in profile. Neutral light gray background, even light, crisp blocks of color. Keep the hair and soles intact. Omit purple scarf, traveler’s backpack, text, watermark, light effects and interface. This pass checks silhouette and palette only.

| Record for each image | What to include |
|---|---|
| Identity | Character, chapter, scene, asset, version, proposed or approved |
| References | Paths to attachments, required details, allowed changes |
| Composition | Camera, pose, gaze, light, negative space, crop |
| Delivery | Dimensions, transparency, import settings, in-game capture |
| Review | Continuity, map legibility, possible spoilers, requested revisions |

<a id="ja"></a>
## 日本語 · 美術設定集 01 · 第1章 灯りと帰航

[English](#en) · [日本語](#ja) · [简体中文](#zh)

![夜の港。右下の旅人が海の向こうの灯台を見つめる。](Assets/StreamingAssets/Cinderport/Harbor.png)

**まず灯りをひとつ見せる。誰がその灯りを待っているのだろう、と感じてもらう。**

第1章をつなぐのは二度の明滅。Pip と母は海を挟んでおやすみを言い合う。嵐の夜、二度目の光がなかなか届かない。同じ海を画面に残し、何が欠けたのかをプレイヤー自身に見つけてもらう。

**凡例**　「現行」はリポジトリで確認できる原画やインポート設定。「方針」は次の制作工程の指針。「候補」は未確定の外見、色、仕様を示す。第1章の図鑑には本編7体、隠し3体、仲間の試練3体、海上3体のボスを収録。以降の地域、登場人物の数、結末は脚本の決定を待つ。

**敵を描く前に必ず[敵一覧の PNG](Documentation/Art/Enemy-Reference.png)を開く。** 旧版、保管中のキャラクター、野外・海上・夜間の敵、精鋭、物語の守衛、全ボスを1枚にまとめている。カード番号から造形を探す。地名の後の番号は流用元のスプライトを示す。一覧では表示サイズをそろえているので、大きさ、光、動きはシーンで確認する。

[画面設計](#look-ja) · [4人の設定](#cast-ja) · [絵コンテ](#story-ja) · [勝利後の絵](#aftermath-ja) · [視認性](#play-ja) · [制作](#make-ja) · [依頼書](#brief-ja)

<a id="look-ja"></a>
### 01　画面設計

| 現行・森の手紙 | 現行・旅人の動作表 |
|---|---|
| ![手紙の受け渡し](Assets/StreamingAssets/Cinderport/Dispatch.png) | ![旅人のポーズ](Assets/StreamingAssets/Cinderport/Traveler.png) |
| 赤い封蝋、手渡す手、2人の顔の順に視線を導く。 | 縮小時も毛先、マフラー、背負い袋で旅人と分かるようにする。 |

**方針**　緻密なピクセルイラストを継承する。近景の葉は暗い塊で四隅を押さえ、中景の人物は輪郭を明快にし、遠景は寒色の空気遠近法で奥行きを出す。布のひだは2～3段階の明暗で表す。最も明るい画素は瞳、金具、灯芯に残す。顔に余分な目に見える点を散らさない。

| 画面 | 一目で伝えるもの | 省略できるもの |
|---|---|---|
| 見下ろしマップ | 動くもの、道の先、危険 | 服のしわ、刺繍、小さな装身具 |
| 顔・会話立ち絵 | 目線、表情、本人を示す特徴1つ | 複雑な背景、装備一式 |
| 加入時の絵 | 固有の輪郭、職業が分かる動作、加入場所 | 絵に焼き込んだレア度、文字、枠 |
| 章の一枚絵 | 1つの動き、1つの光源、物語の問い1つ | 戦闘 HUD、コマ割り、説明文 |

#### マップの目印と舗装

ヒエラルキーで各シーンまたは試練の各階の `Local landmarks` を開きます。アクティビティでは盤面と一緒に動くように `Scenery` の下に置きます。このレイヤーの画像はボタンに重ねず、Raycast Target をオフにします。

森から市場までは轍が続きます。旧渡し場では巣に入る前に蜘蛛の糸が見えます。ツタの迷路の目印は白い花、イバラの迷路は散った花びらです。港の11地区には舗装の紋章があります。試練では入口や階段の小さな真鍮の線を数えると階数が分かります。

港町では `Local landmarks` を `Harbor World` の直下に置きます。経路案内には埠頭の設備の当たり判定と同じポリゴンを使います。船は橋から離して係留します。三つの隠し部屋では、作動の前後とも太陽と潮の印を見分けられるようにします。

木々に覆われた道では、`Top` タイルマップの視差オフセットを 0 にして道と揃えます。旅人が木の下に入ると樹冠が薄くなり、出ると元の不透明度に戻ります。`Canopy shade` にはコライダーを付けません。

[舗装用スプライト](Assets/Cinderport/Art/Stonework)はポイントフィルターで人物の下に描画します。動く攻撃予告が目立つよう、床の紋章は彩度を抑えて静止させます。プレイ時の大きさで入口、最寄りの操作対象、帰り道を確認します。

#### 作業用パレット・候補

下記を出発点とし、色同士の明度差を優先する。夜景の影は紫がかった濃紺にし、明部に余裕を残す。

| 名称 | 色値 | 用途 |
|---|---|---|
| 港の墨色 | `#0C122A` | 字幕の地、木陰の最暗部 |
| 夜海の青 | `#253567` | 対岸、屋根の陰 |
| 潮の青緑 | `#459DA3` | 浅瀬、嵐の後の水平線 |
| 航灯の金 | `#F6BD64` | 灯り、選択中の項目、帰航の合図 |
| 便箋の白 | `#FFF0CF` | 本文、紙の舟、顔の反射光 |
| マフラーの紫 | `#88458C` | 旅人の目印 |
| 封蝋の赤 | `#BE4941` | 封筒と手掛かりの差し色 |

<a id="cast-ja"></a>
### 02　第1章の4人

#### 旅人・現行の基準

![旅人の待機姿勢](Assets/Cinderport/Art/Traveler_Rest.png)

- ふわりとした黒髪と頭頂の跳ね毛1本。陰は紫がかる。紫のマフラー、茶色の背負い袋、金のペンダントを全カットで維持する。背面は袋とマフラー、正面はペンダントを見せる。
- 上の手紙の絵を参照。緑の帽子と羽根は配達人のもの。切り返しで持ち物の主を確認し、旅人には帽子をかぶせない。
- 最初は少し前傾し、肩ひもに手を添える。嵐では肩をすくめ、帰航時は両手の力を抜く。成長を姿勢で見せる。
- [ガード崩れの動作表](Assets/StreamingAssets/Cinderport/TravelerBreak.png)は横4列、縦3行。12ポーズを1.45秒、19ステップで再生する。盾が割れて6片になり、旅人は膝をつき、肩を震わせて息をつき、立ち上がるときによろめく。被弾時の向きを保ち、足裏と影は地面に置く。
- [片手剣の反撃表](Assets/StreamingAssets/Cinderport/TravelerCounter.png)は上から横、正面、背面。左向きは横を反転する。ジャストガードを維持すると剣を構え、攻撃入力で踏み込んで斬る。切っ先を下げてから構えに戻る。全体は0.3秒で、斬った方向に金の弧が飛ぶ。切っ先が均等な枠を越えるので余白を確保する。
- ほかの11種類は[握りの動作表](Assets/StreamingAssets/Cinderport/TravelerCounterGrip.png)を共有する。[CounterPoseArt](Assets/Cinderport/World/CounterPoseArt.cs) がフレームごとの手の座標に武器を重ねる。左右反転、上下向き、収めるときの握り、目と武器の間隔を確認。弓の後退は見た目だけで、当たり判定はその場に残す。
- 大剣は幅広い銀の弧、双短剣は交差する軌跡、槍は直線の突き、大槌は橙の衝撃の輪。弓、ゴールドガン、散弾銃は矢羽根、金光、扇状の5本の火花で見分ける。杖は紫の光が拡散し、魔導書は氷片3つを放ち、ブーメランは回転して戻る。これらの反撃は対象ごとに1回判定する。Oathblade は近接の斬撃と波を別々に判定する。

#### 3人の友人・候補案、立ち絵は未確定

| 要素 | Kael ケイル | Luna ルナ | Aria アリア |
|---|---|---|---|
| 初期レア度 | R・前衛の守り | SR・遠距離魔法 | SSR・回復支援 |
| 輪郭 | 広い肩、短い上着、丸盾 | 高いポニーテール、斜め掛けの書袋、長杖 | 鐘形の短いケープ、低い二つ編み、手鈴 |
| 配色 | 栗色 `#A34D35`、苔色 `#607747` | 藍 `#414579`、氷青 `#8DDCE5` | 象牙色 `#F4E8CC`、セージグリーン `#71A995` |
| 顔と髪 | 銅茶の短髪、太い眉、歯を見せて笑う | 濃紺の長髪、細眉、片眉を上げる | 蜂蜜色の髪、丸い目、笑うと細くなる |
| しぐさ | 人を待つとき背伸びして先を見る | 考えながら指先でページを押さえる | 緊張すると鈴の舌を握る |
| 加入時の絵 | 森の渡しで振り向き旅人に手を差し伸べる | 港の屋根裏で星図が瞳に映る | 雨上がりの診療所でかがんで包帯を結ぶ |
| 縮小時に残すもの | 盾の縁 | 毛先と杖先の隙間 | ケープの裾と鈴 |

**同行中の攻撃・実装済み**　[攻撃シート](Assets/Resources/Companions/CompanionTechnique.png)は各行4枚。上段の Aria は鈴を胸に抱え、掲げ、引き寄せ、低く払う。中段の Kael は腰を落とし、盾を振り上げ、跳び、地面に打ちつける。下段の Luna は杖を引き、空中で撃ち、杖を掲げ、地面に突く。[顔と頭身](Assets/Resources/Companions/CompanionMotion.png)、[服装・装備・光](Assets/Resources/Companions/AttackPoses.png)を参照。Point、236 PPU。各コマの足元に基点を置き、左向きは反転する。ジャンプ中も影と当たり判定は地面に残す。

**集合画**　共通の地面線に4人の黒いシルエットを置き、名前と演出を外しても区別できるようにする。旅人の頭を単位にし、3人の描き込み量は同じにする。R、SR、SSR は UI が示す。昇格後も顔と主色を維持し、留め具、縁取り、持ち物から変える。

**表情差分**　同じ下絵から平静、喜び、心配、怒り、驚き、落胆を作る。顔の角度、生え際、肩線、光源を固定し、眉、目、口、わずかな頬の影だけを変える。まず平静と心配を確認し、小さなアイコンでも違いが見えることを確かめる。

<a id="story-ja"></a>
### 03　場所と絵コンテ

**The Beginning**　[練習用の桟橋](Assets/Scenes/The%20Beginning.unity)には[岸壁の背景](Assets/Cinderport/Art/Exploration/Ground-f44027164537.png)を使います。[木人](Assets/Cinderport/Art/Trail_11.png)の左に [Linn](Assets/Cinderport/Art/Resident_0.png)、南門に二つの[鐘](Assets/Cinderport/Art/FerryBell.png)を置きます。最初の火の粉で芯がともり、水色の輪が重なると金色に変わります。反撃が当たるたびに鐘が一つずつ光り、道が開きます。Ember は小さく描き、的を隠しません。Pip と鐘を鳴らす前に招待状の絵を回想として再び使います。

| 01・飛び石 | 03・招待状 |
|---|---|
| ![濡れた飛び石](Assets/StreamingAssets/Cinderport/StoryTrail.png) | ![Linn から鈴を受け取る](Assets/StreamingAssets/Cinderport/Dispatch.png) |
| 旅人は片足を高く上げ、両手を広げてバランスを取る。足元をアヒルが横切る。 | 封筒と小鈴を Linn と旅人の間に置く。終盤の約束の場面でも手と鈴の比率を合わせる。 |
| **06・一度の光** | **13・再会** |
| ![嵐](Assets/StreamingAssets/Cinderport/StoryStorm.png) | ![再会](Assets/StreamingAssets/Cinderport/StoryHome.png) |
| 灯台を消し、船の一度の光で波を浮かべる。黄色いフードは見えるようにする。 | 母がひざをついて Pip を抱きしめる。貝の髪留めで Mara と区別する。次のカットにつながる濡れた郵袋を残す。 |
| **08 · 借りた手袋** | **09 · Fen の予備レンズ** |
| ![借りた手袋](Assets/StreamingAssets/Cinderport/StoryCoal.png) | ![Fen の予備レンズ](Assets/StreamingAssets/Cinderport/StoryLens.png) |
| **10 · 透き通ったガラス** | **11 · 最後のひと締め** |
| ![透き通ったガラス](Assets/StreamingAssets/Cinderport/StoryRinse.png) | ![最後のひと締め](Assets/StreamingAssets/Cinderport/StoryFocus.png) |

**第1章の流れ**　[物語順の全67枚](Documentation/Chapter-One-Storyboard.md)のうち、本編は差分を含む35枚（1周31枚）、返事は5枚、寄り道は27枚。08〜11では割れたレンズ、曇ったレンズ、透明なレンズのいずれも真鍮の枠と3つの取り付け穴の形をそろえる。古いレンズは Pip の手元に残り、旅人は Fen から予備を受け取る。Orin の返事では小石5個をすべて字幕より上に置く。

返事が5通そろうと朝の郵便が変わり、願いによって最後の紙舟が変わる。Memories でも同じ絵を使う。勝利後とロード中の絵は別に管理する。

#### ロード画面・桟橋で船を待つ

![木の桟橋に座り、紙の舟と対岸の灯台を眺める旅人。](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)

**現行・LoadingHarbor**　左に座る旅人の視線は紙の舟を越えて右岸の灯台へ向かう。下中央に暗い水面を空け、地名と明滅する3つのひし形は Unity で表示する。

| 添付する原画 | カットを変えても残す要素 |
|---|---|
| [Kael 加入時の左側の旅人](Assets/StreamingAssets/Cinderport/RecruitKael.png) | 大きな頭と短い体、丸顔、跳ね毛、温かな白目、光の入った濃茶の瞳 |
| [蜘蛛戦後の斜め後ろ姿](Assets/StreamingAssets/Cinderport/AftermathSpider.png) | 編み地の紫マフラー、ベージュの半袖、四角い茶の袋、金の留め具、金縁のひし形の紫水晶 |
| [港の夜景](Assets/StreamingAssets/Cinderport/Harbor.png) | 右岸の赤白の灯台、左へ向かう金の光、青紫の夜空、青緑の海 |

文字なしの原画は1672 × 941。4∶3、16∶9、21∶9のいずれでも縦横比を保って全体を表示し、両手、紙の舟、塔の先まで見せる。

#### ロード画面・旅の動き

桟橋の絵と画素密度、顔、服装を合わせる。先に動作、重心、視線を決めてから環境を描く。連続したカットを縮小しても、輪郭だけでそれぞれの動きが分かるようにする。正面は両目を見せ、笑顔や眠りで目を閉じるときは眉と口元で気持ちを伝える。

| 行き先と文字なしの原画 | 構図と動作 | 環境光の資料 |
|---|---|---|
| [Lantern Wood](Assets/StreamingAssets/Cinderport/LoadingWood.png) | 横向きに走り、手のひらで蛍を追う。 | [森の夕暮れ](Assets/StreamingAssets/Cinderport/Woodland.png) |
| [Eastwatch](Assets/StreamingAssets/Cinderport/LoadingCoast.png) | 両腕を広げて岩間の波しぶきを跳び越える。 | [海岸の波](Assets/StreamingAssets/Cinderport/AftermathSaltback.png) |
| [Sunken Grove](Assets/StreamingAssets/Cinderport/LoadingGrove.png) | 水面から見上げる。両手でつるを握ってこちらへ飛び、靴先が水に触れる。 | [水中のアーチ](Assets/StreamingAssets/Cinderport/AftermathTide.png) |
| [Briar Hollow](Assets/StreamingAssets/Cinderport/LoadingBriar.png) | 木の陰から顔を出し、小さな紫スライムと目を合わせる。 | [ブドウ棚の斜光](Assets/StreamingAssets/Cinderport/AftermathBriar.png) |
| [Bell Ruins](Assets/StreamingAssets/Cinderport/LoadingRuins.png) | 石段を踏みしめ、のけぞって鐘の綱を引く。白鳩が舞い上がる。 | [礼拝堂の夕日](Assets/StreamingAssets/Cinderport/AftermathGhost.png) |
| [Ashen Causeway](Assets/StreamingAssets/Cinderport/LoadingForge.png) | 両手で銅の手すりをつかみ、膝を上げてふいごを踏む。 | [窯の火と銅管](Assets/StreamingAssets/Cinderport/AftermathKiln.png) |
| [Starfall Vault](Assets/StreamingAssets/Cinderport/LoadingStars.png) | つま先立ちで真鍮の望遠鏡をのぞき、流星を追う。 | [月光と天球儀](Assets/StreamingAssets/Cinderport/AftermathMoon.png) |
| [The Brass Mug](Assets/StreamingAssets/Cinderport/LoadingInn.png) | フライパンを振り、宙に舞うパンケーキを見上げる。 | [雨夜の食卓](Assets/StreamingAssets/Cinderport/SupperShip.png) |
| [Reedwater Coast](Assets/StreamingAssets/Cinderport/LoadingReeds.png) | 岸に腹ばいになって網を掲げ、銀の魚が飛び出すと目を閉じて笑う。 | [葦辺の朝日](Assets/StreamingAssets/Cinderport/RecruitKael.png) |
| [Trail Camp](Assets/StreamingAssets/Cinderport/LoadingTrail.png) | 背負い袋を枕にハンモックで丸くなる。隣でリスも眠る。 | [焚き火とテント](Assets/StreamingAssets/Cinderport/Campfire.png) |
| [Last Watch Atoll](Assets/StreamingAssets/Cinderport/LoadingAtoll.png) | 船首に片足をかけ、手持ちの望遠鏡をのぞく。[舵を切る姿](Assets/StreamingAssets/Cinderport/StoryCastOff.png)と[桟橋に飛び移る姿](Assets/StreamingAssets/Cinderport/StoryAtoll.png)は輪郭から描き分ける。 | 礁に降りる月光と、浮標ごとに揺れる金の光。 |

同系統の場所は[行き先の対応表](Assets/Cinderport/World/HarborPlaces.cs)に従って絵を共有する。登場バナーのある7戦はバナーを維持。下中央を暗く空け、一番長い地名と明るい小道具の間隔を実機で確認する。

**動きのレイヤー**　[旅の演出](Assets/Cinderport/UI/HarborLoadingMotion.cs)は全画面左上を原点とし、640 × 360の縮小図に位置を記す。絵と字幕は固定し、その間で動かす。灯台は2回光り、炉や焚き火から火の粉が上がり、つるで飛ぶ靴先から水が散る。差し替え後は灯芯、水面、窓枠、人物に合わせ直す。フラッシュ無効時は動きを残し、星形の光と明滅を止める。

#### 水面と溶岩

池は短く緩やかな波紋、川は下流へ動く光、海は横長の反射光。噴水の水柱は落下させ、水盤に細波を立てる。溶岩は金と橙でゆっくりうねらせる。着地予告を読みやすくするため橋面、岸の石、戦闘の床は動かさない。

**Last Watch Atoll・B17**　沖のうねりに沿って横長の光が揺れ、北の岸壁では短い反射光が沖へ戻る。[砕け波](Assets/Cinderport/Combat/WatchSurf.cs)は1ユニット16ピクセルで描く。波頭が根元を追い越して巻き込み、いく筋にも分かれて落ちる。場所ごとに波が砕ける時刻をずらし、しぶきと白い泡が同時に石畳に届くようにする。引き波には、沖に向かってほどける泡の筋を残す。泡は浸水した範囲に収め、次の予告より下に描く。Bellmaw が潜った後は泳いだ跡に気泡を浮かべる。[しぶき](Assets/Cinderport/Combat/WatchWater.cs)は弧を描いて落ち、途切れた波紋を残す。第3段階ではカメラが引くにつれて、反射光の間の青を深くする。[うねり](Assets/Cinderport/Combat/WatchStorm.cs)は近いアーチから順に届き、柱の根元でしぶきが左右に分かれる。

**尾びれの一撃と構図**　最初のしぶきは尾びれが水面を打った位置に残す。[肩](Assets/Cinderport/Combat/WatchMotion.cs)は勢いで前に出て薄い泡の向こうに沈み、少し浮き上がってから落ち着く。反撃を受けても鎖が切れても、この動きを続ける。2本目の鎖が切れるときにゆっくりカメラを引き、Twin tide の最初の予告が出る前に止める。

旧マップの `Water` と `Water Tiles_*` はアトラスの輪郭を自動取得する。新しい背景は [HarborCurrent](Assets/Cinderport/World/HarborCurrent.cs) で流速を選び、[水面マスク](Assets/Resources/HarborCurrent.shader)を確認する。背景差し替え後はカメラを固定し、岸辺、橋面、一時停止の前後で動きと地形の位置を照合する。

#### 9体の守護者・第1章の演出案

| 場所 | 遠目の輪郭 | 環境と予告 |
|---|---|---|
| West Kiln | 分厚い角肩と炉心 | 炉の隙間が明るくなり、床に途切れた亀裂が走る。 |
| Tide Shrine | 三日月の縁と潮紋 | 水が引いてから白い波頭が現れる。 |
| Slime King's Hall | 弾む丸い体と小さな冠 | 体がつぶれ、落下先の丸い影が縮む。 |
| Ghost Court | 中空のマントと裂けた裾 | ろうそくが一斉に傾き、床に中空の印が浮かぶ。 |
| Crystal Keep | 金の曲角2本、氷青の広い肩、結晶のはさみと浮く尾。[Crystal Knight.png](Assets/Sprites/Crystal%20Knight.png) 参照 | 結晶面が順に光り、床に直線が灯る。 |
| Briar Keep | 房状の実と絡むつる | 葉が内側に巻き、危険域の縁がギザギザになる。 |
| Spider Den | 低い胴体と放射状の長い脚 | 糸が張り、網の結び目が順に光る。 |
| Prism Mine | 銅の鐘を背負う結晶のカニ、石のはさみ、紅水晶 | 突進は帯、着地は円で示す。 |
| Moonvault | 銀の月紋の翼と金の三日月冠 | 落下地点を避け、月が落ちるとき緑の輪に入る。 |

[炉](Assets/StreamingAssets/Cinderport/Kiln.png)、[潮](Assets/StreamingAssets/Cinderport/Tide.png)、[守護者の原画](Assets/StreamingAssets/Cinderport/Guardians.png)を確認する。表は演出案。動きと表示範囲を実際の判定に合わせる。

<a id="aftermath-ja"></a>
#### 17の勝利、17枚の戦後イラスト

**基調**　最後の一撃の後に静かな時間を置く。戦いの跡から、手のひらの火種や杯の芽といった小さな出来事へ視線を導く。内陸5戦は順不同なので、その戦いの遺物だけを描く。

**仲間の絵との連続性**　[Kael の渡し場](Assets/StreamingAssets/Cinderport/RecruitKael.png)、[Luna の星図](Assets/StreamingAssets/Cinderport/RecruitLuna.png)、[Aria の薬房](Assets/StreamingAssets/Cinderport/RecruitAria.png)の旅人を踏襲する。横顔も温かな白目、濃茶の瞳、小さな光を明瞭に。紫黒の輪郭とまとまった画素で髪束、編み目、革の縁を表す。火種、月、プリズムの光を人物に映し、遠景に明暗の層を残す。

##### 01・西の窯・手のひらの火

![両拳を下ろした窯の番人の前で、旅人が膝をつき、一粒の火種を受け取る](Documentation/Art/Kiln-Warden-Aftermath.png)

> “I thought it would burn.” ／「熱いかと思った。」

**作例 01**　炉口の高さまで視点を下げる。たった今まで旅人に振り下ろされていた鉄の両拳が地に休み、2本の煙突から細い煙が上る。左に開いた炉口、右に旅人の合わせた手。小さな火種が二つの顔を照らす。番人は敗れたのか、自ら火を託したのか、見る人の想像に委ねる。

**音と場面転換**　最後の金属音が消え、火のはぜる小さな音だけが残る。火種を見せてから、石床の暗い部分に任意の短い字幕を置く。場面復帰後も進行中の目標を維持する。火種は灯台で使う。次の目的地は潮の神殿。

##### 02・潮の神殿・初めて映る月

![冠を戴くクラゲが触手を下ろし、苔むした石にうずくまる旅人が水面に映ったまんまるの月を見つめる](Documentation/Art/Tide-Oracle-Aftermath.png)

> “The moon held still.” ／「月が、じっとしてる。」

**作例 02・Tide Oracle**　水に沈んだ神殿の階段で、水面すれすれにカメラを置く。左の冠クラゲは表情を和らげ、光る触手を下ろす。右の旅人は苔むした石の端で膝を抱え、じっと下を見つめる。アーチの向こうの満月が静かな波紋の真ん中に初めて丸ごと映る。西の窯の暖色と対になる寒色の一枚。

##### 03・スライム王の広間・ちょっと大きい

![石床に落ちた大きな王冠から小さなスライムが顔を出す。旅人は笑って手を伸ばし、そっと止める](Documentation/Art/Slime-King-Aftermath.png)

> “It almost fits.” ／「もう少しでぴったりだね。」

**作例 03・Tide-Crowned Slime King・遺物 Tidegel Crown**　低い位置からの寄り。石畳の水たまりのそばに苔むした大きな王冠が傾き、その縁の下から青い小さなスライムが赤い目をのぞかせる。右では旅人が腰を落とし、笑顔で伸ばした手をそっと宙に留める。古い広間の窓から金色の夕日が斜めに差し、戦いの緊張がほどける。

##### 04・幽霊の中庭・交代の朝

![中庭の大扉が朝日に向かって開く。幽霊は朝焼けの中へ消え、敷居に金の印章が残る](Documentation/Art/Dread-Magistrate-Aftermath.png)

> “Morning watch. At last.” ／「朝の番だ。ようやく。」

**作例 04・Dread Magistrate・遺物 Warden’s Seal**　ろうそくが消えかけた中庭から、開いた木戸の外を見る。遠くの廃墟を薄紅と金の朝焼けが覆う。長年ここを守った幽霊が伸びをして小さく息をつき、光の粒となって朝に漂い出す。石の敷居に残った金の印章が長い影を引く。旅人は左に膝をついて見送る。

##### 05・水晶の砦・赤い点

![旅人がハート形のプリズムを掲げると鼻先に小さな赤い光が映る。右の晶壁には金の双角を持つ宙に浮かぶ騎士が映る](Documentation/Art/Crystal-Warden-Aftermath.png)

> “It followed me home.” ／「家までついてきた。」

**作例 05・Crystal Warden・遺物 Prism Heart**　左の旅人が両手で掲げる多面体の心臓に寄る。屈折した赤い光が鼻先に小さく映り、帰港後に Mara の机を横切る赤い点を予感させる。右の青い晶壁には原作スプライトどおりに、金の曲がった双角、氷色の肩当て、脚の代わりに浮かぶ結晶の尾を持つ騎士を映す。洞窟の天井の裂け目から澄んだ日光が差し込む。

##### 06・茨の砦・最初の雨粒

![つるの間で紫と金の茨の杯が雨粒を受けて芽吹く。傍らでシルクハットをかぶったブドウの巨獣が眠る](Documentation/Art/Briar-Sovereign-Aftermath.png)

> “One drop. Then another.” ／「ひとしずく。また、ひとしずく。」

**作例 06・Briar Sovereign・遺物 Thorn Chalice**　つる棚と古い石のアーチを通って中庭に日が差す。中央の紫と金の杯が葉先から落ちる最初の澄んだ雨粒を受ける。小さく水が跳ね、縁から黄緑の芽が伸びる。左では赤いリボンのシルクハットをかぶった紫のブドウのボスが石柱にもたれて眠り、右の旅人が身を寄せて見守る。

##### 07・蜘蛛の巣穴・朝市への道

![洞口には切れた糸。旅人は右手に小さな星盤を提げ、谷を進む朝市の荷車を見る。緑の蜘蛛は闇に戻る](Documentation/Art/Brood-Weaver-Aftermath.png)

> “Wheels on the road again.” ／「また、車輪の音がする。」

**作例 07・Brood Weaver・遺物 Silk Astrolabe**　暗い洞内から外を望む。洞口の両側に切れた巣が垂れる。左の旅人は右肘を曲げ、手の甲をこちらに向けて胸の前で吊り輪を持つ。小さな金の星盤と紫水晶の飾りが膝の前に下がる。視線の先には谷の日なたの小道と朝市に向かう荷車。右では半透明の緑の蜘蛛がそっと岩壁の陰へ退く。

##### 08・プリズム鉱山・地底の鐘

![坑道の旅人が、銅の心臓を持つカニの置いた金のぜんまいを見つめる](Documentation/Art/Copper-Heart-Aftermath.png)

> “The last tick sounded like a knock.” ／「最後のひと刻みは、ノックみたいだった。」

**The Copper Heart**　水晶ガニの長針と短針が重なり、目が閉じる。旅人は両手を膝に置き、ぜんまいが地に触れる音に耳を傾ける。奥のトロッコのレールが橙の灯りへ曲がっていく。

##### 09・満月の遺跡・一筋の空

![旅人と月を食らう蛾が水を隔てて向き合い、二者の間に月の糸が光る](Documentation/Art/Moon-Eater-Aftermath.png)

> “For one minute, every star went still.” ／「一分間、すべての星が動きを止めた。」

**Moon-Eater**　右の両翼の月模様から銀糸が旅人へ漂う。石に星が映り、左の天球儀が遠くの満月と呼応する。金の縁光の中でも旅人の紫のマフラーと鞄の飾りを見せる。

##### 10・沈没船の墓場・全員乗船

![Kael と旅人が渡し船の縁に腰掛ける。古い銅の潜水兜に水平線から帰ってくる帆船が映る](Documentation/Art/Drowned-Captain-Aftermath.png)

> Kael counts the passengers twice. This time the captain makes it home. ／ Kael は乗客を二度数える。今度こそ船長も家に帰れる。

##### 11・星降るドーム・再び開く空

![草地に寝そべる Luna と旅人が、壊れたドームを泳ぎ過ぎる星明かりの大きなエイを見上げる](Documentation/Art/Star-Eater-Aftermath.png)

> Luna closes her atlas. The last star finds its own way back. ／ Luna が星図帳を閉じる。最後の星は自分で帰り道を見つけた。

##### 12・茨の心臓・最初の花

![Aria と旅人が白鹿をなでる。外した茨の首輪から白い花が咲く](Documentation/Art/Thorn-Matron-Aftermath.png)

> Aria leaves the collar in the moss. The grove can breathe again. ／ Aria は首輪を苔の中に置いた。森はまた息を吹き返す。

##### 13・琥珀の浅瀬・真北

![日の差す入り江と、琥珀を背負った大亀](Documentation/Art/Saltback-Aftermath.png)

> All three needles turn together. The old shell slips beneath the foam. ／ 3本の針が一斉に回り、年経た甲羅が泡の下に滑り込む。

##### 14・沈んだ船倉・最後の手紙

![難破船の上を手紙を運ぶカモメが飛ぶ](Documentation/Art/The-Letter-Gull-Aftermath.png)

> One dry letter. The gull knows the way. ／ ぬれていない手紙が一通。カモメは道を知っている。

##### 15・星明かりの防波堤・もう一つの空

![灯台の下を泳ぐ星のエイ](Documentation/Art/Astral-Ray-Aftermath.png)

> The lamps go out one by one. The stars keep swimming. ／ 灯りが一つずつ消えていく。星は泳ぎ続ける。

##### 16・最後の渡し船・今度はあなたの番

![月夜の渡し場で左の旅人が剣を掲げて挑む。右の騎士は茶色のフードの下から見返す。渡し船の前にろうそくを載せた紙舟が漂う](Documentation/Art/Oathbound-Knight-Aftermath.png)

> His sister's note is folded into the boat. "I'm home, big brother. Your turn." ／ 紙舟は妹の手紙を折ったものだった。「ただいま、お兄ちゃん。今度はお兄ちゃんの番だよ。」

**騎士の造形**　[敵一覧](Documentation/Art/Enemy-Reference.png)の L05 と B16 は同じ騎士。対峙する姿は[待機図](Assets/Sprites/HoodedKnight/hooded%20knight%20idle.png)の左端の1コマ（100 × 100）を左右反転し、薙ぎ払いは[攻撃図](Assets/Sprites/HoodedKnight/hooded%20knight%20attack.png)の7コマ目を参照。焦げ茶のフードが頭頂と両頬を包み、布の上に小さな金冠が乗る。開口部から見えるのは灰鉄色の四角い面頬だけ。3本の縦穴は中央が少し長い。丸い肩当てが一つ見え、胸に暗い留め具が3つ。腰から灰色のブーツまで黒いズボンが見え、脇に細い鎖が短くたわむ。破れたマントは背から後ろ足へ垂れ、腰の前は空ける。頭全体を覆う桶形の兜や金縁の長衣は避ける。

**構図**　右の騎士は前膝を軽く曲げ、後ろ足を踏ん張る。腰の前に両手を寄せ、銀剣を左上に構え、切っ先を冠より少し高くする。左の旅人は背中越しに横顔を見せ、足をしっかり開き、剣を上げて挑む。顔、頭身、紫のマフラーと鞄は[Kael の渡し場](Assets/StreamingAssets/Cinderport/RecruitKael.png)、握る位置と剣の長さは[片手剣の反撃表](Assets/StreamingAssets/Cinderport/TravelerCounter.png)、光と水の色は[桟橋で船を待つ](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)を参照。1672 × 941 の下部に字幕用の波紋を残す。

[戦場](Assets/Cinderport/Art/Exploration/LastFerry.png)は浅瀬の石畳を古い杭、もやい綱、枝垂れ柳で囲む。体力が半分になると4つの灯りが順に消え、水鏡が0.34秒先に剣を振る。突進は青い直線、薙ぎ払いと斬り上げは橙の円、跳び斬りは紫の二重円。水鏡が示すのは方向と時機だけ。金の輪がジャストガードの合図。通常攻撃を弾くと青い光が一度走る。ダメージ表示は反撃成功時のみ。

**動作**　[騎士の動作表](Assets/Cinderport/Combat/KnightMotion.cs)は攻撃図の7コマ目から正面の鎧、9コマ目から背中、マント、銀剣を取る。16 PPU、180 × 100 の切り出し、読み取り可の設定を維持。突進前は膝を曲げて腰に剣を引き、薙ぎ払い前は切っ先を肩の後ろへ、斬り上げ前は水面へ。フェイントは B16 の振り下ろしを肩の前で引き戻す。金の合図とガード音は本当の振り下ろしだけ。跳び斬りでは両足を浮かせ、影は石畳に残す。近距離では旅人を飛び越し空中で向きを変える。横移動、後退、空振り後の追撃移動は次の予告までに終える。

**月光の二連斬り**　HP 500 / 1,000 で騎士の目が赤くなり、膝をついて胸飾りを握る。銀青の光が手のひらから面頬へ上り、目元で短く赤く光る。立って後ろへ下がり、水面へ切っ先を下ろす。渡し場に細い月光が降り、鍔から剣先へ銀白の光が伸びる。一太刀目は下から斬り上げ、三日月の上端を先に、弧に沿って光点を上らせる。頭上で剣を止め、両手を引いて振り下ろす。二太刀目は下端を先に光点が上から下へ走る。どちらも剣が水平になる瞬間に波を放つ。間は剣を掲げた姿勢を保つ。

**光と間合い**　白い弧を先頭に、氷色の尾と水鏡を後方へ。細かく途切れた2本の波紋で1発ごとの通り道を示す。金色はガードの合図に限る。光を集める時間は上り0.90秒、下り0.72秒。残り200 HP からは各0.79秒、0.70秒。

**大きさ**　待機、攻撃、空中、膝をつく動作をすべて16 PPU、場面内の本体倍率0.54で統一。[12本の動作見本](Documentation/Art/Oathbound-Knight.html)をローカルのブラウザーで開き、左右キーでコマを送る。倍率は共通。兜と肩当てで大きさを確認し、剣が遠くまで伸びたり高く跳んだりしたら画角の位置だけを調整する。

**実戦**　前半は面頬の隙間が青く光る。半分からは両目が赤く輝き続け、背を向けたらフードで隠す。剣波と水鏡は銀青、ガード予告は金。前半の体勢崩しで亀裂が光り、片膝をついて金の胸飾りを見せる。誓いの場面で6目盛りの体勢ゲージを隠す。立ち上がった後は反撃で火花と数値を見せつつ連撃を続ける。手元を隠さないよう、攻撃と反撃の予告は HP バーの下で交互に出す。

**終盤の演出**　[決闘の進行](Assets/Cinderport/Combat/KnightDuel.cs)と[効果](Assets/Cinderport/Combat/KnightDuelArt.cs)を参照。側面を取る時は実際に弧を描いてから攻撃を予告する。水の亀裂は発生した場所に固定し、金のガード合図と区別する。Eclipse では渡し場を暗くし、剣に1.46秒間光を集める。三太刀の後に幅広い三日月を1発。残り100 HP で面頬が割れ、赤い目に残光を付け、太鼓を加える。反撃が当たると十字の火花と金属音を出し、双方を0.075秒止める。騎士の大きさは固定。旅人が Oathblade で3回連続反撃すると、通常の波を大きな月光波に置き換え、`FULL MOON!` を表示する。

**最後の渡し船・退場**　[退場動作](Assets/Cinderport/Combat/KnightFarewell.cs)は B16 の面頬、マント、銀剣を使う。最後の一撃から約3秒。騎士がよろけて後退し、浅瀬に剣先を沈め、後ろの膝をつく。赤い目が消え、胸飾りに視線を落として剣を放す。ブーツ、マント、面頬の順に銀青の光にほどけ、水鏡も共に消える。剣とその映り込みは独立させ、最後の角度と画素位置に残す。胸飾りの金の光が最後に消え、4つの渡し灯がともり、波紋から初勝利の絵へ移る。戦いの後、旅人は浅瀬から剣を抜ける。

##### 17 · Last Watch Atoll · 鎖を離れた歌声

![Bellmaw · 鎖を離れた歌声](Documentation/Art/Bellmaw-Aftermath.png)

**Soundings in the Deep**　藍色の頭、青緑の模様、珊瑚は B17 に合わせる。鐘と鎖はもう外れている。旅人は石造りの岸壁に腹ばいになり、クジラの鼻に触れる。二人の閉じた目と指先が触れる場所を字幕より上に置く。水道橋の形は航海中の景色に合わせる。

**再生**　文字なしの17枚を [Documentation/Art](Documentation/Art/) と [StreamingAssets](Assets/StreamingAssets/Cinderport/) に対で置く。図鑑は1ページ目に9枠、2ページ目に8枠。最初の9枠は既存の撃破記録、10～12枠は仲間の試練、13～15枠は海の探索、16枠は失約の騎士のまま。17枠の名は北の岸壁で Bellmaw に会うまで伏せる。初勝利は記録を保存してから再生する。ポーズ中の Stories → Bosses または日誌の Victory gallery から再生できる。再生時に報酬は付かない。

<a id="play-ja"></a>
### 04　プレイ中の視認性

**頭上の字幕**　仲間の声を英語の文字で頭上に出す。音声は付けず、プレイも入力も止めない。港の墨色の半透明の地に便箋の白で書き、短い吹き出しの先を話者に向ける。移動に追従し、画面端では先を残して枠をずらす。画面外の雑談は省略。

| 時間案 | 話者 | 幽霊の中庭に入る時 |
|---|---|---|
| 0.0～2.0秒 | Kael | “Did that statue move?” ／「今、あの像動いた？」 |
| 2.2～4.2秒 | Luna | “Only when you blink.” ／「あなたがまばたきする時だけね。」 |
| 4.4～6.6秒 | Aria | “Luna, please.” ／「もう、Luna ったら。」 |

- 雑談は一度に1人、2行まで。戦闘が始まれば残りは取り消す。回復の表示を優先し、通常攻撃には毎回文字を出さない。
- 4人が戸口に集まった時は顔、操作案内、危険範囲を空ける。収まらなければ雑談を隠す。装備欄は下に1列、仲間の情報は脇にまとめる。
- 加入時は文字と図を併用。R は緑のひし形1つ、SR は紫2つ、SSR は金3つ。演出を飛ばしてもパーティー画面で立ち絵全体を確認できるようにする。
- 味方の回復は上る光、盾は閉じる弧、敵の範囲は内へ狭まる境界線。白黒でも区別を付ける。

<a id="make-ja"></a>
### 05　素材の制作と検収

| 種類 | 基準または候補 | 納品時の確認 |
|---|---|---|
| 章の挿絵 | 結末の差分を含む本編35枚、返事5枚、寄り道27枚。いずれも 1672 × 941、約16∶9 の PNG | 文字なし。4∶3、16∶9、21∶9で人物、手、大切な品が見えるか確認 |
| 旅人の待機 | 現行202 × 282、224 PPU、Point、Mip Maps オフ | [インポート設定](Assets/Cinderport/Art/Traveler_Rest.png.meta)の Pivot は約 (0.5495, 0.3708)。この絵専用の参考値 |
| 仲間のスプライト | 透過 PNG 案。正面、横、背面の待機を先に作る | 場面内で身長と足裏を揃える。足滑り、白縁、顔の隠れ、手の左右をコマごとに確認 |
| 上半身とアイコン | 原画1024²、アイコン256²の案 | 同じ下絵から切り出し、48 × 48 で視線と特徴を確認 |
| 加入の立ち絵 | 1536 × 2048 の透過人物案、背景は別 | 毛先、手足、小道具をすべて残す。名前とレア度は Unity で組む |

**保存場所**　既存の挿絵と原画集は [StreamingAssets](Assets/StreamingAssets/Cinderport/)、場面用スプライトは [Art](Assets/Cinderport/Art/)。構想段階の絵はリポジトリ外で管理し、決定後に実行時に必要なものだけを取り込む。差し替える時は Unity のメタデータと GUID を維持し、分割と読み込みパスを確認する。

**初回の確認順**

1. 4人の身長表を正面、横、背面で作り、輪郭、衣装の持ち主、配色を確定。
2. 各自の小さな顔と待機スプライトを用意し、Lantern Wood の木陰、南桟橋の灯り、嵐の夜で確認。
3. 承認後に差分、移動、戦闘を作る。4人が橋を渡る、戸口に入る、回復する、雑談する様子をプレイ中に録画。
4. 加入絵と集合絵は最後に描く。小さくして見分けられなければ量産を止め、輪郭から直す。

<a id="brief-ja"></a>
### 06　共同制作の依頼書

**敵の制作手順**　敵やボスの設計、描き直し、追加の前に[敵一覧 PNG](Documentation/Art/Enemy-Reference.png)を開く。最も近いカード番号を選び、顔、頭身、輪郭、配色、画素の粗さを照合する。依頼には一覧と選んだ原画を添え、衣装、材質、環境光をどの絵に合わせるか明記。追加・変更時は既存番号を残して [EnemyReference.cs](Assets/Cinderport/World/EnemyReference.cs) を更新し、Unity の `Cinderport → Export Enemy Reference` で同じ PNG を上書きする。確認後、変更と一緒にコミットする。

**動きの資料**　F01〜04 と S01〜03 は[8枚のポーズ](Assets/Cinderport/Combat/FieldMotion.cs)ごとに胴の基準点をそろえ、翼や爪を伸ばす。挑戦前後で待機姿勢の大きさと輪郭を保つ。B08 は CopperHeart、CopperRising、[AwakenCopper](Assets/StreamingAssets/Cinderport/AwakenCopper.png) を参照し、時計の針から振り上げたはさみへ視線を導く。B09 は MoonEater、MoonUnfolding、[AwakenMoon](Assets/StreamingAssets/Cinderport/AwakenMoon.png) を参照し、蝕を背に翼を開く。B17 は [Bellmaw](Assets/StreamingAssets/Cinderport/Bellmaw.png)、[浮上](Assets/StreamingAssets/Cinderport/BellmawRise.png)、[鳴き声](Assets/StreamingAssets/Cinderport/BellmawCall.png)で青緑の目、真鍮の鐘、赤い珊瑚をそろえる。クジラは北の岸壁の沖で初めて姿を見せる。波の下の影を追い、浮上を白いしぶきで縁取り、歌に合わせて鐘を光らせる。3つの姿は同じ縮尺に保ち、寄るときはカメラを動かす。安全な通り道と薄緑の円には泡を重ねない。Tail sweep は尾を上げてから打ち下ろし、鐘と鎖の角度を胴体に合わせる。Twin tide は左右の波を向かい合わせ、わずかに間をずらして巻き上げる。鐘が鳴るたびに両方の白い波頭が同時に金色に変わる。遠距離反撃が決まると、金の光が手元から鐘まで走る。この反撃で Twin tide の2音目を止めたら、鐘から次の波頭へ金色の波紋を走らせ、泡を左右に散らす。

**B17・別れ**　[鎖](Assets/Cinderport/Combat/BellmawChain.cs)は切れる直前に張り詰め、細かく震える。最初の段階移行で4つ、次に3つ、解放時に残り3つの輪が外れる。先端の輪が最も遠くまで飛び、一つずつ小さなしぶきを上げて沈む。外れた鐘、開いた目、頭を下げる姿は [BellmawFreedom](Assets/StreamingAssets/Cinderport/BellmawFreedom.png) に合わせる。旅人を画面に残し、Bellmaw が旅人を振り返って目を閉じ、海に潜る姿を追う。別れの2.1秒のうち最後の0.28秒で、水しぶきから[鎖を離れた歌声](Documentation/Art/Bellmaw-Aftermath.png)へ滑らかに切り替える。

引き継ぐたびに参照画像を添え、顔、衣装、光の担当を明記する。各回で変えるのは1項目に絞る。確定したことをこのページに書き戻し、次の人にも候補と決定稿を区別できるようにする。

> **例・Kael の初回コンセプト**
> オリジナルの見下ろし型ドット絵 RPG『Cinderport』の設定画を描く。添付の Traveler_Rest は頭身と輪郭の太さ、Dispatch は画素の質感だけを参照。Kael は世話好きで少し臆病な幼なじみ。銅茶の短髪、太い眉、苔色の短い上着、赤栗色の革の丸盾。正面、左側面、背面を足裏の高さを揃えて並べ、横からは盾と顎の間を空ける。明るい無彩色の灰色の背景、均一な照明、くっきりした色面。髪と靴底を切らない。紫のマフラー、主人公の鞄、文字、透かし、光の効果、UI は省く。今回は輪郭と配色だけを確認。

| 画像ごとの引き継ぎ | 記載事項 |
|---|---|
| 識別 | 人物、章、場面、素材名、版、候補か確定か |
| 資料 | 添付のパス、必ず残す細部、変更可の部分 |
| 構図 | カメラ、姿勢、視線、光源、余白、切り出し |
| 納品 | 寸法、透過、インポート設定、実機の画面 |
| 確認 | 人物の一貫性、マップでの見やすさ、物語のネタバレ、修正点 |

<a id="zh"></a>
## 简体中文 · 美术设定集 01　第一章 · 灯火与归航

[English](#en) · [日本語](#ja) · [简体中文](#zh)

![港城夜景，右下角的旅人与远处灯塔相望](Assets/StreamingAssets/Cinderport/Harbor.png)

**先让人看见一盏灯，再让人想知道谁在等它亮起来。**

第一章的视觉线索是两次闪光。Pip 和母亲隔海互道晚安。风暴中，第二次闪光迟迟不来。画这段故事时，把同一片海留在画面里，让玩家自己发现少了什么。

**阅读约定**　「现有」指仓库中可打开的原图或导入设置。「方向」供下一批制作使用。「候选」表示尚未定稿的外形、颜色或规格。第一章图鉴包含七位主线 Boss、三位隐藏 Boss、三位伙伴试炼 Boss 和三位海上 Boss。后续地区、角色数量与结局留待剧本确定。

**画怪前先看 [敌人总览 PNG](Documentation/Art/Enemy-Reference.png)**　旧版敌人、归档角色、野外怪、海上怪、夜行怪、精英、故事守卫与全部 Boss 放在这一张图里。按卡片编号找造型，地点后的编号表示复用的基础精灵。图中统一了展示尺寸，游戏里的大小、光效和动作以场景为准。

[视觉语言](#look) · [四人设定](#cast) · [场景与分镜](#story) · [Boss 战后插画](#aftermath) · [战斗与字幕](#play) · [资产制作](#make) · [出图模板](#brief)

<a id="look"></a>
### 01　视觉语言

| 现有 · 林间来信 | 现有 · 旅人动作表 |
|---|---|
| ![来信](Assets/StreamingAssets/Cinderport/Dispatch.png) | ![动作表](Assets/StreamingAssets/Cinderport/Traveler.png) |
| 读图顺序为红蜡封、交接的手、两张脸。 | 缩小后靠发梢、围巾、背包辨认旅人。 |

**方向**　沿用细密像素插画。近景叶片用整块深色压住边角，中景人物用清晰的轮廓，远景用冷色空气透视。布料用两三块明暗交代褶皱，最亮的像素留给眼神、金属扣和灯芯。人物脸上保持干净，避免碎点看起来像额外的眼睛。

| 画面层级 | 应该一眼看见 | 可以省去 |
|---|---|---|
| 俯视地图 | 谁在动、路通向哪里、哪里有危险 | 衣纹、刺绣、细小首饰 |
| 头像与对话立绘 | 视线、表情、一个身份标志 | 复杂背景、全套装备 |
| 招募画 | 独特剪影、职业动作、入队地点 | 烧进原图的星级、文字和边框 |
| 章节 CG | 一次动作、一处光源、一个故事问题 | 战斗 HUD、多格漫画、解释性文字 |

#### 地图地标与铺装

在 Unity 层级中展开场景或各层试炼里的 `Local landmarks`。活动地图把这一层放在 `Scenery` 下，确保装饰跟随活动场地一起移动。图片避开按钮，关闭 Raycast Target。

沿车辙能从森林走到市集。旧渡口的蛛丝预示前方的蜘蛛巢。常春藤迷宫认白花，荆棘迷宫认落瓣。港城的十一个街区用地面纹章区分。试炼入口和楼梯旁的小铜条数量代表当前层数。

港城的 `Local landmarks` 直接放在 `Harbor World` 下。寻路和码头设施的碰撞共用同一套多边形轮廓。船只停泊时要避开桥面。三间秘室里的太阳印和潮汐印在激活前后都要清晰可辨。

树荫下的路要和 `Top` 瓦片地图对齐，将视差偏移设为 0。旅人走到树下时，树冠要变淡，走出后恢复场景设定的不透明度。`Canopy shade` 不加碰撞体。

[铺装贴图](Assets/Cinderport/Art/Stonework)使用点采样，绘制在人物下方。地面纹章保持静止，降低亮度，让动态攻击预警更醒目。按实际游玩尺寸检查入口、最近的交互物和回程路线。

#### 工作色板 · 候选

下列色值用于起稿，彼此的明暗关系优先。夜景用深蓝偏紫的阴影，给亮部留足空间。

| 名称 | 色值 | 用法 |
|---|---|---|
| 深港墨 | `#0C122A` | 字幕底、最深的树影 |
| 海夜蓝 | `#253567` | 远岸、屋顶暗面 |
| 潮水青 | `#459DA3` | 浅水、风暴后的天际线 |
| 航灯金 | `#F6BD64` | 灯火、当前选项、归航信号 |
| 信纸白 | `#FFF0CF` | 正文、纸船、面部反光 |
| 围巾紫 | `#88458C` | 主角身份标志 |
| 蜡封红 | `#BE4941` | 信封、剧情线索，小面积点色 |

<a id="cast"></a>
### 02　第一章的四人队伍

#### 旅人 / Traveler　·　现有外形基准

![旅人待机](Assets/Cinderport/Art/Traveler_Rest.png)

- 黑发蓬松，头顶一绺翘发，暗部带紫。紫围巾、棕色背包、金色挂坠贯穿不同镜头。背面靠背包和围巾识别，正面保留挂坠。
- 对照上面的收信画。绿帽与羽毛属于送信人。镜头换向时核对物件归属，别把送信人的帽子画到主角头上。
- 姿势从略微前倾、手扶背带开始。面对风暴时收紧肩膀，归航时放松双手。用动作表现成长。
- [破防动作表](Assets/StreamingAssets/Cinderport/TravelerBreak.png)按四列三行排列，12 张姿势在 1.45 秒内分 19 步播放。盾面开裂后碎成六片，旅人跪地喘气，肩背轻颤，撑起身时踉跄一步。动作期间保持受击时的朝向，脚底与阴影贴地。
- [单手剑反击](Assets/StreamingAssets/Cinderport/TravelerCounter.png)从上到下为侧面、正面和背面，向左时镜像侧面。完美格挡后保持防御，旅人举剑蓄势。按下攻击时立即踏步挥剑，接着压低剑锋，再收剑回防。反击共 0.3 秒，金色弧光沿斩击方向飞出。切图时按剑尖位置留边，部分剑锋越过了等宽分格线。
- 其余十一种武器共用[持握动作表](Assets/StreamingAssets/Cinderport/TravelerCounterGrip.png)。[CounterPoseArt](Assets/Cinderport/World/CounterPoseArt.cs) 按每帧的手部坐标叠加武器。检查左右镜像、上下朝向和收招时的握点，尤其要留出眼睛与武器之间的空隙。弓的后撤只移动画面中的姿势，脚下的碰撞体留在原位。
- 大剑挥出宽阔的银色弧光，双刀留下交叉斩痕，长矛沿直线突刺，炉锤落地震出橙色冲击环。弓、金币枪与散弹枪分别以箭羽、金光和五道扇形火花区分。法杖的紫光向四周扩散，冰霜魔典向前放出三枚冰晶，潮汐回旋镖旋转飞回手里。上述反击每个目标只判定一次。誓约之剑的近斩与剑波独立结算。

#### 三位好友　·　候选设计，尚无定稿立绘

| | Kael · 凯尔 | Luna · 露娜 | Aria · 艾莉雅 |
|---|---|---|---|
| 初始招募标识 | R · 近战保护 | SR · 远程魔法 | SSR · 治疗支援 |
| 第一眼剪影 | 宽肩、短外套、圆盾 | 高束马尾、斜挎书袋、长杖 | 钟形短斗篷、两束低辫、手铃 |
| 配色 | 栗红 `#A34D35`、苔绿 `#607747` | 靛蓝 `#414579`、冰青 `#8DDCE5` | 象牙白 `#F4E8CC`、鼠尾草绿 `#71A995` |
| 五官与头发 | 铜棕短发、粗眉、笑时露齿 | 深蓝长发、细眉、单侧挑眉 | 蜂蜜色头发、圆眼、笑时眯眼 |
| 小动作 | 等人时踮脚往前看 | 思考时用指尖压住书页 | 紧张时把铃舌握住 |
| 招募画 | 森林渡口，回头伸手拉旅人上船 | 港口阁楼，星图倒映在瞳孔里 | 雨后诊所，俯身为伤员系好绷带 |
| 缩小后必留 | 圆盾外缘 | 马尾与杖尖间的空隙 | 斗篷下摆和小铃 |

**协战动作・已接入**　[伙伴招式图](Assets/Resources/Companions/CompanionTechnique.png)每行四帧。上排 Aria 抱铃、举铃、蓄势、低扫。中排 Kael 蹲身、挑盾、跃起、砸地。下排 Luna 收杖、跃射、举杖、点地。对照[脸型和头身比](Assets/Resources/Companions/CompanionMotion.png)及[服装、武器和光线](Assets/Resources/Companions/AttackPoses.png)。使用 Point 过滤和 236 PPU。每帧按脚底单独设轴心，向左时镜像。跳起时阴影和碰撞体仍留在地面。

**同框规则**　四人先画成同一地面线上的黑色剪影，去掉名字和特效也要能认出。以旅人头部为比例尺。三位好友都保留同等细节，R、SR、SSR 由界面标示。升阶后沿用脸型和主色，优先改变扣饰、衣边或随身物件。

**表情差分**　同一底稿分别画平静、喜悦、担心、生气、吃惊、失落。锁住头部角度、发际线、肩线和光源，只改眉眼、嘴型与轻微脸颊阴影。先验收平静与担心两张，确认小头像看得出区别。

<a id="story"></a>
### 03　地点与分镜

**The Beginning**　[练习栈桥](Assets/Scenes/The%20Beginning.unity)沿用[码头地面](Assets/Cinderport/Art/Exploration/Ground-f44027164537.png)。[Linn](Assets/Cinderport/Art/Resident_0.png) 站在[木桩](Assets/Cinderport/Art/Trail_11.png)左侧，南门两边各放一只[铃](Assets/Cinderport/Art/FerryBell.png)。第一颗火星点亮灯芯，青色圆环重合时变金，每打中一次反击就亮一只铃，两只都亮才开路。Ember 保持小巧，别盖住靶心。和 Pip 摇铃前，复用收到邀请的插画作为回忆。

| 01 · 踏过湿石 | 03 · 收到邀请 |
|---|---|
| ![踏过湿石](Assets/StreamingAssets/Cinderport/StoryTrail.png) | ![Linn 递来小铃](Assets/StreamingAssets/Cinderport/Dispatch.png) |
| 旅人抬起一只脚，双臂张开保持平衡。让小鸭从脚下游过。 | 信封与小铃放在 Linn 和旅人手间。结尾兑现约定时，手与铃的比例要和这里一致。 |
| **06 · 一次闪光** | **13 · 归航** |
| ![风暴](Assets/StreamingAssets/Cinderport/StoryStorm.png) | ![重逢](Assets/StreamingAssets/Cinderport/StoryHome.png) |
| 熄掉塔灯。船上唯一一次闪光照出浪尖，黄兜帽始终可见。 | 妈妈跪下抱住 Pip，贝壳发夹让她和 Mara 容易分辨。留下湿邮袋，引出下一镜。 |
| **08 · 借来的手套** | **09 · Fen 的备用透镜** |
| ![借来的手套](Assets/StreamingAssets/Cinderport/StoryCoal.png) | ![Fen 的备用透镜](Assets/StreamingAssets/Cinderport/StoryLens.png) |
| **10 · 洗净的玻璃** | **11 · 最后一拧** |
| ![洗净的玻璃](Assets/StreamingAssets/Cinderport/StoryRinse.png) | ![最后一拧](Assets/StreamingAssets/Cinderport/StoryFocus.png) |

**第一章主线**　[按剧情顺序列出的 67 幅原图](Documentation/Chapter-One-Storyboard.md)中，主线含分支共 35 幅（一轮 31 幅），另有 5 幅回信和 27 幅支线插画。08 至 11 的玻璃依次呈现裂纹、盐雾和清透的状态，黄铜框和三个固定孔的造型保持一致。旧镜留在 Pip 身边，Fen 把备用镜交给旅人。Orin 回信里的五颗石子都要露在字幕上方。

收齐五封回信会改变早班邮车的画面，心愿决定结尾的纸船。Memories 回看沿用同一套分镜。胜利图鉴和加载插画各自独立。

#### 切图插画 · 码头候船

![旅人坐在木码头，望着纸船和对岸的灯塔](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)

**现有 · LoadingHarbor**　旅人坐在画面左侧，视线越过纸船，落在右岸的灯塔。下方中央留出暗色水面，地名和三颗闪动的菱形由 Unity 绘制。

| 实际参考图 | 换镜头时保留 |
|---|---|
| [凯尔招募图左侧的旅人](Assets/StreamingAssets/Cinderport/RecruitKael.png) | 大头短身、圆脸、翘发、暖白眼白和带高光的深棕瞳孔 |
| [蜘蛛战后的背侧面](Assets/StreamingAssets/Cinderport/AftermathSpider.png) | 编织紫围巾、米色短袖、棕色方背包、金扣和金边菱形紫晶 |
| [港城夜景](Assets/StreamingAssets/Cinderport/Harbor.png) | 右岸红白灯塔、向左的金色光束、蓝紫夜空与青色海面 |

无字原图 1672 × 941。4∶3、16∶9 和 21∶9 均等比显示整幅画，保留人物双手、纸船和塔顶。

#### 切图插画 · 旅途中的动作

沿用「码头候船」的像素密度、旅人脸型和服装。新镜头先定动作、重心和视线，再画环境。沿途连续几张缩成小图后，靠轮廓也能分清旅人在做什么。脸朝镜头时保留两只眼睛，闭眼嬉笑或睡着时用眉毛和嘴角传情。

| 目的地举例与无字原图 | 镜头与动作 | 环境与光线参考 |
|---|---|---|
| [Lantern Wood](Assets/StreamingAssets/Cinderport/LoadingWood.png) | 侧面奔跑，掌心追着萤火虫 | [林间暮色](Assets/StreamingAssets/Cinderport/Woodland.png) |
| [Eastwatch](Assets/StreamingAssets/Cinderport/LoadingCoast.png) | 张开双臂，腾空跨过礁石间的浪花 | [海岸浪花](Assets/StreamingAssets/Cinderport/AftermathSaltback.png) |
| [Sunken Grove](Assets/StreamingAssets/Cinderport/LoadingGrove.png) | 从水面仰看，双手抓藤迎面荡来，靴尖掠水 | [水下拱门](Assets/StreamingAssets/Cinderport/AftermathTide.png) |
| [Briar Hollow](Assets/StreamingAssets/Cinderport/LoadingBriar.png) | 藏在树后探头，和紫色小史莱姆对视 | [葡萄藤间的斜光](Assets/StreamingAssets/Cinderport/AftermathBriar.png) |
| [Bell Ruins](Assets/StreamingAssets/Cinderport/LoadingRuins.png) | 脚踩石阶，后仰拉钟绳，白鸽惊飞 | [礼拜堂夕照](Assets/StreamingAssets/Cinderport/AftermathGhost.png) |
| [Ashen Causeway](Assets/StreamingAssets/Cinderport/LoadingForge.png) | 双手抓稳铜栏，抬膝踩风箱 | [窑火与铜管](Assets/StreamingAssets/Cinderport/AftermathKiln.png) |
| [Starfall Vault](Assets/StreamingAssets/Cinderport/LoadingStars.png) | 踮脚凑近黄铜望远镜，追踪流星 | [月光与星仪](Assets/StreamingAssets/Cinderport/AftermathMoon.png) |
| [The Brass Mug](Assets/StreamingAssets/Cinderport/LoadingInn.png) | 抖锅翻饼，抬头看着饼飞起来 | [雨夜餐桌](Assets/StreamingAssets/Cinderport/SupperShip.png) |
| [Reedwater Coast](Assets/StreamingAssets/Cinderport/LoadingReeds.png) | 趴在岸边举网，银鱼跃出网口，旅人闭眼大笑 | [芦岸晨光](Assets/StreamingAssets/Cinderport/RecruitKael.png) |
| [Trail Camp](Assets/StreamingAssets/Cinderport/LoadingTrail.png) | 枕着背包蜷在吊床里，松鼠睡在身旁 | [篝火与帐篷](Assets/StreamingAssets/Cinderport/Campfire.png) |
| [Last Watch Atoll](Assets/StreamingAssets/Cinderport/LoadingAtoll.png) | 一脚踩稳船头，举起单筒望远镜。与[转动船舵](Assets/StreamingAssets/Cinderport/StoryCastOff.png)、[跃上栈桥](Assets/StreamingAssets/Cinderport/StoryAtoll.png)的动作轮廓区分开。 | 礁石上的月光和每座浮标落在水面的金色倒影。 |

同类地点共用插画，按[目的地对照表](Assets/Cinderport/World/HarborPlaces.cs)选择。七处已有进场横幅的战场沿用横幅。底部中央留出暗面，实机核对最长地名和亮色道具之间的距离。

**动态层**　[旅途动效](Assets/Cinderport/UI/HarborLoadingMotion.cs)以整幅画左上角为原点，按 640 × 360 的缩略图标记位置。画面和字幕保持静止，动效放在两者之间。港口灯塔连闪两次，炉火和篝火上方飘余烬，荡藤处的水花从靴尖向外溅开。替换插画后要对照灯芯、水面、窗框和人物位置重新校准。关闭闪光时保留移动，停用星芒和灯光明暗变化。

#### 水面和熔岩

池塘用缓慢的短波纹，河道让亮纹沿下游移动，海面保留横向的长反光。喷泉的水柱向下落，水池只泛细波。熔岩用金橙色缓慢翻涌。桥面、岸石和战斗地板保持静止，避免干扰落点预警。

**守望环礁 · B17**　远海的长反光随涌浪起伏，北岸石堤前有短短的回波。[卷浪](Assets/Cinderport/Combat/WatchSurf.cs)按每单位 16 像素绘制。浪头越过浪脚，向内翻卷，分成几股落下。各处浪头先后破碎，同一段石堤上的飞沫和白浪同时出现。退水时，几缕泡沫顺着水道向海里卷回。泡沫只留在被淹过的范围内，绘制在下一次预警下方。Bellmaw 潜水时，气泡从她游过的地方浮出。[水花](Assets/Cinderport/Combat/WatchWater.cs)沿弧线落下，留下断续的涟漪。第三阶段镜头拉远时，逐渐加深反光之间的海水颜色。[涌浪](Assets/Cinderport/Combat/WatchStorm.cs)先拍到最近的拱门，再沿遗迹向远处传开，在每根石柱脚下向两侧溅起水花。

**甩尾与取景**　第一股水花留在尾鳍拍水的位置。[肩背](Assets/Cinderport/Combat/WatchMotion.cs)顺势前移，下沉到一层薄薄的白沫后方，再微微浮起、回稳。受到反击或锁链断开时，身体仍要完成这段回落。第二条锁链断开时缓慢拉远镜头，在双拍夹潮的第一次预警前停稳。

旧图的 `Water` 和 `Water Tiles_*` 水砖自动取用原图集轮廓。新底图按 [HarborCurrent](Assets/Cinderport/World/HarborCurrent.cs) 选择流速和[水面遮罩](Assets/Resources/HarborCurrent.shader)。换底图后固定镜头检查岸边、桥面和暂停前后，确认动态层与地形对齐。

#### 九位守护者 · 第一章视觉提案

| 地点 | 远看轮廓 | 场景反应与视觉提示 |
|---|---|---|
| West Kiln | 厚重方肩、炉心 | 炉缝由暗到亮，地面出现断续裂线 |
| Tide Shrine | 弯月形外缘、潮纹 | 水面先回缩，再出现白色浪边 |
| Slime King's Hall | 弹性圆顶、小王冠 | 身体压扁，落点出现收束的圆影 |
| Ghost Court | 中空披风、断开的衣摆 | 烛火同时倾斜，地面浮现空心印记 |
| Crystal Keep | 双弯金角、冰蓝宽肩、双钳晶臂与浮空晶尾（见 [Crystal Knight.png](Assets/Sprites/Crystal%20Knight.png)） | 晶面逐片反光，地面亮起直线 |
| Briar Keep | 成串果实、缠绕藤蔓 | 枝叶向内卷，危险区用锯齿外缘 |
| Spider Den | 低伏躯干、放射状长足 | 蛛丝绷紧，网结依次亮起 |
| Prism Mine | 背负铜钟的晶蟹，石钳和粉色石英 | 长条预告冲撞，圆形预告落点 |
| Moonvault | 银月纹双翼与金色弯月冠 | 避开落点。月落时进入绿色光环 |

现有参考可直接查看 [熔炉](Assets/StreamingAssets/Cinderport/Kiln.png)、[潮汐](Assets/StreamingAssets/Cinderport/Tide.png) 与 [守护者原图](Assets/StreamingAssets/Cinderport/Guardians.png)。上表是演出草案，动作和范围要与实际判定同步。

<a id="aftermath"></a>
#### 十七场胜利，十七张战后插画

**画面基调**　最后一击结束后，给玩家一刻安静。让视线从战斗留下的痕迹移向一件小事，比如掌心的火种、杯沿的新芽。内陆五地可以任意顺序挑战，画面只出现这一战的遗物。

**与伙伴 CG 的衔接**　沿用 [Kael 的渡口](Assets/StreamingAssets/Cinderport/RecruitKael.png)、[Luna 的星图](Assets/StreamingAssets/Cinderport/RecruitLuna.png)和 [Aria 的药铺](Assets/StreamingAssets/Cinderport/RecruitAria.png)里的主角造型。侧脸保留清晰的暖白眼白、深棕瞳孔和小高光。用紫黑轮廓和成组的像素色块表现发束、围巾编纹与皮革边缘。让火种、月光或棱镜的反光落到人物身上，远景留出明暗层次。

##### 01 · 西部熔炉 · 掌心的火 / A Flame to Carry

![熔炉守卫垂下双拳，旅人跪在炉前接住一粒火种](Documentation/Art/Kiln-Warden-Aftermath.png)

> “I thought it would burn.” ／ 我还以为会烫。

**样图 01**　镜头降到炉门高度。刚才砸向旅人的两只铁拳静静搁在地上，双烟囱还冒着细烟。画面左侧是敞开的炉门，右侧是旅人合拢的手心。小小的火种把两张脸照亮。让观众自己判断，守卫最后是败了，还是把火交了出来。

**声音与转场**　最后一声铁响退去，留下炉火轻响。先让玩家看清火种，再在石地暗部显示可选短句。回到场景时保留原任务指引。火种将用于灯塔，下一幕仍需前往潮汐神殿。

##### 02 · 潮汐神殿 · 第一次倒影 / The Moon Held Still

![戴冠水母垂下触须，旅人蹲在苔石上望着水面完整的月影](Documentation/Art/Tide-Oracle-Aftermath.png)

> “The moon held still.” ／ 月亮不动了。

**样图 02（Tide Oracle）**　镜头贴近淹水神殿的石阶水面。左侧戴冠水母垂下发光触须、神情缓和，右侧旅人抱膝蹲在苔石边低头凝望。拱门外的满月第一次完整映在平静的涟漪中央，与西部熔炉的一暖一冷形成对照。

##### 03 · 史莱姆王大厅 · 大了一圈 / It Almost Fits

![巨大的王冠落在石地上，一只小史莱姆从冠底探出眼睛，旅人笑着伸手停在半空](Documentation/Art/Slime-King-Aftermath.png)

> “It almost fits.” ／ 差一点就合适了。

**样图 03（Tide-Crowned Slime King · 遗物：Tidegel Crown）**　低机位近景。长满青苔的巨大王冠斜落在石砖水洼旁，一只蓝色小史莱姆从冠檐下探出红眼睛。右侧旅人蹲下身，笑意舒展，伸出的一只手轻停在半空。窗外暖金色的斜阳穿过古厅，把战后的紧张化作轻松的一幕。

##### 04 · 幽灵庭院 · 换班 / Morning Watch

![庭院大门敞开迎向晨曦，幽灵轻飘散入霞光，门槛上留下一枚金色印章](Documentation/Art/Dread-Magistrate-Aftermath.png)

> “Morning watch. At last.” ／ 早班。终于来了。

**样图 04（Dread Magistrate · 遗物：Warden's Seal）**　从烛火渐熄的庭院内部望向敞开的木门。门外粉金色的晨霞铺过远方废墟，久守此地的幽灵舒展着轻叹一声、化作微光飘向黎明；门槛石板上静静横着金色印章并投下长影，左侧旅人跪坐目送。

##### 05 · 水晶要塞 · 红点 / It Followed Me Home

![旅人举起心形棱镜，一道细小红光映上鼻尖，双金角浮空水晶骑士静映在右侧晶壁中](Documentation/Art/Crystal-Warden-Aftermath.png)

> “It followed me home.” ／ 它跟我回家了。

**样图 05（Crystal Warden · 遗物：Prism Heart）**　近景聚焦左侧旅人双手捧起的多面棱镜之心，一束细小的红光折射到旅人鼻尖，呼应回港后 Mara 书桌上滑过的那道红点。右侧高耸的蓝晶壁中按游戏原版精灵造型静静映着双弯金角、冰蓝肩甲与无腿浮空晶尾的水晶骑士，洞顶裂口透出晴朗的天光。

##### 06 · 荆棘要塞 · 第一滴雨 / One Drop

![藤蔓间的紫金荆棘杯接住一滴清雨并抽出新芽，戴礼帽的葡萄巨兽在一旁安睡](Documentation/Art/Briar-Sovereign-Aftermath.png)

> “One drop. Then another.” ／ 一滴。又一滴。

**样图 06（Briar Sovereign · 遗物：Thorn Chalice）**　阳光穿过藤架与古石拱门照进庭院。中央紫金荆棘杯接住叶尖落下的第一滴清雨，溅起细小水花，杯沿抽出一根嫩绿新芽；左侧戴红带高礼帽的紫色葡萄 Boss 靠着石柱安然沉睡，右侧旅人俯身静观。

##### 07 · 蜘蛛巢穴 · 通往早市的路 / Wheels on the Road

![洞口蛛网垂落，旅人右手提着小星盘望向山谷与早市货车，绿影蜘蛛退入阴影](Documentation/Art/Brood-Weaver-Aftermath.png)

> “Wheels on the road again.” ／ 路上又有车轮声了。

**样图 07（Brood Weaver · 遗物：Silk Astrolabe）**　从幽暗洞穴内部向外望去。断开的蛛网垂挂在洞口两侧。左侧旅人屈起右肘，手背朝向镜头，在胸前提住吊环。金色小星盘与紫晶坠饰垂在膝前，旅人望向阳光下的山谷小道和赶早市的货车。右侧半透明绿影蜘蛛悄然退回洞壁阴影中。

##### 08 · 棱镜矿洞 · 地底的钟 / The Bell Below

![矿洞里的旅人望着铜心蟹放下的金色发条](Documentation/Art/Copper-Heart-Aftermath.png)

> “The last tick sounded like a knock.” ／ 最后那一声，像有人在敲门。

**The Copper Heart**　晶蟹的时针和分针重叠，眼睛合拢。旅人双手放在膝上，俯身聆听发条落地的声音。远处矿车的铁轨弯向橙色灯火。

##### 09 · 满月遗迹 · 天际的一缕丝 / A Thread of Sky

![旅人与噬月蛾隔水相望，月丝在两者之间发亮](Documentation/Art/Moon-Eater-Aftermath.png)

> “For one minute, every star went still.” ／ 有那么一分钟，所有星星都静了下来。

**Moon-Eater**　银线自右侧双翼的月纹飘向旅人。石面倒映星光，左侧浑天仪和远处满月呼应。金色轮廓光下保留旅人的紫围巾与背包吊坠。

##### 10 · 沉船墓场 · 全员登船 / All aboard

![Kael 与旅人坐在渡船边，旧铜潜水盔映着天际归航的帆船](Documentation/Art/Drowned-Captain-Aftermath.png)

> Kael counts the passengers twice. This time the captain makes it home. ／ 凯尔数了两遍乘客。这次，船长也回家了。

##### 11 · 坠星穹顶 · 苍穹重开 / An open sky

![Luna 与旅人趴在草地上，仰望由星光织成的巨鳐游过破损的穹顶](Documentation/Art/Star-Eater-Aftermath.png)

> Luna closes her atlas. The last star finds its own way back. ／ 露娜合上星图。最后一颗星自己找到了回去的路。

##### 12 · 荆棘之心 · 初花 / The first bloom

![Aria 与旅人轻抚白鹿，卸下的荆棘项圈间开出了白花](Documentation/Art/Thorn-Matron-Aftermath.png)

> Aria leaves the collar in the moss. The grove can breathe again. ／ 艾莉雅把项圈留在苔藓里。林子又能呼吸了。

##### 13 · 琥珀浅滩 · 正北 / True north

![阳光下的海湾与背负琥珀的巨龟](Documentation/Art/Saltback-Aftermath.png)

> All three needles turn together. The old shell slips beneath the foam. ／ 三根指针一起转动。古老的龟甲滑入浪花之下。

##### 14 · 沉船底舱 · 最后一封信 / Last delivery

![信鸥飞过沉船](Documentation/Art/The-Letter-Gull-Aftermath.png)

> One dry letter. The gull knows the way. ／ 一封没沾水的信。海鸥认得路。

##### 15 · 星辉防波堤 · 第二片天空 / A second sky

![灯塔下游过的星鳐](Documentation/Art/Astral-Ray-Aftermath.png)

> The lamps go out one by one. The stars keep swimming. ／ 灯逐盏熄灭。星星还在游。

##### 16 · 末班渡船 · 轮到你了 / Your turn now

![月下渡口，左侧旅人举剑挑战，右侧骑士从棕色兜帽下望向他。烛光纸船漂在渡船前](Documentation/Art/Oathbound-Knight-Aftermath.png)

> His sister's note is folded into the boat. "I'm home, big brother. Your turn." ／ 纸船是用妹妹的字条折的。「哥，我到家了。轮到你啦。」

**骑士造型**　[敌人总览](Documentation/Art/Enemy-Reference.png) 的 L05 和 B16 是同一位骑士。对峙时看[待机图](Assets/Sprites/HoodedKnight/hooded%20knight%20idle.png)左起第一帧（100 × 100，水平翻转），横扫时看[攻击图](Assets/Sprites/HoodedKnight/hooded%20knight%20attack.png)第七帧。深棕兜帽包住头顶和两颊，小金冠压在布面上。帽口只露一块灰铁方形面甲，三条竖缝中间稍长。肩头露出一片圆甲，胸前三道暗扣。黑裤从腰间一直露到灰靴，髋侧只挂一小弯细链。破披风从身后垂向后脚，腰前留空。避免画成整顶桶盔或金边长袍。

**构图**　右侧骑士前膝微屈、后脚撑地，双手收在腰前，银剑斜指左上，剑尖略高于冠顶。左侧旅人背向镜头露出侧脸，站稳举剑挑战。脸、头身比、紫围巾和背包看[凯尔的渡口](Assets/StreamingAssets/Cinderport/RecruitKael.png)，握点及剑长看[单手剑反击动作表](Assets/StreamingAssets/Cinderport/TravelerCounter.png)，灯光和水色看[码头候船](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)。插画尺寸为 1672 × 941，下方留出水纹给字幕。

[战斗场地](Assets/Cinderport/Art/Exploration/LastFerry.png) 用旧渡口的木桩、系船绳与垂柳框住浅水石板。半血时四盏灯依次熄灭，水中倒影提前 0.34 秒挥剑。蓝色直道标记突进，橙圈标记横扫或上挑，紫色双圈标记跳劈。倒影只提示方向与时机。金色计时环提示精准格挡，普通攻击被弹开时只闪一圈蓝光。只有成功反击才显示伤害。

**动作**　[失约骑士动作表](Assets/Cinderport/Combat/KnightMotion.cs) 从同一张攻击图的第七帧取正面甲胄，第九帧取背影、披风和银剑。保留原图的 16 PPU、180 × 100 切片和可读设置。突进时先屈膝把剑收到腰侧，横扫前剑尖绕到肩后，上挑前剑尖贴近水面。佯攻沿用 B16 的举剑下劈动作，剑身压到肩前再收回。金色提示和格挡音只在真正下劈时出现。跳劈时双脚离地，影子留在石板上。近身时可以越过旅人，在空中转身。收招的侧步、后撤和扑空后的回追都在下一次预警出现前完成。

**月光双斩**　生命降至 500 / 1,000 时，骑士双眼转红，跪下握住挂坠。银蓝色的光从手心移向面甲，在眼前化作一道短促的红光。起身后他撤步站定，剑尖压向水面。细束月光从渡口上方落下，银白剑光从护手延伸到剑尖。第一剑由下往上挑，新月上端先行，亮点沿弧面上行。剑停在头顶，双手顺势后引，再从高处劈下。第二道新月下端先行，亮点从上往下扫。两次都在剑身挥平时离剑，衔接处保持举剑姿势。

**光与时机**　白色弧面朝前，冰蓝拖尾和水面倒影留在后面。两道细碎水纹标出每一发的飞行范围，金色只留给格挡时机。上挑聚光 0.90 秒，下劈聚光 0.72 秒。降至 200 HP 后分别缩短到 0.79 和 0.70 秒。

**动作比例**　待机、出招、腾空和跪地共用 16 PPU，骑士本体在场景中的缩放固定为 0.54。用浏览器在本地打开[十二段动作预览](Documentation/Art/Oathbound-Knight.html)，可用左右方向键逐帧查看。所有招式共用同一倍率。以头盔和肩甲核对大小，剑尖伸得更远或跳得更高时只调整取景位置。

**实战细节**　前半场面甲缝隙透出蓝光。半血后双眼持续亮红，转身背向镜头时藏在兜帽下。剑波与水中倒影保持银蓝色，精准格挡提示保持金色。一阶段破防后裂纹亮起，骑士单膝跪地露出金色挂坠。半血立誓时收起六格架势条。起身后反击只显示命中火花和伤害数字，骑士照常连招。反击提示与出招提示交替显示在血条下方，给手部动作留出空间。

**终盘演出**　参照[决斗流程](Assets/Cinderport/Combat/KnightDuel.cs)和[演出脚本](Assets/Cinderport/Combat/KnightDuelArt.cs)。绕背时先沿弧线移动，再提示出招。水面裂纹固定在出现的位置，与金色格挡提示分开。月蚀时渡口变暗，剑身聚光 1.46 秒，三斩后只发一道宽月牙。剩余 100 HP 时面甲崩裂，红眼拖出残光，鼓声加入。反击命中时出现十字火花与金属声，双方顿帧 0.075 秒。骑士大小始终不变。旅人用誓约之剑连续第三次反击时，用更大的月光波替换普通剑波，并显示 `FULL MOON!`。

**末班渡船 · 退场**　[退场动作](Assets/Cinderport/Combat/KnightFarewell.cs)沿用 B16 的面甲、披风和银剑。最后一击后留约 3 秒。骑士踉跄后退，剑尖没入浅水，后膝落地，红眼随之熄灭。他低头看向胸前的挂坠，松开握剑的手。靴子、披风、面甲依次化作银蓝色光点，水中倒影随本体消散。银剑与剑的倒影独立保留，沿用最后一帧的角度和像素位置。挂坠的金光最后熄灭，四盏渡灯重新亮起，涟漪淡入首胜插画。战后旅人可以从浅水中拔出这把剑。

##### 17 · Last Watch Atoll · 重获歌声

![Bellmaw · 重获歌声](Documentation/Art/Bellmaw-Aftermath.png)

**Soundings in the Deep**　靛蓝的头部、青色纹路和珊瑚参照 B17。铜钟与铁链已经卸下。旅人趴在北岸的石堤上，伸手轻触鲸的鼻尖。两者闭起的眼睛和手指接触的位置都在字幕上方。高架水渠沿用驶入环礁时的轮廓。

**播放约定**　十七幅无字插画在 [Documentation/Art](Documentation/Art/) 与 [StreamingAssets](Assets/StreamingAssets/Cinderport/) 配对保存。图鉴分两页，第一页九格，第二页八格。前九格沿用原通关记录，第十至十二格记录伙伴试炼，第十三至十五格记录海上探索，第十六格仍是失约骑士。第十七格在北岸石堤见到 Bellmaw 后才显示名字。首胜先保存战绩再播放 CG。所有插画均可从暂停菜单 Stories → Bosses 或日志的 Victory gallery 回看，回看不发奖。

<a id="play"></a>
### 04　游玩中的可读性

**头顶字幕**　好友直接在角色上方亮字，无配音、不暂停、不抢输入。沿用游戏英文。深港墨半透明底、信纸白文字，短尾指向说话者。字幕跟随角色，靠屏幕边缘时移动框体并保留指向。镜头外的闲聊直接略过。

| 候选时序 | 角色 | 进入幽灵庭院 |
|---|---|---|
| 0.0–2.0 秒 | Kael | “Did that statue move?” ／ 「那座雕像刚才是不是动了？」 |
| 2.2–4.2 秒 | Luna | “Only when you blink.” ／ 「只有你眨眼的时候才动。」 |
| 4.4–6.6 秒 | Aria | “Luna, please.” ／ 「露娜，别闹了。」 |

- 闲聊一次只显示一人，最多两行。进入战斗取消剩余闲聊。治疗提示优先，常规攻击不逐次冒字。
- 四人挤在门口时先避开脸、交互提示和危险区。仍无空间时隐藏闲聊。底部沿用单排装备栏，伙伴信息靠侧边收纳。
- 招募标识同时用文字与图形。R 配绿色单菱，SR 配紫色双菱，SSR 配金色三菱。玩家跳过演出后仍能在队伍页查看完整立绘。
- 友方治疗用上升光点，护盾用闭合弧线，敌方范围用向内收束的边线。灰度下也要能区分。

<a id="make"></a>
### 05　资产制作与验收

| 类型 | 基准或候选规格 | 交付检查 |
|---|---|---|
| 章节插画 | 含结局分支的 35 张主线图、5 张回信图和 27 张支线图，均为 1672 × 941 的 PNG，约 16∶9 | 无字原图。实看 4∶3、16∶9、21∶9，关键人物、手、信物都可见 |
| 旅人待机 | 现有 202 × 282，224 PPU，Point，关闭 Mip Maps | [导入配置](Assets/Cinderport/Art/Traveler_Rest.png.meta) 的 Pivot 约为 (0.5495, 0.3708)，仅作该图参考 |
| 伙伴精灵 | 候选透明 PNG，先做正、侧、背待机 | 按场景内身高和脚底对齐。逐帧检查脚滑、白边、遮脸和左右手 |
| 半身像与头像 | 候选 1024² 母图，256² 头像 | 同一底稿裁切，另在 48 × 48 实看眼神和身份标志 |
| 招募立绘 | 候选 1536 × 2048 透明人物，背景独立 | 保留完整发梢、手脚、道具，姓名与稀有度交给 Unity 排版 |

**目录约定**　现有 CG 与原始图集在 [StreamingAssets](Assets/StreamingAssets/Cinderport/)，现有场景精灵在 [Art](Assets/Cinderport/Art/)。新概念稿建议先存到仓库外的制作目录，定稿后只导入运行所需文件。替换已有资源保留对应的 Unity 元数据与 GUID，检查图集切片和运行时加载路径。

**第一批通过顺序**

1. 四人同框身高表，正、侧、背视图。先确认轮廓、衣物归属与色板。
2. 各一张小头像和待机精灵。在 Lantern Wood 的树影、南码头灯下、风暴夜景各看一次。
3. 通过后扩展差分、移动与战斗动作。录一段四人过桥、进门、治疗、闲聊的实际画面。
4. 最后画招募画和多人 CG。若小图辨认失败，先改剪影，暂缓批量制作。

<a id="brief"></a>
### 06　多人协作出图模板

**敌人制作约定**　每次设计、重画或新增怪物和 Boss，先打开[敌人总览 PNG](Documentation/Art/Enemy-Reference.png)。选出最接近的卡片编号，核对脸、头身比、轮廓、配色和像素粗细。出图时附上这张总览和所选角色的原图，说明服装、材质和环境光分别参考哪张。新增或更换造型后，更新 [EnemyReference.cs](Assets/Cinderport/World/EnemyReference.cs)，保留已有编号，在 Unity 里点 `Cinderport → Export Enemy Reference` 覆盖同一张 PNG，检查并随改动一起提交。

**动作参考**　F01–04 和 S01–03 每组[八个动作](Assets/Cinderport/Combat/FieldMotion.cs)先按躯干对齐，再让翅膀、利爪向外伸展。挑战前后保持待机身体的尺寸和轮廓。B08 参照 CopperHeart、CopperRising 和 [AwakenCopper](Assets/StreamingAssets/Cinderport/AwakenCopper.png)，用钟表指针引导视线看向举起的双钳。B09 参照 MoonEater、MoonUnfolding 和 [AwakenMoon](Assets/StreamingAssets/Cinderport/AwakenMoon.png)，以月蚀衬出展开的双翼。B17 的[待机](Assets/StreamingAssets/Cinderport/Bellmaw.png)、[浮出水面](Assets/StreamingAssets/Cinderport/BellmawRise.png)、[鸣叫](Assets/StreamingAssets/Cinderport/BellmawCall.png)三种姿势要对齐青色眼睛、黄铜钟和红珊瑚。鲸到北岸石堤外的海面才现身。镜头先追着水下的鲸影移动，再用白色浪花衬出破水的身姿，鲸鸣时让钟身亮起。三种姿势保持同一比例，特写靠镜头推近。浪花要让出安全通道和薄荷绿圆圈。甩尾斜浪先抬尾再下拍，钟和锁链随身体一起转动。双拍夹潮的两道浪相向而来，卷起的节奏略微错开。每次钟响时，两侧白色浪尖同时转金。远程反击成功时，从主角手边引一道金光到钟身。如果反击打断了双拍夹潮的第二拍，再从钟身放出一圈金色波纹，劈开刚卷起的浪头，让白沫向两侧崩散。

**B17 · 告别**　[铁链](Assets/Cinderport/Combat/BellmawChain.cs)每次崩断前先绷紧、震颤。两次转阶段分别飞出四节和三节，获胜时最后三节脱落。最外一节飞得最远，每节落水都溅起一小朵水花。脱落的铜钟、睁眼回望和低头闭眼的姿势参照 [BellmawFreedom](Assets/StreamingAssets/Cinderport/BellmawFreedom.png)。镜头把主角留在画面里，让鲸王回头看向主角，轻轻闭眼，再潜入海中。告别共 2.1 秒，最后 0.28 秒让水花逐渐淡入[重获歌声](Documentation/Art/Bellmaw-Aftermath.png)。

每次交接附上实际参考图，标明哪张管脸、哪张管服装、哪张管光线。每轮只改变一个变量。将已确认设定回填本页，避免下一位创作者把候选稿当成定稿。

> **示例 · Kael 第一轮概念稿**
> 为原创俯视角像素 RPG《余烬港》画一张角色设定表。附图 Traveler_Rest 只参考头身比和轮廓粗细，Dispatch 只参考像素质感。凯尔是热心、偶尔胆怯的儿时好友。铜棕短发、粗眉、苔绿色短外套、栗红皮革圆盾。画正面、左侧、背面三视图，脚底在同一水平线上，侧面保留盾与下巴之间的空隙。中性浅灰背景，均匀光照，色块边缘清晰。完整保留头发和鞋底。避免紫围巾、主角背包、文字、水印、光效与界面。此轮只确认剪影和配色。

| 每张图的交接记录 | 填写内容 |
|---|---|
| 身份 | 角色、章节、场景、资产名、版本、候选或定稿 |
| 参考 | 附图路径、必须保留的细节、允许改变的部分 |
| 构图 | 镜头、姿势、视线、光源、留白、裁切范围 |
| 交付 | 文件尺寸、透明度、导入设置、实际游戏截图 |
| 复核 | 角色连续性、地图可读性、剧情是否提前泄露、修改意见 |
