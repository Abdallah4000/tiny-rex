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

## Core Kit 0.13.0: Set Up New Game (2026-12-12)
- Kit menu Tools → Plunkiva → Set Up New Game (offered on a new project's first open): `Assets/_Game` folders,
  platform scripts + PlatformConfig, legal pages written into the studio legal site and **pushed** (git, Cloudflare
  publishes), links filled into the PlatformConfig. Legal Pages window: **Write + publish online**. Tiny Rex already
  has its config, so it isn't asked.

## One legal site for every game + Core Kit 0.12.0 (2026-12-12)
- Repo github.com/Abdallah4000/Plunkiva-Studio-p-p (clone: `D:\studio projects\Plunkiva-Studio-p-p`), Cloudflare
  Pages: `/` lists the games, `/tinyrex/privacy-policy/`, `/tinyrex/terms-of-service/`. `StoreArt/legal` removed.
- Kit Legal Pages → **Write to the studio legal site** adds a game folder and rebuilds the front page.
- Hosted at https://plunkiva-studio-p-p.pages.dev (all 4 pages checked: 200). TinyRexAdsConfig has
  `/tinyrex/privacy-policy/` + `/tinyrex/terms-of-service/` (AdsConfig defaults to them too); kit
  `StudioInfo.LegalSiteUrl` set, so new games get their addresses from the Legal Pages window by themselves.

## Core Kit 0.11.0: Plunkiva Studio intro + Tiny Rex's general parts moved to the kit (2026-12-12)
- **Studio intro** (kit `StudioSplash`, design A "warm cream", picked from 3 renders): bird pops in, "Plunkiva STUDIO"
  fades up, ~2.1 s, tap skips. Plays by itself at app start in every game; the town loads behind it, then the Tiny
  Rex loading screen shows its usual 2.2 s (its timer waits for the intro).
- Moved into the kit (Tiny Rex now uses them): loading screen (`UILoadingScreen`, tips stay in BootLoader), town
  camera (`IsoCamera`; `IsoCameraController` only adds the wall fade), `UISafeArea` / `UIAdaptiveScaler` /
  `ScreenAreaBetween` (ScreenFit.cs removed), `PrivacyOptions`, `PlatformConfig` (`AdsConfig` derives, same fields:
  the asset keeps its values), `SaveFile` (FileSaveStorage uses it), store builds (`StoreBuilds`; Tiny Rex → Build
  menus unchanged). New games also get Tools → Plunkiva → Add Platform Scripts (the AdMob / IAP / CrazyGames providers).
- Compile check: kit + game + platform + tests together, 0 errors.

## Core Kit 0.10.0: StudioInfo + Legal Pages (2026-12-12)
- Kit (studio repo + embedded copy) gained `StudioInfo.ContactEmail` = plunkivastudio@gmail.com and the editor window
  **Tools → Plunkiva → Legal Pages**, which writes `Legal/privacy-policy/index.html` + `Legal/terms-of-service/index.html`
  for any game. Tiny Rex keeps its hand-checked pages in `StoreArt/legal/` (same text, same structure).

## Camera: whole-town zoom-out, room framing on every device (2026-12-12)
- **Zoom out to the whole town:** the zoom-out limit is no longer a fixed 15. TownView gives the camera the box of
  the reached town (`SetTownArea`); the player can zoom out until all of it fits in 94 % × 70 % of the screen
  (room for the top bars and bottom buttons), never past 45. It follows the screen shape. The camera steps back on
  far zooms so near ground isn't clipped.
- **Room above a window:** the old framing guessed (fixed 1920 canvas, 13 % top bars, 5.3-unit room). It now
  measures: `UIRoot.ScreenAbovePanel(windowTop)` gives the real pixel area between the quest bar and the window's
  top (canvas scale, notch, gesture bar), `BuildingView.RoomBounds` gives the room's real box (walls and things),
  and `IsoCameraController.FrameInScreenRect` picks the zoom and aim that fit all of it there. Tapping an item
  leans the view towards it only as far as the room still fits. Closest window zoom is 11.5 (walls stay solid).

## New repo: github.com/Abdallah4000/tiny-rex (2026-12-12)
- Moved from the old `Ghost-Hotel-Tycoon` repo; `tiny-rex/phase-1` merged into `main`.
- Self-contained: Core Kit 0.9.0 is now an embedded package (`Packages/com.plunkiva.corekit`, copied from the
  Plunkiva-Studio repo, commit 9142d68) instead of `file:D:/Plunkiva Studio/CoreKit`; the font tool no longer
  falls back to Mochiplop's node_modules.
- Generated folders (meshes, materials, UI sprites, rendering, data, prefabs, resources, scenes, generated audio)
  are ignored: Tiny Rex → Update Project rebuilds them on a fresh clone. See CLAUDE.md → Repo.

## Publish prep: screen fit, loading screen, legal, store art (2026-12-11)
- **UI fits every phone:** `UI/ScreenFit.cs`. `AdaptiveCanvasScaler` matches the width on phones taller than 9:16 (the
  layout always has its 1080 width; extra height is free space) and the height on wider screens (tablets). The old fixed
  0.5 match shrank the width on tall phones: top bar items overlapped, sheets went past the sides. `SafeArea` keeps
  content clear of notches and rounded corners: HUD layer, `UIRoot.TopSafeLayer` (toast, notice, quest-bar news),
  `Panel.SafeRoot` (cards), full-screen pages' header + body (the paper and the header band still reach the edges),
  the hatch scene. TopLayer stays full screen (the pointer works in canvas coordinates).
- **Loading screen** (`UI/LoadingScreen.cs`, started by `BootLoader`): key art filling any screen shape, logo pops in
  and floats, parchment bar with a green fill and a rex hopping on its tip, percentage, rotating tips, studio + version.
  Loads the Town async, at least 2.2 s, finishes after the town's first frames, then fades. Unity splash off.
- **Art from code** (`Tools/StoreArt/storeart.js`, composed from the game's renders + font): Art/Loading (background,
  logo, bar pieces, wired by `StoreAssetsSetup` in Update Project), Art/Icon (1024 icon + Android adaptive layers, set in
  Player Settings unless you have your own icon), StoreArt/GooglePlay (icon 512, feature graphic, 5 framed
  screenshots). F12 in Play mode saves real captures to StoreArt/raw (`StoreScreenshotKey`), which the script frames.
- **Legal:** `StoreArt/legal/privacy-policy/index.html` + `terms-of-service/index.html` (2026-12-12: one `index.html`
  per folder for Cloudflare Pages, projects `tiny-rex-privacy-policy` / `tiny-rex-terms`; contact
  plunkivastudio@gmail.com; `TinyRexAdsConfig` defaults to those URLs and that e-mail). Settings: Privacy policy, Terms of service, and "Privacy choices (ads)" (Google UMP form, only
  where required; `Core/PrivacyOptions`, set by the AdMob provider). Settings link rows now flow without gaps.
- **Owner steps:** PUBLISHING.md (hosting, AdMob, IAP, build, Play Console forms, 12-tester closed test, store text).
- **Round 2 (owner: logo and screenshots not catchy enough):** Tools/StoreArt has its own npm setup (resvg + opentype.js)
  and two display fonts (Luckiest Guy, Apache 2.0; Lilita One, OFL; licences in fonts/). `logo.js`: letters as real
  outlines with bounce/tilt, 3D extrusion, ink outline, glossy rim, dino spots and back plates; 3 options rendered
  (StoreArt/logo/LogoOptions.png: A Dino Skin, B Hatch!, C Town Badge), waiting for the owner's pick.
  `shots.js`: full-screen real captures with big 3D captions and a hero dino (town, hatch, bedroom, cafe, wardrobe).
  Unity **Tiny Rex → Store Shots** (`Editor/StoreShots.cs`): 2048 px hero renders (`DinoPortraits.RenderFile`), a
  showcase town grown with the game's own rules (save backed up / restored), sleepy nursery, camera framing
  (`IsoCameraController.StudioZoom`), 2160×3840 captures with or without the UI into StoreArt/raw.

## Shop art, No Ads button, dino clothes per dino (2026-12-09, not committed yet)
- **No Ads button on the main screen:** brass button on the right above Boost (mirrors Map), new "AD" + red strike
  icon (`UISkin.noAdsIcon`); hidden once bought, and where there's no store or no ads (web / itch.io).
- **New coin and gem icons** (UiArt): chunky gold coin with a dino-footprint emboss and sparkle; faceted blue gem
  with outline, crown band, table and sparkles. Used everywhere the old ones were.
- **Clothes per species (redesign after play-test):** each Wardrobe piece belongs to one species and a slot
  (Head, Face, Body, Ride). Buy it once and every dino of that species wears it; one piece per slot (a second hat
  swaps). Rex: Red Cap, Skateboard (coins), Top Hat (gems). Trike: T-shirt, Flower Crown (coins), Little Bike (gems).
  Long-neck: Glasses, Scarf (coins), Pink Bow (gems). Stego: Woolly Hat (coins), Cool Shades, Toy Car (gems).
  Golden Rex: Hero Cape (gems), Royal Crown (real money). Save: `outfitsOwned` + `outfitsOff` (taken off).
- **DinoOutfit rewrite:** fixed spots per species (measured on the DinoArt sculpts) instead of measuring the mesh,
  which counted the old hat still waiting to be destroyed, so the hat climbed higher on every take-off / put-on.
  Clothes hang under Visual (they breathe with the body); rides stand on the ground and lift the body
  (`DinoIdleVisual.Lift`); riders hop much less when walking. Town hats only show when no hat is worn.
- **Dino card wardrobe (option B "list with switches", picked from 3 mockups):** the card is now a scrolling page;
  under the dino a red ribbon "{Species}'s wardrobe · 1 of 3 worn" (new hanger icon), then one full-width row per
  piece: picture tile, name, slot chip (Hat / Face / Body / Ride), status, and an ON / OFF switch, or the coin / gem
  price button to buy it right there (`WardrobeShop`, shared with the Shop). The job button stays at the bottom.
  Shop: clothes grouped per species; the prices now show (the buttons were made with an empty label, so no text
  existed to put the price in).
- **Pictures:** Update Project renders each piece on its own species (Art/UI/Outfits, `UISkin.outfitPictures`).
- **Two reward offers:** the coin offer (5 min of income, amount grows live) is always on the right (y 640, full ring,
  no countdown); after it's taken it's gone for 60–120 s, then back. The timed offer (gems / egg / boost, old
  behaviour: 45 s countdown, every 2.5–4 min) floats above it (y 800). Both hidden during the tutorial, while a
  window is open, and where there are no ads.
- **Pip's "spin" after a quest (real cause):** every new quest called GuideAgent.GoTo, which always routed him to
  the road and back to the door, even when he already stood there: two quick about-faces right after his dance.
  Now he stays put when he's already at the spot, waits for the dance to end before walking, side-steps facing the
  player on short moves (< 4 units), turns back smoothly on arrival (no snap), and faces the camera's view direction.
- **Prices on every paid button:** the editor's test store gives no prices, so buttons said "Buy". Products now have
  default US prices (`Products.DefaultPrice`, outfits' `Price`) shown whenever the store has none; on a phone the
  store's local price is used.
- **Clothes are mostly real money now:** 3 coin pieces stay so players can try clothes (Red Cap for Rex, T-shirt for
  Trike, Glasses for Long-neck); the other 11 are non-consumable store products `outfit_{id}` (list + suggested
  prices in MONETIZATION.md). Purchases grants any of them by product id (a restore never puts a taken-off piece back
  on). No gem-priced clothes any more. Starter pack now includes the Skateboard instead of the (coin) Red Cap.
- **Dinos no longer get stuck nose to nose:** KeepApart pushed walkers straight back along their own path, which
  cancelled the walk when two met head-on. Walkers now keep to their right around anyone in front of them, and a
  walker that makes no progress for 1.2 s side-steps to the right for a moment (DinoAgent.Walk).
- **Free gift egg every 48 hours** (`DinoConfig.giftEggHours`, `SaveData.lastGiftEggUtcTicks`, shared by all towns):
  the hatch screen shows "Free egg in 47:59:12" under the egg count; when ready it turns into a pulsing green
  "Free egg! Tap to take it" button. The first one comes 48 h after the first launch. Rule in DinoLife
  (GiftEggSecondsLeft / TryClaimGiftEgg), tested. The Hatch! button is now green (was purple on the purple sky).
- **Room milestone decorations fixed:** trim, bunting, fairy lights were placed 0.22 into the back walls (walls are
  0.3 thick + a 0.07 cap overhang), so they only showed when the walls faded. They now hang 0.08 in front of the
  inner faces, under the cap. Their material is never the fading-wall one (it was sometimes picked as the source and
  drew see-through after the room); DinoOutfit caches colour copies per source material and forces them solid.
  Decorations also get the town's colour mood.
- **Fixes:** Pip's spin dance is gone (now a springy pogo), the flip jump is now a plain big jump (no somersault),
  the wiggle no longer turns; the "tap the quest bar if
  stuck" tip is said once; room views (upgrade zoom) aren't pushed back by the
  camera's pan limits any more (they aimed at the wrong room near the edges), the view eases back in afterwards.

## Corners HUD (design C) (2026-12-09, not committed yet)
- **Design A (Cozy Wood) was built first, then the owner switched to C.** A's first version crashed the HUD
  (Boost caption looked up at the wrong path → NullReference in HudPanel, then every frame in UIRoot.Update).
- New art (UiArt): `BrassButton` (brass rim, cream face) and `WoodSlot`; skin fields `brassButton`, `slot`.
  `Ui.BrassBtn` makes a round brass button.
- **HudPanel (Corners):** top-left brass level badge (green progress ring, dino, "Lv N" tag) with population
  under it; dark see-through capsules (`HudPanel.Smoke`) for coins (+rate) and gems (+ green plus) with big icons
  hanging off the left; dark gear top-right; Goals and Boost brass buttons on the right; bottom corners big round
  Shop (orange) and Town (green), smaller cream Dinos and Jobs, a big purple Hatch in the middle with a glow.
- **Quest bubble** (QuestHud): Pip's brass portrait on the left at `HudPanel.QuestTop` + dark capsule with goal,
  thin bar, progress and reward chip. Turns green when complete. `QuestHud.Flash` shows news inside it (lifted over
  open windows for 2.6 s, picture in the bubble); `UIRoot.Announce` uses it for items bought/upgraded and managers
  hired, falling back to the normal notice (moved up above the bottom-right buttons).
- **Play-test fixes:** population moved into the top line (coins · population · gems, icons inside the capsules);
  quest bubble, Goals and Boost moved up (no gap). Coin and building icons now really shrink when zooming out: they
  were Buttons with UIPressSquish, which resets localScale every frame, so the zoom scale goes on a holder parent.
  Dino list portraits show the whole dino (were zoomed 1.35× on the belly). Hatch screen: egg count + town room on
  a card under the title, bigger egg, bigger "Chances" chips, brass close.
- **Next round:** quest capsule sits right under the top line beside the level badge (`QuestTop` 128, compact);
  population is two halves (egg + babies | dino + grown-ups, big numbers, tiny words); Goals (above Shop) and Boost
  (above Town) moved to the bottom corners; notice card moved up to y 480. Pip's speech box shows Pip full body:
  `skin.guideFull` is rendered from the 3D guide prefab by UiArt (DinoPortraits.OfObject → Art/UI/Dinos/GuideFull.png).
- **Round 4:** one top line (small brass level disc "Lv/N" · coins 300 · population 250 · gems 224 · gear), new
  `skin.baby` icon (baby dino peeking from a cracked egg), quest capsule full width right under it. Toast rises from
  the bottom (`UIRoot.ToastY` 330) and sinks back. Jobs cards: buttons 40 from the edge, workplace picture moved
  beside the need icon. Page look (fossil-sketch backgrounds + slimmer titles): 3 options rendered
  (scratchpad pages/out/PageOptions.png), waiting for the owner's pick.
- **Round 5 (owner picked page look B "Museum Label"):** new art `FossilTile` (tileable fossil sketches),
  `FossilSkeleton` (faint skeleton at the page bottom), `TitleBone`. `Panel.MakeScreen`: slim parchment title band
  (`HeaderHeight` 118, brass bolts, brown rule), title centred between two bones (HorizontalLayoutGroup sized to the
  title), brass close; body starts right under it. Shop gems moved into the band (`ScreenHeader`). Section titles 60.
  Pip's speech box films the live 3D Pip (ModelStage slot 2, `TownView.GuidePrefab`): behind the box's left end,
  turned to look at the text, pops up on open, sways, bounces with squash while talking. Quest capsule is solid
  parchment with ink text. Notices rise from the bottom (centred, `NoticeY` 460) with a brass picture disc that pops.
- **Round 6 (UI milestone):** fossil sketches fainter (`Panel.FossilAlpha` 0.08, skeleton 0.09) and also inside
  pop-up windows (MakeCard). Lists use `Ui.RowCard` (new flat `RowCard` sprite: one thin edge) and rounded-square
  portrait tiles (no rings). Town floaters (+coins, need icons) are skipped while a window is open. Building badges
  over rooms switched off (`WorldBubbles.ShowBuildingBadges`); upgrades go room tap → room window → "Building";
  Pip's pointer follows that path (`RoomPanel.UpgradeBuildingButton`). Pip's model has a happy open-mouth smile;
  in the speech box he stands on the box's corner facing the player, hops at each new line, rocks while talking.
- **10 towns (instead of an endless town):** `TownDefinition` + `TownAtlas` (Data/Towns, written by
  GameDataBuilder.BuildTowns once per asset): name, tagline, colour, world tint (MaterialPropertyBlock `_BaseColor` on
  every non-dino MeshRenderer), building renames (14 ids), cost/income scale, dino outfit (`DinoOutfit`: hat/crown/
  bow… from primitives with the dino's toon material, placed on the highest vertices). The scene stays one Town scene;
  TownView makes a runtime catalog copy per town (`TownAtlas.RuntimeCatalog`) and a quest chain for towns 2–10
  (`TownQuests.Build`). Save: active town in the normal fields, others in `SaveData.towns` (`TownSnapshot`);
  `TownTravel` (tested) swaps them; gems/eggs/boost/settings shared. The next town opens when every place of this
  town is open (coming-soon plots don't count); Pip announces it once (`townAnnounced`) and points at the Map.
  UI: Map page (`MapPanel`), level badge → `TownInfoPanel` (this town, places bar, next town), "Town" list renamed
  "Rooms", brass Map button above Goals (new `DockMap` icon). Only the active town runs (other towns don't earn).
- **Also:** building window bar = progress to the next ×2 milestone (slides on upgrade) instead of the income cycle;
  zoom-out capped at 15 (`IsoCameraController.ZoomOutCap`); dino rows taller; ProjectSettings names → Tiny Rex Dino Town.
- **Round 8:** waiting lines: when every visitor spot of a building is taken, a dino joins its line outside the door
  (`TownView.MaxQueue` 3, `TownLayout.QueueSpot`, DinoAgent `Waiting`, patience 25 s); a freed spot or a newly bought
  item lets the first in line in (`ServeQueue`); a full line → the dino tries its next-most-urgent need. No coming-soon
  places any more (museum → school design, hot springs → mud spa); 9 new places (napnook, bakery, library, theatre,
  picnic, gym, pool, musichall, observatory) fill the 25 plots; `TownDefinition.placeCount` = 16 + town index, so every
  town has one more place than the one before (absent plots stay wild, untappable). Town atlas moved to
  `Resources/TownAtlas` (TownView falls back to it if the scene slot is empty: that's why the Map was empty).
  Pip in the speech box is a drawn puppet (UiArt.PipPuppet: body, head+hat, arm, eyes open/closed, mouth closed/open):
  blinks, mouth flaps while typing, waves hello, head tilts, hops at each line.
- **Round 9:** pointer scrolls its list to the target once (`Ui.ScrollIntoView`) and hides the hand while the target
  is scrolled out of sight (`Ui.VisibleInScroll`). Pip rises from the bottom-left corner in front of a low speech box;
  no hello wave. Real names instead of "???" (Map, Rooms). The next town is bought with coins once every place is
  open (`TownView.NextTownCost` = TownDefinition.openCost or 5 × this town's dearest place; `BuyNextTown`; Map "Open"
  button; Pip announces it once). Tutorial (chain v8) = the basics only, all steps free and guided (hatch, collect,
  upgrade, room item, level 10, manager, open Café, hatch, Café 5, town level 3, Playground); then Pip explains Jobs,
  Goals, Rooms and the Map, and the quest bar goes away. Towns 2–10: a short free welcome (upgrade home to 5, open the
  next place). Hatch screen: detailed nest (outline, woven twigs, leaves, feather), reveal = shockwave ring + zoom
  punch, name/rarity/info arrive one by one on a soft card, smaller dino.
- **Round 10:** tutorial (chain v9) = 6 different basics, all free: hatch, collect, upgrade to 10, hire manager,
  buy a bed, open the Café. After it quests never stop: `TownQuests.WithEndless` appends quests made from the town's
  places (open → level 10 → room things → manager, then levels 25/50/100; dino quests mixed in; steps the tutorial
  covered are skipped). They start quietly (no flight/talk); tapping the quest bar flies there, Pip explains, and the
  hand leads for 40 s. No notice pop-ups: news goes to the quest bar flash (`UIRoot.ShowNoticeCards` off); goal claims
  celebrate on the goal card ("Goal complete!", green, reward bounces). Speech box full screen width; Pip's arms rest
  (no waving). Hatch reveal texts moved under the nest, buttons lower.
- **Round 11:** "Unknown item" fixed: the room window kept stale cards from another room (buttons bought by the old
  index); it now always rebuilds on open, hides old cards at once, and an out-of-range buy just redraws. HUD:
  population 276 and gems 262 wide. Speech box: flat parchment band edge to edge, flush with the bottom, brown rule
  on top, no rounded corners; Pip peeks in from the left edge (partly off-screen) and slides in from the side.
  Hatch reveal: cream parchment card with dark text under the nest, dino jumps up out of the nest (stretch/squash,
  then breathes), 12 golden stars burst out and a few keep twinkling around the dino.
- **Round 12:** RoomPanel crash fixed (Open refreshed the old cards before the rebuild → ArgumentOutOfRange, and the
  Playground kept the Nursery's cards): rebuild now happens before Open, Refresh skips stale cards. Every window opens
  scrolled to the top (`Panel.Open`). Room (1060 tall) and building windows are barely dimmed and the camera frames the
  room above them (`TownView.FocusAbovePanel` / `FocusRoomAbovePanel`, zoom 11.5). Tutorial steps done in a window
  close it after 0.6 s and show the place. Every unbuilt place is wild forest; the next ones show their price sign
  over the forest and open the build window when tapped (`TownView.IsReachable`); building one plays
  `BuildingView.Reveal` (thicket sinks, building grows out) and the camera flies there at zoom 14. Milestone upgrade:
  building bounce, dust puff ring (`UIRoot.Dust`), "Income ×2!". HUD population 316 wide. Pip's lines rewritten
  (chain v10). Pip look options rendered (scratchpad pip/out/PipOptions.png), waiting for the owner's pick.
- **Round 13:** owner picked Pip look B: Pip is behind the speech band, half off the left edge, only head and
  shoulders above it; the text uses the whole band (left padding 48). Pip's lines no longer mention buttons that are
  hidden or gone (chain v11 + AutoHelp). Building sites are back: a place stays wild forest until the town reaches its
  unlock level, then the forest clears by itself and the site with the price sign shows; building it pops the
  building up (`Reveal` only sinks a thicket if the plot was still wild). Room-level style options rendered
  (scratchpad rooms/out/RoomLevelOptions.png), waiting for the owner's pick.
- **Round 14:** rooms grow with their ×2 milestones (owner: mix of A + B): `BuildingView.SetTier` (tier =
  `TownModel.MilestonesReached`, max 2): tier 1 warmer walls (wall item looks tinted, with the town tint), gold trim
  and bunting along the two back walls; tier 2 bluer walls, fairy lights and two balloons. Shapes via
  `DinoOutfit.Shape/PlainMaterial` (the room's own toon material). Tutorial tour (chain v12, new `QuestGoal.OpenPage`,
  `SaveData.pagesSeen`, `Panel.PageKey/CloseButton`): Pip's hand leads to Dinos, Jobs, Goals, Map (button, then the
  page's close button) and finally to the quest bar ("tap me when you're stuck"). Hand on the coin pile instead of the
  arrow (`UIRoot.CoinBubble`). Manager stands inside the room by the door (was on Pip's spot). Camera flies to a
  building site when its forest clears. Pip moved right (PipX −395).
- **Round 15:** collect-quest hand no longer jumps between the coin and the ground (it waits for the coin pile).
  Upgrade/manager/town-level pointer: room window → its Building button (any room for town level), wrong room or
  building window → its ✕; after the tutorial the hand also shows as soon as the quest's own window is open. Room
  view: zoom 13.5 (walls stay solid; the see-through fade starts at 11) and framed between the top bars (13 %) and the
  window. A building site's forest clearing closes open windows (not the hatch show or Pip) before the camera flies.
- **Round 16:** the coin-hand flicker was `WorldBubbles.CoinOf` returning the holder's first child, which became the
  pointer's own glow (the Highlighter slips it in behind its target) → the target switched every frame; now found by
  name ("Tap"). Price buttons always show the real price (grey when too expensive) instead of "Need X more". Room
  view zoom 15 (the zoom-out cap), top bars 14 %.
- **Round 17:** "Open X" quests whose place still needs a higher town level now use the upgrade path (room window →
  Building → Upgrade, any building), also after the tutorial. Room view aims at the walls' middle (+1.6 up) and the room
  window is 930 tall, so the walls' tops clear the top bars. Room item hologram: tapping a card shows the item's next
  look as a pulsing blue preview in its spot (`BuildingView.Preview/ClearPreview`); cleared on buy, other card, close.
- **Round 18:** MissingReferenceException fixed: UIRoot.OnDestroy skipped unsubscribing when the TownView was already
  destroyed (scene unload), so the old UI kept reacting to bus events (GameRoot's bus lives on); it now keeps its own
  bus reference. `Panel.IsOpen` is null-safe. Window views zoom to fit: `TownView.RoomZoomFor(covered)` (a room is
  about 5.3/zoom of the screen tall) may go past the zoom-out cap via `IsoCameraController.FocusOnView` (the override
  ends when the player pinches/scrolls or the window closes); aim point `RoomAim` = walls' middle (+2.9).
- **Round 19:** dino portraits rendered with more room (zoom 1.32, was 1.08: tails no longer cut). Pip has five
  celebration dances picked at random, never twice in a row (spin hop, side shuffle, flip jump, happy wiggle, cheer;
  `GuideAgent.Dance`). Pip follows the place the hand shows (`GuideAgent.Follow`, from `Tutorial.Point`) and strolls
  to another open place every 14–22 s when nothing has been shown for 20 s.
- **Release milestone (economy, money, builds):**
  - Economy balanced with a simulation (scratch econ/sim.js, greedy best-value player): each place after the Café
    costs 4.5× the one before and opens one town level later (`GameDataBuilder.Prices`, applied once via
    `BuildingCatalog.economyVersion` 2, also to old assets; room item prices follow). A perfect player opens Dino
    Town's 16 places in ~12.5 h (a new place every few minutes at first); before, it was 1.3 h (far too much money).
  - Money: `UI/Monetization.cs` (`Products`, `Purchases` grants + restores, `OfferBubble` reward offers every
    2.5–4 min with a 45 s countdown), interstitials at most every 10 min at a natural break (`UIRoot.TickMoney`,
    `Panel.Close` → `WindowClosed`), No Ads (shop + settings), Restore purchases, more shop items (starter pack,
    10 eggs, x2 2 h, coin mountain, 1200 gems), dino clothes (`Dinos/Wardrobe.cs`, `SaveData.outfitsOwned/outfit`,
    `DinoOutfit.Chosen`, `TownView.WearOutfit`). Web: no store (paid items hidden); itch.io: no ads (offers hidden).
  - Platforms: `Assets/_Game/Platform/` (no asmdef, compiles with the SDKs): `TinyRexPlatform` picks AdMob /
    CrazyGames / none and Unity IAP / none; providers guarded by PLK_ADMOB, PLK_CRAZYGAMES, PLK_UNITY_IAP.
    `Core/AdsConfig` (Resources/TinyRexAdsConfig: AdMob ids, privacy URL, test ads). Builds: `TinyRexBuild`
    (Tiny Rex → Build: Google Play AAB, Android test APK, itch.io ZIP, CrazyGames folder). Owner steps: MONETIZATION.md.
- **Next:** reusable "idle town" brain in CoreKit (owner said yes) + docs, after the towns are play-tested.
- **Dinos keep apart** (DinoAgent.KeepApart): walking/waiting dinos push away from each other (half each) and from
  dinos busy at a spot, gently (max 2.2 u/s), so they slide past instead of crossing through each other.
- **Pointer on buttons:** soft warm glow behind the button (same parent, ignores layout) and the icon hopping, plus
  the glove; no more yellow frame/ripple.
- **Full-screen pages:** wooden header board, title on a parchment plaque with a brass medallion icon, brass close
  button; warmer golden paper with darker edges. Card popups also get the brass close.

## Play-test 7: storybook UI (2026-12-09, not committed yet)
- **Storybook style** (UiArt):
  - Parchment cards: warm paper darkening at the edge, with a fine ink rule inside the border.
  - Parchment pills with an ink outline (top bar, messages). Paper-grain pages.
  - A wooden bar for the dock and the full-screen headers (cream titles with an ink outline).
  - Warm brown ink (#4E3A2E).
  - Full-colour hand-drawn dock icons with brown outlines: bag, dino head, house, bolt, egg, briefcase.
- **Top bar:** slimmer (94 high), parchment pills sized so level · coins · population · gems · settings all fit.
  The population pill uses the dino head icon.
- **Dock:** a wooden bar with cream paper tiles and the new icons; cream captions with an ink outline.
- **Hints in the town:** tapping wild land shows a small parchment bubble where you tapped (`UIRoot.Hint`)
  instead of a message at the top.
- **Dino screen:**
  - A full-screen page with a hero card: the live dino turning in a straw nest on a warm glow, with rarity and
    age chips.
  - Cards for growing up (with time left), the 6 needs, and the job with its earnings. The job button sits at
    the bottom.
- **Dino portraits in lists:** a round frame with a warm ring; the dino is zoomed in and masked.
- **Room window:** always opens scrolled to the top, or to the tapped item, with leftover scrolling stopped, so
  Pip's hand always points at a card you can see.
- **Billboards:** name, price and picture sit in front of the board (no z-fighting). The price starts right of
  the coin. The board moved inward, away from the road-corner planters.
- **Hatch screen:** the egg scene sits a bit lower and slightly smaller, closer to the texts and buttons.

## Play-test 6: warmer look, no fog, clearer town (2026-12-09, not committed yet: owner asked for no git until told)
- **Fog removed:**
  - Places out of reach are **wild land**: a thicket of trees, palms, bushes, rocks and flowers on the plot.
    When the place becomes reachable, the thicket sinks into the ground and the construction site appears.
  - The camera may only roam over the reached part of the town (`IsoCameraController.SetBounds`); max zoom is 22.
  - `FogLayer.cs` and the cloud sprites are no longer used (safe to delete).
- **Warmer, calmer look:**
  - Grade: white balance +14, plum/honey split toning, less saturation and exposure, a warm vignette.
  - Palette: richer greens, sand road, peach sky, warm sun, cream trim.
  - UI: cream cards and pages, plum-brown ink, softer accents.
- **Top bar:** level · coins · **population** (babies / grown-ups) · gems · settings, all fitted to one row.
- **Dock:** chunky rounded-square tiles on a cream dock with a warm rim.
- **Icons:** glyphs on buttons have a soft drop shadow.
- **Building badge:** a bevelled tile in the room's colour with the room's own icon and a dark "Lv X" tag;
  smaller, and higher above the wall.
- **Coin piles** are smaller (town icons scale 10/zoom, 0.38–0.85).
- **Notification cards** slide in from the right, next to the Goals button.
- **Dino taps:** the dino nearest the finger on screen (within ~5% of the screen height) wins over rooms and items.
- **Roads:** dashed centre lines, zebra crossings at every crossing, flower and bush planters at the crossing
  corners.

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
