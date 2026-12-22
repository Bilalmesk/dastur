using System.Runtime.InteropServices;

namespace Dastur.App;

/// <summary>
/// The shortcut in the person's own Startup folder, which is what "start with Windows" means for a program installed
/// per user: no registry, no administrator, and something a person can see and delete with Windows' own tools.
///
/// The installer writes it, and this reads and moves it, because a switch inside the app that cannot change the thing
/// the installer did would be a switch that lies.
/// </summary>
internal static class StartupLink
{
    private static string Path => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Dastur.lnk");

    public static bool IsOn()
    {
        try { return File.Exists(Path); } catch { return false; }
    }

    /// <summary>Turns it on or off, and says whether the state now matches what was asked for.</summary>
    public static bool Set(bool on)
    {
        try
        {
            if (!on)
            {
                if (File.Exists(Path)) File.Delete(Path);
                return !File.Exists(Path);
            }

            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return false;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);

            // WScript.Shell is how a shortcut is written without shipping an installer library. If it is not there,
            // nothing is claimed: the item goes back to how it was.
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) return false;
            object? shell = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                if (shell is null) return false;
                dynamic wsh = shell;
                dynamic link = wsh.CreateShortcut(Path);
                link.TargetPath = exe;
                link.WorkingDirectory = System.IO.Path.GetDirectoryName(exe) ?? "";
                link.Description = "Dastur";
                link.Save();
            }
            finally
            {
                if (shell is not null && Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell);
            }

            return File.Exists(Path);
        }
        catch
        {
            return false;
        }
    }
}
