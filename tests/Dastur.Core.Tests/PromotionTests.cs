using Dastur.Core.Ask;
using Dastur.Core.Capture;
using Dastur.Core.Learning;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The last step of the loop: work a model figured out once becomes a skill by itself. These tests hold the rule
/// that promotion is not a reward for trying - only a finished run whose skill can check itself is kept.
/// </summary>
public class PromotionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dastur-promotion-" + Guid.NewGuid().ToString("n")[..8]);

    private SkillLibrary Library() => new(_root);

    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, true); } catch { /* a leftover temp directory is not a test failure */ }
    }

    private static WindowInfo Window() => new() { Process = "app", Title = "Note" };

    private static Recording Worked(string text = "hello from a model") => new()
    {
        Machine = "test-machine",
        Windows = "test",
        StartedAt = DateTimeOffset.UtcNow,
        Events =
        {
            new RecordedEvent { TsMs = 0, Kind = EventKind.WindowFocus, Window = Window() },
            new RecordedEvent { TsMs = 10, Kind = EventKind.KeyText, Element = Build.Edit("Body"), Text = text, Window = Window() },
            new RecordedEvent { TsMs = 20, Kind = EventKind.Click, Element = Build.Button("Save note"), Window = Window() },
        },
    };

    private static AskResult Finished(Recording recording) => new()
    {
        Status = AskStatus.Done,
        Recording = recording,
        Message = "the note is saved",
    };

    private const string Goal = "Put the words \"hello from a model\" into the body field and save it";

    [Fact]
    public void A_finished_run_is_kept_on_the_shelf_by_itself()
    {
        var library = Library();

        var promotion = SkillPromoter.Promote(Finished(Worked()), Goal, library);

        Assert.True(promotion.Promoted, promotion.Reason);
        var kept = Assert.Single(library.List());
        Assert.Equal("asked", kept.Origin);
        Assert.Equal(Goal, kept.Asked);
        // The whole clause, because it fits: "and save it" is the half that says what the task does.
        Assert.Equal("Put your text into the body field and save it", kept.Name);
        Assert.NotEmpty(kept.Steps);
        Assert.NotEmpty(kept.Assertions);
        Assert.Contains("hello from a model", kept.Steps.Where(s => s.Kind == StepKind.SetText).Select(s => s.Text));
    }

    [Fact]
    public void A_run_that_did_not_finish_is_never_kept()
    {
        var library = Library();
        var lost = new AskResult { Status = AskStatus.Lost, Recording = Worked(), Message = "I could not find the field" };

        var promotion = SkillPromoter.Promote(lost, Goal, library);

        Assert.False(promotion.Promoted);
        Assert.Contains("did not finish", promotion.Reason);
        // The token the window says it with: an Arabic window has a sentence for this code, and printing this layer's
        // English at a person reading Arabic is the fault the codes exist to stop.
        Assert.Equal("promotion-unfinished", promotion.ReasonCode);
        Assert.Empty(library.List());
    }

    [Fact]
    public void A_run_that_waits_for_the_person_is_not_kept_yet()
    {
        var library = Library();
        var waiting = new AskResult { Status = AskStatus.NeedsApproval, Recording = Worked(), Message = "this needs you" };

        var promotion = SkillPromoter.Promote(waiting, Goal, library);

        Assert.False(promotion.Promoted);
        Assert.Empty(library.List());
    }

    [Fact]
    public void A_run_with_nothing_to_replay_is_refused_with_its_own_code()
    {
        var library = Library();

        // A run that finished and recorded nothing: there is nothing to turn into a skill, and the window says which
        // of the reasons this is rather than printing the engine's English.
        var promotion = SkillPromoter.Promote(new AskResult { Status = AskStatus.Done, Recording = null }, Goal, library);

        Assert.False(promotion.Promoted);
        Assert.Equal("promotion-nothing-replayed", promotion.ReasonCode);
        Assert.Empty(library.List());
    }

    [Fact]
    public void What_cannot_check_itself_is_refused_with_the_reason()
    {
        var library = Library();

        // A run that only clicked something, with no window recorded and nothing typed, compiles to a skill with
        // no assertion at all: replaying it could not tell success from a blank screen.
        var blind = new Recording
        {
            Machine = "test-machine",
            StartedAt = DateTimeOffset.UtcNow,
            Events = { new RecordedEvent { TsMs = 0, Kind = EventKind.Click, Element = Build.Button("Save note") } },
        };

        var promotion = SkillPromoter.Promote(Finished(blind), Goal, library);

        Assert.False(promotion.Promoted);
        Assert.Contains("cannot check itself", promotion.Reason);
        Assert.Equal("promotion-cannot-check", promotion.ReasonCode);
        // The faults themselves are kept apart from the sentence: they are the run's account of what it did, and the
        // window shows them beside its own sentence rather than inside it.
        Assert.NotEmpty(promotion.Problems);
        Assert.Empty(library.List());
    }

    [Fact]
    public void Two_tasks_that_start_the_same_way_get_their_own_slots()
    {
        var library = Library();

        var first = SkillPromoter.Promote(Finished(Worked("one")), Goal, library);
        var second = SkillPromoter.Promote(Finished(Worked("two")), Goal, library);

        Assert.True(first.Promoted, first.Reason);
        Assert.True(second.Promoted, second.Reason);
        Assert.NotEqual(first.Skill!.Name, second.Skill!.Name);
        Assert.Equal(2, library.List().Count);
    }

    [Fact]
    public void A_name_given_by_the_person_wins_over_the_goal()
    {
        var library = Library();

        var promotion = SkillPromoter.Promote(Finished(Worked()), Goal, library, "Save the weekly note");

        Assert.True(promotion.Promoted, promotion.Reason);
        Assert.Equal("Save the weekly note", Assert.Single(library.List()).Name);
    }

    [Fact]
    public void A_name_from_a_goal_is_short_readable_and_never_empty()
    {
        Assert.Equal("Save a note", SkillPromoter.NameFor("save a note", Array.Empty<Skill>()));
        Assert.Equal("Open a tab", SkillPromoter.NameFor("open a tab, click \"Brave\"!", Array.Empty<Skill>()));
        Assert.Equal("A task I asked for", SkillPromoter.NameFor("   ", Array.Empty<Skill>()));
        Assert.True(SkillPromoter.NameFor(new string('a', 200), Array.Empty<Skill>()).Length <= SkillPromoter.MaxNameLength);
    }

    [Fact]
    public void A_name_reads_as_a_phrase_and_stops_at_the_first_clause()
    {
        var goal = "Put the words \"hello from a model\" into the body field, then click Save note. " +
                   "When it has worked, the status line under the button says it saved.";
        Assert.Equal("Put your text into the body field", SkillPromoter.NameFor(goal, Array.Empty<Skill>()));

        // The same ask written in one breath, with no comma to cut on: the whole clause fits in a name, and the button
        // it presses is part of it. Cutting at eight words kept the field and dropped "press Save note".
        Assert.Equal("Put your text into the body field and press Save note",
            SkillPromoter.NameFor("put the words \"hello from the window\" into the body field and press Save note - " +
                                  "you will know it worked when the status line says it saved", Array.Empty<Skill>()));

        // A name never ends on an article or a preposition, which is how "into the" happened.
        Assert.Equal("Save the file", SkillPromoter.NameFor("save the file to the", Array.Empty<Skill>()));
        Assert.Equal("Open a tab", SkillPromoter.NameFor("open a tab; then type into the body", Array.Empty<Skill>()));
        Assert.Equal("Write a note", SkillPromoter.NameFor("write a note", Array.Empty<Skill>()));
        Assert.Equal("Click Save", SkillPromoter.NameFor("click \"Save\"", Array.Empty<Skill>()));
    }

    [Fact]
    public void Two_tasks_that_start_the_same_way_do_not_overwrite_each_other()
    {
        var first = new Skill { Name = "Save a note" };
        Assert.Equal("Save a note (2)", SkillPromoter.NameFor("save a note", new[] { first }));
    }

    [Fact]
    public void A_skill_keeps_the_note_of_what_was_left_out_of_it()
    {
        var library = Library();
        var finished = Finished(Worked());
        finished.Provenance.Add("2 step(s) were left out of this skill because the app refused them: click Save note");

        var promotion = SkillPromoter.Promote(finished, Goal, library);

        Assert.True(promotion.Promoted, promotion.Reason);
        var kept = Assert.Single(library.List());
        var note = Assert.Single(kept.Provenance);
        Assert.Contains("left out of this skill", note);
    }
}
