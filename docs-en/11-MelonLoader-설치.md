[한국어](../docs/11-MelonLoader-설치.md) · [English](11-MelonLoader-설치.md) · [日本語](../docs-ja/11-MelonLoader-설치.md) · [简体中文](../docs-zh-CN/11-MelonLoader-설치.md)

> This is a translation of the Korean document.

# 11. Batch MelonLoader Installation

Installs MelonLoader onto checked games. There are four methods, all in the `MelonLoader 설치` ("Install MelonLoader") menu: **Auto install and Install chosen version target all Unity games regardless of the current view**, while **Choose zip manually and Install custom build target the current view list**. All of them respect `게임만` ("Games only") and per-game checkboxes.

| Menu Item | Zip | Version |
|---|---|---|
| `최신 버전 자동 설치…` (Auto install latest…) | Downloaded from GitHub releases (reused once cached) | **MonoBleedingEdge & IL2CPP games only**, latest stable release ≥ 0.7.3. Skips old legacy Mono |
| `버전 선택 설치… (0.6~0.7)` (Install chosen version… 0.6–0.7) | Downloaded from GitHub releases (`v0.7.4`–`v0.6.0`, including prerelease) | **MonoBleedingEdge & IL2CPP games only**, installs the exact chosen version while keeping all safety exclusions |
| `zip 직접 선택…` (Choose zip manually…) | A zip you already have (nightly, etc.) | Uses the chosen zip on all checked games (including old legacy). No version rule, no network |
| `직접 만든 빌드 설치… (0.7.4·0.7.5)` (Install custom build…) | A build added with `직접 만든 빌드 추가…` (Add custom build…) | **MonoBleedingEdge & IL2CPP games only**, installs the exact chosen build. Same exclusions as Install chosen version. No network |

These are the only places in the tool that write to game folders (`MelonLoaderInstaller.cs`) or use the network (`MelonReleaseClient` in `MelonLoaderReleases.cs`).
The implementation took inspiration from `MelonLoaderService.cs` in the same author's `muse dash tool` project and adapted it for batch installation (see "Differences from muse dash tool" below).
Records of real installations and replacements on a real library are kept separately in [12-MelonLoader work log](12-MelonLoader-작업-기록.md).

## How to Use

1. Scan. Auto install inspects all Unity games regardless of which view is active, because the per-game rule selects only MBE & IL2CPP. Only "Choose zip manually…" narrows its target via `보기` ("View").
   - Previously, auto install was also tied to the active view—causing batch install from the `MonoBleedingEdge` view (486 games) to miss 79 IL2CPP games such as Gestalt: Steam & Cinder (2026-09-21, reported by user).
2. Uncheck the box on the left for any game you want to skip. The `MelonLoader 설치 대상` ("MelonLoader install targets") checkbox above the list checks or unchecks all games in the **current view** (checks all if only some are checked), showing `checked / total` next to it. Unchecked states persist across rescans and reset when the app closes.
3. `다른 버전이 설치된 게임도 교체` ("Also replace games with a different version installed") at the bottom of the `MelonLoader 설치` menu is **on by default** (user request, 2026-09-21). Click it to turn it off if you want to leave already-installed games untouched; clicking keeps the menu open.
4. Click `MelonLoader 설치 ▸ 자동 설치…` or `MelonLoader 설치 ▸ zip 직접 선택…`.
5. Review the version rules, install/replace targets, and skipped games + reasons in the confirmation dialog, then click `N개 설치` ("Install N").

## Version Rules (Auto Install)

`MelonVersions.For(game)` — defined by the user (2026-09-21):

| Game | Rule | Choice on 2026-09-21 | Rationale |
|---|---|---|---|
| MonoBleedingEdge · IL2CPP | **Latest stable release ≥ 0.7.3** | v0.7.3 | User rule: GUNVOLT RECORDS Cychronicle (Unity 2021.3, MBE) requires 0.7.3 or later |
| Old legacy Mono (`_Data\Mono`, .NET 3.5 runtime) | **Do not auto install** — skipped as `구형 레거시 Mono — 자동 설치 대상 아님` ("Old legacy Mono — not an auto-install target"). Already-installed MelonLoader is also left untouched | — | User decision: "Only auto-install 0.7.3 for cases like Cychronicle" |

The rule changed twice before settling here (2026-09-21):
1. Initially 0.6.1 was assigned to old legacy, which the user corrected: "Cuphead uses 0.7.1."
2. Next, running LiEat showed that the Steam edition of LiEat uses Unity **only for its launcher (`LiEat_Launcher.exe`, Unity 5.4, x86)**, while the main game `EN\LiEat1~3\Game.exe` uses WOLF RPG Editor—so even if MelonLoader launches, the main game cannot be modded.
3. Because old legacy includes games like this, the user decided to exclude old legacy from auto install.

- "Old legacy" uses the same criterion as the `Mono (구형 레거시 - Data/Mono)` view (`SteamGame.HasLegacyMono`); `MelonVersions.For` returns `null`.
- When a newer stable release than 0.7.3 comes out, it is used automatically. Pre-releases are never used.
- To change the rule, edit `MelonVersions.For` and `MelonVersions.Modern`. `MelonRequirement` also supports an exact-version (`Exact`) rule.

## Already Installed Games

The installed version is read from `ProductVersion` (falling back to `FileVersion`) of `MelonLoader.dll` under `MelonLoader\`, stripping any `+<commit>` suffix.

| State | Replace Off | Replace On |
|---|---|---|
| Matches rule (auto) / same version as zip (manual) | Skipped `이미 MelonLoader 있음` ("MelonLoader already installed") | Skipped |
| Differs from rule / different version from zip | Skipped `다른 버전이 설치됨` ("Different version installed", shown as e.g. `0.7.1 → 0.7.3` in dialog) | **Replaced** |
| Version unreadable | Skipped `이미 MelonLoader 있음` ("MelonLoader already installed") | **Replaced** |
| Same version but a different build (custom ↔ official) | Skipped `같은 버전의 다른 빌드가 설치됨` ("A different build of the same version is installed") | **Replaced** — only for Install custom build and Choose zip manually |
| Both proxy DLLs (`version.dll` & `winhttp.dll`) missing | Skipped `프록시 DLL(version.dll·winhttp.dll) 없음 — 교체를 켜면 복구합니다` | **Recovered (replaced)** — reinstalled even if version matches |

- **CI (nightly) builds are treated as pre-release test builds of the same stable version number** (`MelonVersions.AtLeast`). Ordering is `0.7.3-ci.2497 < 0.7.3 < 0.8.0-ci.2548`. Furthermore, **auto-install rules are satisfied only by stable releases** (`MelonRequirement.IsSatisfiedBy`). Any CI build regardless of version number is a replacement target, so even `0.8.0-ci` is replaced by the latest stable release (currently `0.7.3`)—the user decided to standardize all games on stable releases (2026-09-21).
  - CI builds put the build number in the fourth segment of the DLL version (`0.7.3.2497`), while stable releases have `0` (`0.7.3.0`, verified from v0.7.1 & v0.7.3 zips). The confirmation dialog displays it as `0.7.3-ci.2497` matching MelonLoader logs.
  - Previously `0.7.3.2497` was compared as higher than `0.7.3`, causing 46 games with 0.7.3 CI builds (Halchemist, etc.) not to be replaced (2026-09-21, reported by user).
- **When replacing**, only `version.dll`, `winhttp.dll`, `dobby.dll`, `NOTICE.txt`, and `MelonLoader\` are swapped; `Mods`, `Plugins`, `UserData`, and `UserLibs` are kept intact. 0.6.x zips place `dobby.dll` and `NOTICE.txt` at the root, while v0.7.3 and earlier use `version.dll` and v0.7.4+ use `winhttp.dll`; all are treated as MelonLoader files and cleaned up across version changes.
- Before replacing, old files are moved to `*.replaced-xxxxxxxx` instead of deleted—deleted if the new install succeeds, restored if it fails.
- If `version.dll` or `winhttp.dll` exists without `MelonLoader\`, it is skipped even when replacement is on, because it may be another mod's proxy.

## Custom Builds

Keeps MelonLoader builds you compiled from modified source and installs them on many games (user request, 2026-12-24). No network is used.

1. Pick a folder with `직접 만든 빌드 추가…` (Add custom build…). The MelonLoader repository, `Output`, `Release`, or `win-x64`/`win-x86` all work, and so does a folder containing `MelonLoader*.zip`.
2. Pick a version in `직접 만든 빌드 설치…` (Install custom build…). The rest is the same as the other methods (confirmation window → install).

- Builds are stored as `%LOCALAPPDATA%\SteamGameTool\MelonLoader\custom\<version>\MelonLoader.x64.zip` and `MelonLoader.x86.zip`. Adding the same version and bitness again replaces the old one. steam-game-tool-rs uses the same folder.
- **`custom\` is not a cache that can be downloaded again.** If you delete it, MelonLoader has to be rebuilt.
- The v0.7.4 and v0.7.5 builds stored now use `version.dll` as the proxy DLL instead of the official `winhttp.dll`, because Windows Defender once blocked the `winhttp.dll` of official v0.7.4. They also fix the overflow that stopped assembly generation on 32-bit IL2CPP games.
- Custom and official builds share a version number, so whether the installed one is the same build is decided by the **size and CRC-32 of the proxy DLL and `MelonLoader.dll`**.
- A `MelonLoader\` folder that has been run in a game (it has `Latest.log`, `Logs`, `Il2CppAssemblies` or `Managed`) is refused, because it contains files specific to that game.
- **To go back to the official build**, pick the official zip with `zip 직접 선택…` (Choose zip manually…). Auto install and Install chosen version only look at the version number, so they treat a custom build with the same number as already installed and skip it.

## GitHub Downloads

- Uses `GET https://api.github.com/repos/LavaGang/MelonLoader/releases?per_page=100` (User-Agent required; unauthenticated limit 60 requests/hour). The release list is fetched only when clicking the button, never at startup.
- Only assets named strictly `MelonLoader.x64.zip` and `MelonLoader.x86.zip` are used.
- Each needed `(version, bitness)` combination is downloaded **only once** and reused across all games. As of 2026-09-21 across all Unity games, that was 2 files (v0.7.3 x64 & x86, ~38 MB).
- Downloaded zips are stored in `%LOCALAPPDATA%\SteamGameTool\MelonLoader\<tag>\`. If the file size matches release metadata, it is reused without re-downloading.
- File size is always verified. `.sha512` assets only exist up through v0.7.0, so SHA-512 is checked only for those releases. **v0.7.3, used by the current rule, has no `.sha512` asset, so only size is checked.**
- `.sha512` encoding varies by release: v0.7.0 is 128-byte ASCII, while v0.6.1 is 258-byte UTF-16 LE with BOM. `ReadSha512` handles both and aborts installation if unreadable.
- Downloaded zips also pass through the "Zip" checks below.
- If GitHub cannot be reached, installation does not proceed and prompts the user to use `zip 직접 선택…` ("Choose zip manually…").

## Zip

- The zip root must contain `version.dll` (v0.7.3 or earlier) or `winhttp.dll` (v0.7.4+) and `MelonLoader/`. Source code zips (whose top level is a `MelonLoader-<version>/` folder, such as `MelonLoader-0.6.5.1.zip`) are rejected.
- Bitness is read from the PE header of the proxy DLL (`version.dll` or `winhttp.dll`) inside the zip, not from the filename. Selecting two zips of the same bitness is rejected.
- Version comes from the release tag in auto install, or from `MelonLoader.dll` inside the zip when chosen manually.
- Mono and IL2CPP use the same zip. On IL2CPP games, MelonLoader downloads its required files on first launch.

## Install Location

Installs into the **folder containing the representative player's executable** chosen during detection (`SteamGame.MainPlayer.ExecutablePath`).
For nested games, it installs into the inner folder, displayed as `→ <subpath>` in the confirmation dialog.

## Skip Cases

Evaluated top-to-bottom; only the first matching reason is shown:

| Reason | Condition |
|---|---|
| `대표 실행 파일을 찾지 못함` (Representative executable not found) | Representative player has no `<name>.exe` next to `<name>_Data` (e.g., Chrono Ark's exe is separately in `x64\Master\`) |
| `대표 실행 파일이 확실하지 않음` (Representative executable uncertain) | Representative player confidence is `low` — selected by size/path tiebreak or bundled build |
| `BepInEx 설치됨` (BepInEx installed) | `BepInEx\` folder or `doorstop_config.ini` exists |
| `MelonLoader 가 아닌 프록시 DLL(version.dll·winhttp.dll) 있음` (Non-MelonLoader proxy DLL exists) | `version.dll` or `winhttp.dll` exists without `MelonLoader\` |
| `안티치트 폴더 있음` (Anti-cheat folder present) | `EasyAntiCheat\` or `BattlEye\` in target folder or install root |
| `실행 파일 비트수를 읽지 못함` (Could not read exe bitness) | Exe is not an x86 or x64 PE |
| `구형 레거시 Mono — 자동 설치 대상 아님` (Old legacy Mono — not auto-install target) | Old legacy Mono (`HasLegacyMono`) during auto install; does not apply to `zip 직접 선택…` |
| `MelonLoader를 지운 흔적 있음 — 자동 설치 안 함` (Traces of removed MelonLoader — skip auto install) | During auto install, `MelonLoader\` is absent yet `UserLibs\` exists or all three of `UserData\`, `Mods\`, `Plugins\` exist (`MelonTarget.WasRemoved`); does not apply to `zip 직접 선택…` |
| `이미 MelonLoader 있음` / `다른 버전이 설치됨` (Already installed / different version) | See "Already installed games" table above |
| `규칙에 맞는 릴리스가 GitHub에 없음` (No matching release on GitHub) | No release satisfies the rule during auto install |
| `맞는 x86(x64) zip 없음` (No matching x86/x64 zip) | No zip for the game's bitness (not chosen manually, or missing from release) |
| `이 x86 zip 을 넣으면 32비트 게임이 시작하자마자 꺼짐` (This x86 zip makes 32-bit games exit at startup) | A 32-bit game, and the zip's proxy DLL forwards system DLLs through `\\?\GLOBALROOT\SystemRoot\System32\` (used since v0.7.5). In a 32-bit process this path is not redirected to `SysWOW64`, so 64-bit DLLs are opened and the game exits with `0xC000007B`. Confirmed on 2026-12-24 by building the upstream v0.7.5 source with the official CI options (the released zip itself was not downloaded and tested). It is detected by content, not by version number, so a fixed upstream release installs normally. The stored custom v0.7.5 is fixed to use `SysWOW64` |
| `zip 안의 파일과 같은 이름이 이미 있음` (Conflicting file already exists) | A file from the zip already exists in the target folder (excluding files slated for replacement) |

Why `low` confidence is skipped: during the 2026-09-21 check, 2 out of 5 `low`-confidence games pointed to the wrong folder—The Long Dark pointed to `tld_dlc\wintermute`, and CUSTOM ORDER MAID 3D2 It's a Night Magic pointed to `dlc\enpublic\inm_update\inm_update\data`. Detection rules were left unchanged; install on those games manually.

Why "traces of removed MelonLoader" is skipped: `UserLibs\` is created on MelonLoader's first run and `Mods\`, `Plugins\`, `UserData\` are created on install, and all remain if the loader is removed. This rule was added because batch install previously reinstalled MelonLoader onto games where the user had deliberately removed it after mods didn't work ([12-MelonLoader work log](12-MelonLoader-작업-기록.md)). `Mods\` or `UserData\` alone is not treated as a trace (they can be a game's own folders).

## Safeguards

- **Never overwrites.** Files are created with `FileMode.CreateNew`. Targets for replacement (`version.dll`, `winhttp.dll`, `dobby.dll`, `NOTICE.txt`, `MelonLoader\`) are moved aside beforehand.
- **Verifies after extraction.** Checks that every file from the zip exists in the target folder; if any is missing, reports `"백신(Windows Defender 등)이 격리했을 가능성"` ("Possibly quarantined by antivirus such as Windows Defender") and treats it as a failure.
- **Rolls back on failure.** Deletes files and empty folders newly created for that game and restores the moved previous install. If anything cannot be rolled back, lists the path in the error message. Installation proceeds to remaining games.
- **Never escapes the zip root.** Fails if any zip entry points outside the target folder.
- **On success**, ensures `Mods`, `Plugins`, and `UserData` folders exist.
- **Detection results never change.** Because the scanner ignores folders containing `MelonLoader`, classification and all 6 view lists stay identical after installing or replacing.
- **Writes no log files.** Results are shown only in the status line and in a dialog if failures occurred.

## Removal

This tool has no uninstall feature. Simply delete the proxy DLL (`version.dll` or `winhttp.dll`) and `MelonLoader\` from the game folder.

## Differences from `muse dash tool`

| | `muse dash tool` | This Tool |
|---|---|---|
| Target | Single game (Muse Dash), x64 | All checked games, x64 & x86 |
| Version | User picks from combo box | Chosen per game by rule (manual zip also supported) |
| Asset lookup | Zip whose name contains `x64` | Strictly `MelonLoader.x64.zip` / `x86.zip` |
| Existing install | Always deletes and reinstalls | Replaces only when differing from rule (on by default, toggleable); moves aside and rolls back on failure |
| `version.dll`·`winhttp.dll` | Always deletes | Replaces only when `MelonLoader\` is also present |
| Download | Downloads to temp folder and deletes each time | Kept in cache and reused; verifies size (+ SHA-512 if available) |
| Post-install check & `Mods` folder creation | Yes | Adopted the same approach |

## Next Documents

- Actual install/replace records → [12-MelonLoader work log](12-MelonLoader-작업-기록.md)
- Representative player and confidence → [04-Detection logic](04-판별-로직.md), "Choosing the representative player"
- Per-member details → [05-Code reference](05-코드-레퍼런스.md), "MelonLoader"
