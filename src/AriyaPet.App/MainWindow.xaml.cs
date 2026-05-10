using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AriyaPet.App.Rendering;
using AriyaPet.App.Services;
using AriyaPet.App.ViewModels;
using AriyaPet.App.Views;
using AriyaPet.Core.Avatar;
using Microsoft.Win32;

namespace AriyaPet.App;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly SecretStore _secretStore;
    private readonly AvatarStateMachine _stateMachine;
    private readonly HermesRunClient _runClient;
    private readonly HermesSseClient _sseClient;
    private readonly TtsService _ttsService;
    private readonly SttService _sttService;
    private readonly HistoryService _historyService;
    private readonly LogService _logService;
    private readonly IAvatarRenderer _renderer;
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _settingsService = new SettingsService();
        _secretStore = new SecretStore();
        _logService = new LogService(_settingsService);
        _historyService = new HistoryService(_settingsService);
        _stateMachine = new AvatarStateMachine();
        _runClient = new HermesRunClient(_settingsService, _secretStore);
        _sseClient = new HermesSseClient(_settingsService, _secretStore);
        _ttsService = new TtsService(_settingsService, _secretStore, _logService);
        _sttService = new SttService(_settingsService, _secretStore, _logService);
        _renderer = new PngAvatarRenderer(AvatarImage);

        _viewModel = new MainViewModel(
            _stateMachine,
            _runClient,
            _sseClient,
            _settingsService,
            _ttsService,
            _sttService,
            _historyService,
            _logService);

        DataContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Messages.CollectionChanged += OnMessagesChanged;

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

        ScrollMessagesToEnd();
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
            ScrollMessagesToEnd();
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (var item in e.NewItems)
            {
                if (item is System.ComponentModel.INotifyPropertyChanged npc)
                {
                    npc.PropertyChanged += (_, _) => ScrollMessagesToEnd();
                }
            }
        }
        ScrollMessagesToEnd();
    }

    private void ScrollMessagesToEnd()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_viewModel.Messages.Count > 0)
            {
                MessagesList.ScrollIntoView(_viewModel.Messages[_viewModel.Messages.Count - 1]);
            }
        });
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

    private void OnSettingsClick(object sender, RoutedEventArgs e) => OpenSettings();

    private void OnHistoryClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        new HistoryWindow(_historyService) { Owner = this }.Show();
    }

    private void OnLogClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        new LogWindow(_logService) { Owner = this }.Show();
    }

    private void OnAttachClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "Supported files|*.txt;*.md;*.cs;*.xaml;*.json;*.yaml;*.yml;*.xml;*.html;*.css;*.js;*.ts;*.py;*.log;*.csv;*.png;*.jpg;*.jpeg;*.webp;*.gif|All files|*.*",
        };
        if (dialog.ShowDialog(this) == true)
        {
            _viewModel.AddAttachments(dialog.FileNames);
        }
    }

    private async void OnVoiceClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        var dialog = new OpenFileDialog
        {
            Multiselect = false,
            Filter = "Audio files|*.wav;*.mp3;*.m4a;*.ogg;*.opus;*.webm|All files|*.*",
            Title = "Select an audio file to transcribe",
        };
        if (dialog.ShowDialog(this) == true)
        {
            await _viewModel.TranscribeFileAsync(dialog.FileName);
        }
    }

    private async void OnSpeakLastClick(object sender, RoutedEventArgs e)
    {
        _stateMachine.OnUserActivity();
        await _viewModel.SpeakLastAssistantAsync();
    }

    private async void OnAudioBubbleClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string audioPath })
        {
            await _viewModel.PlayAudioAsync(audioPath);
        }
    }

    private void OnClearAttachmentsClick(object sender, RoutedEventArgs e)
    {
        _viewModel.ClearAttachments();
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

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDropFiles(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            _viewModel.AddAttachments(files);
        }
    }
}
