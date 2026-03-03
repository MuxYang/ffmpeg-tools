using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FFmpegTools.ViewModels;

namespace FFmpegTools.Views;

public partial class MediaInfoPage : UserControl
{
    private MediaInfoViewModel ViewModel => (MediaInfoViewModel)DataContext!;

    public MediaInfoPage()
    {
        InitializeComponent();
        DataContext = new MediaInfoViewModel();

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
        var files = e.Data.GetFiles()?.ToList();
        if (files is { Count: > 0 })
        {
            var path = files[0].TryGetLocalPath();
            if (path != null)
                ViewModel.AnalyzeFile(path);
        }
    }

    private async void BrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择媒体文件",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("媒体文件")
                {
                    Patterns = new[]
                    {
                        "*.mp4", "*.mkv", "*.avi", "*.mov", "*.wmv", "*.flv", "*.webm", "*.ts",
                        "*.mp3", "*.flac", "*.wav", "*.m4a", "*.ogg", "*.opus", "*.wma", "*.aac",
                        "*.aiff", "*.ac3", "*.*"
                    }
                },
                FilePickerFileTypes.All
            }
        });

        if (files.Count > 0)
        {
            var path = files[0].TryGetLocalPath();
            if (path != null)
                ViewModel.AnalyzeFile(path);
        }
    }
}
