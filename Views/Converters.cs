using Avalonia.Data.Converters;
using Avalonia.Media;
using FFmpegTools.Models;
using FFmpegTools.Utils;
using System.Globalization;

namespace FFmpegTools.Views;

public static class Converters
{
    public static FuncValueConverter<ConversionTaskStatus, bool> IsRunningOrPending { get; } =
        new(s => s is ConversionTaskStatus.Running or ConversionTaskStatus.Pending);

    public static FuncValueConverter<ConversionTaskStatus, bool> IsFailedOrCancelled { get; } =
        new(s => s is ConversionTaskStatus.Failed or ConversionTaskStatus.Cancelled);

    public static FuncValueConverter<ConversionTaskStatus, bool> IsCompletedOrFailed { get; } =
        new(s => s is ConversionTaskStatus.Completed or ConversionTaskStatus.Failed);

    public static FuncValueConverter<ConversionTaskStatus, bool> IsRunning { get; } =
        new(s => s is ConversionTaskStatus.Running);

    public static FuncValueConverter<ConversionTaskStatus, IBrush> StatusToBrush { get; } =
        new(s => s switch
        {
            ConversionTaskStatus.Running => new SolidColorBrush(Color.Parse("#0078D4")),
            ConversionTaskStatus.Completed => new SolidColorBrush(Color.Parse("#107C10")),
            ConversionTaskStatus.Failed => new SolidColorBrush(Color.Parse("#D13438")),
            ConversionTaskStatus.Cancelled => new SolidColorBrush(Color.Parse("#797979")),
            _ => new SolidColorBrush(Color.Parse("#5B5FC7")),
        });

    public static FuncValueConverter<TimeSpan?, string> EtaConverter { get; } =
        new(eta => $"ETA: {FormatUtils.FormatEta(eta)}");

    public static FuncValueConverter<string?, string> FileNameConverter { get; } =
        new(path => string.IsNullOrEmpty(path) ? "" : Path.GetFileName(path));

    public static IValueConverter BitrateModeConverter { get; } =
        new BitrateModeValueConverter();

    public static IValueConverter IntToBoolConverter { get; } =
        new IntToBoolValueConverter();

    private class BitrateModeValueConverter : IValueConverter
    {
        private readonly string[] Modes = ["CRF", "CBR", "VBR"];

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
        {
            if (value is string mode)
            {
                for (int i = 0; i < Modes.Length; i++)
                {
                    if (Modes[i] == mode)
                        return i;
                }
            }
            return 0;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
        {
            if (value is int index && index >= 0 && index < Modes.Length)
                return Modes[index];
            return "CRF";
        }
    }

    private class IntToBoolValueConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
        {
            if (value is int intValue && parameter is string paramStr && int.TryParse(paramStr, out var paramInt))
            {
                return intValue == paramInt;
            }
            return false;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
        {
            if (value is true && parameter is string paramStr && int.TryParse(paramStr, out var paramInt))
            {
                return paramInt;
            }
            return 0;
        }
    }}