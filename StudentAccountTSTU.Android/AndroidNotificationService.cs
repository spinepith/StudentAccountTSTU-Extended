using System;
using System.Threading.Tasks;

using Android.App;
using Android.Content;
using Android.OS;

using StudentAccountTSTU.Services.Notifications;

namespace StudentAccountTSTU.Android;

internal sealed class AndroidNotificationService : INotificationService {
    private const string ChannelId = "marks_changes";
    private const string ChannelName = "Изменение баллов";
    private static int _nextNotificationId = 1000;

    private readonly Context _context;

    public AndroidNotificationService(Context context) {
        _context = context.ApplicationContext ?? context;
    }

    public Task ShowNotificationAsync(string title, string message) {
        var manager = _context.GetSystemService(Context.NotificationService) as NotificationManager;
        if (manager is null)
            return Task.CompletedTask;

        EnsureChannel(manager);

#pragma warning disable CA1416
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(_context, ChannelId)
            : new Notification.Builder(_context);

        builder.SetSmallIcon(Resource.Drawable.icon)
               .SetContentTitle(title)
               .SetContentText(message)
               .SetStyle(new Notification.BigTextStyle().BigText(message))
               .SetAutoCancel(true);

        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            builder.SetPriority((int)NotificationPriority.Default);

        var intent = _context.PackageManager?.GetLaunchIntentForPackage(_context.PackageName ?? string.Empty);
        if (intent is not null) {
            intent.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
            var flags = OperatingSystem.IsAndroidVersionAtLeast(23)
                ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
                : PendingIntentFlags.UpdateCurrent;
            var pendingIntent = PendingIntent.GetActivity(_context, 0, intent, flags);
            builder.SetContentIntent(pendingIntent);
        }

        manager.Notify(_nextNotificationId++, builder.Build());
#pragma warning restore CA1416

        return Task.CompletedTask;
    }

    private static void EnsureChannel(NotificationManager manager) {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        if (manager.GetNotificationChannel(ChannelId) is not null)
            return;

        var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default) {
            Description = "Уведомления о новых и изменённых баллах"
        };
        manager.CreateNotificationChannel(channel);
    }
}
