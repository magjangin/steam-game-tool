# 이 프로젝트의 작업 기준

2026-09-09 작업 회고를 바탕으로 사용자의 요청에 따라 기록했다.
- **외부 API:** `MelonLoaderReleases.cs`에서 **GitHub Releases API**(`https://api.github.com/repos/LavaGang/MelonLoader/releases?per_page=100`)로 MelonLoader 릴리즈 목록과 다운로드 URL을 조회한다.

## 기존 사용 흐름을 보존한다

- 일반 저장은 사용자가 선택한 TXT **한 개만** 생성한다. 검증용 목록, 별칭 파일, JSON을 옆에 자동 생성하지 않는다.
  - 예외: 「6개 모두 저장…」(2026-09-13 사용자 요청)은 보기 목록 6개만 기존 파일명으로 생성한다. 다른 목록을 끼워 넣지 않는다.
- 보기 목록은 전체 Unity / Mono / 레거시 / MBE / IL2CPP / 중첩의 6개를 유지한다. 내부 검증 항목을 UI에 임의로 추가하지 않는다.
- 사용자가 익숙한 중첩 항목명과 기존 저장 파일명을 임의로 바꾸지 않는다.
- 증거·검증·플래그를 추가하라는 요청을 기존 분류 규칙이나 사용 흐름을 교체해도 된다는 뜻으로 해석하지 않는다.
- 새 사용자 지시가 있으면 그것을 우선한다. 위 기준은 추가 승인 절차를 만들기 위한 것이 아니다.

## 판별과 검증

- 원본 화면 이름과 설치 경로는 보존한다. TXT에는 공백·NFC·아포스트로피를 정규화한 nameKey를 출력한다.
- 플레이어별 백엔드·런타임 증거와 게임 단위 분류를 구분한다. 후보 선택의 불확실성은 근거와 신뢰도로 남긴다.
- 분류하지 못한 항목을 원본 스캔에서 조용히 제거하지 않는다. 내부 잔여 분류와 이전 스캔 대비 누락 검사를 유지한다.
- 출력끼리의 등식뿐 아니라 전체 스캔 커버, 실제 설치 경로 보존, 이전 Unity 분류 누락도 확인한다. 범위가 다른 집계는 직접 비교하지 않는다.
- 구조 기반 중첩과 동일 이름 하위 폴더 신호는 별개로 보존한다. 이 때문에 사용자 메뉴나 일반 저장 파일 수를 늘리지 않는다.

## 완료 기준

- 테스트 통과만으로 완료라고 하지 않는다. 변경된 사용 흐름의 실제 결과도 확인한다. 특히 저장 파일 수·내용·파일명, 보기 항목 수와 중첩 항목의 존재를 확인한다.
- 빌드는 원래 프로젝트 출력 경로를 사용한다. 실행 중인 앱이 파일을 잠그면 사용자에게 종료가 필요하다고 알린다. 별도 출력 경로의 실행 파일을 임의로 만들어 넘기지 않는다.
- 확인한 결과와 미확인 사항을 구분한다. 일부 게임 복귀를 전체 원본 목록 복구로 표현하지 않는다.

## 이번 작업에서 반복된 실패

검증 정보를 자동 저장 파일과 UI 항목으로 확대했고, 기존 규칙·파일명을 여러 번 바꾸면서 회귀를 만들었다.
사용자가 요청한 것은 더 많은 기능이 아니라 기존 흐름 안에서 정확히 작동하는 수정이었다.
작업 범위를 좁게 유지하고, 기존 동작을 보존하며, 사용자에게 보이는 결과까지 검증한다.

---

## 기술 스택 · 아키텍처 (2026-12 최신화)

- **런타임/UI:** `.NET 10.0` (`net10.0-windows`) + `Avalonia 12.2.2` (`steam game tool.slnx`, `SteamGameTool.Tests` xUnit).
- **스캔 및 판별 (`SteamLibraries.cs`, `SteamScanner.cs`, `SteamCatalog.cs`, `UnityInspector.cs`, `BackendDetection`):**
  - 레지스트리·`libraryfolders.vdf`·드라이브 루트 보존본을 스캔하고 `appmanifest_*.acf` / Unity 백엔드(Mono / 레거시 / MBE / IL2CPP / 중첩)를 병렬 판별한다.
  - 앱 종류는 `appcache\appinfo\appinfo_00~ff.vdf`(매직 `0x0756442A`)에서 읽는다. 2026-12 무렵부터 Steam이 `appinfo.vdf` 한 개를 256개로 나눠 저장해, 예전 코드로는 종류가 하나도 안 나와 사운드트랙·앱이 게임으로 섞였다(2026-12-26 실측: 설치 1,217개 중 33개). 예전 파일은 나뉜 폴더가 없을 때만 읽는다. 구조는 `ReadShard` 주석에 있다. 비공개 형식이라 또 바뀔 수 있으니, 종류가 안 나오면 이 폴더의 매직부터 볼 것. 같은 코드가 `steam random tool`·`steam game tool`·`steam unreal tool`(C#)과 `steam-random-tool-rs`(Rust)에 있으니 한 곳만 고치지 말 것.
  - VDF 읽기 최적화 및 병렬 스캔/내보내기/MelonLoader 점검/패키지 준비 적용.
- **MelonLoader 설치 및 ACF 잠금 해제 (`MelonLoaderInstaller.cs`, `MelonLoaderReleases.cs`, `AcfUnlocker.cs`):**
  - GitHub Releases API(`LavaGang/MelonLoader`)로 릴리즈를 조회해 MelonLoader를 설치하고, `appmanifest_*.acf` 읽기 전용/자동 업데이트 차단 해제 기능(`AcfUnlocker`)을 제공한다.
  - Windows 프록시 DLL은 `v0.7.3` 이하 `version.dll`과 `v0.7.4` 이상 `winhttp.dll`을 모두 지원하며, 교체·미설치 외부 프록시 보호 대상에 함께 포함한다. 또한 `MelonLoader\`만 있고 프록시 DLL이 둘 다 누락된 경우(`MissingProxy`, 백신 격리 등)를 감지해 교체가 켜져 있으면 같은 버전이라도 복구 대상으로 잡는다. (2026-12-20 기준 Windows Defender가 `v0.7.4`의 `winhttp.dll`을 `Trojan:Win32/Posilod.CA!cl`로 차단함을 확인 — 실설치 시 사용자 측 예외 판단 또는 `v0.7.3` zip 직접 선택 필요.)
  - 「MelonLoader 설치」 메뉴는 `최신 버전 자동 설치…`(0.7.3+ 최신 정식, 2026-12-22 기준 `v0.7.5`), `버전 선택 설치… (0.6~0.7)`(프리릴리스 `v0.6.0` 포함, 기존 안전장치 유지), `zip 직접 선택…`(현재 보기, 규칙 미적용), `최신 버전 zip 다운로드… (0.7.4·0.7.5 등)`(스캔·게임 체크 없이 선택한 릴리스의 x64·x86 zip을 `<저장폴더>\<tag>\`에 저장하고 캐시에 보관, 완료 후 탐색기 열기 지원)을 제공한다.
  - 「직접 만든 빌드 설치…」·「직접 만든 빌드 추가…」(2026-12-24, 사용자 요청 "우리가 만든 멜론로더 0.7.4랑 0.7.5를 넣을 수 있게"): `CustomMelonBuilds.cs`가 `%LOCALAPPDATA%\SteamGameTool\MelonLoader\custom\<버전>\MelonLoader.x64.zip|x86.zip`을 보관한다. **steam-game-tool-rs와 같은 폴더를 쓰므로 구조를 바꾸면 두 도구를 함께 고친다.** 캐시가 아니라서 지우면 다시 빌드해야 한다.
    - 공식판과 버전 번호가 같아 버전으로는 구별할 수 없다. 같은 빌드인지는 프록시 DLL·`MelonLoader.dll`의 크기와 CRC-32로 가린다(`IsSameBuild`). 자동 설치·버전 선택 설치는 번호만 보므로 직접 만든 빌드를 공식판으로 되돌리지 않는다. 되돌리기는 「zip 직접 선택…」이다.
    - **공식 v0.7.5 x86은 32비트 게임을 시작하자마자 끈다(`0xC000007B`).** 프록시가 시스템 DLL을 `\\?\GLOBALROOT\SystemRoot\System32\`로 넘기는데 WOW64가 `SysWOW64`로 바꾸지 않아서다(2026-12-24, 상류 소스를 공식 CI 옵션으로 빌드해 확인). `OpenPackage`가 x86 프록시에 이 문자열이 있으면 `Breaks32Bit`로 표시하고, 모든 설치 방법에서 32비트 게임만 건너뛴다(`MelonSkip.Breaks32Bit`). 직접 만든 v0.7.5는 `SysWOW64`로 고쳐 두었다.
    - 2026-12-24 실설치 확인: 게임 사본(Mono x64·x86, IL2CPP x64·x86)에 v0.7.4·v0.7.5를 이 코드로 설치하고 창 없이 켜서 `0 Mods loaded`·`Assembly Generation Successful`까지 봤다.
    - 빌드 방법(두 버전 모두 프록시가 `version.dll`, x86 Il2CppInterop overflow 패치 포함): `H:\source\repos\MelonLoader`의 `v0.7.4-version-dll`·`v0.7.5-version-dll` 브랜치. 상류 저장소라 푸시하지 않는다. NativeAOT 링커가 `vswhere.exe`를 찾으므로 `C:\Program Files (x86)\Microsoft Visual Studio\Installer`를 PATH에 넣고 `dotnet build MelonLoader.sln -c Release -p:Platform=<x64|x86> -p:ForceRID=win-<x64|x86> -p:Version=<버전>`을 두 번 돌린다. v0.7.5는 상류 CI처럼 `-p:StaticForwarders=true -p:NoDotnetDownload=true`를 더한다(v0.7.4에는 없는 옵션). 결과는 `Output\Release\win-x64|win-x86`이고, 「직접 만든 빌드 추가…」에서 저장소 폴더를 고르면 둘 다 들어간다.
    - **2026-12-30 추가 패치 (`v0.7.5-version-dll`, 커밋 `d41d7ee`):** `tools/PatchX86CctorThread`로 `win-x86` 빌드 시 `Il2CppInterop.Runtime.dll`의 `Il2CppClass_*` 31개 구조체 `cctor_thread`를 `UInt64` → `UIntPtr`로 치환한다. 32비트 IL2CPP 게임(`Braveland Wizard`, Unity `2020.3.30f1`)에서 `cctor_thread`가 4바이트(`size_t`)인데 8바이트로 읽혀 `_bitfield0`이 `0xba` → `0xbe`로 밀리면서 `Il2CppSystem.Object`를 value type으로 오판해 `No Support Module Loaded!`가 나던 문제를 고친 것이다. `%LOCALAPPDATA%\SteamGameTool\MelonLoader\custom\v0.7.5\MelonLoader.x86.zip` 갱신 완료.
- **화면/내보내기 분리 (`MainWindow.axaml.cs`, `MainWindow.FoldersAndExport.cs`, `MainWindow.Installers.cs`, `GameExport.cs`, `ExportLists.cs`):**
  - 600줄 초과 파일 분할 리팩토링 반영.

```powershell
dotnet test "H:\source\repos\steam game tool\steam game tool.slnx"
dotnet build "H:\source\repos\steam game tool\steam game tool.slnx" -c Release
```

## 화면 모양 (2026-12-23)

- 게임 목록이 비었을 때 찾는 중인지, 보여 줄 것이 없는지, 무엇을 누르면 되는지 목록 자리에 적는다.
- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.

## 성능 (2026-12-30)

- **ACF 검사(`AcfUnlocker.InspectAll`)는 `steamapps` 폴더 목록을 한 번만 읽는다.** 예전에는 매니페스트마다 `.bak*`를 찾느라 파일 1,200개짜리 폴더를 1,200번 다시 읽었다. 파일 캐시가 있는 상태에서 1,242개가 0.24초 → 0.06초였고 결과는 같았다. 디스크에서 처음 읽을 때의 차이는 재지 않았다(같은 식으로 고친 Rust판은 167초 → 14초). `steam unreal tool`에도 같은 코드가 있다.
- **직접 만든 빌드 설치 계획은 설치된 DLL의 CRC를 기억한다(`InstalledCrcCache`).** 이미 깔린 빌드인지 가리려고 매번 DLL 약 10GB를 읽던 것을, 경로·크기·수정 시각·만든 시각이 같으면 건너뛴다. 파일은 `%LOCALAPPDATA%\SteamGameTool\MelonLoader\installed-crc.json`이고 **steam-game-tool-rs와 함께 쓰므로 형식을 바꾸면 두 도구를 함께 고친다.** 지워도 다음에 다시 읽을 뿐이다.
- 수정 시각이 2000년 이전인 파일은 기억하지 않는다. `ExtractToFile`이 zip에 적힌 시각을 그대로 옮기므로, 시각이 빈 zip에서 풀린 파일은 다시 깔려도 시각이 같다.
- 테스트 216개를 통과했다. 실제 창에서 눌러 보지는 않았다.
- **2026-12-31:** `MainWindow.Installers.cs`의 비동기 작업·대화상자(`RunAutoInstallAsync`, `OnMelonDownloadClick`, `OnMelonCustomAddClick`)에 `_isClosed` 가드를 보강해 창 종료 후 백그라운드 다운로드·UI 접근을 막았다(Release 빌드 경고 0, 테스트 216/216 통과).
