using System;
using System.Windows;
using System.Windows.Input;
using AriyaPet.App.Rendering;
using AriyaPet.App.Services;
using AriyaPet.App.ViewModels;
using AriyaPet.App.Views;
using AriyaPet.Core.Avatar;

namespace AriyaPet.App;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly SecretStore _secretStore;
    private readonly AvatarStateMachine _stateMachine;
    private readonly HermesRunClient _runClient;
    private readonly HermesSseClient _sseClient;
    private readonly IAvatarRenderer _renderer;
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _settingsService = new SettingsService();
        _secretStore = new SecretStore();
        _stateMachine = new AvatarStateMachine();
        _runClient = new HermesRunClient(_settingsService, _secretStore);
        _sseClient = new HermesSseClient(_settingsService, _secretStore);
        _renderer = new PngAvatarRenderer(AvatarImage);

        _viewModel = new MainViewModel(
            _stateMachine,
            _runClient,
            _sseClient,
            _settingsService);

        DataContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        _stateMachine.StateChanged += OnAvatarStateChanged;
        _renderer.Render(AvatarState.Idle);

        Loaded += OnLoaded;
        Closed += OnClosed;
        MouseMove += OnAnyActivity;
        KeyDown += OnAnyActivity;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var s = _settingsService.Current;
        if (s.WindowLeft is double left && s.WindowTop is double top)
        {
            Left = left;
            Top = top;
        }
        else
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - Width - 24;
            Top = area.Bottom - Height - 24;
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _settingsService.UpdateWindowPosition(Left, Top);
        _viewModel.Dispose();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.BubbleText))
        {
            BubbleBorder.Visibility = string.IsNullOrEmpty(_viewModel.BubbleText)
                ? Visibility.Collapsed
                : Visibility.Visible;
        }
    }

    private void OnAvatarStateChanged(object? sender, AvatarState state)
    {
        Dispatcher.Invoke(() => _renderer.Render(state));
    }

    private void OnAvatarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _stateMachine.OnUserActivity();
        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch { /* ignore double-click DragMove exceptions */ }
        }
    }

    private void OnAvatarRightClick(object sender, MouseButtonEventArgs e)
    {
        OpenSettings();
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        _stateMachine.OnUserActivity();
        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            e.Handled = true;
            _ = _viewModel.SendAsync();
        }
    }

    private void OnSendClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        _ = _viewModel.SendAsync();
    }

    private void OnStopClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        _ = _viewModel.StopAsync();
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        OpenSettings();
    }

    private void OpenSettings()
    {
        _stateMachine.OnUserActivity();
        var vm = new SettingsViewModel(_settingsService, _secretStore);
        var window = new SettingsWindow(vm) { Owner = this };
        window.ShowDialog();
    }

    private void OnAnyActivity(object sender, EventArgs e)
    {
        _stateMachine.OnUserActivity();
    }
}
