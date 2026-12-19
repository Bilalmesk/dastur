using System.Diagnostics;
using Dastur.Core.Replay;

namespace Dastur.Windows;

public sealed class WinDesktop : IDesktop
{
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
