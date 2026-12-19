using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// A skill is two kinds of step in one list: the spine, which is the same every run and needs no model, and the
/// slots, which have to be written fresh. These tests hold the line that matters: a slot is found from evidence
/// (the same task came out different), it is filled by whoever can write it, and a run with no one to write it
/// stops before it touches anything instead of typing last week's words.
/// </summary>
public class SlotTests
{
    private static WindowInfo Window() => new() { Process = "app", Title = "Note" };

    private static Recording Run(string text) => new()
    {
        Machine = "test-machine",
        StartedAt = DateTimeOffset.UtcNow,
        Events =
        {
            new RecordedEvent { TsMs = 0, Kind = EventKind.WindowFocus, Window = Window() },
            new RecordedEvent { TsMs = 10, Kind = EventKind.KeyText, Element = Build.Edit("Body", "body"), Text = text, Window = Window() },
            new RecordedEvent { TsMs = 20, Kind = EventKind.Click, Element = Build.Button("Save note", "save"), Window = Window() },
        },
    };

    private static CompileOptions Options() => new()
    {
        Name = "write a note",
        Goal = "write a short note about the day",
    };

    private static Skill Twice(string first, string second) =>
        new SkillCompiler().Compile(new[] { Run(first), Run(second) }, Options());

    private sealed class Filler : ISlotFiller
    {
        private readonly string? _value;
        public List<SlotRequest> Requests { get; } = new();

        public Filler(string? value) => _value = value;

        public SlotFill Fill(SlotRequest request)
        {
            Requests.Add(request);
            return _value is null
                ? new SlotFill(null, "the model said nothing useful", "stub-model")
                : new SlotFill(_value, null, "stub-model");
        }
    }

    private static (ReplayEngine Engine, FakeResolver Resolver) Rig(Skill skill)
    {
        var resolver = new FakeResolver();
        resolver.Windows.Add("Note");
        resolver.Elements.Add(Build.Edit("Body", "body"));
        resolver.Elements.Add(Build.Button("Save note", "save"));
        return (new ReplayEngine(resolver, new FakeInput(), new FakeDesktop(), new FakeClock()), resolver);
    }

    [Fact]
    public void A_value_that_came_out_different_on_a_second_run_becomes_a_slot()
    {
        var skill = Twice("the first thing I wrote", "something else entirely");

        var slot = Assert.Single(skill.Parameters.Where(p => p.IsSlot));
        Assert.Equal("body", slot.Name);
        Assert.Equal(ParameterKind.Slot, slot.Kind);
        Assert.Contains("Body", slot.Prompt);
        Assert.Contains("write a short note about the day", slot.Prompt);
        Assert.False(string.IsNullOrWhiteSpace(slot.Shape));
        Assert.Equal("the first thing I wrote", slot.Sample);

        var typed = Assert.Single(skill.Steps.Where(s => s.Kind == StepKind.SetText));
        Assert.Equal("{{body}}", typed.Text);

        // The end state follows the slot, or the run would check this run's words against last run's.
        Assert.Contains(skill.Assertions, a => a.Value == "{{body}}");
        Assert.DoesNotContain(skill.Assertions, a => a.Value == "the first thing I wrote");
    }

    [Fact]
    public void The_same_words_twice_stay_deterministic()
    {
        var skill = Twice("the very same note", "the very same note");

        Assert.DoesNotContain(skill.Parameters, p => p.IsSlot);
        Assert.Equal("the very same note", Assert.Single(skill.Steps.Where(s => s.Kind == StepKind.SetText)).Text);
    }

    [Fact]
    public void A_path_that_changed_is_a_value_the_person_supplies_not_a_slot()
    {
        var skill = Twice(@"C:\notes\monday.txt", @"D:\other\tuesday.txt");

        Assert.DoesNotContain(skill.Parameters, p => p.IsSlot);
        Assert.Contains(skill.Parameters, p => p.Name == "path");
    }

    [Fact]
    public void A_run_with_no_model_stops_at_the_slot_and_says_what_it_needs()
    {
        var skill = Twice("the first thing I wrote", "something else entirely");
        var (engine, resolver) = Rig(skill);

        var result = engine.Run(skill);

        Assert.False(result.Verified);
        Assert.Empty(result.Steps);
        Assert.Empty(resolver.Values);
        Assert.Empty(resolver.Invoked);
        Assert.Contains("needs a written answer for \"body\"", result.Reason);
        Assert.Contains("No model is configured", result.Reason);
        Assert.Contains("Body", result.Reason);
    }

    [Fact]
    public void A_model_fills_the_slot_and_the_run_verifies()
    {
        var skill = Twice("the first thing I wrote", "something else entirely");
        var (engine, resolver) = Rig(skill);
        var filler = new Filler("Today went well and the evening was quiet.");

        var result = engine.Run(skill, null, new RunOptions { SlotFiller = filler });

        Assert.True(result.Verified, result.Reason);
        Assert.Equal("Today went well and the evening was quiet.", resolver.Values["Body"]);
        Assert.Equal("Save note", Assert.Single(resolver.Invoked));
        Assert.Contains(result.SlotsFilled, s => s.Contains("written by stub-model"));
        Assert.Contains(result.SlotsFilled, s => s.Contains("Today went well"));
        Assert.Single(filler.Requests);
    }

    [Fact]
    public void A_value_given_for_this_run_wins_over_the_model()
    {
        var skill = Twice("the first thing I wrote", "something else entirely");
        var (engine, resolver) = Rig(skill);
        var filler = new Filler("the model's words");

        var result = engine.Run(skill, new Dictionary<string, string> { ["body"] = "my own words" },
            new RunOptions { SlotFiller = filler });

        Assert.True(result.Verified, result.Reason);
        Assert.Equal("my own words", resolver.Values["Body"]);
        Assert.Empty(filler.Requests);
        Assert.Contains(result.SlotsFilled, s => s.Contains("given for this run"));
    }

    [Fact]
    public void A_slot_a_person_pinned_needs_no_model_at_all()
    {
        var skill = Twice("the first thing I wrote", "something else entirely");
        var slot = skill.Parameters.First(p => p.IsSlot);
        slot.Sample = "the words I chose to keep";
        slot.Pinned = true;

        var (engine, resolver) = Rig(skill);
        var result = engine.Run(skill);

        Assert.True(result.Verified, result.Reason);
        Assert.Equal("the words I chose to keep", resolver.Values["Body"]);
    }

    [Fact]
    public void A_model_that_writes_nothing_stops_the_run_with_its_reason()
    {
        var skill = Twice("the first thing I wrote", "something else entirely");
        var (engine, resolver) = Rig(skill);

        var result = engine.Run(skill, null, new RunOptions { SlotFiller = new Filler(null) });

        Assert.False(result.Verified);
        Assert.Empty(resolver.Values);
        Assert.Contains("could not be written", result.Reason);
        Assert.Contains("the model said nothing useful", result.Reason);
    }
}
