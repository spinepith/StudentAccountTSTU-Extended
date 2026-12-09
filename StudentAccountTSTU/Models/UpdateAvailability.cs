namespace StudentAccountTSTU.Models;

internal sealed record UpdateAvailability(AppVersion CurrentVersion, AppVersion AvailableVersion, GitHubRelease Release);
