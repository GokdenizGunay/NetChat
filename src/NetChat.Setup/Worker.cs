using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace NetChat.Setup;

/// <summary>
/// Yönetici yetkisi isteyen işler. Pencere yetkisiz çalışır; kullanıcı onay verince aynı exe bu kipte yükseltilmiş
/// olarak başlatılır ve pencereyle adlandırılmış kanal üzerinden konuşur:
///   pencere → yardımcı: "go" (NetChat kapandı, başla)
///   yardımcı → pencere: "p|yüzde|metin", "w|uyarı", "ok", "e|hata"
/// </summary>
public static class Worker
{
    public const string Argument = "--worker";
    public const string Uninstall = "uninstall";

    /// <summary>"install", masaüstü kısayolu isteniyorsa "install+desktop".</summary>
    public static string InstallAction(bool desktop) => desktop ? "install+desktop" : "install";

    private static StreamWriter _out = StreamWriter.Null;

    public static int Run(string action, string pipeName)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut);
            pipe.Connect(15000);
            using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 1024, leaveOpen: true);
            _out = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true };
            // Pencere kapandıysa ya da kullanıcı vazgeçtiyse hiçbir şeye dokunma.
            if (reader.ReadLine() != "go") return 1;
            try
            {
                var parts = action.Split('+');
                if (parts[0] == "install") Install(parts.Contains("desktop"));
                else if (parts[0] == Uninstall) Remove();
                else throw new ArgumentException("Bilinmeyen işlem.");
                Send("ok");
                return 0;
            }
            catch (Exception ex)
            {
                Send("e|" + ex.Message);
                return 1;
            }
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return 1;
        }
    }

    private static void Send(string line)
    {
        try
        {
            _out.WriteLine(line.Replace('\r', ' ').Replace('\n', ' '));
        }
        catch (IOException)
        {
            // Pencere kapandı; başlanan iş yarım bırakılmaz.
        }
    }

    private static void Report(int percent, string text) => Send($"p|{percent}|{text}");

    // ------------------------------------------------------------------ Kurulum

    private static void Install(bool desktop)
    {
        var payload = Payload.Open() ?? throw new InvalidOperationException("Bu dosya kurulum paketi içermiyor.");
        var app = InstallInfo.AppExe;
        var fresh = !Directory.Exists(InstallInfo.InstallDir);
        var incoming = app + ".new";
        string? backup = null;
        try
        {
            Directory.CreateDirectory(InstallInfo.InstallDir);
            Report(0, "Kuruluyor…");
            var last = -1;
            payload.ExtractApp(incoming, p =>
            {
                var percent = (int)(p * 80);
                if (percent == last) return;
                last = percent;
                Report(percent, "Kuruluyor…");
            });

            // Çalışan exe silinemez ama yeniden adlandırılabilir (ör. başka bir Windows kullanıcısında açıksa).
            if (File.Exists(app))
            {
                backup = Path.Combine(InstallInfo.InstallDir, $"NetChat.{Guid.NewGuid():N}.old");
                File.Move(app, backup);
            }
            File.Move(incoming, app);

            if (File.Exists(InstallInfo.UninstallExe)) Discard(InstallInfo.UninstallExe);
            payload.ExtractUninstaller(InstallInfo.UninstallExe);

            Report(85, "Kuruluyor…");
            Shortcut.Create(InstallInfo.StartMenuShortcut, app, "Yerel ağ mesajlaşma uygulaması");
            if (desktop) Shortcut.Create(InstallInfo.DesktopShortcut, app, "Yerel ağ mesajlaşma uygulaması");
            else File.Delete(InstallInfo.DesktopShortcut);

            Report(95, "Kuruluyor…");
            Register(payload);
        }
        catch
        {
            Attempt(() => File.Delete(incoming));
            if (backup != null)
                Attempt(() =>
                {
                    File.Delete(app);
                    File.Move(backup, app);
                });
            else if (fresh)
            {
                Attempt(() => File.Delete(InstallInfo.StartMenuShortcut));
                Attempt(() => File.Delete(InstallInfo.DesktopShortcut));
                Attempt(() => Directory.Delete(InstallInfo.InstallDir, recursive: true));
            }
            throw;
        }

        Report(97, "Kuruluyor…");
        try
        {
            Firewall.Allow(app);
        }
        catch (Exception)
        {
            // Güvenlik duvarı hizmeti kapalı ya da ilkeyle yönetiliyor olabilir; uygulama yine de kurulu kalır.
            Send("w|NetChat'i ilk açtığınızda Windows izin isterse onaylayın.");
        }

        foreach (var old in Directory.GetFiles(InstallInfo.InstallDir, "NetChat.*.old")) Attempt(() => Discard(old));
        Report(100, "Tamamlandı");
    }

    private static void Register(Payload payload)
    {
        using var root = InstallInfo.OpenMachineRoot();
        using var key = root.CreateSubKey(InstallInfo.UninstallKey);
        key.SetValue("DisplayName", InstallInfo.AppName);
        key.SetValue("DisplayVersion", InstallInfo.SetupVersion.ToString(3));
        key.SetValue("Publisher", "Gökdeniz G.");
        key.SetValue("DisplayIcon", $"\"{InstallInfo.AppExe}\",0");
        key.SetValue("InstallLocation", InstallInfo.InstallDir);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture));
        key.SetValue("UninstallString", $"\"{InstallInfo.UninstallExe}\"");
        key.SetValue("URLInfoAbout", "https://github.com/GokdenizGunay/NetChat");
        key.SetValue("EstimatedSize", (int)((payload.Length + new FileInfo(InstallInfo.UninstallExe).Length) / 1024), RegistryValueKind.DWord);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    // ------------------------------------------------------------------ Kaldırma

    private static void Remove()
    {
        Report(10, "Kaldırılıyor…");
        try
        {
            Firewall.Remove(InstallInfo.AppExe);
        }
        catch (Exception)
        {
            // Artık var olmayan bir programa ait kural zararsızdır; kaldırma bunun için durmaz.
        }

        Report(35, "Kaldırılıyor…");
        File.Delete(InstallInfo.StartMenuShortcut);
        File.Delete(InstallInfo.DesktopShortcut);

        Report(55, "Kaldırılıyor…");
        // Yalnızca kurulumun koyduğu dosyalar silinir; klasöre sonradan eklenmiş başka dosyalara dokunulmaz.
        if (Directory.Exists(InstallInfo.InstallDir))
        {
            foreach (var old in Directory.GetFiles(InstallInfo.InstallDir, "NetChat.*.old")) Discard(old);
            Discard(InstallInfo.AppExe);
            Discard(InstallInfo.AppExe + ".new");
            Discard(InstallInfo.UninstallExe);
            if (!Directory.EnumerateFileSystemEntries(InstallInfo.InstallDir).Any())
                Attempt(() => Directory.Delete(InstallInfo.InstallDir));
        }

        Report(90, "Kaldırılıyor…");
        using var root = InstallInfo.OpenMachineRoot();
        root.DeleteSubKeyTree(InstallInfo.UninstallKey, throwOnMissingSubKey: false);
        Report(100, "Tamamlandı");
    }

    // ------------------------------------------------------------------ Yardımcılar

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string existing, string? target, int flags);

    /// <summary>
    /// Dosyayı siler. Kullanımdaysa (ör. çalışan kaldırma programının kendisi) Windows'un geçici klasörüne taşır ve
    /// yeniden başlatmada silinmek üzere işaretler; böylece kurulum klasörü hemen boşalır.
    /// </summary>
    private static void Discard(string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            File.Delete(path);
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        const int delayUntilReboot = 4;
        var windowsTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        var parked = Path.Combine(windowsTemp, $"NetChat-{Guid.NewGuid():N}.tmp");
        try
        {
            File.Move(path, parked);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            parked = path;
        }
        MoveFileEx(parked, null, delayUntilReboot);
    }

    private static void Attempt(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
