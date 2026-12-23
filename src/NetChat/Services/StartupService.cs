using Microsoft.Win32;
using NetChat.Core;

namespace NetChat.Services;

/// <summary>Windows oturumu açıldığında uygulamayı arka planda başlatma (HKCU\...\Run).</summary>
public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private static string ValueName => AppPaths.Profile == "default" ? AppPaths.AppId : $"{AppPaths.AppId}-{AppPaths.Profile}";

    /// <summary>Kaldırma: bu exe'yi başlatan tüm kayıtları siler (başka bir kopyanınkine dokunmaz).</summary>
    public static void RemoveAll()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key == null) return;
            foreach (var name in key.GetValueNames())
                if (name.StartsWith(AppPaths.AppId, StringComparison.Ordinal) && key.GetValue(name) is string command
                    && command.StartsWith($"\"{Environment.ProcessPath}\"", StringComparison.OrdinalIgnoreCase))
                    key.DeleteValue(name, false);
        }
        catch (Exception ex)
        {
            Log.Error("Başlangıç kaydı kaldırılamadı", ex);
        }
    }

    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true) ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
            {
                var exe = Environment.ProcessPath ?? "";
                var args = "--minimized" + (AppPaths.Profile == "default" ? "" : $" --profile {AppPaths.Profile}");
                key.SetValue(ValueName, $"\"{exe}\" {args}");
            }
            else if (key.GetValue(ValueName) != null)
            {
                key.DeleteValue(ValueName, false);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Başlangıç ayarı uygulanamadı", ex);
        }
    }
}
