using System.Threading;
using System.Windows;
using OD.GitHubUpdater;
using Updater = OD.GitHubUpdater.GitHubUpdater;

namespace OD.EditMediaInfo.Gui;

/// <summary>Starts the Windows metadata editor, optionally opening a file from the command line.</summary>
public partial class App : Application
{
    private Mutex? singleInstance;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Auxiliary update mode runs before any UI, single-instance mutex or business logic.
        if (Updater.TryHandleUpdateMode(e.Args, null))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var diagnostic = await Updater.ApplyUpdateModeAsync(showFailureMessage: false);
            if (diagnostic is not null)
                EditorDialogs.ShowMessage("Update could not be applied", diagnostic.Message);

            Shutdown(diagnostic is null ? 0 : 1);
            return;
        }

        // One normal instance per user session. The auxiliary mode above never reaches this point.
        singleInstance = new Mutex(true, @"Local\OD.EditMediaInfo.Gui", out var createdNew);
        if (!createdNew)
        {
            SingleInstance.ActivateExistingWindow();
            Shutdown(0);
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        if (e.Args.Length > 0)
            await window.OpenFileAsync(e.Args[0]);

        _ = CheckForUpdatesOnStartupAsync(window);
    }

    private static async Task CheckForUpdatesOnStartupAsync(MainWindow window)
    {
        try
        {
            var result = await UpdateService.CreateUpdater().CheckAsync();
            if (window.IsLoaded && result.Status == CheckStatus.UpdateAvailable && result.Update is { } update)
                window.ShowUpdateAvailability(update);
        }
        catch
        {
            // A background check never blocks or breaks the normal startup.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        singleInstance?.Dispose();
        base.OnExit(e);
    }
}
