[한국어](../docs/README.md) · [English](README.md) · [日本語](../docs-ja/README.md) · [简体中文](../docs-zh-CN/README.md)

> This is a translation of the Korean document.

# Documentation Map

Documentation collection for `steam game tool` — an Avalonia desktop app that scans installed Steam games to determine **whether a game uses the Unity engine** and **which scripting backend (Mono / IL2CPP) it uses**, and installs MelonLoader onto selected games.

## Where to Start

| If you | Reading order |
|---|---|
| Are **seeing this tool for the first time** | [01-Overview](01-개요.md) → [02-Understanding through analogies](02-비유로-이해하기.md) |
| Want to know **why this detection is needed** | [02-Understanding through analogies](02-비유로-이해하기.md) → [04-Detection logic](04-판별-로직.md) |
| Came to **modify the code** | [03-Architecture](03-아키텍처.md) → [05-Code reference](05-코드-레퍼런스.md) |
| Think **detection results look strange** | "False positives and false negatives" and "How to verify a verdict manually" in [04-Detection logic](04-판별-로직.md) |
| Think **game counts do not match** | [09-App type detection](09-앱-종류-판별.md) |
| Are curious about **saved TXT files or scan errors** | [10-Names and export](10-이름과-내보내기.md) |
| Want to **install MelonLoader** | [11-MelonLoader installation](11-MelonLoader-설치.md) |
| Are looking for **what to improve** | [07-Improvement roadmap](07-개선-로드맵.md) |
| Find the terminology unfamiliar | [08-Glossary](08-용어집.md) |

## Document List

| Document | Contents |
|---|---|
| [01-개요.md](01-개요.md) | What the tool does, who uses it and why, and what it does not do |
| [02-비유로-이해하기.md](02-비유로-이해하기.md) | Mono/IL2CPP, scanner, and library structure explained through everyday analogies |
| [03-아키텍처.md](03-아키텍처.md) | File layout, data flow, threading |
| [04-판별-로직.md](04-판별-로직.md) | Full detection rules, representative player, depth cap, false-positive/false-negative cases |
| [05-코드-레퍼런스.md](05-코드-레퍼런스.md) | Detailed reference per file, type, and member |
| [06-빌드와-실행.md](06-빌드와-실행.md) | Build, run, publish, files written by the app, troubleshooting |
| [07-개선-로드맵.md](07-개선-로드맵.md) | Known issues and improvement tasks |
| [08-용어집.md](08-용어집.md) | Glossary for Steam, Unity, .NET, and this tool |
| [09-앱-종류-판별.md](09-앱-종류-판별.md) | Separating games from soundtracks, tools, and orphan folders; summary line |
| [10-이름과-내보내기.md](10-이름과-내보내기.md) | Name normalization, TXT format, pre-save validation, missing-entry checks against previous scans |
| [11-MelonLoader-설치.md](11-MelonLoader-설치.md) | Batch MelonLoader install: targets, version rules, skip cases, safeguards |
| [12-MelonLoader-작업-기록.md](12-MelonLoader-작업-기록.md) | Records of installations and replacements on a real library |

Working rules (user flows to preserve, completion criteria) are in [AGENTS.md](../AGENTS.md) at the repository root.

## Documentation Rules

- **Write code locations as `Type.Member`** (e.g., `UnityInspector.Walk`, `SteamScanner.Scan`). Do not write line numbers, as they shift whenever code changes.
- **When you change detection rules**, update [04-판별-로직.md](04-판별-로직.md) together with `BackendDetectionTests.cs`. This document is the basis explaining the tool's reliability.
- **When you change app type detection or the summary line**, update [09-앱-종류-판별.md](09-앱-종류-판별.md) together.
- **When you change lists, TXT export, or validation**, update [10-이름과-내보내기.md](10-이름과-내보내기.md) together.
- **When you change public APIs**, update [05-코드-레퍼런스.md](05-코드-레퍼런스.md).
- **Attach dates to measured numbers.** Libraries change continuously.
- Keep analogies only in [02](02-비유로-이해하기.md). Other documents state facts only.
