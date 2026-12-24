[한국어](../docs/11-MelonLoader-설치.md) · [English](../docs-en/11-MelonLoader-설치.md) · [日本語](../docs-ja/11-MelonLoader-설치.md) · [简体中文](11-MelonLoader-설치.md)

> 本文档为韩语原版的翻译。

# 11. MelonLoader 批量安装

为勾选的游戏安装 MelonLoader。共有四种方式，均在 `MelonLoader 설치`（安装 MelonLoader）菜单中：**自动安装和选择版本安装无关当前视图，以全部 Unity 游戏为对象**，而**手动选择 zip 和安装自制构建以当前视图列表为对象**。所有方式均会应用 `게임만`（仅游戏）筛选和逐游戏的勾选状态。

| 菜单项 | zip | 版本 |
|---|---|---|
| `최신 버전 자동 설치…`（自动安装最新版…） | 从 GitHub 发布版下载（下载过一次会复用） | **仅限 MonoBleedingEdge・IL2CPP 游戏**，0.7.3 及以上最新正式版。跳过旧式遗留版 Mono |
| `버전 선택 설치… (0.6~0.7)`（选择版本安装… 0.6~0.7） | 从 GitHub 发布版下载（`v0.7.4`~`v0.6.0`，含预发布版） | **仅限 MonoBleedingEdge・IL2CPP 游戏**，精确安装所选版本并保留全部安全排除规则 |
| `zip 직접 선택…`（手动选择 zip…） | 手头已有的 zip（nightly 等） | 将所选 zip 用于全部已勾选游戏（含旧式遗留版）。不套用版本规则，不用网络 |
| `직접 만든 빌드 설치… (0.7.4·0.7.5)`（安装自制构建…） | 用 `직접 만든 빌드 추가…`（添加自制构建…）存入的构建 | **仅限 MonoBleedingEdge・IL2CPP 游戏**，精确安装所选构建。排除规则与选择版本安装相同。不用网络 |

本工具中会向游戏文件夹写入文件的位置（`MelonLoaderInstaller.cs`）与使用网络的位置（`MelonLoaderReleases.cs` 的 `MelonReleaseClient`）仅此一处。
实现参考了同一作者另一项目 `muse dash tool` 的 `MelonLoaderService.cs`，并针对批量安装进行了调整（见下文“与 `muse dash tool` 的不同之处”）。
在真实游戏库中安装与替换的记录另见 [12-MelonLoader 操作记录](12-MelonLoader-작업-기록.md)。

## 使用方法

1. 先扫描。自动安装无论在哪个视图下点击都会检查全部 Unity 游戏，因为每款游戏的规则只会选出 MBE・IL2CPP。只有“手动选择 zip…”会通过 `보기`（视图）来选定对象。
   - 以前自动安装也绑定在当前视图上，结果在 `MonoBleedingEdge` 视图下执行批量安装（486 款）时漏掉了 79 款 IL2CPP 游戏（Gestalt: Steam & Cinder 等）（2026-09-21，用户指出）。
2. 想排除的游戏取消勾选列表左侧复选框即可。列表上方的 `MelonLoader 설치 대상`（MelonLoader 安装目标）复选框会全选或全不选**当前视图列表**（若仅部分勾选则全选），旁边显示 `勾选数 / 总数`。取消的勾选在重新扫描后仍会保留，关闭应用后重置。
3. `MelonLoader 설치` 菜单最底部的 `다른 버전이 설치된 게임도 교체`（同时替换已安装其他版本的游戏）**默认开启**（用户要求，2026-09-21）。若希望保留已安装的游戏请点击关闭；点击时菜单不会收起。
4. 点击 `MelonLoader 설치 ▸ 자동 설치…` 或 `MelonLoader 설치 ▸ zip 직접 선택…`。
5. 在确认窗口中核对版本规则、安装・替换对象、跳过的游戏及原因，然后点击 `N개 설치`（安装 N 个）。

## 版本规则（自动安装）

`MelonVersions.For(game)` —— 由用户指定（2026-09-21）：

| 游戏 | 规则 | 2026-09-21 选择 | 依据 |
|---|---|---|---|
| MonoBleedingEdge・IL2CPP | **0.7.3 及以上最新正式版** | v0.7.3 | 用户指定：GUNVOLT RECORDS Cychronicle（Unity 2021.3，MBE）必须 0.7.3 及以上 |
| 旧式遗留版 Mono（`_Data\Mono`，.NET 3.5 运行时） | **不自动安装** —— 以 `구형 레거시 Mono — 자동 설치 대상 아님`（旧式遗留 Mono — 非自动安装对象）跳过，也不会改动已装的 MelonLoader | — | 用户决定：“只有像 Cychronicle 这种才统一装 0.7.3” |

在定下此规则前规则改过两次（2026-09-21）：
1. 最初给旧式遗留版配了 0.6.1，但用户纠正“Cuphead 是 0.7.1”。
2. 接着实际运行 LiEat 发现 Steam 版 LiEat 只有**启动器（`LiEat_Launcher.exe`，Unity 5.4，x86）**是 Unity，本体 `EN\LiEat1~3\Game.exe` 是 WOLF RPG 编辑器游戏 —— 也就是说就算 MelonLoader 能跑起来，本体也无法打模组。
3. 由于旧式遗留版中混有此类游戏，用户决定把旧式遗留版移出自动安装。

- “旧式遗留版”与视图列表 `Mono (구형 레거시 - Data/Mono)` 采用同一标准（`SteamGame.HasLegacyMono`），`MelonVersions.For` 返回 `null`。
- 若出现比 0.7.3 更新的正式发布版会自动选用。不使用预发布版。
- 如需更改规则，修改 `MelonVersions.For` 与 `MelonVersions.Modern`。`MelonRequirement` 也支持“精确匹配该版本”（`Exact`）规则。

## 已安装的游戏

已安装版本从 `MelonLoader\` 下的 `MelonLoader.dll` 的 `ProductVersion`（没有则用 `FileVersion`）读取，去掉 `+<commit>` 后缀。

| 状态 | 替换关闭 | 替换开启 |
|---|---|---|
| 符合规则（自动）/ 与 zip 同版本（手动） | 跳过 `이미 MelonLoader 있음`（已有 MelonLoader） | 跳过 |
| 与规则不符 / 与 zip 不同版本 | 跳过 `다른 버전이 설치됨`（已安装其他版本，确认窗口显示如 `0.7.1 → 0.7.3`） | **替换** |
| 无法读取版本 | 跳过 `이미 MelonLoader 있음`（已有 MelonLoader） | **替换** |
| 版本相同但构建不同（自制 ↔ 官方） | 跳过 `같은 버전의 다른 빌드가 설치됨`（已安装同版本的其他构建） | **替换** — 仅限安装自制构建和手动选择 zip |
| 代理 DLL（`version.dll`・`winhttp.dll`）均缺失 | 跳过 `프록시 DLL(version.dll·winhttp.dll) 없음 — 교체를 켜면 복구합니다` | **恢复（替换）** — 即使版本相同或符合规则也会重新安装 |

- **CI（nightly）构建视为同版本号正式版的测试版**（`MelonVersions.AtLeast`）。顺序为 `0.7.3-ci.2497 < 0.7.3 < 0.8.0-ci.2548`。并且**自动安装规则只接受正式发布版**（`MelonRequirement.IsSatisfiedBy`）。无论版本号是多少，CI 构建都属于替换对象，因此 `0.8.0-ci` 也会被替换为最新正式版（目前为 `0.7.3`）—— 用户决定将所有游戏统一为正式版（2026-09-21）。
  - CI 构建在 DLL 版本第四段写入构建号（`0.7.3.2497`），正式发布版为 0（`0.7.3.0`，已在 v0.7.1・v0.7.3 zip 中确认）。确认窗口会与 MelonLoader 日志一致地显示为 `0.7.3-ci.2497`。
  - 以前曾把 `0.7.3.2497` 判成高于 `0.7.3`，导致装有 0.7.3 CI 构建的 46 款游戏（Halchemist 等）未被替换（2026-09-21，用户指出）。
- **替换**时只更换 `version.dll`、`winhttp.dll`、`dobby.dll`、`NOTICE.txt`、`MelonLoader\`，保留 `Mods`、`Plugins`、`UserData`、`UserLibs`。0.6.x zip 会在根目录放 `dobby.dll`・`NOTICE.txt`，v0.7.3 及更早版本使用 `version.dll`、v0.7.4 起使用 `winhttp.dll`，因此均视为 MelonLoader 文件并在跨版本替换时一并清理。
- 替换前不会直接删除旧文件，而是先移为 `*.replaced-xxxxxxxx`。新安装成功后再删；失败则还原回去。
- 若没有 `MelonLoader\` 只有 `version.dll` 或 `winhttp.dll`，即使开启替换也会跳过，因为它可能是其他模组的代理 DLL。

## 自制构建

保存自己修改源码后编译的 MelonLoader，并安装到多个游戏（用户要求，2026-12-24）。不使用网络。

1. 用 `직접 만든 빌드 추가…`（添加自制构建…）选择文件夹。选择 MelonLoader 仓库、`Output`、`Release`、`win-x64`・`win-x86` 均可，也可以选择含有 `MelonLoader*.zip` 的文件夹。
2. 在 `직접 만든 빌드 설치…`（安装自制构建…）中选择版本。之后与其他安装方式相同（确认窗口 → 安装）。

- 保存位置为 `%LOCALAPPDATA%\SteamGameTool\MelonLoader\custom\<版本>\MelonLoader.x64.zip`・`MelonLoader.x86.zip`。再次存入相同版本和位数时会替换为新的。steam-game-tool-rs 使用同一文件夹。
- **`custom\` 不是可以重新下载的缓存。** 删除后必须重新编译 MelonLoader。
- 目前存入的 v0.7.4・v0.7.5 的代理 DLL 是 `version.dll`，而不是官方版的 `winhttp.dll`，因为 Windows Defender 曾拦截官方 v0.7.4 的 `winhttp.dll`。同时修复了 32 位 IL2CPP 游戏在生成程序集时因 overflow 中断的问题。
- 自制构建与官方版的版本号相同，因此通过**代理 DLL 与 `MelonLoader.dll` 的大小和 CRC-32** 判断已安装的是否为同一构建。
- 不接受在游戏中运行过的 `MelonLoader\` 文件夹（含有 `Latest.log`・`Logs`・`Il2CppAssemblies`・`Managed`），因为其中混有该游戏专用的文件。
- **要恢复为官方版**，请用 `zip 직접 선택…`（手动选择 zip…）选择官方 zip。自动安装和选择版本安装只看版本号，会把版本号相同的自制构建视为已正确安装而跳过。

## GitHub 下载

- 使用 `GET https://api.github.com/repos/LavaGang/MelonLoader/releases?per_page=100`（必须带 User-Agent，未认证每小时 60 次）。仅在点击按钮时拉取列表，不在启动应用时请求。
- 仅使用文件名严格为 `MelonLoader.x64.zip`、`MelonLoader.x86.zip` 的资产。
- 所需的 `(版本, 位数)` 组合**各自只下载一次**并复用于所有游戏。2026-09-21 按全部 Unity 计算共 2 个（v0.7.3 x64・x86，约 38MB）。
- 下载的 zip 放在 `%LOCALAPPDATA%\SteamGameTool\MelonLoader\<tag>\`。若大小与发布信息一致，下次不再下载直接复用。
- 始终校验文件大小。`.sha512` 资产只存在于 v0.7.0 及更早版本，因此仅对这些版本校验 SHA-512。**当前规则使用的 v0.7.3 没有该文件，所以只校验大小。**
- `.sha512` 编码因版本而异：v0.7.0 为 128 字节 ASCII，v0.6.1 为带 BOM 的 258 字节 UTF-16 LE。`ReadSha512` 两者皆可读，若无法读取则不安装。
- 下载得到的 zip 同样会经过下面的“zip”校验。
- 若无法连接 GitHub 则不安装，并提示改用 `zip 직접 선택…`（手动选择 zip…）。

## zip

- zip 顶层必须包含 `version.dll`（v0.7.3 及更早）或 `winhttp.dll`（v0.7.4+）与 `MelonLoader/`。拒绝源码 zip（如 `MelonLoader-0.6.5.1.zip` 这类顶层为 `MelonLoader-<version>/` 文件夹的包）。
- 位数从 zip 内代理 DLL（`version.dll` 或 `winhttp.dll`）的 PE 头读取，而不是看文件名。若选中两个相同位数的 zip 则拒绝。
- 版本在自动安装时取自发布标签，手动选择 zip 时取自 zip 内的 `MelonLoader.dll`。
- Mono 与 IL2CPP 共用同一个 zip。IL2CPP 游戏会在首次启动时由 MelonLoader 自行下载所需文件。

## 安装位置

安装到判别阶段选出的**代表 Player 可执行文件所在文件夹**（`SteamGame.MainPlayer.ExecutablePath`）。
若是嵌套游戏则会装入内层文件夹，在确认窗口中显示为 `→ <子路径>`。

## 跳过的情况

从上往下只显示最先命中的一条原因：

| 原因 | 条件 |
|---|---|
| `대표 실행 파일을 찾지 못함`（未找到代表可执行文件） | 代表 Player 的 `<名称>_Data` 旁没有 `<名称>.exe`（例：Chrono Ark 的 exe 单独位于 `x64\Master\`） |
| `대표 실행 파일이 확실하지 않음`（代表可执行文件不确定） | 代表 Player 选择可信度为 `low` —— 按大小或路径顺序选出的候选，或捆绑构建 |
| `BepInEx 설치됨`（已安装 BepInEx） | 存在 `BepInEx\` 文件夹或 `doorstop_config.ini` |
| `MelonLoader 가 아닌 프록시 DLL(version.dll·winhttp.dll) 있음`（存在非 MelonLoader 的代理 DLL） | 没有 `MelonLoader\` 却存在 `version.dll` 或 `winhttp.dll` |
| `안티치트 폴더 있음`（存在反作弊文件夹） | 目标文件夹或安装根目录存在 `EasyAntiCheat\` 或 `BattlEye\` |
| `실행 파일 비트수를 읽지 못함`（无法读取可执行文件位数） | exe 不是 x86・x64 PE |
| `구형 레거시 Mono — 자동 설치 대상 아님`（旧式遗留 Mono — 非自动安装对象） | 自动安装中的旧式遗留 Mono（`HasLegacyMono`）；`zip 직접 선택…` 不适用 |
| `MelonLoader를 지운 흔적 있음 — 자동 설치 안 함`（存在删除 MelonLoader 痕迹 — 不自动安装） | 自动安装中，没有 `MelonLoader\` 却存在 `UserLibs\`，或同时存在 `UserData\`・`Mods\`・`Plugins\`（`MelonTarget.WasRemoved`）；`zip 직접 선택…` 不适用 |
| `이미 MelonLoader 있음` / `다른 버전이 설치됨` | 见上表“已安装的游戏” |
| `규칙에 맞는 릴리스가 GitHub에 없음`（GitHub 上没有符合规则的发布版） | 自动安装中没有满足规则的发布版 |
| `맞는 x86(x64) zip 없음`（没有匹配的 x86/x64 zip） | 没有对应游戏位数的 zip（手动选择未提供，或发布版中缺失） |
| `이 x86 zip 을 넣으면 32비트 게임이 시작하자마자 꺼짐`（装入该 x86 zip 后 32 位游戏会在启动时立即退出） | 32 位游戏，且 zip 的代理 DLL 通过 `\\?\GLOBALROOT\SystemRoot\System32\` 转发系统 DLL（v0.7.5 起的方式）。在 32 位进程中该路径不会重定向到 `SysWOW64`，因此会打开 64 位 DLL 并以 `0xC000007B` 退出。2026-12-24 用官方 CI 选项编译上游 v0.7.5 源码确认（未下载并测试发布的 zip 本身）。按内容而非版本号判断，因此上游修复后会自动恢复安装。已保存的自制 v0.7.5 已改用 `SysWOW64` |
| `zip 안의 파일과 같은 이름이 이미 있음`（已存在与 zip 内文件同名的文件） | zip 中的文件已存在于目标文件夹（会被替换的文件除外） |

跳过可信度 `low` 的原因：2026-09-21 检查时 5 个 `low` 中有 2 个指向了错误的文件夹。The Long Dark 指向 `tld_dlc\wintermute`，CUSTOM ORDER MAID 3D2 It's a Night Magic 指向 `dlc\enpublic\inm_update\inm_update\data`。未改动判别规则，此类游戏请手动安装。

跳过“删除 MelonLoader 痕迹”的原因：`UserLibs\` 在 MelonLoader 首次运行时生成，`Mods\`・`Plugins\`・`UserData\` 在安装时生成，删掉加载器后这些文件夹仍会留下。曾发生过用户在模组无法工作的游戏里故意删掉加载器、结果又被批量安装装回去的情况，因此加入该规则（[12-MelonLoader 操作记录](12-MelonLoader-작업-기록.md)）。仅凭 `Mods\` 或 `UserData\` 单个文件夹不做此判断（可能是游戏自有文件夹）。

## 安全机制

- **不直接覆盖。** 文件以 `FileMode.CreateNew` 创建；替换目标（`version.dll`、`winhttp.dll`、`dobby.dll`、`NOTICE.txt`、`MelonLoader\`）会事先移走。
- **全部解压后再核验。** 检查 zip 的文件是否全部出现在目标文件夹中；若有缺失则提示 `백신(Windows Defender 등)이 격리했을 가능성`（可能被杀毒软件（如 Windows Defender）隔离）并按失败处理。
- **失败则回滚。** 删除本次为该游戏新建的文件和空文件夹，并将移走的旧安装放回原位。若有未能还原的项，会在报错信息中列出路径。其余游戏继续安装。
- **绝不越出 zip 根目录。** 若 zip 中有指向目标文件夹之外的条目则按失败处理。
- **成功后**创建 `Mods`、`Plugins`、`UserData`。
- **判别结果不会改变。** 因为扫描器会忽略名称含 `MelonLoader` 的文件夹，所以安装或替换后分类和 6 个视图列表保持不变。
- **不留日志文件。** 结果仅通过状态行以及失败时弹出的窗口展示。

## 移除

本工具没有卸载功能。从游戏文件夹中删除代理 DLL（`version.dll` 或 `winhttp.dll`）和 `MelonLoader\` 即可。

## 与 `muse dash tool` 的不同之处

| | `muse dash tool` | 本工具 |
|---|---|---|
| 对象 | Muse Dash 单款游戏，x64 | 全部勾选游戏，x64・x86 |
| 版本 | 用户从下拉框选择 | 按每款游戏的规则选择（也可手动选 zip） |
| 资产查找 | 名称含 `x64` 的 zip | 严格为 `MelonLoader.x64.zip` / `x86.zip` |
| 现有安装 | 总是先删再装 | 仅在与规则不符时替换（默认开启，可关闭）；先移走，失败则回滚 |
| `version.dll`·`winhttp.dll` | 总是删除 | 仅在 `MelonLoader\` 一同存在时替换 |
| 下载 | 每次下到临时文件夹再删除 | 放入缓存复用，核对大小（若有 `.sha512` 则校验 SHA-512） |
| 安装后核验・创建 `Mods` 等文件夹 | 有 | 采用相同方式引入 |

## 下一篇文档

- 实际安装・替换记录 → [12-MelonLoader 操作记录](12-MelonLoader-작업-기록.md)
- 代表 Player 与可信度 → [04-判别逻辑](04-판별-로직.md)“选定代表 Player”
- 各成员详细说明 → [05-代码参考](05-코드-레퍼런스.md)“MelonLoader”
