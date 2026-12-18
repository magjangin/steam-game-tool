[한국어](../docs/12-MelonLoader-작업-기록.md) · [English](12-MelonLoader-작업-기록.md) · [日本語](../docs-ja/12-MelonLoader-작업-기록.md) · [简体中文](../docs-zh-CN/12-MelonLoader-작업-기록.md)

> This is a translation of the Korean document.

# 12. MelonLoader Work Log

> Record of actual MelonLoader installations and replacements performed on a real library using this repository's tool. Rules and behavior are in [11-MelonLoader installation](11-MelonLoader-설치.md).
> Dates and counts reflect the library at that time. The "session scratchpad" was a temporary folder from the Claude Code session where the work was done and no longer exists.

## Live Installation Test (2026-09-21, with user permission)

Ran the app's `OnMelonAutoClick` as-is (headless). View was old legacy, only Cuphead was checked, and replace was on.
Because the rule at that time mistakenly specified `0.6.1`, Cuphead was **replaced from `0.7.1 → 0.6.1`**. The installation process itself ran cleanly:

- Confirmation dialog: `설치 대상 1개 (0.6.1 x64 1)`, `Cuphead (0.6.1 x64)  [교체 0.7.1 → 0.6.1]`
- Downloaded v0.6.1 `MelonLoader.x64.zip`: 22,743,856 bytes; both size and SHA-512 matched.
- Status line: `MelonLoader 설치 완료 1개(교체 1) · 건너뜀 0개 · 실패 0개`
- State after install:
  - `MelonLoader\...\MelonLoader.dll` became `0.6.1`.
  - `dobby.dll` and `NOTICE.txt` were added at the root.
  - `Mods\CupheadMods.dll` and `UserData` were untouched, with no `*.replaced-*` leftovers. All 213 files from the zip were present.

**Rollback:** After correcting the rule to `0.7.1`, restored Cuphead to its original state from a backup taken before the test.
- Removed `dobby.dll`, `NOTICE.txt`, and `MelonLoader\` added by `0.6.1`.
- After restore, `version.dll` hash, root file list, and all 104 files in `MelonLoader\` matched their pre-test state.
- Planning again showed Cuphead skipped as `이미 MelonLoader 있음 (0.7.1)`.

**Post-restore launch check (2026-09-21 19:09, run by user):** `Latest.log` recorded `MelonLoader v0.7.1`, `Unity Version: 2017.4.9f1`, `Melon Assembly loaded: '.\Mods\CupheadMods.dll'`, `1 Mod loaded.`, and `Cuphead Trainer Loaded!`, exiting cleanly (`Preferences Saved!`).
The only line containing `Exception` was `AccessTools.Method: Could not find method for type System.Exception and name PrepForRemoting`, which also appeared identically in the 9/14 log and is a warning, not an error.

## Batch Replacement of 13 Version Mismatches (2026-09-21, user request)

The user requested: "Set LiEat to 0.7.1 as well, and replace games with a different version installed."
Accordingly, checked only the 13 games already installed with versions differing from the rules and ran `OnMelonAutoClick` (headless, view `전체 Unity`, replace default on).
**Did not perform new installations on games without MelonLoader.**

- Pre-flight check: none of the target games were running. Backed up `version.dll`, `dobby.dll`, `NOTICE.txt`, and `MelonLoader\` for all 13 games (442 MB, session scratchpad `replace-backup`).
- Downloaded zips: v0.7.3 x64/x86, v0.7.1 x86 (reused v0.7.3 x64 already cached).
- Status line: `MelonLoader 설치 완료 13개(교체 13) · 건너뜀 0개 · 실패 0개`
- Results:

| Game | Before → After |
|---|---|
| Dunjungle, Egging On, Going Under, Guidus Zero, Hollow Survivors, Ira, PROJECT TACHYON, Tower Hunter, Wild Bastards | 0.7.1 → 0.7.3 x64 |
| Panta Rhei | 0.7.1 → 0.7.3 x86 |
| Slayer : the Demon Haunted World | 0.7.2.2385(nightly) → 0.7.3 x64 |
| 幻想乡妖怪塔防 ~ Touhou Monster TD | 0.7.2 → 0.7.3 x64 |
| LiEat (old legacy) | 0.7.3 → 0.7.1 x86 |

- All 13 received every file from the zip, `Mods` lists matched pre-replacement state (including 1 mod in Touhou Monster TD), and no `*.replaced-*` leftovers remained.
- Re-planning showed 0 version mismatches and increased `이미 MelonLoader 있음` from 146 to 159.
- **Individual games were not launched.**

## Removing MelonLoader from 10 Old Legacy Games (2026-09-21, user choice)

After removing old legacy from auto install, the user also chose `"10개 전부 제거"` ("Remove all 10") for those already installed. This was a one-off manual operation, not a tool feature.

- Targets (all 0.7.1): Adventures of Chris, ARIA CHRONICLE, Cuphead, Dandara, ICEY, Joggernauts, LiEat, Mages of Mystralia, The Last Tinker, 永遠消失的幻想鄉.
- Verified none of the target games were running. Backed up `version.dll` and `MelonLoader\` for all 10, verified hashes and file counts, then deleted them. Backup was stored in session scratchpad `legacy-remove-backup`.
- Result: all 10 no longer have `version.dll` or `MelonLoader\`. `Mods`, `Plugins`, `UserData`, and `UserLibs` kept identical file lists and sizes as before removal.
- Cuphead's `Mods\CupheadMods.dll` (Cuphead Trainer) remains, but does not load without MelonLoader.

## Not Auto-Installing Games Manually Removed by the User (2026-09-21, user choice)

The user deliberately removed MelonLoader from games where the mod loader did not work, citing examples such as Paper Animal Adventure, Menherarium, and Skul.
However, auto install saw those games as "no MelonLoader" and reinstalled it: Skul received 0.7.3 again in the 19:44 batch install and failed at 19:52 with `Failed to invoke the managed init function`.

- Detection rule: `UserLibs\` is created on MelonLoader's first run and `Mods\`, `Plugins\`, `UserData\` are created on install, and all remain after removing the loader. `Mods\` or `UserData\` alone is not treated as sufficient (may belong to the game itself).
- Measured: 16 games matched this rule, and all 16 had all four folders. 11 were already excluded as old legacy; the remaining 6 became newly skipped: Cursed to Golf, Menherarium: Deadly Dice, Mushroom Island Work Diary, Paper Animal Adventure, Skul: The Hero Slayer, Viewfinder.
- For Skul, at the user's choice, the `version.dll` and `MelonLoader\` installed at 19:44 were moved to the Recycle Bin. `Mods`, `Plugins`, `UserData`, and `UserLibs` (4/30) remain untouched.
- To reinstall later, use `zip 직접 선택…` ("Choose zip manually…").

## Replacing 46 `0.7.3` CI Builds (2026-09-21, after user feedback → `"46개 모두 교체"`)

The user pointed out: "Halchemist wasn't replaced—it's 0.7.3." Halchemist had `v0.7.3-ci.2497 Open-Beta` (DLL `0.7.3.2497`, built 4/17), which is a CI build released before stable v0.7.3 (DLL `0.7.3.0`, built 5/15), yet the tool treated it as "≥ 0.7.3" and skipped it. Fixed the comparison ([11-MelonLoader installation](11-MelonLoader-설치.md), "Already installed games") and replaced them.

- Targets: 46 games with 0.7.3 CI builds installed (`0.7.3-ci.2446`: 25, `ci.2466`: 1, `ci.2497`: 20). The 5 `0.8.0` CI builds were left untouched here and downgraded below under "Downgrading 5 `0.8.0` CI Builds to `0.7.3`". No fresh installations were run.
- Method: planned with the app's `PlanAuto` (replace on), selected only those 46, and invoked `InstallAll`.
- Backup: backed up `version.dll`, `dobby.dll`, `NOTICE.txt`, and `MelonLoader\` for all 46 into the session scratchpad (2.3 GB), then moved them to the Recycle Bin at user request after verifying the replacement, along with earlier backups (`replace-backup`, `legacy-remove-backup`, etc.).
- Result: all 46 now have `MelonLoader.dll` and `version.dll` at `0.7.3.0`. No `*.replaced-*` leftovers remained, and no files changed in `Mods`, `Plugins`, `UserData`, or `UserLibs` after replacement started. Post-replacement library distribution: `0.7.3`: 629 · `0.8.0-ci.2548`: 3 · `0.8.0-ci.2576`: 2.
- **Individual games were not launched.**
- Around the same time, Paper Animal Adventure's `version.dll` and `MelonLoader\` disappeared (folder mtime 20:08) because the user manually deleted them (see "Not Auto-Installing Games Manually Removed by the User" above).

## Downgrading 5 `0.8.0` CI Builds to `0.7.3` (2026-09-21, user choice `"5개 모두 0.7.3"`)

The user wanted every game in MelonLoader Installer to show `v0.7.3`. Accordingly, the 5 games with `0.8.0-ci` were also downgraded to stable `0.7.3`, and the rule was updated to "always replace CI builds" ([11-MelonLoader installation](11-MelonLoader-설치.md), "Already installed games").

- Targets: MOMO Crash (`0.8.0-ci.2576`, no mods), Repit (`0.8.0-ci.2548`), With the Devilish Her… (`0.8.0-ci.2576`), Yokai Art 2 (`0.8.0-ci.2548`), Yokai Art: Night Parade (`0.8.0-ci.2548`). The last 4 each had 1 user-created mod with logs showing they had loaded on 0.8.0.
- Pre-replacement compatibility check: checked all MelonLoader and `0Harmony` types and members referenced by the 4 mods (14–28 references each) against the stable `0.7.3` `net35` DLL by name and parameter count—0 missing. Although the mods reference `MelonLoader 0.8.0.x`, the assembly is not strong-named so it loads across versions; `0Harmony` is `2.10.2.0` in both. **Games were not launched to verify.**
- Backup: session scratchpad `ci-check\v080-replace-backup` (257 MB), to be deleted once mods are confirmed working.
- Result: all 5 are now `0.7.3.0` with `Mods` etc. intact. Reopening MelonLoader Installer showed all 669 installed games at `v0.7.3`.
- Note: MelonLoader Installer reads the game list once at launch, so an already-open window continues showing the old version—which is why a window opened at 20:06 still showed replaced games as `0.7.3-ci`.

## Measurement (2026-09-21, planned only without installing, after removing old legacy from auto install)

831 games under `전체 Unity` ("All Unity") and `게임만` ("Games only"). Results are identical with replace on or off:

| | Count |
|---|---:|
| Install (all 0.7.3) | 569 (x64 513 · x86 56) |
| MelonLoader already installed (matches rule) | 149 |
| Old legacy Mono — not auto-install target | 107 |
| Different version installed | 0 |
| Low confidence · no exe · BepInEx | 5 · 1 · 1 |

GUNVOLT RECORDS Cychronicle (0.7.3) matches the rule and stays as-is; Cuphead is old legacy and is left untouched.

Version distribution of 153 already-installed MelonLoader folders (`MelonLoader.dll` `ProductVersion`):
`0.7.3`: 79 · `0.7.3.2446`: 25 · `0.7.3.2497`: 20 · `0.7.1`: 19 · `0.8.0.2548`: 4 · `0.8.0.2576`: 2 · `0.7.2.x`: 4.

## Next Documents

- Rules and safeguards → [11-MelonLoader installation](11-MelonLoader-설치.md)
