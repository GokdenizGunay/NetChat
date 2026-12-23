using System.IO;
using Microsoft.Toolkit.Uwp.Notifications;
using Microsoft.Win32;
using NetChat.Core;

namespace NetChat.Services;

/// <summary>Uygulamanın kurulum programıyla kurulmuş kopya olup olmadığı ve kaldırma sırasındaki temizlik.</summary>
public static class InstallService
{
    // NetChat.Setup/InstallInfo.cs ile aynı olmalı.
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\NetChat26";

    /// <summary>
    /// Çalışan exe, kurulu olan kopya mı? Aynı bilgisayardaki taşınabilir bir kopyada false döner. Kurulu kopya
    /// Program Files'a yazamadığı için kurulum programıyla güncellenir.
    /// </summary>
    public static bool IsInstalled { get; } = Detect();

    private static bool Detect()
    {
        try
        {
            using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = root.OpenSubKey(UninstallKey);
            return key?.GetValue("InstallLocation") is string dir && Environment.ProcessPath is { } exe
                && string.Equals(Path.GetFullPath(exe), Path.GetFullPath(Path.Combine(dir, "NetChat.exe")), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
        {
            Log.Error("Kurulum kaydı okunamadı", ex);
            return false;
        }
    }

    /// <summary>
    /// Kaldırma programı "--uninstall-cleanup" ile çağırır: bu exe'ye ait başlangıç kaydı, dosya türü ve bildirim
    /// kayıtları silinir. Profillere dokunulmaz.
    /// </summary>
    public static void CleanUserSettings()
    {
        StartupService.RemoveAll();
        FileAssociation.Unregister();
        try
        {
            ToastNotificationManagerCompat.Uninstall();
        }
        catch (Exception ex)
        {
            Log.Error("Bildirim kaydı kaldırılamadı", ex);
        }
    }
}
