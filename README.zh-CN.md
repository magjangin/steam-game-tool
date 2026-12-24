[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# steam game tool

**一款 Windows 桌面工具：在你的 Steam 库中找出 Unity 游戏，区分 Mono / IL2CPP，并为选中的游戏一次性安装 MelonLoader。**

![Windows](https://img.shields.io/badge/platform-Windows-0078D6) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Avalonia 12](https://img.shields.io/badge/UI-Avalonia%2012-8B44AC)

重新扫描一个包含 968 个文件夹的库大约需要 1 秒。开机后第一次扫描时，由于要实际读取磁盘，可能需要 1 分钟以上（2026-09-22 测量）。

## 为什么要做这个

Unity 游戏把 C# 代码变成可执行文件的方式（脚本后端）有两种。从外表无法区分，但要安装模组或查看代码，首先得知道是哪一种。

| | Mono | IL2CPP |
|---|---|---|
| 游戏内的代码 | 以 `.dll` 形式几乎原样存放 | 经由 C++ 转换为原生机器码 |
| 模组加载器 | BepInEx（Mono 构建）、MelonLoader | BepInEx（IL2CPP 构建）、MelonLoader |
| 打开查看代码 | 用 dnSpy・ILSpy 可直接阅读 | 需要用 Il2CppDumper 等工具还原 |

要知道这一点，就得逐个打开游戏文件夹查看。游戏有几百个，就要看几百次。本工具一次扫描整个库并生成列表，还能为从列表中选中的游戏安装 MelonLoader。

## 主要功能

- **自动检测 Steam 库** — 通过注册表、各驱动器上常见的 Steam 安装位置以及 `libraryfolders.vdf` 找出所有库文件夹。也会一并找出单独放在驱动器根目录下的 Unity 游戏文件夹。也可以手动指定文件夹。
- **判别 Unity 后端** — 为每个游戏区分 Mono 和 IL2CPP，并将 Mono 再细分为旧式遗留版（`_Data\Mono`）和 MonoBleedingEdge。判定依据以徽章形式显示。
- **只统计游戏** — 读取 `appmanifest_*.acf` 和 `appcache\appinfo.vdf`，排除原声带・软件・工具以及残留文件夹。列表中显示商店名称而不是文件夹名。
- **视图筛选与 TXT 导出** — 用 6 种视图筛选列表。可以将当前查看的列表保存为 TXT，也可以一次保存全部 6 个列表。
- **批量安装 MelonLoader** — 为勾选的游戏从 GitHub 下载最新正式版并安装。也可以选择手头已有的 zip 进行安装。

## 快速开始

需要 Windows 和 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。不需要管理员权限。

```bash
git clone https://github.com/magjangin/steam-game-tool.git
cd steam-game-tool
dotnet run --project "steam game tool/steam game tool.csproj"
```

如果要打包成无需 .NET 也能运行的单个 exe 文件（约 100MB），请使用以下命令。生成结果位于 `steam game tool\bin\Release\net10.0-windows\win-x64\publish\`。

```bash
dotnet publish "steam game tool/steam game tool.csproj" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## 使用方法

1. **「폴더 ▸ 자동 감지」**（文件夹 ▸ 自动检测）— 查找 Steam 库。如果找不到，请用「폴더 ▸ 찾아보기…」（文件夹 ▸ 浏览…）手动选择 `steamapps\common`。
2. **「스캔 시작」**（开始扫描）— 检查每个游戏文件夹中的 Unity 痕迹。
3. **「보기」**（视图）— 用下面 6 种视图之一进行筛选。开启「게임만」（仅游戏）后，原声带・工具等会被排除。

   | 视图 | 显示的游戏 |
   |---|---|
   | 전체 Unity 게임（全部 Unity 游戏） | 全部 Mono 和 IL2CPP 游戏 |
   | Unity Mono | Mono 后端 |
   | Mono (구형 레거시)（Mono（旧式遗留版）） | 旧版 Unity 的 `_Data\Mono` 运行时 |
   | MonoBleedingEdge | 新版 Unity 的 `MonoBleedingEdge\` 运行时 |
   | Unity IL2CPP | IL2CPP 后端 |
   | 중첩（嵌套） | 安装文件夹下的子文件夹中包含 Unity 游戏的情况 |

4. **「저장 ▸ TXT로 저장…」**（保存 ▸ 保存为 TXT…）或 **「저장 ▸ 6개 모두 저장…」**（保存 ▸ 全部保存 6 个…）— 将列表导出为文件。
5. **「MelonLoader 설치」**（安装 MelonLoader）— 请参阅下面的说明。

## 安装 MelonLoader

「MelonLoader 설치」（安装 MelonLoader）菜单中选择安装方式。取消列表左侧的勾选，该游戏就会被排除。

| 菜单 | 对象 | 安装的版本 |
|---|---|---|
| 자동 설치…（自动安装…） | 全部 Unity 游戏中已勾选的 MonoBleedingEdge・IL2CPP 游戏 | GitHub 上 [LavaGang/MelonLoader](https://github.com/LavaGang/MelonLoader) 的 0.7.3 及以上最新正式版 |
| zip 직접 선택…（手动选择 zip…） | 当前视图列表中已勾选的游戏 | 自己选择的 zip（nightly 等） |
| 직접 만든 빌드 설치…（安装自制构建…） | 当前视图列表中已勾选的游戏 | 自己编译并用「직접 만든 빌드 추가…」（添加自制构建…）存入的构建 |

- **先展示再安装。** 确认窗口中会列出要安装・替换的游戏、要跳过的游戏以及跳过的原因。
- **跳过有风险的游戏。** 包括已装有 BepInEx 的游戏、存在反作弊（EasyAntiCheat・BattlEye）文件夹的游戏，以及无法确定可执行文件的游戏。自动安装还会跳过旧式遗留版 Mono 游戏和有手动删除 MelonLoader 痕迹的游戏。
- **替换其他版本。** 如果已安装的 MelonLoader 版本与规则不符，或是 CI（nightly）构建，则进行替换。此时 `Mods`・`Plugins`・`UserData`・`UserLibs` 保持不变。关闭菜单中的「다른 버전이 설치된 게임도 교체」（同时替换已安装其他版本的游戏）即不会替换。
- **失败时回滚。** 不会覆盖现有文件。安装过程中出现问题时，会把该游戏恢复到安装前的状态。
- **自动选择 x64・x86。** 读取游戏可执行文件的文件头，使用匹配的 zip。

没有卸载功能。从游戏文件夹中删除 `version.dll` 和 `MelonLoader\` 即可。详细规则见 [docs-zh-CN/11-安装 MelonLoader](docs-zh-CN/11-MelonLoader-설치.md)。

## 判别方式

| 发现的内容 | 判定 |
|---|---|
| `MonoBleedingEdge\` 文件夹 | **Mono** |
| `<游戏>_Data\Managed\Assembly-CSharp.dll` 等 | **Mono** |
| `<游戏>_Data\il2cpp_data\Metadata\global-metadata.dat` | **IL2CPP** |
| `GameAssembly.dll` + `UnityPlayer.dll` | **IL2CPP** |

判定按每个 `<游戏>_Data` 文件夹（Player）分别进行。如果同一文件夹中启动器和本体的后端不同，两个徽章都会显示，列表则选取一个代表 Player 进行分类。完整规则及误报・漏报案例见 [docs-zh-CN/04-判别逻辑](docs-zh-CN/04-판별-로직.md)。

## 安全性

- **扫描不会改动游戏文件夹。** 不会写入、删除或运行游戏文件。扫描唯一写入的是 `%LOCALAPPDATA%\SteamGameTool\` 中的扫描基准文件。
- **只有安装 MelonLoader 会修改游戏文件夹。** 仅在确认窗口中点击「설치」（安装）时才会修改。
- **只有自动安装会使用网络。** 从 GitHub 下载 MelonLoader 发布列表和 zip。扫描只读取本地文件和注册表。

> 各游戏关于模组使用的条款各不相同。尤其在安装到网络游戏之前，请先确认条款。

## 文档

**[→ 查看 docs-zh-CN/ 中的全部文档](docs-zh-CN/README.md)**

| | |
|---|---|
| [01-概述](docs-zh-CN/01-개요.md) | 这个工具做什么、不做什么 |
| [02-用比喻来理解](docs-zh-CN/02-비유로-이해하기.md) | 用日常比喻解释 Mono/IL2CPP |
| [03-架构](docs-zh-CN/03-아키텍처.md) | 文件组成、数据流、线程 |
| [04-判别逻辑](docs-zh-CN/04-판별-로직.md) | 判别规则、代表 Player、误报・漏报案例 |
| [05-代码参考](docs-zh-CN/05-코드-레퍼런스.md) | 按类型・成员的详细说明 |
| [06-构建与运行](docs-zh-CN/06-빌드와-실행.md) | 构建、发布、故障排除 |
| [07-改进路线图](docs-zh-CN/07-개선-로드맵.md) | 已知问题与改进课题 |
| [08-术语表](docs-zh-CN/08-용어집.md) | Steam・Unity・.NET・本工具的术语 |
| [09-应用类型判别](docs-zh-CN/09-앱-종류-판별.md) | 区分游戏与原声带・工具 |
| [10-名称与导出](docs-zh-CN/10-이름과-내보내기.md) | 名称规范化、TXT 格式、保存前校验、遗漏检查 |
| [11-安装 MelonLoader](docs-zh-CN/11-MelonLoader-설치.md) | 批量安装、版本规则、替换、跳过的情况、安全机制 |
| [12-MelonLoader 操作记录](docs-zh-CN/12-MelonLoader-작업-기록.md) | 在实际库中安装・替换的记录 |

## 开发

C# / .NET 10（`net10.0-windows`）· Avalonia 12.2.2 · 不使用 MVVM，直接写在 code-behind 中

```bash
dotnet test "steam game tool.slnx"
```

189 个 xUnit 测试固定了判别规则和 MelonLoader 安装规则。

---

这是与 Valve、Unity、LavaGang 无关的个人项目。
