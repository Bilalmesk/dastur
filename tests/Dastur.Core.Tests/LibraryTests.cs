using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

public class LibraryTests
{
    private static string TempRoot() => Path.Combine(Path.GetTempPath(), "dastur-lib-" + Guid.NewGuid().ToString("N"));

    private static Skill Skill(string id, string name) => new()
    {
        Id = id,
        Name = name,
        Steps = { new Step { Index = 0, Kind = StepKind.Invoke, Target = new ElementTarget { ControlType = "Button", Name = "Save", AutomationId = "save" } } },
        Assertions = { new Assertion { Kind = AssertionKind.WindowPresent, Value = "Notepad" } },
    };

    [Fact]
    public void Skills_are_listed_by_name_from_their_files()
    {
        var library = new SkillLibrary(TempRoot());
        library.Save(Skill("b-1", "second"));
        library.Save(Skill("a-1", "first"));

        var names = library.List().Select(s => s.Name).ToList();
        Assert.Equal(new[] { "first", "second" }, names);
    }

    [Fact]
    public void A_file_in_the_folder_that_is_not_a_skill_is_not_a_skill()
    {
        // A settings file kept in the library folder listed as a skill with no name and no steps: a phantom card on
        // the shelf that looked like a broken skill. Any json in the folder that does not hold a named skill is skipped.
        var root = TempRoot();
        var library = new SkillLibrary(root);
        library.Save(Skill("a-1", "first"));
        File.WriteAllText(Path.Combine(root, "settings.json"), "{\"endpoint\":\"http://localhost:11434/v1\",\"model\":\"qwen2.5:3b\"}");
        File.WriteAllText(Path.Combine(root, "notes.json"), "{\"something\":true}");

        var names = library.List().Select(s => s.Name).ToList();

        Assert.Equal(new[] { "first" }, names);
    }

    [Fact]
    public void Renaming_changes_the_name_and_keeps_the_id()
    {
        var library = new SkillLibrary(TempRoot());
        library.Save(Skill("a-1", "first"));

        var renamed = library.Rename("a-1", "save the note");

        Assert.Equal("save the note", renamed.Name);
        Assert.Equal("a-1", renamed.Id);
        Assert.Equal("save the note", library.Load("a-1").Name);
    }

    [Fact]
    public void A_hotkey_belongs_to_one_skill_and_moves_when_reassigned()
    {
        var library = new SkillLibrary(TempRoot());
        library.Save(Skill("a-1", "first"));
        library.Save(Skill("b-1", "second"));

        library.SetHotkey("a-1", "Ctrl+Alt+1");
        Assert.Equal("ctrl+alt+1", library.HotkeyFor("a-1"));
        Assert.Equal("a-1", library.SkillForHotkey("ctrl+alt+1"));

        library.SetHotkey("b-1", "ctrl+alt+1");
        Assert.Null(library.HotkeyFor("a-1"));
        Assert.Equal("b-1", library.SkillForHotkey("ctrl+alt+1"));
    }

    [Fact]
    public void Clearing_a_hotkey_removes_it()
    {
        var library = new SkillLibrary(TempRoot());
        library.Save(Skill("a-1", "first"));
        library.SetHotkey("a-1", "ctrl+alt+1");

        library.ClearHotkey("a-1");

        Assert.Null(library.HotkeyFor("a-1"));
        Assert.Null(library.SkillForHotkey("ctrl+alt+1"));
    }

    [Fact]
    public void A_healed_step_can_be_put_back()
    {
        var library = new SkillLibrary(TempRoot());
        var skill = Skill("a-1", "first");
        var step = skill.Steps[0];
        var before = step.Target;
        step.Target = new ElementTarget { ControlType = "Button", Name = "Save", AutomationId = "save-v2" };
        step.Healed = new List<HealEntry>
        {
            new() { Before = before, After = step.Target, Confidence = 0.9, Model = "m" },
        };

        Assert.True(library.Revert(skill, 0));

        Assert.Equal("save", skill.Steps[0].Target!.AutomationId);
        Assert.Null(skill.Steps[0].Healed);
        Assert.False(library.Revert(skill, 0));
    }

    [Fact]
    public void A_step_that_was_never_healed_cannot_be_reverted()
    {
        var library = new SkillLibrary(TempRoot());
        var skill = Skill("a-1", "first");
        Assert.False(library.Revert(skill, 0));
    }

    [Fact]
    public void The_index_is_a_file_a_person_can_read()
    {
        var root = TempRoot();
        var library = new SkillLibrary(root);
        library.Save(Skill("a-1", "first"));
        library.SetHotkey("a-1", "ctrl+alt+1");

        var text = File.ReadAllText(Path.Combine(root, "library.json"));
        Assert.Contains("ctrl+alt+1", text);
        Assert.Contains("a-1", text);
    }

    [Fact]
    public void Deleting_a_skill_takes_its_hotkey_and_schedule_with_it()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-lib-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var library = new SkillLibrary(root);
            var skill = new Skill { Name = "a note", Steps = { new Step { Index = 0, Kind = StepKind.Invoke } } };
            library.Save(skill);
            library.SetHotkey(skill.Id, "ctrl+alt+7");
            var index = library.ReadIndex();
            index.Schedules[skill.Id] = "every day at 09:00";
            library.WriteIndex(index);

            Assert.Single(library.List());
            Assert.True(library.Delete(skill.Id));

            Assert.Empty(library.List());
            Assert.Null(library.HotkeyFor(skill.Id));
            Assert.False(library.ReadIndex().Schedules.ContainsKey(skill.Id));
            Assert.False(library.Delete(skill.Id), "deleting what is not there reports nothing was deleted");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void A_skill_whose_file_is_not_named_after_its_id_still_opens_and_deletes()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-lib-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Directory.CreateDirectory(root);
            var library = new SkillLibrary(root);
            var skill = new Skill { Name = "copied in", Steps = { new Step { Index = 0, Kind = StepKind.Invoke } } };
            // The shape a person makes by copying a skill file into the folder under a name of their own.
            SkillStore.Save(skill, Path.Combine(root, "my-copy.skill.json"));

            Assert.Single(library.List());
            Assert.Equal(skill.Id, library.Load(skill.Id).Id);
            Assert.True(library.Delete(skill.Id));
            Assert.False(File.Exists(Path.Combine(root, "my-copy.skill.json")));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void Renaming_a_skill_whose_file_is_named_differently_does_not_leave_a_second_copy()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-lib-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Directory.CreateDirectory(root);
            var library = new SkillLibrary(root);
            var skill = new Skill { Name = "copied in", Steps = { new Step { Index = 0, Kind = StepKind.Invoke } } };
            SkillStore.Save(skill, Path.Combine(root, "my-copy.skill.json"));

            library.Rename(skill.Id, "renamed here");

            Assert.Single(library.List());
            Assert.Equal("renamed here", library.Load(skill.Id).Name);
            Assert.Single(Directory.GetFiles(root, "*.json").Where(f => !f.EndsWith("library.json")));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void A_file_that_is_not_a_skill_is_named_rather_than_vanishing()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-library-" + Guid.NewGuid().ToString("n")[..8]);
        try
        {
            var library = new SkillLibrary(root);
            library.Save(new Skill { Id = "a-real-skill", Name = "a real skill" });
            File.WriteAllText(Path.Combine(root, "half-written.json"), "{\"id\":\"half");
            File.WriteAllText(Path.Combine(root, "not-a-skill.json"), "{\"something\":\"else\"}");

            var skills = library.List();

            // The shelf still holds the skill that is a skill.
            Assert.Single(skills);
            Assert.Equal("a real skill", skills[0].Name);
            // And the two files that are not are named: a skill that disappears without a word reads as the app having
            // lost it, and the folder is where the person would look.
            Assert.Equal(new[] { "half-written.json", "not-a-skill.json" }, library.Unreadable.OrderBy(x => x).ToArray());
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
