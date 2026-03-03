using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FFmpegTools.ViewModels;
using FluentAvalonia.UI.Controls;

namespace FFmpegTools.Views;

public partial class FrameExtractPage : UserControl
{
    private FrameExtractViewModel ViewModel => (FrameExtractViewModel)DataContext!;

    public FrameExtractPage()
    {
        InitializeComponent();
        DataContext = new FrameExtractViewModel();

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

    private async void BrowseOutputDir_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = "选择输出目录"
            });

        if (folders.Count > 0)
        {
            var path = folders[0].TryGetLocalPath();
            if (path != null)
                ViewModel.OutputDirectory = path;
        }
    }
}
