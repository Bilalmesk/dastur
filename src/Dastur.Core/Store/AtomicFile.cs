namespace Dastur.Core.Store;

/// <summary>
/// Writes a file so that the file is either the old one or the new one, never half of either.
///
/// <c>File.WriteAllText</c> opens the file, empties it, and then writes. A machine that loses power, a disk that fills, a
/// process killed by a task manager - any of those in the moment between the emptying and the writing leaves a file with
/// nothing in it, and a skill is the person's own work: the card is gone, and the only copy is the file that just became
/// empty. The same write to a temporary file and one rename makes that impossible, because a rename either happened or
/// did not.
/// </summary>
public static class AtomicFile
{
    /// <summary>The temporary file a write goes through. Visible in a directory listing, so it says what it is.</summary>
    public const string Suffix = ".writing";

    /// <summary>
    /// One write at a time to one path in this process. Every write of a path goes through the same temporary file, so
    /// two of them at once do not merely race for the last rename: the loser's rename finds a temporary file the winner
    /// has already moved away, and throws. Found by eight threads changing one library at once - the fault looked like a
    /// lost hotkey and was in fact an exception on a path nobody had written a test for.
    ///
    /// This covers threads in one program. Two programs writing the same path is covered where it matters by the
    /// library's own lock; the narrow case of two programs writing one skill file at the same instant is still open and
    /// is written down in STATUS rather than pretended away.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> Gates =
        new(StringComparer.OrdinalIgnoreCase);

    public static void Write(string path, string contents)
    {
        var full = Path.GetFullPath(path);
        lock (Gates.GetOrAdd(full, _ => new object()))
            WriteHolding(full, contents);
    }

    /// <summary>
    /// The name the temporary file had until this was fixed: one per path, shared by every writer of that path. Only the
    /// checks set it, to see the fault the unique name prevents.
    /// </summary>
    private static bool SharedTempForTheCheck =>
        string.Equals(Environment.GetEnvironmentVariable("DASTUR_ATOMIC_TEMP"), "fixed", StringComparison.OrdinalIgnoreCase);

    /// <summary>How long to wait between writing the temporary file and renaming it, for the check. Zero everywhere else.</summary>
    private static int HoldMilliseconds =>
        int.TryParse(Environment.GetEnvironmentVariable("DASTUR_ATOMIC_HOLD_MS"), out var ms) && ms > 0
            ? Math.Min(ms, 10_000)
            : 0;

    private static void WriteHolding(string full, string contents)
    {
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        // One temporary file per write. It was one per path, shared by every writer of that path, so two programs saving
        // the same skill at the same instant did not merely race for the last rename: the second one's bytes went into
        // the first one's temporary file, the first renamed it into place - writing the second program's content - and
        // the second's rename then found nothing and threw. One save silently became the other's work, and the program
        // that lost it got an exception on top.
        var temp = SharedTempForTheCheck
            ? full + Suffix
            : full + "." + Environment.ProcessId + "-" + Guid.NewGuid().ToString("n")[..8] + Suffix;
        try
        {
            File.WriteAllText(temp, contents);
            // Onto the disk before the rename: a rename that lands while the bytes are still only in the operating
            // system's cache is a file that exists and is empty after a power cut, which is the fault this is for.
            using (var stream = new FileStream(temp, FileMode.Append, FileAccess.Write, FileShare.None))
                stream.Flush(flushToDisk: true);
            var hold = HoldMilliseconds;
            if (hold > 0) Thread.Sleep(hold);
            File.Move(temp, full, overwrite: true);
        }
        catch
        {
            // A half-written temporary file is not the file anybody reads; leaving it behind would fill the folder with
            // them, and the old file is untouched either way.
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            throw;
        }
    }

    /// <summary>
    /// The same write, and the version it replaces kept beside it as a backup. For the files that hold something a
    /// person would have to redo by hand - a hotkey, a schedule - so a file that cannot be read is not a loss.
    /// </summary>
    public static void WriteKeepingBackup(string path, string contents, string backupPath)
    {
        if (File.Exists(path))
        {
            // Only a file that parses is worth keeping: copying a corrupt file over the last good backup would turn one
            // bad file into no good ones.
            try
            {
                var existing = File.ReadAllText(path);
                if (!string.IsNullOrWhiteSpace(existing)) AtomicFile.Write(backupPath, existing);
            }
            catch { }
        }
        Write(path, contents);
    }
}
