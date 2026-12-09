using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Notes;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Ratings;
using StudentAccountTSTU.Services.Storage;
using StudentAccountTSTU.Services.Localization;
using StudentAccountTSTU.ViewModels;


namespace StudentAccountTSTU.ViewModels.SettingsViewModels;

internal partial class SettingsViewModel : ViewModelBase {
    private readonly HomeViewModel _parentViewModel;
    private readonly WebAccount.WebAccount _webAccount;
    private readonly UpdateViewModel _updateViewModel;

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    [ObservableProperty]
    private Settings _settings;

    [ObservableProperty]
    private bool _removeDataButtonVisible = false;

    [ObservableProperty]
    private bool _clearRatingHistoryVisible = false;

    [ObservableProperty]
    private bool _clearNotesVisible = false;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LogoutCommand))]
    private bool _isLoading;

    internal SettingsViewModel(Settings settings, WebAccount.WebAccount webAccount, HomeViewModel parentViewModel) {
        _parentViewModel = parentViewModel;
        _webAccount = webAccount;
        _updateViewModel = App.Services.GetRequiredService<UpdateViewModel>();

        Settings = settings;
        Settings.PropertyChanged += (_, e) => {
            if (e.PropertyName == nameof(Settings.Theme)) {
                OnPropertyChanged(nameof(IsSystemTheme));
                OnPropertyChanged(nameof(IsLightTheme));
                OnPropertyChanged(nameof(IsDarkTheme));
            }
            if (e.PropertyName == nameof(Settings.Language)) {
                OnPropertyChanged(nameof(IsRussianLanguage));
                OnPropertyChanged(nameof(IsEnglishLanguage));
            }
        };
    }

    public bool IsSystemTheme => Settings.Theme == ThemeMode.System;
    public bool IsLightTheme  => Settings.Theme == ThemeMode.Light;
    public bool IsDarkTheme   => Settings.Theme == ThemeMode.Dark;
    public bool IsRussianLanguage => (Settings.Language ?? AppLanguage.Russian) == AppLanguage.Russian;
    public bool IsEnglishLanguage => Settings.Language == AppLanguage.English;

    public UpdateViewModel Update => _updateViewModel;

    [RelayCommand]
    private void SetTheme(ThemeMode mode) => Settings.Theme = mode;

    [RelayCommand]
    private void SetLanguage(AppLanguage language) => Settings.Language = language;

    [RelayCommand]
    private void SelectSettings(string settingsPage) {
        CurrentPage = settingsPage switch {
            SettingsPages.CustomSchedule   => new CustomScheduleViewModel(this, Settings),
            SettingsPages.LoginAndPassword => new LoginAndPasswordViewModel(this, Settings),
            SettingsPages.AccentColor      => new AccentColorViewModel(this, Settings),
            SettingsPages.CustomAvatar     => new CustomAvatarViewModel(this, Settings),
            SettingsPages.Info             => new InfoViewModel(this),
            _ => CurrentPage
        };
    }

    public bool ShowNotificationsSetting => !System.OperatingSystem.IsBrowser();

    [RelayCommand]
    private void ToggleSaveData() => Settings.SaveData = !Settings.SaveData;

    [RelayCommand]
    private void ToggleNotifications() => Settings.NotificationsEnabled = !Settings.NotificationsEnabled;

    [RelayCommand]
    private void ToggleUseBlur() => Settings.UseBlur = !Settings.UseBlur;

    internal void BackToAllSettings() => CurrentPage = null;

    [RelayCommand]
    private void ShowRemoveSavedDataButton() {
        RemoveDataButtonVisible = !RemoveDataButtonVisible;
    }

    public bool DataRemoved { get; private set; } = false;

    [RelayCommand]
    private async Task RemoveSavedData() {
        await FileStorage.RemoveDirectoryAsync("Data");
        var offlineCache = App.Services?.GetService<IOfflineCache>();
        if (offlineCache is not null)
            await offlineCache.ClearAllAsync();
        RemoveDataButtonVisible = false;
        DataRemoved = true;
    }

    [RelayCommand]
    private void ShowClearRatingHistoryButton() {
        ClearRatingHistoryVisible = !ClearRatingHistoryVisible;
    }

    [RelayCommand]
    private async Task ClearRatingHistory() {
        var historyStore = App.Services?.GetService<IRatingHistoryStore>();
        if (historyStore is not null)
            await historyStore.ClearAsync();
        ClearRatingHistoryVisible = false;
    }

    [RelayCommand]
    private void ShowClearNotesButton() {
        ClearNotesVisible = !ClearNotesVisible;
    }

    [RelayCommand]
    private async Task ClearNotes() {
        var notesStore = App.Services?.GetService<INotesStore>();
        if (notesStore is not null)
            await notesStore.ClearAllAsync();
        ClearNotesVisible = false;
    }

    [RelayCommand]
    private async Task Logout() {
        var mainViewModel = Avalonia.Application.Current?.DataContext as MainViewModel;
        
        if (mainViewModel is not null) {
            IsLoading = true;
            mainViewModel.IsAuthenticated = false;
        
            if (await _webAccount.LogoutAsync()) {
                Settings.DeviceId     = null;
                Settings.UserLogin    = null;
                Settings.UserPassword = null;
                await mainViewModel.Logout();
            }

            IsLoading = false;
        }
        
    }

    [RelayCommand]
    private void OpenInfo() {
        CurrentPage = new InfoViewModel(this);
    }

    [RelayCommand]
    private async Task BackToHome() {
        await _parentViewModel.BackToHome(DataRemoved);
    }
}
