namespace NetChat.Setup;

/// <summary>Windows Güvenlik Duvarı'nda NetChat'e gelen bağlantı izni.</summary>
public static class Firewall
{
    private const int Tcp = 6, Udp = 17;
    private const int Domain = 1, Private = 2, Public = 4;

    private static dynamic Create(string progId) =>
        Activator.CreateInstance(Type.GetTypeFromProgID(progId, throwOnError: true)!)!;

    /// <summary>
    /// Yalnızca bu exe'ye ve yalnızca yerel ağdan gelen bağlantılara izin verir. Windows ev
    /// ağlarını da sık sık "Ortak ağ" saydığı için izin tüm ağ türlerinde geçerlidir.
    /// </summary>
    public static void Allow(string exe)
    {
        // Eski kurallar önce silinir: Windows'un sorusu daha önce reddedildiyse kalan "engelle" kuralı izne baskın gelir.
        Remove(exe);
        dynamic policy = Create("HNetCfg.FwPolicy2");
        foreach (var protocol in new[] { Tcp, Udp })
        {
            dynamic rule = Create("HNetCfg.FWRule");
            rule.Name = $"{InstallInfo.AppName} ({(protocol == Tcp ? "TCP" : "UDP")})";
            rule.Description = "NetChat'in yerel ağdaki diğer cihazlarla mesajlaşmasına izin verir.";
            rule.Grouping = InstallInfo.AppName;
            rule.ApplicationName = exe;
            rule.Protocol = protocol;
            rule.RemoteAddresses = "LocalSubnet";
            rule.Direction = 1; // gelen
            rule.Action = 1; // izin ver
            rule.Profiles = Domain | Private | Public;
            rule.Enabled = true;
            policy.Rules.Add(rule);
        }
    }

    /// <summary>Bu exe'ye ait tüm kuralları siler (Windows'un kendi eklediği izin/engel kuralları dahil).</summary>
    public static void Remove(string exe)
    {
        dynamic policy = Create("HNetCfg.FwPolicy2");
        dynamic rules = policy.Rules;
        var found = new List<dynamic>();
        foreach (dynamic rule in rules)
        {
            string? app = rule.ApplicationName;
            if (app != null && string.Equals(Environment.ExpandEnvironmentVariables(app), exe, StringComparison.OrdinalIgnoreCase))
                found.Add(rule);
        }
        // Silme yalnızca ada göre yapılabiliyor ve başka bir kopyanın (ör. taşınabilir sürüm) kuralı aynı adı taşıyabilir;
        // bu yüzden önce kurala benzersiz bir ad verilir.
        foreach (dynamic rule in found)
        {
            var unique = "NetChat-remove-" + Guid.NewGuid().ToString("N");
            rule.Name = unique;
            rules.Remove(unique);
        }
    }
}
