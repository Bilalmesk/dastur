using System.Text.Json;
using System.Text.Json.Serialization;
using Dastur.Core.Capture;

namespace Dastur.Core.Store;

/// <summary>
/// Recordings on disk, so the same task can be recorded twice and compared. That comparison is what tells a step
/// that is always the same apart from a value that has to be written fresh each time.
/// </summary>
public static class RecordingStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static void Save(Recording recording, string path)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(recording, Options));
    }

    public static Recording Load(string path) =>
        JsonSerializer.Deserialize<Recording>(File.ReadAllText(path), Options)
        ?? throw new InvalidDataException($"the recording at {path} is empty");
}
