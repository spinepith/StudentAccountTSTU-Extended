using System;
using System.Diagnostics;
using System.Threading.Tasks;

using StudentAccountTSTU.Services.Notifications;

namespace StudentAccountTSTU.Desktop;

internal sealed class DesktopNotificationService : INotificationService {
    public async Task ShowNotificationAsync(string title, string message) {
        try {
            if (OperatingSystem.IsWindows())
                await ShowWindowsToastAsync(title, message);
            else if (OperatingSystem.IsMacOS())
                await ShowMacOsNotificationAsync(title, message);
            else if (OperatingSystem.IsLinux())
                await ShowLinuxNotificationAsync(title, message);
        }
        catch {
            // Best-effort notification delivery.
        }
    }

    private static async Task ShowWindowsToastAsync(string title, string message) {
        const string script =
            "$regPath = 'HKCU:\\Software\\Classes\\AppUserModelId\\StudentAccountTSTU';" +
            "if (-not (Test-Path $regPath)) { New-Item -Path $regPath -Force | Out-Null };" +
            "Set-ItemProperty -Path $regPath -Name 'DisplayName' -Value 'ЛКС ТГТУ';" +
            "[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null;" +
            "[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] | Out-Null;" +
            "$title = [Security.SecurityElement]::Escape($env:TSTU_NOTIFY_TITLE);" +
            "$body = [Security.SecurityElement]::Escape($env:TSTU_NOTIFY_MSG);" +
            "$xml = New-Object Windows.Data.Xml.Dom.XmlDocument;" +
            "$xml.LoadXml(\"<toast><visual><binding template='ToastText02'><text id='1'>$title</text><text id='2'>$body</text></binding></visual></toast>\");" +
            "$toast = [Windows.UI.Notifications.ToastNotification]::new($xml);" +
            "[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('StudentAccountTSTU').Show($toast);";

        var psi = new ProcessStartInfo("powershell.exe") {
            CreateNoWindow = true,
            UseShellExecute = false
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-NonInteractive");
        psi.ArgumentList.Add("-WindowStyle");
        psi.ArgumentList.Add("Hidden");
        psi.ArgumentList.Add("-Command");
        psi.ArgumentList.Add(script);
        psi.Environment["TSTU_NOTIFY_TITLE"] = title;
        psi.Environment["TSTU_NOTIFY_MSG"] = message;

        using var process = Process.Start(psi);
        if (process is not null)
            await process.WaitForExitAsync();
    }

    private static async Task ShowMacOsNotificationAsync(string title, string message) {
        var escapedTitle = EscapeAppleScript(title);
        var escapedMessage = EscapeAppleScript(message);

        var psi = new ProcessStartInfo("osascript") {
            CreateNoWindow = true,
            UseShellExecute = false
        };
        psi.ArgumentList.Add("-e");
        psi.ArgumentList.Add($"display notification \"{escapedMessage}\" with title \"{escapedTitle}\"");

        using var process = Process.Start(psi);
        if (process is not null)
            await process.WaitForExitAsync();
    }

    private static async Task ShowLinuxNotificationAsync(string title, string message) {
        var psi = new ProcessStartInfo("notify-send") {
            CreateNoWindow = true,
            UseShellExecute = false
        };
        psi.ArgumentList.Add(title);
        psi.ArgumentList.Add(message);

        using var process = Process.Start(psi);
        if (process is not null)
            await process.WaitForExitAsync();
    }

    private static string EscapeAppleScript(string value) {
        return value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", " ")
            .Replace("\n", " ");
    }
}
