using Dastur.Core.Library;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Store;
using Dastur.Windows;
using Xunit;
using Xunit.Abstractions;

namespace Dastur.Windows.Tests;

/// <summary>
/// The door every trigger comes through: a skill whose window is not open says so before anything is typed.
///
/// This is the product's own sentence in behaviour - name the condition that is about to break the run instead of
/// discovering it afterwards. The engine test proves the rule; this proves the door, on a real desktop, through the
/// same runner the window's button, a hotkey and Windows' scheduler all use.
/// </summary>
[Collection("desktop")]
public class PreflightTests
{
    private readonly ITestOutputHelper _out;

    public PreflightTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void A_skill_whose_window_is_not_open_stops_at_the_door_and_names_the_window()
    {
        var root = Path.Combine(Path.GetTempPath(), "dastur-preflight-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            var library = new SkillLibrary(root);

            // A title nothing on this machine has, so the check cannot pass by coincidence. The step also names a
            // program, which is the second thing the door can check - the window is checked first and is what this test
            // is about.
            const string window = "a window no machine has - preflight check";
            var skill = new Skill { Id = "preflight-note", Name = "a note whose window is not open" };
            skill.Steps.Add(new Step
            {
                Index = 0,
                Kind = StepKind.SetText,
                Text = "hello",
                WindowTitle = window,
                Target = new ElementTarget { Process = "notepad", ControlType = "Document", Name = "Text Editor" },
            });
            library.Save(skill);

            var result = new SkillRunner(library).Run(skill, trigger: "check");

            _out.WriteLine($"the door said: {result.Status} in {result.TotalMs} ms - {result.Reason}");
            _out.WriteLine($"steps that ran: {result.Steps.Count}; failed at: '{result.FailedAt}'");

            Assert.False(result.Verified);
            Assert.Equal(FailureCodes.WindowNotPresent, result.ReasonCode);
            Assert.Contains(window, result.Reason);
            // This skill holds one typing step and nothing else - no launch, no chord, no click - so the refusal can be
            // certain rather than cautious: there is nothing in it that could open a window by another route. The first
            // run of this test expected the cautious wording and was wrong about its own fixture; the app said the
            // stronger true thing.
            Assert.Contains("nothing in it opens that window", result.Reason);
            // Nothing ran: no step outcome at all, which is the difference between stopping at the door and failing
            // inside the run.
            Assert.Empty(result.Steps);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }
}
