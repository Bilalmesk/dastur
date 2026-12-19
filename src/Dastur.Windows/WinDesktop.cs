using System.Diagnostics;
using Dastur.Core.Replay;

namespace Dastur.Windows;

public sealed class WinDesktop : IDesktop
{
    /// <summary>The screen the app is drawing on, read the same way a recording reads it.</summary>
    public Dastur.Core.Policy.ScreenInfo Screen
    {
        get
        {
            var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
            return new Dastur.Core.Policy.ScreenInfo(bounds.Width, bounds.Height, ScriptedRecorder.DpiOf());
        }
    }

    public void Launch(string process)
    {
        var psi = new ProcessStartInfo(process) { UseShellExecute = true };
        var started = Process.Start(psi);
        if (started is null) throw new InvalidOperationException($"could not start {process}");
    }

    public bool FileExists(string path) => File.Exists(Environment.ExpandEnvironmentVariables(path));

    public bool ProcessRunning(string process) =>
        Process.GetProcessesByName(Path.GetFileNameWithoutExtension(process)).Length > 0;

    public string MachineName => Environment.MachineName;

    public string WindowsVersion => Environment.OSVersion.VersionString;
}
