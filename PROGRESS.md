# Tiny Rex: Dino Town · Progress

Unity 6.6 (6000.6.11f1) · URP · Android first (portrait) · Plunkiva Studio

## Phases
| # | Phase | Status |
|---|---|---|
| 1 | Foundation: setup, GameRoot, EventBus, BigNumber, Economy, SaveSystem, EditMode tests | Code done, compiles clean; waiting for the Unity check below |
| 2 | Look & feel prototype (toon shader, lighting, iso camera, island, Nursery) | Not started |
| 3 | Dinos (procedural placeholder dinos, NavMesh, needs, utility AI, life stages) | Not started |
| 4 | Buildings & economy loop (7 buildings, stations, staff, managers, unlocks) | Not started |
| 5 | UI & juice (HUD, panels, floating text, coin fly, VFX, boost, offline popup, hatch reveal) | Not started |
| 6 | Progression & polish (tutorial, balancing, Android build, profiling) | Not started |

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
- **Editor menus**
  - **Tiny Rex → 1. Project Setup:**
    - creates the folder structure;
    - deletes the template content (`Assets/Welcome`, `SampleScene`);
    - sets the Player Settings: Plunkiva Studio / Tiny Rex / `com.plunkivastudio.tinyrex` / 0.1.0 / Portrait.
  - **Tiny Rex → 2. Build Boot Scene:**
    - creates `EconomyConfig` and `SaveConfig` only if missing;
    - generates `Scenes/Boot.unity` with GameRoot wired;
    - puts it first in the build list;
    - safe to re-run.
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
2. **Tiny Rex → 1. Project Setup (folders, template cleanup, Player Settings)**
3. **Tiny Rex → 2. Build Boot Scene**
4. **Window → General → Test Runner → EditMode → Run All.** Expected: all green.
5. Open `Assets/_Game/Scenes/Boot.unity` and press Play. Expected:
   - 0 Console errors and 0 warnings;
   - after stopping, `tinyrex_save.json` exists in `Application.persistentDataPath`
     (`%USERPROFILE%\AppData\LocalLow\Plunkiva Studio\Tiny Rex\`).
6. Commit the `.meta` files Unity generated for the new scripts and folders.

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

## Known issues / notes
- The Unity project folder is still named `Ghost Hotel Tycoon`. Rename it when convenient
  (close Unity first; the Core Kit path is absolute, so nothing breaks).
- The studio docs in `D:\Plunkiva Studio\Projects\09-GhostHotel\` still describe the ghost-hotel design. They were
  left untouched on request and should be updated or renamed once the game is confirmed.
- Name check (2026-12-08): no game called "Tiny Rex: Dino Town" was found. A small itch.io virtual-pet game called
  "Dino Town" exists, so check the stores again before publishing.
