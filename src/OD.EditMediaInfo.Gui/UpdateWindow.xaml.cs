using System.ComponentModel;
using System.Windows;
using OD.GitHubUpdater;
using Updater = OD.GitHubUpdater.GitHubUpdater;

namespace OD.EditMediaInfo.Gui;

/// <summary>Consent, progress and result for one update, then host shutdown on success.</summary>
public partial class UpdateWindow : Window
{
    private readonly MainWindow editor;
    private readonly Updater updater;
    private readonly UpdateInfo update;
    private CancellationTokenSource? activeInstall;

    internal UpdateWindow(MainWindow editor, Updater updater, UpdateInfo update)
    {
        InitializeComponent();
        this.editor = editor;
        this.updater = updater;
        this.update = update;
        Owner = editor;
        Icon = editor.Icon;
        DarkWindowChrome.Attach(this);

        VersionText.Text =
            $"Installed version: {update.CurrentVersion}    " +
            $"Available version: {update.RemoteVersion} ({FormatSize(update.AssetSize)})";
        ReleaseText.Text = update.ReleaseUrl.ToString();
    }

    private async void OnInstall(object sender, RoutedEventArgs e)
    {
        var closeBlockReason = editor.GetUpdateCloseBlockReason();
        if (closeBlockReason is not null)
        {
            StatusText.Text = closeBlockReason;
            return;
        }

        using var cancellation = new CancellationTokenSource();
        activeInstall = cancellation;
        InstallButton.IsEnabled = false;
        CancelButton.Content = "_Cancel";
        Progress.Value = 0;
        StatusText.Text = "Downloading…";

        var progress = new Progress<long>(bytes =>
        {
            if (activeInstall != cancellation || cancellation.IsCancellationRequested)
                return;

            var total = update.AssetSize;
            Progress.Value = total > 0 ? Math.Min(100, bytes * 100.0 / total) : 0;
            StatusText.Text = $"{FormatSize(bytes)} / {FormatSize(total)}";
        });

        InstallResult result;
        try
        {
            result = await updater.InstallAsync(
                update,
                canClose: () => Dispatcher.Invoke(() =>
                {
                    closeBlockReason = editor.GetUpdateCloseBlockReason();
                    return closeBlockReason is null;
                }),
                progress: progress,
                cancellationToken: cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Update cancelled.";
            return;
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            return;
        }
        finally
        {
            activeInstall = null;
            InstallButton.IsEnabled = true;
            CancelButton.Content = "_Close";
            CancelButton.IsEnabled = true;
        }

        if (result.Status == InstallStatus.ReadyToExit)
        {
            editor.ApproveCloseForUpdate();
            Application.Current.Shutdown();
            return;
        }

        StatusText.Text = result.Status == InstallStatus.Cancelled
            ? closeBlockReason ?? "Update cancelled."
            : result.Diagnostic?.Message ?? "The update failed.";
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    /// <summary>Keeps the dialog open until an interrupted download has stopped.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (activeInstall is null)
            return;

        e.Cancel = true;
        CancelButton.IsEnabled = false;
        StatusText.Text = "Cancelling…";
        activeInstall.Cancel();
    }

    private static string FormatSize(long bytes) => $"{bytes / (1024.0 * 1024.0):0.0} MiB";
}
