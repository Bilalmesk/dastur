using System.Globalization;
using System.Xml.Linq;

namespace Dastur.Core.Schedules;

/// <summary>
/// What Windows knows about one of this program's timetables, read without reading a single word Windows prints.
///
/// The first version of this read <c>schtasks</c>'s listing and matched on "Last Run Time", "Next Run Time", "Start
/// Date" and "Task To Run". Those are English words that Windows translates: on a machine that says them in French or
/// Arabic the match finds nothing, and the program cannot tell a timetable it never ran from one it could not read. The
/// window then shows no next run at all, and a missed run stays quiet on exactly the machines whose language is not
/// English - which is the person this program was written for.
///
/// So the facts come from two places that do not speak: the task's own XML, whose element names are fixed whatever the
/// machine's language, and the scheduler's object model, which hands back dates as dates. This half - the definition -
/// is parsed here so it can be held to a real definition in a test.
/// </summary>
public sealed record TaskFacts
{
    /// <summary>Whether Windows has a timetable for this skill at all.</summary>
    public bool Found { get; init; }

    /// <summary>Whether the last run time could be read. False is "this program cannot say", never "it never ran".</summary>
    public bool LastRunKnown { get; init; }

    /// <summary>When Windows last ran the task, or null for a task it has never run.</summary>
    public DateTime? LastRun { get; init; }

    /// <summary>Whether the next run time could be read.</summary>
    public bool NextRunKnown { get; init; }

    /// <summary>When Windows will next run the task, or null when nothing is scheduled.</summary>
    public DateTime? NextRun { get; init; }

    /// <summary>The day and time the timetable's own clock starts, out of the trigger.</summary>
    public DateTime? StartBoundary { get; init; }

    /// <summary>The program the task runs, out of the task's own definition.</summary>
    public string? Command { get; init; }

    /// <summary>Its arguments, which is where the skill id and the library folder are.</summary>
    public string? Arguments { get; init; }

    /// <summary>Whether Windows will run it at all. A disabled timetable looks created and does nothing.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>The days of a weekly timetable, in the three-letter names the rest of the program uses.</summary>
    public IReadOnlyList<string> Days { get; init; } = Array.Empty<string>();

    /// <summary>Why a fact could not be read, in the program's own words. Null when everything was read.</summary>
    public string? Problem { get; init; }

    public static TaskFacts Missing { get; } = new() { Found = false, Problem = "there is no timetable for this skill" };

    /// <summary>The command line the task runs, as one string, for the places that compare or show it.</summary>
    public string CommandLine => string.Join(" ", new[] { Command, Arguments }.Where(p => !string.IsNullOrWhiteSpace(p)));

    /// <summary>
    /// The definition half, out of the task's own XML. Elements are matched by local name, so a document with the
    /// scheduler's namespace (every real one) and one without it parse the same way, and nothing here depends on the
    /// machine's language or on the order Windows chose to write the elements in.
    /// </summary>
    public static TaskFacts FromDefinition(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return Missing with { Problem = "the task's definition was empty" };

        XDocument document;
        try { document = XDocument.Parse(xml); }
        catch (Exception ex) { return Missing with { Problem = "the task's definition could not be read: " + ex.Message }; }

        var elements = document.Descendants().ToList();
        string? Value(string name) =>
            elements.FirstOrDefault(e => string.Equals(e.Name.LocalName, name, StringComparison.Ordinal))?.Value?.Trim();

        var start = When(Value("StartBoundary"));

        // The task's own switch, not the trigger's: a definition carries an Enabled inside the trigger too, and reading
        // the first one found says a disabled timetable is on because its trigger would have been willing.
        var settings = elements.FirstOrDefault(e => string.Equals(e.Name.LocalName, "Settings", StringComparison.Ordinal));
        string? Setting(string name) =>
            settings?.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, name, StringComparison.Ordinal))?.Value?.Trim();
        var enabled = !string.Equals(Setting("Enabled"), "false", StringComparison.OrdinalIgnoreCase);

        var days = elements
            .Where(e => string.Equals(e.Name.LocalName, "DaysOfWeek", StringComparison.Ordinal))
            .SelectMany(e => e.Elements())
            .Select(e => DayName(e.Name.LocalName))
            .Where(d => d is not null)
            .Select(d => d!)
            .ToList();

        return new TaskFacts
        {
            Found = true,
            StartBoundary = start,
            Command = Value("Command"),
            Arguments = Value("Arguments"),
            Enabled = enabled,
            Days = days,
        };
    }

    /// <summary>A date out of a definition, or null: the format is fixed (ISO 8601) whatever the machine's language.</summary>
    public static DateTime? When(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)) return parsed;
        return null;
    }

    /// <summary>
    /// A date the scheduler handed over, or null for "never". The object model gives the COM epoch (30 December 1899)
    /// for a task that has never run, which is a date, not a run.
    /// </summary>
    public static DateTime? RanAt(DateTime? value) =>
        value is { } when && when.Year >= 2000 ? when : null;

    /// <summary>"MON, THU" - the days of a weekly trigger, in the order a week runs.</summary>
    public static string DaysLine(IReadOnlyList<string> days)
    {
        if (days.Count == 0) return "";
        var week = new[] { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" };
        var sorted = days.Select(d => d.ToUpperInvariant()).Distinct()
            .OrderBy(d => Array.IndexOf(week, d) is var at && at < 0 ? 99 : at);
        return "Days: " + string.Join(", ", sorted);
    }

    private static string? DayName(string element) => element switch
    {
        "Monday" => "mon",
        "Tuesday" => "tue",
        "Wednesday" => "wed",
        "Thursday" => "thu",
        "Friday" => "fri",
        "Saturday" => "sat",
        "Sunday" => "sun",
        _ => null,
    };
}
