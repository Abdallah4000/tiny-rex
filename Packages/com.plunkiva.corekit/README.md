# Plunkiva Core Kit — Reference Manual

Reusable, independent Unity scripts for **2D and 3D** games made by Plunkiva Studio.
This manual is written for **humans and AI assistants**. It explains what every script does, how it works
internally, what it needs, every Inspector field, every public method, and the reasons behind the design.

| | |
|---|---|
| Package name | `com.plunkiva.corekit` |
| Version | 0.13.3 (0.13.3: new studio intro "Minimal" (flat navy, white bird eases in, coral line draws, name rises) · 0.13.2: studio intro in navy (white bird + word, coral accents); game legal pages have no link to other games · 0.13.1: Set Up New Game keeps a template game's own ads/store code (`.plunkiva-template.json`, made by `Templates/new-game.js`) · 0.13.0: Tools → Plunkiva → Set Up New Game (folders, platform scripts, PlatformConfig, legal pages published online with the links filled; offered on first open), LegalSite (find / clone / pull / commit + push the legal site) · 0.12.0: Legal Pages write into the studio legal site repo (one Cloudflare Pages site, a folder per game, front page rebuilt), StudioInfo.LegalSiteRepo / LegalSiteUrl · 0.11.0: StudioSplash (studio intro, automatic), UILoadingScreen, IsoCamera (+ fit area, frame a box above a panel), UISafeArea + UIAdaptiveScaler + ScreenAreaBetween, PlatformConfig, PrivacyOptions, SaveFile, InputHelper pinch + wheel · editor StoreBuilds (Google Play / APK / itch / CrazyGames with checks), Add Platform Scripts (AdMob + UMP, Unity IAP, CrazyGames templates) · 0.10.0: StudioInfo (studio name + contact e-mail plunkivastudio@gmail.com), editor Legal Pages (privacy policy + terms as hostable index.html folders) · 0.9.0: Idle RewardTimer, MockStoreProvider.Prices · 0.8.0: Idle BigNumber + BigNumberFormat, UIRoundCorners, UIModelStage · editor SdfSculpt (clay-like smooth meshes), ModelSnapshot (3D → UI sprite) · 0.7.2: UICoinFly, UIDrift · 0.7.1: AudioManager.PlaySound with pitch + Semitones, Juice.HitStop + ZoomPunch, UINumberRoll · 0.7.0: ShockwaveRings, MarchingDots, DangerPulse, Twinkle, DriftLoop · editor PixelCanvas + Sdf (procedural art), BuildUtility (portal ZIP, WebGL settings snapshot) · 0.6.6: no deprecated DEVELOPMENT_BUILD (runtime Debug.isDebugBuild) · 0.6.5: UnavailableAdsProvider · 0.6.4: serve script runs its own folder + auto-copied into WebGL builds · 0.6.3: Tools~/serve-webgl local test server · 0.6.2: visible mock purchase sheet · 0.6.1: visible mock ads in Editor/dev builds, AdsManager.IsShowing · 0.6: GameManager.Revive, AdPacing retry ads · 0.5: AspectFrame · 0.4: UI motion/popup scripts, StoreService, AdPacing, GameManager.UseLevelSaveKey) |
| Namespace | `Plunkiva.Core` (add `using Plunkiva.Core;` to your scripts) |
| Unity | 2021.3 LTS or newer (tested design targets 2022 LTS and Unity 6) |
| Location | `D:\Plunkiva Studio\CoreKit` |

**Quick links:** [Kit scripts](Runtime/) · [Editor drawers](Editor/) · [package.json](package.json) ·
[Rules for changing the kit](CLAUDE.md) · [Studio guide, roadmap and playbook](../README.md)

---

## Table of contents
1. [Design rules (why the kit looks like this)](#1-design-rules)
2. [Install and requirements](#2-install-and-requirements)
3. [Quick start recipes (2D and 3D)](#3-quick-start-recipes)
4. [Script reference](#4-script-reference)
   - Game flow: [GameManager](#gamemanager) · [SceneLoader](#sceneloader)
   - Global services: [AudioManager](#audiomanager) · [AdsManager](#adsmanager) · [Haptics](#haptics) · [Juice](#juice)
   - Feedback: [FeedbackPlayer](#feedbackplayer)
   - Movement & camera: [Mover2D](#mover2d) · [Mover3D](#mover3d) · [CameraFollow](#camerafollow)
   - Gameplay: [TriggerEvents](#triggerevents) · [Health](#health) · [DamageOnTouch](#damageontouch) · [Spawner](#spawner) · [PrefabPool](#prefabpool) · [Rotator](#rotator) · [AutoDestroy](#autodestroy)
   - Helpers: [InputHelper](#inputhelper) · [UIHelper](#uihelper) · [SaveSystem](#savesystem) · [Singleton](#singleton) · [Attributes & Editor drawers](#attributes--editor-drawers)
   - Screens (0.5): [AspectFrame](#aspectframe)
   - UI polish (0.4): [UIPressSquish · UIPopIn · UIBob · UIHop](#ui-motion) · [UIRain](#uirain) · [UIPopup](#uipopup) · [ScreenFader](#screenfader) · [UICoinsLabel · UILevelLabel · UIRandomText · UIOneShotButton](#small-ui-helpers) · [CoverCamera](#covercamera)
   - Money (0.4): [StoreService](#storeservice) · [AdPacing](#adpacing)
   - Game feel (0.7): [ShockwaveRings · MarchingDots · DangerPulse · Twinkle · DriftLoop](#game-feel-2d-world)
   - Editor tools (0.7): [PixelCanvas + Sdf](#editor-procedural-art-pixelcanvas--sdf) · [BuildUtility](#editor-buildutility-store-builds) · [serve-webgl](#tools-serve-webgl-test-a-webgl-build-on-pc-and-phone)
5. [Saved data (PlayerPrefs keys)](#5-saved-data)
6. [Lifetime, execution order and scene loading](#6-lifetime-execution-order-and-scene-loading)
7. [Adding a real ad SDK](#7-adding-a-real-ad-sdk)
8. [Troubleshooting](#8-troubleshooting)
9. [Guide for AI assistants](#9-guide-for-ai-assistants)

---

## 1. Design rules

These rules apply to every script. Keep them when you change or extend the kit.

1. **Nothing is hard-coded.** Every number, key, tag, scene, save key, sound, prefab and UI element is an
   Inspector field with a sensible default. You change behaviour by editing fields, not code.
2. **No typing names.** Tags and scenes are chosen from dropdowns (`[TagSelector]`, `[SceneSelector]`),
   so a typo cannot cause a "Tag is not defined" error or a scene that fails to load.
3. **Every reference is optional.** An empty slot (sound, panel, text, button, effect) is skipped silently.
   Nothing throws a `NullReferenceException` because a slot is empty.
4. **One script = one job.** Scripts do not require each other to be set up. A few call each other internally
   (for example `TriggerEvents` can call `GameManager`), but if the other one is missing they log a clear warning
   and continue.
5. **2D and 3D.** Each script handles both physics systems, or there is a clear 2D/3D pair (`Mover2D`/`Mover3D`).
6. **No-code first, code second.** Common cases work from the Inspector only (built-in actions, auto-wired buttons).
   Everything is also callable from code and from UnityEvents.
7. **Any Unity setup works.** The kit compiles with the old Input Manager, the new Input System, or both, with or
   without TextMeshPro, and with Unity 2021–Unity 6 physics APIs. Optional features turn on automatically when the
   matching package exists (see [§2](#2-install-and-requirements)).
8. **Global services create themselves.** `AudioManager`, `AdsManager`, `Haptics` and `Juice` work with zero setup.
   Place one in a scene only when you want to change its settings.

---

## 2. Install and requirements

### Install into a project
Unity → **Window → Package Manager → `+` → Add package from disk…** → select
`D:\Plunkiva Studio\CoreKit\package.json`.

The package is linked, not copied. Improving the kit improves every game that uses it.
To freeze a game on a specific kit version, copy the `CoreKit` folder into that project's `Packages/` folder instead.

### What is required
| Requirement | Why |
|---|---|
| Unity 2021.3+ | Uses `UnityEvent<T>` serialization and C# 8/9 features |
| Nothing else | All other packages are optional |

### Optional packages (detected automatically)
The kit's assembly definition (`CoreKit/Runtime/Plunkiva.Core.asmdef`) uses **version defines**. When a package exists,
a compile symbol turns on and the related feature becomes available. If it does not exist, the feature is simply
compiled out — no errors.

| Package | Symbol | Enables |
|---|---|---|
| `com.unity.ugui` (Unity UI, in every default template) | `PLK_UGUI` | Button slots (auto-wired buttons), Slider/Image health bars, legacy `Text`, `InputHelper.IsPointerOverUI()` |
| `com.unity.textmeshpro` **or** `com.unity.ugui` 2.0+ (Unity 6) | `PLK_TMP` | Writing to TextMeshPro texts |
| `com.unity.inputsystem` + Player Settings → *Active Input Handling* = Input System | `ENABLE_INPUT_SYSTEM` (Unity's own) | New Input System backend for `InputHelper` |

If *Active Input Handling* is **Both**, the old Input Manager backend is used (it supports touch-as-mouse on every platform).

### Folder layout
```
CoreKit/
├── README.md                     ← this manual
├── CLAUDE.md                     ← rules for changing the kit
├── package.json                  ← package name + version
├── Runtime/                      ← all game scripts (assembly: Plunkiva.Core)
│   └── Plunkiva.Core.asmdef
├── Editor/                       ← editor only (assembly: Plunkiva.Core.Editor): Inspector drawers, build helpers
│   ├── Plunkiva.Core.Editor.asmdef
│   └── ProceduralArt/            ← PixelCanvas + Sdf: draw placeholder art in code
└── Tools~/                       ← serve-webgl scripts (ignored by Unity)
```
Games live next to the kit in `../Projects/NN-Name/`. How to start one: [studio guide](../README.md#starting-a-new-game).

---

## 3. Quick start recipes

### Every game: the UI loop (2 minutes)
1. Create a Canvas with five panels: *Menu*, *Playing (HUD)*, *Pause*, *Win*, *Lose*.
2. Create an empty GameObject `GameManager` → add **GameManager**.
3. Drag the panels into the *Panels* slots.
4. Drag your buttons into the *Buttons* arrays (Play, Pause, Resume, Restart, Next Level…). They are connected
   automatically, and you don't touch OnClick.
5. Drag your level and coin text objects into *Level Text* / *Coins Text*. TextMeshPro and legacy Text both work.
6. Optional: assign *Music*, *Button Click Sound*, *Win Sound*, *Lose Sound*.

### 2D platformer
1. Player: Sprite + **Rigidbody2D** + **BoxCollider2D** (or Capsule) + **Mover2D** (mode *Platformer*) + **Health**
   (tick *Lose Game On Death*). Set its tag to `Player`.
2. Ground: Sprite + BoxCollider2D.
3. Main Camera: **CameraFollow** → Target = Player.
4. Finish flag: BoxCollider2D (*Is Trigger*) + **TriggerEvents** → Required Tag `Player`, Action `WinLevel`.
5. Spikes: BoxCollider2D + **DamageOnTouch** (Target Tag `Player`).
6. Coin: CircleCollider2D (*Is Trigger*) + **TriggerEvents** → Action `AddCoins`, Amount 1, *Destroy Self*,
   Enter Sound = coin clip. Add **Rotator** to make it spin.

### 3D runner / arena
1. Player: Capsule + **Rigidbody** + **Mover3D** + **Health** (*Lose Game On Death*), tag `Player`.
2. Camera: **CameraFollow** → Target = Player (place the camera behind/above the player in the editor; the offset is kept).
3. Enemies: **Spawner** with enemy prefabs. Each enemy prefab gets a collider + **DamageOnTouch**.
4. Goal zone: Box Collider (*Is Trigger*) + **TriggerEvents** → Action `WinLevel`.

### Tap / puzzle game (no character)
Use `InputHelper.PointerDown` and `InputHelper.PointerOverlap2D()` / `PointerRaycast3D()` in your own script to
detect taps on objects, then call `GameManager.Instance.Win()` when solved. Use **FeedbackPlayer** on each tile for
sound + vibration + pop.

---

## 4. Script reference

Format of each entry:
**What it does** · **How it works** · **Needs** · **Inspector fields** · **Public API** · **Events** · **Notes**

---

### GameManager
`CoreKit/Runtime/GameManager.cs` · component · one per gameplay scene

**What it does**
Runs the game loop of a scene: `Menu → Playing ⇄ Paused → Won / Lost → Restart / Next level`.
It owns the saved **Level** and **Coins**, shows the right panel per state, writes level/coin texts, connects
buttons, plays music and win/lose sounds, and asks for interstitial ads on restart.

**How it works**
- `Awake`: registers `GameManager.Instance`, resets `Time.timeScale` to 1, adds click listeners to the assigned buttons.
- `Start`: updates texts, starts music, then goes to `Menu` (or straight to `Playing` if *Play On Start*).
- Every state change calls `SetState`, which sets `Time.timeScale` (0 only when Paused), activates exactly the
  panel for that state, and fires `StateChanged`.
- `Win()` adds 1 to Level and gives *Coins Per Win*. Level and Coins are written to PlayerPrefs immediately.
- `Restart()` / `NextLevel()` reload the active scene, optionally after an interstitial. Because Level is saved,
  your level-building code reads `GameManager.Instance.Level` in the fresh scene to build the next level.
  (One scene + level data is the recommended structure for fast production.)
- Flow methods ignore invalid calls (e.g. `Win()` while not Playing), so double triggers are harmless.

**Needs** — nothing. Every slot is optional. Buttons need `com.unity.ugui` (present by default).

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Play On Start | off | Skip the menu, start playing immediately |
| Coins Per Win | 10 | Coins added by `Win()` |
| Rewarded Ad Coins | 50 | Coins given by `AddRewardedAdCoins()` after a watched rewarded ad |
| Menu / Playing / Pause / Win / Lose Panel | — | GameObjects activated only in their state |
| Level Text / Coins Text | — | Object with TextMeshPro or legacy Text |
| Level Format / Coins Format | `Level {0}` / `{0}` | `{0}` becomes the number. A broken format falls back to the plain number |
| Play / Pause / Resume / Restart / Next Level Buttons | — | Arrays of Buttons, auto-connected |
| Rewarded Coins Buttons | — | Shows rewarded ad → gives *Rewarded Ad Coins* |
| Sound / Music / Haptics Toggle Buttons | — | Toggle the saved settings |
| Music | — | Looping music started in `Start` |
| Button Click Sound | — | Played by every auto-connected button |
| Win Sound / Lose Sound | — | Played by `Win()` / `Lose()` |
| Interstitial On Restart | on | Ask `AdsManager` for an interstitial before reloading |
| Level Save Key / Coins Save Key | `plk_level` / `plk_coins` | PlayerPrefs keys. **Use the same keys in every scene of one game** |

**Public API**
| Member | Description |
|---|---|
| `static GameManager Instance` | The scene's GameManager, or null |
| `static event Action<GameState> StateChanged` | Code listeners for state changes |
| `GameState State` / `bool IsPlaying` | Current state |
| `int Level { get; set; }` | Saved level (min 1). Setting it updates texts and fires `onLevelChanged` |
| `int Coins { get; set; }` | Saved coins (min 0). Setting it updates texts and fires `onCoinsChanged` |
| `Play()` | Menu → Playing (or Paused → Playing) |
| `Pause()` / `Resume()` / `TogglePause()` | Pause uses `Time.timeScale = 0` |
| `Win()` / `Lose()` | Only work while Playing |
| `Restart()` / `NextLevel()` | Reload the scene (maybe after an interstitial) |
| `AddCoins(int)` / `bool TrySpendCoins(int)` | Coins helpers |
| `Revive()` | (0.6) Second chance: Lost → Playing without reloading (e.g. after a rewarded ad). Clear the cause first. Fires `onRevive` |
| `UseLevelSaveKey(string)` / `LevelSaveKey` | (0.4) Switch where Level is saved — one key per difficulty / mode so each keeps its own progress. Call in Awake (before others read Level in Start) or before a reload |
| `AddRewardedAdCoins()` | Rewarded ad → coins |
| `ToggleSound()` / `ToggleMusic()` / `ToggleHaptics()` | Settings |
| `ResetProgress()` | Level = 1, Coins = 0 |

**Events** — `onPlay`, `onPause`, `onResume`, `onWin`, `onLose`, `onLevelChanged(int)`, `onCoinsChanged(int)`.

**Notes**
- `enum GameState { Menu, Playing, Paused, Won, Lost }` is defined in this file.
- Only one GameManager per scene. A second one logs a warning and replaces the first.
- Objects that should freeze when paused must use `Time.deltaTime` (physics already does).

---

### SceneLoader
`CoreKit/Runtime/SceneLoader.cs` · component + static methods

**What it does** — Loads scenes from buttons or code; target scene chosen from a dropdown.

**How it works** — `LoadTarget()` loads the scene picked in *Target Scene*. All loads reset `Time.timeScale` to 1
(so a paused game never loads frozen). Optionally shows an interstitial first. Auto-wires assigned buttons.

**Needs** — the target scene must be in **File → Build Settings** (the dropdown lists only those).

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Target Scene | (None) | Dropdown of Build Settings scenes |
| Interstitial Before Load | off | Ask `AdsManager` for an ad before loading |
| Button Click Sound | — | Played by auto-connected buttons |
| Load Target / Reload / Next Scene / Quit Buttons | — | Auto-connected button arrays |

**Public API** — instance (for UnityEvents): `LoadTarget()`, `LoadScene(string)`, `LoadSceneIndex(int)`,
`ReloadScene()`, `LoadNextScene()`, `QuitGame()`.
Static (for code): `SceneLoader.Load(string)`, `SceneLoader.Load(int)`, `SceneLoader.Reload()`, `SceneLoader.Next()`
(next build index, wraps to 0).

---

### AudioManager
`CoreKit/Runtime/AudioManager.cs` · global service ([Singleton](#singleton)) · static API

**What it does** — Plays sound effects and music from anywhere and saves the player's Sound/Music on/off choice.

**How it works**
- Creates itself on first use (`[AudioManager] (auto)` object, survives scene loads).
- Holds one looping music `AudioSource` and a ring of *Sfx Voices* `AudioSource`s; each `PlaySound` uses the next
  voice so sounds overlap instead of cutting each other off.
- Adds a small random pitch (*Pitch Variation*) to each sound so repeated sounds feel natural.
- `SoundOn` / `MusicOn` are saved in PlayerPrefs. Music is muted (not stopped) when off, so turning it on resumes it.
- Passing a `null` clip does nothing. That's why every "sound" slot in the kit can be left empty.

**Needs** — nothing. Optional: place the component in your first scene to change the settings below.

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Sfx Voices | 8 | Max simultaneous sound effects |
| Sfx Volume | 1 | Default volume for `PlaySound(clip)` |
| Music Volume | 0.5 | Default volume for `PlayMusic(clip)` |
| Pitch Variation | 0.05 | ± random pitch per sound (0 = off) |
| Start Music | — | Music started when the manager is created |
| Sound Save Key / Music Save Key | `plk_sound` / `plk_music` | PlayerPrefs keys |

**Public API (static)**
`PlaySound(AudioClip)`, `PlaySound(AudioClip, float volume)`, `PlayRandomSound(AudioClip[])`,
`PlayRandomSound(AudioClip[], float)`, `PlayMusic(AudioClip)`, `PlayMusic(AudioClip, float)`, `StopMusic()`,
`bool SoundOn { get; set; }`, `bool MusicOn { get; set; }`, `bool Exists`, `AudioManager Instance`.
(0.7.1) `PlaySound(AudioClip, float volume, float pitch)` plays at an exact pitch, with no random variation.
`Semitones(n)` converts musical steps into a pitch multiplier (12 = one octave up).
A **combo ladder** plays each merge, hit or pickup in a quick chain one note higher:
`PlaySound(clip, 1f, Semitones(scale[Mathf.Min(chain, scale.Length - 1)]))` with `scale = {0, 2, 4, 5, 7, 9, 11, 12}`.

---

### AdsManager
`CoreKit/Runtime/AdsManager.cs` · global service · static API · also defines `IAdsProvider` and `MockAdsProvider`

**What it does** — One place for all ad rules, independent of the ad SDK:
cooldown between ads, no interstitials for brand-new players, "Remove Ads" purchase, muting the game during ads.

**How it works**
- Game code calls only `AdsManager.ShowInterstitial(...)` / `ShowRewarded(...)`.
- The actual SDK is hidden behind `IAdsProvider` (see [§7](#7-adding-a-real-ad-sdk)). Until you set one,
  `MockAdsProvider` fakes ads. (0.6.1) In the Editor and development builds it shows a visible full-screen
  **TEST AD** for 2 s; rewarded test ads can be "closed early" to test the no-reward path. Release builds: instant.
- (0.6.1) `AdsManager.IsShowing` is true while an ad is on screen — ignore gameplay input meanwhile.
- (0.6.5) `UnavailableAdsProvider`: use it where no ad network works (e.g. a portal SDK running outside its portal —
  some SDKs pause the game and never answer there). Interstitials are skipped, rewarded ads fail ("no video"), no hang.
- `ShowInterstitial(onDone)` checks: not *No Ads*, no ad already showing, more than *Skip First Interstitials*
  requests made, *Interstitial Cooldown* seconds passed since the last ad, provider ready.
  **`onDone` is always called**, after the ad or immediately if skipped, so game flow never gets stuck.
- During an ad, `AudioListener.pause = true` (CrazyGames/Poki require muted games during ads) and `AdStarted` /
  `AdEnded` fire so you can pause gameplay.
- Rewarded ads ignore *No Ads* (the player chooses to watch them).

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Interstitial Cooldown | 60 s | Min time between ads (rewarded ads count too) |
| Skip First Interstitials | 2 | First N interstitial requests per session are skipped |
| Mute Audio During Ads | on | Pause all audio while an ad shows |
| Show Banner On Start | off | Show banner when created |
| No Ads Save Key | `plk_noads` | PlayerPrefs key |

**Public API (static)**
`ShowInterstitial(Action onDone)`, `ShowRewarded(Action onReward, Action onFailed = null)`, `ShowBanner(bool)`,
`bool NoAds { get; set; }`, `IAdsProvider Provider { get; set; }`, events `AdStarted`, `AdEnded`.

---

### Haptics
`CoreKit/Runtime/Haptics.cs` · global service · static API · defines `enum HapticType { None, Light, Medium, Heavy }`

**What it does** — Short phone vibrations; saves the player's on/off choice.

**How it works** — On Android it calls the system vibrator with the exact duration. If that fails, it falls back
to `Handheld.Vibrate()`, whose presence also makes Unity add the `VIBRATE` permission to the build. On iOS it uses
`Handheld.Vibrate()`. In the Editor, on PC and on WebGL it does nothing (no errors).
`HapticType` is used as a dropdown by `FeedbackPlayer`, `TriggerEvents` and `Health`.

**Inspector fields** — *Light Ms* 20, *Medium Ms* 40, *Heavy Ms* 80, *Enabled Save Key* `plk_haptics`.

**Public API (static)** — `Play(HapticType)`, `Light()`, `Medium()`, `Heavy()`, `Vibrate(long ms)`, `bool Enabled`.

---

### Juice
`CoreKit/Runtime/Juice.cs` · global service · static API

**What it does** — "Game feel": scale **punch** (quick pop) and **camera shake**. 2D and 3D.

**How it works**
- *Punch*: a coroutine scales the object up and back with a sine curve using unscaled time (works while paused).
  The original scale is remembered per object; punching again restarts from it, so spam-tapping never makes an
  object grow permanently.
- *Shake*: offsets the camera in its own right/up plane in `LateUpdate` (execution order 1000, after
  `CameraFollow`), then removes the offset in the next `Update`. The shake never accumulates or fights the follow script.

**Inspector fields** — *Punch Strength* 0.2 (= +20%), *Punch Duration* 0.15 s, *Shake Duration* 0.2 s,
*Shake Magnitude* 0.15 units.

**Public API (static)** — `Punch(Transform)`, `Punch(Transform, float strength, float duration)`, `Shake()`,
`Shake(float duration, float magnitude, Camera cam = null)` (null camera = `Camera.main`).

**(0.7.1) Big-moment tools**
- `HitStop(duration, slowScale = 0.05f)`: time nearly stops for a split second, so a big impact "lands". About
  0.04–0.1 s feels right. It does nothing while the game is paused (`timeScale` 0). It only restores time if nothing
  else changed `timeScale` meanwhile, so it is safe with pause screens and ads. Keep it for rare, big moments;
  on every hit it feels laggy.
- `ZoomPunch(amount, duration, cam = null)`: a quick camera zoom-in that eases back. 0.03–0.06 is subtle and good.
  It uses the orthographic size, or the field of view for perspective cameras. Calling it again restarts from the
  true base value, so the zoom never drifts.

---

### FeedbackPlayer
`CoreKit/Runtime/FeedbackPlayer.cs` · component

**What it does** — Plays a full feedback combo from one call: random sound + vibration + scale punch + camera shake
+ spawned effect prefab. Empty slots are skipped.

**How it works** — `Play()` forwards each part to `AudioManager`, `Haptics` and `Juice`, then instantiates the
effect (destroyed after *Effect Lifetime*). Call it from any UnityEvent (Button OnClick, `TriggerEvents.onEnter`,
`Health.onDeath`, `GameManager.onWin`) or from code.

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Sounds | — | Random pick each play |
| Volume | 1 | Sound volume |
| Haptic | None | Vibration strength |
| Punch Target | — | Object to pop (empty = no punch) |
| Punch Strength / Duration | 0.2 / 0.15 | |
| Shake Camera | off | Shake `Camera.main` |
| Shake Duration / Magnitude | 0.2 / 0.15 | |
| Effect Prefab | — | Particles / popup to spawn |
| Effect Spawn Point | — | Empty = this object |
| Effect Lifetime | 2 s | 0 = never destroy |
| Play On Enable | off | Auto-play when enabled |

**Public API** — `Play()`.

---

### Mover2D
`CoreKit/Runtime/Mover2D.cs` · component · **2D**

**What it does** — Moves a 2D character. *Platformer* mode: left/right + jump with gravity (multi-jump optional).
*TopDown* mode: 8-direction movement, gravity disabled.

**How it works**
- `Update` reads the key arrays through `InputHelper` and adds `InputHelper.VirtualAxis` (mobile controls),
  then clamps to length 1 so diagonals are not faster. A jump press is stored until the next physics step.
- `FixedUpdate` sets the Rigidbody2D velocity (`linearVelocity` on Unity 6, `velocity` before, chosen at compile time).
- Ground check: `Rigidbody2D.Cast` downward by *Ground Check Distance*. This automatically ignores the player's own
  colliders and needs **no ground layer setup**. Trigger colliders are ignored, and only surfaces with
  `normal.y ≥ Min Ground Normal Y` count (so walls are not ground).
- Freezes rotation so the character does not tip over. Flips the first `SpriteRenderer` found to face the move direction.

**Needs** — `Rigidbody2D` (added automatically by `[RequireComponent]`) **and** a `Collider2D`.

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Mode | Platformer | Platformer or TopDown |
| Speed | 6 | Units/second |
| Left / Right / Up / Down / Jump Keys | A,← / D,→ / W,↑ / S,↓ / Space | Arrays: any key in the list works. Up/Down = TopDown only, Jump = Platformer only |
| Read Input | on | Off = drive it from code with `SetInput()` |
| Jump Force | 12 | Upward speed on jump |
| Extra Jumps | 0 | 1 = double jump |
| Ground Check Distance | 0.05 | How far below to look for ground |
| Min Ground Normal Y | 0.5 | Flatness needed to count as ground (0.5 ≈ slopes up to 60°) |
| Jump Sound | — | |
| Flip Sprite With Direction | on | |

**Public API** — `Jump()`, `SetInput(Vector2)`, `bool IsGrounded`.

**Mobile** — on-screen arrow buttons set `InputHelper.VirtualAxis = new Vector2(-1, 0)` on press and `Vector2.zero`
on release (e.g. via an EventTrigger or a tiny script); the jump button calls `Jump()` in OnClick.

---

### Mover3D
`CoreKit/Runtime/Mover3D.cs` · component · **3D**

**What it does** — Moves a 3D character on the ground plane (X/Z), optional jump, turns to face the move direction.

**How it works**
- Same input pipeline as Mover2D (keys + `VirtualAxis`, clamped).
- *Camera Relative*: "forward" = the camera's forward flattened onto the ground, so W always moves away from the
  camera at any angle. For a straight top-down camera, the camera's up vector is used instead (so it never breaks).
- Sets the Rigidbody velocity's X/Z, keeps Y (gravity), rotates with `MoveRotation` at *Turn Speed*.
- Ground check: a raycast from the collider's centre down to its bottom + *Ground Check Distance*. Rays starting
  inside the own collider don't hit it, so no self-hits. Triggers ignored, filtered by *Ground Layers*.

**Needs** — `Rigidbody` (auto-added) **and** a `Collider`.

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Speed | 6 | Units/second |
| Left / Right / Forward / Back / Jump Keys | A,← / D,→ / W,↑ / S,↓ / Space | Key arrays |
| Read Input | on | Off = use `SetInput()` |
| Can Jump | on | |
| Jump Force | 6 | Upward speed |
| Ground Layers | Everything | Layers that count as ground |
| Ground Check Distance | 0.1 | Extra ray length below the collider |
| Jump Sound | — | |
| Camera Relative | on | Forward = away from camera |
| Reference Camera | — | Empty = `Camera.main` |
| Face Move Direction | on | |
| Turn Speed | 720 °/s | |

**Public API** — `Jump()`, `SetInput(Vector2)` (x = right, y = forward), `bool IsGrounded()`.

---

### CameraFollow
`CoreKit/Runtime/CameraFollow.cs` · component · 2D and 3D

**What it does** — Smoothly follows a target.

**How it works** — In `Start`, if *Keep Start Offset* is on, the current camera-to-target distance becomes the
offset. You just position the camera nicely in the editor. Each `LateUpdate` (after movement) it `SmoothDamp`s to
`target + offset`, optionally locking axes, optionally `LookAt` the target. Works with `Juice.Shake()`.

**Inspector fields** — *Target*, *Keep Start Offset* (on), *Offset* (0,0,-10), *Smooth Time* 0.15 s (0 = instant),
*Follow X/Y/Z* (on), *Look At Target* (off; for 3D).

**Public API** — `SetTarget(Transform)`, `SetTarget(Transform, bool snap)`, `Transform Target`.

**Notes** — 2D: keep the camera's Z negative (e.g. -10) or the scene will not be visible. For jitter-free following of a
physics object, set its Rigidbody *Interpolate* to *Interpolate*.

---

### TriggerEvents
`CoreKit/Runtime/TriggerEvents.cs` · component · 2D and 3D

**What it does** — "When something touches me, do X", with no code. Finish lines, death zones, coins, checkpoints, pickups.

**How it works**
1. Receives `OnTriggerEnter/Exit` (3D and 2D), plus `OnCollisionEnter/Exit` if *Also On Collision*.
2. Filters by *Required Tag* (dropdown; `(Any)` = everything). *Only Once* blocks repeats until `ResetTrigger()`.
3. Runs the built-in **Action**:

   | Action | Effect |
   |---|---|
   | None | — |
   | WinLevel | `GameManager.Instance.Win()` |
   | LoseLevel | `GameManager.Instance.Lose()` |
   | AddCoins | `GameManager.Instance.AddCoins(Amount)` |
   | DamageOther | `Health.Damage(Amount)` on the touching object (or its parent) |
   | HealOther | `Health.Heal(Amount)` on the touching object |
   | DestroyOther | destroys the touching object |

4. Plays *Enter Sound*, *Haptic*, spawns *Enter Effect*.
5. Fires `onEnter` and `onEnterWithObject(GameObject)`.
6. Destroys or disables itself if asked (pickups).

If an action needs a GameManager and the scene has none, it logs a warning naming the object and skips the action.

**Needs** — a Collider/Collider2D on this object with **Is Trigger** ticked (or *Also On Collision* for solid objects).
Unity only sends trigger/collision messages if **at least one** of the two objects has a Rigidbody/Rigidbody2D.
Normally the player has one.

**Inspector fields** — *Required Tag* (`Player`), *Also On Collision*, *Only Once*, *Action*, *Amount* (1),
*Enter Sound*, *Haptic*, *Enter Effect*, *Effect Lifetime* (2 s), *Destroy Self*, *Disable Self*.

**Public API** — `ResetTrigger()`, `GameObject LastOther`. **Events** — `onEnter`, `onEnterWithObject(GameObject)`, `onExit`.

---

### Health
`CoreKit/Runtime/Health.cs` · component · 2D and 3D

**What it does** — Hit points with invincibility frames, health bar, hurt/heal/death feedback, death effect, and
optional win/lose of the game on death.

**How it works**
- `Damage(n)` is ignored while dead or within *Invincible Time* of the last hit. Otherwise it reduces health, plays
  the hurt feedback (sound, haptic, optional shake and punch), fires events and updates the health bar.
  At 0 it dies.
- Death: sound → death effect → `onDeath` → `GameManager.Lose()` or `Win()` if ticked → destroy after *Destroy Delay*.
- The health bar accepts a **Slider** (sets `normalizedValue`) or an **Image** with *Image Type = Filled*
  (sets `fillAmount`).

**Needs** — nothing. A collider only if something must touch it.

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Max Health | 3 | |
| Invincible Time | 0.5 s | Protection after each hit; also limits damage rate from "damage while touching" sources |
| Health Bar | — | Slider or Filled Image object |
| Hurt / Heal / Death Sound | — | |
| Hurt Haptic | None | |
| Shake Camera On Hurt / Punch On Hurt | off | Use `Juice` defaults |
| Death Effect / Death Effect Lifetime | — / 2 s | |
| Lose Game On Death | off | Tick on the player |
| Win Game On Death | off | Tick on a boss / final target |
| Destroy On Death / Destroy Delay | on / 0 s | |

**Public API** — `Damage(int)`, `Heal(int)`, `Kill()`, `ResetHealth()`, `int Current`, `int Max`, `bool IsDead`,
`float Percent`.
**Events** — `onDamaged`, `onHealed`, `onDeath`, `onHealthChanged(int)`, `onHealthPercent(float)`.

---

### DamageOnTouch
`CoreKit/Runtime/DamageOnTouch.cs` · component · 2D and 3D

**What it does** — Damages any `Health` (on the touching object or its parents) that touches this object. Spikes,
enemies, lava, bullets.

**How it works** — Listens to trigger and collision *enter* (and *stay* if *Damage While Touching*). Filters by
*Target Tag*, finds `Health` with `GetComponentInParent`, calls `Damage`. If the target was invincible (health
unchanged), nothing else happens: no sound, no event, the bullet is not destroyed.

**Needs** — a Collider/Collider2D; one of the two objects needs a Rigidbody/Rigidbody2D.

**Inspector fields** — *Damage* 1, *Target Tag* `Player` (dropdown), *Damage While Touching* (off),
*Destroy Self On Hit* (off), *Hit Sound*. **Events** — `onHit(GameObject)`.

---

### Spawner
`CoreKit/Runtime/Spawner.cs` · component · 2D and 3D

**What it does** — Spawns objects at random intervals in a box area.

**How it works** — Counts time; every random interval between *Min* and *Max* it spawns one object at a random point
inside *Area Size* around itself (green box in the Scene view when selected). Uses a random prefab from *Prefabs*,
or takes from *Pool* if assigned. Respects *Max Alive* (destroyed/disabled objects stop counting) and *Max Total*.
With *Only While Game Playing* it pauses while the GameManager is not in `Playing` (no spawns in menus).

**Inspector fields**
| Field | Default | Meaning |
|---|---|---|
| Prefabs | — | Random pick each spawn |
| Pool | — | Optional `PrefabPool` (overrides Prefabs) |
| Spawn On Start | on | Otherwise call `StartSpawning()` |
| Min / Max Interval | 1 / 2 s | Random time between spawns |
| Only While Game Playing | on | Ignored if no GameManager |
| Area Size | 0,0,0 | Random box. 2D: keep Z = 0 |
| Use Spawner Rotation | on | Else identity rotation |
| Parent To Spawner | off | Not applied to pooled objects |
| Max Alive / Max Total | 0 / 0 | 0 = unlimited |

**Public API** — `StartSpawning()`, `StopSpawning()`, `GameObject SpawnOne()`.

---

### PrefabPool
`CoreKit/Runtime/PrefabPool.cs` · component · 2D and 3D

**What it does** — Reuses objects instead of `Instantiate`/`Destroy`, avoiding garbage-collection lag spikes on phones.

**How it works** — Creates *Prewarm* inactive copies as children in `Awake`. `Spawn` takes an inactive copy
(also finds copies that other code simply disabled, e.g. `AutoDestroy` with *Disable Instead*), places and
activates it; creates a new one if none is free, up to *Max Size*. `Despawn` deactivates it and returns it to the
pool; calling it twice is safe.

**Inspector fields** — *Prefab*, *Prewarm* 10, *Max Size* 0 (= unlimited; when reached `Spawn` returns null).

**Public API** — `Spawn(Vector3)`, `Spawn(Vector3, Quaternion)`, `Despawn(GameObject)`, `Despawn(GameObject, float delay)`,
`DespawnAll()`, `GameObject Prefab`.

**Notes** — Pooled objects are reused, so reset their state in `OnEnable` (not `Start`), like `AutoDestroy` does.

---

### Rotator
`CoreKit/Runtime/Rotator.cs` · component — Spins an object forever.
Fields: *Degrees Per Second* (0,0,90; 2D uses Z only), *Space* (Self/World), *Ignore Pause*. API: `SetSpeed(Vector3)`.

### AutoDestroy
`CoreKit/Runtime/AutoDestroy.cs` · component — Destroys (or disables) the object *Lifetime* seconds after it is **enabled**.
The timer restarts on every enable, so it works with pools.
Fields: *Lifetime* 2 s, *Disable Instead* (use with PrefabPool), *Ignore Pause*.

---

### InputHelper
`CoreKit/Runtime/InputHelper.cs` · static

**What it does** — One input API that works with the old Input Manager **and** the new Input System, on PC, mobile and web.

**How it works** — Chooses the backend at compile time: legacy if *Active Input Handling* includes the old system,
otherwise the new Input System. `KeyCode` values are converted to new-system keys automatically (letters, digits,
arrows, F-keys, numpad, modifiers, mouse buttons). Pointer = mouse button 0 or a finger (both backends treat touch
as a pointer). Keys are always passed in by the caller. This helper contains no key choices of its own.

**Public API**
| Member | Description |
|---|---|
| `GetKey / GetKeyDown / GetKeyUp(KeyCode)` | Single key |
| `AnyHeld(KeyCode[]) / AnyDown(KeyCode[])` | Any key of an array |
| `float Axis(KeyCode[] negative, KeyCode[] positive)` | -1 / 0 / +1 |
| `Vector2 VirtualAxis { get; set; }` | Mobile joystick/buttons input, added by Mover2D/Mover3D |
| `PointerDown / PointerHeld / PointerUp` | Click or touch this frame / held / released |
| `Vector2 PointerPosition` | Screen pixels |
| `bool IsPointerOverUI()` | True over UI (needs an EventSystem); use it to ignore taps on buttons |
| `Vector3 PointerWorld2D(Camera = null)` | Pointer on the z = 0 plane |
| `Collider2D PointerOverlap2D(Camera = null)` | 2D collider under the pointer |
| `bool PointerRaycast3D(out RaycastHit, Camera = null)` | 3D raycast, unlimited distance |
| `bool PointerRaycast3D(out RaycastHit, float maxDistance, LayerMask, Camera = null)` | Filtered 3D raycast |
| `bool PointerOnPlane3D(out Vector3, float planeHeight, Camera = null)` | Pointer on a horizontal plane (aim / drag) |

Gamepads and joystick `KeyCode`s are not supported by the conversion (return false on the new Input System).

### UIHelper
`CoreKit/Runtime/UIHelper.cs` · static — lets kit scripts write to whatever UI you used.
`SetText(GameObject, string)` → TextMeshPro or legacy Text. `SetFill(GameObject, float 0..1)` → Slider or Filled Image.
`SafeFormat(string format, object value)` → `string.Format` that never throws.
Logs a warning (with the object highlighted) if the target has no suitable component.

### SaveSystem
`CoreKit/Runtime/SaveSystem.cs` · static — PlayerPrefs helpers for your own data (works on Android, iOS, WebGL).
`Save<T>(key, data)` / `Load<T>(key)` for any `[Serializable]` class (JSON; corrupt data → fresh object + warning),
`SetBool / GetBool`, `Has`, `Delete`, `DeleteAll()` (wipes **all** PlayerPrefs, kit settings included).
Keys are always given by the caller. Store them in Inspector fields, as the kit does.

### Singleton
`CoreKit/Runtime/Singleton.cs` · abstract base `Singleton<T>` + static `AppLifetime`

Base class of the four global services. Accessing `Instance` creates the object if missing (Play Mode only, never
while quitting). A scene-placed instance **replaces** an automatically created one, so its Inspector settings win
even if something used the service first. It survives scene loads, and duplicates destroy themselves.
Subclasses put setup in `OnInitialize()` instead of `Awake()`, and check `IsActiveInstance` in `Update`.
`Exists` checks without creating.

### Attributes & Editor drawers
`CoreKit/Runtime/Attributes.cs`, `CoreKit/Editor/SelectorDrawers.cs`
- `[TagSelector]` on a `string` field → dropdown of project tags; empty = `(Any)`.
- `[SceneSelector]` on a `string` field → dropdown of enabled Build Settings scenes; empty = `(None)`.
- A value that no longer exists shows as `name (missing!)` so it is easy to spot.

---

### UI motion
`UIPressSquish` (needs uGUI) · `UIPopIn` · `UIBob` · `UIHop` — components · UI and world objects · unscaled time (work while paused)

| Script | What it does | Main fields |
|---|---|---|
| UIPressSquish | Button squishes while held, springs back with overshoot; optional haptic | Pressed Scale (1.08, 0.88), Stiffness 320, Damping 14, Haptic Light |
| UIPopIn | Elastic pop every time the object is enabled (panels, cards, banners) | Start Scale 0.6, Duration 0.45 s, Delay |
| UIBob | Idle bob + wobble + pulse. Fixed Phase ≥ 0 makes waves (letters of a title) | Bob Distance 12, Wobble 3°, Pulse 0.03, Speed 0.8, Fixed Phase −1 (random) |
| UIHop | Mascot hop loop: crouch → jump (stretch) → land (squash wobble) | Height 60, Period 1.6 s, Air Time 0.45, Squash 0.18 |

**Rule:** all four drive `localScale` (and Bob/Hop the position) — never put two on the same object. Use a parent
"wrapper" (e.g. `PlayWrap` with UIBob, child button with UIPressSquish).

### UIRain
`CoreKit/Runtime/UIRain.cs` · component · needs uGUI — decorative falling sprites for menus (candies, coins, mascots):
gravity, spin, one bounce, fade. Pooled, no physics, no raycasts. Put it on a full-screen RectTransform behind the
menu content. Fields: *Sprites*, *Spawn Interval* (1.3–2.6 s), *Size Range* (90–180), *Gravity* 1200, *Max Spin* 120,
*Bounce* 0.45, *Alpha* 0.9, *Max Drops* 10.

### UIPopup
`CoreKit/Runtime/UIPopup.cs` · component · needs uGUI — overlay panel (settings, shop, level select) opened/closed by
button arrays, independent of GameManager states; starts closed. Put it on an always-active object, **not** on the
panel. Fields: *Panel*, *Open Buttons*, *Close Buttons*, *Click Sound*. API: `Open()`, `Close()`, `IsOpen`.

### ScreenFader
`CoreKit/Runtime/ScreenFader.cs` · component · needs uGUI — full-screen Image (last child of the top canvas) that
fades out when the scene starts, so reloads don't pop. Blocks clicks only while visible. Field: *Duration* 0.35 s.

### Small UI helpers
| Script | What it does |
|---|---|
| UICoinsLabel | Extra coin display (GameManager drives one Coins Text): syncs a text with `Coins` and pops on change. Fields: Coins Label, Format `{0}`, Strength 0.25 (0 = no pop) |
| UILevelLabel | Extra level display, e.g. "LEVEL 12" under PLAY; follows `onLevelChanged`. Field: Format `LEVEL {0}` |
| UIRandomText | Random line from *Options* each time it is enabled ("Yummy!", "Great!") |
| UIOneShotButton | (uGUI) Button usable once per time it becomes visible — e.g. "x3 coins" on the win panel |
| UICoinFly | (0.7.2, uGUI) Reward coins burst out and fly in a curve into the coin counter. Each coin lands with a rising note and punches the counter. Automatic whenever `GameManager.Coins` goes up: coins fly from the first visible *Source* to the first visible *Target*, so list targets most specific first (win-card pill, shop pill, menu pill, HUD pill). Or call `Play(count)`. Put it on a full-screen RectTransform above the popups. Fields: Coin Sprite, Targets, Sources, Coin Count 4–12, Coins Per Flying Coin 5, Burst Radius 170, Start Delay 0.35 s, Arrive Sound |
| UIDrift | (0.7.2) UI twin of DriftLoop: a menu cloud or balloon drifts sideways inside its parent and wraps around, with a gentle float. Unscaled time. Fields: Speed 30 (canvas units/s), Float Distance 10, Float Speed 0.2, Margin 40 |
| UINumberRoll | (0.7.1) The number rolls to its new value instead of jumping (score, coins) and punches when it goes up. `SetValue(n)` animates; `SetValue(n, true)` is instant, for loading or resetting. Fields: Label, Format `{0}`, Duration 0.45 s, Punch Strength 0.18 |

### AspectFrame
`CoreKit/Runtime/AspectFrame.cs` · component · 2D and 3D — keeps the game inside an aspect-ratio range on **any**
window (web portals embed games in landscape iframes; the Game view size does NOT carry over to builds).
Too wide → bars left/right, too tall → bars top/bottom. It sets the camera's viewport rect, creates a "bars" camera
that clears the rest with *Bars Color*, and (uGUI) moves a *UI Frame* RectTransform to the same area and drives the
*Canvas Scaler* (Constant Pixel Size, scale = area width ÷ *Reference Width*).
**Setup:** on the Canvas; put ALL UI under one full-stretch child "Frame" and assign it. Portrait: Min 0.45 / Max 0.5625.
Landscape: e.g. 1.6 / 2.2. Input stays correct (`InputHelper.PointerWorld2D` uses the camera's viewport).

### CoverCamera
`CoreKit/Runtime/CoverCamera.cs` · component · 2D — scales a SpriteRenderer background so it always covers the
orthographic camera view on any aspect ratio (keeps the sprite's proportions). Fields: *Target Camera* (empty =
`Camera.main`), *Overscan* 1.05 (hides edges during `Juice.Shake`).

### StoreService
`CoreKit/Runtime/StoreService.cs` · static · also defines `IStoreProvider`, `MockStoreProvider`, `UnavailableStoreProvider`

**What it does** — One entry point for in-app purchases, the twin of `AdsManager`. Game code never talks to an IAP SDK.

**How it works**
- `Provider` defaults to `MockStoreProvider` in the **Editor and development builds** (0.6.2: shows a visible
  "TEST PURCHASE" sheet with Buy / Cancel — nothing is charged),
  and to `UnavailableStoreProvider` (`IsReady` false) in **release builds** — a release can never give paid items away
  by accident. Hide paid items while `!Provider.IsReady` (also true on web portals, which don't allow IAP).
- `EnsureInitialised(consumableIds, nonConsumableIds)` starts the provider once; `Ready` fires when done.
- Purchases: `Provider.Purchase(id, ok => { if (ok) Grant(); })` — the callback is called exactly once.
- `Restored` fires for products owned but not awaited (restored non-consumables like "No Ads", or a purchase that
  finished after an app restart). **Grant them in one central place** (subscribe once at startup).

**Editor prices** (0.9.0) — `MockStoreProvider.Prices[id] = "$1.99"` makes the test store return prices, so buttons
show numbers in the Editor (real stores give the local price).

**Real store** — write a provider in the game project (keeps the kit SDK-free), set it before initialising:
`StoreService.Provider = new UnityIapStoreProvider();` (Mochiplop has a Unity IAP example behind `PLK_UNITY_IAP`).

### AdPacing
`CoreKit/Runtime/AdPacing.cs` · component · needs uGUI — level-based interstitials: none before *First Ad After Level*
(5) completed levels, then one every *Every N Levels* (5). *Retry* shows one every *Ad Every N Retries* (3, 0 = never)
retries per session; "No Ads" buyers never see one.
**Setup:** assign the win panel's Next button(s) and the lose panel's Retry button(s) here (not in GameManager), turn
off GameManager → *Interstitial On Restart*, and put an `AdsManager` in the scene with *Skip First Interstitials* = 0.

### Game feel (2D world)
Five components that make a play screen look alive. All need only a sprite; none use physics.

| Script | What it does | Use it from code | Main fields |
|---|---|---|---|
| ShockwaveRings | Pooled expanding and fading rings for merges, impacts, pickups and explosions | `rings.Play(position, diameter, color, delay)` | Ring Sprite, Duration 0.45 s, Size Range 0.9→2.4 (× diameter), Start Alpha 0.9, Sorting Order 60, Max Rings 24 |
| MarchingDots | Dotted line whose dots march from A to B (aim guides, trajectories, "drop here" hints) | `dots.Show(from, to, color)` every frame, `dots.Hide()` | Dot Sprite, Spacing 0.42, Dot Size 0.13, Speed 0.8, Sorting Order 5 |
| DangerPulse | "About to lose" warning: a sprite fades from Safe to Danger and pulses faster as `Level` rises; an optional full-screen UI graphic (e.g. a red vignette) fades in with it | `pulse.Level = 0..1` | Target, Safe/Danger Color, Overlay (uGUI), Overlay Max Alpha 0.6, Pulse Speed 5→18 |
| Twinkle | Star-like sparkle: quick fade and scale peaks with pauses, optional spin. SpriteRenderer or (uGUI) Graphic | — | Alpha Range, Scale Range, Speed 0.5/s, Sharpness 3, Spin 30°/s |
| DriftLoop | Drifts sideways forever and wraps around the orthographic camera view, with a gentle float (clouds, balloons, birds) | — | Speed 0.3 (negative = left), Float Distance 0.1, Float Speed 0.2, Margin 0.3, Use Unscaled Time |

**Rules:** Twinkle drives `localScale`, so don't add UIBob or UIPopIn on the same object. DangerPulse uses unscaled time, so
it keeps pulsing on the pause screen. Set its `Level` back to 0 when the danger is gone.
Example: Mochiplop uses all five (merge rings, landing dots, overflow warning, sky twinkles, drifting clouds and balloons).

### Editor: procedural art (PixelCanvas + Sdf)
`CoreKit/Editor/ProceduralArt/` · editor only. Draws placeholder sprites in code, so a game has decent art on day 1
and final art can replace each PNG later.
- `PixelCanvas(width, height, scale)`: you draw in design units, and the PNG is `width·scale × height·scale` pixels.
  - `Fill(sdf, color or color-function, erase, onlyOpaque, area)` gives anti-aliased shapes.
  - `FillSoft(sdf, color, softness)` gives blurred edges, for glows and shadows.
  - `Stamp(other, centre, scale)` draws one canvas onto another.
  - `ToPng()` and `ToTexture()` export the result.
  - Pass an `area` rectangle for small shapes: it makes big canvases much faster.
- `Sdf` holds the shapes. Each returns a signed distance: negative inside the shape, in design units.
  - Shapes: `Circle`, `Ellipse` (accurate even when very flat), `Segment`, `RoundRect`, `Arc`, `Polygon`, `Star`, `Heart`, `Cloud`.
  - Helper: `Rotate`.
  - Combining: `Mathf.Min` = union, `Mathf.Max` = intersection, `Mathf.Max(a, -b)` = cut b out of a,
    `Mathf.Abs(d) - w` = outline.
- Example: Mochiplop's `MochiplopArt.cs` draws the mochi, the glass jar, the sky background and all the icons this way.

### Editor: BuildUtility (store builds)
`CoreKit/Editor/BuildUtility.cs` · editor only.
- `BuildUtility.ZipFolder(folder, zipPath)` zips the CONTENTS of a build folder with `/` paths and index.html at the
  root, which is what itch.io and most web portals expect. The serve-webgl scripts are left out by default.
- `var s = BuildUtility.WebGLSettings.Save(); try { …change settings, build… } finally { s.Restore(); }` puts back the
  template, compression, decompression fallback, caching, exceptions, splash screen and canvas size. This stops one
  store's build settings from leaking into the next build. For example, CrazyGames rejects the `.unityweb` files that
  an itch.io decompression-fallback setting would leave behind.
- Example: Mochiplop's `MochiplopBuild.cs` and `MochiplopBuildWindow.cs` (Build Center) form a full multi-store build menu.

---

### Tools: serve-webgl (test a WebGL build on PC and phone)
`CoreKit/Tools~/serve-webgl.bat` + `serve-webgl.ps1` — a tiny local web server that runs **the build in the folder the
script sits in**. The `~` makes Unity ignore the folder (never imported, never in a game).

- **Automatic:** after every WebGL build, `Editor/WebGLServeScriptCopier.cs` copies both files into the build folder.
- **Run:** double-click `serve-webgl.bat` in the build folder. It serves that folder on port 8080, opens
  `http://localhost:8080` in the browser and prints the phone address (`http://<PC Wi-Fi IP>:8080`). Close the window to stop.
- Leave the two files out of the zip you upload to a portal.
- **Builds it can serve:** Publishing Settings → Compression Format **Disabled**, or **Decompression Fallback ON**.
- **Phones (one time per port):** in an *Administrator* cmd:
  `netsh advfirewall firewall add rule name="WebGL test 8080" dir=in action=allow protocol=TCP localport=8080 profile=private`
  and make sure the Wi-Fi is a *Private* network in Windows settings.
- Never double-click `index.html` — browsers block WebGL from `file://`. Don't test while Unity is still building into
  the folder (files are being rewritten).
- Portal SDKs with site locking (e.g. CrazyGames SiteLock) only allow `localhost` and their own domains: add your PC's
  Wi-Fi IP to the SDK's whitelisted domains for phone tests, and remove it before the release upload.

### 4.x Added in 0.8.0 (from Tiny Rex: Dino Town)

**`Idle/BigNumber` + `Idle/BigNumberFormat`** (namespace `Plunkiva.Core.Idle`): idle-game numbers far beyond `double`
(`mantissa × 10^exponent`, ~15 digits). Value type, no allocations, `JsonUtility`-serializable (store it in save data).
Operators `+ - * /`, comparisons, `Pow`, `Min/Max`, `FromLog10`. `BigNumberFormat.Format(n, smallDecimals)` →
`999 · 1.23K · 4.8M · 7.5T · 1aa … zz`, 3 significant digits, truncated (never shows "1K" while holding 999.6).
Separate namespace so a game's own BigNumber never clashes.

**`UIRoundCorners`**: on an Image with a sliced rounded sprite (border = corner radius). Keeps corners perfectly
round at any size by setting *Pixels Per Unit Multiplier*: `Radius < 0` = pill (half the short side), else a fixed
radius. Fixes the "oval ends" of short buttons.

**`UIModelStage`** (plain C# class): a live 3D model inside the UI. Films a model on its own layer (default 31,
removed from `Camera.main`) far below the scene into a `RenderTexture` for a `RawImage`. `Show(prefab)`,
`Tick(dt, spinDegreesPerSecond)` (turntable + landing hop), `Clear()`, `Dispose()`. Models face +Z.

**Editor `SdfSculpt`** (namespace `Plunkiva.Core.EditorTools`): clay-like modelling for generated characters/props.
`Ell(centre, radii, colour, k)` / `Cone(a, b, r1, r2, colour, k)` melt into each other (smooth union, blend radius `k`,
colours blend too); `Surface(x, y)` / `SurfaceFrom(centre, dir)` place eyes or spikes on the surface;
`ToMesh(name, voxel)` builds one smooth mesh (surface nets) with vertex colours and soft normals, outline-friendly.

**Editor `ModelSnapshot.Render(source, folder, name, view, zoom, size)`**: renders a prefab or scene object with its
real materials to a transparent PNG and imports it as a sprite (portraits, building / shop item pictures). Files
keep the label `PlunkivaGenerated`; remove it to protect your own art at that path.

### 4.x Added in 0.9.0 (from Tiny Rex: Dino Town)

**`Idle/RewardTimer`** (plain C#): a free reward every N hours (gift egg, daily chest, free spin). The game keeps one
`long` (UTC ticks of the last claim) in its save; `SecondsLeft(last, firstStart, now)`, `TryClaim(ref last, firstStart,
now)`, `RewardTimer.Clock(seconds)` → `"47:59:12"`. The first reward comes N hours after the first launch.

**`MockStoreProvider.Prices`**: test prices per product id (`Prices[id] = "$1.99"`), so price buttons show numbers in the
Editor's test store instead of a fallback word ("Buy"). Real stores give the player's local price.

### 4.x Added in 0.10.0

**`StudioInfo`** (static): `StudioInfo.Name` = "Plunkiva Studio", `StudioInfo.ContactEmail` = **plunkivastudio@gmail.com**.
The one place for the studio's contact details: use it as the default for a game's support e-mail ("Contact us",
store page) and anything else that names the studio. Kit tools default to it.

**Editor `LegalPages` + window Tools → Plunkiva → Legal Pages (Privacy + Terms)** (namespace `Plunkiva.Core.EditorTools`):
every game needs a public privacy policy (Google Play, AdMob) and terms. Answer a few questions (game name, ads network
and consent form, store and purchases, No Ads, restore, minimum age, other services as `Name | what it does | link`),
press **Write pages**, and it writes, relative to the Unity project folder (default `Legal/`, outside Assets):
- `privacy-policy/index.html` and `terms-of-service/index.html`: plain phone-friendly HTML (light + dark), contact
  `StudioInfo.ContactEmail`, each linking to the other;
- `README.md`: how to host them, `legal-settings.json`: the answers (the next run starts from them).
Host each folder as its own **Cloudflare Pages** project (*Upload assets*): `<slug>-privacy-policy` and `<slug>-terms`,
where the slug is the game name before any `:` ("Tiny Rex: Dino Town" → `tiny-rex`); the window fills those
`https://<slug>-….pages.dev/` addresses. From code: `LegalPages.Write(settings, folder)`. Rewrite instead of editing
the HTML by hand. Review the text once per game: it is a solid template, not legal advice.

**0.13.0: Set Up New Game (one click, offered automatically).** The first time the kit is opened in a project
without a PlatformConfig it asks "Set up as a new Plunkiva Studio game?" (once per project; later: Tools → Plunkiva →
Set Up New Game). It makes, in this order:
1. `Assets/_Game/` Scripts, Art, Audio, Data, Prefabs, Scenes, Resources;
2. `Assets/_Game/Platform/` platform scripts + `Assets/_Game/Resources/PlatformConfig.asset` (Add Platform Scripts);
3. the game's privacy policy and terms on the studio legal site, **published**: `LegalSite` finds the local clone
   (remembered, or `Plunkiva-Studio-p-p` next to the project or a parent folder, or clones it into
   Documents/Plunkiva), `git pull`, writes `<game>/…` + the front page, `git commit` + `git push`; Cloudflare Pages
   puts it online at `StudioInfo.LegalSiteUrl/<game>/privacy-policy/` and `…/terms-of-service/` within a minute;
4. both links + `StudioInfo.ContactEmail` in the PlatformConfig.
Safe to run again (nothing overwritten except the legal pages, rebuilt from the saved answers). The Legal Pages window's
**Write + publish online** does steps 3–4 after you change the answers. Needs git on the PATH, signed in to GitHub.

**0.12.0: the studio legal site.** All games' pages live in ONE repo (`StudioInfo.LegalSiteRepo`, hosted on Cloudflare
Pages from GitHub at `StudioInfo.LegalSiteUrl`): `/` lists every game, `/<game>/privacy-policy/` and
`/<game>/terms-of-service/` (`<game>` = `LegalPages.GameId`: "Tiny Rex: Dino Town" → `tinyrex`). In the window set
*Site folder* (local clone) and *Site address* once (remembered for every project), then **Write to the studio legal
site**: it writes the game's folder (the two pages link to each other only, never to other games), fills the two public
addresses into the answers and rebuilds the front page. Commit + push the site repo; put the addresses in the game's
PlatformConfig, Play Console and AdMob. Code: `LegalPages.WriteToSite(settings, siteFolder, siteUrl)`. "Write separate
folders" is the old one-site-per-page way.

### 4.x Added in 0.11.0 (from Tiny Rex: Dino Town): a new game starts with these for free

**`StudioSplash`**: the Plunkiva Studio intro. **Automatic, no setup**: when the app starts (first scene in the build
list) the "Minimal" ident plays: flat dark navy, the small white bird eases in, a thin coral line draws under it,
"Plunkiva STUDIO" rises into place, a short hold, then it fades away (`StudioSplash.Duration` ≈ 2.4 s, eased motion,
no bounce; a tap skips it after 0.5 s; colours `BackgroundColor`, `LineColor`). It is an overlay (sorting order 32767), so the game
keeps loading behind it. `IsShowing`, `Finished` (event), `Play(onDone)` to show it by hand, `AutoPlay = false` (set
in a `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`) to turn it off. Art: `Runtime/Resources/PlunkivaSplash/Bird.png`
+ `Word.png`, cut from the studio logo. Starting Play from another scene in the Editor skips it. `StoreBuilds` turns
Unity's own splash off, so the studio intro is the first thing players see.

**`UILoadingScreen.Begin(scene, options)`**: full loading screen in code: key art that fills any screen shape, logo
pop, bar (+ optional runner hopping on its tip), percentage, rotating tips, studio line, version. Loads the scene in the
background; its own timer waits for the studio splash, so splash → loading screen → game with no extra wait.
Every art slot is optional; colours, texts and `MinSeconds` are in `Options`.

**`IsoCamera`** (3D, orthographic): drag to pan with inertia, pinch / wheel zoom, soft pan limits (`SetBounds`),
`FocusOn(point, zoom)` flights, `BlockInput` (windows stop the view). Two fit tools that look the same on every device:
`SetFitArea(bounds)` lets the player zoom out until the whole area fits (above the normal `maxZoom`, up to
`zoomOutLimit`); `FrameInScreenRect(box, screenRect, lean, minSize)` shows a whole world box inside a screen rectangle,
e.g. a room between the top bar and an open bottom panel. Optional close-up shader float (`closeUpShaderValue`, e.g.
fade walls when zoomed in). Subclass it to set game defaults (Tiny Rex: `IsoCameraController : IsoCamera`).

**`UISafeArea`** (+ `UISafeArea.Add(parent)`): a stretched layer that follows the phone's safe area.
**`UISafeArea.ScreenAreaBetween(canvasRect, topInset, bottomInset, gap)`**: the free screen rectangle in pixels between
a top band and a bottom panel (canvas units), measured on the real device: pass it to `IsoCamera.FrameInScreenRect`.
**`UIAdaptiveScaler`**: next to a CanvasScaler; tall phones match width, tablets match height (no overlapping top bars).

**`PlatformConfig`** (ScriptableObject in Resources): AdMob ids, `useTestAds` (Google's test ids while on:
`InterstitialId` / `RewardedId`), privacy / terms URLs, support e-mail (default `StudioInfo.ContactEmail`).
**`PrivacyOptions`**: `Required` / `Show` / `IsRequired`, filled by the AdMob provider; show a "Privacy choices (ads)"
row in Settings while `IsRequired`. **`SaveFile`**: `Write` (temp file + ".bak"), `TryRead` (falls back to ".bak"),
`WriteCopy`, `Delete`: crash-safe JSON saves. **`InputHelper.TryGetTwoTouches`** (pinch) and **`ScrollDelta`** on both
input backends.

**Editor `StoreBuilds`** (Tools → Plunkiva → Build): Google Play AAB (IL2CPP, ARMv7 + ARM64, version code +1),
Android test APK (debug key), itch.io ZIP (gzip + fallback), CrazyGames folder (Brotli). Checks first and stops with a
clear list: build scenes, platform module, keystore + passwords, PlatformConfig (privacy URL, test ads, ad ids), SDK
defines. Puts every changed setting back. A game can call `StoreBuilds.GooglePlay(new StoreBuilds.Settings { FilePrefix
= "MyGame", ExtraChecks = … })` from its own menu.

**Editor Tools → Plunkiva → Add Platform Scripts (ads + store)**: copies `Templates~/Platform` into
`Assets/_Game/Platform` (namespace from the product name; never overwrites) and makes `Resources/PlatformConfig.asset`:
`GamePlatform` (providers per platform before the first scene), `AdMobAdsProvider` (+ Google UMP consent and
PrivacyOptions, `PLK_ADMOB`), `UnityIapStoreProvider` (Google Play Billing + restores, `PLK_UNITY_IAP`),
`CrazyGamesAdsProvider` (`PLK_CRAZYGAMES`). Each compiles only with its define, so the game builds before any SDK.

---

## 5. Saved data
All saving uses PlayerPrefs. Every key is an Inspector field. Defaults:

| Key | Owner | Value |
|---|---|---|
| `plk_level` | GameManager | int, level number (starts at 1) |
| `plk_coins` | GameManager | int |
| `plk_sound` | AudioManager | 1/0 |
| `plk_music` | AudioManager | 1/0 |
| `plk_haptics` | Haptics | 1/0 |
| `plk_noads` | AdsManager | 1/0 |

To reset while testing: call `GameManager.Instance.ResetProgress()` or `SaveSystem.DeleteAll()`, or use
*Edit → Clear All PlayerPrefs*.

---

## 6. Lifetime, execution order and scene loading
| Object | Lives | Created by |
|---|---|---|
| GameManager, SceneLoader, all gameplay components | the scene | you |
| AudioManager, AdsManager, Haptics, Juice | the whole app (DontDestroyOnLoad) | first use, or your scene object |

- `Juice` runs at execution order **1000** so its shake applies after `CameraFollow`.
- `GameManager.Awake` resets `Time.timeScale = 1`; all scene loads in the kit do the same.
- After `Restart()`/`NextLevel()` the scene reloads completely. Build the level from `GameManager.Instance.Level`
  in your own `Start()`.

---

## 7. Adding a real ad SDK
Create one class per platform in your **game project** (not in the kit, so the kit stays SDK-free):

```csharp
using System;
using Plunkiva.Core;

public class MyPlatformAdsProvider : IAdsProvider
{
    public bool IsInterstitialReady => /* ask the SDK */ true;
    public bool IsRewardedReady => /* ask the SDK */ true;

    public void Initialize(Action<bool> onReady) { /* init SDK */ onReady?.Invoke(true); }

    public void ShowInterstitial(Action onClosed)
    {
        // SDK.ShowInterstitial(onComplete: () => onClosed(), onError: () => onClosed());
        // RULE: onClosed must ALWAYS be called, also on error.
    }

    public void ShowRewarded(Action<bool> onFinished)
    {
        // SDK.ShowRewarded(onRewarded: () => onFinished(true), onSkippedOrError: () => onFinished(false));
    }

    public void ShowBanner(bool visible) { /* SDK banner on/off */ }
}
```

Set it once at startup, e.g. in a bootstrap script in your first scene:
```csharp
void Awake() { AdsManager.Provider = new MyPlatformAdsProvider(); }
```
Use `#if UNITY_ANDROID` / `#if UNITY_WEBGL` to pick LevelPlay/AdMob on Android and the CrazyGames/Poki SDK on web.

---

## 8. Troubleshooting
| Symptom | Cause → Fix |
|---|---|
| `CS0246: type 'X' could not be found` right after a new kit script was added | The kit lives outside the project, and Unity sometimes misses brand-new files there (it keeps compiling an older snapshot of the kit). Clear the Console and press **Ctrl+R**. If that's not enough, go to Project window → Packages → Plunkiva Core Kit → right-click → **Reimport**, or restart Unity. The code itself is fine |
| Trigger does nothing | Collider not *Is Trigger*; no Rigidbody on either object; wrong tag; 2D object vs 3D collider mix (2D and 3D physics never touch each other) |
| "has no GameManager" warning | Add a GameManager to the scene, or change the Action |
| Player can't jump (2D) | No Collider2D on the player; ground has no collider; ground too steep for *Min Ground Normal Y* |
| Player can't jump (3D) | Ground not in *Ground Layers*; collider missing |
| Text doesn't change | Assigned object has no TMP/Text component (Console warning names it) |
| Health bar doesn't move | Image *Image Type* not *Filled*, or use a Slider |
| Scene dropdown empty | Add scenes to File → Build Settings |
| Tag shows "(missing!)" | The tag was deleted from Tags & Layers; pick another |
| Buttons slots not visible | Unity UI (`com.unity.ugui`) package removed. Reinstall it |
| No vibration | Only on real Android/iOS devices; check `Haptics.Enabled` |
| Missing-reference note on the asmdef | Harmless: an optional package (e.g. Input System) isn't installed |
| Game frozen after loading | Something set `Time.timeScale = 0` and loaded without the kit; kit loaders reset it |

---

## 9. Guide for AI assistants

Read this section before writing code for a Plunkiva game.

### Step 0: find out where we are
Every game made with this kit has its own folder in **`Projects/NN-Name/`** with a `README.md` (the project file)
and a `CLAUDE.md`. At the start of every session, follow the protocol in the
[studio guide](../README.md#tracking-rules): status board → the active game's `README.md` → read its Status block and
latest Session log entry → tell the user the current step → work → tick steps, update the Status block, and add a
Session log entry.

### Ground rules
1. **Use the kit first.** Before writing a new script, check the decision table below. Do not duplicate kit features.
2. **Never edit kit files for one game.** Game-specific code goes in the game project
   (`Projects/NN-Name/Name/Assets/_Game/Scripts/`).
   Only change the kit when the improvement is reusable by every game. Then keep the [design rules](#1-design-rules),
   bump the version in `CoreKit/package.json`, and update this README (see [CLAUDE.md](CLAUDE.md)).
3. **No hard-coded values in new code either.** Expose numbers, keys, tags, sounds and references as
   `[SerializeField] private` fields with `[Tooltip]`, `[Min]`/`[Range]` and sensible defaults.
   Use `[TagSelector]` for tags and `[SceneSelector]` for scene names. Store PlayerPrefs keys in fields.
4. **Every reference is optional.** Null-check all serialized references; an empty slot must never throw.
5. **Use kit services, never raw APIs, for:** sound (`AudioManager`), ads (`AdsManager`), vibration (`Haptics`),
   effects (`Juice`/`FeedbackPlayer`), input (`InputHelper`, never `Input.*` or `Keyboard.current` directly),
   UI text/fill (`UIHelper`), scene loads (`SceneLoader` or `GameManager.Restart`).
6. **Game state goes through GameManager.** Call `Win()`, `Lose()`, `AddCoins()`; read `Level`, `IsPlaying`.
   Do not set `Time.timeScale` yourself except through Pause/Resume.
7. **Physics velocity:** use `#if UNITY_6000_0_OR_NEWER` → `linearVelocity`, else `velocity` (see Mover2D).
8. **Do not use obsolete APIs:** `FindObjectOfType` (use serialized references), `Rigidbody.velocity` on Unity 6.
9. **Pooled objects** reset state in `OnEnable`, not `Start`.
10. **Always tell the user which Inspector fields must be assigned** after you add a component.

### Decision table: "I need…"
| Need | Use |
|---|---|
| Win / lose / restart / next level / pause | `GameManager` |
| Level number, coins | `GameManager.Instance.Level / Coins / AddCoins / TrySpendCoins` |
| Menu / HUD / win / lose screens | `GameManager` panel slots |
| Button actions | `GameManager` / `SceneLoader` button arrays (auto-wired) |
| Show a number in UI | `GameManager` text slots, or `UIHelper.SetText` |
| Health bar | `Health` → Health Bar slot |
| Go to another scene | `SceneLoader` (dropdown) |
| Play a sound | `AudioManager.PlaySound(clip)` or an AudioClip slot on a kit component |
| Background music | `GameManager` Music slot or `AudioManager.PlayMusic` |
| Sound + vibration + pop + shake + particles in one go | `FeedbackPlayer.Play()` |
| Vibration | `Haptics.Play(HapticType)` |
| Character movement 2D / 3D | `Mover2D` / `Mover3D` |
| Mobile on-screen controls | write `InputHelper.VirtualAxis`, call `Mover.Jump()` |
| Taps / clicks on objects | `InputHelper.PointerDown` + `PointerOverlap2D` / `PointerRaycast3D`, skip if `IsPointerOverUI()` |
| Camera follow | `CameraFollow` |
| Something happens on touch | `TriggerEvents` (built-in Action or events) |
| Hit points | `Health` |
| Hurt on touch | `DamageOnTouch` |
| Spawn over time | `Spawner` (+ `PrefabPool` for many objects) |
| Many short-lived objects | `PrefabPool` + `AutoDestroy (Disable Instead)` |
| Spinning things | `Rotator` |
| Ads | `AdsManager.ShowInterstitial / ShowRewarded` |
| Save custom data | `SaveSystem.Save / Load` with a key from a serialized field |
| A new global service | inherit `Singleton<T>`, setup in `OnInitialize()` |
| Separate progress per difficulty / mode | `GameManager.UseLevelSaveKey(key)` in Awake |
| In-app purchases (coins, No Ads) | `StoreService` (+ a provider class in the game) |
| Interstitials every N levels / N retries | `AdPacing` |
| Second chance / continue after losing | `GameManager.Revive()` |
| Button press feel | `UIPressSquish` |
| Panel / popup pop-in | `UIPopIn` (on the card) |
| Idle life on logos, icons, letters | `UIBob` / `UIHop` |
| Settings / shop / level-select overlay | `UIPopup` |
| Smooth scene (re)load | `ScreenFader` |
| Menu background animation | `UIRain` |
| Extra coin / level texts | `UICoinsLabel` / `UILevelLabel` |
| Random funny win/lose lines | `UIRandomText` |
| One-time reward button | `UIOneShotButton` |
| 2D background that fits every screen | `CoverCamera` |
| Portrait / landscape game in any browser or window size | `AspectFrame` |
| Ring burst on merge / impact / pickup | `ShockwaveRings.Play` |
| Aim line, trajectory or "lands here" dots | `MarchingDots.Show / Hide` |
| "About to lose" warning (line + red screen edges) | `DangerPulse.Level` |
| Twinkling stars, sparkles on icons | `Twinkle` |
| Clouds or props drifting across the background | `DriftLoop` |
| Placeholder sprites drawn in code | `PixelCanvas` + `Sdf` (editor) |
| Sounds that climb in pitch during a combo | `AudioManager.PlaySound(clip, volume, Semitones(n))` |
| Big impact "lands" (freeze frame, zoom) | `Juice.HitStop` + `Juice.ZoomPunch` |
| Score / coin text that counts up | `UINumberRoll` |
| Coins flying into the counter after a reward | `UICoinFly` |
| Clouds / balloons drifting across a menu | `UIDrift` |
| ZIP a web build for itch.io or portals; per-store build settings | `BuildUtility` (editor) |
| Start a game like Tiny Rex or Mochiplop (their whole code, new art + names) | `node Templates/new-game.js <template> "<Name>" --theme Old=New` (studio repo, see Templates/README.md) |
| Start a new game (folders, ads/store scripts, legal pages online, links) | Tools → Plunkiva → Set Up New Game (offered on first open) |
| Studio intro at app start | `StudioSplash` (automatic; nothing to do) |
| Loading screen between boot and the game | `UILoadingScreen.Begin(scene, options)` |
| Iso / town camera: pan, pinch, zoom out to fit, frame a room above a panel | `IsoCamera` (+ `UISafeArea.ScreenAreaBetween`) |
| Notches / safe area; UI that fits tall phones and tablets | `UISafeArea`, `UIAdaptiveScaler` |
| Store builds (Google Play AAB, APK, itch.io, CrazyGames) with checks | Tools → Plunkiva → Build (`StoreBuilds`) |
| Real ads (AdMob + consent), purchases (Google Play), CrazyGames ads | Tools → Plunkiva → Add Platform Scripts · `PlatformConfig` · `PrivacyOptions` |
| Crash-safe save file | `SaveFile` |
| Privacy policy + terms pages to host; the studio's contact e-mail | Tools → Plunkiva → Legal Pages (`LegalPages`, editor) · `StudioInfo.ContactEmail` |

### Template for a new game script
```csharp
using UnityEngine;
using Plunkiva.Core;

/// <summary>What this does, what it needs, how to set it up.</summary>
public class ExampleTapTarget : MonoBehaviour
{
    [Tooltip("Coins given when tapped.")]
    [Min(0)] [SerializeField] private int coinReward = 1;

    [Tooltip("Optional feedback played when tapped.")]
    [SerializeField] private FeedbackPlayer tapFeedback;

    [Tooltip("Optional. Empty = Camera.main.")]
    [SerializeField] private Camera targetCamera;

    private Collider2D col;

    private void Awake() => col = GetComponent<Collider2D>();

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (!InputHelper.PointerDown || InputHelper.IsPointerOverUI()) return;
        if (col == null || InputHelper.PointerOverlap2D(targetCamera) != col) return;

        if (GameManager.Instance != null) GameManager.Instance.AddCoins(coinReward);
        if (tapFeedback != null) tapFeedback.Play();
    }
}
```

### Checklist before finishing a task
- [ ] Compiles with no errors **and no warnings** in the Unity Console.
- [ ] No magic numbers/strings in code; all tunables are Inspector fields with tooltips.
- [ ] All serialized references null-checked.
- [ ] Works with both input systems (only `InputHelper` used).
- [ ] Told the user exactly which components to add and which fields to assign.
- [ ] If the kit changed: version bumped, README updated (this file is the single source of truth).
