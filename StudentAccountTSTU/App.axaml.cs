using System;
using System.Linq;
using System.Reflection;
using System.Net.Http;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Notes;
using StudentAccountTSTU.Services.Notifications;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Ratings;
using StudentAccountTSTU.Services.Storage;
using StudentAccountTSTU.Services.Localization;
using StudentAccountTSTU.Services.Updates;
using StudentAccountTSTU.Stores;
using StudentAccountTSTU.ViewModels;
using StudentAccountTSTU.Views.Desktop;
using StudentAccountTSTU.Views.Mobile;

namespace StudentAccountTSTU {
    public partial class App : Application {
        public static IServiceProvider Services { get; private set; } = null!;
        public static Avalonia.Controls.TopLevel? TopLevel { get; set; }

        public override void Initialize() {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted() {
            var services = new ServiceCollection();

            services.AddSingleton<WebAccount.Interfaces.IHttpService, HttpService>();
            services.AddSingleton<Settings>(provider => Settings.Load());
            services.AddSingleton<LocalizationService>(
                provider => new LocalizationService(provider.GetRequiredService<Settings>()));
            services.AddSingleton<ThemeService>();
            services.AddSingleton<IKeyValueStorage>(
                _ => OperatingSystem.IsBrowser()
                    ? new BrowserKeyValueStorage()
                    : new FileKeyValueStorage()
            );
            services.AddSingleton<IOfflineCache, KeyValueOfflineCache>();
            services.AddSingleton<AppModeService>();
            services.AddSingleton<OfflinePortalClient>();
            services.AddSingleton<IRatingHistoryStore, KeyValueRatingHistoryStore>();
            services.AddSingleton<INotesStore, KeyValueNotesStore>();
            services.AddSingleton<ISnapshotStore, KeyValueSnapshotStore>();
            services.AddSingleton<IReleaseClient>(_ => new GitHubReleaseClient(new HttpClient { Timeout = TimeSpan.FromSeconds(15) }));
            services.AddSingleton<UpdateChecker>(
                provider => new UpdateChecker(provider.GetRequiredService<IReleaseClient>()));
            services.AddSingleton<UpdateStateStore>(
                provider => new UpdateStateStore(provider.GetRequiredService<IKeyValueStorage>()));
            services.AddSingleton<UpdateViewModel>(
                provider => new UpdateViewModel(
                    provider.GetRequiredService<UpdateChecker>(),
                    provider.GetRequiredService<UpdateStateStore>()));
            services.AddSingleton<MarksDiffService>();
            services.AddSingleton<MarksChangeTracker>();
            services.AddSingleton<INotificationService>(
                _ => OperatingSystem.IsBrowser()
                    ? new NoOpNotificationService()
                    : PlatformHooks.NotificationServiceFactory?.Invoke() ?? new NoOpNotificationService()
            );
            services.AddSingleton<MarksRefreshService>(
                provider => new MarksRefreshService(
                    provider.GetRequiredService<WebAccount.WebAccount>(),
                    provider.GetRequiredService<Settings>(),
                    provider.GetRequiredService<MarksChangeTracker>(),
                    provider.GetRequiredService<INotificationService>(),
                    provider.GetRequiredService<AppModeService>()
                )
            );

            services.AddSingleton<WebAccount.WebAccount>(
                provider => {
                    var httpService = provider.GetRequiredService<WebAccount.Interfaces.IHttpService>();
                    var settings = provider.GetRequiredService<Settings>();
                    return new WebAccount.WebAccount(httpService, settings.BaseURL);
                }
            );

            services.AddSingleton<StudentProfileStore>(
                provider => {
                    var webAccount = provider.GetRequiredService<WebAccount.WebAccount>();
                    return new StudentProfileStore(webAccount);
                }
            );

            Services = services.BuildServiceProvider();

            var settings = Services.GetRequiredService<Settings>();
            Services.GetRequiredService<LocalizationService>().Initialize();
            var themeService = Services.GetRequiredService<ThemeService>();
            themeService.Initialize(settings);

            var mainViewModel = new MainViewModel();
            DataContext = mainViewModel;

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
                desktop.MainWindow = new MainWindow {
                    DataContext = mainViewModel
                };
            }
            else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime) {
                singleViewFactoryApplicationLifetime.MainViewFactory = () => new MainViewMobile { DataContext = mainViewModel };
            }
            else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform) {
                singleViewPlatform.MainView = new MainViewMobile { DataContext = mainViewModel };
            }

            base.OnFrameworkInitializationCompleted();
        }
    }

    public static class PlatformHooks {
        public static System.Func<System.Threading.Tasks.Task<string?>>? NativeGaleryAction;
        public static System.Func<Services.Notifications.INotificationService>? NotificationServiceFactory;
    }
}
