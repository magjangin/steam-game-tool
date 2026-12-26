using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace steam_game_tool
{
    public partial class MainWindow
    {
        private async void OnBrowseClick(object? sender, RoutedEventArgs e)
        {
            // async void 이므로 예외가 새어 나가면 프로세스가 죽는다. 반드시 여기서 잡는다.
            try
            {
                var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "steamapps\\common 폴더 선택",
                    AllowMultiple = false,
                });
                if (_isClosed) return;
                var path = folders.FirstOrDefault()?.TryGetLocalPath();
                if (!string.IsNullOrEmpty(path)) RootBox.Text = path;
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "폴더 선택 실패: " + ex.Message;
            }
        }

        private async void OnAddFolderClick(object? sender, RoutedEventArgs e)
        {
            try
            {
                var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "추가할 폴더(라이브러리 또는 단일 게임 보존본) 선택",
                    AllowMultiple = true,
                });
                if (_isClosed) return;
                var paths = folders.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
                if (paths.Count > 0)
                {
                    // 스캔할 때와 같은 규칙으로 나눠야 입력란의 경로가 어긋나지 않는다.
                    var existing = SteamLibraries.SplitRootList(RootBox.Text);
                    existing.AddRange(paths.Where(p => !existing.Contains(p, StringComparer.OrdinalIgnoreCase)));
                    RootBox.Text = string.Join("; ", existing);
                }
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "폴더 추가 실패: " + ex.Message;
            }
        }

        /// <summary>
        /// 자동 감지가 무엇을 찾는지 미리 보여 준다. 스캔은 하지 않는다.
        /// 모든 드라이브를 훑으므로 백그라운드에서 돌린다 — 네트워크 드라이브나 잠든 외장 디스크가 있으면 오래 걸릴 수 있다.
        /// </summary>
        private async void OnAutoClick(object? sender, RoutedEventArgs e)
        {
            RootBox.Text = "";
            StatusText.Text = "Steam 라이브러리를 찾는 중...";
            try
            {
                var found = await Task.Run(SteamScanner.FindCommonFolders);
                if (_isClosed) return;
                StatusText.Text = found.Count > 0
                    ? "자동 감지된 폴더: " + string.Join("  |  ", found)
                    : "자동 감지 실패 — 폴더를 직접 지정하세요.";
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "자동 감지 실패: " + ex.Message;
            }
        }

        private async void OnExportClick(object? sender, RoutedEventArgs e)
        {
            if (_view.Count == 0)
            {
                StatusText.Text = "저장할 목록이 없습니다. 먼저 스캔하세요.";
                return;
            }

            var marker = SelectedMarker;
            var definition = ExportLists.For(marker);
            // async void 이므로 저장 창 호출까지 try 안에 둔다. 예외가 새어 나가면 프로세스가 죽는다.
            try
            {
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "목록을 TXT로 저장",
                    SuggestedFileName = definition.FileName,
                    DefaultExtension = "txt",
                    FileTypeChoices = new[]
                    {
                        new FilePickerFileType("텍스트 파일") { Patterns = new[] { "*.txt" } },
                    },
                });
                if (file is null || _isClosed) return;

                var gamesOnly = GamesOnlyCheck.IsChecked == true;
                var last = _last!;
                var text = await Task.Run(() => ExportLists.Generate(last, marker, gamesOnly));
                await using (var stream = await file.OpenWriteAsync())
                {
                    await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
                    await writer.WriteAsync(text);
                }
                if (!_isClosed) StatusText.Text = $"저장 완료: {file.TryGetLocalPath()} ({_view.Count}개)";
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "저장 실패: " + ex.Message;
            }
        }

        private async void OnExportAllClick(object? sender, RoutedEventArgs e)
        {
            var result = _last;
            if (result is null)
            {
                StatusText.Text = "저장할 목록이 없습니다. 먼저 스캔하세요.";
                return;
            }

            try
            {
                var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "6개 목록을 저장할 폴더 선택",
                    AllowMultiple = false,
                });
                var folder = folders.FirstOrDefault()?.TryGetLocalPath();
                if (string.IsNullOrEmpty(folder) || _isClosed) return;

                // 보기 콤보박스 항목을 그대로 따른다. 화면 목록과 저장 목록이 어긋나지 않게 한다.
                var markers = FilterCombo.Items.OfType<ComboBoxItem>().Select(i => i.Tag).OfType<Marker>().ToArray();
                var gamesOnly = GamesOnlyCheck.IsChecked == true;
                var written = await Task.Run(() => ExportLists.WriteAll(result, markers, gamesOnly, folder));
                if (!_isClosed) StatusText.Text = $"저장 완료: {folder} (파일 {written.Count}개)";
            }
            catch (Exception ex)
            {
                if (!_isClosed) StatusText.Text = "저장 실패: " + ex.Message;
            }
        }
    }
}
