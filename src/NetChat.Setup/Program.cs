using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace NetChat.Setup;

/// <summary>Komut satırı seçenekleri.</summary>
public sealed class LaunchOptions
{
    /// <summary>Uygulama içinden başlatılan güncelleme: soru sormadan günceller ve NetChat'i yeniden açar.</summary>
    public bool AutoUpdate { get; set; }
    /// <summary>Güncellemeyi başlatan eski sürüm ("Güncellendi" bilgisi için).</summary>
    public string? UpdatedFrom { get; set; }
}

public static class Program
{
    private static readonly Dictionary<string, Assembly> Loaded = new(StringComparer.OrdinalIgnoreCase);

    [DllImport("kernel32.dll")]
    private static extern bool SetDefaultDllDirectories(uint flags);

    [STAThread]
    public static int Main(string[] args)
    {
        // DLL'ler yalnızca System32'den yüklensin: kurulum dosyası genellikle İndirilenler klasöründen çalışır ve
        // oraya bırakılmış sahte bir DLL yönetici yetkisiyle yüklenmemeli.
        SetDefaultDllDirectories(0x800);
        AppDomain.CurrentDomain.AssemblyResolve += ResolveEmbedded;

        // Yönetici yetkisiyle çalışan yardımcı süreç: arayüzü yoktur.
        if (args.Length == 3 && args[0] == Worker.Argument) return Worker.Run(args[1], args[2]);

        return RunUi(args);
    }

    // App türü WPF-UI'ye bağlı; çözümleyici takılmadan derlenmemesi için ayrı metot.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunUi(string[] args)
    {
        var options = new LaunchOptions();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] != "--update") continue;
            options.AutoUpdate = true;
            if (i + 1 < args.Length && Version.TryParse(args[i + 1], out var from)) options.UpdatedFrom = from.ToString(3);
        }
        App.Options = options;
        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }

    private static Assembly? ResolveEmbedded(object? sender, ResolveEventArgs e)
    {
        var name = new AssemblyName(e.Name).Name;
        lock (Loaded)
        {
            // Aynı kitaplık iki kez yüklenirse türleri birbirinden farklı sayılır; hep aynı örnek döndürülür.
            if (Loaded.TryGetValue(name, out var known)) return known;
            using var stream = typeof(Program).Assembly.GetManifestResourceStream($"lib/{name}.dll");
            if (stream == null) return null;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return Loaded[name] = Assembly.Load(buffer.ToArray());
        }
    }
}
