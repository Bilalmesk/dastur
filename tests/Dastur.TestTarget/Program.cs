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

        // The window as a person using the app in Arabic sees it: the same button, its words in Arabic. A step
        // recorded in English has to be able to find it, which is what the cross-language healer test is for.
        var arabic = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "--arabic", StringComparison.OrdinalIgnoreCase));

        var save = new Button
        {
            Name = "save",
            AccessibleName = arabic ? "حفظ" : "Save note",
            Text = arabic ? "حفظ" : "Save note",
            Left = 16,
            Top = 212,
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
            // Deliberately no AccessibleName: a status line whose text a person reads has to be readable by the
            // thing watching the screen too, or a model can never tell that what it did worked.
            Text = "Ready",
            Left = 176,
            Top = 220,
            AutoSize = true,
        };

        save.Click += (_, _) =>
        {
            File.WriteAllText(outputPath, body.Text);
            status.Text = "Saved to " + outputPath;
        };

        form.Controls.Add(title);
        form.Controls.Add(body);
        form.Controls.Add(secret);
        form.Controls.Add(save);
        form.Controls.Add(status);
        Application.Run(form);
    }
}
