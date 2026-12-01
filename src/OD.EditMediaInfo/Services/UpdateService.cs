using OD.GitHubUpdater;
using Updater = OD.GitHubUpdater.GitHubUpdater;

namespace OD.EditMediaInfo.Services;

/// <summary>Single configuration point for the GitHub update check of the command-line application.</summary>
internal static class UpdateService
{
    internal const string AssetName = "odmedia.exe";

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
