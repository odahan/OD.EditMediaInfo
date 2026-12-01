using System.Windows;
using OD.GitHubUpdater;
using Updater = OD.GitHubUpdater.GitHubUpdater;

namespace OD.EditMediaInfo.Gui;

/// <summary>Consent, progress and result for one update, then host shutdown on success.</summary>
public partial class UpdateWindow : Window
{
    private readonly Updater updater;
    private readonly UpdateInfo update;
    private readonly CancellationTokenSource cancellation = new();
    private bool running;

    public UpdateWindow(Updater updater, UpdateInfo update)
    {
        InitializeComponent();
        this.updater = updater;
        this.update = update;

        VersionText.Text =
            $"Installed version: {update.CurrentVersion}    " +
            $"Available version: {update.RemoteVersion} ({FormatSize(update.AssetSize)})";
        ReleaseText.Text = update.ReleaseUrl.ToString();
        StatusText.Text = "The download starts only when you click the button.";
    }

    private async void OnInstall(object sender, RoutedEventArgs e)
    {
        running = true;
        InstallButton.IsEnabled = false;
        CancelButton.IsEnabled = true;
        CancelButton.Content = "Cancel";
        Progress.Value = 0;
        StatusText.Text = "Downloading…";

        var owner = Owner as MainWindow;
        var progress = new Progress<long>(bytes =>
        {
            var total = update.AssetSize;
            Progress.Value = total > 0 ? Math.Min(100, bytes * 100.0 / total) : 0;
            StatusText.Text = $"{FormatSize(bytes)} / {FormatSize(total)}";
        });

        try
        {
            var result = await updater.InstallAsync(
                update,
                canClose: () => owner?.CanCloseForUpdate() ?? false,
                progress: progress,
                cancellationToken: cancellation.Token);

            switch (result.Status)
            {
                case InstallStatus.ReadyToExit:
                    StatusText.Text = "The application will close and restart in the new version.";
                    owner?.ApproveCloseForUpdate();
                    Application.Current.Shutdown();
                    break;

                case InstallStatus.Cancelled:
                    StatusText.Text = "Update cancelled. The installed application was not modified.";
                    InstallButton.IsEnabled = true;
                    break;

                default:
                    StatusText.Text = result.Diagnostic?.Message ?? "The update failed.";
                    InstallButton.IsEnabled = true;
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Update cancelled. The installed application was not modified.";
            InstallButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            InstallButton.IsEnabled = true;
        }
        finally
        {
            running = false;
            CancelButton.Content = "Close";
            CancelButton.IsEnabled = true;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        if (running)
        {
            cancellation.Cancel();
            return;
        }

        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        cancellation.Dispose();
        base.OnClosed(e);
    }

    private static string FormatSize(long bytes) => $"{bytes / (1024.0 * 1024.0):0.0} MiB";
}
