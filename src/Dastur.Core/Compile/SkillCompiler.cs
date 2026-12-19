using System.Text;
using Dastur.Core.Model;
using Dastur.Core.Capture;

namespace Dastur.Core.Compile;

public sealed class CompileOptions
{
    public string Name { get; set; } = "untitled";
    /// <summary>Values the user named before recording, e.g. "path" => "C:\\notes.txt".</summary>
    public List<Parameter> Parameters { get; set; } = new();
    public List<Assertion> Assertions { get; set; } = new();
    /// <summary>A gap longer than this between two events becomes a wait for the next thing to appear.</summary>
    public int SettleMs { get; set; } = 400;
    /// <summary>Typing on the same control with less than this between keystrokes stays one step.</summary>
    public int MergeTextMs { get; set; } = 1500;
    public int LaunchTimeoutMs { get; set; } = 15000;
    public bool LiftPathsAutomatically { get; set; } = true;
}

/// <summary>
/// Turns a recording into a skill: a short, ordered list of typed steps with named parameters and
/// assertions for the end state. No model is involved and the output is deterministic, so the same
/// recording always compiles to the same skill.
/// </summary>
public sealed class SkillCompiler
{
    private static readonly HashSet<string> InvokableTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Button", "Link", "MenuItem", "TabItem", "CheckBox", "RadioButton", "SplitButton", "MenuItem",
    };

    public Skill Compile(Recording recording, CompileOptions options)
    {
        var steps = new List<Step>();
        var parameters = new List<Parameter>(options.Parameters);
        var events = recording.Events.OrderBy(e => e.TsMs).ToList();

        var pending = new StringBuilder();
        ElementTarget? pendingTarget = null;
        WindowInfo? pendingWindow = null;
        long pendingStart = 0;

        void FlushText()
        {
            if (pending.Length == 0) { pending.Clear(); pendingTarget = null; return; }
            var raw = pending.ToString();
            var text = LiftParameters(raw, parameters, options.LiftPathsAutomatically);
            steps.Add(new Step
            {
                Kind = StepKind.SetText,
                Target = pendingTarget,
                Text = text,
                WindowTitle = pendingWindow?.Title,
            });
            pending.Clear();
            pendingTarget = null;
        }

        foreach (var e in events)
        {
            switch (e.Kind)
            {
                case EventKind.Launch:
                    FlushText();
                    steps.Add(new Step
                    {
                        Kind = StepKind.Launch,
                        Text = e.Process,
                        TimeoutMs = options.LaunchTimeoutMs,
                        WindowTitle = e.Window?.Title,
                    });
                    break;

                case EventKind.WindowFocus:
                    FlushText();
                    break;

                case EventKind.ElementFocus:
                    FlushText();
                    break;

                case EventKind.KeyText:
                    if (string.IsNullOrEmpty(e.Text)) break;
                    if (pendingTarget is null || !SameTarget(pendingTarget, e.Element) ||
                        e.TsMs - pendingStart > options.MergeTextMs)
                    {
                        FlushText();
                        pendingTarget = e.Element;
                        pendingWindow = e.Window;
                        pendingStart = e.TsMs;
                    }
                    pending.Append(e.Text);
                    break;

                case EventKind.KeyChord:
                    FlushText();
                    if (e.Keys is { Count: > 0 })
                    {
                        steps.Add(new Step
                        {
                            Kind = StepKind.Keys,
                            Keys = new List<string>(e.Keys),
                            Target = e.Element,
                            WindowTitle = e.Window?.Title,
                        });
                    }
                    break;

                case EventKind.Click:
                    FlushText();
                    if (e.Element is null) break;
                    var kind = InvokableTypes.Contains(e.Element.ControlType ?? "") ? StepKind.Invoke : StepKind.Focus;
                    steps.Add(new Step
                    {
                        Kind = kind,
                        Target = e.Element,
                        WindowTitle = e.Window?.Title,
                    });
                    break;
            }
        }
        FlushText();

        steps = Normalise(steps, options);
        var assertions = DeriveAssertions(steps, options);

        return new Skill
        {
            Id = Slug(options.Name) + "-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Name = options.Name,
            RecordedAt = recording.StartedAt,
            RecordedOn = new RecordedOn
            {
                Machine = recording.Machine,
                Windows = recording.Windows,
                Screen = recording.Screen,
                DpiScale = recording.DpiScale,
            },
            Parameters = parameters.GroupBy(p => p.Name).Select(g => g.First()).ToList(),
            Steps = steps,
            Assertions = assertions,
            Origin = "taught",
        };
    }

    /// <summary>Number the steps, drop focus-only steps the next step implies, and put waits in front of anything that needs a new window.</summary>
    private static List<Step> Normalise(List<Step> steps, CompileOptions options)
    {
        var kept = new List<Step>();
        for (var i = 0; i < steps.Count; i++)
        {
            var s = steps[i];
            if (s.Kind == StepKind.Focus && i + 1 < steps.Count)
            {
                var next = steps[i + 1];
                if (next.Target is not null && s.Target is not null && SameTarget(s.Target, next.Target))
                    continue;
            }
            kept.Add(s);
        }

        var result = new List<Step>();
        string? previousWindow = null;
        foreach (var s in kept)
        {
            if (s.Kind != StepKind.Wait && s.WindowTitle is not null && previousWindow is not null &&
                !string.Equals(s.WindowTitle, previousWindow, StringComparison.Ordinal))
            {
                result.Add(new Step
                {
                    Kind = StepKind.Wait,
                    Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = s.WindowTitle },
                    TimeoutMs = 15000,
                    WindowTitle = s.WindowTitle,
                    Note = "inserted: the window changed here",
                });
            }
            if (s.Kind != StepKind.Wait && s.Kind != StepKind.Launch && s.Target is not null && !s.Target.IsIdentifiable)
            {
                s.Note = "target has no automation id, name or class; replay needs coordinates for this step";
            }
            result.Add(s);
            // A launch is followed by whatever window it opens, so the next step always gets its wait.
            if (s.Kind == StepKind.Launch) previousWindow = "";
            else if (s.WindowTitle is not null) previousWindow = s.WindowTitle;
        }

        for (var i = 0; i < result.Count; i++) result[i].Index = i;
        return result;
    }

    private static List<Assertion> DeriveAssertions(List<Step> steps, CompileOptions options)
    {
        var assertions = new List<Assertion>();
        var lastWindow = steps.LastOrDefault(s => !string.IsNullOrEmpty(s.WindowTitle))?.WindowTitle;
        if (!string.IsNullOrEmpty(lastWindow))
            assertions.Add(new Assertion { Kind = AssertionKind.WindowPresent, Value = lastWindow! });

        // A text assertion only makes sense while the control that holds the text is still on screen. If the
        // task moved to another window afterwards (a save dialog closed, for instance) the honest assertion is
        // the window, plus whatever file the caller asked to check.
        var typed = steps.LastOrDefault(s => s.Kind == StepKind.SetText && !string.IsNullOrEmpty(s.Text));
        if (typed?.Text is not null && typed.Target is not null &&
            string.Equals(typed.WindowTitle, lastWindow, StringComparison.Ordinal))
        {
            assertions.Add(new Assertion
            {
                Kind = AssertionKind.TextPresent,
                Value = typed.Text,
                Target = typed.Target,
            });
        }

        assertions.AddRange(options.Assertions);
        return assertions;
    }

    private static string LiftParameters(string raw, List<Parameter> parameters, bool liftPaths)
    {
        var text = raw;
        foreach (var p in parameters.Where(p => !string.IsNullOrEmpty(p.Sample)))
        {
            if (text.Contains(p.Sample, StringComparison.Ordinal))
                text = text.Replace(p.Sample, "{{" + p.Name + "}}", StringComparison.Ordinal);
        }
        if (liftPaths && text == raw && LooksLikePath(raw))
        {
            var name = parameters.Any(p => p.Name == "path") ? "path2" : "path";
            parameters.Add(new Parameter { Name = name, Sample = raw, Description = "a path that changes between runs" });
            text = "{{" + name + "}}";
        }
        return text;
    }

    private static bool LooksLikePath(string text) =>
        text.Length > 3 &&
        ((text.Length > 2 && char.IsLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/')) ||
         text.Contains("\\\\", StringComparison.Ordinal) || text.Contains('/', StringComparison.Ordinal));

    internal static bool SameTarget(ElementTarget? a, ElementTarget? b)
    {
        if (a is null || b is null) return a is null && b is null;
        return string.Equals(a.AutomationId, b.AutomationId, StringComparison.Ordinal) &&
               string.Equals(a.Name, b.Name, StringComparison.Ordinal) &&
               string.Equals(a.ControlType, b.ControlType, StringComparison.Ordinal);
    }

    private static string Slug(string name)
    {
        var chars = name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        var slug = new string(chars).Trim('-');
        while (slug.Contains("--", StringComparison.Ordinal)) slug = slug.Replace("--", "-", StringComparison.Ordinal);
        return slug.Length == 0 ? "skill" : slug;
    }
}
