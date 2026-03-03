using Avalonia.Controls;
using FFmpegTools.ViewModels;

namespace FFmpegTools.Views;

public partial class TaskListPage : UserControl
{
    public TaskListPage()
    {
        InitializeComponent();
        DataContext = new TaskListViewModel();
    }
}
