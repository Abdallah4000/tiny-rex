# Tiny Rex: Dino Town · Progress

Unity 6.6 (6000.6.11f1) · URP · Android first (portrait) · Plunkiva Studio

## Phases
| # | Phase | Status |
|---|---|---|
| 1 | Foundation: setup, GameRoot, EventBus, BigNumber, Economy, SaveSystem, EditMode tests | Done (tests green in Unity) |
| 2 | Look & feel prototype (toon shader, lighting, iso camera, island, Nursery) | Code done, compiles clean; waiting for the Unity check below. Goes beyond the brief: all 7 buildings + placeholder dinos are already in |
| 3 | Dinos (procedural placeholder dinos, NavMesh, needs, utility AI, life stages) | Code done (road-graph walking instead of NavMesh, see Decisions) |
| 4 | Buildings & economy loop (7 buildings, stations, staff, managers, unlocks) | Code done |
| 5 | UI & juice (HUD, panels, floating text, coin fly, VFX, boost, offline popup, hatch reveal) | Code done |
| 6 | Progression & polish (tutorial, balancing, Android build, profiling) | Tutorial done; balancing pass, Android build settings and profiling still to do |

## Phase 2: what was made
- **Rendering** (`Editor/TinyRexRendering.cs`):
  - the template's 2D renderer is replaced by a Universal (3D, forward) renderer;
  - soft main-light shadows (2048, 110 m), HDR, 2× MSAA;
  - post-processing profile: soft bloom, light vignette, warm white balance, +8 saturation, no tonemapping
    (keeps the pastels exact).
- **Toon shader** `Art/Shaders/TinyRexToon.shader`:
  - lighting in 2–3 steps; shadows tinted purple, never grey; stepped real shadows; soft rim light;
  - vertex colours, so one material serves all props;
  - optional inverted-hull outline (used on the dinos);
  - dithered wall fade when zoomed in close;
  - SRP Batcher and GPU instancing.
  Materials: Toon, ToonWall, ToonGlow, ToonOutlined, ToonSmoke.
- **Palette** asset (`Data/Palette/Palette.asset`) holds every colour, including one style per building.
  Change a colour → Update Project → the art follows.
- **Procedural art** (`Editor/Art/`): `MeshKit` builds rounded boxes, cylinders, cones and spheres with vertex colours.
  - 30+ prop prefabs: beds, incubators + glowing eggs, café counter / stove / fridge / tables, school desks and
    chalkboard, doctor bed and shelves, toy shelves, slide, swing, ball pit, sandbox, mud and water pools, sunbeds,
    plants, windows, lock sign, palms, bushes, rocks, flowers, island, mountains, volcano + lava + smoke.
  - 6 baby-rex prefabs (Dino → Visual → Eyes).
  - 7 open-roof building prefabs (checker floor, back walls with white caps, low front ledges with a doorway,
    name board), plus a locked-plot prefab.
  - Everything generated carries the label `TinyRexGenerated`. Remove the label from a prefab (e.g. after putting
    your real model in it) and Update Project never touches it again.
- **Town scene** (`Scenes/Town.unity`, generated):
  - island with cross roads and a 3 × 3 plot grid:
    - top row: Nursery · School · Doctor;
    - middle row: Café · Playground · Toy Shop;
    - bottom row: Fossil Museum (locked) · Mud Spa · Hot Springs (locked);
  - mountains, a smoking volcano, swaying palms;
  - 30 idle dinos that breathe and blink (babies asleep in the nursery beds, kids at school desks, …);
  - sun, ambient colours, post-processing.
- **Camera** `IsoCameraController`: orthographic 30°/45°; drag to pan with inertia, pinch / mouse wheel to zoom;
  soft bounds; walls fade when zoomed in; `FocusOn()` is ready for "tap a building".
- **Boot flow:** Boot (GameRoot + BootLoader) → Town. Play in any scene starts from Boot.
- **Small motion scripts:** `Sway` (palms), `Bob` (eggs), `SmokePuffs` (volcano), `DinoIdleVisual` (breathing,
  blinking, sleeping).

## Play-test 5: bigger world, real fog, new screens (2026-12-09)
- **5 × 5 town:** 25 plots, four roads each way, island ≈ 78 units across.
  - 7 new places reuse room designs (`RoomLayouts.Alias`): Sleepy Den, Snack Bar, Art School, Big Clinic,
    Game Arcade, Bubble Bath, Adventure Park (2M → 500M, town levels 6–12).
  - Empty plots grow little groves, and a forest ring of trees and palms lines the island edge, all generated.
- **Fog** (`FogLayer`): a field of soft painted cloud sprites over the whole island and past its edges.
  - It is clear around open places and the next ones to build.
  - Newly reachable areas fade their clouds out and drift them away. The old 3D cloud lumps are retired.
- **Town icons:**
  - The coin pile is just a coin with an outlined amount.
  - The building badge is a house disc in the room's colour, with "Lv X" and a green arrow when you can afford
    an upgrade.
  - Both shrink when zooming out.
- **Notification cards** (`UIRoot.Notify`) with a picture: manager hired, building opened, milestone, town level,
  new or upgraded item, goal reached.
- **Buttons:** game-style bevel (darker lip, gloss).
- **Bottom dock:** a white bar with Shop, Dinos, **Town**, x2 Boost, Hatch, Jobs.
- **Population pill:** babies · grown-ups. A **Goals** button with a ready badge.
- **Dino card** (tap any dino): live 3D model, rarity and age, grow-up time, 6 need bars, job and coins/s it adds,
  give/change job.
- **Town list:** every place with picture, level, income or price, and Go / Build. Hidden places show as "???".
- **Goals** (`QuestChain.goals`, quest chain v6, tested): tiers for things bought, total levels, dinos, managers,
  workers and collects, with coin/gem/egg rewards and Claim.
- **Fixes:**
  - The hatch screen is laid out for the thumb.
  - The quest reward chip sits at the right end.
  - Windows block town pan and zoom.
  - No empty-slot placeholders in rooms.
  - The building picture fills its round badge.
  - The UI scale is a bit bigger again (1.04).

## Play-test 4 fixes (2026-12-09)
- **Rooms:**
  - A **building badge** (icon + level + a green arrow when you can afford an upgrade) floats over each open
    room's back corner and opens the building window.
  - Tapping inside a room opens the **Room window** on the item you touched.
- **Room window:** sections "Beds & dino spots", "Decorations", "Walls & floor", each cheapest first.
  A **Building Lv X** button in its header.
- **Quest bar:** slim and full width.
  - A finished quest celebrates **inside the bar** (green, the reward bounces, Pip wiggles) and pays out after
    ~2.3 s, or on tap. The separate banner was removed.
  - No more Pip "well done" dialogue interrupting play.
- **Tutorial flow:**
  - When the next step is about the place whose window is open, it starts quietly in place: no flight and no
    talk, so the player never has to go away and back.
  - "Raise a grown-up dino" is removed (growing happens by itself; Pip says so when the Playground opens).
  - "Give a dino a job" moved later. Quest chain v5.
- **Pointer:** building steps point at the building badge; the town shows only the bouncing arrow (no ring).
- **Fog:**
  - Two fluffy cumulus banks per plot with shaded undersides; they drift slightly while resting.
  - When a place becomes reachable, the two banks part sideways and float away (2.2 s).
- **Hatching:** fallbacks so the screen is never white when its art is missing (run Update Project to get the
  sky and nest).
- **Full-screen pages** (`Panel.MakeScreen`, `SectionTitle`, `GridBlock`):
  - **Dinos / Jobs:** portraits centred on their discs.
  - **Shop:** Eggs / Boosts / Gems sections with picture cards and your gem balance.
  - **Settings:** Pip + the game name, on/off switches, link rows, a red reset row.
- **Smaller UI** (`UIRoot.uiScaleDown` 1.1).
- **Toast:** white pill with a coloured icon that bounces in under the quest bar; red for errors.
- **Smaller coin bubbles.** Birds removed (14 butterflies instead).

## Play-test 3 fixes + town life (2026-12-08)
- **Taps:** tapping a room opens the building window; only an empty dashed slot opens the room window.
  The pointer arrow stands on the ground ring, below the coin bubble.
- **Quest complete** is a banner that slides in at the top and collects itself after about 2.6 s or on tap.
  It never closes or dims what the player is doing.
- **Tutorial fully free** (quest chain v4):
  - free hatch steps give an egg when you have none;
  - the town-level step makes any building's upgrades free, up to the levels needed (`TownGift.TotalLevelsGoal`).
- **Prices:** a button you can't afford turns grey and says "Need 1.2K more" (`Ui.SetPrice`).
- **Fog:**
  - Plots that aren't reachable yet sit under soft cloud banks; the clouds puff away when it's their turn.
  - Clear: open buildings, the next 2 places in order (town level met first, then cheapest), and the current
    quest's place.
  - Tapping fog shows a hint. The camera starts zoomed in on the Nursery.
- **Hatching is a full-screen scene:**
  - night-purple sky with a warm glow, twinkling stars, a woven straw nest (the egg and then the 3D dino sit in it);
  - the same wobble, cracks, flash and confetti show as before.
- **Town life:** `AmbientLife` adds butterflies that flutter between open places and rest, and birds circling
  above the island.
- **CLAUDE.md** added for new chats.
- **Core Kit 0.8.0** (`D:\Plunkiva Studio\CoreKit`, not committed: the studio repo has other pending changes):
  - Runtime: `Idle/BigNumber` + `BigNumberFormat`, `UIRoundCorners`, `UIModelStage`.
  - Editor: `SdfSculpt`, `ModelSnapshot`.
  - README §4.x documents them. The game still uses its own copies (switching over is optional).

## Milestone 2: bigger rooms you decorate (2026-12-08)
- **Bigger town:**
  - Plots are 11 × 11 (were 8 × 8) and the plot spacing is 14.5 with roads 3.5 wide. The island, decorations,
    lamp posts and camera bounds and zoom are scaled to match.
  - `GameDataBuilder` writes the new TownLayout values.
- **Room items** (`RoomItem` in `BuildingDefinition.items`, written from `Editor/RoomLayouts.cs`, layout version 3;
  set a building's Layout Version to 999 to keep your own):
  - Each item has 4 levels: 0 empty slot, 1 basic, 2 cosy, 3 deluxe. Each level adds income (`TownModel.ItemsFactor`).
  - An item can open a dino station: more beds give more sleeping spots. Stations of items not bought yet are closed.
  - Walls and floor are items too.
  - Item levels are saved in `BuildingSave.items`. Old saves fill in the defaults.
  - Rules: `TownModel.TryBuyItem`, `RoomItemChanged` event, tested.
- **Looks** (`BuildingArt`): every item has T1/T2/T3 and a dashed "+" slot.
  - Beds: basic, then quilt + heart headboard, then canopy + fairy lights + star plush.
  - Incubators: heat lamp, then gold and sparkles. Tables: tablecloth + vase, then cake + candle.
  - Everything else: cosy = coloured rug patch + bow; deluxe = gold base + bulb garland + sparkles.
    Wall items get coloured, then gold, backings.
  - Walls: plain, then wainscot + stripes, then star wallpaper + gold trim + wall lamps.
  - Floors: plain checker, then bright checker + border, then parquet. Outdoor: grass, then flower border, then
    stone path + lanterns.
  - Every look is rendered to `Art/UI/Items` for the room window.
- **Room window** (`RoomPanel`):
  - Opens from the purple **Room** button in the building window, which shows how many items you can afford,
    or by tapping an item or slot in the town.
  - Each card has the picture, level stars, what the item does and Buy / Upgrade. The camera flies to the item,
    and a new look pops in with sparkles.
- **Quests:** "Buy a second bed" (guided, free) after the manager; "Fill the Café: 6 things" later.
- **Locked plots:** the billboard is smaller and stands in the back corner. Each plot shows one of 3 junk layouts
  (crates, planks, cones, rubble, tarp heap / wheelbarrow / fallen sign, broken fence, barrier).
- **Windows:**
  - Jobs: portraits, rarity and stage chips, growth bar, workplace picture.
  - Job picker: who is getting the job, then building cards with picture, need, worker slots and the +coins/s
    gain.
  - Hatch: glowing nest, slow rays and the rarity chances.

## UI & town polish, milestone 1 (2026-12-08)
- **Names on the buildings:**
  - The floating lock tags are gone.
  - Each building's name is 3D text on its wall board, next to its icon. Outdoor places get a ground plaque.
  - Locked plots show the name and price (or the town level needed) painted on the ground.
  - How: `BuildingView.SetLabels` at the prefab's `NameAnchor`, with the `TinyRex/WorldText` shader, which is
    depth-tested and drawn after the walls.
- **Hologram walls:**
  - Zoomed in, walls turn into tinted see-through glass with a glowing edge and slow scan lines, instead of
    dither dots.
  - The ToonWall material is alpha blended in the Transparent queue. Tune it with `_HoloColor` / `_HoloAlpha`.
- **Perfectly round UI:**
  - `RoundedCorners` gives pills and buttons exact half-circle ends and cards a 44 radius at any size.
  - Before, short buttons got oval corners.
  - Sprite borders now equal their corner radius.
- **Transitions:** bottom sheets slide up with a soft overshoot, windows pop in, the backdrop fades, and
  closing animates out (`Panel.Tick`).
- **Dino portraits:**
  - `DinoPortraits` renders every dino prefab (real model, toon shading and outline) to a PNG during Update
    Project (`Art/UI/Dinos`).
  - The portraits are used in the Dinos list and the hatch reveal (`DinoSpecies.portraits`).
- **Hatching show:**
  - The egg wobbles harder and harder, cracks spread and a glow in the rarity's colour grows.
  - Then a white flash, the shell halves fly apart, rays spin, the dino pops in with a bounce, confetti falls
    and the rarity banner pops.

## Dino look: Plush Chibi (2026-12-08)
- **Choice:** 3 looks were rendered (A Plush Chibi · B Vinyl Toy · C Storybook) and the owner picked **A**.
  The previews came from a small renderer with the game's toon bands, shadow tint, rim and outline.
- **SdfSculpt** (`Scripts/Editor/Art/SdfSculpt.cs`):
  - Shapes (ellipsoids, round cones) melt into each other with a blend radius per part, and their colours blend
    the same way.
  - The mesher builds one smooth mesh from them (surface nets, vertices snapped onto the surface) with vertex
    colours and soft normals, so the toon outline is clean.
  - It uses the same maths as the preview, so Unity builds the approved look.
- **DinoArt rewritten:** Rex, Trike, Long-neck, Stego (3 colours each), Golden Rex and Pip.
  - Each prefab is Visual (body, outlined) → Eyes (blink, own pivot) + Face (smile/tooth, no outline).
  - Pip also gets Gear (hat, scarf, backpack), fitted to the new head and body.
  - Mesh detail is `DinoArt.Voxel` (0.036). Make it bigger if phones need fewer triangles.

## Step-by-step tutorial + fixes from play-test 1 (2026-12-08)
- **Guided tutorial** (first 10 quests have `guided`):
  - The player does one thing at a time.
  - When the goal is reached, the open window closes by itself (e.g. the upgrade panel at level 10).
  - A **Quest complete!** window then shows Pip, what the action changed ("Nursery: level 3, earns 7.5 coins a
    second", "Meet Rexy!") and the reward.
  - **Collect** starts the next step. Later quests use the same window from the glowing Claim button.
- **Pip pays for the first steps** (`free` on a quest):
  - Covered: Nursery upgrades to levels 3 and 10, the Nursery manager, the Trike Café, Café upgrades to level 5,
    and the Playground.
  - Buttons show **FREE**, and x10/MAX stop at the quest's level.
  - Rule: `TownModel.Gift`, set every frame by `QuestTracker.SyncGift`, tested.
  - So the first coins can't be spent on the wrong thing, and the 2K café no longer blocks a new player.
- **Help on every quest:** tap the quest card (or Go). Pip flies there and explains with live numbers, e.g. town
  level: "Every 10 building levels give +1 town level. 4 more levels to go! The cheapest upgrade right now is the
  Nursery." The ring then points at that building and its Upgrade button.
- **Quest chain v2:**
  - Steps are reordered and new fields (`guided`, `free`, `help`) added.
  - The asset is rebuilt once by Update Project. Set its Version to 999 to keep your own edits.
- **Dinos:**
  - A new hatch appears in front of the Nursery, with sparkles and the camera flying to it, then walks inside.
  - A once-a-second check spawns any dino in the save that has no walker, and logs a warning.
  - If a species has no model, another model is used so a dino is never invisible.
- **Managers are visible:**
  - A grown-up dino stands by the door of each managed building, with a purple briefcase badge.
  - It pops in when hired and hops each time it collects.
- **UI fixes:**
  - Progress bars keep rounded ends: they were "filled" stretched sprites, so the level bar looked like an ellipse.
  - Long text shrinks to fit instead of spilling out.
  - The quest card has a new layout: QUEST plus a reward chip on top, a 2-line goal, then progress and the button.
    It stays hidden until the first quest starts.

## Pip the guide + quests (2026-12-08)
- **Pip** (`Prefabs/Dinos/Dino_Guide`): a teal rex with an explorer hat, scarf and backpack.
  - Walks the roads to the building of the current quest and waits at its door.
  - Hops while talking and jumps for joy when a goal is reached.
- **Quest chain** (`Data/Quests/QuestChain.asset`, editable text, order and rewards): a welcome plus 18 quests,
  from the first egg to opening the Mud Spa.
  - Progress is read from the town state (`QuestTracker`, tested).
- **Guided UX:**
  - Pip's dialogue (portrait, name tag, typewriter text, tap to continue);
  - the camera flies to the place;
  - a ring + bouncing arrow marks the building to tap, a ring + hand marks the button, and an edge arrow points
    to off-screen targets;
  - the quest tracker shows goal, progress and reward, with **Go** (take me there) and **Claim**.
  - This replaces the old hint card. Existing saves start at quest 1 and quickly claim what's already done.
- **UI redesign:** 3 style options rendered for the owner (A Chunky Toy · B Soft Premium · C Jungle Storybook).
  The owner picked **B, Soft Premium**:
  - white cards with soft coloured shadows and pill buttons with a gentle gradient;
  - ink text (#2F3550) on light surfaces and a pastel accent palette;
  - a dark pill toast, white lock tags with a lock icon, and a grey close button.
  - UiArt.ApplySoftPremium sets the colours and fonts on every Update Project run.
- **Own font:** "Tiny Rex Rounded" (Regular + Bold), generated by `Tools/FontGenerator/rexfont.js` into
  `Assets/_Game/Art/Fonts/`. To regenerate it: `cd Tools/FontGenerator && npm install && node rexfont.js`.

## Phases 3–5: the playable game (2026-12-08)
- **Data** (created once by Update Project, then yours to tune):
  - `Data/Buildings/*.asset` + `BuildingCatalog`: unlock cost / town level, upgrade cost, income, cycle, staff
    slots, manager cost and level, visitor and staff spots;
  - `Data/Dinos/DinoConfig` + 5 species (Rex, Trike, Long-neck, Stego, Golden Rex) with rarity, hatch weight and
    staff bonus;
  - `Data/Town/TownLayout`;
  - `Data/UI/UISkin` (sprites, colours, sounds).
- **Rules** (plain C#, tested):
  - `TownModel`:
    - each building runs income cycles; coins pile up (max 20 cycles) until you tap the building;
    - a manager (from Lv 10) pays automatically and earns offline;
    - upgrades ×1 / ×10 / MAX with milestones; unlocks need coins + town level;
    - staff +10% × species bonus each; x2 boost that stacks to 60 min;
    - offline earnings come from managed buildings only.
  - `DinoLife`:
    - eggs (starter egg, buy with coins at a rising price, gems, free egg by ad);
    - hatching rolls species by weight;
    - six needs drop over time; dinos grow Baby → Kid → Teen → Adult only while cared for;
    - visits refill a need and pay the building a bonus; workers don't decay.
- **Views:**
  - `TownView` drives everything, handles building taps and station spots;
  - `DinoAgent` walks the road graph to the building that fixes its most urgent need, does the activity
    (sleeping dinos close their eyes), or works at a staff spot;
  - `BuildingView` switches between the building and its locked plot.
- **UI** (built in code from the skin):
  - HUD: town level star + progress, coins + income/s, gems, settings; Shop · Dinos · x2 BOOST · Hatch (egg
    badge) · Jobs (idle-adult badge).
  - Windows: building panel (collect, upgrade, milestone, staff slots, manager), unlock, hatch with egg wobble +
    rarity reveal, dinos list / job board with building picker, shop (free egg by ad, eggs / coins / boost for gems,
    gem packs on phones), settings (sound, music, vibration, privacy, reset), welcome back (×2 by ad),
    x2 boost (ad).
  - World bubbles: coin piles over buildings (tap to collect), names and prices over locked plots, need and sleep
    bubbles over dinos.
  - Effects: coin fly into the counter, floating +amounts, confetti on unlocks and upgrades, button squish,
    haptics, synthesised sounds (`Audio/Generated`, overridable in `Audio/Final`).
  - Tutorial: hatch → collect → upgrade → open the café → first job; a hand points at the target; saved, never
    repeats.
- **Ads / purchases:** kit `AdsManager` (rewarded: boost, offline ×2, free egg; mock in the Editor) and
  `StoreService` (gem packs; mock in the Editor, hidden in release until a real provider is set).

## Phases 3–5: what to do in Unity
1. **Tiny Rex → Update Project**, then **Play**.
2. Expected first minutes:
   - the tutorial card asks you to hatch → the egg wobbles → a baby appears in the Nursery;
   - coins pile up over the Nursery → tap to collect (coins fly to the counter);
   - upgrade; save 2K and open the Café; babies walk there when hungry.
3. Open Window → General → Test Runner → EditMode → Run All (new `TownModelTests` and `TownPathsTests`).
4. Tell me about anything that feels slow, fast, confusing or broken. All numbers are in the data assets.

## Art upgrade (2026-12-08)
- **Code art:**
  - thin dark toon outlines on props and dinos (floors, walls and island stay clean);
  - baked contact shading at the bottom of every prop;
  - darker floor tiles along the walls.
  - Rooms:
    - wainscot panel, white trim rail, wallpaper stripes, skirting board, round corner post;
    - a rug in each building's colour, a door mat;
    - an icon on each name board (egg, cup, books, cross, blocks).
  - New props: 3 framed pictures, wall clock, wall shelf, floor lamp, round trees, lamp posts, benches, hedges,
    clouds.
  - Island: rock band on the cliff, rounded roads, pebbles along the roads, grass tufts.
  - Dinos: 4 species (Rex, Trike, Long-neck, Stego) × 3 colours; bigger heads, cream bellies, cheeks, back spots,
    two highlights per eye; every building gets a mix of species.
- **Model swaps:** `Assets/_Game/Data/Art/ModelOverrides.asset` has one row per prop and per dino species.
  1. Import a model into the project: FBX or OBJ (from a free pack, Blender, Meshy, Tripo, TRELLIS…).
  2. Drag it into the matching row.
  3. Run Update Project. The model is fitted to the placeholder's size, put on the floor, and converted to the toon
     shader (its textures and colours are kept). It then appears everywhere that prop or dino is used.
  - Per row: Fit To Placeholder, Scale, Yaw (if it faces the wrong way), Outline.
  - The toon shader now supports textures (`_BaseMap`) and can ignore vertex colours, for imported models.

## Phase 2: what to do in Unity
1. Wait for the recompile, then **Tiny Rex → Update Project** (about a minute; a progress bar shows each step).
   The Town scene opens at the end.
2. Press **Play**. Expected:
   - the island with all buildings and dinos;
   - drag to pan, mouse wheel to zoom; walls fade when zoomed in close;
   - 0 Console errors and 0 warnings.
3. Optional: set the Game view to a portrait phone resolution (e.g. 1080 × 1920) to see the mobile framing.
4. Tell me what to change in the look (colours, sizes, camera, light); all of it is data, not hand edits.

## Phase 1: what was made
- **Assemblies:** `TinyRex` (runtime, `Assets/_Game/Scripts`), `TinyRex.Editor`, and `TinyRex.Tests.EditMode`.
  Game code lives in its own assembly so the tests can reference it.
- **Core**
  - `GameRoot`: the only service locator. Lives in the Boot scene, `DontDestroyOnLoad`.
    - Creates the services, loads the save, measures offline time.
    - Autosaves every 30 s and also saves on pause and quit.
  - `EventBus`: typed struct events, no allocations on publish.
  - `TimeService` + `ITimeSource`:
    - negative time is never credited;
    - the save keeps the latest time ever seen, so moving the clock back and then forward earns nothing twice;
    - moving the clock forward is limited by the offline cap.
  - Save system:
    - `SaveData`: versioned, JsonUtility.
    - `SaveMigrator`: step-by-step JSON upgrades v1 → v2 → …
    - `SaveService`: a corrupt save is backed up as `.corrupt.json` and a new game starts, so the game never crashes on a bad save.
    - `FileSaveStorage`: `persistentDataPath`, writes atomically through a temp file and keeps a `.bak` copy.
    - `PlayerPrefsSaveStorage`: used for WebGL.
    - `SaveConfig` ScriptableObject.
- **Economy**
  - `BigNumber`:
    - mantissa + exponent, serializable, all arithmetic and comparison operators, `Pow`, `Log10`;
    - no overflow even past 1e308.
  - `BigNumberFormat`:
    - 999 · 1.23K · 12.3K · 4.8M · 3.1B · 7.5T · 1aa · 2.5ab … zz, then scientific notation;
    - truncated, never rounded up.
  - `EconomyMath`:
    - `cost = base × 1.15^level`;
    - geometric bulk cost (×10, ×100);
    - `MaxAffordable` for the MAX button;
    - `income = base × level × (1 + 0.1 × staff) × milestones × global`;
    - stacked milestones.
  - `OfflineEarnings`: capped; reports seconds away and seconds credited.
  - `Wallet`: coins, gems and eggs; lifetime coins; `CurrencyChanged` events.
  - `EconomyConfig` ScriptableObject holds every tunable number:
    - growth, max level, milestones 25/50/100 ×2, staff bonus;
    - offline cap 2 h / max 8 h, ad ×2;
    - boost ×2 for 4 min.
- **One editor button: Tiny Rex → Update Project.** It does everything and is safe to run any time:
  - creates the folder structure;
  - deletes the template content (`Assets/Welcome`, `SampleScene`);
  - sets the Player Settings: Plunkiva Studio / Tiny Rex / `com.plunkivastudio.tinyrex` / Portrait;
  - creates `EconomyConfig` and `SaveConfig` only if missing (your tuning is kept);
  - regenerates `Scenes/Boot.unity` with GameRoot wired, puts it first in the build list, then re-opens it to verify
    the wiring.
  Later phases add their steps to this same button.
- **Packages:**
  - Core Kit linked (`file:D:/Plunkiva Studio/CoreKit`).
  - Removed template packages: tutorial framework, Visual Scripting, Collab, 2D animation, Aseprite, PSD importer, SpriteShape, Tilemap, Tilemap Extras, 2D tooling.
- **Tests (EditMode):**
  - BigNumber: maths, comparison, overflow, formatting, JSON round-trip;
  - economy formulas, bulk cost and MaxAffordable against brute force;
  - offline earnings, TimeService, EventBus, Wallet;
  - save round-trip, corrupt save, reset, migration.

## Phase 1: what to do in Unity
1. Open the project. Packages re-resolve: the Core Kit is added and the template packages are removed.
   - You may see "missing script" warnings for `Assets/Welcome` until step 2 deletes it.
2. **Tiny Rex → Update Project.** The Console says "Tiny Rex: project updated" and the Boot scene is open.
3. **Window → General → Test Runner → EditMode → Run All.** Expected: all green.
4. Press Play. Expected:
   - 0 Console errors and 0 warnings;
   - after stopping, `tinyrex_save.json` exists in `Application.persistentDataPath`
     (`%USERPROFILE%\AppData\LocalLow\Plunkiva Studio\Tiny Rex\`).
5. Commit the `.meta` files Unity generated for the new scripts and folders.

## Decisions
- 2026-12-08 · **Phase 1 is independent of the art choice.** The prompt asks for 3D low-poly + toon shader; the
  studio's earlier games used 2D procedural sprites. Phase 2 follows the prompt (3D URP); the Universal 2D template's
  2D renderer will be swapped for a Universal (3D) renderer then.
- 2026-12-08 · **Core Kit is linked** (studio rule: kit first). Phase 1 doesn't need it yet. Later phases use the
  kit's `PrefabPool`, `AudioManager`, `Haptics`, `AdsManager` and `StoreService` instead of writing new ones, so
  there is no separate `Pooling` folder.
- 2026-12-08 · **Save format:** JSON file in `persistentDataPath` (as the prompt asks), PlayerPrefs on WebGL. The
  kit's `SaveSystem` (PlayerPrefs only) is not used for the main save, because the file gives atomic writes and backups.
- 2026-12-08 · **BigNumber uses a `long` exponent** and 3-significant-digit display, truncated so the player never
  sees "1K" while holding 999.6. After "T" come two-letter suffixes aa…zz, then scientific notation.
- 2026-12-08 · **EconomyConfig stores floats** (Unity's `[Min]` only supports float/int). They are converted to
  exact doubles (1.15f → 1.15) before any maths.
- 2026-12-08 · **Package id `com.plunkivastudio.tinyrex`:** it can never change after the first Google Play
  upload, so confirm the final name before that.
- 2026-12-08 · **Phase 2 packages** (Cinemachine, ProBuilder, AI Navigation) are added in phase 2, with versions
  picked by the Package Manager for this Unity version rather than guessed.

- 2026-12-08 · **One menu button** (Tiny Rex → Update Project) instead of several build buttons, at the owner's
  request. Every phase extends it.
- 2026-12-08 · **Fixed:** GameRoot logged "assign Economy Config and Save Config". The builder created the configs
  before opening a new scene, and opening a scene unloads unreferenced assets, so the slots were saved empty. The
  builder now creates the scene first, loads the assets afterwards, and verifies the saved scene.

- 2026-12-08 · **Toon shader is hand-written HLSL, not Shader Graph.** A Shader Graph file can't be authored reliably
  outside the Editor; HLSL is reviewable in diffs and gives the same features (bands, tinted shadows, rim, outline,
  wall fade).
- 2026-12-08 · **No Cinemachine yet.** A small custom controller covers pan, zoom, inertia and bounds without a
  dependency; `FocusOn()` covers the building focus. Cinemachine can still be added in phase 5 if the focus
  blends need it.
- 2026-12-08 · **Pinch reads the Input System directly**; everything else uses the kit's `InputHelper` (which has no
  multi-touch).
- 2026-12-08 · **Placeholder dinos already in phase 2** (static spots with breathing / blinking / sleeping), so the
  town looks alive now. Phase 3 replaces the fixed spots with NavMesh agents and needs.
- 2026-12-08 · **Ambient light comes from palette globals**, not Unity's ambient probe, which would need baked
  lighting to update. This keeps the look identical in the Editor and in builds.

- 2026-12-08 · **Fixed: colours too bright / washed out.**
  - Cause 1: the project renders in Linear colour space, where vertex colours (all procedural art) are not
    converted from sRGB, so every colour came out lighter. The ambient globals had the same problem.
  - Cause 2: sun 1.15 + ambient + rim pushed lit surfaces past white, and bloom (threshold 0.95) made everything glow.
  - Fix: the shader converts vertex colours sRGB → linear; ambient is passed in linear and now only fills the
    shadow side; sun 1.0; rim 0.12; bloom threshold 1.05 (only eggs and lava glow); exposure −0.05.

- 2026-12-08 · **Dinos walk on a road graph, not NavMesh.** The town is a straight road grid with one doorway
  per building, so a tiny planner (`TownPaths`, tested) is enough. It avoids the AI Navigation package and
  per-frame NavMesh agents on phones.
- 2026-12-08 · **UI is built in code at runtime** from the `UISkin` asset (sprites generated by Update Project).
  Look and colours stay data; there are no hand-wired scene references to break.
- 2026-12-08 · **Coins pile up on buildings until tapped** (capped at 20 cycles); managers collect automatically and
  are the only source of offline income. This is the classic idle "manager" loop, and it gives tapping a purpose.
- 2026-12-08 · **Workers don't get hungry or sleepy**, so the job board stays simple; needs matter for growing up.
- 2026-12-08 · **Built-in font for now**; the game's own font comes in the store / polish phase.

## Still to do (next)
- Visual building upgrades at levels 10/25/50/100 (new props appear).
- Music loop; final font; welcome-back popup when returning from background (now only at launch).
- Real providers: AdMob + Unity IAP (Android) and CrazyGames (web) behind the kit interfaces; interstitial pacing.
- Balancing pass with a play log; Android build settings, profiling on a mid-range phone.

## Known issues / notes
- The Unity project folder is still named `Ghost Hotel Tycoon`. Rename it when convenient
  (close Unity first; the Core Kit path is absolute, so nothing breaks).
- The studio docs in `D:\Plunkiva Studio\Projects\09-GhostHotel\` still describe the ghost-hotel design. They were
  left untouched on request and should be updated or renamed once the game is confirmed.
- Name check (2026-12-08): no game called "Tiny Rex: Dino Town" was found. A small itch.io virtual-pet game called
  "Dino Town" exists, so check the stores again before publishing.
