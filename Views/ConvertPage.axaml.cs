using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FFmpegTools.ViewModels;
using FluentAvalonia.UI.Controls;

namespace FFmpegTools.Views;

public partial class ConvertPage : UserControl
{
    private ConvertViewModel ViewModel => (ConvertViewModel)DataContext!;

    public ConvertPage()
    {
        InitializeComponent();
        DataContext = new ConvertViewModel();

        AddHandler(DragDrop.DropEvent, OnDrop);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains(DataFormats.Files)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (!e.Data.Contains(DataFormats.Files)) return;

        var files = e.Data.GetFiles();
        if (files == null) return;

        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (path != null && File.Exists(path) && !ViewModel.InputFiles.Contains(path))
            {
                ViewModel.InputFiles.Add(path);
            }
        }
    }

    private async void AddFiles_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择媒体文件",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("媒体文件")
                {
                    Patterns = new[]
                    {
                        "*.mp4", "*.mkv", "*.avi", "*.mov", "*.wmv", "*.flv", "*.webm", "*.ts",
                        "*.mp3", "*.flac", "*.wav", "*.m4a", "*.ogg", "*.opus", "*.wma", "*.aac",
                        "*.aiff", "*.ac3"
                    }
                },
                FilePickerFileTypes.All
            }
        });

        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (path != null && !ViewModel.InputFiles.Contains(path))
            {
                ViewModel.InputFiles.Add(path);
            }
        }
    }

    private async void BrowseOutputDir_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "选择输出目录",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            var path = folders[0].TryGetLocalPath();
            if (path != null)
                ViewModel.OutputDirectory = path;
        }
    }
}
