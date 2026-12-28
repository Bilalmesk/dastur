namespace Dastur.Core.Library;

/// <summary>
/// What to say when a write is refused.
///
/// The app knows one thing for certain: the write failed. Windows usually knows why as well - permission refused, the
/// file in another program's hands, the disk full - and those are three different situations with three different next
/// steps for the person, so the sentence says which one Windows named.
///
/// The old sentence named all three at once ("it may be open in another program, read-only, or full"), which reads as
/// knowledge the app does not have: it cannot tell them apart, so listing them is a guess wearing a list's clothes.
/// When Windows names none of them the sentence says only what happened. A cause the app cannot distinguish does not
/// belong in it.
/// </summary>
public static class SaveFailure
{
    /// <summary>Windows refused the write: the folder's permissions, or a read-only file.</summary>
    public const string Denied = "save-denied";

    /// <summary>Another program has the file open, so the write could not take it.</summary>
    public const string InUse = "save-inuse";

    /// <summary>There was no room for the write.</summary>
    public const string Full = "save-full";

    /// <summary>Something else, or nothing Windows will name: say only that it could not be saved.</summary>
    public const string Unknown = "save-failed";

    private const int SharingViolation = 32;   // ERROR_SHARING_VIOLATION
    private const int LockViolation = 33;      // ERROR_LOCK_VIOLATION
    private const int HandleDiskFull = 39;     // ERROR_HANDLE_DISK_FULL
    private const int DiskFull = 112;          // ERROR_DISK_FULL

    public static string Code(Exception ex) => ex switch
    {
        UnauthorizedAccessException => Denied,
        IOException io => (io.HResult & 0xFFFF) switch
        {
            SharingViolation or LockViolation => InUse,
            HandleDiskFull or DiskFull => Full,
            _ => Unknown,
        },
        _ => Unknown,
    };
}
