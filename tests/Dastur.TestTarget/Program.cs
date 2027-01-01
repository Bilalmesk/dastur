using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Dastur.TestTarget;

/// <summary>
/// A small real Windows app for the end-to-end test: a field, a Save button that writes the field to a file,
/// and a status label. It exists so the recording in CI drives a real window through real input, and so the
/// replay has something to find through UI Automation that is not a mock.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var outputPath = Environment.GetEnvironmentVariable("DASTUR_TARGET_OUT")
                         ?? Path.Combine(Path.GetTempPath(), "dastur-target.txt");

        var form = new Form
        {
            Text = "Dastur Target",
            Width = 560,
            Height = 320,
            StartPosition = FormStartPosition.CenterScreen,
        };

        // Two fields on purpose. A skill that types into one control is already fully covered by the checks the
        // compiler derives for it, so there is nothing honest for the app to offer at the end of that recording. A
        // skill that types into two is the case the offer exists for: the compiler checks the last one, and the first
        // is a fact the run established that nothing was checking.
        var title = new TextBox
        {
            Name = "title",
            AccessibleName = "Title",
            Left = 16,
            Top = 16,
            Width = 512,
            Height = 28,
        };

        var body = new TextBox
        {
            Name = "body",
            AccessibleName = "Body",
            Multiline = true,
            Left = 16,
            Top = 56,
            Width = 512,
            Height = 110,
        };

        // A window with one field in it, which is the window the app can type a person's words into by itself: with
        // two or more fields, which one to fill is a decision and a decision is the person's. Notepad is that window in
        // the world - one document field - and this is that window in a test. It exists because the other two fields
        // were added here for other tests, and an ask that only ever presses Save stopped being rescueable the day the
        // third one landed: the app correctly refused to choose and the run ended stuck. That red sat on main for hours
        // without being read as this. A window with one field is a screen fact, not an assumption about what the app
        // does with it.
        var oneField = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "--one-field", StringComparison.OrdinalIgnoreCase));

        // The window as a person using the app in Arabic sees it: the same button, its words in Arabic. A step
        // recorded in English has to be able to find it, which is what the cross-language healer test is for.
        var arabic = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "--arabic", StringComparison.OrdinalIgnoreCase));

        // The same application, changed the way an update changes one: the button a recording knows has moved and is
        // called something else, and its automation id changed with it. Nothing about what the app does is different -
        // it still saves the note - which is exactly the case a skill has to survive: the person's task is the same and
        // the screen is not. A mode of this test app rather than a second app, so the two screens cannot drift apart in
        // anything except the facts the demo is about.
        // Two ways in, and the second one is not decoration. A check that replays a skill cannot pass an argument to the
        // program the skill launches - a launch step names a program and nothing else - and an application being updated
        // is not something a recorded task is told about. So the same mode is reachable from the environment the run
        // happens in, which is where an update actually lives, and the skill stays exactly as it was recorded.
        var broken = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "--broken", StringComparison.OrdinalIgnoreCase))
                     || string.Equals(Environment.GetEnvironmentVariable("DASTUR_TARGET_BROKEN"), "1", StringComparison.Ordinal);

        var save = new Button
        {
            Name = broken ? "store" : "save",
            AccessibleName = broken ? "Store note" : arabic ? "حفظ" : "Save note",
            Text = broken ? "Store note" : arabic ? "حفظ" : "Save note",
            Left = broken ? 300 : 16,
            Top = broken ? 244 : 212,
            Width = 140,
            Height = 32,
        };

        // A field that takes a secret, so the window's step list can be proved to mask one. The platform's own answer
        // (UseSystemPasswordChar makes it a password field to UI Automation) is the signal, not its name alone.
        var secret = new TextBox
        {
            Name = "passcode",
            AccessibleName = "Passcode",
            UseSystemPasswordChar = true,
            Left = 16,
            Top = 176,
            Width = 240,
            Height = 28,
        };

        var status = new Label
        {
            Name = "status",
            // In the broken build the line moves with the button, so a skill that found it by where it was has to find
            // it by what it says. The words are unchanged: the task still works, and only the screen moved.
            //
            // It moves to the bottom left, where the button used to be, rather than below the button - a line at the
            // very bottom of the form is under the window's edge, and the first run of the demo photographed an updated
            // application whose "Saved to ..." was cut off. A status line a person cannot read is not a status line,
            // and the picture of the healed run has to show the application saying it saved.
            // Deliberately no AccessibleName: a status line whose text a person reads has to be readable by the
            // thing watching the screen too, or a model can never tell that what it did worked.
            Text = "Ready",
            Left = broken ? 16 : 176,
            Top = broken ? 248 : 220,
            AutoSize = true,
        };

        save.Click += (_, _) =>
        {
            File.WriteAllText(outputPath, body.Text);
            status.Text = "Saved to " + outputPath;
        };

        if (!oneField) form.Controls.Add(title);
        form.Controls.Add(body);
        if (!oneField) form.Controls.Add(secret);
        form.Controls.Add(save);
        form.Controls.Add(status);
        Application.Run(form);
    }
}
