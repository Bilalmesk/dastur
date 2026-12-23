using System.Text.Json;
using Dastur.App;
using Dastur.Core.History;
using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// What the window is offered has to be there. A history record says where a step's picture was written, and that path is
/// an absolute one: after a library comes back out of an archive on another machine, or after the runs folder is
/// tidied, the record still names a picture that is gone. The panel used to offer the button anyway, because it asked
/// whether the record had a path rather than whether the file was there - and a button that opens nothing is worse than
/// no button.
/// </summary>
public class UiBridgeTests
{
    private readonly ITestOutputHelper _out;

    public UiBridgeTests(ITestOutputHelper output) => _out = output;

    private static string Dir(string what) =>
        Path.Combine(Path.GetTempPath(), "dastur-bridge-" + what + "-" + Guid.NewGuid().ToString("n")[..8]);

    private static Skill ASkill() => new()
    {
        Id = "save-a-note",
        Name = "save a note",
        Steps =
        {
            new Step { Index = 0, Kind = StepKind.Launch, Text = "notepad.exe" },
            new Step { Index = 1, Kind = StepKind.Keys, Keys = new List<string> { "ctrl", "s" } },
        },
    };

    /// <summary>Whether the state the page is given says the second step has a picture it can show.</summary>
    private static bool PictureOffered(string state)
    {
        using var doc = JsonDocument.Parse(state);
        var skill = doc.RootElement.GetProperty("skills").EnumerateArray().First();
        var step = skill.GetProperty("stepDetail").EnumerateArray().First(s => s.GetProperty("index").GetInt32() == 2);
        return step.GetProperty("picture").GetBoolean();
    }

    [Fact]
    public void A_picture_that_is_not_there_is_not_offered()
    {
        var root = Dir("gone");
        try
        {
            var library = new SkillLibrary(root);
            var skill = ASkill();
            library.Save(skill);

            // A record written on a machine that had the picture, imported into a library that does not.
            var missing = Path.Combine(root, "runs", "20260101T000000-abcdef", "step-01.png");
            var history = new SkillHistory(Path.Combine(library.Root, "history"));
            var result = new RunResult
            {
                Verified = true,
                TotalMs = 12,
                Steps = new List<StepOutcome>
                {
                    new() { Index = 0, Step = "launch notepad.exe", Ok = true, ElapsedMs = 5 },
                    new() { Index = 1, Step = "keys ctrl+s", Ok = true, ElapsedMs = 7 },
                },
            };
            history.Append(skill, result, DateTimeOffset.UtcNow, "another machine",
                new Dictionary<int, string> { [1] = missing });

            var state = new UiBridge(library).State();
            _out.WriteLine($"with no file at {missing}: picture offered = {PictureOffered(state)}");
            Assert.False(File.Exists(missing));
            Assert.False(PictureOffered(state));

            // And the other way: when the file is there, the button is offered. A check that can only say no proves
            // nothing about the day the picture is there.
            Directory.CreateDirectory(Path.GetDirectoryName(missing)!);
            File.WriteAllBytes(missing, new byte[] { 0x89, 0x50, 0x4E, 0x47 });
            var after = new UiBridge(library).State();
            _out.WriteLine($"with a file at {missing}: picture offered = {PictureOffered(after)}");
            Assert.True(PictureOffered(after));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
