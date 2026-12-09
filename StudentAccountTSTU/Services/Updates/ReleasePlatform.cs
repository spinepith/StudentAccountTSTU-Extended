using System;

namespace StudentAccountTSTU.Services.Updates;

internal enum ReleasePlatform {
    Windows,
    MacOS,
    Linux,
    Android,
    Browser,
    Unknown
}

internal static class ReleasePlatformDetector {
    internal static ReleasePlatform Current =>
        OperatingSystem.IsAndroid() ? ReleasePlatform.Android :
        OperatingSystem.IsBrowser() ? ReleasePlatform.Browser :
        OperatingSystem.IsWindows() ? ReleasePlatform.Windows :
        OperatingSystem.IsMacOS() ? ReleasePlatform.MacOS :
        OperatingSystem.IsLinux() ? ReleasePlatform.Linux : ReleasePlatform.Unknown;
}
