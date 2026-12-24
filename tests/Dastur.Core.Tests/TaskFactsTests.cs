using Dastur.Core.Schedules;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// Windows' own task definition, which is the one account of a timetable that does not depend on what language the
/// machine speaks: <c>schtasks</c> translates the field names it prints, and the version of this program that matched
/// on "Last Run Time" quietly stopped reading anything on a machine that said it in French or Arabic. Element names in
/// the definition are fixed, so the facts are read from here and the dates from the scheduler's object model.
///
/// The samples below are the real shape: the scheduler's namespace, the trigger's start boundary in ISO 8601, the
/// command and arguments under Exec, and the days of a weekly trigger as elements of their own.
/// </summary>
public class TaskFactsTests
{
    private const string Daily = """
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Date>2026-12-21T08:41:11.3512857</Date>
    <Author>RUNNER\runneradmin</Author>
  </RegistrationInfo>
  <Triggers>
    <CalendarTrigger>
      <StartBoundary>2026-12-21T09:00:00</StartBoundary>
      <Enabled>true</Enabled>
      <ScheduleByDay>
        <DaysInterval>1</DaysInterval>
      </ScheduleByDay>
    </CalendarTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>LeastPrivilege</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <Enabled>true</Enabled>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>C:\Users\runneradmin\AppData\Local\Programs\Dastur\cli\dastur.exe</Command>
      <Arguments>run "notepad-note" --library "D:\a\_temp\edit-skills" --trigger schedule</Arguments>
    </Exec>
  </Actions>
</Task>
""";

    [Fact]
    public void The_definition_gives_the_start_boundary_the_command_and_the_arguments()
    {
        var facts = TaskFacts.FromDefinition(Daily);

        Assert.True(facts.Found);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 0, 0), facts.StartBoundary);
        Assert.Equal(@"C:\Users\runneradmin\AppData\Local\Programs\Dastur\cli\dastur.exe", facts.Command);
        Assert.Contains("notepad-note", facts.Arguments);
        Assert.True(facts.Enabled);
        Assert.Null(facts.Problem);
    }

    [Fact]
    public void The_library_a_timetable_runs_against_comes_out_of_the_arguments()
    {
        // The reconciliation reads this: a task naming a folder that has moved is repointed, and a task naming a folder
        // that is gone is reported rather than guessed at.
        var facts = TaskFacts.FromDefinition(Daily);
        var arguments = facts.CommandLine;

        Assert.Contains(@"--library ""D:\a\_temp\edit-skills""", arguments);
        Assert.Contains("cli\\dastur.exe", arguments);
    }

    [Fact]
    public void A_weekly_definition_says_which_days()
    {
        var weekly = Daily
            .Replace("<ScheduleByDay>\n        <DaysInterval>1</DaysInterval>\n      </ScheduleByDay>",
                     "<ScheduleByWeek>\n        <DaysOfWeek>\n          <Thursday />\n          <Monday />\n        </DaysOfWeek>\n        <WeeksInterval>1</WeeksInterval>\n      </ScheduleByWeek>")
            .Replace("<StartBoundary>2026-12-21T09:00:00</StartBoundary>", "<StartBoundary>2026-12-21T09:15:00</StartBoundary>");

        var facts = TaskFacts.FromDefinition(weekly);

        Assert.Equal(new[] { "thu", "mon" }, facts.Days.ToArray());
        // In the order a week runs, not the order Windows happened to write them.
        Assert.Equal("Days: MON, THU", TaskFacts.DaysLine(facts.Days));
    }

    [Fact]
    public void A_disabled_timetable_says_so()
    {
        var off = Daily.Replace("<Settings>\n    <Enabled>true</Enabled>", "<Settings>\n    <Enabled>false</Enabled>");
        Assert.False(TaskFacts.FromDefinition(off).Enabled);
    }

    [Fact]
    public void A_definition_that_cannot_be_read_is_a_problem_and_not_a_task_that_never_ran()
    {
        // The two facts are different and only one of them is a reason to tell the person something: a document this
        // program cannot read must not be reported as a timetable with nothing in it.
        var broken = TaskFacts.FromDefinition("<Task><not closed>");
        Assert.False(broken.Found);
        Assert.NotNull(broken.Problem);

        var empty = TaskFacts.FromDefinition("");
        Assert.False(empty.Found);
        Assert.NotNull(empty.Problem);
    }

    [Fact]
    public void A_definition_with_no_command_says_so_rather_than_inventing_one()
    {
        // A task that runs a COM handler instead of a program has no Exec at all.
        var noExec = "<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
                   + "<Actions><ComHandler /></Actions></Task>";

        var facts = TaskFacts.FromDefinition(noExec);

        Assert.True(facts.Found);
        Assert.Null(facts.Command);
        Assert.Equal("", facts.CommandLine);
    }

    [Fact]
    public void The_date_the_scheduler_gives_for_a_task_it_never_ran_is_not_a_run()
    {
        // The object model hands back COM's epoch, 30 December 1899, for a task that has never run.
        Assert.Null(TaskFacts.RanAt(new DateTime(1899, 12, 30)));
        Assert.Null(TaskFacts.RanAt(null));
        Assert.Equal(new DateTime(2026, 12, 24, 9, 0, 0), TaskFacts.RanAt(new DateTime(2026, 12, 24, 9, 0, 0)));
    }
}
