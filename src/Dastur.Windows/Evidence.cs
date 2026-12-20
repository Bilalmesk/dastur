using System.Drawing;
using System.Drawing.Imaging;
using Dastur.Core.Healing;
using Dastur.Core.History;
using Dastur.Core.Model;
using Dastur.Core.Replay;

namespace Dastur.Windows;

/// <summary>The whole virtual screen as PNG, for a healing request or for the run history.</summary>
public sealed class ScreenCapture : IScreenSource
{
    public byte[]? Capture()
    {
        try
        {
            var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
            if (bounds.Width <= 0 || bounds.Height <= 0) return null;

            using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }

            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
        catch
        {
            // A capture is evidence, not the task: never fail a run because the screen could not be read.
            return null;
        }
    }
}

/// <summary>
/// Writes what a run did where a person can find it: one screenshot per step under runs/&lt;run&gt;/, and one
/// line in the skill's history. A run that was healed is written as healed.
/// </summary>
public sealed class LibraryRecorder : IRunRecorder, IDisposable
{
    private readonly SkillHistory _history;
    private readonly string _runsRoot;
    private readonly DateTimeOffset _startedAt;
    private readonly string _runId;
    private readonly Dictionary<int, string> _evidence = new();
    private readonly List<HealRecord> _healing = new();
    private readonly string _trigger;
    private readonly Func<bool> _writeWhen;

    public LibraryRecorder(SkillHistory history, string runsRoot, DateTimeOffset? startedAt = null, string trigger = "manual",
        Func<bool>? writeWhen = null)
    {
        _trigger = trigger;
        _writeWhen = writeWhen ?? (() => true);
        _history = history;
        _runsRoot = runsRoot;
        _startedAt = startedAt ?? DateTimeOffset.UtcNow;
        _runId = $"{_startedAt:yyyyMMddTHHmmss}-{Guid.NewGuid().ToString("N")[..6]}";
    }

    public string RunId => _runId;
    public IReadOnlyDictionary<int, string> Evidence => _evidence;

    public void OnStep(Step step, StepOutcome outcome, byte[]? screenshotPng)
    {
        if (screenshotPng is not { Length: > 0 }) return;
        try
        {
            var dir = Path.Combine(_runsRoot, _runId);
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"step-{outcome.Index:00}.png");
            File.WriteAllBytes(path, screenshotPng);
            _evidence[outcome.Index] = path;
        }
        catch
        {
            // Evidence that cannot be written must not break the run; the history still records the step.
        }
    }

    public void OnHealing(HealRecord record) => _healing.Add(record);

    public void OnFinished(Skill skill, RunResult result)
    {
        // A run the app has already given up on was recorded when it was given up on. Writing it again when the
        // abandoned thread finally comes back would read as a second run that nobody started.
        if (!_writeWhen()) return;
        _history.Append(skill, result, _startedAt, Environment.MachineName, _evidence, _runId, _trigger);
    }

    public void Dispose() { }
}
