using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using NetChat.Services;
using Wpf.Ui.Controls;

namespace NetChat.Setup;

public partial class MainWindow : FluentWindow
{
    private readonly Payload? _payload;
    private readonly string? _payloadError;
    private InstallInfo? _installed;
    private bool _busy;
    private CancellationTokenSource? _waiting;
    private Action? _resultAction;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ThemeService.UpdateWindow(this);
        ContentRendered += (_, _) => RemoveResizeBorder();
        try
        {
            _payload = Payload.Open();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _payloadError = ex.Message;
        }
        Loaded += async (_, _) =>
        {
            _installed = InstallInfo.Find();
            if (App.Options.AutoUpdate && _payload != null && _installed != null && _installed.Version <= InstallInfo.SetupVersion)
                await InstallAsync(_installed.HasDesktopShortcut);
            else
                ShowStart();
        };
    }

    /// <summary>
    /// Pencere sabit boyutludur, ancak WPF-UI'nin pencere çerçevesi ResizeMode'a bakmadan kenarları boyutlandırma
    /// alanı olarak bildiriyor (imleç oka dönüşür). Bu alan sıfırlanır.
    /// </summary>
    private void RemoveResizeBorder()
    {
        if (WindowChrome.GetWindowChrome(this) is not { } current) return;
        var chrome = (WindowChrome)current.Clone();
        chrome.ResizeBorderThickness = new Thickness(0);
        WindowChrome.SetWindowChrome(this, chrome);
    }

    // ------------------------------------------------------------------ Ekranlar

    private void ShowStart()
    {
        _installed = InstallInfo.Find();
        if (_payloadError != null) ShowResult("Kurulum açılamadı", "", _payloadError, null, null);
        else if (_payload == null) ShowRemove();
        else ShowHome();
    }

    private void ShowHome()
    {
        var setup = InstallInfo.SetupVersion;
        var target = $"v{setup.ToString(3)}";
        RemoveButton.Visibility = _installed != null ? Visibility.Visible : Visibility.Collapsed;
        InstallButton.IsEnabled = true;
        if (_installed == null)
        {
            SetHeader("NetChat 26", "Yerel ağınızdaki diğer cihazlar ile sohbet edin");
            InstallButton.Content = "Kur";
        }
        else if (_installed.Version < setup)
        {
            SetHeader("Yeni sürüm hazır", $"v{_installed.Version.ToString(3)} sürümünden {target} sürümüne güncelleyin");
            InstallButton.Content = "Güncelle";
        }
        else if (_installed.Version == setup)
        {
            SetHeader("NetChat 26 kurulu", $"Bu bilgisayarda {target} sürümü var");
            InstallButton.Content = "Yeniden kur";
        }
        else
        {
            SetHeader("Daha yeni sürüm kurulu", $"Kurulu olan v{_installed.Version.ToString(3)}, bu kurulum dosyası {target}");
            InstallButton.Content = "Güncelle";
            InstallButton.IsEnabled = false;
        }
        DesktopBox.IsChecked = _installed?.HasDesktopShortcut ?? true;
        LocationText.Text = $"Sürüm: {target}";
        ShowPanel(HomePanel);
    }

    private void ShowRemove()
    {
        if (_installed == null)
        {
            ShowResult("NetChat kurulu değil", "", "Bu bilgisayarda kaldırılacak bir NetChat kurulumu bulunamadı.", null, null);
            return;
        }
        SetHeader("NetChat 26 kaldırılsın mı?", "Uygulama bu bilgisayardan kaldırılır");
        RemoveBackButton.Content = _payload != null ? "Geri" : "Vazgeç";
        DeleteDataBox.IsChecked = false;
        UpdateDeleteDataHint();
        ShowPanel(RemovePanel);
    }

    private void UpdateDeleteDataHint()
    {
        var delete = DeleteDataBox.IsChecked == true;
        DeleteDataHint.Text = delete
            ? "Profilleriniz ve tüm mesajlarınız kalıcı olarak silinir. Bu işlem geri alınamaz."
            : "Profilleriniz saklanır. NetChat'i yeniden kurarsanız kaldığınız yerden devam edersiniz.";
        DeleteDataHint.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,
            delete ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
    }

    private void ShowBusy(string title, string subtitle)
    {
        SetHeader(title, subtitle);
        SetProgress(null, "Yönetici izni bekleniyor…");
        CancelButton.Visibility = Visibility.Hidden;
        ShowPanel(BusyPanel);
    }

    private void SetProgress(int? percent, string text)
    {
        Progress.IsIndeterminate = percent == null;
        if (percent is { } value) Progress.Value = value;
        BusyText.Text = text;
        Taskbar.ProgressState = percent == null ? TaskbarItemProgressState.Indeterminate : TaskbarItemProgressState.Normal;
        Taskbar.ProgressValue = (percent ?? 0) / 100.0;
    }

    private void ShowResult(string title, string subtitle, string text, string? button, Action? action)
    {
        SetHeader(title, subtitle);
        ResultText.Text = text;
        ResultText.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _resultAction = action;
        ResultButton.Content = button;
        ResultButton.Visibility = button != null ? Visibility.Visible : Visibility.Collapsed;
        Taskbar.ProgressState = TaskbarItemProgressState.None;
        ShowPanel(ResultPanel);
        if (button != null) ResultButton.Focus();
        else CloseButton.Focus();
    }

    private void SetHeader(string title, string subtitle)
    {
        TitleText.Text = title;
        SubtitleText.Text = subtitle;
        SubtitleText.Visibility = subtitle.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowPanel(FrameworkElement panel)
    {
        foreach (var other in new FrameworkElement[] { HomePanel, RemovePanel, BusyPanel, ResultPanel })
            other.Visibility = other == panel ? Visibility.Visible : Visibility.Collapsed;
        // Windows'ta animasyonlar kapalıysa geçiş yapılmaz.
        if (!SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(280);
        var move = new TranslateTransform();
        panel.RenderTransform = move;
        panel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, duration) { EasingFunction = ease });
    }

    // ------------------------------------------------------------------ İşlemler

    private async Task InstallAsync(bool desktop)
    {
        var previous = _installed?.Version;
        var target = $"v{InstallInfo.SetupVersion.ToString(3)}";
        var updating = previous != null && previous < InstallInfo.SetupVersion;
        ShowBusy(updating ? "NetChat güncelleniyor" : "NetChat kuruluyor", updating ? $"v{previous!.ToString(3)} → {target}" : target);

        var outcome = await RunWorkerAsync(Worker.InstallAction(desktop), () => WaitForExitAsync(null));
        _installed = InstallInfo.Find();
        if (outcome.Success)
        {
            if (App.Options.AutoUpdate && outcome.Warning == null)
            {
                LaunchApp(App.Options.UpdatedFrom ?? previous?.ToString(3));
                Close();
                return;
            }
            ShowResult(updating ? "Güncellendi" : "Kurulum tamamlandı",
                updating ? $"NetChat 26, {target} sürümüne güncellendi" : "NetChat 26 kullanıma hazır",
                outcome.Warning ?? "NetChat'i Başlat menüsünden açabilirsiniz. Yeni sürümler çıktığında uygulama size haber verir.",
                "NetChat'i aç", () =>
                {
                    LaunchApp(updating ? previous!.ToString(3) : null);
                    Close();
                });
            return;
        }

        async void Retry()
        {
            await InstallAsync(desktop);
        }
        ShowFailure(updating ? "Güncelleme yapılmadı" : "Kurulum yapılmadı", outcome, Retry);
    }

    private async Task RemoveAsync(bool deleteData)
    {
        ShowBusy("NetChat kaldırılıyor", "");
        var outcome = await RunWorkerAsync(Worker.Uninstall, async () =>
        {
            // Veri silinecekse aynı profilleri kullanan taşınabilir bir kopya da açık kalmamalı.
            if (!await WaitForExitAsync(deleteData ? null : InstallInfo.AppExe)) return false;
            await Task.Run(CleanUserSettings);
            return true;
        });
        _installed = InstallInfo.Find();
        if (outcome.Success)
        {
            // Profiller ancak kaldırma başarıyla bittikten sonra silinir.
            var deleted = deleteData && await Task.Run(() => UserData.Delete(UserData.Folder));
            var warning = deleteData && !deleted ? "Bazı profil dosyaları kullanımda olduğu için silinemedi." : outcome.Warning;
            ShowResult("NetChat kaldırıldı", deleted ? "Profilleriniz ve mesajlarınız silindi" : "Profilleriniz bu bilgisayarda duruyor",
                warning ?? "", null, null);
            return;
        }

        async void Retry()
        {
            await RemoveAsync(deleteData);
        }
        ShowFailure("NetChat kaldırılmadı", outcome, Retry);
    }

    private void ShowFailure(string title, Outcome outcome, Action retry)
    {
        ShowResult(title, "", outcome.Error ?? "Beklenmeyen bir sorun oluştu.", "Tekrar dene", retry);
    }

    private sealed class Outcome
    {
        public bool Success;
        public string? Error;
        public string? Warning;
    }

    /// <summary>
    /// Bu exe'yi yönetici olarak başlatır. İzin verildikten sonra <paramref name="prepare"/> çalışır (NetChat kapatılır);
    /// böylece kullanıcı izin vermezse açık oturumu da kapanmaz.
    /// </summary>
    private async Task<Outcome> RunWorkerAsync(string action, Func<Task<bool>> prepare)
    {
        var outcome = new Outcome();
        _busy = true;
        try
        {
            var name = "NetChatSetup-" + Guid.NewGuid().ToString("N");
            using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            var start = new ProcessStartInfo(typeof(App).Assembly.Location, $"{Worker.Argument} {action} {name}")
            {
                UseShellExecute = true,
                Verb = "runas",
            };
            Process? worker;
            try
            {
                worker = await Task.Run(() => Process.Start(start));
            }
            catch (Win32Exception ex)
            {
                const int cancelled = 1223;
                outcome.Error = ex.NativeErrorCode == cancelled
                    ? "Yönetici izni verilmediği için hiçbir şey değişmedi."
                    : ex.Message;
                return outcome;
            }
            using (worker)
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            {
                await pipe.WaitForConnectionAsync(timeout.Token);
                using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 1024, leaveOpen: true);
                using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true };

                if (!await prepare())
                {
                    outcome.Error = "İşlemden vazgeçildi. Hiçbir şey değişmedi.";
                    return outcome;
                }
                await writer.WriteLineAsync("go");

                while (await reader.ReadLineAsync() is { } line)
                {
                    if (line == "ok") outcome.Success = true;
                    else if (line.StartsWith("e|")) outcome.Error = line.Substring(2);
                    else if (line.StartsWith("w|")) outcome.Warning = line.Substring(2);
                    else if (line.StartsWith("p|"))
                    {
                        var parts = line.Split(['|'], 3);
                        if (parts.Length == 3 && int.TryParse(parts[1], out var value)) SetProgress(value, parts[2]);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException)
        {
            outcome.Error ??= "Kurulum yardımcısıyla bağlantı kesildi. Tekrar deneyin.";
        }
        finally
        {
            _busy = false;
            CancelButton.Visibility = Visibility.Hidden;
        }
        return outcome;
    }

    /// <summary>Çalışan NetChat'in kapanmasını sağlar; kullanıcı vazgeçerse false.</summary>
    private async Task<bool> WaitForExitAsync(string? onlyPath)
    {
        if (!RunningApp.IsRunning) return true;
        SetProgress(null, "NetChat kapatılıyor…");
        if (!await Task.Run(() => RunningApp.RequestExit(onlyPath))) return true;

        using var cts = new CancellationTokenSource();
        _waiting = cts;
        try
        {
            var asked = Stopwatch.StartNew();
            while (RunningApp.IsRunning)
            {
                if (asked.Elapsed > TimeSpan.FromSeconds(6) && CancelButton.Visibility != Visibility.Visible)
                {
                    SetProgress(null, "Devam etmek için açık olan NetChat'i kapatın: bildirim alanındaki simgesine sağ tıklayıp Çıkış'ı seçin.");
                    CancelButton.Visibility = Visibility.Visible;
                }
                await Task.Delay(250, cts.Token);
            }
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            _waiting = null;
            CancelButton.Visibility = Visibility.Hidden;
        }
    }

    /// <summary>
    /// Kullanıcıya ait Windows kayıtlarını (başlangıçta açılma, dosya türü, bildirimler) uygulamanın kendisine sildirir.
    /// </summary>
    private static void CleanUserSettings()
    {
        try
        {
            if (!File.Exists(InstallInfo.AppExe)) return;
            using var process = Process.Start(new ProcessStartInfo(InstallInfo.AppExe, "--uninstall-cleanup") { UseShellExecute = false });
            process?.WaitForExit(20000);
        }
        catch (Win32Exception)
        {
            // Exe bozuk ya da açılamıyor: kaldırma bunun için durmamalı.
        }
    }

    private static void LaunchApp(string? updatedFrom)
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                // Kurulum yönetici olarak açıldıysa NetChat'i Explorer üzerinden normal yetkiyle başlat.
                Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"\"{InstallInfo.AppExe}\"");
                return;
            }
            Process.Start(new ProcessStartInfo(InstallInfo.AppExe, updatedFrom != null ? $"--updated-version {updatedFrom}" : "")
            {
                UseShellExecute = false,
                WorkingDirectory = InstallInfo.InstallDir,
            });
        }
        catch (Win32Exception)
        {
        }
    }

    // ------------------------------------------------------------------ Olaylar

    private async void OnInstallClicked(object sender, RoutedEventArgs e) =>
        await InstallAsync(DesktopBox.IsChecked == true);

    private void OnRemoveClicked(object sender, RoutedEventArgs e) => ShowRemove();

    private async void OnConfirmRemoveClicked(object sender, RoutedEventArgs e) => await RemoveAsync(DeleteDataBox.IsChecked == true);

    private void OnRemoveBackClicked(object sender, RoutedEventArgs e)
    {
        if (_payload != null) ShowHome();
        else Close();
    }

    private void OnDeleteDataChanged(object sender, RoutedEventArgs e) => UpdateDeleteDataHint();

    private void OnCancelClicked(object sender, RoutedEventArgs e) => _waiting?.Cancel();

    private void OnResultClicked(object sender, RoutedEventArgs e) => _resultAction?.Invoke();

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        // Dosyalar kopyalanırken pencere kapatılamaz.
        if (_busy) e.Cancel = true;
        base.OnClosing(e);
    }
}
