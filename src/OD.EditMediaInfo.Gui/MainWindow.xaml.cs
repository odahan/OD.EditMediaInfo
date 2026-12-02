using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OD.EditMediaInfo.Services;
using OD.GitHubUpdater;

namespace OD.EditMediaInfo.Gui;

/// <summary>Handles file drops, window lifetime, and shortcuts for the metadata grid.</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel model;
    private bool closeApproved;
    private bool confirmingClose;
    private UpdateInfo? pendingUpdate;

    public MainWindow()
    {
        InitializeComponent();
        DarkWindowChrome.Attach(this);
        model = new MainViewModel(new EditorDialogs(this));
        DataContext = model;
        VersionText.Text = $"OD.EditMediaInfo {UpdateService.CurrentVersion.ToString(3)}";
    }

    internal Task OpenFileAsync(string path) => model.OpenFileAsync(path);

    /// <summary>Signals an available update without opening a modal dialog at startup.</summary>
    internal void ShowUpdateAvailability(UpdateInfo update)
    {
        pendingUpdate = update;
        var version = update.RemoteVersion.Revision == 0 ? update.RemoteVersion.ToString(3) : update.RemoteVersion.ToString();
        UpdateNoticeText.Text = $"OD.EditMediaInfo {version} is available.";
        UpdateNotice.Visibility = Visibility.Visible;
        CheckForUpdatesItem.Header = $"_Update available ({update.RemoteVersion})…";
    }

    /// <summary>
    /// Synchronous answer to the library's shutdown consultation. Unsaved changes refuse the
    /// update instead of forcing a close, so the installed EXE and the downloaded file stay intact.
    /// </summary>
    internal bool CanCloseForUpdate()
    {
        if (model.IsBusy)
            return false;

        if (model.PendingCount == 0)
            return true;

        MessageBox.Show(
            this,
            "Save or revert your pending changes before installing the update.",
            "Unsaved changes",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return false;
    }

    /// <summary>Approves the real close after the library returned ReadyToExit.</summary>
    internal void ApproveCloseForUpdate() => closeApproved = true;

    private void OnOpenManual(object sender, RoutedEventArgs e)
    {
        try
        {
            ManualService.Open(ManualService.Extract());
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or Win32Exception)
        {
            MessageBox.Show(this, ex.Message, "User manual", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void OnCheckForUpdates(object sender, RoutedEventArgs e)
    {
        if (!CheckForUpdatesItem.IsEnabled)
            return;

        CheckForUpdatesItem.IsEnabled = false;
        UpdateNoticeButton.IsEnabled = false;
        try
        {
            var updater = UpdateService.CreateUpdater();
            var update = pendingUpdate;

            if (update is null)
            {
                var result = await updater.CheckAsync(force: true);

                if (result.Status == CheckStatus.Failed)
                {
                    MessageBox.Show(
                        this,
                        result.Diagnostic?.Message ?? "The update check failed.",
                        "Update check",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (result.Status != CheckStatus.UpdateAvailable || result.Update is null)
                {
                    MessageBox.Show(
                        this,
                        $"You are running the latest version ({UpdateService.CurrentVersion}).",
                        "Update check",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                update = result.Update;
                ShowUpdateAvailability(update);
            }

            var window = new UpdateWindow(updater, update) { Owner = this };
            window.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Update check", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            CheckForUpdatesItem.IsEnabled = true;
            UpdateNoticeButton.IsEnabled = true;
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = !model.IsBusy && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 }
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files)
            await OpenFileAsync(files[0]);
    }

    private void OnGridDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGrid grid && e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(grid, source) is DataGridRow &&
            model.EditFieldCommand.CanExecute(null))
            model.EditFieldCommand.Execute(null);
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (closeApproved || (!model.IsBusy && !confirmingClose && model.PendingCount == 0))
            return;

        e.Cancel = true;
        if (model.IsBusy || confirmingClose)
            return;

        confirmingClose = true;
        model.IsBusy = true;
        try
        {
            closeApproved = await model.ConfirmLeaveAsync();
        }
        finally
        {
            model.IsBusy = false;
            confirmingClose = false;
        }
        if (closeApproved)
            _ = Dispatcher.InvokeAsync(Close);
    }

    protected override void OnClosed(EventArgs e)
    {
        model.Dispose();
        base.OnClosed(e);
    }
}
