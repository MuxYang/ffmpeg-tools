using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FFmpegTools.ViewModels;

namespace FFmpegTools.Views;

public partial class SettingsPage : UserControl
{
    private SettingsViewModel ViewModel => (SettingsViewModel)DataContext!;

    public SettingsPage()
    {
        InitializeComponent();
        DataContext = new SettingsViewModel();
    }

    private async void BrowseFFmpeg_Click(object? sender, RoutedEventArgs e)
    {
        var path = await BrowseExecutable("选择 ffmpeg 可执行文件");
        if (path != null)
            ViewModel.FfmpegPath = path;
    }

    private async void BrowseFFprobe_Click(object? sender, RoutedEventArgs e)
    {
        var path = await BrowseExecutable("选择 ffprobe 可执行文件");
        if (path != null)
            ViewModel.FfprobePath = path;
    }

    private async void BrowseOutputDir_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "选择默认输出目录",
            AllowMultiple = false,
        });

        if (folders.Count > 0)
        {
            var path = folders[0].TryGetLocalPath();
            if (path != null)
                ViewModel.DefaultOutputDirectory = path;
        }
    }

    private async Task<string?> BrowseExecutable(string title)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return null;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("可执行文件") { Patterns = new[] { "*.exe", "*" } },
                FilePickerFileTypes.All
            }
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }
}
