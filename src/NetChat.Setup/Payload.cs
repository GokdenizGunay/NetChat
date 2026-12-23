using System.Security.Cryptography;
using System.Text;

namespace NetChat.Setup;

/// <summary>
/// Kurulum dosyasının sonuna eklenen NetChat.exe. Düzen (build.ps1 yazar):
/// [kurulum programı][NetChat.exe][SHA-256: 32][program uzunluğu: 8][NetChat.exe uzunluğu: 8]["NCSETUP1"]
/// Program Files'a "Uninstall.exe" olarak yalnızca ilk bölüm kopyalanır; o dosyada paket bulunmaz.
/// </summary>
public sealed class Payload
{
    private const string Magic = "NCSETUP1";
    private const int FooterSize = 32 + 8 + 8 + 8;

    private readonly string _path;
    private readonly byte[] _hash;
    private readonly long _baseLength;

    public long Length { get; }

    private Payload(string path, byte[] hash, long baseLength, long length)
    {
        _path = path;
        _hash = hash;
        _baseLength = baseLength;
        Length = length;
    }

    /// <summary>Bu exe'deki paket; yoksa (kaldırma programı) null.</summary>
    public static Payload? Open()
    {
        var path = typeof(Payload).Assembly.Location;
        using var file = File.OpenRead(path);
        if (file.Length < FooterSize) return null;
        file.Seek(-FooterSize, SeekOrigin.End);
        using var reader = new BinaryReader(file);
        var hash = reader.ReadBytes(32);
        var baseLength = reader.ReadInt64();
        var length = reader.ReadInt64();
        if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != Magic) return null;
        if (baseLength <= 0 || length <= 0 || baseLength + length + FooterSize != file.Length)
            throw new InvalidDataException("Kurulum dosyası bozuk ya da eksik indirilmiş.");
        return new Payload(path, hash, baseLength, length);
    }

    /// <summary>NetChat.exe'yi çıkarır ve doğrular. <paramref name="progress"/> 0-1 arasındadır.</summary>
    public void ExtractApp(string target, Action<double> progress)
    {
        using var sha = SHA256.Create();
        Copy(target, _baseLength, Length, sha, progress);
        if (!sha.Hash.SequenceEqual(_hash)) throw new InvalidDataException("Kurulum dosyası bozuk. Yeniden indirip tekrar deneyin.");
    }

    /// <summary>Kurulum programının paketsiz halini (kaldırma programı) yazar.</summary>
    public void ExtractUninstaller(string target) => Copy(target, 0, _baseLength, null, null);

    private void Copy(string target, long offset, long length, HashAlgorithm? hash, Action<double>? progress)
    {
        using var input = File.OpenRead(_path);
        input.Seek(offset, SeekOrigin.Begin);
        using var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None);
        var buffer = new byte[1 << 18];
        long done = 0;
        while (done < length)
        {
            var read = input.Read(buffer, 0, (int)Math.Min(buffer.Length, length - done));
            if (read == 0) throw new EndOfStreamException("Kurulum dosyası eksik.");
            hash?.TransformBlock(buffer, 0, read, null, 0);
            output.Write(buffer, 0, read);
            done += read;
            progress?.Invoke((double)done / length);
        }
        hash?.TransformFinalBlock(buffer, 0, 0);
    }
}
