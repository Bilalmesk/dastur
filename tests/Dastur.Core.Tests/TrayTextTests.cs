using System.Linq;
using Dastur.Core.Notify;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The sentences Windows draws for us. They appear over whatever the person was doing and they are gone in seconds, so
/// the headline has to say which skill it is about: "a timetable" with no subject is the one line they cannot act on.
/// </summary>
public class TrayTextTests
{
    [Fact]
    public void The_headline_names_the_skill_when_there_is_one()
    {
        var title = TrayText.TimetableTitle(arabic: false, new[] { "Send the report" });
        Assert.Contains("Send the report", title);
    }

    [Fact]
    public void The_headline_counts_them_when_there_are_several()
    {
        var title = TrayText.TimetableTitle(arabic: false, new[] { "Send the report", "Tidy the folder" });
        Assert.Contains("2", title);
        Assert.DoesNotContain("Send the report", title);
    }

    [Fact]
    public void With_no_name_it_still_says_what_happened()
    {
        var title = TrayText.TimetableTitle(arabic: false, Array.Empty<string>());
        Assert.Contains("could not be put back", title);
    }

    [Fact]
    public void A_blank_name_is_not_a_name()
    {
        var title = TrayText.TimetableTitle(arabic: false, new[] { "  " });
        Assert.DoesNotContain("«", title);
        Assert.Contains("could not be put back", title);
    }
}

/// <summary>
/// The standing rule for everything the tray draws, in both languages:
///
/// - English keeps the engine's sentence, because an English reader wants the detail and a bug report should be quotable.
/// - Arabic says what the person can do, and the window carries the rest. An Arabic reader gets an instruction, not a
///   diagnosis in translation.
///
/// The fault this guards is "English text reaching an Arabic window", and the tray was simply where it surfaced first -
/// the timetable notification was announcing '"whenever it feels like it" is not a schedule this can read' under an
/// Arabic headline. A guard scoped to the one place a bug was found catches only that bug, so this covers every sentence
/// the class can emit, and fails when a new one is added without a case.
/// </summary>
public class TrayArabicTests
{
    private static readonly string ArabicName = "إرسال التقرير";

    private static readonly (string What, string Text)[] Sentences =
    {
        ("still running, title", TrayText.StillRunningTitle(true)),
        ("still running, body", TrayText.StillRunningBody(true)),
        ("timetable, title with one name", TrayText.TimetableTitle(true, new[] { ArabicName })),
        ("timetable, title with several", TrayText.TimetableTitle(true, new[] { ArabicName, "تنظيف المجلد" })),
        ("timetable, title with no name", TrayText.TimetableTitle(true, Array.Empty<string>())),
        ("timetable, body for one", TrayText.TimetableBody(true, 1, "the engine's English detail")),
        ("timetable, body for several", TrayText.TimetableBody(true, 2, "the engine's English detail")),
        ("a run that failed, title", TrayText.RunFailedTitle(true)),
        ("a run that failed on its schedule", TrayText.RunFailed(ArabicName, "schedule", true)),
        ("a run that failed on its key", TrayText.RunFailed(ArabicName, "hotkey", true)),
        ("a run that failed when it was run", TrayText.RunFailed(ArabicName, "", true)),
    };

    [Fact]
    public void No_arabic_sentence_the_tray_draws_carries_english()
    {
        foreach (var (what, text) in Sentences)
        {
            var latin = System.Text.RegularExpressions.Regex.Matches(text, "[A-Za-z]{3,}")
                .Select(m => m.Value).Distinct().ToArray();
            Assert.True(latin.Length == 0, $"{what} carries English ({string.Join(",", latin)}): {text}");
        }
    }

    [Fact]
    public void Every_public_sentence_the_tray_can_draw_has_a_case_above()
    {
        var covered = new[]
        {
            nameof(TrayText.StillRunningTitle), nameof(TrayText.StillRunningBody),
            nameof(TrayText.TimetableTitle), nameof(TrayText.TimetableBody),
            nameof(TrayText.RunFailedTitle), nameof(TrayText.RunFailed),
        }.OrderBy(x => x, StringComparer.Ordinal).ToArray();

        var actual = typeof(TrayText).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(m => m.ReturnType == typeof(string))
            .Select(m => m.Name).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(actual, covered);
    }
}
