using System.Windows;
using NetChat.Core;
using NetChat.Services;

// ThemeService uygulamayla ortak dosyadır ve tema seçeneklerini bu ad alanında bekler.
namespace NetChat.Core
{
    public enum AppThemeMode
    {
        System,
        Light,
        Dark,
    }
}

namespace NetChat.Setup
{
    public partial class App : Application
    {
        public static LaunchOptions Options { get; set; } = new();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ThemeService.Apply(AppThemeMode.System);
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
    }
}
