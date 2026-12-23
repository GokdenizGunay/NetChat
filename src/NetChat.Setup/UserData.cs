namespace NetChat.Setup;

/// <summary>
/// Kullanıcının bu bilgisayardaki NetChat verisi (profiller ve içlerindeki mesajlar). Pencerenin süreci siler: yönetici
/// izni başka bir hesapla verildiyse yardımcı süreç o hesabın klasörünü görürdü.
/// </summary>
public static class UserData
{
    /// <summary>NetChat/Core/AppPaths.cs ile aynı olmalı. Başka klasöre (ör. USB belleğe) kaydedilen profiller burada değildir.</summary>
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NetChat");

    /// <summary>Klasörü siler; geriye bir şey kaldıysa false döner.</summary>
    public static bool Delete(string folder)
    {
        // Kapanan uygulama dosyaları kısa bir süre daha açık tutabilir.
        for (int i = 0; i < 10 && Directory.Exists(folder); i++)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(300);
            }
        }
        return !Directory.Exists(folder);
    }
}
