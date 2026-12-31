using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace steam_game_tool
{
    public partial class MainWindow
    {
        /// <summary>zip 선택 창을 지난번 폴더에서 다시 열기 위한 값. 파일로 저장하지 않는다.</summary>
        private IStorageFolder? _melonZipFolder;

        /// <summary>다운로드 저장 폴더를 지난번 폴더에서 다시 열기 위한 값. 파일로 저장하지 않는다.</summary>
        private IStorageFolder? _melonDownloadFolder;

        /// <summary>직접 만든 빌드를 넣을 때 지난번 폴더에서 다시 열기 위한 값. 파일로 저장하지 않는다.</summary>
        private IStorageFolder? _melonCustomFolder;

        /// <summary>
        /// 자동 설치 대상 범위: 보기와 상관없이 전체 Unity 게임(「게임만」은 적용).
        /// 게임마다 규칙이 MBE·IL2CPP 만 고르고 구형 레거시·직접 지운 게임은 건너뛰므로 보기로 한 번 더 거를 필요가 없다.
        /// 보기에 묶여 있을 때 MonoBleedingEdge 보기에서 눌러 IL2CPP 게임(Gestalt 등 79개)이 빠진 일이 있었다(2026-09-21).
        /// </summary>
        private List<SteamGame> AutoInstallScope() =>
            _last is null ? [] : SteamScanner.Filter(_last, Marker.Any, GamesOnlyCheck.IsChecked == true).ToList();

        /// <summary>범위 안에서 체크된 게임이 곧 대상이다. 「zip 직접 선택…」은 지금 보기 목록(_view)을 넘긴다.</summary>
        private List<SteamGame>? MelonCandidates(IReadOnlyCollection<SteamGame> scope, out int uncheckedCount)
        {
            var games = scope.Where(g => g.InstallChecked).ToList();
            uncheckedCount = scope.Count - games.Count;
            if (scope.Count == 0)
            {
                StatusText.Text = "설치할 목록이 없습니다. 먼저 스캔하세요.";
                return null;
            }
            if (games.Count == 0)
            {
                StatusText.Text = "체크된 게임이 없습니다.";
                return null;
            }
            return games;
        }

        /// <summary>Steam 라이브러리의 모든 appmanifest_*.acf 에서 잠금(읽기 전용, AutoUpdateBehavior)을 풀고 .bak 백업을 복원·정리한다.</summary>
        private async void OnAcfUnlockClick(object? sender, RoutedEventArgs e)
        {
            var typed = SteamLibraries.SplitRootList(RootBox.Text);
            SetBusy(true);
            try
            {
                StatusText.Text = "Steam 매니페스트(appmanifest_*.acf)를 살피는 중...";
                var targets = await RunWithProgressAsync(report =>
                    AcfUnlocker.InspectAll(typed.Count > 0 ? typed : null,
                        (i, n, name) => report($"매니페스트 검사 중 {i}/{n}: {name}")));
                if (_isClosed) return;
                if (targets.Count == 0)
                {
                    StatusText.Text = "Steam 라이브러리에서 appmanifest_*.acf 파일을 찾지 못했습니다.";
                    return;
                }

                var report = AcfUnlocker.Summarize(targets);
                var ready = targets.Count(t => t.NeedsUnlock);
                Spinner.IsVisible = false;

                if (ready == 0)
                {
                    StatusText.Text = $"ACF 잠금 해제할 게임이 없습니다 (검사한 매니페스트 {targets.Count}개 모두 정상).";
                    await TextDialog.ShowAsync(this, "ACF 잠금 해제", report);
                    return;
                }

                if (!await TextDialog.ShowAsync(this, "ACF 잠금 해제", report, $"{ready}개 잠금 해제", "취소"))
                {
                    if (!_isClosed) StatusText.Text = "ACF 잠금 해제를 취소했습니다.";
                    return;
                }
                if (_isClosed) return;

                Spinner.IsVisible = true;
                var outcomes = await RunWithProgressAsync(report =>
                    AcfUnlocker.UnlockAll(targets, (i, n, t) => report($"ACF 잠금 해제 중 {i}/{n}: {t.Name}")));
                if (_isClosed) return;

                var failed = outcomes.Where(o => o.Error is not null).ToList();
                var succeeded = outcomes.Count - failed.Count;
                var restored = outcomes.Count(o => o.Error is null && o.RestoredFromBackup);
                var removedBaks = outcomes.Where(o => o.Error is null).Sum(o => o.RemovedBackupCount);

                StatusText.Text = $"ACF 잠금 해제 완료 {succeeded}개" +
                                  (restored > 0 ? $" (원본 백업 복원 {restored}개)" : "") +
                                  (removedBaks > 0 ? $" · .bak 정리 {removedBaks}개" : "") +
                                  $" · 전체 매니페스트 {targets.Count}개" +
                                  (failed.Count > 0 ? $" · 실패 {failed.Count}개" : "");

                if (failed.Count > 0)
                {
                    Spinner.IsVisible = false;
                    await TextDialog.ShowAsync(this, "ACF 잠금 해제 실패",
                        $"실패 {failed.Count}개\n\n" +
                        string.Join("\n", failed.Select(o => $"{o.Target.Name} ({Path.GetFileName(o.Target.AcfPath)})\n    {o.Error}")));
                }
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "ACF 잠금 해제 실패: " + ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        /// <summary>GitHub 에서 최신 정식 릴리스(0.7.3+)를 받아 설치한다.</summary>
        private async void OnMelonAutoClick(object? sender, RoutedEventArgs e) =>
            await RunAutoInstallAsync(pickVersion: false);

        /// <summary>GitHub 의 0.6~0.7 릴리스(프리릴리스 포함) 중 하나를 골라 설치한다.</summary>
        private async void OnMelonSelectVersionClick(object? sender, RoutedEventArgs e) =>
            await RunAutoInstallAsync(pickVersion: true);

        private async Task RunAutoInstallAsync(bool pickVersion)
        {
            var games = MelonCandidates(AutoInstallScope(), out var uncheckedCount);
            if (games is null) return;

            SetBusy(true);
            try
            {
                var replace = MelonReplaceCheck.IsChecked == true;
                StatusText.Text = "GitHub 에서 MelonLoader 릴리스 목록을 받는 중...";
                List<MelonRelease> releases;
                try { releases = await MelonReleaseClient.FetchAsync(); }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    if (!_isClosed) StatusText.Text = $"GitHub 에 접속하지 못했습니다 ({ex.Message}). 「MelonLoader 설치 ▸ zip 직접 선택…」으로 설치할 수 있습니다.";
                    return;
                }
                if (_isClosed) return;

                MelonRequirement? selectedRule = null;
                if (pickVersion)
                {
                    var selectable = MelonVersions.SelectableReleases(releases);
                    if (selectable.Count == 0)
                    {
                        StatusText.Text = "GitHub 에서 0.6~0.7 MelonLoader 릴리스를 찾지 못했습니다.";
                        return;
                    }
                    Spinner.IsVisible = false;
                    var chosen = await TextDialog.PickMelonReleaseAsync(this, selectable);
                    if (_isClosed) return;
                    if (chosen is null)
                    {
                        StatusText.Text = "MelonLoader 버전 선택을 취소했습니다.";
                        return;
                    }
                    selectedRule = MelonVersions.Exact(chosen);
                    Spinner.IsVisible = true;
                }

                StatusText.Text = $"설치 대상을 살피는 중 (0/{games.Count})...";
                var maxDop = Math.Clamp(Environment.ProcessorCount, 2, 6);
                var targets = await RunWithProgressAsync(report =>
                {
                    var done = 0;
                    return games
                        .AsParallel()
                        .AsOrdered()
                        .WithDegreeOfParallelism(maxDop)
                        .Select(g =>
                        {
                            var inspected = MelonLoaderInstaller.Inspect(g);
                            if (selectedRule is not null && inspected.Requirement is not null)
                                inspected = inspected with { Requirement = selectedRule };
                            var count = System.Threading.Interlocked.Increment(ref done);
                            report($"설치 대상을 살피는 중 ({count}/{games.Count}): {g.DisplayName}");
                            return inspected;
                        })
                        .ToList();
                });
                if (_isClosed) return;

                var required = MelonLoaderInstaller.RequiredDownloads(targets, releases, replace);
                List<MelonPackage> packages;
                if (required.Count == 0)
                {
                    packages = new List<MelonPackage>();
                }
                else
                {
                    StatusText.Text = $"MelonLoader 패키지 {required.Count}개 준비 중...";
                    var pkgTasks = required.Select(async item =>
                    {
                        var zip = await MelonReleaseClient.GetZipAsync(item.Release, item.Arch);
                        return await Task.Run(() => MelonLoaderInstaller.OpenPackage(zip, item.Release.Version));
                    });
                    packages = (await Task.WhenAll(pkgTasks)).ToList();
                }

                StatusText.Text = "설치 계획을 세우는 중...";
                var plans = await Task.Run(() => MelonLoaderInstaller.PlanAuto(targets, releases, packages, replace));
                if (_isClosed) return;
                var scope = "대상 범위: 보기와 상관없이 전체 Unity 게임" + (GamesOnlyCheck.IsChecked == true ? "(게임만)" : "") + " 중 체크된 게임\n\n";
                await ConfirmAndInstallAsync(plans, scope + MelonLoaderInstaller.Summarize(plans, packages, uncheckedCount, releases, selectedRule), uncheckedCount);
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "MelonLoader 설치 실패: " + ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        /// <summary>스캔이나 게임 체크 없이 GitHub 에서 선택한 MelonLoader 릴리스(0.7.4·0.7.5 등)의 x64·x86 zip 을 다운로드한다.</summary>
        private async void OnMelonDownloadClick(object? sender, RoutedEventArgs e)
        {
            SetBusy(true);
            try
            {
                StatusText.Text = "GitHub 에서 MelonLoader 릴리스 목록을 받는 중...";
                List<MelonRelease> releases;
                try { releases = await MelonReleaseClient.FetchAsync(); }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    if (!_isClosed) StatusText.Text = $"GitHub 에 접속하지 못했습니다 ({ex.Message}).";
                    return;
                }
                if (_isClosed) return;

                var selectable = MelonVersions.SelectableReleases(releases);
                if (selectable.Count == 0)
                {
                    StatusText.Text = "GitHub 에서 0.6~0.7 MelonLoader 릴리스를 찾지 못했습니다.";
                    return;
                }

                Spinner.IsVisible = false;
                var chosen = await TextDialog.PickMelonReleaseAsync(
                    this,
                    selectable,
                    title: "MelonLoader zip 다운로드 (0.6~0.7)",
                    description: "내려받을 MelonLoader 버전을 고르세요 (최신 정식 버전이 기본 선택됩니다).\n선택한 버전의 x64·x86 zip 을 고른 폴더 아래 <버전>\\ 폴더에 저장하고, 로컬 캐시에도 보관합니다.",
                    confirmText: "저장 폴더 선택…");
                if (_isClosed) return;
                if (chosen is null)
                {
                    StatusText.Text = "MelonLoader zip 다운로드를 취소했습니다.";
                    return;
                }

                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = $"MelonLoader {chosen.Tag} zip 저장 폴더 선택",
                    AllowMultiple = false,
                    SuggestedStartLocation = _melonDownloadFolder,
                });
                if (_isClosed) return;
                var destRoot = picked.Count > 0 ? picked[0].TryGetLocalPath() : null;
                if (string.IsNullOrWhiteSpace(destRoot))
                {
                    StatusText.Text = "MelonLoader zip 다운로드를 취소했습니다.";
                    return;
                }
                _melonDownloadFolder = picked[0];

                Spinner.IsVisible = true;
                var arches = chosen.Zips.Keys.OrderByDescending(a => a == PeArch.X64).ToList();
                if (!MelonVersions.IsSafePathSegment(chosen.Tag))
                    throw new InvalidDataException($"안전하지 않은 릴리스 태그입니다: {chosen.Tag}");
                var targetDir = Path.Combine(destRoot, chosen.Tag);
                Directory.CreateDirectory(targetDir);

                StatusText.Text = $"MelonLoader {chosen.Tag} zip {arches.Count}개 다운로드 중...";
                var saved = await Task.Run(async () =>
                {
                    var results = new List<(PeArch Arch, string Path, long Size)>();
                    foreach (var arch in arches)
                    {
                        if (_isClosed) break;
                        var cachedZip = await MelonReleaseClient.GetZipAsync(chosen, arch);
                        if (_isClosed) break;
                        var destPath = Path.Combine(targetDir, Path.GetFileName(cachedZip));
                        if (!string.Equals(Path.GetFullPath(cachedZip), Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
                        {
                            File.Copy(cachedZip, destPath, overwrite: true);
                        }
                        results.Add((arch, destPath, new FileInfo(destPath).Length));
                    }
                    return results;
                });

                var totalMb = saved.Sum(s => s.Size) / (1024.0 * 1024.0);
                if (_isClosed) return;
                StatusText.Text = $"MelonLoader {chosen.Tag} zip 다운로드 완료 ({saved.Count}개, {totalMb:F1} MB): {targetDir}";

                var lines = saved.Select(s => $"- {s.Arch.ToString().ToLowerInvariant()}: {Path.GetFileName(s.Path)} ({s.Size / (1024.0 * 1024.0):F1} MB)");
                var report = $"버전: {chosen.Tag}\n저장 위치: {targetDir}\n캐시 위치: {Path.Combine(MelonReleaseClient.CacheDirectory, chosen.Tag)}\n\n받은 파일:\n{string.Join("\n", lines)}\n\n※ 이후 「MelonLoader 설치 ▸ zip 직접 선택…」에서 위 파일을 바로 골라 설치할 수 있습니다.";

                Spinner.IsVisible = false;
                if (await TextDialog.ShowAsync(this, "MelonLoader 다운로드 완료", report, "폴더 열기", "닫기"))
                {
                    var psi = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
                    psi.ArgumentList.Add(targetDir);
                    using var _ = Process.Start(psi);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (_isClosed) return;
                StatusText.Text = $"MelonLoader zip 다운로드 실패 (보안 프로그램/권한 확인): {ex.Message}";
                Spinner.IsVisible = false;
                await TextDialog.ShowAsync(this, "MelonLoader 다운로드 실패",
                    $"파일을 저장하지 못했습니다. Windows Defender 등 보안 프로그램이 zip 또는 winhttp.dll(v0.7.4+)을 차단했는지 확인하세요.\n\n{ex.Message}");
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "MelonLoader zip 다운로드 실패: " + ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        /// <summary>가지고 있는 zip 을 체크된 게임 모두에 설치한다. 버전 규칙을 쓰지 않고 네트워크도 쓰지 않는다.</summary>
        private async void OnMelonZipClick(object? sender, RoutedEventArgs e)
        {
            var games = MelonCandidates(_view, out var uncheckedCount);
            if (games is null) return;

            SetBusy(true);
            try
            {
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "MelonLoader zip 선택 (x64·x86 을 함께 골라도 됩니다)",
                    AllowMultiple = true,
                    SuggestedStartLocation = _melonZipFolder,
                    FileTypeFilter = new[]
                    {
                        new FilePickerFileType("MelonLoader zip") { Patterns = new[] { "*.zip" } },
                    },
                });
                var paths = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
                if (paths.Count == 0 || _isClosed) return;
                _melonZipFolder = await files[0].GetParentAsync();
                if (_isClosed) return;

                var replace = MelonReplaceCheck.IsChecked == true;
                StatusText.Text = $"설치 대상을 확인하는 중 (0/{games.Count})...";
                var maxDop = Math.Clamp(Environment.ProcessorCount, 2, 6);
                var (packages, plans) = await RunWithProgressAsync(report =>
                {
                    var opened = MelonLoaderInstaller.OpenPackages(paths);
                    var done = 0;
                    var planned = games
                        .AsParallel()
                        .AsOrdered()
                        .WithDegreeOfParallelism(maxDop)
                        .Select(g =>
                        {
                            var plan = MelonLoaderInstaller.Plan(g, opened, replace);
                            var count = System.Threading.Interlocked.Increment(ref done);
                            report($"설치 대상을 확인하는 중 ({count}/{games.Count}): {g.DisplayName}");
                            return plan;
                        })
                        .ToList();
                    return (opened, planned);
                });
                if (_isClosed) return;
                await ConfirmAndInstallAsync(plans, MelonLoaderInstaller.Summarize(plans, packages, uncheckedCount), uncheckedCount);
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "MelonLoader 설치 실패: " + ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        /// <summary>보관소에 넣어 둔 직접 만든 빌드(0.7.4·0.7.5 등)를 골라 지금 보기 목록의 체크된 게임에 설치한다. 네트워크를 쓰지 않는다.</summary>
        private async void OnMelonCustomClick(object? sender, RoutedEventArgs e)
        {
            var games = MelonCandidates(_view, out var uncheckedCount);
            if (games is null) return;

            SetBusy(true);
            try
            {
                var builds = await Task.Run(() => CustomMelonBuilds.List());
                if (_isClosed) return;
                Spinner.IsVisible = false;
                if (builds.Count == 0)
                {
                    StatusText.Text = "직접 만든 MelonLoader 빌드가 없습니다. 「MelonLoader 설치 ▸ 직접 만든 빌드 추가…」로 먼저 넣으세요.";
                    return;
                }
                var chosen = await TextDialog.PickCustomMelonAsync(this, builds);
                if (_isClosed) return;
                if (chosen is null)
                {
                    StatusText.Text = "MelonLoader 빌드 선택을 취소했습니다.";
                    return;
                }

                Spinner.IsVisible = true;
                StatusText.Text = $"설치 대상을 살피는 중 (0/{games.Count})...";
                var replace = MelonReplaceCheck.IsChecked == true;
                var maxDop = Math.Clamp(Environment.ProcessorCount, 2, 6);
                var (packages, plans) = await RunWithProgressAsync(report =>
                {
                    var opened = CustomMelonBuilds.Open(chosen);
                    var cache = new InstalledCrcCache(InstalledCrcCache.DefaultFile);
                    var done = 0;
                    var planned = games
                        .AsParallel()
                        .AsOrdered()
                        .WithDegreeOfParallelism(maxDop)
                        .Select(g =>
                        {
                            var inspected = MelonLoaderInstaller.Inspect(g);
                            var plan = MelonLoaderInstaller.PlanCustom(inspected, opened, replace, cache);
                            var count = System.Threading.Interlocked.Increment(ref done);
                            report($"설치 대상을 살피는 중 ({count}/{games.Count}): {g.DisplayName}");
                            return plan;
                        })
                        .ToList();
                    cache.Save();
                    return (opened, planned);
                });
                if (_isClosed) return;
                await ConfirmAndInstallAsync(plans,
                    "대상 범위: 지금 보기 목록에서 체크된 게임\n\n" + MelonLoaderInstaller.Summarize(plans, packages, uncheckedCount), uncheckedCount);
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "MelonLoader 설치 실패: " + ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        /// <summary>직접 만든 MelonLoader 빌드(빌드 결과 폴더 또는 zip 이 든 폴더)를 보관소에 넣는다. 게임에는 아직 설치하지 않는다.</summary>
        private async void OnMelonCustomAddClick(object? sender, RoutedEventArgs e)
        {
            SetBusy(true);
            try
            {
                Spinner.IsVisible = false;
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = @"MelonLoader 빌드 폴더 선택 (MelonLoader 저장소, Output\Release, zip 이 든 폴더)",
                    AllowMultiple = false,
                    SuggestedStartLocation = _melonCustomFolder,
                });
                if (_isClosed) return;
                if (picked.Count == 0 || picked[0].TryGetLocalPath() is not { } source)
                {
                    StatusText.Text = "직접 만든 빌드 추가를 취소했습니다.";
                    return;
                }
                _melonCustomFolder = picked[0];

                Spinner.IsVisible = true;
                StatusText.Text = "MelonLoader 빌드를 넣는 중...";
                var added = await Task.Run(() => CustomMelonBuilds.Import(source));
                if (_isClosed) return;
                StatusText.Text = "직접 만든 빌드를 넣었습니다: " +
                    string.Join(", ", added.Select(b => $"{b.Tag} ({string.Join("·", b.Zips.Keys.OrderDescending().Select(MelonLoaderInstaller.Describe))})")) +
                    $" — {CustomMelonBuilds.DefaultRoot}";
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "직접 만든 빌드 추가 실패: " + ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        private async Task ConfirmAndInstallAsync(List<MelonPlan> plans, string report, int uncheckedCount)
        {
            if (_isClosed) return;
            Spinner.IsVisible = false;
            var ready = plans.Count(p => p.Skip == MelonSkip.None);
            if (ready == 0)
            {
                StatusText.Text = "설치할 게임이 없습니다 — 체크된 게임이 모두 건너뜀 대상입니다.";
                await TextDialog.ShowAsync(this, "MelonLoader 설치", report);
                return;
            }
            if (!await TextDialog.ShowAsync(this, "MelonLoader 설치", report, $"{ready}개 설치", "취소"))
            {
                if (!_isClosed) StatusText.Text = "MelonLoader 설치를 취소했습니다.";
                return;
            }
            if (_isClosed) return;

            Spinner.IsVisible = true;
            var outcomes = await RunWithProgressAsync(report =>
                MelonLoaderInstaller.InstallAll(plans,
                    stageProgress: (i, n, g, stage) => report($"MelonLoader 설치 중 ({i}/{n}) · {stage}: {g.DisplayName}")));
            if (_isClosed) return;

            var failed = outcomes.Where(o => o.Error is not null).ToList();
            var replaced = outcomes.Count(o => o.Error is null && o.Plan.Replaces);
            StatusText.Text = $"MelonLoader 설치 완료 {outcomes.Count - failed.Count}개" + (replaced > 0 ? $"(교체 {replaced})" : "") +
                              $" · 건너뜀 {plans.Count - ready}개 · 실패 {failed.Count}개" +
                              (uncheckedCount > 0 ? $" · 체크 해제 {uncheckedCount}개 제외" : "");
            if (failed.Count > 0)
            {
                Spinner.IsVisible = false;
                await TextDialog.ShowAsync(this, "MelonLoader 설치 실패",
                    $"실패 {failed.Count}개 — 이 게임들은 이번에 만든 파일을 지우고 교체 전 설치를 되돌렸습니다.\n\n" +
                    string.Join("\n", failed.Select(o => $"{o.Plan.Game.DisplayName}\n    {o.Error}")));
            }
        }
    }
}
