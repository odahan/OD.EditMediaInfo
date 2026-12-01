using OD.GitHubUpdater;
using Updater = OD.GitHubUpdater.GitHubUpdater;

namespace OD.EditMediaInfo.Gui;

/// <summary>Single configuration point for the GitHub update check of the graphical application.</summary>
internal static class UpdateService
{
    internal const string AssetName = "odmedia-gui.exe";

    internal static Version CurrentVersion =>
        typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0, 0, 0);

    internal static Updater CreateUpdater() => new(new UpdateOptions
    {
        Owner = "odahan",
        Repository = "OD.EditMediaInfo",
        AssetName = AssetName,
        CurrentVersion = CurrentVersion,
        CheckInterval = TimeSpan.FromDays(7),
    });
}
