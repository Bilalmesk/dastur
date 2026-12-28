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
