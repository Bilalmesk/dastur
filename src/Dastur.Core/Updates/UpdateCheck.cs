using System.Text.Json;

namespace Dastur.Core.Updates;

/// <summary>What a release file says: which version exists, and where a person gets it.</summary>
public sealed record Release(string Version, string Download, string Notes = "");

/// <summary>
/// Whether a newer Dastur exists.
///
/// The app asks one plain file in the repository and compares it with the version it is running. There is no service, no
/// identifier and no telemetry in it: the request carries nothing about the person or the machine, and a machine that
/// never answers anything about itself can still use it. What it does carry - the IP that asks - is what any web request
/// carries, and that is the whole of it.
///
/// The comparison is deliberately quiet. A file that cannot be read, a version that is not a version, or a version that
/// is the same or older all mean one thing: say nothing. A program that nags about an update it cannot describe is worse
/// than a program that stays quiet.
/// </summary>
public static class UpdateCheck
{
    /// <summary>
    /// The release file. A file in the repository rather than an API, because it needs no token, no rate limit and no
    /// release process to be true - and because it can be edited by hand on the day there is something to say.
    /// </summary>
    public const string DefaultUrl = "https://raw.githubusercontent.com/Bilalmesk/dastur/main/latest.json";

    /// <summary>Reads a release file, or nothing when it is not one.</summary>
    public static Release? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var version = Text(doc.RootElement, "version");
            if (version.Length == 0) return null;
            var download = Text(doc.RootElement, "download");
            var notes = Text(doc.RootElement, "notes");
            return new Release(version, download, notes);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether <paramref name="latest"/> is newer than <paramref name="current"/>. Both have to be versions: "0.2.0"
    /// against "0.1.0" is newer, "0.1.0" against "0.1.0" is not, and anything either of them cannot parse is not newer
    /// either - a file with a typo in it must not be able to make the window say an update exists.
    /// </summary>
    public static bool IsNewer(string? latest, string? current)
    {
        if (!TryVersion(latest, out var newer) || !TryVersion(current, out var running)) return false;
        return newer > running;
    }

    /// <summary>A version as three numbers, from "0.2.0", "v0.2.0" or "0.2.0.1".</summary>
    public static bool TryVersion(string? text, out Version version)
    {
        version = new Version(0, 0);
        var trimmed = (text ?? "").Trim().TrimStart('v', 'V');
        if (trimmed.Length == 0) return false;
        // A version with a build suffix ("0.2.0-beta") is read as far as the numbers: the person deciding whether to
        // update cares about the numbers, and a suffix must not make the whole file unreadable.
        var cut = trimmed.IndexOfAny(new[] { '-', '+' });
        if (cut > 0) trimmed = trimmed[..cut];
        if (!Version.TryParse(trimmed, out var parsed)) return false;
        version = parsed;
        return true;
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? (value.GetString() ?? "").Trim()
            : "";
}
