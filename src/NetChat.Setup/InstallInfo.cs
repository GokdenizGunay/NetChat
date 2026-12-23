using Microsoft.Win32;

namespace NetChat.Setup;

/// <summary>Kurulum konumu ve Windows'taki "Yüklü uygulamalar" kaydı.</summary>
public sealed class InstallInfo
{
    public const string AppName = "NetChat 26";

    /// <summary>Uygulama kurulu olup olmadığını bu anahtardan anlar (bkz. NetChat/Services/InstallService.cs).</summary>
    public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\NetChat26";

    public static string InstallDir { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NetChat");
    public static string AppExe => Path.Combine(InstallDir, "NetChat.exe");
    public static string UninstallExe => Path.Combine(InstallDir, "Uninstall.exe");
    public static string StartMenuShortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), AppName + ".lnk");
    public static string DesktopShortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), AppName + ".lnk");

    public static Version SetupVersion { get; } = Normalize(typeof(InstallInfo).Assembly.GetName().Version);

    public Version Version { get; private set; } = new(0, 0, 0);
    public bool HasDesktopShortcut { get; private set; }

    public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    public static RegistryKey OpenMachineRoot() => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);

    /// <summary>Kurulu sürüm; kurulu değilse null.</summary>
    public static InstallInfo? Find()
    {
        using var root = OpenMachineRoot();
        using var key = root.OpenSubKey(UninstallKey);
        if (key == null) return null;
        return new InstallInfo
        {
            Version = Version.TryParse(key.GetValue("DisplayVersion") as string, out var v) ? Normalize(v) : new Version(0, 0, 0),
            HasDesktopShortcut = File.Exists(DesktopShortcut),
        };
    }
}
