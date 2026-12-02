using System;
using System.Threading.Tasks;

using Android.App;
using Android.App.Job;
using Android.Content;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Services.Notifications;

namespace StudentAccountTSTU.Android;

[Service(Name = "com.CompanyName.StudentAccountTSTU.AndroidMarksRefreshJobService", Permission = "android.permission.BIND_JOB_SERVICE")]
public sealed class AndroidMarksRefreshJobService : JobService {
    private const int JobId = 2026;
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    public static void Schedule(Context context) {
        if (!OperatingSystem.IsAndroidVersionAtLeast(21))
            return;

        if (context.GetSystemService(Context.JobSchedulerService) is not JobScheduler scheduler)
            return;

        var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(AndroidMarksRefreshJobService)));
        var jobInfo = new JobInfo.Builder(JobId, component)
            .SetRequiredNetworkType(NetworkType.Any)
            ?.SetPeriodic((long)RefreshInterval.TotalMilliseconds)
            ?.SetPersisted(false)
            ?.Build();

        if (jobInfo is not null)
            scheduler.Schedule(jobInfo);
    }

    public override bool OnStartJob(JobParameters? @params) {
        _ = Task.Run(async () => {
            try {
                var refreshService = App.Services?.GetService<MarksRefreshService>();
                if (refreshService is not null)
                    await refreshService.CheckForUpdatesAsync();
                else
                    await MarksRefreshService.RunBackgroundCheckAsync(new AndroidNotificationService(this));
            }
            catch {
                // Ignore background job failures.
            }
            finally {
                JobFinished(@params, false);
            }
        });

        return true;
    }

    public override bool OnStopJob(JobParameters? @params) => true;
}
