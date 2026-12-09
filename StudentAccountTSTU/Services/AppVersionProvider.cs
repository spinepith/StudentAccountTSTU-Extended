using System.Reflection;
using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services;

internal static class AppVersionProvider {
    internal static AppVersion ReadCurrent(Assembly? assembly = null) {
        assembly ??= Assembly.GetEntryAssembly() ?? typeof(AppVersionProvider).Assembly;
        var informationalVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (AppVersion.TryParse(informationalVersion, out var version)) return version!;

        var assemblyVersion = assembly.GetName().Version;
        return new AppVersion(assemblyVersion?.Major ?? 0, assemblyVersion?.Minor ?? 0, assemblyVersion?.Build is >= 0 ? assemblyVersion.Build : 0);
    }
}
