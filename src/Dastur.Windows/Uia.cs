using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Dastur.Core.Model;
using Dastur.Core.Targeting;

namespace Dastur.Windows;

/// <summary>Shared helpers for turning FlaUI elements into the small, serialisable target the skill stores.</summary>
internal static class Uia
{
    public const int MaxNodes = 3000;

    public static string TypeName(ControlType type) => type.ToString();

    public static ElementTarget ToTarget(AutomationElement element, int depth = 3)
    {
        var t = new ElementTarget
        {
            ControlType = Safe(() => element.Properties.ControlType.ValueOrDefault.ToString()),
            Name = NullIfEmpty(Safe(() => element.Properties.Name.ValueOrDefault)),
            AutomationId = NullIfEmpty(Safe(() => element.Properties.AutomationId.ValueOrDefault)),
            ClassName = NullIfEmpty(Safe(() => element.Properties.ClassName.ValueOrDefault)),
            Process = NullIfEmpty(ProcessName(Safe(() => element.Properties.ProcessId.ValueOrDefault))),
        };

        // What the control says it is for. An icon-only button has no name and still has this, and a person's own
        // toolbar is full of those.
        t.HelpText = NullIfEmpty(Safe(() => element.Properties.HelpText.ValueOrDefault));
        if (string.IsNullOrWhiteSpace(t.HelpText))
            t.HelpText = NullIfEmpty(Safe(() => element.Properties.FullDescription.ValueOrDefault));

        // What the control holds, so a model can tell a field it has already typed into from an empty one.
        t.Value = Safe(() => element.Patterns.Value.PatternOrDefault?.Value.ValueOrDefault);
        if (string.IsNullOrEmpty(t.Value))
            t.Value = Safe(() => element.Patterns.Text.PatternOrDefault?.DocumentRange.GetText(-1));

        var bounds = Safe(() => element.Properties.BoundingRectangle.ValueOrDefault);
        if (bounds.Width > 0 && bounds.Height > 0)
            t.LastBounds = new Bounds { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height };

        var node = element;
        for (var i = 0; i < depth; i++)
        {
            var parent = Safe(() => node.Parent);
            if (parent is null) break;
            t.Path.Add(new Ancestor
            {
                ControlType = Safe(() => parent.Properties.ControlType.ValueOrDefault.ToString()),
                Name = NullIfEmpty(Safe(() => parent.Properties.Name.ValueOrDefault)),
                AutomationId = NullIfEmpty(Safe(() => parent.Properties.AutomationId.ValueOrDefault)),
            });
            node = parent;
        }
        return t;
    }

    public static string ProcessName(int pid)
    {
        try { return Process.GetProcessById(pid).ProcessName; }
        catch { return ""; }
    }

    public static string NullIfEmpty(string? s) => string.IsNullOrEmpty(s) ? null! : s!;

    public static T Safe<T>(Func<T> f)
    {
        try { return f(); }
        catch { return default!; }
    }
}
