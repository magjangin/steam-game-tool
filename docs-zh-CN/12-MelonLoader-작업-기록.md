[한국어](../docs/12-MelonLoader-작업-기록.md) · [English](../docs-en/12-MelonLoader-작업-기록.md) · [日本語](../docs-ja/12-MelonLoader-작업-기록.md) · [简体中文](12-MelonLoader-작업-기록.md)

> 本文档为韩语原版的翻译。

# 12. MelonLoader 操作记录

> 使用本仓库工具在真实游戏库中安装与替换 MelonLoader 的记录。规则与行为见 [11-安装 MelonLoader](11-MelonLoader-설치.md)。
> 日期与数量以当时的库为准。“会话 scratchpad”是当时执行操作的 Claude Code 会话临时文件夹，现已不存在。

## 实机安装试验（2026-09-21，经用户许可）

直接运行应用的 `OnMelonAutoClick`（headless）。当时视图为旧式遗留版、仅勾选 Cuphead、且处于开启替换状态。
由于当时规则误设为 0.6.1，Cuphead 被**从 0.7.1 → 0.6.1 替换**。安装流程本身全部正常。

- 确认窗口：`설치 대상 1개 (0.6.1 x64 1)`、`Cuphead (0.6.1 x64)  [교체 0.7.1 → 0.6.1]`
- 下载了 v0.6.1 `MelonLoader.x64.zip`，大小 22,743,856 字节，大小与 SHA-512 均一致。
- 状态行：`MelonLoader 설치 완료 1개(교체 1) · 건너뜀 0개 · 실패 0개`
- 安装后状态：
  - `MelonLoader\...\MelonLoader.dll` 变为 0.6.1。
  - 根目录新增 `dobby.dll` 与 `NOTICE.txt`。
  - `Mods\CupheadMods.dll` 与 `UserData` 保持原样，且没有 `*.replaced-*` 残留。zip 中的 213 个文件全部就位。

**回滚：** 将规则修正为 0.7.1 后，用试验前留下的备份将 Cuphead 恢复到原始状态。
- 清理了 0.6.1 新增的 `dobby.dll`・`NOTICE.txt`・`MelonLoader\`。
- 恢复后 `version.dll` 哈希、根目录文件列表与 `MelonLoader\` 104 个文件与试验前完全一致。
- 重新规划时 Cuphead 会以 `이미 MelonLoader 있음 (0.7.1)` 跳过。

**恢复后启动确认（2026-09-21 19:09，由用户运行）：** 查看 `Latest.log` 可见 `MelonLoader v0.7.1`、`Unity Version: 2017.4.9f1`、`Melon Assembly loaded: '.\Mods\CupheadMods.dll'`、`1 Mod loaded.`、`Cuphead Trainer Loaded!`，并正常退出（`Preferences Saved!`）。
含 `Exception` 的行只有 `AccessTools.Method: Could not find method for type System.Exception and name PrepForRemoting` 一行；该行在 9/14 日志中也一模一样出现过，属于警告而非错误。

## 批量替换 13 款版本不符游戏（2026-09-21，用户要求）

用户要求“把 LiEat 也统一为 0.7.1，并替换已安装其他版本的游戏”。
于是只勾选了已安装但与规则不符的 13 款游戏，运行了应用的 `OnMelonAutoClick`（headless，视图 `전체 Unity`，替换默认开启）。
**没有为未安装 MelonLoader 的游戏进行新装。**

- 开始前确认：目标游戏中没有正在运行的进程。将 13 款游戏的 `version.dll`・`dobby.dll`・`NOTICE.txt`・`MelonLoader\` 全部备份（442MB，会话 scratchpad `replace-backup`）。
- 下载的 zip：v0.7.3 x64・x86、v0.7.1 x86。v0.7.3 x64 复用了此前已下载的文件。
- 状态行：`MelonLoader 설치 완료 13개(교체 13) · 건너뜀 0개 · 실패 0개`
- 结果：

| 游戏 | 替换前 → 后 |
|---|---|
| Dunjungle, Egging On, Going Under, Guidus Zero, Hollow Survivors, Ira, PROJECT TACHYON, Tower Hunter, Wild Bastards | 0.7.1 → 0.7.3 x64 |
| Panta Rhei | 0.7.1 → 0.7.3 x86 |
| Slayer : the Demon Haunted World | 0.7.2.2385(nightly) → 0.7.3 x64 |
| 幻想乡妖怪塔防 ~ Touhou Monster TD | 0.7.2 → 0.7.3 x64 |
| LiEat（旧式遗留版） | 0.7.3 → 0.7.1 x86 |

- 13 款游戏 zip 文件全部完整写入，`Mods` 列表与替换前一致（含 Touhou Monster TD 的 1 个模组），无 `*.replaced-*` 残留。
- 重新规划时版本不符为 0 个，`이미 MelonLoader 있음` 从 146 个增至 159 个。
- **未逐一启动各游戏验证。**

## 从 10 款旧式遗留版游戏中移除 MelonLoader（2026-09-21，用户选择）

将旧式遗留版移出自动安装后，用户对已装好的游戏也选择了“全部移除 10 个（`10개 전부 제거`）”。此操作并非工具功能，而是一次性手动操作。

- 对象（全部为 0.7.1）：Adventures of Chris, ARIA CHRONICLE, Cuphead, Dandara, ICEY, Joggernauts, LiEat, Mages of Mystralia, The Last Tinker, 永遠消失的幻想鄉。
- 确认目标游戏均未在运行。备份 10 款游戏的 `version.dll` 与 `MelonLoader\` 并校验哈希和文件数量后予以删除。备份曾存放在会话 scratchpad `legacy-remove-backup`。
- 结果：10 款全部不再有 `version.dll`・`MelonLoader\`。`Mods`・`Plugins`・`UserData`・`UserLibs` 的文件列表与大小和移除前完全一致。
- Cuphead 的 `Mods\CupheadMods.dll`（Cuphead Trainer）仍保留，但因没有 MelonLoader 不会被加载。

## 不自动安装用户手动删除过的游戏（2026-09-21，用户选择）

用户在模组加载器无法工作的游戏中刻意删除了 MelonLoader，用户举例为 Paper Animal Adventure、Menherarium、Skul。
但自动安装把这些游戏看作“未安装 MelonLoader”而重新装回：Skul 在 19:44 批量安装时重新装入 0.7.3，19:52 启动时因 `Failed to invoke the managed init function` 失败。

- 判断依据：`UserLibs\` 在 MelonLoader 首次运行时创建，`Mods\`・`Plugins\`・`UserData\` 在安装时创建，删掉加载器后这些文件夹仍会保留。仅凭 `Mods\`・`UserData\` 单个文件夹不做判断（可能是游戏自有文件夹）。
- 实测：符合该条件的游戏共 16 款，且全部同时拥有四个文件夹。其中 11 款属于旧式遗留版已被排除，其余 6 款成为新增跳过对象：Cursed to Golf, Menherarium: Deadly Dice, Mushroom Island Work Diary, Paper Animal Adventure, Skul: The Hero Slayer, Viewfinder。
- Skul 按用户选择将 19:44 装入的 `version.dll`・`MelonLoader\` 移至回收站；`Mods`・`Plugins`・`UserData`・`UserLibs`（4/30）保持原样。
- 若想重新装入，请使用 `zip 직접 선택…`（手动选择 zip…）。

## 替换 46 个 0.7.3 CI 构建（2026-09-21，用户指出后选择 `46개 모두 교체`）

用户指出：“Halchemist 没有被替换，还是 0.7.3”。Halchemist 的 MelonLoader 是 `v0.7.3-ci.2497 Open-Beta`（DLL 0.7.3.2497，4/17 构建），这是早于正式版 v0.7.3（DLL 0.7.3.0，5/15 构建）的 CI 构建，但工具将其判为“0.7.3 及以上”而跳过了。修复版本比较后（[11-安装 MelonLoader](11-MelonLoader-설치.md)“已安装的游戏”）进行了替换。

- 对象：装有 0.7.3 CI 构建的 46 款游戏。其中 0.7.3-ci.2446 有 25 个、ci.2466 有 1 个、ci.2497 有 20 个。5 个 0.8.0 CI 构建当时暂留，在下面“将 5 个 0.8.0 CI 构建降为 0.7.3”中一并更换。未做新装。
- 方式：用与应用相同的 `PlanAuto`（替换开启）生成计划，仅挑选上述 46 个调用 `InstallAll`。
- 备份：将 46 个的 `version.dll`・`dobby.dll`・`NOTICE.txt`・`MelonLoader\` 备份到会话 scratchpad（2.3GB），按用户要求确认替换完成后移入回收站，同时移除了先前工作的备份（`replace-backup`、`legacy-remove-backup` 等）。
- 结果：46 个的 `MelonLoader.dll`・`version.dll` 全部变为 0.7.3.0。没有 `*.replaced-*` 残留，替换开始后 `Mods`・`Plugins`・`UserData`・`UserLibs` 中没有任何文件被改动。替换后库分布为 0.7.3 629 · 0.8.0-ci.2548 3 · 0.8.0-ci.2576 2。
- **未逐一启动各游戏验证。**
- 同一时段 Paper Animal Adventure 的 `version.dll`・`MelonLoader\` 消失（文件夹修改时间 20:08），系用户手动删除所致（见上文“不自动安装用户手动删除过的游戏”）。

## 将 5 个 0.8.0 CI 构建降为 0.7.3（2026-09-21，用户选择 `5개 모두 0.7.3`）

用户希望在 MelonLoader Installer 中所有游戏都显示为 `v0.7.3`。因此将装有 0.8.0-ci 的 5 款也降回正式 0.7.3，并将规则改为“CI 构建始终替换”（[11-安装 MelonLoader](11-MelonLoader-설치.md)“已安装的游戏”）。

- 对象：MOMO Crash（0.8.0-ci.2576，无模组）、Repit（0.8.0-ci.2548）、With the Devilish Her…（0.8.0-ci.2576）、Yokai Art 2（0.8.0-ci.2548）、Yokai Art: Night Parade（0.8.0-ci.2548）。后 4 款各有 1 个用户自制模组，且有在 0.8.0 下成功加载的日志。
- 替换前兼容性检查：将 4 个模组引用的 MelonLoader・0Harmony 类型与成员（14～28 个）与正式 0.7.3 `net35` DLL 按名称与参数个数逐一比对，缺失数为 0。模组虽引用 `MelonLoader 0.8.0.x`，但并非强命名程序集，因此版本不同也可加载；`0Harmony` 双方均为 2.10.2.0。**未启动游戏实测。**
- 备份：会话 scratchpad `ci-check\v080-replace-backup`（257MB），待确认模组正常后删除。
- 结果：5 款全部变为 0.7.3.0，Mods 等保持不变。重新打开 MelonLoader Installer 后，已安装的 669 款全部显示为 `v0.7.3`。
- 注意：MelonLoader Installer 只在启动时读取一次游戏列表；替换前已打开的窗口会继续显示旧版本，用户在 20:06 打开的窗口里看到已替换游戏仍显示 `0.7.3-ci` 正是因为这个原因。

## 实测（2026-09-21，仅生成计划未安装，将旧式遗留版移出自动安装后）

按视图 `전체 Unity`、`게임만` 计共 831 款。无论替换开启或关闭，结果相同：

| | 数量 |
|---|---:|
| 安装（全部 0.7.3） | 569 (x64 513 · x86 56) |
| 已有 MelonLoader（符合规则） | 149 |
| 旧式遗留 Mono — 非自动安装对象 | 107 |
| 已安装其他版本 | 0 |
| 可信度 low · 无 exe · BepInEx | 5 · 1 · 1 |

GUNVOLT RECORDS Cychronicle（0.7.3）符合规则保持不变；Cuphead 为旧式遗留版不作改动。

已安装的 153 个 MelonLoader 文件夹版本分布（`MelonLoader.dll` `ProductVersion`）：
0.7.3 79 · 0.7.3.2446 25 · 0.7.3.2497 20 · 0.7.1 19 · 0.8.0.2548 4 · 0.8.0.2576 2 · 0.7.2.x 4。

## 下一篇文档

- 规则与安全机制 → [11-安装 MelonLoader](11-MelonLoader-설치.md)
