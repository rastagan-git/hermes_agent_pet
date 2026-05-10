using System;
using System.Windows;
using System.Windows.Threading;
using AriyaPet.App.Services;
using Microsoft.Win32;

namespace AriyaPet.App.Views;

public partial class LogWindow : Window
{
    private readonly LogService _log;
    private readonly DispatcherTimer _timer;

    public LogWindow(LogService log)
    {
        InitializeComponent();
        _log = log;
        PathText.Text = _log.LogPath;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => RefreshLog(scrollToEnd: true);
        Loaded += (_, _) =>
        {
            RefreshLog(scrollToEnd: true);
            _timer.Start();
        };
        Closed += (_, _) => _timer.Stop();
    }

    private void RefreshLog(bool scrollToEnd)
    {
        LogTextBox.Text = _log.ReadTail(800);
        if (scrollToEnd)
        {
            LogTextBox.ScrollToEnd();
        }
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e) => RefreshLog(scrollToEnd: true);

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = $"ariya-pet-log-{DateTime.Now:yyyyMMdd-HHmmss}.log",
            Filter = "Log files (*.log)|*.log|Text files (*.txt)|*.txt|All files (*.*)|*.*",
        };
        if (dialog.ShowDialog(this) == true)
        {
            _log.ExportTo(dialog.FileName);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
