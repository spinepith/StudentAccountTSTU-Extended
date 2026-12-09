using System.Runtime.InteropServices.JavaScript;

namespace StudentAccountTSTU.Services.Updates;

internal static partial class BrowserUpdateInterop {
    [JSImport("reloadPage", "app_storage.js")]
    internal static partial void ReloadPage();
}
