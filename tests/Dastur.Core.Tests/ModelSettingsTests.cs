using Dastur.Core.Ask;
using Dastur.Core.Store;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The model a person types into the window. It has to survive a restart, it has to win only when the environment has
/// nothing to say, and it must never carry a key: this is a file that gets backed up and mailed around.
/// </summary>
public class ModelSettingsTests
{
    private static string NewRoot() =>
        Path.Combine(Path.GetTempPath(), "dastur-settings-" + Guid.NewGuid().ToString("n")[..8]);

    [Fact]
    public void What_a_person_typed_survives_a_restart_and_the_address_is_completed()
    {
        var root = NewRoot();
        try
        {
            new ModelSettings { Endpoint = "localhost:11434", Model = " qwen2.5:3b " }.Save(root);

            var read = ModelSettings.Load(root);

            // The scheme is the part a person leaves out; putting it back is not a guess about the path.
            Assert.Equal("http://localhost:11434", read.Endpoint);
            Assert.Equal("qwen2.5:3b", read.Model);
            Assert.True(read.IsConfigured);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void The_settings_live_beside_the_skills_folder_not_inside_it()
    {
        // Inside the folder, the library listed the settings file as a skill with no name and no steps, and the
        // installer check found the phantom card before a person could.
        var root = NewRoot();
        try
        {
            var library = Path.Combine(root, "skills");
            Directory.CreateDirectory(library);
            new ModelSettings { Endpoint = "http://127.0.0.1:11434/v1", Model = "a-model" }.Save(library);

            Assert.Equal(Path.Combine(root, "settings.json"), ModelSettings.PathFor(library));
            Assert.True(File.Exists(Path.Combine(root, "settings.json")));
            Assert.False(File.Exists(Path.Combine(library, "settings.json")));
            Assert.Empty(new Dastur.Core.Library.SkillLibrary(library).List());
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void A_key_is_never_written_next_to_the_skills()
    {
        var root = NewRoot();
        try
        {
            new ModelSettings { Endpoint = "https://example.test/v1", Model = "a-model" }.Save(root);

            var text = File.ReadAllText(ModelSettings.PathFor(root));

            Assert.DoesNotContain("key", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void No_name_means_no_model_and_the_window_says_so()
    {
        var root = NewRoot();
        try
        {
            new ModelSettings { Endpoint = "http://localhost:11434/v1", Model = "" }.Save(root);

            Assert.False(ModelSettings.Load(root).IsConfigured);
            Assert.False(AskModelOptions.Load(root).IsConfigured);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void The_saved_model_is_what_ask_uses_when_the_environment_says_nothing()
    {
        var root = NewRoot();
        var hadModel = Environment.GetEnvironmentVariable("DASTUR_MODEL");
        try
        {
            Environment.SetEnvironmentVariable("DASTUR_MODEL", null);
            new ModelSettings { Endpoint = "http://127.0.0.1:11434/v1", Model = "qwen2.5:3b" }.Save(root);

            var options = AskModelOptions.Load(root);

            Assert.Equal("qwen2.5:3b", options.Model);
            Assert.Equal("http://127.0.0.1:11434/v1", options.BaseUrl);
        }
        finally
        {
            Environment.SetEnvironmentVariable("DASTUR_MODEL", hadModel);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void The_environment_still_wins_for_one_run()
    {
        var root = NewRoot();
        var hadModel = Environment.GetEnvironmentVariable("DASTUR_MODEL");
        try
        {
            new ModelSettings { Endpoint = "http://127.0.0.1:11434/v1", Model = "saved-model" }.Save(root);
            Environment.SetEnvironmentVariable("DASTUR_MODEL", "the-model-for-this-run");

            Assert.Equal("the-model-for-this-run", AskModelOptions.Load(root).Model);
        }
        finally
        {
            Environment.SetEnvironmentVariable("DASTUR_MODEL", hadModel);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void A_settings_file_that_makes_no_sense_is_an_empty_setting_not_a_crash()
    {
        var root = NewRoot();
        try
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(ModelSettings.PathFor(root), "{ this is not json");

            var read = ModelSettings.Load(root);

            Assert.Equal("", read.Model);
            Assert.False(read.IsConfigured);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
