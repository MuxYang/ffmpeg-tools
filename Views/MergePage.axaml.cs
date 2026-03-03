using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FFmpegTools.ViewModels;
using FluentAvalonia.UI.Controls;

namespace FFmpegTools.Views;

public partial class MergePage : UserControl
{
    private MergeViewModel ViewModel => (MergeViewModel)DataContext!;

    public MergePage()
    {
        InitializeComponent();
        DataContext = new MergeViewModel();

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

    private void AddFiles_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _ = SelectFilesAsync();
    }

    private async Task SelectFilesAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "选择文件",
                AllowMultiple = true,
            });

        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();
            if (path != null && !ViewModel.InputFiles.Contains(path))
                ViewModel.InputFiles.Add(path);
        }
    }

    private async void BrowseOutputFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = "选择输出文件路径",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("视频文件")
                    {
                        Patterns = new[] { "*.mp4", "*.mkv", "*.avi", "*.mov", "*.flv" }
                    },
                    FilePickerFileTypes.All
                }
            });

        if (file != null)
        {
            var path = file.TryGetLocalPath();
            if (path != null)
                ViewModel.OutputPath = path;
        }
    }
}
