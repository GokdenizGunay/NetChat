using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;

namespace NetChat.Setup;

/// <summary>
/// Çalışan NetChat'i bulur ve düzgünce kapatır (oturum kaydedilir). Uygulamanın tek örnek kilidi ve örnek kanalı
/// kullanılır; exe'nin adı değiştirilmiş taşınabilir kopyalar da böylece bulunur.
/// </summary>
public static class RunningApp
{
    // NetChat/App.xaml.cs ve NetChat/Services/InstancePipe.cs ile aynı olmalı.
    private const string MutexName = @"Local\NetChat26-default";
    private const string ExitMessage = "exit:";
    private static readonly Version ExitSupportedSince = new(1, 4, 0);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint processId);

    public static bool IsRunning
    {
        get
        {
            if (!Mutex.TryOpenExisting(MutexName, out var mutex)) return false;
            mutex.Dispose();
            return true;
        }
    }

    /// <summary>
    /// Çalışan örnekten kapanmasını ister. Eski sürümler bu isteği tanımaz; onlarda bağlantı yalnızca pencereyi öne
    /// getirir ve kullanıcının kapatması gerekir. <paramref name="onlyPath"/> verilirse başka konumdaki kopyalara dokunulmaz.
    /// </summary>
    /// <returns>Kapanması beklenecek bir örnek varsa true.</returns>
    public static bool RequestExit(string? onlyPath)
    {
        if (!IsRunning) return false;
        try
        {
            using var pipe = new NamedPipeClientStream(".", $"NetChat26-default-{Environment.UserName}", PipeDirection.Out);
            pipe.Connect(2000);
            if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var pid)) return true;
            using var process = Process.GetProcessById((int)pid);
            var file = process.MainModule!.FileVersionInfo;
            if (onlyPath != null && !string.Equals(file.FileName, onlyPath, StringComparison.OrdinalIgnoreCase)) return false;
            if (new Version(file.FileMajorPart, file.FileMinorPart, file.FileBuildPart) >= ExitSupportedSince)
            {
                var bytes = Encoding.UTF8.GetBytes(ExitMessage);
                pipe.Write(bytes, 0, bytes.Length);
                pipe.Flush();
            }
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or ArgumentException or InvalidOperationException
                                       or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            // Ulaşılamadı: kullanıcıdan kapatması istenir.
        }
        return true;
    }
}
