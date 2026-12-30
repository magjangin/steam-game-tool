using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace steam_game_tool
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<SteamGame> _view = new();
        private ScanResult? _last;

        /// <summary>일괄 변경 중에는 게임마다 오는 변경 알림으로 전체 체크박스를 다시 세지 않는다(게임 수의 제곱만큼 돌았다).</summary>
        private bool _bulkChecking;

        /// <summary>창이 닫힌 뒤 도착하는 비동기 콜백·모달 호출을 막는다.</summary>
        private bool _isClosed;

        public MainWindow()
        {
            InitializeComponent();
            GameList.ItemsSource = _view;
        }

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            base.OnClosed(e);
        }

        /// <summary>
        /// 선택된 필터. 값은 ComboBoxItem 의 Tag 에서 읽는다.
        /// 항목 순서에 기대지 않으므로 XAML 에서 순서를 바꿔도 안전하다.
        /// </summary>
        private Marker SelectedMarker =>
            (FilterCombo.SelectedItem as ComboBoxItem)?.Tag is Marker m ? m : Marker.Any;

        private async void OnScanClick(object? sender, RoutedEventArgs e)
        {
            // 입력된 폴더가 있으면 그것들(세미콜론·줄 바꿈으로 구분), 비어 있으면 자동 감지.
            // 입력한 폴더가 하나도 없으면 자동 감지로 넘어가지 않는다. 한 폴더만 보려던 사람에게 전체 결과를 주지 않기 위해서다.
            var typed = SteamLibraries.SplitRootList(RootBox.Text);
            List<string>? roots = null;
            var missingRoots = new List<string>();
            if (typed.Count > 0)
            {
                var existing = typed.Where(Directory.Exists).ToList();
                missingRoots = typed.Except(existing).ToList();
                roots = existing;
                if (existing.Count == 0)
                {
                    StatusText.Text = "입력한 폴더가 없습니다: " + string.Join("  |  ", missingRoots) +
                                      " — 자동 감지로 스캔하려면 입력란을 비우거나 「폴더 ▸ 자동 감지」를 누르세요.";
                    return;
                }
            }

            // 스캔 중에는 설치·ACF 버튼도 잠근다. 비어 가는 목록이나 이전 결과로 설치가 돌지 않게 한다.
            SetBusy(true);
            SummaryText.Text = "스캔 중...";
            StatusText.Text = "";
            ReplaceView([]);

            var previous = _last;
            try
            {
                var (result, inventory) = await RunWithProgressAsync(report =>
                {
                    var scanned = SteamScanner.Scan(roots, report);
                    // 대표 플레이어는 처음 읽을 때 계산된다(동률이면 데이터 폴더 크기를 전부 더함). 여기서 끝내 UI 스레드가 멈추지 않게 한다.
                    GameClassification.Validate(scanned.Games);
                    if (scanned.Roots.Count == 0) return (scanned, ScanInventory.InventoryCheck.None);

                    var check = ScanInventory.CheckPersistent(scanned);
                    if (previous is not null && previous.Roots.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(scanned.Roots))
                        check = check.Merge(ScanInventory.Check(ScanInventory.BaselineOf(previous), ScanInventory.BaselineOf(scanned)));
                    return (scanned, check);
                });
                if (_isClosed) return;

                if (_last is not null)
                {
                    // 설치 후 다시 스캔해도 사용자가 풀어 둔 체크는 그대로 둔다.
                    var excluded = _last.Games.Where(g => !g.InstallChecked)
                        .Select(g => g.InstallDir).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    foreach (var g in result.Games)
                        if (excluded.Contains(g.InstallDir)) g.InstallChecked = false;
                    foreach (var g in _last.Games) g.PropertyChanged -= OnInstallCheckedChanged;
                }
                // 목록에서 하나씩 체크를 바꿔도 「MelonLoader 설치 대상」 체크박스와 개수가 따라가게 한다.
                foreach (var g in result.Games) g.PropertyChanged += OnInstallCheckedChanged;
                _last = result;
                ApplyFilter();

                if (result.Roots.Count == 0)
                {
                    SummaryText.Text = "스캔할 폴더를 찾지 못했습니다.";
                    StatusText.Text = "스캔 폴더에 steamapps\\common 또는 게임 폴더 경로를 지정해 보세요.";
                }
                else
                {
                    SummaryText.Text = BuildSummary(result);
                    StatusText.Text = BuildStatus(result, inventory, missingRoots);
                }
            }
            catch (Exception ex)
            {
                if (_isClosed) return;
                SummaryText.Text = "스캔 중 오류가 발생했습니다.";
                StatusText.Text = ex.Message;
            }
            finally
            {
                if (!_isClosed) SetBusy(false);
            }
        }

        /// <summary>
        /// 백그라운드에서 일을 돌리며 진행 메시지를 상태 줄에 띄운다.
        /// 진행 메시지가 완료 메시지보다 늦게 처리될 수 있으므로, 일이 끝난 뒤 도착한 것은 버린다.
        /// </summary>
        private async Task<T> RunWithProgressAsync<T>(Func<Action<string>, T> work)
        {
            var running = true;
            string? pending = null;
            var scheduled = 0;
            void Flush()
            {
                if (!running || _isClosed) return;
                var msg = System.Threading.Interlocked.Exchange(ref pending, null);
                if (msg is not null) StatusText.Text = msg;
            }
            try
            {
                return await Task.Run(() => work(msg =>
                {
                    // 마지막 메시지를 항상 보관해 두었다가 UI 스레드에 반영한다(50ms 내 드롭으로 앞 게임 이름에 멈춰 보이는 현상 방지).
                    System.Threading.Interlocked.Exchange(ref pending, msg);
                    if (System.Threading.Interlocked.CompareExchange(ref scheduled, 1, 0) != 0) return;
                    _ = Task.Delay(50).ContinueWith(_ =>
                    {
                        System.Threading.Interlocked.Exchange(ref scheduled, 0);
                        Dispatcher.UIThread.Post(Flush);
                    }, TaskScheduler.Default);
                }));
            }
            finally
            {
                // await 뒤라 UI 스레드에서 실행된다. 이후에 처리되는 Post 는 모두 버려진다.
                running = false;
            }
        }

        /// <summary>
        /// 마커 집계 요약. 개수는 모두 집계 대상(<see cref="ScanResult.CountedGames"/>) 기준이며,
        /// 사운드트랙·소프트웨어·도구는 세지 않는다. 앞의 전체 개수도 같은 기준이라야 뒤의 개수와 분모가 맞는다.
        /// </summary>
        private static string BuildSummary(ScanResult result)
        {
            var scope = result.HasTypeInfo
                ? $"게임 {result.GameCount}개"
                : $"폴더 {result.GameCount}개";

            return $"{scope} — " +
                   $"Unity Mono {result.UnityMonoCount} · " +
                   $"Unity IL2CPP {result.UnityIl2CppCount} · " +
                   $"MonoBleedingEdge {result.MonoBleedingEdgeCount} · " +
                   $"구형 레거시(Data/Mono) {result.MonoLegacyCount} · " +
                   $"중첩(Unity) {result.NestedUnityCount} · " +
                   $"런타임 미확정 {result.CountedGames.Count(g => g.IsRuntimeUnresolved)} · 백엔드 미확정 {result.CountedGames.Count(g => g.IsBackendUnresolved)}";
        }

        /// <summary>
        /// 이전 스캔 대비 누락, 게임이 아닌 항목, 경고를 알리는 상태 줄.
        /// 「제외」의 개수와 요약 줄의 게임 수를 더하면 스캔한 폴더 수가 된다. 데모는 게임으로 세므로 「제외」에 넣지 않는다.
        /// </summary>
        private static string BuildStatus(ScanResult result, ScanInventory.InventoryCheck inventory,
            IReadOnlyCollection<string> missingRoots)
        {
            var parts = new List<string>();

            // 목록에서 사라진 게임을 가장 먼저 알린다. 폴더가 디스크에 남아 있는 동안 스캔할 때마다 다시 나온다.
            if (inventory.LostUnity.Count > 0)
                parts.Add($"⚠ 전에 Unity 로 분류됐는데 지금은 아닌 폴더 {inventory.LostUnity.Count}개: {Abbreviate(inventory.LostUnity)}" +
                          " (게임을 지웠다면 남은 폴더를 지우면 사라집니다)");
            if (inventory.MissingFolders.Count > 0)
                parts.Add($"⚠ 디스크에는 있는데 이번 스캔에서 빠진 폴더 {inventory.MissingFolders.Count}개: {Abbreviate(inventory.MissingFolders)}");
            if (missingRoots.Count > 0)
                parts.Add("⚠ 입력한 폴더 중 없는 것은 건너뜀: " + string.Join("  |  ", missingRoots));

            if (result.HasTypeInfo)
            {
                var others = new List<string>();
                void Add(string label, int n)
                {
                    if (n > 0) others.Add($"{label} {n}");
                }
                Add("사운드트랙", result.CountOf(SteamAppType.Music));
                Add("소프트웨어", result.CountOf(SteamAppType.Application));
                Add("도구", result.CountOf(SteamAppType.Tool));
                Add("영상", result.CountOf(SteamAppType.Video));
                Add("기타", result.CountOf(SteamAppType.Config) + result.CountOf(SteamAppType.Other));
                if (result.OrphanCount > 0) others.Add($"미설치 잔여 폴더 {result.OrphanCount}");

                if (others.Count > 0) parts.Add("제외: " + string.Join(" · ", others));
            }
            else
            {
                parts.Add("Steam 앱 목록을 읽지 못해 종류를 구분하지 못했습니다");
            }

            parts.Add("스캔 폴더: " + string.Join("  |  ", result.Roots));

            if (result.Warnings.Count > 0)
                parts.Add($"⚠ 읽지 못한 항목 {result.Warnings.Count}개 — 결과가 일부 누락될 수 있습니다");

            return string.Join("   ·   ", parts);
        }

        /// <summary>경로를 세 개까지 적고 나머지는 개수로 줄인다.</summary>
        private static string Abbreviate(IReadOnlyList<string> paths) =>
            string.Join(", ", paths.Take(3)) + (paths.Count > 3 ? $" 외 {paths.Count - 3}개" : "");

        /// <summary>스캔·ACF 잠금 해제·MelonLoader 설치는 한 번에 하나만 돈다. 도는 동안 세 버튼을 모두 잠근다.</summary>
        private void SetBusy(bool busy)
        {
            AcfUnlockButton.IsEnabled = !busy;
            MelonMenuButton.IsEnabled = !busy;
            ScanButton.IsEnabled = !busy;
            Spinner.IsVisible = busy;
        }

        /// <summary>
        /// 하나라도 풀려 있으면 모두 체크하고, 모두 체크돼 있으면 모두 푼다.
        /// 체크박스 자체의 전환 순서(미정 → 해제)는 따르지 않고 목록 상태로 정한다.
        /// </summary>
        private void OnSelectAllClick(object? sender, RoutedEventArgs e)
        {
            SetInstallChecked(_view.Any(g => !g.InstallChecked));
            UpdateSelectAll();
        }

        /// <summary>지금 보기 목록의 게임만 바꾼다. 다른 보기에 있는 게임의 체크는 그대로다.</summary>
        private void SetInstallChecked(bool value)
        {
            _bulkChecking = true;
            try
            {
                foreach (var g in _view) g.InstallChecked = value;
            }
            finally
            {
                _bulkChecking = false;
            }
        }

        private void OnInstallCheckedChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!_bulkChecking) UpdateSelectAll();
        }

        /// <summary>모두 체크면 체크, 모두 해제면 해제, 섞여 있으면 미정(null)으로 보인다.</summary>
        private void UpdateSelectAll()
        {
            var total = _view.Count;
            var checkedCount = _view.Count(g => g.InstallChecked);
            SelectAllCheck.IsEnabled = total > 0;
            SelectAllCheck.IsChecked = checkedCount == 0 ? false : checkedCount == total ? true : null;
            SelectAllCheck.Content = total == 0
                ? "MelonLoader 설치 대상"
                : $"MelonLoader 설치 대상 {checkedCount} / {total}개 체크";
        }

        private void OnFilterChanged(object? sender, RoutedEventArgs e) => ApplyFilter();

        private void ApplyFilter()
        {
            if (_last == null) return;
            ReplaceView(SteamScanner.Filter(_last, SelectedMarker, GamesOnlyCheck.IsChecked == true));
        }

        /// <summary>
        /// 보기 목록을 통째로 바꾼다. 항목을 하나씩 Add 하면 목록 컨트롤이 게임마다 변경 알림을 받아 다시 배치한다.
        /// </summary>
        private void ReplaceView(IEnumerable<SteamGame> games)
        {
            _view = new ObservableCollection<SteamGame>(games);
            GameList.ItemsSource = _view;
            UpdateSelectAll();
        }
    }
}
