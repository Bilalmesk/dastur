using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

public class StoreTests
{
    private static Skill Sample() => new()
    {
        Name = "save a note",
        Id = "save-a-note-1",
        RecordedAt = DateTimeOffset.UnixEpoch,
        Parameters = { new Parameter { Name = "path", Sample = @"C:\notes.txt" } },
        Steps =
        {
            new Step { Index = 0, Kind = StepKind.SetText, Target = Build.Edit("Body", "body"), Text = "{{path}}" },
            new Step { Index = 1, Kind = StepKind.Invoke, Target = Build.Button("Save", "save") },
        },
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" } },
    };

    [Fact]
    public void A_skill_survives_a_round_trip_through_json()
    {
        var json = SkillStore.ToJson(Sample());
        var back = SkillStore.FromJson(json);

        Assert.Equal("save a note", back.Name);
        Assert.Equal(2, back.Steps.Count);
        Assert.Equal(StepKind.SetText, back.Steps[0].Kind);
        Assert.Equal("body", back.Steps[0].Target!.AutomationId);
        Assert.Equal("path", back.Parameters[0].Name);
        Assert.Equal(AssertionKind.WindowPresent, back.Assertions[0].Kind);
    }

    [Fact]
    public void The_saved_file_is_readable_and_stable()
    {
        var json = SkillStore.ToJson(Sample());
        Assert.Contains("\"schemaVersion\": \"1\"", json);
        Assert.Contains("\"kind\": \"setText\"", json);
        Assert.Equal(json, SkillStore.ToJson(SkillStore.FromJson(json)));
    }

    [Fact]
    public void A_valid_skill_has_no_problems()
    {
        Assert.Empty(SkillStore.Validate(Sample()));
    }

    [Fact]
    public void A_skill_with_no_assertions_is_refused()
    {
        var skill = Sample();
        skill.Assertions.Clear();
        Assert.Contains(SkillStore.Validate(skill), p => p.Contains("no assertions"));
    }

    [Fact]
    public void A_placeholder_with_no_parameter_is_refused()
    {
        var skill = Sample();
        skill.Parameters.Clear();
        Assert.Contains(SkillStore.Validate(skill), p => p.Contains("path"));
    }

    [Fact]
    public void A_step_with_no_target_is_refused()
    {
        var skill = Sample();
        skill.Steps[1].Target = null;
        Assert.Contains(SkillStore.Validate(skill), p => p.Contains("no target"));
    }
}
