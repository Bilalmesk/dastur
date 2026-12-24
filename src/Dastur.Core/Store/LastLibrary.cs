namespace Dastur.Core.Store;

/// <summary>
/// The library folder this program last opened, kept in the program's own folder in the user's profile - not inside the
/// library and not beside it, so a library that moves leaves it where it is and it never travels into somebody's skills
/// folder.
///
/// It is here for one sentence: a library with no settings file of its own looks exactly like a first run, and a person
/// who has moved their library has a model set up that the window is about to say is not there. The path is a fact the
/// program wrote down itself, not a guess about where a folder usually is, and nothing is ever copied or searched for.
/// </summary>
public static class LastLibrary
{
    /// <summary>Beside the program's own data, independent of any library.</summary>
    public static string PathFor()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(profile)) profile = Environment.CurrentDirectory;
        return Path.Combine(profile, "Dastur", "last-library.txt");
    }

    /// <summary>The path that was written down last time, or null when this is the first run on this machine.</summary>
    public static string? Read()
    {
        try
        {
            var path = PathFor();
            if (!File.Exists(path)) return null;
            var said = File.ReadAllText(path).Trim();
            return said.Length == 0 ? null : said;
        }
        catch
        {
            return null;
        }
    }

    public static void Write(string? libraryRoot)
    {
        if (string.IsNullOrWhiteSpace(libraryRoot)) return;
        try
        {
            var path = PathForForWrite();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            AtomicFile.Write(path, Path.GetFullPath(libraryRoot));
        }
        catch
        {
            // Nothing about opening a library should fail because the program could not write one line about it.
        }
    }

    private static string PathForForWrite() => PathFor();

    /// <summary>Whether two library paths are the same folder, compared the way the system compares them.</summary>
    public static bool Same(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        try
        {
            return string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        }
        catch
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
