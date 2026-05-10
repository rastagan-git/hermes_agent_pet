using System.Windows;
using System.Windows.Controls;
using AriyaPet.App.ViewModels;

namespace AriyaPet.App.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        Loaded += (_, _) =>
        {
            ApiKeyBox.Password = _viewModel.ApiKey;
            SttApiKeyBox.Password = _viewModel.SttApiKey;
        };
    }

    private void OnApiKeyChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox pb)
        {
            _viewModel.ApiKey = pb.Password;
        }
    }

    private void OnSttApiKeyChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox pb)
        {
            _viewModel.SttApiKey = pb.Password;
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        _viewModel.Save();
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
