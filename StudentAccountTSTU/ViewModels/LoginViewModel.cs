using System;
using System.Runtime;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Crypto;
using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Offline;


namespace StudentAccountTSTU.ViewModels;

internal partial class LoginViewModel : ViewModelBase {
    private readonly MainViewModel _mainViewModel;
    private readonly Settings _settings;
    private readonly WebAccount.WebAccount _webAccount;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _authMessage = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    [NotifyCanExecuteChangedFor(nameof(EnterOfflineCommand))]
    private bool _isLoading = false;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnterOfflineCommand))]
    private bool _hasOfflineCache = false;

    internal LoginViewModel(MainViewModel mainViewModel, Settings settings, WebAccount.WebAccount webAccount) {
        _mainViewModel = mainViewModel;
        _settings = settings;
        _webAccount = webAccount;

        if (_settings.DeviceId is not null && _settings.UserLogin is not null && _settings.UserPassword is not null) {
            try {
                Username = CryptoService.Decrypt(_settings.UserLogin, _settings.DeviceId);
                Password = CryptoService.Decrypt(_settings.UserPassword, _settings.DeviceId);
            }
            catch {
                Username = string.Empty;
                Password = string.Empty;
            }
            Avalonia.Threading.Dispatcher.UIThread.Post(() => _ = Login());
        }
        else {
            _settings.DeviceId     = null;
            _settings.UserLogin    = null;
            _settings.UserPassword = null;
        }

        _ = CheckOfflineCacheAsync();
    }

    private async Task CheckOfflineCacheAsync() {
        var cache = App.Services?.GetService<IOfflineCache>();
        HasOfflineCache = cache is not null && await cache.HasAnyAsync();
    }

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task Login() {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            return;

        IsLoading = true;

        var result = await _webAccount.LoginAsync(Username, Password);
        if (result.succes is true) {
            AuthMessage = "УСПЕШНО";

            if (_settings.DeviceId is null)
                _settings.DeviceId = Guid.NewGuid().ToString();

            _settings.BaseURL      = result.message;
            _settings.UserLogin    = CryptoService.Encrypt(Username, _settings.DeviceId);
            _settings.UserPassword = CryptoService.Encrypt(Password, _settings.DeviceId);

            _mainViewModel.Login();
        }
        else {
            AuthMessage = result.message;
            Password = string.Empty;
            IsLoading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanEnterOffline))]
    private Task EnterOffline() {
        return _mainViewModel.EnterOfflineModeAsync();
    }

    private bool CanEnterOffline() => !IsLoading && HasOfflineCache;

    private bool CanLogin() => !IsLoading;
}
