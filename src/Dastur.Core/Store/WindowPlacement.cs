using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dastur.Core.Store;

/// <summary>
/// Where the window was and how big it was, kept beside the skills so it opens where the person left it.
///
/// The window used to be 1440x900 in the middle of the screen every time, which on a 1366x768 laptop is wider and
/// taller than the screen: a desktop program that does not fit the screen it is on, and forgets where it was, reads as a
/// web page in a box rather than a program.
/// </summary>
public sealed class WindowPlacement
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
    };

    public const int PreferredWidth = 1440;
    public const int PreferredHeight = 900;
    public const int PreferredMinWidth = 1040;
    public const int PreferredMinHeight = 680;
    /// <summary>Room left around the window so it does not sit on the edges of the screen.</summary>
    public const int Margin = 60;

    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool Maximized { get; set; }

    public bool HasSize => Width > 0 && Height > 0;

    /// <summary>Beside the skills folder, like the model settings, and never inside it: every .json in there is a skill.</summary>
    public static string PathFor(string libraryRoot)
    {
        var root = (libraryRoot ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var parent = Path.GetDirectoryName(root);
        return Path.Combine(string.IsNullOrEmpty(parent) ? root : parent, "window.json");
    }

    public static WindowPlacement Load(string? libraryRoot)
    {
        if (string.IsNullOrWhiteSpace(libraryRoot)) return new WindowPlacement();
        try
        {
            var path = PathFor(libraryRoot);
            if (!File.Exists(path)) return new WindowPlacement();
            return JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(path), Options) ?? new WindowPlacement();
        }
        catch
        {
            return new WindowPlacement();
        }
    }

    /// <summary>
    /// Remembers the window's place - but only when there is something of the person's to remember. A place that was
    /// never read from this library and never changed by them is the size the window opened at, which is worked out from
    /// the screen every time; writing it beside a library that has just moved puts a default where their own settings
    /// used to be, and the old file stays where it was. Returns whether anything was written.
    /// </summary>
    public bool Remember(string? libraryRoot, bool loaded, bool touched)
    {
        if (!loaded && !touched) return false;
        Save(libraryRoot);
        return true;
    }

    public void Save(string? libraryRoot)
    {
        if (string.IsNullOrWhiteSpace(libraryRoot)) return;
        try
        {
            var path = PathFor(libraryRoot);
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            AtomicFile.Write(path, JsonSerializer.Serialize(this, Options));
        }
        catch
        {
            // A window that cannot remember where it was is not a reason to fail to close.
        }
    }

    /// <summary>
    /// The size this window opens at on a screen this big: the size it would like, or the screen minus room at the
    /// edges, whichever is smaller, in the middle of the screen.
    /// </summary>
    public static WindowPlacement ForScreen(int screenX, int screenY, int screenWidth, int screenHeight)
    {
        var width = Math.Min(PreferredWidth, Math.Max(640, screenWidth - Margin));
        var height = Math.Min(PreferredHeight, Math.Max(480, screenHeight - Margin));
        return new WindowPlacement
        {
            X = screenX + Math.Max(0, (screenWidth - width) / 2),
            Y = screenY + Math.Max(0, (screenHeight - height) / 2),
            Width = width,
            Height = height,
        };
    }

    /// <summary>The smallest this window may be dragged, which also has to fit the screen it is on.</summary>
    public static (int Width, int Height) MinimumFor(int screenWidth, int screenHeight) =>
        (Math.Min(PreferredMinWidth, Math.Max(640, screenWidth - Margin)),
         Math.Min(PreferredMinHeight, Math.Max(480, screenHeight - Margin)));

    /// <summary>
    /// Whether enough of this placement is on a screen to be usable. A window restored onto a monitor that has since
    /// been unplugged is a window nobody can reach, and a title bar above the top of the screen cannot be dragged back.
    /// </summary>
    public static bool IsReachable(WindowPlacement placement, IEnumerable<(int X, int Y, int Width, int Height)> screens)
    {
        if (!placement.HasSize) return false;
        const int visible = 120;
        foreach (var screen in screens)
        {
            var overlapX = Math.Min(placement.X + placement.Width, screen.X + screen.Width) - Math.Max(placement.X, screen.X);
            var overlapY = Math.Min(placement.Y + placement.Height, screen.Y + screen.Height) - Math.Max(placement.Y, screen.Y);
            if (overlapX >= visible && overlapY >= 40) return true;
        }
        return false;
    }
}
