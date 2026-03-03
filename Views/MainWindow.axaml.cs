using Avalonia.Controls;
using FluentAvalonia.UI.Controls;
using FFmpegTools.Views;
using FFmpegTools.ViewModels;

namespace FFmpegTools.Views;

public partial class MainWindow : Window
{
    private SettingsViewModel? _settingsViewModel = null;

    public MainWindow()
    {
        InitializeComponent();

        // Apply saved theme
        if (Avalonia.Application.Current != null)
        {
            Avalonia.Application.Current.RequestedThemeVariant = App.Settings.Theme switch
            {
                "Light" => Avalonia.Styling.ThemeVariant.Light,
                "Dark" => Avalonia.Styling.ThemeVariant.Dark,
                _ => Avalonia.Styling.ThemeVariant.Default
            };
        }

        // Set NavigationView pane width
        NavView.OpenPaneLength = 280;
        NavView.CompactPaneLength = 60;

        NavView.SelectedItem = NavView.MenuItems.OfType<NavigationViewItem>().FirstOrDefault();
    }

    /// <summary>
    /// Force navigate to settings page and show required configuration dialog.
    /// </summary>
    public async void ForceNavigateToSettings()
    {
        // Navigate to settings - get ViewModel from the actual navigated page
        ContentFrame.Navigate(typeof(SettingsPage));
        NavView.SelectedItem = NavView.SettingsItem;
        
        if (ContentFrame.Content is SettingsPage realPage)
        {
            _settingsViewModel = (SettingsViewModel)realPage.DataContext!;
            _settingsViewModel.IsForceConfigMode = true;
        }
        
        // Show the required configuration dialog
        await Task.Delay(200);
        var dialog = new ContentDialog
        {
            Title = "需要配置 FFmpeg 和 FFprobe",
            Content = "应用程序需要 FFmpeg 和 FFprobe 才能正常工作。请在设置中配置它们的路径。",
            CloseButtonText = "确定"
        };
        
        await dialog.ShowAsync();
    }

    public Task NavigateToTaskListAsync()
    {
        // Find the task list menu item and select it
        var taskListItem = NavView.MenuItems.OfType<NavigationViewItem>()
            .FirstOrDefault(item => item.Tag?.ToString() == "tasks");
        
        if (taskListItem != null)
        {
            NavView.SelectedItem = taskListItem;
        }
        
        ContentFrame.Navigate(typeof(TaskListPage));
        return Task.CompletedTask;
    }

    private async void NavView_SelectionChanged(object? sender, NavigationViewSelectionChangedEventArgs e)
    {
        // In force config mode, prevent navigation away from settings
        if (App.ForceSettingsMode && !e.IsSettingsSelected)
        {
            var dialog = new ContentDialog
            {
                Title = "配置未完成",
                Content = "FFmpeg 和 FFprobe 必须正确配置才能使用该应用程序。请先在设置中配置它们。",
                CloseButtonText = "返回设置"
            };
            
            await dialog.ShowAsync();
            NavView.SelectedItem = NavView.SettingsItem;
            return;
        }
        
        // Check if we're leaving the Settings page without valid config (non-force mode)
        if (!e.IsSettingsSelected && ContentFrame.Content is SettingsPage currentSettingsPage)
        {
            // Get ViewModel from the ACTUAL displayed page, not a stale reference
            var currentVm = (SettingsViewModel)currentSettingsPage.DataContext!;
            if (!currentVm.CanNavigateAway)
            {
                var dialog = new ContentDialog
                {
                    Title = "配置未完成",
                    Content = "FFmpeg 或 FFprobe 未配置或不可用。请先修正配置后才能离开设置页面。",
                    CloseButtonText = "留在设置"
                };
                
                await dialog.ShowAsync();
                
                // Revert to settings item
                NavView.SelectedItem = NavView.SettingsItem;
                return;
            }
        }

        if (e.IsSettingsSelected)
        {
            ContentFrame.Navigate(typeof(SettingsPage));
            // Get ViewModel from the actual navigated page
            if (ContentFrame.Content is SettingsPage navSettingsPage)
            {
                _settingsViewModel = (SettingsViewModel)navSettingsPage.DataContext!;
                _settingsViewModel.IsForceConfigMode = App.ForceSettingsMode;
            }
            return;
        }

        if (e.SelectedItem is NavigationViewItem item)
        {
            var tag = item.Tag?.ToString();
            var pageType = tag switch
            {
                "convert" => typeof(ConvertPage),
                "convertAudio" => typeof(ConvertAudioPage),
                "merge" => typeof(MergePage),
                "frameExtract" => typeof(FrameExtractPage),
                "info" => typeof(MediaInfoPage),
                "tasks" => typeof(TaskListPage),
                "about" => typeof(AboutPage),
                _ => null
            };

            if (pageType != null)
                ContentFrame.Navigate(pageType);
        }
    }
}
