using System.Diagnostics;
using Dastur.Core.Library;
using Dastur.Core.Targeting;
using Dastur.Core.Model;
using Dastur.Core.Store;

namespace Dastur.Windows;

/// <summary>
/// Writes the first skill a person sees, using the editor control that is actually on this machine.
///
/// The repository's sample is written from a Windows 11 Notepad, and the classic one has a different editor control
/// entirely. Rather than ship a skill that fails on half the machines it lands on, this opens Notepad, reads what its
/// editor is called here, writes the skill from that, and closes the Notepad it opened.
/// </summary>
public static class SampleSeeder
{
    /// <summary>
    /// Writes the sample into a library if it has no skills yet. Returns what it did, in a sentence, whether or not it
    /// wrote anything: a caller that seeds silently cannot tell a machine without Notepad from one where it worked.
    /// </summary>
    public static (bool Wrote, string Said) Seed(SkillLibrary library, bool overwrite = false, TimeSpan? budget = null,
        string? language = null)
    {
        if (!overwrite && library.List().Count > 0)
            return (false, "the shelf already has a skill, so nothing was added");

        Process? opened = null;
        try
        {
            opened = Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Minimized });
        }
        catch (Exception ex)
        {
            return (false, $"Notepad could not be started, so the sample was not written: {ex.Message}");
        }

        try
        {
            using var resolver = new UiaResolver();
            var editor = FindEditor(resolver, budget ?? TimeSpan.FromSeconds(20));
            if (editor is null)
                return (false, "no editor control could be found in Notepad, so the sample was not written");

            // The window's language, so the first card a person reads is in it.
            var skill = SampleSkill.For(editor, DateTimeOffset.Now, language);
            var problems = SkillStore.Validate(skill);
            if (problems.Count > 0)
                return (false, "the sample this machine would need cannot verify itself: " + string.Join("; ", problems));

            library.Save(skill);
            return (true, $"wrote \"{skill.Name}\" for the {editor.ControlType} this Notepad has" +
                          (string.IsNullOrEmpty(editor.AutomationId) ? " (no automation id)" : $" (#{editor.AutomationId})"));
        }
        finally
        {
            try { if (opened is { HasExited: false }) opened.Kill(); } catch { }
        }
    }

    /// <summary>The editor Notepad has here: the new one's Document, or the classic one's Edit.</summary>
    private static SampleEditor? FindEditor(UiaResolver resolver, TimeSpan budget)
    {
        // The window has to exist before its controls do, and a cold Notepad on a slow machine takes seconds.
        var deadline = DateTime.UtcNow + budget;
        while (DateTime.UtcNow < deadline)
        {
            foreach (var controlType in new[] { "Document", "Edit" })
            {
                var want = new ElementTarget { Process = SampleSkill.Process, ControlType = controlType };
                IReadOnlyList<FoundElement> found;
                try { found = resolver.Find(want); }
                catch { found = Array.Empty<FoundElement>(); }

                var match = found.FirstOrDefault(f => f.Target.IsIdentifiable);
                if (match is not null)
                    return new SampleEditor(
                        SampleSkill.Process,
                        match.Target.ControlType ?? controlType,
                        match.Target.Name,
                        match.Target.AutomationId,
                        match.Target.ClassName);
            }
            Thread.Sleep(500);
        }
        return null;
    }
}
