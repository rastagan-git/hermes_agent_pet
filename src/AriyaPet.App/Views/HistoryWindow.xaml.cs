using System.Diagnostics;
using System.Windows;
using AriyaPet.App.Services;

namespace AriyaPet.App.Views;

public partial class HistoryWindow : Window
{
    private readonly HistoryService _history;

    public HistoryWindow(HistoryService history)
    {
        InitializeComponent();
        _history = history;
        DataContext = _history.LoadRecent(500);
    }

    private void OnOpenFileClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(_history.HistoryPath) { UseShellExecute = true });
        }
        catch
        {
            // ignore shell errors
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
