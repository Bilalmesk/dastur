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
    public int LaunchTimeoutMs { get; set; } = 15000;
    public bool LiftPathsAutomatically { get; set; } = true;
    /// <summary>What the person asked for, in their words, when a model worked the task out. Used to write a slot's prompt.</summary>
    public string? Goal { get; set; }
}

/// <summary>
/// Turns a recording into a skill: a short, ordered list of typed steps with named parameters and
/// assertions for the end state. No model is involved and the output is deterministic, so the same
/// recording always compiles to the same skill.
/// </summary>
public sealed class SkillCompiler
{
    /// <summary>
    /// Compiles the same task recorded more than once. Two runs are what tells a step that is always the same
    /// apart from a value that has to be written fresh each time: a typed value that came out different on the
    /// second run, and is not a path or a number, becomes a slot.
    /// </summary>
    public Skill Compile(IReadOnlyList<Recording> runs, CompileOptions options)
    {
        if (runs.Count == 0) throw new ArgumentException("nothing was recorded", nameof(runs));

        var skill = Compile(runs[0], options);
        if (runs.Count == 1) return skill;

        for (var i = 1; i < runs.Count; i++)
            ClassifyAgainst(Compile(runs[i], options), skill, options);

        return skill;
    }

    /// <summary>
    /// Marks the steps whose words changed between two runs of the same task as generative, and writes down what
    /// has to be asked for: the prompt, the shape of the answer, and the facts the run already knows.
    /// </summary>
    private static void ClassifyAgainst(Skill other, Skill skill, CompileOptions options)
    {
        foreach (var step in skill.Steps)
        {
            if (step.Kind != StepKind.SetText || step.Text is null || step.Text.Contains("{{")) continue;

            var twin = other.Steps.FirstOrDefault(s => s.Kind == StepKind.SetText && SameControl(s.Target, step.Target));
            if (twin?.Text is null || twin.Text == step.Text) continue;
            if (LooksLikeAValueAPersonSupplies(step.Text, twin.Text)) continue;

            var field = step.Target?.Name ?? "the field";
            var parameter = new Parameter
            {
                Name = UniqueName(skill, SlugOf(field)),
                Kind = ParameterKind.Slot,
                Sample = step.Text,
                Description = $"what to put in \"{field}\"",
                Prompt = $"Write what goes in \"{field}\" for the task \"{options.Name}\"" +
                         (string.IsNullOrWhiteSpace(options.Goal)
                             ? "."
                             : $", which the person described as: {options.Goal}."),
                Shape = "plain text, ready to type",
                Inputs = skill.Parameters.Where(p => !p.IsSlot).Select(p => $"{p.Name} = {p.Sample}").ToList(),
            };

            skill.Parameters.Add(parameter);
            step.Text = "{{" + parameter.Name + "}}";

            // The end state was recorded with the first run's words. It has to follow the slot, or the run would
            // verify last week's text against this week's.
            foreach (var assertion in skill.Assertions.Where(a => a.Value == parameter.Sample))
                assertion.Value = "{{" + parameter.Name + "}}";
        }
    }

    /// <summary>
    /// Turns a control's absolute position into a position inside its window, which is the part that survives the
    /// window being moved. Without the window's rectangle there is nothing to subtract, so nothing is invented.
    /// </summary>
    private static ElementTarget? Anchored(ElementTarget? element, WindowInfo? window)
    {
        if (element?.LastBounds is not { } control || window?.Bounds is not { } frame) return element;
        element.AnchorX = control.X - frame.X;
        element.AnchorY = control.Y - frame.Y;
        return element;
    }

    private static bool SameControl(ElementTarget? a, ElementTarget? b)
    {
        if (a is null || b is null) return false;
        if (!string.Equals(a.ControlType, b.ControlType, StringComparison.OrdinalIgnoreCase)) return false;
        if (!string.IsNullOrEmpty(a.AutomationId) && !string.IsNullOrEmpty(b.AutomationId))
            return string.Equals(a.AutomationId, b.AutomationId, StringComparison.Ordinal);
        return !string.IsNullOrEmpty(a.Name) && string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A path, a number or a couple of characters is something a person supplies for a run, not something worth
    /// asking a model to write. Everything else that changed between two runs is a slot.
    /// </summary>
    private static bool LooksLikeAValueAPersonSupplies(string first, string second)
    {
        static bool PathLike(string v) =>
            v.Contains('\\') || v.Contains('/') || (v.Length > 1 && v[1] == ':') || v.Contains(".exe", StringComparison.OrdinalIgnoreCase);

        static bool NumberLike(string v) => v.Trim().Length > 0 && v.Trim().All(c => char.IsDigit(c) || c is '.' or ',' or '-' or ' ');

        if (PathLike(first) || PathLike(second)) return true;
        if (NumberLike(first) && NumberLike(second)) return true;
        return first.Trim().Length <= 3 && second.Trim().Length <= 3;
    }

    private static string SlugOf(string name)
    {
        var slug = new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return string.IsNullOrEmpty(slug) ? "value" : slug;
    }

    private static string UniqueName(Skill skill, string name)
    {
        var taken = skill.Parameters.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!taken.Contains(name)) return name;
        for (var n = 2; ; n++)
            if (!taken.Contains($"{name}{n}")) return $"{name}{n}";
    }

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
                Target = Anchored(pendingTarget, pendingWindow),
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

                // A focus event is not a change of place on its own. The hook reports the window coming forward, and
                // the field being focused again, while a person is still typing into that same field; flushing here
                // split one sentence into three steps on the runner. Typing into a different control already ends the
                // run through the element check below, which is the only thing that matters: where the keys go.
                case EventKind.WindowFocus:
                case EventKind.ElementFocus:
                    break;

                case EventKind.KeyText:
                    if (string.IsNullOrEmpty(e.Text)) break;
                    // One run of typing into one field is one step, however slowly the person types. A time limit here
                    // split a sentence into three steps on a slow machine, and each step sets the field's whole value:
                    // replaying it left only the tail of the sentence in the field. What ends a run is something else
                    // happening - a click, a focus, a chord, a new window - not the clock.
                    if (pendingTarget is null || !SameTarget(pendingTarget, e.Element))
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
                            Target = Anchored(e.Element, e.Window),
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
                        Target = Anchored(e.Element, e.Window),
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
                ScreenWidth = recording.ScreenWidth,
                ScreenHeight = recording.ScreenHeight,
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
                // The same fact as a token, so the window can say it in the window's language.
                s.NoteCode = "no-identity";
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
