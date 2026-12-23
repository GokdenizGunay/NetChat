# NetChat 26

Yerel ağdaki diğer cihazlarla sunucusuz, şifreli mesajlaşma. Windows 10 ve Windows 11 için.

## Özellikler

- **Sunucu gerekmez:** Aynı ağdaki NetChat kullanıcıları otomatik olarak bulunur ve "Ağdaki kişiler" listesinde görünür.
- **Şifreli profiller:** Her profil, şifreyle korunan tek bir `.nprofile` dosyasıdır. Bilgisayarda ya da seçtiğiniz bir klasörde (ör. USB bellek) saklanabilir ve başka bir bilgisayarda açılabilir.
- **Kilit (Ctrl+L):** Oturumu kapatıp giriş ekranına döner. Son kullanılan profil hatırlanır; yalnızca şifreyle hızlıca geri dönülür.
- **Sohbet:** Bire bir ve grup sohbetleri, yanıtlama, ifade bırakma, gruplarda @etiketleme, renkli emoji, okundu bilgisi.
- **Dosya gönderme:** Ekle düğmesiyle ya da sohbete sürükleyip bırakarak. Alınan dosyalar sağ tık › *Kaydet...* ile istenen yere kaydedilir.
- **Profil resmi ve cihaz kodu:** Profil resmi eklenebilir. Her bilgisayarın değişmeyen bir cihaz kodu vardır (ör. `Megacircuit#5543`); kişiler sohbetlerde `ad#5543` biçiminde görünür.
- **Gruplar:** Yöneticiler, susturma, üye ekleme/çıkarma, "yalnızca yöneticiler yazabilir" gibi ayarlar. Grup bilgileri yönetici çevrimdışıyken de üyeler arasında güncel kalır.
- **Çevrimdışı kişiler:** Çevrimdışı birine gönderilen mesajlar, o kişi ağa bağlandığında iletilir.
- **UDP kanalı:** Ayarlar'dan özel bir keşif portu seçilebilir ve kanallar adlarıyla kaydedilebilir. Yalnızca aynı kanaldakiler birbirini görür.
- **Gizlilik:** Çevrimiçi durumu, son aktiflik, okundu bilgisi, sizi gruplara kimlerin ekleyebileceği ve mesaj geçmişinin saklanması ayarlanabilir. Engelleme ve sessize alma desteklenir.
- **Otomatik güncelleme:** Uygulama açılışta yeni bir sürüm olup olmadığını denetler; varsa giriş ekranında sorar, indirip kendini günceller ve yeniden başlar.
- **Arka planda çalışma:** Pencere kapatılınca uygulama bildirim alanında çalışmaya devam eder; yeni mesajlarda Windows bildirimi gösterilir.

## Kurulum

[Releases](https://github.com/GokdenizGunay/NetChat/releases) sayfasından birini indirin:

- **`NetChat_Installer.exe` (kurulumlu):** NetChat'i Program Files'a kurar, Başlat menüsüne ekler ve güvenlik duvarı iznini verir. Yönetici izni ister. Aynı dosya güncelleme ve kaldırma için de kullanılır.
- **`NetChat.exe` (taşınabilir):** Kurulum gerekmez, indirip çalıştırın.

İki sürüm aynı profilleri kullanır ve yeni sürüm çıktığında kendini günceller. NetChat'i Windows Ayarları › Uygulamalar'dan kaldırabilirsiniz; siz seçmedikçe profilleriniz silinmez.

- **SmartScreen:** "Windows bilgisayarınızı korudu" uyarısı çıkarsa *Ek bilgi › Yine de çalıştır*'a tıklayın.
- **Güvenlik duvarı (taşınabilir sürüm):** İlk açılışta Windows ağ erişimi için izin isteyebilir. Diğer cihazların sizi görebilmesi için **özel ağlarda** izin verin.

## Kaynak koddan derleme

Gereksinim: .NET 10 SDK.

```bash
dotnet run --project src/NetChat/NetChat.csproj
```

Yayın dosyaları (`publish/win-x64` içinde `NetChat.exe` ve `NetChat_Installer.exe`):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Sürüm numarası `src/Directory.Build.props` dosyasındadır.

## Kullanılan kütüphaneler

- [WPF-UI](https://github.com/lepoco/wpfui)
- [Emoji.Wpf](https://github.com/samhocevar/emoji.wpf)
- [Microsoft.Toolkit.Uwp.Notifications](https://learn.microsoft.com/windows/apps/design/shell/tiles-and-notifications/send-local-toast)
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/)

## Lisans

MIT — ayrıntılar için [LICENSE](LICENSE).
