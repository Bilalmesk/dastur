namespace Dastur.Core.Store;

/// <summary>
/// Where a fault that nobody caught is written down.
///
/// A desktop program that throws on its own thread either takes the window with it or keeps going as if nothing
/// happened, and either way the person has nothing to show anyone afterwards. This is one file in the library,
/// <c>dastur.log</c>, appended with the time, what was being done and the exception - so a bug report has something in it
/// beyond "it stopped".
///
/// Two rules: writing the log never throws (a program that dies while reporting a fault is worse than the fault), and the
/// file does not grow forever - it is rotated to <c>dastur.log.old</c> when it passes a quarter of a megabyte, which is
/// thousands of entries and still small enough to attach to a message.
/// </summary>
public static class CrashLog
{
    public const string FileName = "dastur.log";
    public const string OldFileName = "dastur.log.old";
    public const long MaxBytes = 256 * 1024;

    public static string PathFor(string libraryRoot) => Path.Combine(libraryRoot, FileName);

    /// <summary>Writes one entry, and returns whether it landed. It never throws.</summary>
    public static bool Write(string libraryRoot, string what, Exception? error, DateTimeOffset? at = null)
    {
        try
        {
            var path = PathFor(libraryRoot);
            Directory.CreateDirectory(libraryRoot);
            if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
            {
                var old = Path.Combine(libraryRoot, OldFileName);
                try { if (File.Exists(old)) File.Delete(old); } catch { }
                try { File.Move(path, old); } catch { }
            }

            var when = (at ?? DateTimeOffset.Now).ToString("yyyy-MM-dd HH:mm:ss");
            var line = new System.Text.StringBuilder();
            line.Append(when).Append("  ").Append(what.Length > 0 ? what : "a fault").AppendLine();
            if (error is not null)
            {
                line.Append("  ").Append(error.GetType().Name).Append(": ").AppendLine(error.Message);
                // The stack, indented, because that is the part somebody reads first.
                foreach (var row in (error.StackTrace ?? "").Split('\n'))
                    if (row.Trim().Length > 0) line.Append("    ").AppendLine(row.Trim());
                if (error.InnerException is { } inner)
                    line.Append("  caused by ").Append(inner.GetType().Name).Append(": ").AppendLine(inner.Message);
            }

            File.AppendAllText(path, line.ToString());
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>The last entries, newest last, for whoever wants to read them.</summary>
    public static string Read(string libraryRoot)
    {
        try
        {
            var path = PathFor(libraryRoot);
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }
        catch
        {
            return "";
        }
    }
}
