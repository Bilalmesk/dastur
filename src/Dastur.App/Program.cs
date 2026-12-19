using Dastur.Core.Library;

namespace Dastur.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // The library is wherever the command line puts it, so the window and the CLI always show the same skills.
        var root = Environment.GetEnvironmentVariable("DASTUR_LIBRARY")
                   ?? (args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "skills");

        Application.Run(new MainForm(new SkillLibrary(root)));
    }
}
