[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# steam game tool

**A Windows desktop tool that finds the Unity games in your Steam library, tells Mono and IL2CPP apart, and installs MelonLoader on the games you pick in one go.**

![Windows](https://img.shields.io/badge/platform-Windows-0078D6) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Avalonia 12](https://img.shields.io/badge/UI-Avalonia%2012-8B44AC)

Rescanning a library of 968 folders takes about 1 second. The first scan after turning on the computer can take more than a minute because the disk is actually being read (measured 2026-09-22).

## Why I made it

Unity games turn C# code into an executable in one of two ways (the scripting backend). You cannot tell them apart from the outside, but to install mods or look into the code you first need to know which one a game uses.

| | Mono | IL2CPP |
|---|---|---|
| Code inside the game | Shipped as `.dll` files, almost as the original | Converted via C++ into native machine code |
| Mod loaders | BepInEx (Mono build), MelonLoader | BepInEx (IL2CPP build), MelonLoader |
| Opening the code | Readable directly with dnSpy/ILSpy | Must be recovered with Il2CppDumper or similar |

To find this out, you have to open each game folder one by one. With hundreds of games, that is hundreds of times. This tool scans the whole library at once, produces a list, and even installs MelonLoader on the games you pick from that list.

## Key features

- **Automatic Steam library detection** — finds every library folder through the registry, common Steam install locations on each drive, and `libraryfolders.vdf`. It also finds Unity game folders kept separately at the top level of a drive. You can also specify folders yourself.
- **Unity backend detection** — tells Mono and IL2CPP apart for each game, and further splits Mono into old legacy (`_Data\Mono`) and MonoBleedingEdge. The evidence for each verdict is shown as badges.
- **Counts games only** — reads `appmanifest_*.acf` and `appcache\appinfo.vdf` to exclude soundtracks, software, tools and leftover folders. The list shows store names instead of folder names.
- **View filters and TXT export** — filters the list with 6 views. You can save the list you are currently viewing as TXT, or save all 6 lists at once.
- **Batch MelonLoader installation** — downloads the latest stable release from GitHub and installs it on the checked games. You can also pick a zip you already have and install that.

## Getting started

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Administrator rights are not required.

```bash
git clone https://github.com/magjangin/steam-game-tool.git
cd steam-game-tool
dotnet run --project "steam game tool/steam game tool.csproj"
```

To build a single exe file (about 100MB) that runs without .NET installed, use the following command. The output is created in `steam game tool\bin\Release\net10.0-windows\win-x64\publish\`.

```bash
dotnet publish "steam game tool/steam game tool.csproj" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Usage

1. **「폴더 ▸ 자동 감지」** (Folder ▸ Auto-detect) — finds your Steam libraries. If it cannot find them, pick `steamapps\common` yourself with 「폴더 ▸ 찾아보기…」 (Folder ▸ Browse…).
2. **「스캔 시작」** (Start scan) — checks each game folder for traces of Unity.
3. **「보기」** (View) — filters by one of the 6 views below. With 「게임만」 (Games only) turned on, soundtracks, tools and the like are left out.

   | View | Games shown |
   |---|---|
   | 전체 Unity 게임 (All Unity games) | All Mono and IL2CPP games |
   | Unity Mono | Mono backend |
   | Mono (구형 레거시) (Mono (old legacy)) | The `_Data\Mono` runtime of old Unity |
   | MonoBleedingEdge | The `MonoBleedingEdge\` runtime of recent Unity |
   | Unity IL2CPP | IL2CPP backend |
   | 중첩 (Nested) | Cases where a Unity game sits in a subfolder below the install folder |

4. **「저장 ▸ TXT로 저장…」** (Save ▸ Save as TXT…) or **「저장 ▸ 6개 모두 저장…」** (Save ▸ Save all 6…) — exports the list to a file.
5. **「MelonLoader 설치」** (Install MelonLoader) — see the description below.

## Installing MelonLoader

The 「MelonLoader 설치」 (Install MelonLoader) menu offers several methods. Unchecking the box on the left of the list leaves that game out.

| Menu | Target | Version installed |
|---|---|---|
| 자동 설치… (Auto install…) | Checked MonoBleedingEdge/IL2CPP games among all Unity games | The latest stable release, 0.7.3 or later, from [LavaGang/MelonLoader](https://github.com/LavaGang/MelonLoader) on GitHub |
| zip 직접 선택… (Choose zip manually…) | Checked games in the current view list | A zip you pick yourself (nightly, etc.) |
| 직접 만든 빌드 설치… (Install custom build…) | Checked games in the current view list | A build you compiled yourself and added with 「직접 만든 빌드 추가…」 (Add custom build…) |

- **It shows you first, then installs.** The confirmation window lists the games to install or replace, the games to skip, and why they are skipped.
- **Risky games are skipped.** These are games that already have BepInEx, games with an anti-cheat (EasyAntiCheat/BattlEye) folder, and games whose executable could not be identified with certainty. Auto install also skips old legacy Mono games and games showing signs that MelonLoader was removed manually.
- **Other versions are replaced.** If the installed MelonLoader is a version that differs from the rules, or a CI (nightly) build, it is replaced. In that case `Mods`, `Plugins`, `UserData` and `UserLibs` are left as they are. Turn off 「다른 버전이 설치된 게임도 교체」 (Also replace games with a different version installed) in the menu to skip replacement.
- **It rolls back on failure.** Existing files are not overwritten. If something goes wrong during installation, that game is restored to its pre-install state.
- **It picks x64/x86 automatically.** It reads the header of the game executable and uses the matching zip.

There is no uninstall feature. Delete `version.dll` and `MelonLoader\` from the game folder. The detailed rules are in [docs-en/11-MelonLoader installation](docs-en/11-MelonLoader-설치.md).

## How detection works

| What is found | Verdict |
|---|---|
| `MonoBleedingEdge\` folder | **Mono** |
| `<Game>_Data\Managed\Assembly-CSharp.dll` etc. | **Mono** |
| `<Game>_Data\il2cpp_data\Metadata\global-metadata.dat` | **IL2CPP** |
| `GameAssembly.dll` + `UnityPlayer.dll` | **IL2CPP** |

The verdict is made separately for each `<Game>_Data` folder (player). If a launcher and the main game in one folder use different backends, both badges are shown, and the list picks one representative player to classify the game. The full rules and false-positive/false-negative cases are in [docs-en/04-Detection logic](docs-en/04-판별-로직.md).

## Safety

- **Scanning does not touch game folders.** It does not write, delete or run game files. The only thing a scan writes is the scan baseline file in `%LOCALAPPDATA%\SteamGameTool\`.
- **Only MelonLoader installation changes game folders.** It changes them only when you press 「설치」 (Install) in the confirmation window.
- **The network is used only for auto install.** It downloads the MelonLoader release list and zip from GitHub. Scanning looks only at local files and the registry.

> Each game has different terms regarding mod use. Check the terms before installing, especially on online games.

## Documentation

**[→ View all documentation in docs-en/](docs-en/README.md)**

| | |
|---|---|
| [01-Overview](docs-en/01-개요.md) | What the tool does and what it does not do |
| [02-Understanding through analogies](docs-en/02-비유로-이해하기.md) | Mono/IL2CPP explained with everyday analogies |
| [03-Architecture](docs-en/03-아키텍처.md) | File layout, data flow, threading |
| [04-Detection logic](docs-en/04-판별-로직.md) | Detection rules, representative player, false-positive/false-negative cases |
| [05-Code reference](docs-en/05-코드-레퍼런스.md) | Details per type and member |
| [06-Building and running](docs-en/06-빌드와-실행.md) | Build, distribution, troubleshooting |
| [07-Improvement roadmap](docs-en/07-개선-로드맵.md) | Known issues and improvement tasks |
| [08-Glossary](docs-en/08-용어집.md) | Terms for Steam, Unity, .NET and this tool |
| [09-App type detection](docs-en/09-앱-종류-판별.md) | Separating games from soundtracks and tools |
| [10-Names and export](docs-en/10-이름과-내보내기.md) | Name normalization, TXT format, pre-save validation, missing-entry checks |
| [11-MelonLoader installation](docs-en/11-MelonLoader-설치.md) | Batch installation, version rules, replacement, skip cases, safeguards |
| [12-MelonLoader work log](docs-en/12-MelonLoader-작업-기록.md) | Records of installations and replacements on a real library |

## Development

C# / .NET 10 (`net10.0-windows`) · Avalonia 12.2.2 · direct code-behind without MVVM

```bash
dotnet test "steam game tool.slnx"
```

189 xUnit tests pin down the detection rules and the MelonLoader installation rules.

---

A personal project unaffiliated with Valve, Unity or LavaGang.
