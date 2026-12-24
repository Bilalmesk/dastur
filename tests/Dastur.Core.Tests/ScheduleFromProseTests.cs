using Dastur.Core.Input;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A timetable lives in the index as the sentence a person reads on the card ("every day at 09:00"), and the command line
/// reads the short form ("daily 09:00"). Anything that puts a timetable back has to cross that gap - an import onto a
/// machine that has never had the task, where the card would otherwise promise a run that nothing will make.
/// </summary>
public class ScheduleFromProseTests
{
    [Theory]
    [InlineData("daily 09:00")]
    [InlineData("weekly mon,thu 09:15")]
    [InlineData("weekly fri,mon,wed 08:00")]
    [InlineData("every 60")]
    public void A_schedule_reads_itself_back_from_the_sentence_it_shows(string input)
    {
        var spec = ScheduleSpec.Parse(input);
        var prose = spec.Describe();

        var back = ScheduleSpec.FromProse(prose);

        Assert.Equal(spec.Kind, back.Kind);
        Assert.Equal(spec.At, back.At);
        Assert.Equal(spec.EveryMinutes, back.EveryMinutes);
        Assert.Equal(spec.Days, back.Days);
        // And the line a person is told to type says the same thing again.
        Assert.Equal(spec.Kind, ScheduleSpec.Parse(back.ToInput()).Kind);
        Assert.Equal(spec.At, ScheduleSpec.Parse(back.ToInput()).At);
    }

    [Fact]
    public void The_short_form_is_read_too()
    {
        var spec = ScheduleSpec.FromProse("daily 07:30");
        Assert.Equal("daily", spec.Kind);
        Assert.Equal("07:30", spec.At);
    }

    [Fact]
    public void Something_that_is_not_a_schedule_says_so()
    {
        var problem = Assert.Throws<ArgumentException>(() => ScheduleSpec.FromProse("whenever you like"));
        Assert.Contains("is not a schedule this can read", problem.Message);
    }
}
