using System;

using CommunityToolkit.Mvvm.Input;

using StudentAccountTSTU.Services.Localization;
using StudentAccountTSTU.ViewModels.SettingsViewModels;

namespace StudentAccountTSTU.ViewModels;

internal partial class InfoViewModel : ViewModelBase {
    private readonly SettingsViewModel _parentViewModel;

    public string Description => LocalizationService.Current?["info.description"] ?? string.Empty;
    public string Author => LocalizationService.Current?.Format("info.author", GetVersion()) ?? string.Empty;

    internal InfoViewModel(SettingsViewModel parentViewModel) {
        _parentViewModel = parentViewModel;

        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, args) => {
                if (args.PropertyName != nameof(LocalizationService.Language)) return;
                OnPropertyChanged(nameof(Description));
                OnPropertyChanged(nameof(Author));
            };
    }

    private static string GetVersion() => typeof(App).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

    [RelayCommand]
    private void BackToSettings() {
        _parentViewModel.BackToAllSettings();
    }
}
