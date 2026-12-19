using Dastur.Core.Capture;
using Dastur.Core.Compile;
using Dastur.Core.Learning;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Xunit;

namespace Dastur.Core.Tests;

public class ProposalTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dastur-proposal-" + Guid.NewGuid().ToString("n")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private static Recording Run(string typed, string app = "notepad")
    {
        var window = new WindowInfo { Process = app, Title = "Untitled - Notepad" };
        var body = new ElementTarget { Process = app, ControlType = "Edit", Name = "Text editor", AutomationId = "15" };
        var save = new ElementTarget { Process = app, ControlType = "Button", Name = "Save", AutomationId = "save" };

        return new Recording
        {
            Machine = "m",
            StartedAt = DateTimeOffset.UnixEpoch,
            Events =
            {
                new RecordedEvent { TsMs = 0, Kind = EventKind.Launch, Process = app + ".exe" },
                new RecordedEvent { TsMs = 10, Kind = EventKind.WindowFocus, Window = window },
                new RecordedEvent { TsMs = 20, Kind = EventKind.KeyText, Element = body, Text = typed, Window = window },
                new RecordedEvent { TsMs = 30, Kind = EventKind.Click, Element = save, Window = window },
            },
        };
    }

    private static RepetitionPattern Pattern(params string[] runs)
    {
        var detector = new RepetitionDetector(minimumRepeats: 3);
        RepetitionPattern? found = null;
        foreach (var run in runs) found = detector.Observe(Run(run)).LastOrDefault() ?? found;
        return found ?? throw new InvalidOperationException("the runs did not repeat");
    }

    [Fact]
    public void A_repeat_becomes_a_real_skill_with_what_changed_lifted_into_a_parameter()
    {
        var proposal = ProposalBuilder.Build(Pattern("invoice 1", "invoice 2", "invoice 3"));

        Assert.Equal(ProposalState.Pending, proposal.State);
        Assert.Equal(3, proposal.Seen);
        Assert.Equal("value1", Assert.Single(proposal.Skill.Parameters).Name);
        Assert.Contains("{{value1}}", proposal.Skill.Steps.Select(s => s.Text));
        Assert.NotEmpty(proposal.Skill.Assertions);
        Assert.Null(proposal.RefinesSkillId);
        Assert.Contains("3 times", proposal.Why);
        Assert.Equal("Save in notepad", proposal.Skill.Name);
    }

    [Fact]
    public void A_suggestion_sits_there_until_the_person_accepts_it()
    {
        var store = new ProposalStore(Path.Combine(_root, "proposals"));
        var library = new SkillLibrary(Path.Combine(_root, "library"));
        var proposal = ProposalBuilder.Build(Pattern("invoice 1", "invoice 2", "invoice 3"));

        store.Save(proposal);
        Assert.Single(store.Pending());
        Assert.Empty(library.List());

        var skill = store.Accept(proposal.Id, library);

        Assert.Equal(proposal.Id, skill.Id);
        Assert.Single(library.List());
        Assert.Empty(store.Pending());
        Assert.Equal(ProposalState.Accepted, store.Load(proposal.Id)!.State);
    }

    [Fact]
    public void Dismissing_it_leaves_the_library_alone_and_does_not_come_back_as_pending()
    {
        var store = new ProposalStore(Path.Combine(_root, "proposals"));
        var library = new SkillLibrary(Path.Combine(_root, "library"));
        var proposal = ProposalBuilder.Build(Pattern("invoice 1", "invoice 2", "invoice 3"));
        store.Save(proposal);

        store.Dismiss(proposal.Id);

        Assert.Empty(store.Pending());
        Assert.Empty(library.List());
        Assert.Equal(ProposalState.Dismissed, store.Load(proposal.Id)!.State);
        Assert.Single(store.All());
    }

    [Fact]
    public void A_repeat_of_a_task_the_library_already_has_updates_that_skill_instead_of_adding_a_second_card()
    {
        var library = new SkillLibrary(Path.Combine(_root, "library"));
        var existing = new SkillCompiler().Compile(Run("first note"), new CompileOptions { Name = "Save in notepad" });
        library.Save(existing);

        var proposal = ProposalBuilder.Build(Pattern("invoice 1", "invoice 2", "invoice 3"), library.List());
        Assert.Equal(existing.Id, proposal.RefinesSkillId);

        var store = new ProposalStore(Path.Combine(_root, "proposals"));
        store.Save(proposal);
        var skill = store.Accept(proposal.Id, library);

        var skills = library.List();
        Assert.Single(skills);
        Assert.Equal(existing.Id, skill.Id);
        Assert.Equal("Save in notepad", skill.Name);
        Assert.Equal("{{value1}}", skills[0].Steps.First(s => s.Kind == StepKind.SetText).Text);
    }

    [Fact]
    public void A_repeat_that_could_not_check_itself_is_refused_with_the_reason()
    {
        var button = new ElementTarget { Process = "notepad", ControlType = "Button", Name = "Save", AutomationId = "save" };

        var recording = new Recording
        {
            Machine = "m",
            StartedAt = DateTimeOffset.UnixEpoch,
            Events =
            {
                new RecordedEvent { TsMs = 0, Kind = EventKind.Launch, Process = "notepad.exe" },
                // No window title on the step and nothing typed, so the compiler has nothing to check a run against.
                new RecordedEvent { TsMs = 10, Kind = EventKind.Click, Element = button },
            },
        };

        // No window title and no text on screen means nothing to assert on, so there is nothing to check a run against.
        var detector = new RepetitionDetector(minimumRepeats: 2);
        detector.Observe(recording);
        var pattern = Assert.Single(detector.Observe(recording));

        var refused = Assert.Throws<InvalidOperationException>(() => ProposalBuilder.Build(pattern));
        Assert.Contains("checks itself", refused.Message);
    }
}
