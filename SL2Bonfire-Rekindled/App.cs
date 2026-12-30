using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using BonfireCore.Models;

namespace SL2Bonfire;

public sealed class App : Application
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Exercise the shipped executable and its own trimmed profile loader without a display.
        if (args is ["--verify-profiles"])
        {
            var profiles = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "profiles"), "*.bin");
            foreach (var path in profiles)
            {
                var game = new GameProfile();
                game.LoadProfile(path);
                if (!game.IsValid) return 1;
            }
            return profiles.Length == 0 ? 1 : 0;
        }

        return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
