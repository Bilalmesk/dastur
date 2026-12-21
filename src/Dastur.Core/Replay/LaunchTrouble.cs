using System.ComponentModel;
using System.IO;

namespace Dastur.Core.Replay;

/// <summary>
/// Turns "could not start it" into a sentence a person can act on.
///
/// The exception's own words are the operating system's: "The system cannot find the file specified", or an HRESULT.
/// Someone whose skill was written against a program that has since been renamed or uninstalled needs to be told that
/// the program is not there, not what the loader said.
/// </summary>
public static class LaunchTrouble
{
    public static string Explain(string program, Exception ex)
    {
        var name = Program(program);
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is FileNotFoundException or DirectoryNotFoundException)
                return $"{name} is not on this machine, so it could not be started";
            if (e is Win32Exception { NativeErrorCode: 2 or 3 })
                return $"{name} is not on this machine, so it could not be started";
            if (e is Win32Exception { NativeErrorCode: 5 })
                return $"{name} is on this machine but Windows would not let it start";
        }
        return $"{name} could not be started";
    }

    /// <summary>A program as a person writes it: no extension, no path.</summary>
    public static string Program(string? process)
    {
        if (string.IsNullOrWhiteSpace(process)) return "it";
        var name = process.Trim();
        var slash = name.LastIndexOfAny(new[] { '\\', '/' });
        if (slash >= 0 && slash < name.Length - 1) name = name[(slash + 1)..];
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return name;
    }
}
