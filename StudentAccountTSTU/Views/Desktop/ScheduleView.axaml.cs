using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Input;

namespace StudentAccountTSTU.Views.Desktop;

public partial class ScheduleView : UserControl
{
    public ScheduleView()
    {
        InitializeComponent();
    }

    private void SearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DataContext is ViewModels.ScheduleViewModel viewModel)
        {
            viewModel.Search.ClearCommand.Execute(null);
            e.Handled = true;
        }
    }
}
