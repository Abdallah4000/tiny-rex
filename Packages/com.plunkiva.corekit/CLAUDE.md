# CLAUDE.md: Plunkiva Core Kit

This folder is the shared Unity package `com.plunkiva.corekit` (namespace `Plunkiva.Core`). Every Plunkiva game
links it from disk (Package Manager → Add package from disk → `package.json`), so **a change here changes every game**.

| Path | What |
|---|---|
| `README.md` | Full manual: design rules (§1), install (§2), recipes (§3), every script (§4), save keys (§5), lifetime (§6), ad SDKs (§7), troubleshooting (§8), AI guide + decision table (§9) |
| `package.json` | Package name and **version** |
| `Runtime/` | All runtime scripts, assembly `Plunkiva.Core` (`Plunkiva.Core.asmdef`, with version defines for optional packages) |
| `Editor/` | Inspector drawers (`[TagSelector]`, `[SceneSelector]`), assembly `Plunkiva.Core.Editor`, editor only |

## Using the kit from a game
Read `README.md` §9 first: use the decision table before writing any new script, and use the kit services
(`AudioManager`, `AdsManager`, `Haptics`, `Juice`, `InputHelper`, `UIHelper`, `GameManager`, `SceneLoader`) instead of raw Unity APIs.

## Changing the kit
Only for improvements that **every** game can reuse. Game-specific code stays in the game's `Assets/_Game/Scripts/`.

1. Keep the design rules in `README.md` §1: nothing hard-coded (Inspector fields with tooltips and defaults),
   no typed tag/scene names (use `[TagSelector]` / `[SceneSelector]`), every reference optional and null-checked,
   one script = one job, works in 2D and 3D, works with old Input Manager / new Input System / both,
   with or without TextMeshPro, Unity 2021.3 → Unity 6.
2. Physics velocity: `#if UNITY_6000_0_OR_NEWER` → `linearVelocity`, else `velocity`. No `FindObjectOfType`.
3. New global services inherit `Singleton<T>` and put setup in `OnInitialize()`.
4. Must compile with 0 errors and 0 warnings in the game that uses it.
5. Bump `version` in `package.json` (patch = fix, minor = new feature / new script).
6. Update `README.md`: the version table at the top, the script's §4 entry, and the §9 decision table if needed.
7. Update the *Core Kit version* in the Status block of the game you were working on.
