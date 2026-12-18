[한국어](../docs/12-MelonLoader-작업-기록.md) · [English](../docs-en/12-MelonLoader-작업-기록.md) · [日本語](12-MelonLoader-작업-기록.md) · [简体中文](../docs-zh-CN/12-MelonLoader-작업-기록.md)

> このドキュメントは韓国語版の翻訳です。

# 12. MelonLoader 作業記録

> このリポジトリのツールで実際のライブラリに MelonLoader をインストール・置き換えした記録です。ルールと動作は [11-MelonLoader のインストール](11-MelonLoader-설치.md) にあります。
> 日付と個数は当時のライブラリ基準です。「セッション scratchpad」は作業した Claude Code セッションの一時フォルダなので現在はありません。

## 実インストール試験（2026-09-21、ユーザー許可）

アプリの `OnMelonAutoClick` をそのまま実行しました（ヘッドレス）。表示は旧式レガシー、Cuphead のみチェック、置き換えはオンの状態でした。
このときはルールが誤った 0.6.1 だったため Cuphead が **0.7.1 → 0.6.1 に置き換え** られました。インストール処理自体はすべて正常でした。

- 確認ウィンドウ：`설치 대상 1개 (0.6.1 x64 1)`、`Cuphead (0.6.1 x64)  [교체 0.7.1 → 0.6.1]`
- v0.6.1 `MelonLoader.x64.zip` を取得しました。22,743,856 バイトで、サイズと SHA-512 が両方一致しました。
- ステータス行：`MelonLoader 설치 완료 1개(교체 1) · 건너뜀 0개 · 실패 0개`
- インストール後の状態：
  - `MelonLoader\...\MelonLoader.dll` が 0.6.1 になりました。
  - ルートに `dobby.dll` と `NOTICE.txt` が追加されました。
  - `Mods\CupheadMods.dll` と `UserData` はそのまま、かつ `*.replaced-*` の残留物はありません。zip の 213 ファイルすべてが揃っています。

**差し戻し：** ルールを 0.7.1 に正したあと、試験前に取っておいたバックアップで Cuphead を元の状態へ復元しました。
- 0.6.1 が追加した `dobby.dll`・`NOTICE.txt`・`MelonLoader\` を片付けました。
- 復元結果、`version.dll` ハッシュ、ルートファイル一覧、`MelonLoader\` 104 ファイルが試験前とすべて同じです。
- 再計画すると Cuphead は `이미 MelonLoader 있음 (0.7.1)` としてスキップされます。

**復元後の起動確認（2026-09-21 19:09、ユーザーが実行）：** `Latest.log` を見ると `MelonLoader v0.7.1`、`Unity Version: 2017.4.9f1`、`Melon Assembly loaded: '.\Mods\CupheadMods.dll'`、`1 Mod loaded.`、`Cuphead Trainer Loaded!` まで記録され、正常終了（`Preferences Saved!`）しました。
`Exception` が入った行は `AccessTools.Method: Could not find method for type System.Exception and name PrepForRemoting` の 1 行だけです。この行は 9/14 ログにも同じく存在し、エラーではなく警告です。

## バージョン不一致 13 本の一括置き換え（2026-09-21、ユーザー要望）

ユーザーから「LiEat も 0.7.1 に合わせ、別バージョンが入っているゲームも置き換えて」と要望がありました。
そのためすでにインストール済みだがルールと異なる 13 本だけをチェックし、アプリの `OnMelonAutoClick` を実行しました（ヘッドレス、表示 `전체 Unity`、置き換え既定値オン）。
**MelonLoader がないゲームへの新規インストールは行っていません。**

- 開始前確認：対象ゲームのうち起動中のものはありませんでした。13 本の `version.dll`・`dobby.dll`・`NOTICE.txt`・`MelonLoader\` をすべてバックアップしました（442MB、セッション scratchpad `replace-backup`）。
- 取得した zip：v0.7.3 x64・x86、v0.7.1 x86。v0.7.3 x64 はすでに取得済みのものを再利用しました。
- ステータス行：`MelonLoader 설치 완료 13개(교체 13) · 건너뜀 0개 · 실패 0개`
- 結果：

| ゲーム | 置き換え前 → 後 |
|---|---|
| Dunjungle, Egging On, Going Under, Guidus Zero, Hollow Survivors, Ira, PROJECT TACHYON, Tower Hunter, Wild Bastards | 0.7.1 → 0.7.3 x64 |
| Panta Rhei | 0.7.1 → 0.7.3 x86 |
| Slayer : the Demon Haunted World | 0.7.2.2385(nightly) → 0.7.3 x64 |
| 幻想乡妖怪塔防 ~ Touhou Monster TD | 0.7.2 → 0.7.3 x64 |
| LiEat（旧式レガシー） | 0.7.3 → 0.7.1 x86 |

- 13 本すべて zip ファイルが漏れなく入り、`Mods` 一覧が置き換え前と同じであり（Touhou Monster TD の MOD 1 個含む）、`*.replaced-*` の残留物はありません。
- 再計画するとバージョン不一致は 0 件になり、`이미 MelonLoader 있음` は 146 本から 159 本になりました。
- **各ゲームの起動確認は行っていません。**

## 旧式レガシー 10 本から MelonLoader 削除（2026-09-21、ユーザー選択）

旧式レガシーを自動インストールから外したあと、ユーザーがすでに入っていた分も「10 本すべて削除（`10개 전부 제거`）」を選びました。この作業はツール機能ではなく 1 回限りの手動作業です。

- 対象（すべて 0.7.1）：Adventures of Chris, ARIA CHRONICLE, Cuphead, Dandara, ICEY, Joggernauts, LiEat, Mages of Mystralia, The Last Tinker, 永遠消失的幻想鄉。
- 起動中の対象ゲームがないことを確認しました。10 本の `version.dll` と `MelonLoader\` をバックアップし、ハッシュとファイル数まで検証してから削除しました。バックアップはセッション scratchpad `legacy-remove-backup` にありました。
- 結果：10 本すべて `version.dll`・`MelonLoader\` がなくなりました。`Mods`・`Plugins`・`UserData`・`UserLibs` はファイル一覧とサイズが削除前と同じです。
- Cuphead の `Mods\CupheadMods.dll`（Cuphead Trainer）は残っていますが、MelonLoader がないため読み込まれません。

## 手動で消したゲームは自動インストールしない（2026-09-21、ユーザー選択）

ユーザーは MOD ローダーが動作しないゲームから MelonLoader を意図的に削除していました。ユーザーが挙げた例は Paper Animal Adventure、Menherarium、Skul です。
ところが自動インストールはそのようなゲームを「MelonLoader なし」とみなして再インストールしました。Skul は 19:44 の一括インストールで 0.7.3 が再び入り、19:52 に起動したところ `Failed to invoke the managed init function` で失敗しました。

- 判断基準：`UserLibs\` は MelonLoader の初回起動時に作られ、`Mods\`・`Plugins\`・`UserData\` はインストール時に作られます。ローダーを消してもこれらのフォルダは残ります。`Mods\`・`UserData\` の 1 つだけでは判断しません（ゲーム自体のフォルダの可能性があるため）。
- 実測：この基準に該当したゲームは 16 本で、すべて 4 つのフォルダを全部持っていました。うち 11 本は旧式レガシーのためすでに除外されています。残り 6 本が新しくスキップ対象になりました：Cursed to Golf, Menherarium: Deadly Dice, Mushroom Island Work Diary, Paper Animal Adventure, Skul: The Hero Slayer, Viewfinder。
- Skul はユーザー選択により 19:44 に入った `version.dll`・`MelonLoader\` をごみ箱へ移しました。`Mods`・`Plugins`・`UserData`・`UserLibs`（4/30）はそのままです。
- 再度入れたい場合は `zip 직접 선택…`（zip を直接選択…）でインストールします。

## 0.7.3 CI ビルド 46 本の置き換え（2026-09-21、ユーザー指摘後に `46개 모두 교체` 選択）

ユーザーが「Halchemist が置き換わっていない、0.7.3 だ」と指摘しました。Halchemist の MelonLoader は `v0.7.3-ci.2497 Open-Beta`（DLL 0.7.3.2497、4/17 ビルド）でした。正式 v0.7.3（DLL 0.7.3.0、5/15 ビルド）より先に出た CI ビルドなのに、ツールがこれを「0.7.3 以上」と判定してスキップしていました。比較を修正したうえで（[11-MelonLoader のインストール](11-MelonLoader-설치.md)「すでにインストールされているゲーム」）置き換えました。

- 対象：0.7.3 CI ビルドが入っていた 46 本。0.7.3-ci.2446 が 25 本、ci.2466 が 1 本、ci.2497 が 20 本です。0.8.0 CI ビルド 5 本はこのときはそのままにし、下の「0.8.0 CI ビルド 5 本を 0.7.3 へ」で変更しました。新規インストールは行っていません。
- 方法：アプリと同じ `PlanAuto`（置き換えオン）で計画を立て、そのうち上記 46 本だけを選んで `InstallAll` を呼びました。
- バックアップ：46 本の `version.dll`・`dobby.dll`・`NOTICE.txt`・`MelonLoader\` をセッション scratchpad に退避しました（2.3GB）。ユーザー要望により置き換え確認後にごみ箱へ移しました。先行作業のバックアップ（`replace-backup`、`legacy-remove-backup` など）も一緒に移しました。
- 結果：46 本すべて `MelonLoader.dll`・`version.dll` が 0.7.3.0 です。`*.replaced-*` の残留物はなく、置き換え開始後に `Mods`・`Plugins`・`UserData`・`UserLibs` で変わったファイルもありません。置き換え後のライブラリ分布は 0.7.3 629 · 0.8.0-ci.2548 3 · 0.8.0-ci.2576 2 です。
- **各ゲームの起動確認は行っていません。**
- 同じ時間帯に Paper Animal Adventure の `version.dll`・`MelonLoader\` が消えました（フォルダ更新 20:08）。ユーザーが直接削除したものでした（上の「手動で消したゲームは自動インストールしない」）。

## 0.8.0 CI ビルド 5 本を 0.7.3 へ（2026-09-21、ユーザー選択 `5개 모두 0.7.3`）

ユーザーは MelonLoader Installer 上ですべてのゲームが `v0.7.3` として見えることを望みました。そのため 0.8.0-ci が入っていた 5 本も正式 0.7.3 へ下げ、ルールも「CI ビルドは常に置き換え」に変えました（[11-MelonLoader のインストール](11-MelonLoader-설치.md)「すでにインストールされているゲーム」）。

- 対象：MOMO Crash（0.8.0-ci.2576、MOD なし）、Repit（0.8.0-ci.2548）、With the Devilish Her…（0.8.0-ci.2576）、Yokai Art 2（0.8.0-ci.2548）、Yokai Art: Night Parade（0.8.0-ci.2548）。後ろの 4 本にはユーザー作成 MOD が 1 つずつあり、0.8.0 で読み込まれたログがありました。
- 置き換え前の互換性点検：MOD 4 つが参照する MelonLoader・0Harmony の型とメンバー（14〜28 個）を正式 0.7.3 `net35` DLL と名前・引数数で照合しました。欠落は 0 個でした。MOD は `MelonLoader 0.8.0.x` を参照しますが厳密名ではないためバージョンが違っても読み込まれます。`0Harmony` は両方とも 2.10.2.0 です。**ゲームを起動しての確認は行っていません。**
- バックアップ：セッション scratchpad `ci-check\v080-replace-backup`（257MB）。MOD が正常と確認されたら削除します。
- 結果：5 本すべて 0.7.3.0 になり、Mods 等はそのままです。MelonLoader Installer を新しく開いてみるとインストール済みの 669 本がすべて `v0.7.3` でした。
- 注意：MelonLoader Installer はゲーム一覧を起動時に 1 回だけ読み込みます。置き換え前に開いておいたウィンドウは古いバージョンのまま表示します。ユーザーが 20:06 に開いたウィンドウで置き換え済みのゲームが `0.7.3-ci` と見えたのもこのためです。

## 実測（2026-09-21、計画のみ立ててインストールせず、旧式レガシーを自動インストールから外したあと）

表示 `전체 Unity`、`게임만` 基準で 831 本です。置き換えをオンにしてもオフにしても結果は同じです。

| | 個数 |
|---|---:|
| インストール（すべて 0.7.3） | 569 (x64 513 · x86 56) |
| すでに MelonLoader あり（ルールに適合） | 149 |
| 旧式レガシー Mono — 自動インストール対象外 | 107 |
| 別バージョンがインストール済み | 0 |
| 信頼度 low · exe なし · BepInEx | 5 · 1 · 1 |

GUNVOLT RECORDS Cychronicle（0.7.3）はルールに合うためそのままにします。Cuphead は旧式レガシーなので触れません。

すでにインストールされていた MelonLoader フォルダ 153 個のバージョン分布（`MelonLoader.dll` `ProductVersion`）：
0.7.3 79 · 0.7.3.2446 25 · 0.7.3.2497 20 · 0.7.1 19 · 0.8.0.2548 4 · 0.8.0.2576 2 · 0.7.2.x 4。

## 次のドキュメント

- ルールと安全装置 → [11-MelonLoader のインストール](11-MelonLoader-설치.md)
