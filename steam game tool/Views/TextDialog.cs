using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace steam_game_tool;

/// <summary>긴 안내문과 확인·닫기 버튼만 있는 대화 상자. Avalonia 에는 기본 메시지 상자가 없다.</summary>
public sealed class TextDialog : Window
{
    private TextDialog(string title, string message, string? confirmText, string closeText)
    {
        Title = title;
        Width = 620;
        Height = 520;
        MinWidth = 400;
        MinHeight = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
        };
        if (confirmText is not null)
        {
            var confirm = new Button { Content = confirmText };
            confirm.Click += (_, _) => Close(true);
            buttons.Children.Add(confirm);
        }
        var close = new Button { Content = closeText, IsCancel = true };
        close.Click += (_, _) => Close(false);
        buttons.Children.Add(close);
        DockPanel.SetDock(buttons, Dock.Bottom);

        Content = new DockPanel
        {
            Margin = new Thickness(16),
            Children =
            {
                buttons,
                new ScrollViewer
                {
                    Content = new SelectableTextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                },
            },
        };
    }

    /// <summary>확인 버튼을 누르면 true. 닫기·Esc·창 닫기는 false.</summary>
    public static Task<bool> ShowAsync(Window owner, string title, string message,
        string? confirmText = null, string closeText = "닫기") =>
        new TextDialog(title, message, confirmText, closeText).ShowDialog<bool>(owner);

    /// <summary>0.6~0.7 MelonLoader 릴리스 중 하나를 고르는 대화 상자. 취소하면 null.</summary>
    public static Task<MelonRelease?> PickMelonReleaseAsync(
        Window owner,
        IReadOnlyList<MelonRelease> releases,
        string title = "MelonLoader 버전 선택 (0.6~0.7)",
        string description = "설치할 MelonLoader 버전을 고르세요 (0.6~0.7, 프리릴리스 포함).\n구형 레거시 Mono·지운 흔적·안티치트·BepInEx·외부 프록시 제외 규칙은 그대로 유지됩니다.",
        string confirmText = "설치 대상 확인…")
    {
        var newestStable = releases.ToList().FindIndex(r => !r.Prerelease);
        return PickAsync(owner, releases, r => FormatReleaseLabel(r, releases), newestStable, title, description, confirmText);
    }

    /// <summary>보관소에 넣어 둔 직접 만든 빌드 중 하나를 고르는 대화 상자. 취소하면 null.</summary>
    public static Task<CustomMelonBuild?> PickCustomMelonAsync(Window owner, IReadOnlyList<CustomMelonBuild> builds) =>
        PickAsync(owner, builds,
            b => $"{b.Tag} 직접 만든 빌드 ({string.Join("·", b.Zips.Keys.OrderDescending().Select(MelonLoaderInstaller.Describe))})", 0,
            "직접 만든 MelonLoader 빌드 선택",
            "설치할 빌드를 고르세요.\n지금 보기 목록에서 체크된 게임이 대상입니다. 구형 레거시 Mono·지운 흔적·안티치트·BepInEx·외부 프록시 제외 규칙은 그대로 유지됩니다.",
            "설치 대상 확인…");

    private static Task<T?> PickAsync<T>(Window owner, IReadOnlyList<T> choices, Func<T, string> label, int defaultIndex,
        string title, string description, string confirmText) where T : class
    {
        var combo = new ComboBox
        {
            ItemsSource = choices.Select(label).ToList(),
            SelectedIndex = Math.Max(defaultIndex, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 8, 0, 0),
        };

        var window = new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var confirm = new Button { Content = confirmText, IsDefault = true };
        confirm.Click += (_, _) =>
        {
            var idx = combo.SelectedIndex;
            window.Close(idx >= 0 && idx < choices.Count ? choices[idx] : null);
        };
        var cancel = new Button { Content = "취소", IsCancel = true };
        cancel.Click += (_, _) => window.Close(null);

        window.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = description,
                    TextWrapping = TextWrapping.Wrap,
                },
                combo,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 12, 0, 0),
                    Children = { confirm, cancel },
                },
            },
        };

        return window.ShowDialog<T?>(owner);
    }

    private static string FormatReleaseLabel(MelonRelease release, IReadOnlyList<MelonRelease> all)
    {
        var newestStable = all.FirstOrDefault(r => !r.Prerelease);
        var suffix = release.Prerelease
            ? " (프리릴리스)"
            : newestStable is not null && release.Tag == newestStable.Tag
                ? " (최신 정식)"
                : "";
        return $"{release.Tag}{suffix}";
    }
}
