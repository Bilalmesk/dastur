using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dastur.Core.Store;

/// <summary>
/// The model a person typed into the window, kept next to their skills.
///
/// It lives in the library rather than in the environment because a person who installed an .exe cannot set an
/// environment variable, and it holds an address and a name and nothing else: a key belongs in the environment, where
/// it can be kept out of a file that gets backed up and mailed around.
/// </summary>
public sealed class ModelSettings
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
    };

    /// <summary>The address of a server that speaks the OpenAI chat shape, such as Ollama's own.</summary>
    public string Endpoint { get; set; } = "";

    /// <summary>The name of the model on that server.</summary>
    public string Model { get; set; } = "";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Model);

    /// <summary>
    /// Which language the window is in, "en" or "ar". It lives here because a person chooses it once and expects it to
    /// stay chosen - and because the tray, which is not the window, has to speak the same language.
    /// </summary>
    public string Language { get; set; } = "";

    /// <summary>
    /// Whether the app watches what a person does, so it can offer to keep a task they repeat. Off unless someone turns
    /// it on: nothing watches a person by default, and what it writes is a suggestion in their own folder and nothing
    /// else. A watch that is on because it was never switched off is the one thing this feature must not be.
    /// </summary>
    public bool Observe { get; set; }

    /// <summary>
    /// Whether a run keeps a picture of every step. Off unless someone asks: a capture costs a moment per step, and a
    /// run that is measured against a bar should not be paying for evidence nobody asked for. When it is on, the panel
    /// offers the picture of the step a person is looking at, and the run's own record says where it is.
    /// </summary>
    public bool Evidence { get; set; }

    /// <summary>
    /// Beside the skills folder, never inside it. The library lists every .json in its own folder as a skill, so a
    /// settings file kept there appeared on the shelf as a skill with no name and no steps, and pressing its key ran
    /// nothing. Found by the installer check, not by reading the code.
    /// </summary>
    /// <summary>
    /// Which language the window speaks: what was asked for on the command line, then what the person chose, then the
    /// language of the machine.
    ///
    /// The last of those was missing, and it is the one that matters for an Arabic-first program: a fresh install on an
    /// Arabic copy of Windows opened in English and stayed there until somebody found the switch in the corner. The
    /// person's own choice still wins and is remembered; this only decides what happens before they have made one.
    /// </summary>
    public static string ResolveLanguage(string? asked, string? chosen, string? machine)
    {
        if (asked is "ar" or "en") return asked;
        if (chosen is "ar" or "en") return chosen;
        return string.Equals((machine ?? "").Trim(), "ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
    }

    public static string PathFor(string libraryRoot)
    {
        var root = (libraryRoot ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var parent = Path.GetDirectoryName(root);
        return Path.Combine(string.IsNullOrEmpty(parent) ? root : parent, "settings.json");
    }

    public static ModelSettings Load(string? libraryRoot)
    {
        if (string.IsNullOrWhiteSpace(libraryRoot)) return new ModelSettings();
        try
        {
            var path = PathFor(libraryRoot);
            if (!File.Exists(path)) return new ModelSettings();
            return JsonSerializer.Deserialize<ModelSettings>(File.ReadAllText(path), Options) ?? new ModelSettings();
        }
        catch
        {
            // A settings file that cannot be read is not a reason to refuse to start: it is a reason to ask again.
            return new ModelSettings();
        }
    }

    public void Save(string libraryRoot)
    {
        Directory.CreateDirectory(libraryRoot);
        Endpoint = Normalize(Endpoint);
        Model = Model.Trim();
        File.WriteAllText(PathFor(libraryRoot), JsonSerializer.Serialize(this, Options));
    }

    /// <summary>
    /// "localhost:11434" is what a person types for Ollama, and an address without a scheme is not a guess about the
    /// path: it is the same address with the one part that was left out put back.
    /// </summary>
    public static string Normalize(string endpoint)
    {
        var trimmed = (endpoint ?? "").Trim();
        if (trimmed.Length == 0) return "";
        if (trimmed.Contains("://", StringComparison.Ordinal)) return trimmed.TrimEnd('/');
        return "http://" + trimmed.TrimEnd('/');
    }
}
