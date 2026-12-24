[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# steam game tool

**Steam ライブラリから Unity ゲームを探し出して Mono / IL2CPP を見分け、選んだゲームに MelonLoader を一括でインストールする Windows デスクトップツールです。**

![Windows](https://img.shields.io/badge/platform-Windows-0078D6) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Avalonia 12](https://img.shields.io/badge/UI-Avalonia%2012-8B44AC)

フォルダ数 968 のライブラリを再スキャンするのにかかる時間は約 1 秒です。パソコンを起動して最初のスキャンでは、ディスクを実際に読み込むため 1 分以上かかることがあります（2026-09-22 測定）。

## なぜ作ったのか

Unity ゲームが C# コードを実行ファイルにする方式（スクリプティングバックエンド）は 2 種類あります。外見では区別できませんが、MOD を入れたりコードを覗いたりするには、まずどちらなのかを知る必要があります。

| | Mono | IL2CPP |
|---|---|---|
| ゲーム内のコード | `.dll` としてほぼ元のまま入っている | C++ を経由してネイティブの機械語に変換されている |
| MOD ローダー | BepInEx（Mono ビルド）、MelonLoader | BepInEx（IL2CPP ビルド）、MelonLoader |
| コードを開いて見る | dnSpy・ILSpy でそのまま読める | Il2CppDumper などで復元する必要がある |

これを知るには、ゲームフォルダを 1 つずつ開いて確認しなければなりません。ゲームが数百本あれば数百回です。このツールはライブラリ全体を一度にスキャンして一覧にし、その一覧から選んだゲームに MelonLoader のインストールまで行います。

## 主な機能

- **Steam ライブラリの自動検出** — レジストリ、各ドライブのよくある Steam インストール場所、`libraryfolders.vdf` からすべてのライブラリフォルダを探します。ドライブ直下に別に置いた Unity ゲームフォルダも一緒に見つけます。フォルダを直接指定することもできます。
- **Unity バックエンドの判別** — ゲームごとに Mono と IL2CPP を見分け、Mono はさらに旧式のレガシー（`_Data\Mono`）と MonoBleedingEdge に分けます。判定の根拠はバッジで表示します。
- **ゲームのみを集計** — `appmanifest_*.acf` と `appcache\appinfo.vdf` を読み、サウンドトラック・ソフトウェア・ツールや残存フォルダを除外します。一覧にはフォルダ名の代わりにストア名が表示されます。
- **表示フィルターと TXT 書き出し** — 6 種類の表示で一覧を絞り込みます。いま表示している一覧を TXT で保存したり、6 つの一覧を一度に保存したりできます。
- **MelonLoader の一括インストール** — チェックしたゲームに、GitHub から最新の正式リリースをダウンロードしてインストールします。手元にある zip を選んでインストールすることもできます。

## はじめに

Windows と [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) が必要です。管理者権限は不要です。

```bash
git clone https://github.com/magjangin/steam-game-tool.git
cd steam-game-tool
dotnet run --project "steam game tool/steam game tool.csproj"
```

.NET がなくても動く exe ファイル 1 つ（約 100MB）にするには、次のコマンドを使います。成果物は `steam game tool\bin\Release\net10.0-windows\win-x64\publish\` に作成されます。

```bash
dotnet publish "steam game tool/steam game tool.csproj" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## 使い方

1. **「폴더 ▸ 자동 감지」**（フォルダ ▸ 自動検出）— Steam ライブラリを探します。見つからない場合は「폴더 ▸ 찾아보기…」（フォルダ ▸ 参照…）で `steamapps\common` を直接選びます。
2. **「스캔 시작」**（スキャン開始）— ゲームフォルダごとに Unity の痕跡を調べます。
3. **「보기」**（表示）— 下の 6 種類のいずれかで絞り込みます。「게임만」（ゲームのみ）をオンにしておくと、サウンドトラックやツールなどが除外されます。

   | 表示 | 表示されるゲーム |
   |---|---|
   | 전체 Unity 게임（すべての Unity ゲーム） | Mono と IL2CPP のすべて |
   | Unity Mono | Mono バックエンド |
   | Mono (구형 레거시)（Mono（旧式レガシー）） | 古い Unity の `_Data\Mono` ランタイム |
   | MonoBleedingEdge | 最近の Unity の `MonoBleedingEdge\` ランタイム |
   | Unity IL2CPP | IL2CPP バックエンド |
   | 중첩（入れ子） | インストールフォルダの下のサブフォルダに Unity ゲームが入っている場合 |

4. **「저장 ▸ TXT로 저장…」**（保存 ▸ TXT で保存…）または **「저장 ▸ 6개 모두 저장…」**（保存 ▸ 6 つすべて保存…）— 一覧をファイルに書き出します。
5. **「MelonLoader 설치」**（MelonLoader をインストール）— 下の説明を参照してください。

## MelonLoader のインストール

「MelonLoader 설치」（MelonLoader をインストール）メニューで方法を選びます。一覧の左側のチェックを外すと、そのゲームは対象外になります。

| メニュー | 対象 | インストールするバージョン |
|---|---|---|
| 자동 설치…（自動インストール…） | すべての Unity ゲームのうち、チェックされた MonoBleedingEdge・IL2CPP ゲーム | GitHub の [LavaGang/MelonLoader](https://github.com/LavaGang/MelonLoader) の 0.7.3 以上の最新正式リリース |
| zip 직접 선택…（zip を直接選択…） | 現在の表示一覧でチェックされたゲーム | 自分で選んだ zip（nightly など） |
| 직접 만든 빌드 설치…（自作ビルドをインストール…） | 現在の表示一覧でチェックされたゲーム | 自分でビルドして「직접 만든 빌드 추가…」（自作ビルドを追加…）で入れておいたもの |

- **先に見せてからインストールします。** 確認ウィンドウに、インストール・置き換えするゲームとスキップするゲーム、スキップする理由が表示されます。
- **危険なゲームはスキップします。** BepInEx がすでにあるゲーム、アンチチート（EasyAntiCheat・BattlEye）のフォルダがあるゲーム、実行ファイルを確実に特定できなかったゲームが該当します。自動インストールでは、旧式レガシーの Mono ゲームと、MelonLoader を手動で削除した形跡があるゲームもスキップします。
- **別バージョンは置き換えます。** すでに入っている MelonLoader がルールと異なるバージョン、または CI（nightly）ビルドの場合は置き換えます。このとき `Mods`・`Plugins`・`UserData`・`UserLibs` はそのまま残します。メニューの「다른 버전이 설치된 게임도 교체」（別バージョンがインストールされたゲームも置き換える）をオフにすると置き換えません。
- **失敗したら元に戻します。** 既存のファイルは上書きしません。インストール中に問題が起きた場合、そのゲームをインストール前の状態に戻します。
- **x64・x86 を自動で選びます。** ゲームの実行ファイルのヘッダーを読み、合う zip を使います。

アンインストール機能はありません。ゲームフォルダから `version.dll` と `MelonLoader\` を削除してください。詳しいルールは [docs-ja/11-MelonLoader のインストール](docs-ja/11-MelonLoader-설치.md) にあります。

## 判別方式

| 見つかったもの | 判定 |
|---|---|
| `MonoBleedingEdge\` フォルダ | **Mono** |
| `<ゲーム>_Data\Managed\Assembly-CSharp.dll` など | **Mono** |
| `<ゲーム>_Data\il2cpp_data\Metadata\global-metadata.dat` | **IL2CPP** |
| `GameAssembly.dll` + `UnityPlayer.dll` | **IL2CPP** |

判定は `<ゲーム>_Data` フォルダ（プレイヤー）ごとに個別に行います。1 つのフォルダでランチャーと本編のバックエンドが異なる場合、バッジは両方付き、一覧では代表プレイヤーを 1 つ選んで分類します。ルールの全文と誤検出・検出漏れの事例は [docs-ja/04-判別ロジック](docs-ja/04-판별-로직.md) にあります。

## 安全性

- **スキャンはゲームフォルダに手を加えません。** ゲームファイルを書き込んだり、削除したり、実行したりしません。スキャンが書き込むのは `%LOCALAPPDATA%\SteamGameTool\` のスキャン基準ファイルだけです。
- **ゲームフォルダを変更するのは MelonLoader のインストールだけです。** 確認ウィンドウで「설치」（インストール）を押したときにだけ変更します。
- **ネットワークは自動インストールでのみ使います。** GitHub から MelonLoader のリリース一覧と zip をダウンロードします。スキャンはローカルファイルとレジストリだけを見ます。

> MOD の使用に関する規約はゲームごとに異なります。特にオンラインゲームにインストールする前には規約を確認してください。

## ドキュメント

**[→ docs-ja/ のドキュメントをすべて見る](docs-ja/README.md)**

| | |
|---|---|
| [01-概要](docs-ja/01-개요.md) | 何をするツールか、何をしないか |
| [02-たとえで理解する](docs-ja/02-비유로-이해하기.md) | Mono/IL2CPP を日常のたとえで説明 |
| [03-アーキテクチャ](docs-ja/03-아키텍처.md) | ファイル構成、データの流れ、スレッド処理 |
| [04-判別ロジック](docs-ja/04-판별-로직.md) | 判別ルール、代表プレイヤー、誤検出・検出漏れの事例 |
| [05-コードリファレンス](docs-ja/05-코드-레퍼런스.md) | 型・メンバーごとの詳細 |
| [06-ビルドと実行](docs-ja/06-빌드와-실행.md) | ビルド、配布、トラブルシューティング |
| [07-改善ロードマップ](docs-ja/07-개선-로드맵.md) | 既知の問題と改善課題 |
| [08-用語集](docs-ja/08-용어집.md) | Steam・Unity・.NET・このツールの用語 |
| [09-アプリ種別の判別](docs-ja/09-앱-종류-판별.md) | ゲームとサウンドトラック・ツールの仕分け |
| [10-名前と書き出し](docs-ja/10-이름과-내보내기.md) | 名前の正規化、TXT 形式、保存前の検証、漏れのチェック |
| [11-MelonLoader のインストール](docs-ja/11-MelonLoader-설치.md) | 一括インストール、バージョンルール、置き換え、スキップする場合、安全装置 |
| [12-MelonLoader 作業記録](docs-ja/12-MelonLoader-작업-기록.md) | 実際のライブラリにインストール・置き換えした記録 |

## 開発

C# / .NET 10（`net10.0-windows`）· Avalonia 12.2.2 · MVVM を使わず code-behind に直結

```bash
dotnet test "steam game tool.slnx"
```

189 個の xUnit テストが、判別ルールと MelonLoader のインストールルールを固定しています。

---

Valve、Unity、LavaGang とは関係のない個人プロジェクトです。
