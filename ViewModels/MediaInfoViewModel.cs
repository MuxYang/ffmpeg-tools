using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FFmpegTools.Models;
using FFmpegTools.Utils;

namespace FFmpegTools.ViewModels;

public partial class MediaInfoViewModel : ObservableObject
{
    [ObservableProperty] private string _filePath = "";
    [ObservableProperty] private MediaInfo? _mediaInfo;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string _errorMessage = "";

    public ObservableCollection<StreamInfo> VideoStreams { get; } = new();
    public ObservableCollection<StreamInfo> AudioStreams { get; } = new();
    public ObservableCollection<StreamInfo> SubtitleStreams { get; } = new();
    public ObservableCollection<KeyValuePair<string, string>> MetadataEntries { get; } = new();
    public ObservableCollection<KeyValuePair<string, string>> FormatEntries { get; } = new();

    public bool HasMediaInfo => MediaInfo != null;
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    partial void OnFilePathChanged(string value)
    {
        // Auto-analyze when file path changes
        if (!string.IsNullOrWhiteSpace(value) && File.Exists(value))
        {
            _ = Analyze();
        }
    }

    partial void OnMediaInfoChanged(MediaInfo? value)
    {
        OnPropertyChanged(nameof(HasMediaInfo));
        UpdateStreamLists();
        UpdateFormatInfo();
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    [RelayCommand]
    private async Task Analyze()
    {
        if (string.IsNullOrWhiteSpace(FilePath))
        {
            ErrorMessage = "请选择文件";
            return;
        }

        if (!File.Exists(FilePath))
        {
            ErrorMessage = "文件不存在";
            return;
        }

        IsLoading = true;
        ErrorMessage = "";
        MediaInfo = null;

        try
        {
            var info = await App.FFprobe.GetMediaInfoAsync(FilePath);
            if (info == null)
            {
                ErrorMessage = "无法解析文件信息，请检查 ffprobe 是否正确安装";
                return;
            }

            MediaInfo = info;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"解析失败: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void AnalyzeFile(string path)
    {
        // Setting FilePath will trigger OnFilePathChanged which calls Analyze()
        FilePath = path;
    }

    private void UpdateStreamLists()
    {
        VideoStreams.Clear();
        AudioStreams.Clear();
        SubtitleStreams.Clear();

        if (MediaInfo == null) return;

        foreach (var s in MediaInfo.Streams)
        {
            switch (s.CodecType)
            {
                case "video": VideoStreams.Add(s); break;
                case "audio": AudioStreams.Add(s); break;
                case "subtitle": SubtitleStreams.Add(s); break;
            }
        }
    }

    private void UpdateFormatInfo()
    {
        FormatEntries.Clear();
        MetadataEntries.Clear();

        if (MediaInfo == null) return;

        FormatEntries.Add(new("文件名", MediaInfo.FileName));
        FormatEntries.Add(new("文件大小", FormatUtils.FormatFileSize(MediaInfo.FileSize)));
        FormatEntries.Add(new("格式", $"{MediaInfo.Format.FormatLongName} ({MediaInfo.Format.FormatName})"));
        FormatEntries.Add(new("时长", FormatUtils.FormatDuration(MediaInfo.Format.Duration)));
        FormatEntries.Add(new("总码率", FormatUtils.FormatBitrate(MediaInfo.Format.Bitrate)));
        FormatEntries.Add(new("流数量", MediaInfo.Format.StreamCount.ToString()));

        foreach (var kv in MediaInfo.Metadata)
            MetadataEntries.Add(kv);
    }
}
