using System.IO;
using System.Runtime.InteropServices;

namespace OD.EditMediaInfo.Gui;

/// <summary>
/// Named-mutex companion for the graphical application. The normal startup acquires the mutex
/// after the auxiliary update-mode check; a second normal launch activates the existing window
/// instead of starting a second editor. The auxiliary mode never reaches this code.
/// </summary>
internal static class SingleInstance
{
    private const int SwRestore = 9;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    internal static void ActivateExistingWindow()
    {
        try
        {
            var handle = FindWindow(null, "OD.EditMediaInfo");
            if (handle == IntPtr.Zero)
                return;

            ShowWindow(handle, SwRestore);
            SetForegroundWindow(handle);
        }
        catch
        {
            // Activation is best effort; the second instance still exits.
        }
        finally
        {
            LogActivation();
        }
    }

    /// <summary>
    /// Leaves a one-line trace so a human gate can prove that the auxiliary process never took
    /// the single-instance path. Diagnostic only; failures are ignored.
    /// </summary>
    private static void LogActivation()
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "odmedia-single-instance.log");
            File.AppendAllText(
                path,
                $"{DateTimeOffset.Now:O} second instance activated the existing window{Environment.NewLine}");
        }
        catch
        {
            // Diagnostic only.
        }
    }
}
