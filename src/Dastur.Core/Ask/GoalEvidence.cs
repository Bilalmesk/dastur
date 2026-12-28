using System.Text.RegularExpressions;
using Dastur.Core.Model;

namespace Dastur.Core.Ask;

/// <summary>
/// The part of an ask that says how a person would know it worked, read out of the words they used.
///
/// "Put the words ... into the body field, then click Save note. When it has worked, the status line under the
/// button says it saved." The last sentence is not decoration: it is the person telling the app what success looks
/// like on this screen. A model asked "is the goal reached?" answers "no" to that at 3b and 8b, every time, even
/// after the file it was told to save exists. The app does not have to guess: it can look for the words the person
/// said it would see.
///
/// Two rules keep this honest. The check is only as good as the clause, so when the ask names no evidence the app
/// says so and does not invent one. And a match is always reported with the word and the control it was found in, so
/// a person reading the run can see what the app actually looked at.
/// </summary>
public sealed class GoalEvidence
{
    /// <summary>Phrases a person uses to introduce the evidence, longest first so "when it has worked" wins.</summary>
    private static readonly string[] Markers =
    {
        "when it has worked", "when it works", "when it has finished", "when it finished",
        "when it is done", "when it's done", "when done", "once it has worked", "once it is done",
        "once it's done", "once done", "when it has saved", "once it has saved",
        "you will know it worked", "you'll know it worked", "you will know", "you'll know",
        "it should say", "it will say", "the proof is", "success looks like", "success is",
    };

    /// <summary>
    /// Words that say the ask is about a state rather than a word on screen or a file. Only used to say honestly what
    /// the app cannot check; none of them becomes a check.
    /// </summary>
    private static readonly string[] StateWords =
    {
        "has been sent", "is sent", "was sent", "delivered", "has gone", "is gone", "disappeared",
        "is disabled", "now disabled", "greyed out", "grayed out", "is greyed", "is grayed",
        "is empty", "is closed", "has closed", "no longer", "is highlighted", "is selected", "is checked",
        "is unread", "is read", "is online", "is offline", "is connected", "is signed in", "is logged in",
    };

    /// <summary>Words too common in a description of a screen to be evidence of anything.</summary>
    private static readonly string[] Noise =
    {
        "the", "this", "that", "with", "from", "when", "then", "have", "will", "would", "should", "must",
        "there", "their", "they", "them", "your", "you", "and", "but", "for", "under", "over", "into",
        "says", "said", "say", "shows", "show", "shown", "appears", "appear", "reads", "read", "looks",
        "line", "button", "field", "box", "area", "window", "screen", "text", "word", "words",
        "status", "label", "title", "message", "value",
        "worked", "works", "work", "done", "finish", "finished", "ready", "able", "again", "now",
        "some", "something", "anything", "thing", "which", "what", "where", "about", "after", "before",
    };

    /// <summary>Where the person said success would show: on the screen, or on disk.</summary>
    public enum Kind
    {
        /// <summary>The ask never says how to tell it worked.</summary>
        None,
        ScreenText,
        File,
        /// <summary>The ask describes a state - something sent, a button now disabled - which this app cannot check.</summary>
        State,
    }

    public Kind Of { get; init; } = Kind.None;

    /// <summary>For a file, the path the person named.</summary>
    public string Path { get; init; } = "";

    public bool Named => Of is Kind.ScreenText or Kind.File;

    /// <summary>
    /// What has to be true on screen before this run can be called finished, said to the model in the same words the
    /// app will judge it by. A model that is told "the run is not finished until the words are on the screen" does not
    /// press Save first and leave the field empty; a model that is told nothing does exactly that.
    /// </summary>
    public string Requirement => Of switch
    {
        Kind.ScreenText when Content.Count > 0 && Words.Count > 0 =>
            $"the words {Quoted(Content)} are on the screen, and a control shows one of: {string.Join(", ", Words)}",
        Kind.ScreenText when Content.Count > 0 => $"the words {Quoted(Content)} are on the screen",
        Kind.ScreenText => $"a control on screen shows one of: {string.Join(", ", Words)}",
        Kind.File => $"the file {Path} exists",
        _ => "",
    };

    private static string Quoted(IEnumerable<string> values) => string.Join(" and ", values.Select(v => "\"" + v + "\""));

    /// <summary>
    /// One line a person can read: which of the four the app decided the ask was asking for, and why. When the app
    /// guesses wrong, this line is what says how to fix it, so it is written to be read on its own.
    /// </summary>
    public string Summary => Of switch
    {
        Kind.ScreenText => "on screen: " + Why,
        Kind.File => "a file: " + Why,
        Kind.State => "a state: " + Why,
        _ => "nothing the app can check: " + Why,
    };

    /// <summary>The sentence the person used, verbatim, so a person reading the run sees what was read.</summary>
    public string Clause { get; init; } = "";

    /// <summary>The words the app will look for on screen.</summary>
    public List<string> Words { get; init; } = new();

    /// <summary>
    /// Words the person put in quotes: their own content, which has to be on the screen before the task can be
    /// called finished. A run that saves an empty field is not the task, however clearly the status line says it
    /// saved, and the honesty test caught exactly that on the runner.
    /// </summary>
    public List<string> Content { get; init; } = new();

    /// <summary>
    /// Whether the ask expects something to be pressed after the words arrive - a save, a send, a submit. When it does
    /// not, the words being on the screen is the whole task, and waiting for a press that was never asked for is how a
    /// run that had already succeeded got called stuck: the note held "hello" and the app said the task was not done.
    /// </summary>
    public bool NeedsAPress { get; init; }

    /// <summary>The words that mean the person expects something pressed after the content arrives.</summary>
    private static readonly string[] PressWords = { "click", "press", "save", "submit", "send", "tap" };

    /// <summary>The verbs that mean the person's own words are going somewhere, which is evidence the app can check.</summary>
    private static readonly string[] PuttingWords = { "put", "type", "write", "enter", "fill", "paste", "add" };

    /// <summary>What the person put in quotes or guillemets: their own content, not a description of the screen.</summary>
    private static List<string> QuotedContent(string text) =>
        Regex.Matches(text, "\"([^\"]{2,})\"|«([^»]{2,})»|\u201C([^\u201D]{2,})\u201D")
            .Select(m => (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value).Trim())
            .Where(v => v.Length > 0 && v.Any(char.IsLetterOrDigit))
            .Distinct()
            .ToList();

    /// <summary>What the app decided and why, in one sentence, for the run's record.</summary>
    public string Why { get; init; } = "";

    public static GoalEvidence From(string goal)
    {
        var text = (goal ?? "").Trim();
        if (text.Length == 0)
            return new GoalEvidence { Why = "the ask was empty, so there is nothing to check" };

        // A file is the easy case: the person named a path, so the app looks at the filesystem. No model, no words.
        var named = FilePathIn(text);
        if (named is not null)
            return new GoalEvidence
            {
                Of = Kind.File,
                Path = named,
                Why = $"the ask names the file {named}, so the app checks the filesystem for it",
            };

        var lower = text.ToLowerInvariant();
        var at = -1;
        var marker = "";
        foreach (var m in Markers)
        {
            var found = lower.IndexOf(m, StringComparison.Ordinal);
            if (found >= 0 && (at < 0 || found < at))
            {
                at = found;
                marker = m;
            }
        }

        if (at < 0)
        {
            // The person put their own words in quotes and asked for them to go somewhere - "put the words "hello" into
            // the note". That is evidence the app can check without a marker sentence: their content, on the screen. The
            // runner's real model typed exactly that and the app, having no evidence, called the run stuck with the
            // words already in the note.
            var quoted = QuotedContent(text);
            if (quoted.Count > 0 && PuttingWords.Any(w => lower.Contains(w, StringComparison.Ordinal)))
            {
                var quotedClause = string.Join(", ", quoted.Select(q => "\"" + q + "\""));
                return new GoalEvidence
                {
                    Of = Kind.ScreenText,
                    Content = quoted,
                    Clause = quotedClause,
                    // The words to look for are the person's own: the quoted content, split the way a screen would show
                    // it. Without these the check has nothing to find and would say the screen never shows anything.
                    Words = quoted.SelectMany(q => Regex.Split(q.ToLowerInvariant(), "[^a-z0-9]+"))
                        .Where(w => w.Length >= 2).Distinct().ToList(),
                    NeedsAPress = PressWords.Any(w => lower.Contains(w, StringComparison.Ordinal)),
                    Why = $"the ask puts {quotedClause} somewhere, so the app looks for those words on the screen",
                };
            }

            // Some asks describe a state instead of a word: "the message has been sent", "the button is greyed out".
            // The app does not invent a check for those. It names the state it heard, so a person can see that the app
            // understood the ask and still could not verify it.
            var state = StateWords.FirstOrDefault(w => lower.Contains(w, StringComparison.Ordinal));
            return state is null
                ? new GoalEvidence
                {
                    Why = "the ask does not say how to tell it worked, so the app cannot check it by itself",
                }
                : new GoalEvidence
                {
                    Of = Kind.State,
                    Clause = state,
                    Why = $"the ask describes a state (\"{state}\") rather than a word on screen or a file, " +
                          "and the app cannot check a state yet",
                };
        }

        // The clause runs from the marker to the end of that sentence: the person described one screen, not a story.
        var rest = text[(at + marker.Length)..].TrimStart(' ', ',', ':', '-', '=');
        var end = Regex.Match(rest, @"(?<=[^\s])\.(?:\s|$)");
        var clause = (end.Success ? rest[..end.Index] : rest).Trim().TrimEnd('.', ';', ',');

        var words = Regex.Split(clause.ToLowerInvariant(), "[^a-z0-9]+")
            .Where(w => w.Length >= 4)
            .Where(w => !Noise.Contains(w))
            .Distinct()
            .ToList();

        if (words.Count == 0)
            return new GoalEvidence
            {
                Clause = clause,
                Why = $"the ask says to look for \"{clause}\", which holds no word a screen could show",
            };

        var content = QuotedContent(text);

        return new GoalEvidence
        {
            Of = Kind.ScreenText,
            Content = content,
            Clause = clause,
            Words = words,
            NeedsAPress = PressWords.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)),
            Why = $"the ask says to look for \"{clause}\", so the app looks for: {string.Join(", ", words)}" +
                  (content.Count == 0 ? "" : $", and for the words it put in quotes: {string.Join(", ", content.Select(c => "\"" + c + "\""))}"),
        };
    }

    private static readonly Regex PathInText = new(
        @"(?:[A-Za-z]:\\[^\s""'<>|?*]+|~/[^\s""'<>|?*]+|/(?:[^\s""'<>|?*]+/)*[^\s""'<>|?*]+)",
        RegexOptions.Compiled);

    /// <summary>The first path in the ask, or null. A bare word is not a path; it has to look like one.</summary>
    public static string? FilePathIn(string goal)
    {
        var match = PathInText.Match(goal ?? "");
        if (!match.Success) return null;

        var path = match.Value.TrimEnd('.', ',', ';', ':', ')', ']');
        return path.Length < 3 ? null : path;
    }

    /// <summary>
    /// Whether the file the ask named is on disk now. A file that is there is the whole proof, and a file that is not
    /// is not.
    /// </summary>
    public bool HoldsOnDisk(out string matched)
    {
        matched = "";
        if (Of != Kind.File) return false;
        if (!File.Exists(Path)) return false;

        var size = new FileInfo(Path).Length;
        matched = $"the file {Path} exists, {size} bytes";
        return true;
    }

    /// <summary>
    /// Whether the screen now shows what the person said it would. Only what a control holds counts - its value or
    /// the text it shows - never its name, because a control called "Status" is on screen before it has said anything.
    /// </summary>
    public bool Holds(IEnumerable<ElementTarget> controls, out string matched) =>
        Holds(controls, null, out matched);

    /// <summary>
    /// Whether the screen now shows what the person said it would, counting only what has changed since the run
    /// began. A control's words can arrive as what it holds (a field) or as what it reads (a label), so both count -
    /// but a word that was already on screen before the run started is not evidence that this run did anything.
    /// </summary>
    public bool Holds(IEnumerable<ElementTarget> controls, ScreenBefore? before, out string matched)
    {
        matched = "";
        if (Of != Kind.ScreenText) return false;

        var screen = controls.ToList();

        // What the person quoted has to be on the screen before anything else counts. "Saved" on the status line
        // while the field is empty is a run that did not do the task.
        if (!ContentOnScreen(screen, out var missing))
        {
            matched = $"the words the ask put in quotes are not on the screen yet: \"{Trim(missing)}\"";
            return false;
        }

        return WordOnScreen(screen, before, out matched);
    }

    /// <summary>
    /// The words are no longer on the screen, and a control now says what the person said to look for. A save that
    /// works usually clears the field it saved and puts a line under the button saying so; asking the words to still
    /// be in the field after that is asking the run to fail. On the runner the app typed the words, the save wrote
    /// them to the file, the field was cleared, the status line said "Saved" - and the app called the run stuck.
    ///
    /// Only the words the person named count, and only where the run changed something, so a "Saved" that was on the
    /// screen before the run started still proves nothing.
    /// </summary>
    public bool HoldsAfterTheWordsLeft(IEnumerable<ElementTarget> controls, ScreenBefore? before, out string matched)
    {
        matched = "";
        if (Of != Kind.ScreenText || Words.Count == 0) return false;
        var screen = controls.ToList();
        if (ContentOnScreen(screen, out _)) return false;
        return WordOnScreen(screen, before, out matched);
    }

    /// <summary>The person's own words, found where the run changed something, and never one that is negated.</summary>
    private bool WordOnScreen(IEnumerable<ElementTarget> screen, ScreenBefore? before, out string matched)
    {
        matched = "";
        foreach (var control in screen)
        {
            foreach (var text in Texts(control))
            {
                if (before is not null && !before.HasChanged(control, text)) continue;

                foreach (var word in Words)
                {
                    var found = Regex.Match(text, @"(?<![a-z0-9])" + Regex.Escape(word) + @"(?![a-z0-9])",
                        RegexOptions.IgnoreCase);
                    if (!found.Success) continue;

                    // "not saved" and "no changes saved" are a screen saying the opposite of success, so a word that
                    // would otherwise count does not count when a negation sits just before it.
                    if (IsNegated(text, found.Index)) continue;

                    matched = $"\"{word}\" in {control.Describe()}, which shows \"{Trim(text)}\"";
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether every word the ask quoted is somewhere on the screen, and which one is missing if not.</summary>
    public bool ContentOnScreen(IEnumerable<ElementTarget> controls, out string missing)
    {
        missing = "";
        if (Content.Count == 0) return true;

        var screen = controls.ToList();
        foreach (var wanted in Content)
        {
            if (screen.Any(c => Texts(c).Any(t => t.Contains(wanted, StringComparison.OrdinalIgnoreCase)))) continue;
            missing = wanted;
            return false;
        }

        return true;
    }

    /// <summary>What a control says: what it holds, and what it reads.</summary>
    private static IEnumerable<string> Texts(ElementTarget control)
    {
        if (!string.IsNullOrWhiteSpace(control.Value)) yield return control.Value!;
        if (!string.IsNullOrWhiteSpace(control.Name) &&
            !string.Equals(control.Name, control.Value, StringComparison.Ordinal))
            yield return control.Name!;
    }

    /// <summary>
    /// Words that turn the evidence next to them into the opposite of success. English only for now: the Arabic
    /// equivalents belong to the Arabic table, which waits for Bilal's correction before it ships.
    /// </summary>
    private static readonly string[] Negations = { "not", "no", "never", "without", "neither", "nor" };

    /// <summary>Whether a negation sits within the two words before this one: "not saved", "no changes saved".</summary>
    private static bool IsNegated(string holds, int at)
    {
        var before = holds[..at].TrimEnd();
        var words = Regex.Split(before, @"[^\p{L}\p{N}']+")
            .Where(w => w.Length > 0)
            .TakeLast(2)
            .ToList();

        return words.Any(w => Negations.Contains(w, StringComparer.OrdinalIgnoreCase));
    }

    private static string Trim(string value) => value.Length <= 80 ? value : value[..80] + "...";
}
