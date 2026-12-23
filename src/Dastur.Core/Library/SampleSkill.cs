using Dastur.Core.Model;

namespace Dastur.Core.Library;

/// <summary>The editor control that was actually found on this machine, described the way a step finds it.</summary>
public sealed record SampleEditor(string Process, string ControlType, string? Name, string? AutomationId, string? ClassName = null);

/// <summary>
/// The first skill a person sees, written for the Notepad that is on their machine rather than the one this repository
/// was developed on. Windows 11's Notepad calls its editor a Document with automation id 15; the classic one calls it
/// an Edit with no automation id at all. A sample that cannot run is worse than an empty shelf, because it is the
/// first thing a person presses and the first thing that would tell them the app does not work.
/// </summary>
public static class SampleSkill
{
    public const string Id = "notepad-note";
    public const string Name = "notepad note";
    public const string Process = "notepad";

    /// <summary>The note the sample writes, with the day in it so two runs are visibly two runs.</summary>
    public const string Note = "Note for {{today}}";

    /// <summary>
    /// The same note and the same name on a machine that speaks Arabic. The first card is the first thing a person
    /// reads, and "notepad note" with "Note for 2026-12-23" typed into Notepad is an English program with an Arabic
    /// menu bar. The id does not change with the language: a skill is the same skill whichever language the window it
    /// was written in is, and everything that looks the sample up does it by id.
    /// </summary>
    public static string NameIn(string? language) => IsArabic(language) ? "مذكرة في المفكرة" : Name;

    public static string NoteIn(string? language) => IsArabic(language) ? "ملاحظة بتاريخ {{today}}" : Note;

    private static bool IsArabic(string? language) =>
        string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase);

    public static Skill For(SampleEditor editor, DateTimeOffset now, string? language = null)
    {
        var target = new ElementTarget
        {
            Process = editor.Process,
            ControlType = editor.ControlType,
            Name = editor.Name,
            AutomationId = editor.AutomationId,
            ClassName = editor.ClassName,
        };

        return new Skill
        {
            Id = Id,
            Name = NameIn(language),
            RecordedAt = now,
            RecordedOn = new RecordedOn { Machine = "this PC", Windows = Environment.OSVersion.VersionString, DpiScale = 1 },
            Parameters =
            {
                new Parameter { Name = "today", Sample = now.ToString("yyyy-MM-dd"), Description = "the date the note is written for" },
            },
            Steps =
            {
                new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe", TimeoutMs = 15000 },
                // The process rather than a window title: the title is the document's name and changes with the
                // Notepad that is installed, while "notepad" is true of all of them.
                new Step
                {
                    Index = 1,
                    Kind = StepKind.Wait,
                    Wait = new WaitFor { Kind = WaitKind.WindowPresent, Value = Process },
                    WindowTitle = Process,
                    TimeoutMs = 15000,
                },
                new Step { Index = 2, Kind = StepKind.SetText, Target = target, Text = NoteIn(language), WindowTitle = Process, TimeoutMs = 5000 },
            },
            // No ctrl+s: saving opens a Save As dialog, which is a window the skill did not expect and the first thing a
            // person would see it leave on their screen. The first card shows what the app does - it types the note -
            // and leaves the file for them to save.
            Assertions =
            {
                new Assertion { Kind = AssertionKind.ProcessRunning, Value = Process },
                new Assertion { Kind = AssertionKind.TextPresent, Value = NoteIn(language), Target = target },
            },
        };
    }
}
