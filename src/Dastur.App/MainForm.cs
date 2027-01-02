using System.Text.Json;
using Dastur.Core.Ask;
using Dastur.Core.Compile;
using Dastur.Core.Library;
using Dastur.Core.Learning;
using Dastur.Core.Store;
using Dastur.Core.Input;
using Dastur.Core.Schedules;
using Dastur.Core.Model;
using Dastur.Core.Replay;
using Dastur.Core.Targeting;
using Dastur.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dastur.App;

/// <summary>
/// The window: one WebView2 filling the frame, rendering the interface from ui/, talking to <see cref="UiBridge"/>
/// over postMessage. Frameless chrome is drawn by the page, so the app looks the same in both languages.
/// </summary>
public sealed class MainForm : Form
{
    private readonly WebView2 _web = new();
    private UiBridge _bridge;
    private readonly SkillLibrary _library;
    /// <summary>The background pass over the library's timetables, so a report can wait for it rather than guess.</summary>
    private Task? _timetableWork;
    private readonly object _timetableNotes = new();
    private int _timetableExamined;
    private List<string> _timetablePutBack = new();
    private List<string> _timetableProblems = new();

    /// <summary>
    /// The names a notification headline can say. A timetable is named by the skill's id in the index, and the id is a
    /// folder name; the person named the skill itself, so the headline uses that when it can be read and falls back to
    /// the id when it cannot - a fallback that names the folder is still a name, and the detail line under it carries
    /// what Windows said.
    /// </summary>
    private List<string> TimetableNames(IReadOnlyList<Dastur.Windows.TimetableProblem> problems)
    {
        var names = new List<string>();
        foreach (var problem in problems)
        {
            var name = problem.SkillId;
            try
            {
                var skill = _library.Load(problem.SkillId);
                if (!string.IsNullOrWhiteSpace(skill.Name)) name = skill.Name;
            }
            catch { }
            names.Add(name);
        }
        return names;
    }

    private readonly string? _captureTo;
    private readonly string? _watchTestTo;
    private bool _watchTestDone;
    private readonly string? _shownTo;
    private readonly string? _positionTo;
    private bool _positionDone;

    /// <summary>The view a picture is taken of: the shelf, Ask, or Activity. Empty means the shelf.</summary>
    private readonly string? _viewTo;
    private bool _shownWritten;
    private readonly string? _trayTo;
    private bool _trayDone;
    private readonly bool _liveDemo;

    /// <summary>
    /// Take the picture after a run has finished, not while one is going. The Arabic panel's lines were read on a window
    /// with a run in progress, and a run in progress has no decision line under it: the count of decision lines read was
    /// zero, and a zero count is a green that read nothing. The five rule names in that line are the window's words now,
    /// and the only screen that can show them is one whose run has finished.
    /// </summary>
    private readonly bool _panelAfterRun;
    private readonly bool _selfTest;
    private bool _captured;
    private bool _hotkeysReady;
    private HookRecorder? _teaching;

    /// <summary>The watch that turns what a person repeats into a suggestion, and the pieces that cut it into tasks.</summary>
    private HookRecorder? _watching;
    private Dastur.Core.Learning.SessionSegmenter? _segments;
    private Dastur.Core.Learning.Observer? _observer;
    private Dastur.Core.Learning.ProposalStore? _proposals;
    private System.Windows.Forms.Timer? _idleFlush;
    private readonly object _watchGate = new();
    private readonly int _observeGapMs;
    private bool _observing;
    private DateTime _lastWatched = DateTime.MinValue;

    /// <summary>
    /// The key that ends a lesson from anywhere. A person who presses Teach and then works in another window has no way
    /// back to the Stop button without leaving what they are doing, and the command line has had this chord since the
    /// first recorder. The same chord in both places, so one habit covers both.
    /// </summary>
    private const string TeachStopChord = "ctrl+alt+q";

    /// <summary>Why the stop key could not be registered, when it could not be: the bar says it rather than going quiet.</summary>
    private string _teachStopProblem = "";

    /// <summary>
    /// A model address the check starts itself, so the Test button can be proved to say yes as well as no. Empty in a
    /// real window: a person's own model is the only one their Test button should ever reach.
    /// </summary>
    private readonly string _stubModel;
    private GlobalHotkeys? _hotkeys;
    private readonly Dictionary<string, string> _hotkeyProblems = new();
    private readonly Dictionary<string, string> _scheduleNext = new();
    // The same thing as an instant, so the window can say "in 3 hours" in its own language instead of showing this
    // machine's date format inside an Arabic sentence.
    private readonly Dictionary<string, string> _scheduleNextAt = new();

    /// <summary>Raised once the page has drawn and its picture has been written, for the Windows run that proves it.</summary>
    public event Action<string>? Captured;

    /// <summary>How many cards the page drew, read from the page itself rather than assumed.</summary>
    public int? CardCount { get; private set; }

    /// <summary>What the page said about a run in progress, read back after the picture's messages were sent.</summary>
    public string LiveBadge { get; private set; } = "";
    public string LiveSteps { get; private set; } = "";
    public string LiveRunHidden { get; private set; } = "";

    /// <summary>How many events the last recording caught: the number that says whether a hand was seen at all.</summary>
    public int? LastRecordedEvents { get; private set; }

    private readonly string? _editTo;
    private readonly string? _askTo;

    /// <summary>
    /// What the ask last saw when it looked: the window in front, and the controls it was given. Written because a run
    /// that says "not kept" for a task that worked has to be diagnosable from the run, and "the word was not on the
    /// screen" is only useful with the screen beside it.
    /// </summary>
    private string _askWindowSeen = "";
    private string _askScreenSeen = "";
    private readonly string? _askGoal;
    private readonly string? _teachTo;
    private bool _teachDone;
    private readonly string? _backgroundTo;
    private bool _backgroundDone;
    private volatile bool _stopRequested;
    private readonly NotifyIcon _tray = new();
    private ContextMenuStrip? _trayMenu;
    private System.Windows.Forms.Timer? _refresh;
    private FileSystemWatcher? _watch;
    private FileSystemWatcher? _parentWatch;
    private int _refreshQueued;
    private bool _reallyExit;
    private bool _toldAboutTray;

    /// <summary>What the first-run seeding did, when it did anything: it is worth knowing a shelf filled itself.</summary>
    private string _seeded = "";

    /// <summary>The sentence the first-run seeding produced, or nothing when the shelf already had a skill.</summary>
    public string Seeded => _seeded;

    /// <summary>Set when the person presses Stop in the ask view, read by the ask loop at its next step.</summary>
    private volatile bool _askStop;

    /// <summary>When this window opened: a failure from before it was closed is not news.</summary>
    private readonly DateTimeOffset _watchingSince = DateTimeOffset.Now;

    /// <summary>The runs already spoken for, so a failure is said once rather than every thirty seconds.</summary>
    private readonly HashSet<string> _toldAbout = new(StringComparer.Ordinal);

    /// <summary>What the window has told the person about, kept so a check can see it happened.</summary>
    public IReadOnlyList<string> NotifiedFailures => _notifiedFailures;

    /// <summary>What the tray last said, so a check can read the words a person would have seen.</summary>
    public string LastNotification => _lastNotification;

    private string _lastNotification = "";

    /// <summary>
    /// The one place a balloon is shown. It records what it said before showing it, because the tray itself is drawn by
    /// Windows and cannot be read back: a check that cannot see the notification would otherwise be checking nothing.
    /// </summary>
    private void ShowNotification(string title, string body, ToolTipIcon icon)
    {
        _lastNotification = title + " | " + body;
        try { _tray.ShowBalloonTip(8000, title, body, icon); } catch { }
    }
    private readonly List<string> _notifiedFailures = new();

    /// <summary>The skill the last notification was about, so clicking the notification opens that skill.</summary>
    /// <summary>
    /// The release file the window asks about. A path in the check's stub, the repository's own file otherwise.
    /// </summary>
    private readonly string _updateUrl;

    /// <summary>Where the update check writes what it proved, when a check asked for it.</summary>
    private readonly string? _updateTo;

    /// <summary>One ask at a time: the page can ask again while an answer is in flight, and two answers race.</summary>
    private bool _updateChecking;

    /// <summary>The newest release the app has heard about, or nothing. Read by the bridge, so it survives a redraw.</summary>
    private Dastur.Core.Updates.Release? _release;

    /// <summary>The address the window handed the app when a person pressed Get it, for the check to read.</summary>
    private string _updateOpened = "";

    private string? _notifiedSkillId;

    /// <summary>What this launch did about the Startup folder, and what it was told to go on.</summary>
    private string _startupAction = "none";

    /// <summary>What the Ask box did with no model: a task sentence starts a recording, a question keeps the refusal.</summary>
    private bool _askNoModelTaught;
    private string _askNoModelName = "";

    /// <summary>What the last look at the timetables found, for the report: how many were judged, and what came of it.</summary>
    private int _missedExamined;
    private readonly List<string> _missedFound = new();
    private readonly List<string> _missedSaid = new();
    private readonly List<string> _missedUnreadable = new();
    private int _missedHeldForReview;
    private bool _editDone;

    /// <summary>Whether a place was read from this library when the window opened, and whether the person has moved or
    /// resized it since. Both false means there is nothing of theirs to write down.</summary>
    private readonly bool _placementLoaded;
    private bool _placementTouched;
    private bool _windowShown;

    /// <summary>The folder a person named on the command line that is not there. Nothing is created for it.</summary>
    private readonly string? _missingRoot;

    /// <summary>Only for the check: throw on the window's thread on purpose, once the page is up.</summary>
    private readonly bool _crashOnPurpose;

    private bool _crashedOnPurpose;
    private bool _updateDone;
    private bool _askDone;
    private bool _refuseDone;
    private readonly string? _refuseTo;
    private bool _ceilingDone;
    private readonly string? _ceilingTo;
    private bool _saveDone;
    private readonly string? _saveTo;
    private bool _notifyDone;
    private readonly string? _notifyTo;
    private bool _windowFailDone;
    private bool _secretDone;
    private readonly string? _windowFailTo;
    private readonly string? _secretTo;
    private bool _assertDone;
    private readonly string? _assertTo;
    private bool _presentDone;
    private readonly string? _presentTo;
    private bool _textDone;
    private readonly string? _textTo;
    private bool _windowAssertDone;
    private readonly string? _windowAssertTo;
    private bool _processDone;
    private readonly string? _processTo;
    private bool _fileDone;
    private readonly string? _fileTo;
    private bool _nearDone;
    private readonly string? _nearTo;
    private bool _whereDone;
    private readonly string? _whereTo;
    private bool _byIdDone;
    private readonly string? _byIdTo;
    private bool _byNameDone;
    private readonly string? _byNameTo;
    private bool _movedDone;
    private readonly string? _movedTo;
    private bool _windowMovedDone;
    private readonly string? _windowMovedTo;
    private bool _windowRightDone;
    private readonly string? _windowRightTo;
    private bool _learnedDone;
    private readonly string? _learnedTo;
    private bool _waitingDone;
    private readonly string? _waitingTo;
    private bool _helpDone;
    private readonly string? _helpTo;
    private bool _shelfDone;
    private bool _verdictDone;
    private readonly string? _shelfTo;
    private readonly string? _verdictTo;
    private bool _freshDone;
    private bool _emptyDone;
    private bool _askKeptDone;
    private readonly string? _freshTo;
    private bool _narrowDone;
    private readonly string? _narrowTo;
    private readonly string? _emptyTo;
    private readonly bool _noSeed;
    private readonly string? _askKeptTo;
    /// <summary>The window the ask decided to work on, and the one it saw in front, as the run saw them.</summary>
    private string _askWorkingSeen = "";
    /// <summary>Where the note is read back from, and what it should hold, when a check names them instead of taking
    /// them from the kept skill. A leg that asks a real model may end with no kept skill at all, and the read-back has
    /// to work in exactly that case.</summary>
    private readonly string? _readbackProcess;
    private readonly string? _readbackExpect;
    private readonly IReadOnlyList<(string Name, string Expected)> _readbackFields;

    public MainForm(SkillLibrary library, string? captureTo = null, bool liveDemo = false, string? editTo = null,
        string? askTo = null, string? askGoal = null, string? teachTo = null, string? backgroundTo = null,
        string? watchTo = null, string? shownTo = null, string? viewTo = null, string? lang = null,
        string? trayTo = null, string? stubModel = null, int? observeGapMs = null, string? machineLang = null,
        string? updateUrl = null, string? updateTo = null, bool crashOnPurpose = false, Size? forcedSize = null,
        bool ignoreMinimum = false, string? missingRoot = null, bool panelAfterRun = false, string? positionTo = null,
        string? refuseTo = null, string? ceilingTo = null, string? saveTo = null, string? notifyTo = null,
        string? windowFailTo = null, string? secretTo = null, string? assertTo = null, string? presentTo = null, string? textTo = null,
        string? windowAssertTo = null, string? processTo = null, string? fileTo = null, string? nearTo = null,
        string? whereTo = null, bool selfTest = false, string? byIdTo = null, string? byNameTo = null,
        string? movedTo = null, string? windowMovedTo = null, string? windowRightTo = null, string? learnedTo = null,
        string? waitingTo = null, string? helpTo = null, string? shelfTo = null, string? verdictTo = null, string? freshTo = null,
        string? narrowTo = null,
        string? emptyTo = null,
        bool noSeed = false,
        string? askKeptTo = null,
        string? readbackProcess = null,
        string? readbackExpect = null,
        IReadOnlyList<(string Name, string Expected)>? readbackFields = null)
    {
        _missingRoot = string.IsNullOrWhiteSpace(missingRoot) ? null : missingRoot;
        _crashOnPurpose = crashOnPurpose;
        _updateUrl = string.IsNullOrWhiteSpace(updateUrl) ? Dastur.Core.Updates.UpdateCheck.DefaultUrl : updateUrl;
        _updateTo = updateTo;
        _observeGapMs = observeGapMs is > 0 ? observeGapMs.Value : 90_000;
        _trayTo = trayTo;
        _stubModel = stubModel ?? "";
        // What the machine speaks, unless a check says otherwise: a runner's Windows is English, and the Arabic
        // default has to be provable somewhere.
        _lang = Dastur.Core.Store.ModelSettings.ResolveLanguage(
            lang,
            Dastur.Core.Store.ModelSettings.Load(library.Root).Language,
            machineLang ?? System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        _teachTo = teachTo;
        _refuseTo = refuseTo;
        _ceilingTo = ceilingTo;
        _saveTo = saveTo;
        _notifyTo = notifyTo;
        _windowFailTo = windowFailTo;
        _secretTo = secretTo;
        _assertTo = assertTo;
        _presentTo = presentTo;
        _textTo = textTo;
        _windowAssertTo = windowAssertTo;
        _processTo = processTo;
        _fileTo = fileTo;
        _nearTo = nearTo;
        _whereTo = whereTo;
        _byIdTo = byIdTo;
        _byNameTo = byNameTo;
        _movedTo = movedTo;
        _windowMovedTo = windowMovedTo;
        _windowRightTo = windowRightTo;
        _learnedTo = learnedTo;
        _waitingTo = waitingTo;
        _helpTo = helpTo;
        _shelfTo = shelfTo;
        _verdictTo = verdictTo;
        _freshTo = freshTo;
        _narrowTo = narrowTo;
        _emptyTo = emptyTo;
        _noSeed = noSeed;
        _askKeptTo = askKeptTo;
        _readbackProcess = readbackProcess;
        _readbackExpect = readbackExpect;
        _readbackFields = readbackFields ?? Array.Empty<(string Name, string Expected)>();
        _backgroundTo = backgroundTo;
        _editTo = editTo;
        _askTo = askTo;
        _askGoal = askGoal;
        _library = library;
        _bridge = new UiBridge(library) { LatestRelease = () => _release };
        _captureTo = captureTo;
        _watchTestTo = watchTo;
        _shownTo = shownTo;
        _viewTo = viewTo;
        _liveDemo = liveDemo;
        _panelAfterRun = panelAfterRun;
        _selfTest = selfTest;
        _positionTo = positionTo;

        Text = Brand.Name(_lang == "ar");

        // Where the window opens: where it was last time if that is still a place a person can reach, otherwise a size
        // that fits this screen. 1440x900 in the middle of a 1024x768 screen - which is what this used to do on the
        // machine the checks run on - is a window whose bottom and right edges are off the display.
        var screen = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        var screens = Screen.AllScreens.Select(s => (s.WorkingArea.X, s.WorkingArea.Y, s.WorkingArea.Width, s.WorkingArea.Height));
        var saved = Dastur.Core.Store.WindowPlacement.Load(_library.Root);
        _placementLoaded = Dastur.Core.Store.WindowPlacement.IsReachable(saved, screens);
        var placement = Dastur.Core.Store.WindowPlacement.IsReachable(saved, screens)
            ? saved
            : Dastur.Core.Store.WindowPlacement.ForScreen(screen.X, screen.Y, screen.Width, screen.Height);

        var (minWidth, minHeight) = Dastur.Core.Store.WindowPlacement.MinimumFor(screen.Width, screen.Height);

        // A size a check asks for. A person drags the window to whatever their screen allows, and the sizes nobody
        // measured are the ones they use, so the audit has to be able to run at one. The minimum is lowered with it:
        // the point is to measure a size the minimum would otherwise refuse, and if the layout breaks there, the
        // minimum is the thing that is wrong.
        if (forcedSize is { } forced)
        {
            // The minimum is the floor the layout can survive, and it stays unless the check asks for it to be ignored -
            // a measurement of a size below the floor, not a smaller window a person could end up with.
            if (ignoreMinimum)
            {
                minWidth = Math.Min(minWidth, forced.Width);
                minHeight = Math.Min(minHeight, forced.Height);
            }
            placement = new Dastur.Core.Store.WindowPlacement
            {
                X = placement.X, Y = placement.Y,
                Width = Math.Max(forced.Width, minWidth), Height = Math.Max(forced.Height, minHeight),
                Maximized = placement.Maximized,
            };
        }

        // A message is not the shelf. The minimum exists so the three-column layout cannot be dragged into a size it
        // cannot draw, and a window that is nearly full size for three sentences reads as a page that failed rather than
        // as the app telling somebody something.
        if (_missingRoot is not null || WebViewMissing())
        {
            minWidth = 360;
            minHeight = 260;
            var wantWidth = Math.Min(620, Math.Max(minWidth, screen.Width - 80));
            var wantHeight = Math.Min(420, Math.Max(minHeight, screen.Height - 80));
            placement = new Dastur.Core.Store.WindowPlacement
            {
                X = screen.X + Math.Max(0, (screen.Width - wantWidth) / 2),
                Y = screen.Y + Math.Max(0, (screen.Height - wantHeight) / 2),
                Width = wantWidth,
                Height = wantHeight,
            };
        }

        MinimumSize = new Size(minWidth, minHeight);
        StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(placement.X, placement.Y, placement.Width, placement.Height);
        if (saved.Maximized && Dastur.Core.Store.WindowPlacement.IsReachable(saved, screens))
            WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(0xF5, 0xF2, 0xEC);

        _web.Dock = DockStyle.Fill;
        Controls.Add(_web);

        // The window is not the program: a hotkey belongs to the process, so closing the window would take the keys
        // with it and a person would press one and get nothing. Closing hides to the tray, and the tray is how the
        // program is quit.
        // Dastur's own icon, not the generic Windows application one: the tray is how a person finds the program when
        // the window is closed, and a row of generic icons is a row nobody can pick out.
        // Before the tray is built, so the menu's own line is the truth from its first draw.
        KeepStartupAsChosen();
        var (trayIcon, iconSource) = AppIcon();
        _tray.Icon = trayIcon;
        TrayIconSource = iconSource;
        _tray.Text = Brand.Name(_lang == "ar");
        _tray.Visible = true;
        // The skills are in the tray too: a program that is always available should let a person see what they have
        // and run one without remembering a key or opening the window.
        var menu = TrayMenu.Build(
            _library.List(),
            skill => _library.HotkeyFor(skill.Id),
            // Off the UI thread: a run drives another window and blocks while it waits, and a menu item that blocks
            // would freeze the window and hold the menu open for as long as the run takes.
            skill => _ = Task.Run(() => RunSkill(skill.Id, trigger: "tray")),
            () =>
            {
                Show();
                WindowState = FormWindowState.Normal;
                Activate();
            },
            Quit, _lang == "ar", StartupLink.IsOn(), ToggleStartup);
        _trayMenu = menu;
        // A warning that cannot be acted on is half a warning: clicking it opens the window on the skill it was about.
        _tray.BalloonTipClicked += (_, _) =>
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            if (_notifiedSkillId is { Length: > 0 }) Post(new { type = "select", id = _notifiedSkillId });
        };
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) =>
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        };

        FormClosing += (_, e) =>
        {
            // Where the window was, kept for next time. Saved on the way out, whether that is to the tray or to exit.
            RememberPlacement();
            if (_reallyExit) return;
            e.Cancel = true;
            Hide();
            if (!_toldAboutTray)
            {
                _toldAboutTray = true;
                var arabic = _lang == "ar";
                ShowNotification(Dastur.Core.Notify.TrayText.StillRunningTitle(arabic),
                    Dastur.Core.Notify.TrayText.StillRunningBody(arabic), ToolTipIcon.Info);
            }
        };

        // The window is moved and resized by the person, not by the constructor: the first Bounds are set before it is
        // ever on screen, and counting those as theirs would make every launch write a place file.
        Shown += (_, _) => _windowShown = true;
        Resize += (_, _) => { if (_windowShown) _placementTouched = true; };
        Move += (_, _) => { if (_windowShown) _placementTouched = true; };

        Load += async (_, _) => await StartAsync();
    }

    private async Task StartAsync()
    {
        try
        {
            // One sentence, worked out before the page asks for anything: a library with no settings file of its own
            // looks exactly like a first run, and a person who moved their library has a model set up that the window
            // is about to say is not there. What is named is the folder this program opened last time - written down by
            // the program itself, never searched for. It has to be here, before the page is drawn: the page reads the
            // state once at the start, and a sentence set afterwards would sit in the app and never reach the screen.
            // The folder a person named is not there: the page says so, in the app's own face, and nothing is written.
            if (_missingRoot is not null)
            {
                _bridge.LibraryMissing = true;
                _bridge.LibraryMissingPath = _missingRoot;
            }

            var previousLibrary = Dastur.Core.Store.LastLibrary.Read();
            var hasSettings = File.Exists(Dastur.Core.Store.ModelSettings.PathFor(_library.Root));
            if (!hasSettings && previousLibrary is not null && !Dastur.Core.Store.LastLibrary.Same(previousLibrary, _library.Root))
                _bridge.LibraryNote = $"This library has no settings of its own, and the last one Dastur opened was at {previousLibrary}.";
            Dastur.Core.Store.LastLibrary.Write(_library.Root);

            // The first skill a person sees is written here, before the page is drawn, so the shelf they open has a
            // card on it rather than an empty state. It is written for the Notepad on this machine, which is the part
            // a shipped sample cannot know. The installer used to do this, but an elevated setup with a hidden window
            // is not where a desktop program should be started from: here it runs as the person, in their session.
            // Not while a check is driving the window: those open their own programs, and a Notepad appearing under a
            // teaching check would be the app interfering with the thing it is being measured on.
            var checking = _editTo is not null || _askTo is not null || _teachTo is not null || _backgroundTo is not null
                || _updateTo is not null;

            // The first skill is written for the Notepad on this machine, and reading its editor takes a moment: the app
            // used to do that before showing anything, so a person's first launch was a wait with no window at all -
            // up to twelve seconds of nothing, which reads as a program that did not start. It is written after the
            // window is up now, and the shelf shows the card when it lands. A check that photographs the page still
            // waits for it, because a picture of a shelf that is about to have a card on it proves nothing.
            var seedBeforePage = _captureTo is not null;
            if (!checking && seedBeforePage && _missingRoot is null && !_noSeed) await SeedIfEmptyAsync();

            // The one thing Dastur needs that Windows may not have. It is free, it is Microsoft's, and a person can put
            // it right in a minute - so the window says so in a sentence of its own instead of showing the words the
            // runtime library uses, which is what it did before this.
            if (WebViewMissing())
            {
                ShowWebViewMissing("this machine has no WebView2 runtime");
                return;
            }

            // A folder that was named and is not there is drawn by the page, not by a panel of the platform's controls:
            // the page can still draw, and this is a fault handled rather than a page that failed.

            await StartPageAsync();

            if (!checking && !seedBeforePage && _missingRoot is null && !_noSeed) await SeedIfEmptyAsync();

            // The watch was left on the last time the window was open, so it starts again without anyone pressing
            // anything. It is off for everyone who never turned it on.
            if (Dastur.Core.Store.ModelSettings.Load(_library.Root).Observe) StartWatching();

            // A card that says "every day at 09:00" is a promise, and the promise is kept by a task in Windows. A task
            // that went away - an uninstall sweep, a person tidying up in Task Scheduler, a library that moved - leaves
            // the card lying. In the background, so the window is not waiting on schtasks to open.
            _timetableWork = Task.Run(() =>
            {
                try
                {
                    var check = Dastur.Windows.ScheduledTimetables.Reconcile(_library, ScheduledExecutable());
                    lock (_timetableNotes)
                    {
                        _timetableExamined = check.Examined;
                        _timetablePutBack = check.PutBack.ToList();
                        // The report keeps the same shape it always had - "skill: what Windows said" - so the
                        // evidence a check reads does not change under it just because the title learned the name.
                        _timetableProblems = check.Problems.Select(p => $"{p.SkillId}: {p.Detail}").ToList();
                    }
                    if (check.Problems.Count > 0)
                    {
                        try
                        {
                            // The headline names the skill: a toast is gone in seconds and it arrives over whatever the
                            // person was doing, so "a timetable" with no subject is the one line they cannot act on.
                            ShowNotification(
                                Dastur.Core.Notify.TrayText.TimetableTitle(_lang == "ar", TimetableNames(check.Problems)),
                                Dastur.Core.Notify.TrayText.TimetableBody(
                                    _lang == "ar", check.Problems.Count,
                                    string.Join("; ", check.Problems.Take(3).Select(p => $"{p.SkillId}: {p.Detail}"))),
                                ToolTipIcon.Warning);
                        }
                        catch { }
                    }
                }
                catch { }
            });
        }
        catch (Exception ex)
        {
            // A window that cannot start its page used to sit there empty and say nothing. Now it says what went
            // wrong, and the selftest writes it down.
            if (_captureTo is not null)
            {
                try { File.WriteAllText(_captureTo + ".error.txt", ex.ToString()); } catch { }
            }

            // A runtime that is not there and a page that will not draw are two different things to a person: one is a
            // free download, the other is a fault worth reporting. They get different words.
            if (LooksLikeMissingRuntime(ex))
            {
                ShowWebViewMissing(ex.Message);
                return;
            }

            Controls.Clear();
            Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(0xB4, 0x2D, 0x2D),
                Padding = new Padding(24),
                Text = "Dastur could not start its page." + Environment.NewLine + Environment.NewLine + ex.Message,
            });

            if (_captureTo is not null) Captured?.Invoke(_captureTo + ".error.txt");
        }
    }

    /// <summary>Where Microsoft gives out the runtime a Windows machine may not have.</summary>
    public const string WebViewAddress = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";

    /// <summary>
    /// Whether this machine can draw a WebView2 at all. Asked of the runtime library rather than guessed from a folder:
    /// the runtime can be installed for one person or for the machine, and the library is the only thing that knows
    /// which of those happened.
    /// </summary>
    private static bool WebViewMissing()
    {
        try { return string.IsNullOrWhiteSpace(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
        catch { return true; }
    }

    /// <summary>
    /// Whether a failure is the runtime not being there, rather than the page being broken. A machine without it throws
    /// from the first call that needs it, and the sentence inside that exception is written for somebody reading a log.
    /// </summary>
    private static bool LooksLikeMissingRuntime(Exception? ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is WebView2RuntimeNotFoundException) return true;
            var said = e.Message ?? "";
            if (said.Contains("webview2 runtime", StringComparison.OrdinalIgnoreCase)) return true;
            if (said.Contains("compatible webview2", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    /// <summary>
    /// What a person sees instead of a blank window. It says what is missing, that it is free and made by Microsoft,
    /// and where to get it - with the address as something they can click, and as something they can read out if they
    /// would rather type it. The check reads the report and photographs the window: the words have to be these words,
    /// and the picture is what a person would actually see.
    /// </summary>
    private void ShowWebViewMissing(string why)
    {
        const string sentence =
            "Dastur needs Microsoft's WebView2 runtime to draw its window, and this machine does not have it.";
        const string detail =
            "It is free, it is made by Microsoft, and it comes with Windows 11 and with Windows 10 that has been kept up " +
            "to date. Install it once, then open Dastur again.";

        Controls.Clear();
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(32, 28, 32, 24),
            BackColor = Color.FromArgb(0xF5, 0xF2, 0xEC),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        // The text, the address, and the button under them: one block a person reads top to bottom and then closes.
        // The button in the far corner of an otherwise empty window is what a program that gave up looks like.
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label Line(string text, float size, bool bold, Color ink)
        {
            var label = new Label
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(Math.Max(320, ClientSize.Width - 80), 0),
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = ink,
                Margin = new Padding(0, 0, 0, 10),
            };
            return label;
        }

        panel.Controls.Add(Line(Brand.Name(_lang == "ar"), 16f, true, Color.FromArgb(0x2B, 0x2B, 0x2B)), 0, 0);
        panel.Controls.Add(Line(sentence, 11f, false, Color.FromArgb(0x2B, 0x2B, 0x2B)), 0, 1);
        panel.Controls.Add(Line(detail, 9.5f, false, Color.FromArgb(0x55, 0x55, 0x55)), 0, 2);

        var link = new LinkLabel
        {
            Text = WebViewAddress,
            AutoSize = true,
            Font = new Font("Segoe UI", 10f),
            LinkColor = Color.FromArgb(0x1F, 0x5F, 0xA8),
            Margin = new Padding(0, 0, 0, 10),
        };
        link.LinkClicked += (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(WebViewAddress) { UseShellExecute = true }); }
            catch { }
        };
        panel.Controls.Add(link, 0, 3);

        // Dastur's own button, not the platform's: a grey stock control in a window that is otherwise the app's face is
        // the complaint that put another installer's exit prompt on the list. This one is flat, dark and white on it,
        // the same as the page's primary button.
        var close = new Button
        {
            Text = "Close",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0x2B, 0x2B, 0x2B),
            ForeColor = Color.White,
            Padding = new Padding(16, 6, 16, 6),
            Margin = new Padding(0, 12, 0, 0),
        };
        close.FlatAppearance.BorderSize = 0;
        close.Click += (_, _) => Quit();
        panel.Controls.Add(close, 0, 4);

        Controls.Add(panel);

        // The words have to be the words: a picture of a panel proves it was drawn, not what it said.
        var report = new Dictionary<string, object?>
        {
            ["shown"] = false,
            ["runtimeMissing"] = true,
            ["message"] = sentence,
            ["detail"] = detail,
            ["address"] = WebViewAddress,
            ["why"] = why,
        };
        foreach (var path in new[] { _shownTo, _captureTo })
        {
            if (path is null) continue;
            try { File.WriteAllText(path + ".json", JsonSerializer.Serialize(report)); } catch { }
        }
    }

    /// <summary>
    /// What a person sees when the folder they named is not there. It does not make one: a new empty library beside a
    /// moved one is worse than a sentence, because it looks like their skills were lost rather than like the folder was
    /// not found. The usual library is one sentence away, and the address of the one they named is in the text.
    /// </summary>
    private void ShowMissingLibrary(string path)
    {
        Controls.Clear();
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(32, 28, 32, 24),
            BackColor = Color.FromArgb(0xF5, 0xF2, 0xEC),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++) panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label Line(string text, float size, bool bold, Color ink)
        {
            var label = new Label
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(Math.Max(320, ClientSize.Width - 80), 0),
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = ink,
                Margin = new Padding(0, 0, 0, 10),
            };
            return label;
        }

        panel.Controls.Add(Line(Brand.Name(_lang == "ar"), 16f, true, Color.FromArgb(0x2B, 0x2B, 0x2B)), 0, 0);
        panel.Controls.Add(Line("There is no folder at this address, so Dastur did not open a library.", 11f, false,
            Color.FromArgb(0x2B, 0x2B, 0x2B)), 0, 1);
        // The address in the same ink as the rest of the sentence: there is nothing at it to open, and a folder shown
        // in a link's blue is a control a person clicks and gets nothing from.
        panel.Controls.Add(Line(path, 10f, false, Color.FromArgb(0x2B, 0x2B, 0x2B)), 0, 2);
        panel.Controls.Add(Line("Nothing was created there and nothing was taken away. If your skills are in another " +
                                "folder, open Dastur without one to use the library in your own profile, or start it " +
                                "with the folder your skills are in.", 9.5f, false, Color.FromArgb(0x55, 0x55, 0x55)), 0, 3);

        var close = new Button { Text = "Close", AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
        close.Click += (_, _) => Quit();
        panel.Controls.Add(close, 0, 4);

        Controls.Add(panel);

        var report = new Dictionary<string, object?>
        {
            ["shown"] = false,
            ["libraryMissing"] = true,
            ["path"] = path,
            ["created"] = Directory.Exists(path),
        };
        foreach (var target in new[] { _shownTo, _captureTo })
        {
            if (target is null) continue;
            try { File.WriteAllText(target + ".json", JsonSerializer.Serialize(report)); } catch { }
        }
    }

    private async Task StartPageAsync()
    {
        // A check that starts several instances in a row must not have one of them block the next: a single WebView2
        // profile directory belongs to one process at a time, and a second instance meeting it loads no page at all -
        // which reads as a run that never finished. Under a self-test switch each process gets its own directory, so a
        // leftover instance costs nothing. A person's own window keeps the one directory, because that is where their
        // sign-ins and settings live.
        var dataDir = _selfTest
            ? Path.Combine(Path.GetTempPath(), "dastur-webview-selftest-" + Environment.ProcessId)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dastur", "webview");
        Directory.CreateDirectory(dataDir);
        var environment = await CoreWebView2Environment.CreateAsync(null, dataDir);

        await _web.EnsureCoreWebView2Async(environment);
        _web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        _web.CoreWebView2.Settings.IsStatusBarEnabled = false;
        _web.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;

        // The page is served from disk under its own origin, so it can use modules and fetch without a server.
        var ui = Path.Combine(AppContext.BaseDirectory, "ui");
        _web.CoreWebView2.SetVirtualHostNameToFolderMapping("dastur.local", ui, CoreWebView2HostResourceAccessKind.Allow);

        // A scheduled run happens outside this window, in the command line, and a shelf that goes on saying "not run
        // yet" after the 09:00 run is a shelf a person stops trusting. The window re-reads the history while it is
        // open, so a run from anywhere shows up without the person touching anything.
        _refresh = new System.Windows.Forms.Timer { Interval = 30_000 };
        _refresh.Tick += (_, _) => RefreshFromDisk();
        _refresh.Start();

        // And the moment something actually changes on disk. A timer alone means a run that happened somewhere else -
        // a hotkey with the window closed, a scheduled run, the command line - shows up whenever the next tick falls,
        // which is up to half a minute of the shelf saying "not run yet" about something that already ran. The record
        // is on disk, so the disk says when it changed; the timer stays as the backstop for anything the watcher misses.
        EnsureWatcher();

        // And the folder that holds the library. A library that is deleted and put back - by a person tidying up, by a
        // backup, by a script - leaves the watcher above watching a folder that no longer exists, and it never fires
        // again. The parent is the one thing that stays, so it is the one that says when the library has come back.
        try
        {
            var parent = Path.GetDirectoryName(Path.GetFullPath(_library.Root));
            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
            {
                _parentWatch = new FileSystemWatcher(parent)
                {
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName,
                };
                _parentWatch.Created += (_, _) => LibraryMayHaveComeBack();
                _parentWatch.Deleted += (_, _) => LibraryMayHaveComeBack();
                _parentWatch.Renamed += (_, _) => LibraryMayHaveComeBack();
                _parentWatch.Error += (_, _) => LibraryMayHaveComeBack();
                _parentWatch.EnableRaisingEvents = true;
            }
        }
        catch
        {
            // Same as above: the timer is the backstop.
        }

        _web.CoreWebView2.WebMessageReceived += OnMessage;
        // The language is the page's own: it already reads ?lang= from the address, which is how the Arabic layout is
        // previewed in a browser. A photograph of the Arabic window is worth more than a claim that it is bilingual.
        // Before the page is fetched: a local page served from the cache after an update is the old window running new
        // code paths, and it looks exactly like a feature that does not work. Nothing else uses this profile's cache.
        try { await _web.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache); }
        catch { }

        _web.CoreWebView2.Navigate("https://dastur.local/index.html" + (_lang == "ar" ? "?lang=ar" : ""));
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string type;
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            type = doc.RootElement.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
        }
        catch (JsonException)
        {
            return;
        }

        switch (type)
        {
            case "lang":
                // A person who switches the window to Arabic expects the tray to be Arabic too, and to still be Arabic
                // tomorrow. The choice is kept with their settings, and the tray is rebuilt in it.
                try
                {
                    using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                    var chosen = doc.RootElement.TryGetProperty("lang", out var l) ? l.GetString() ?? "" : "";
                    if (chosen is "ar" or "en" && chosen != _lang)
                    {
                        _lang = chosen;
                        var settings = Dastur.Core.Store.ModelSettings.Load(_library.Root);
                        settings.Language = chosen;
                        settings.Save(_library.Root);
                        RefreshTray();
                    }
                }
                catch (JsonException) { }
                break;

            case "state":
                // The first time the page asks for its data, the app also takes ownership of the hotkeys and reads the
                // schedule times: both need the window to exist, and both change what the page is told.
                if (!_hotkeysReady)
                {
                    _hotkeysReady = true;
                    RegisterHotkeys();
                    ReadScheduleTimes();
                }

                // How long the window's own data took to build. This is the number that used to grow with the history:
                // the state read every run of every skill, twice, to show three of them and fifty of them.
                var stateClock = System.Diagnostics.Stopwatch.StartNew();
                var stateJson = _bridge.State();
                LastStateMs = (int)stateClock.ElapsedMilliseconds;
                Post(new { type = "state", state = JsonDocument.Parse(stateJson).RootElement });



                if (_editTo is not null && !_editDone)
                {
                    _editDone = true;
                    // The page has its data; let it draw before the messages arrive, or it is proving nothing.
                    var editTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    editTimer.Tick += async (_, _) =>
                    {
                        editTimer.Stop();
                        editTimer.Dispose();
                        await ProveEditAsync(_editTo);
                    };
                    editTimer.Start();
                }

                if (_backgroundTo is not null && !_backgroundDone)
                {
                    _backgroundDone = true;
                    var backgroundTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    backgroundTimer.Tick += async (_, _) =>
                    {
                        backgroundTimer.Stop();
                        backgroundTimer.Dispose();
                        await ProveBackgroundAsync(_backgroundTo);
                    };
                    backgroundTimer.Start();
                }

                if (_narrowTo is not null && !_narrowDone)
                {
                    _narrowDone = true;
                    var narrowTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    narrowTimer.Tick += async (_, _) =>
                    {
                        narrowTimer.Stop();
                        narrowTimer.Dispose();
                        await ProveWhereAsync(_narrowTo, mode: "narrow");
                    };
                    narrowTimer.Start();
                }

                if (_askKeptTo is not null && !_askKeptDone)
                {
                    _askKeptDone = true;
                    var keptTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    keptTimer.Tick += async (_, _) =>
                    {
                        keptTimer.Stop();
                        keptTimer.Dispose();
                        await ProveAskKeptAsync(_askKeptTo);
                    };
                    keptTimer.Start();
                }

                if (_emptyTo is not null && !_emptyDone)
                {
                    _emptyDone = true;
                    var emptyTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    emptyTimer.Tick += async (_, _) =>
                    {
                        emptyTimer.Stop();
                        emptyTimer.Dispose();
                        await ProveEmptyAsync(_emptyTo);
                    };
                    emptyTimer.Start();
                }

                if (_freshTo is not null && !_freshDone)
                {
                    _freshDone = true;
                    var freshTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    freshTimer.Tick += async (_, _) =>
                    {
                        freshTimer.Stop();
                        freshTimer.Dispose();
                        await ProveFreshAsync(_freshTo);
                    };
                    freshTimer.Start();
                }

                if (_shelfTo is not null && !_shelfDone)
                {
                    _shelfDone = true;
                    var shelfTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    shelfTimer.Tick += async (_, _) =>
                    {
                        shelfTimer.Stop();
                        shelfTimer.Dispose();
                        await ProveShelfAsync(_shelfTo);
                    };
                    shelfTimer.Start();
                }

                if (_verdictTo is not null && !_verdictDone)
                {
                    _verdictDone = true;
                    var verdictTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    verdictTimer.Tick += async (_, _) =>
                    {
                        verdictTimer.Stop();
                        verdictTimer.Dispose();
                        await ProveVerdictAsync(_verdictTo);
                    };
                    verdictTimer.Start();
                }

                if (_helpTo is not null && !_helpDone)
                {
                    _helpDone = true;
                    var helpTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    helpTimer.Tick += async (_, _) =>
                    {
                        helpTimer.Stop();
                        helpTimer.Dispose();
                        await ProveWhereAsync(_helpTo, mode: "help");
                    };
                    helpTimer.Start();
                }

                if (_waitingTo is not null && !_waitingDone)
                {
                    _waitingDone = true;
                    var waitingTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    waitingTimer.Tick += async (_, _) =>
                    {
                        waitingTimer.Stop();
                        waitingTimer.Dispose();
                        await ProveWhereAsync(_waitingTo, mode: "waiting");
                    };
                    waitingTimer.Start();
                }

                if (_learnedTo is not null && !_learnedDone)
                {
                    _learnedDone = true;
                    var learnedTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    learnedTimer.Tick += async (_, _) =>
                    {
                        learnedTimer.Stop();
                        learnedTimer.Dispose();
                        await ProveWhereAsync(_learnedTo, mode: "learned");
                    };
                    learnedTimer.Start();
                }

                if (_windowRightTo is not null && !_windowRightDone)
                {
                    _windowRightDone = true;
                    var windowRightTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    windowRightTimer.Tick += async (_, _) =>
                    {
                        windowRightTimer.Stop();
                        windowRightTimer.Dispose();
                        await ProveWhereAsync(_windowRightTo, mode: "windowright");
                    };
                    windowRightTimer.Start();
                }

                if (_windowMovedTo is not null && !_windowMovedDone)
                {
                    _windowMovedDone = true;
                    var windowMovedTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    windowMovedTimer.Tick += async (_, _) =>
                    {
                        windowMovedTimer.Stop();
                        windowMovedTimer.Dispose();
                        await ProveWhereAsync(_windowMovedTo, mode: "windowmoved");
                    };
                    windowMovedTimer.Start();
                }

                if (_movedTo is not null && !_movedDone)
                {
                    _movedDone = true;
                    var movedTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    movedTimer.Tick += async (_, _) =>
                    {
                        movedTimer.Stop();
                        movedTimer.Dispose();
                        await ProveWhereAsync(_movedTo, mode: "moved");
                    };
                    movedTimer.Start();
                }

                if (_byNameTo is not null && !_byNameDone)
                {
                    _byNameDone = true;
                    var byNameTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    byNameTimer.Tick += async (_, _) =>
                    {
                        byNameTimer.Stop();
                        byNameTimer.Dispose();
                        await ProveWhereAsync(_byNameTo, mode: "byname");
                    };
                    byNameTimer.Start();
                }

                if (_byIdTo is not null && !_byIdDone)
                {
                    _byIdDone = true;
                    var byIdTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    byIdTimer.Tick += async (_, _) =>
                    {
                        byIdTimer.Stop();
                        byIdTimer.Dispose();
                        await ProveWhereAsync(_byIdTo, mode: "byid");
                    };
                    byIdTimer.Start();
                }

                if (_whereTo is not null && !_whereDone)
                {
                    _whereDone = true;
                    var whereTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    whereTimer.Tick += async (_, _) =>
                    {
                        whereTimer.Stop();
                        whereTimer.Dispose();
                        await ProveWhereAsync(_whereTo);
                    };
                    whereTimer.Start();
                }

                if (_nearTo is not null && !_nearDone)
                {
                    _nearDone = true;
                    var nearTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    nearTimer.Tick += async (_, _) =>
                    {
                        nearTimer.Stop();
                        nearTimer.Dispose();
                        await ProveNearAsync(_nearTo);
                    };
                    nearTimer.Start();
                }

                if (_fileTo is not null && !_fileDone)
                {
                    _fileDone = true;
                    var fileTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    fileTimer.Tick += async (_, _) =>
                    {
                        fileTimer.Stop();
                        fileTimer.Dispose();
                        await ProveAssertAsync(_fileTo, mode: "file");
                    };
                    fileTimer.Start();
                }

                if (_processTo is not null && !_processDone)
                {
                    _processDone = true;
                    var processTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    processTimer.Tick += async (_, _) =>
                    {
                        processTimer.Stop();
                        processTimer.Dispose();
                        await ProveAssertAsync(_processTo, mode: "process");
                    };
                    processTimer.Start();
                }

                if (_windowAssertTo is not null && !_windowAssertDone)
                {
                    _windowAssertDone = true;
                    var windowAssertTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    windowAssertTimer.Tick += async (_, _) =>
                    {
                        windowAssertTimer.Stop();
                        windowAssertTimer.Dispose();
                        await ProveAssertAsync(_windowAssertTo, mode: "window");
                    };
                    windowAssertTimer.Start();
                }

                if (_textTo is not null && !_textDone)
                {
                    _textDone = true;
                    var textTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    textTimer.Tick += async (_, _) =>
                    {
                        textTimer.Stop();
                        textTimer.Dispose();
                        await ProveAssertAsync(_textTo, mode: "text");
                    };
                    textTimer.Start();
                }

                if (_presentTo is not null && !_presentDone)
                {
                    _presentDone = true;
                    var presentTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    presentTimer.Tick += async (_, _) =>
                    {
                        presentTimer.Stop();
                        presentTimer.Dispose();
                        await ProveAssertAsync(_presentTo, mode: "present");
                    };
                    presentTimer.Start();
                }

                if (_assertTo is not null && !_assertDone)
                {
                    _assertDone = true;
                    var assertTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    assertTimer.Tick += async (_, _) =>
                    {
                        assertTimer.Stop();
                        assertTimer.Dispose();
                        await ProveAssertAsync(_assertTo);
                    };
                    assertTimer.Start();
                }

                if (_secretTo is not null && !_secretDone)
                {
                    _secretDone = true;
                    var secretTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    secretTimer.Tick += async (_, _) =>
                    {
                        secretTimer.Stop();
                        secretTimer.Dispose();
                        await ProveSecretAsync(_secretTo);
                    };
                    secretTimer.Start();
                }
                if (_windowFailTo is not null && !_windowFailDone)
                {
                    _windowFailDone = true;
                    var windowFailTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    windowFailTimer.Tick += async (_, _) =>
                    {
                        windowFailTimer.Stop();
                        windowFailTimer.Dispose();
                        await ProveWindowFailAsync(_windowFailTo);
                    };
                    windowFailTimer.Start();
                }

                if (_notifyTo is not null && !_notifyDone)
                {
                    _notifyDone = true;
                    var notifyTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    notifyTimer.Tick += async (_, _) =>
                    {
                        notifyTimer.Stop();
                        notifyTimer.Dispose();
                        await ProveNotifyAsync(_notifyTo);
                    };
                    notifyTimer.Start();
                }

                if (_saveTo is not null && !_saveDone)
                {
                    _saveDone = true;
                    var saveTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    saveTimer.Tick += async (_, _) =>
                    {
                        saveTimer.Stop();
                        saveTimer.Dispose();
                        await ProveSaveFailedAsync(_saveTo);
                    };
                    saveTimer.Start();
                }

                if (_ceilingTo is not null && !_ceilingDone)
                {
                    _ceilingDone = true;
                    var ceilingTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    ceilingTimer.Tick += async (_, _) =>
                    {
                        ceilingTimer.Stop();
                        ceilingTimer.Dispose();
                        await ProveCeilingAsync(_ceilingTo);
                    };
                    ceilingTimer.Start();
                }

                if (_refuseTo is not null && !_refuseDone)
                {
                    _refuseDone = true;
                    var refuseTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    refuseTimer.Tick += async (_, _) =>
                    {
                        refuseTimer.Stop();
                        refuseTimer.Dispose();
                        await ProveRefusalAsync(_refuseTo);
                    };
                    refuseTimer.Start();
                }

                if (_teachTo is not null && !_teachDone)
                {
                    _teachDone = true;
                    var teachTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    teachTimer.Tick += async (_, _) =>
                    {
                        teachTimer.Stop();
                        teachTimer.Dispose();
                        await ProveTeachAsync(_teachTo);
                    };
                    teachTimer.Start();
                }

                // The check's fault, thrown on the window's thread after the page is up. What is being proved is that
                // the handler writes it down and that the window is still there afterwards.
                if (_crashOnPurpose && !_crashedOnPurpose)
                {
                    _crashedOnPurpose = true;
                    var crashTimer = new System.Windows.Forms.Timer { Interval = 600 };
                    crashTimer.Tick += (_, _) =>
                    {
                        crashTimer.Stop();
                        crashTimer.Dispose();
                        throw new InvalidOperationException("this fault was thrown on purpose, to prove it is written down");
                    };
                    crashTimer.Start();
                }

                if (_updateTo is not null && !_updateDone)
                {
                    _updateDone = true;
                    var updateTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    updateTimer.Tick += async (_, _) =>
                    {
                        updateTimer.Stop();
                        updateTimer.Dispose();
                        await ProveUpdateAsync(_updateTo);
                    };
                    updateTimer.Start();
                }

                if (_positionTo is not null && !_positionDone)
                {
                    _positionDone = true;
                    var positionTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    positionTimer.Tick += async (_, _) =>
                    {
                        positionTimer.Stop();
                        positionTimer.Dispose();
                        await ProvePositionAsync(_positionTo);
                    };
                    positionTimer.Start();
                }

                if (_askTo is not null && !_askDone)
                {
                    _askDone = true;
                    var askTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    askTimer.Tick += async (_, _) =>
                    {
                        askTimer.Stop();
                        askTimer.Dispose();
                        await ProveAskAsync(_askTo);
                    };
                    askTimer.Start();
                }

                // The page has its data. Whether it has drawn is the page's answer, asked for below, not a guess made
                // here: this report used to say "shown" with -1 cards before the shelf had rendered anything, and the
                // picture was taken on the strength of it. A blank window is perfectly still.
                if (_trayTo is not null && !_trayDone)
                {
                    _trayDone = true;
                    var trayTimer = new System.Windows.Forms.Timer { Interval = 1200 };
                    trayTimer.Tick += async (_, _) =>
                    {
                        trayTimer.Stop();
                        trayTimer.Dispose();
                        await ProveTrayAsync(_trayTo);
                    };
                    trayTimer.Start();
                }

                if (_shownTo is not null && !_shownWritten)
                {
                    _shownWritten = true;
                    var shownTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    shownTimer.Tick += async (_, _) =>
                    {
                        shownTimer.Stop();
                        shownTimer.Dispose();
                        await ProveShownAsync(_shownTo);
                    };
                    shownTimer.Start();
                }

                if (_watchTestTo is not null && !_watchTestDone)
                {
                    _watchTestDone = true;
                    var watchTimer = new System.Windows.Forms.Timer { Interval = 900 };
                    watchTimer.Tick += async (_, _) =>
                    {
                        watchTimer.Stop();
                        watchTimer.Dispose();
                        await ProveWatchAsync(_watchTestTo);
                    };
                    watchTimer.Start();
                }

                if (_captureTo is not null && !_captured)
                {
                    _captured = true;
                    // The page has just been handed its data; give it a frame to draw before taking the picture.
                    var timer = new System.Windows.Forms.Timer { Interval = _liveDemo ? 400 : 800 };
                    timer.Tick += async (_, _) =>
                    {
                        timer.Stop();
                        timer.Dispose();

                        // The picture of a run in progress is what proves the page shows steps as they happen: the
                        // same messages the app posts during a real run, sent here and photographed. The other states
                        // are walked through first and then left behind, because the picture the check keeps is the
                        // last one: it has to show the run, on the shelf, not whichever view the walk finished on.
                        if (_liveDemo)
                        {
                            // The teaching bar, so the walk includes what a person sees when they press "Teach a
                            // skill": what is happening, a place to name it, and a way to stop.
                            Post(new { type = "teaching", on = true });
                            await Task.Delay(300);
                            Post(new { type = "teaching", on = false });

                            // The front door: what a person sees when they ask for something in words.
                            Post(new { type = "view", view = "ask" });
                            await Task.Delay(200);
                            Post(new { type = "ask-step", index = 1, text = "setText Edit \"Body\"", ok = true, ms = 41 });
                            Post(new { type = "ask-step", index = 2, text = "click Button \"Save note\"", ok = true, ms = 63 });
                            await Task.Delay(300);

                            // What has run, which on a fresh install is honestly one run.
                            Post(new { type = "view", view = "activity" });
                            await Task.Delay(300);

                            // And back to the shelf, where a run is going: the card of the skill that is running says
                            // so, and the steps appear under the panel as they happen.
                            Post(new { type = "view", view = "skills" });
                            await Task.Delay(200);

                            var liveId = _library.List().FirstOrDefault()?.Id ?? "";
                            var steps = new[]
                            {
                                new { type = "step", id = liveId, index = 1, plain = "open notepad", text = "launch notepad.exe", ok = true, ms = 41 },
                                new { type = "step", id = liveId, index = 2, plain = "wait for notepad to open", text = "wait WindowPresent notepad", ok = true, ms = 63 },
                                new { type = "step", id = liveId, index = 3, plain = "type into \"Text editor\" in notepad", text = "type into Document \"Text editor\" in notepad", ok = true, ms = 38 },
                            };
                            foreach (var step in steps) Post(step);
                            await Task.Delay(300);

                            // Read back what the page says, so the report carries the fact the picture shows: the card
                            // of the running skill says Running, and the steps are listed under it.
                            LiveBadge = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                "(document.querySelector('.card .pill.running')||{}).innerText || ''"), 40);
                            LiveSteps = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                "String(document.querySelectorAll('#live li').length)"), 10);
                            LiveRunHidden = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                "String((document.getElementById('run')||{}).hidden === true)"), 10);
                        }

                        // A run that has finished, before the panel is read. Started the way a person starts it - the
                        // page posts the same message a press on the card posts - and waited for by what the finished run
                        // draws: the decision line under the panel. A run that finds nothing still has one, so this is
                        // the run finishing, not a particular step succeeding.
                        if (_panelAfterRun)
                        {
                            // A skill that has never run. The panel keeps the decisions of the last run, so running the
                            // shelf's own skill would find a decision line already on the screen from an earlier run and
                            // the wait below would return at once: the count would be one before this run had finished,
                            // which is the fault this check exists for. On a card that has never run there is nothing to
                            // find until this run puts it there, and that is what makes the count mean something.
                            CaptureStage = "reading the shelf";
                            var source = _library.List().FirstOrDefault();
                            if (source is null)
                            {
                                CaptureStage = "no skill on the shelf";
                                PanelRunSaid = "there was no skill on the shelf to run";
                            }
                            else
                            {
                                var freshId = "panel-check";
                                // A name of its own, because the card is chosen the way a person chooses it: a press on
                                // the card with that name. Two cards with one name cannot be told apart by a press, and the
                                // first version of this pressed the card that had already run.
                                var freshName = source.Name + " (panel check)";
                                _library.Save(new Skill
                                {
                                    Id = freshId,
                                    Name = freshName,
                                    RecordedAt = DateTimeOffset.Now,
                                    RecordedOn = source.RecordedOn,
                                    Parameters = source.Parameters,
                                    Steps = source.Steps,
                                    Assertions = source.Assertions,
                                    Origin = source.Origin,
                                });
                                CaptureStage = "saved a copy of the shelf's skill";
                                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                                var freshNameJson = JsonSerializer.Serialize(freshName);
                                await WaitForPage("String(document.querySelectorAll('.card').length)",
                                    v => v.Trim('"') is not ("1" or "0" or "-1"), 10_000);
                                CaptureStage = "the card is on the shelf";
                                // The window has to be in front of the thing it is about to drive: a window behind another
                                // program has its page throttled, and a script asked of a throttled page is a step that
                                // never comes back. This is the check bringing its own window forward, not the app hiding.
                                Activate();
                                BringToFront();
                                await Task.Delay(200);
                                // Chosen the way a person chooses it: a press on the card.
                                await _web.CoreWebView2.ExecuteScriptAsync(
                                    "(() => { const cards = [...document.querySelectorAll('.card')];" +
                                    " const c = cards.find((x) => (x.innerText || '').includes(" + freshNameJson + "));" +
                                    " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
                                CaptureStage = "clicked the card";
                                PanelChosen = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                    "(() => { const c = document.querySelector('.card.sel');" +
                                    " return c ? (c.innerText || '').split('\\n')[0] : 'nothing chosen'; })()"), 60);
                                // The panel of a skill that has never run: this has to be zero before the run, or the
                                // count after it is reading a line left over from something else.
                                PanelLinesBeforeRun = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                    "String(document.querySelectorAll('.panel .decision .says').length)"), 10);
                                // How the run itself ended is the first thing to wait for, not the panel: the run's record
                                // is written when it ends, and a run that failed leaves no decision line either. Waiting
                                // for the panel first would have called a broken run "a window that drew nothing".
                                Dastur.Core.History.SkillHistory panelHistory;
                                try
                                {
                                    panelHistory = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                                }
                                catch (Exception ex)
                                {
                                    panelHistory = null!;
                                    PanelRunStatus = "the history could not be read: " + ex.Message;
                                }
                                var panelRunIdJson = JsonSerializer.Serialize(freshId);
                                CaptureStage = "asking for the run";
                                await _web.CoreWebView2.ExecuteScriptAsync(
                                    "window.chrome.webview.postMessage({type:'run',id:" + panelRunIdJson + "})");
                                CaptureStage = "waiting for the run's record";
                                // Three markers, each written where it happens rather than worked out afterwards. The
                                // leg that timed out on 76cdbc1 was still at this stage when its 240-second budget
                                // expired, and the wait below is bounded at 120 - so either it returned and the
                                // continuation never ran, or it never returned at all. Those are different faults and
                                // a report written after the fact cannot tell them apart.
                                PanelWaitSkillId = freshId;
                                PanelWaitBegan = DateTimeOffset.Now.ToString("HH:mm:ss.fff");
                                // Read first, then sleep, and keep reading: a record written between the wait beginning
                                // and its first sleep is seen by the first read, which is the case that produced the
                                // 240-second give-up on the Arabic panel leg - the run finished 30 ms after the wait
                                // began, and the wait reported neither a return nor an expiry.
                                var waited = panelHistory is null
                                    ? new Dastur.Core.History.RunRecordWaitResult(false, false, 0, 0, "the history could not be read", null, null)
                                    : await Dastur.Core.History.RunRecordWait.ForAsync(
                                        () => panelHistory.Read(freshId), () => Environment.TickCount64, 120_000, 200);
                                PanelWaitReturned = waited.Returned;
                                PanelWaitExpired = waited.Expired;
                                PanelWaitPolls = waited.Polls;
                                PanelWaitError = waited.Error ?? "";
                                PanelWaitSaid = Dastur.Core.History.RunRecordWait.Said(waited);
                                PanelWaitEnded = DateTimeOffset.Now.ToString("HH:mm:ss.fff");
                                PanelRunWaitMs = (int)waited.ElapsedMs;
                                PanelRunStatus = waited.Record?.Status ?? "no run recorded";
                                CaptureStage = "the run's record is written (" + PanelRunStatus + ")";
                                // And then the line the finished run draws, which the app posts just after the record.
                                CaptureStage = "waiting for the decision line";
                                await WaitForPage(
                                    "String(document.querySelectorAll('.panel .decision .says').length)",
                                    v => v.Trim('"') != "0", 15_000);
                                CaptureStage = "the decision line is drawn";

                                PanelRunSaid = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                    "(() => { const b = document.querySelector('.card.sel .pill');" +
                                    " const l = document.querySelector('.panel .decision .says');" +
                                    " return (b ? b.innerText.trim() : 'no card badge') + ' | ' +" +
                                    " (l ? l.innerText.replace(/\\s+/g,' ').trim() : 'no decision line'); })()"), 200);

                                // And a run that does not happen. A refusal leaves no record, so the panel would show the
                                // run before it and a person would see a skill that looks like it worked when the last
                                // thing asked of it never started. Asked for the way a person asks - the page's own run
                                // message, twice, while the first is still going.
                                //
                                // The capture stage is deliberately left where the finished run left it: that stage is what
                                // a give-up report says to explain where it stopped, and a leg that has already succeeded
                                // has no business rewriting it into the name of its own last step.
                                var refusedId = "panel-refused";
                                _library.Save(new Dastur.Core.Model.Skill
                                {
                                    Id = refusedId,
                                    Name = "panel refused",
                                    Steps =
                                    {
                                        new Dastur.Core.Model.Step
                                        {
                                            Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "4000" },
                                        },
                                    },
                                });
                                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                                await WaitForPage("String(document.querySelectorAll('.card').length)",
                                    v => int.TryParse(v.Trim('"'), out var n) && n >= 2, 10_000);
                                var refusedJson = JsonSerializer.Serialize(refusedId);
                                await _web.CoreWebView2.ExecuteScriptAsync(
                                    "(() => { const cards = [...document.querySelectorAll('.card')];" +
                                    " const c = cards.find((x) => (x.innerText || '').includes('panel refused'));" +
                                    " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
                                await _web.CoreWebView2.ExecuteScriptAsync(
                                    "window.chrome.webview.postMessage({type:'run',id:" + refusedJson + "})");
                                await Task.Delay(1200);
                                await _web.CoreWebView2.ExecuteScriptAsync(
                                    "window.chrome.webview.postMessage({type:'run',id:" + refusedJson + "})");
                                // The line is drawn by the page from the state the app sends after a refusal, so this
                                // waits for the element rather than for a sleep long enough to hope.
                                var refusedWaited = 0;
                                string refusedSaid;
                                do
                                {
                                    refusedSaid = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                                        "(() => { const w = document.querySelector('#panelVerdict .why.refused');" +
                                        " return w ? w.innerText.replace(/\\s+/g,' ').trim() : ''; })()"), 200);
                                    if (refusedSaid.Length > 0) break;
                                    await Task.Delay(250);
                                    refusedWaited += 250;
                                } while (refusedWaited < 15_000);
                                PanelRefusedShown = refusedSaid.Length > 0;
                                PanelRefusedSaid = refusedSaid;

                                // And back to the skill the run was about. The panel is a view of one skill, and the rest of
                                // this check reads that skill's decisions: leaving the refused one chosen took the decision
                                // line off the screen and the next assertion failed on an empty string.
                                _library.Delete(refusedId);
                                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                                await WaitForPage("String(document.querySelectorAll('.card').length)",
                                    v => int.TryParse(v.Trim('"'), out var left) && left >= 1, 10_000);
                                await _web.CoreWebView2.ExecuteScriptAsync(
                                    "(() => { const cards = [...document.querySelectorAll('.card')];" +
                                    " const c = cards.find((x) => (x.innerText || '').includes(" + freshNameJson + "));" +
                                    " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
                                await WaitForPage(
                                    "String(document.querySelectorAll('.panel .decision .says').length)",
                                    v => v.Trim('"') != "0", 15_000);
                            }
                        }

                        await CaptureAsync(_captureTo);
                        // The skill this check added is taken off the shelf again: the library is the workflow's, and a
                        // card left in it would change every count the steps after this one make.
                        if (_panelAfterRun) _library.Delete("panel-check");
                    };
                    timer.Start();
                }
                break;

            case "check-answer":
            {
                var id = Field(e.WebMessageAsJson, "id");
                var describes = Field(e.WebMessageAsJson, "describes");
                var said = Field(e.WebMessageAsJson, "answer");
                var answer = Dastur.Core.Replay.CheckAnswers.Parse(said);
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(describes))
                {
                    // Dropped in silence, an answer with no check named looked exactly like an answer that was taken.
                    Post(new { type = "check-answer", id, answer = "failed", said = "the answer did not say which check it was about" });
                    break;
                }
                try
                {
                    var skill = _library.Load(id);
                    if (answer is null)
                    {
                        // Every answer that was not "add" used to be recorded as a decline, so a button renamed on the
                        // page would have written a decision the person never made. An answer the app does not know is
                        // said out loud instead of being turned into one.
                        Post(new { type = "check-answer", id, answer = "failed", said = "unknown answer: " + said });
                        break;
                    }

                    // The change itself lives in Core, where a test walks every answer the enum holds and fails on one
                    // that has no arm. Here the app only saves and says what happened.
                    var done = Dastur.Core.Replay.CheckAnswerApplier.Apply(skill, answer.Value, describes);
                    _library.Save(skill);
                    Post(new
                    {
                        type = "check-answer", id,
                        answer = done.Added ? "added" : "declined",
                        said = done.Said,
                    });
#pragma warning restore CS8509
                }
                catch (Exception ex)
                {
                    Post(new { type = "check-answer", id, answer = "failed", said = ex.Message });
                }
                break;
            }

            case "run":
            {
                var id = Field(e.WebMessageAsJson, "id");
                if (string.IsNullOrWhiteSpace(id)) break;
                _stopRequested = false;
                _ = Task.Run(() => RunSkill(id));
                break;
            }

            case "run-by-position":
            {
                // The step that stopped, run where it was recorded. The whole skill runs again - a run cannot be resumed
                // halfway - and the window is the only place this switch lives, because the person finds out they need
                // it from the step that stopped, not from a setting they have to go looking for.
                var id = Field(e.WebMessageAsJson, "id");
                if (string.IsNullOrWhiteSpace(id)) break;
                _stopRequested = false;
                _ = Task.Run(() => RunSkill(id, "app", RunCeiling.DefaultMs, allowCoordinates: true));
                break;
            }

            case "stop-run":
                // The run asks this before each step, so a stop lands between steps and never in the middle of one:
                // a click half-done is worse than a run that finishes its step and then stops.
                _stopRequested = true;
                break;

            case "teach":
                StartTeaching();
                break;

            case "ask":
                Ask(Field(e.WebMessageAsJson, "goal"));
                break;

            case "stop-ask":
                // A flag rather than a kill: the model call in flight finishes, and the next step boundary ends the run
                // with "you stopped it". Killing a thread mid-call is how a window ends up with nothing to say.
                _askStop = true;
                break;

            case "pick":
            {
                // The person points at the control the step should have used. The window gets out of the way, the click
                // is read from the accessibility tree, and what came back is offered as a change to that one step.
                var id = Field(e.WebMessageAsJson, "id") ?? "";
                var at = int.TryParse(Field(e.WebMessageAsJson, "index"), out var parsed) ? parsed : -1;
                if (id.Length > 0 && at >= 0) _ = PickForStepAsync(id, at);
                break;
            }

            case "retarget":
            {
                // The change is a rewrite of the step, not a correction appended to it: a skill that accumulates "use this
                // instead" overrides is unreadable within a month. What it used before stays in that run's history.
                var id = Field(e.WebMessageAsJson, "id") ?? "";
                var at = int.TryParse(Field(e.WebMessageAsJson, "index"), out var parsed) ? parsed : -1;
                var target = JsonSerializer.Deserialize<ElementTarget>(Field(e.WebMessageAsJson, "target") ?? "null");
                if (id.Length > 0 && at >= 0 && target is not null)
                {
                    Skill? skill = null;
                    try { skill = _library.Load(id); } catch { }
                    if (skill is not null && at < skill.Steps.Count)
                    {
                        var step = skill.Steps[at];
                        var before = step.Target;
                        // The anchor is what lets a replay act without searching, so it is cleared rather than carried:
                        // a control found somewhere else has no anchor on the screen the skill was recorded on.
                        target.AnchorX = null;
                        target.AnchorY = null;
                        step.Target = target;
                        try
                        {
                            _library.Save(skill);
                            Post(new
                            {
                                type = "retargeted", ok = true, id, index = at,
                                said = $"step {at + 1} now uses {Describe(target)}",
                                was = before is null ? "" : Describe(before),
                            });
                        }
                        catch (Exception ex)
                        {
                            step.Target = before;
                            Post(new { type = "retargeted", ok = false, id, index = at, said = ex.Message });
                        }
                    }
                }
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                break;
            }

            case "model-test":
            {
                // Test asks the address one small question, without saving anything: a person who has typed an address
                // and a name has no way to know whether the pair works until a task fails at the end, which is the worst
                // moment to find out. The fields are read here rather than from the saved settings, so Test tests what is
                // on screen. Off the message thread, because the endpoint may take seconds or not answer at all.
                var url = Field(e.WebMessageAsJson, "url") ?? "";
                var name = Field(e.WebMessageAsJson, "name") ?? "";
                _ = Task.Run(() =>
                {
                    var options = new Dastur.Core.Ask.AskModelOptions
                    {
                        BaseUrl = string.IsNullOrWhiteSpace(url) ? "http://localhost:11434/v1" : url.Trim(),
                        Model = name.Trim(),
                        TimeoutSeconds = 20,
                    };
                    var probe = new Dastur.Core.Ask.AskModel(options).Probe();
                    try
                    {
                        BeginInvoke(new Action(() => Post(new
                        {
                            type = "model-tested", ok = probe.Ok, said = probe.Said, ms = probe.Ms,
                            // Which answer this is, so the window says it in its own language rather than in English.
                            code = probe.Code, status = probe.Status,
                        })));
                    }
                    catch { }
                });
                break;
            }

            case "model-save":
            {
                // The address and the name a person typed. Saved next to their skills, never in the repository, and
                // the state goes back so the field shows the address the way it will actually be used.
                var settings = new Dastur.Core.Store.ModelSettings
                {
                    Endpoint = Field(e.WebMessageAsJson, "url") ?? "",
                    Model = Field(e.WebMessageAsJson, "name") ?? "",
                };
                try
                {
                    settings.Save(_library.Root);
                    Post(new { type = "model-saved", ok = true, configured = settings.IsConfigured });
                }
                catch (Exception ex)
                {
                    Post(new { type = "model-saved", ok = false, reason = ex.Message });
                }

                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                break;
            }

            case "goal-check":
            {
                // What the app will be able to do with this ask, said while the person is typing it: the words to put
                // on the screen, and how they would know it worked. Both come from the same reading of the sentence
                // the run uses, so the window cannot promise a check the run will not make.
                var goal = Field(e.WebMessageAsJson, "goal");
                var evidence = GoalEvidence.From(goal ?? "");
                var usable = evidence.Of == GoalEvidence.Kind.ScreenText && evidence.Content.Count > 0;

                // With no model, the guidance is about the recording rather than about the words a model would type:
                // the same sentence the Ask view shows before anything is written, so what is promised while typing is
                // what happens when they press Do it.
                var configured = AskModelOptions.Load(_library.Root).IsConfigured;
                Post(new
                {
                    type = "goal-hint",
                    hint = !configured ? "teachHint" : usable ? "" : "askNeedsWords",
                    why = !configured ? "" : usable ? "" : "askNeedsWordsWhy",
                    of = evidence.Of.ToString(),
                });
                break;
            }

            case "teach-stop":
                StopTeaching(Field(e.WebMessageAsJson, "name"));
                break;

            case "observe":
            {
                // A person turning the watch on or off. The choice is kept, because a switch that forgets is a switch
                // that turns itself on again the next time the window opens.
                var on = string.Equals(Field(e.WebMessageAsJson, "on"), "true", StringComparison.OrdinalIgnoreCase);
                try
                {
                    var settings = Dastur.Core.Store.ModelSettings.Load(_library.Root);
                    settings.Observe = on;
                    settings.Save(_library.Root);
                }
                catch { }

                if (on) StartWatching(); else StopWatching();
                _bridge.Observing = _observing;
                Post(new { type = "observe-state", on = _observing });
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                break;
            }

            case "evidence":
            {
                // A person asking for a picture of every step. It is a setting rather than a rule: a capture costs a
                // moment per step, and a run measured against a bar should not pay for evidence nobody asked for.
                var on = string.Equals(Field(e.WebMessageAsJson, "on"), "true", StringComparison.OrdinalIgnoreCase);
                try
                {
                    var settings = Dastur.Core.Store.ModelSettings.Load(_library.Root);
                    settings.Evidence = on;
                    settings.Save(_library.Root);
                }
                catch { }

                Post(new { type = "evidence-state", on });
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                break;
            }

            case "step-picture":
            {
                // The picture of one step, as a data URL: the page cannot read a file from the runs folder, and sending
                // one picture at a time is the difference between a panel that shows evidence and a page that carries
                // every screenshot of every run in its state.
                var id = Field(e.WebMessageAsJson, "id") ?? "";
                var at = int.TryParse(Field(e.WebMessageAsJson, "index"), out var which) ? which : -1;
                try
                {
                    var run = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"))
                        .Read(id).LastOrDefault();
                    var path = run?.Steps.FirstOrDefault(r => r.Index == at)?.Evidence ?? "";
                    if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    {
                        Post(new { type = "step-picture", id, index = at, ok = false, reason = "there is no picture for this step" });
                        break;
                    }

                    var bytes = File.ReadAllBytes(path);
                    Post(new
                    {
                        type = "step-picture", id, index = at, ok = true,
                        data = "data:image/png;base64," + Convert.ToBase64String(bytes),
                    });
                }
                catch (Exception ex)
                {
                    Post(new { type = "step-picture", id, index = at, ok = false, reason = ex.Message });
                }

                break;
            }

            case "proposal-accept":
            {
                // Yes. The suggestion becomes a skill on the shelf, with the hotkey and schedule fields any other
                // skill has, because it is any other skill from here on.
                var id = Field(e.WebMessageAsJson, "id") ?? "";
                try
                {
                    var skill = _proposals!.Accept(id, _library);
                    Post(new { type = "proposal-answered", id, ok = true, name = skill.Name, skillId = skill.Id });
                }
                catch (Exception ex)
                {
                    Post(new { type = "proposal-answered", id, ok = false, reason = ex.Message });
                }

                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                break;
            }

            case "proposal-dismiss":
            {
                var id = Field(e.WebMessageAsJson, "id") ?? "";
                try
                {
                    _proposals?.Dismiss(id);
                    Post(new { type = "proposal-answered", id, ok = true, name = "", skillId = "" });
                }
                catch (Exception ex)
                {
                    Post(new { type = "proposal-answered", id, ok = false, reason = ex.Message });
                }

                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                break;
            }

            case "rename":
            {
                var id = Field(e.WebMessageAsJson, "id");
                var name = Field(e.WebMessageAsJson, "name");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) break;
                try
                {
                    _library.Rename(id, name.Trim());
                    Post(new { type = "renamed", id, name = name.Trim() });
                    Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                }
                catch (Exception ex)
                {
                    // A save that could not be written is a state with a sentence of its own. The exception's own words
                    // - "The process cannot access the file because it is being used by another process" - are what an
                    // Arabic window printed, because this line was the one place the page showed a message raw.
                    //
                    // The code names the one thing Windows said, not a list of causes the app cannot tell apart: a
                    // sentence offering three explanations it cannot choose between reads as knowledge it does not
                    // have. The folder goes with it so the sentence that claims nothing can still say where.
                    Post(new
                    {
                        type = "renamed", id, ok = false,
                        reasonCode = Dastur.Core.Library.SaveFailure.Code(ex),
                        reason = ex.Message,
                        folder = _library.Root,
                    });
                }
                break;
            }

            // The one thing the "no folder at this address" view does. It is a real window with a real close button of
            // its own, so the person is not left looking for the title bar's.
            case "close":
                Quit();
                break;

            case "delete":
            {
                // Deleting takes the file, the hotkey and the scheduled task with it, and then hands the page a fresh
                // state so the shelf redraws without the card. The confirmation happens in the page, before this runs.
                var id = Field(e.WebMessageAsJson, "id");
                if (string.IsNullOrWhiteSpace(id)) break;
                try
                {
                    // One rule for what removing a skill means, shared with the command line, and the task's answer is
                    // read: a skill whose file went and whose timetable stayed is a half-removed skill, and saying
                    // "deleted" over that is how it stays half-removed.
                    var removal = Dastur.Windows.SkillRemoval.Delete(_library, id);
                    if (removal.Skill)
                    {
                        RegisterHotkeys();
                        ReadScheduleTimes();
                    }
                    Post(new { type = "deleted", id, ok = removal.Skill, timetable = removal.Task, reason = removal.Skill ? null : removal.Detail });
                    Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                }
                catch (Exception ex)
                {
                    Post(new { type = "deleted", id, ok = false, reason = ex.Message });
                }
                break;
            }

            case "hotkey":
            {
                // The page captures the combination; the engine decides whether it is a usable one and whether Windows
                // will give it to us. A chord another program already owns is kept and reported, because "Ctrl Alt 9
                // is taken" is more use than a key that silently does nothing.
                var id = Field(e.WebMessageAsJson, "id");
                var chord = Field(e.WebMessageAsJson, "chord");
                if (string.IsNullOrWhiteSpace(id)) break;
                try
                {
                    if (string.IsNullOrWhiteSpace(chord))
                    {
                        _library.ClearHotkey(id);
                        RegisterHotkeys();
                        Post(new { type = "hotkeySet", id, ok = true, chord = "" });
                    }
                    else
                    {
                        var parsed = HotkeyChord.Parse(chord);
                        _library.SetHotkey(id, parsed.ToString());
                        RegisterHotkeys();
                        if (_hotkeyProblems.TryGetValue(id, out var problem))
                            Post(new { type = "hotkeySet", id, ok = false, chord = parsed.ToString(), reason = problem });
                        else
                            Post(new { type = "hotkeySet", id, ok = true, chord = parsed.ToString() });
                    }

                    Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                }
                catch (Exception ex)
                {
                    Post(new { type = "hotkeySet", id, ok = false, reason = ex.Message });
                }
                break;
            }

            case "schedule":
            {
                // "off", "daily 09:00" or "every 60", the same words the command line takes, so the window and the
                // command line cannot drift apart.
                var id = Field(e.WebMessageAsJson, "id");
                var when = Field(e.WebMessageAsJson, "when");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(when)) break;
                try
                {
                    var scheduler = new WindowsScheduler();
                    if (when.Equals("off", StringComparison.OrdinalIgnoreCase))
                    {
                        scheduler.Delete(id, out _);
                        _library.UpdateIndex(index => index.Schedules.Remove(id));
                        ReadScheduleTimes();
                        Post(new { type = "scheduled", id, ok = true, when = "" });
                    }
                    else
                    {
                        var spec = ScheduleSpec.Parse(when);
                        var exe = ScheduledExecutable();
                        if (!scheduler.Create(id, spec, exe, Path.GetFullPath(_library.Root), out var detail))
                        {
                            Post(new { type = "scheduled", id, ok = false, reason = detail });
                            break;
                        }

                        _library.UpdateIndex(index => index.Schedules[id] = spec.Describe());
                        // Made a moment ago, so its most recent due time is the next occurrence rather than a run that
                        // did not happen - recorded before anything looks at it.
                        try
                        {
                            if (MissedRun.MostRecentDue(spec, DateTime.Now) is { } made)
                                MissedRunStore.Load().Record(id, made);
                        }
                        catch { }
                        ReadScheduleTimes();
                        Post(new { type = "scheduled", id, ok = true, when = spec.Describe() });
                    }

                    Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                }
                catch (Exception ex)
                {
                    Post(new { type = "scheduled", id, ok = false, reason = ex.Message });
                }
                break;
            }

            // The window asks which version exists when it opens. The app answers with its state, so the page draws
            // the answer rather than holding one of its own.
            case "update-check":
                _ = CheckForUpdateAsync();
                break;

            // A person pressed Get it. The address is the one the release file gave, and it is opened in the browser
            // they already have: an update is a download, and the download is where the new installer is.
            case "update-open":
                _updateOpened = Field(e.WebMessageAsJson, "url") ?? "";
                if (_updateTo is null && Uri.TryCreate(_updateOpened, UriKind.Absolute, out var link)
                    && (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = link.AbsoluteUri,
                        UseShellExecute = true,
                    });
                }
                break;

            case "open-library":
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = Path.GetFullPath(_library.Root),
                    UseShellExecute = true,
                });
                break;
        }
    }

    /// <summary>
    /// Runs a skill off the UI thread, because a replay drives another application's window and blocks while it
    /// waits. The result goes back to the page, which redraws from the history rather than from this message.
    /// </summary>
    private void RunSkill(string id, string trigger = "app", int ceilingMs = RunCeiling.DefaultMs,
        bool allowCoordinates = false)
    {
        try
        {
            var skill = _library.Load(id);

            // Each step goes to the page as it happens, so a person watching sees the work rather than a spinner.
            var wantPictures = Dastur.Core.Store.ModelSettings.Load(_library.Root).Evidence;
            // Each step's fields, so the line a person watches arrive during a run is in their language too. Read once,
            // before the run: the file does not change under it, and a lookup per step would be a read per step.
            var stepShapes = skill.Steps.ToDictionary(x => x.Index, x => x.Shape());
            LastRunEvent = "asked to run " + id + " at " + DateTimeOffset.Now.ToString("HH:mm:ss");
            // The record of a refusal is replaced by the run that happens now, whatever it turns out to say.
            _refused.Remove(id);
            var result = new SkillRunner(_library).Run(skill, trigger: trigger,
                healer: null, evidence: wantPictures, shouldStop: () => _stopRequested, onStep: step =>
                {
                    LastRunEvent = $"step {step.Index} finished at {DateTimeOffset.Now:HH:mm:ss}";
                    BeginInvoke(new Action(() => Post(new
                {
                    type = "step",
                    // Which skill this step belongs to: a run started from a key or from outside the window sends steps
                    // too, and the card that is running is the one a person wants to see it on.
                    id,
                    index = step.Index,
                    text = step.Step,
                    plain = step.Plain,
                    shape = stepShapes.TryGetValue(step.Index, out var shape) ? shape : null,
                    ok = step.Ok,
                    ms = step.ElapsedMs,
                })));
                },
                onWaiting: (index, window) =>
                {
                    // Kept where the proof that waits for this run can read it: a timeout should say what the run was
                    // doing rather than that nothing happened.
                    LastRunEvent = $"waiting for step {index} at {DateTimeOffset.Now:HH:mm:ss}";
                    BeginInvoke(new Action(() => Post(new
                    {
                        type = "waiting",
                        id,
                        index,
                        window = window ?? "",
                    })));
                },
                ceilingMs: ceilingMs, allowCoordinates: allowCoordinates);
            LastRunEvent = result.Busy
                ? $"refused at {DateTimeOffset.Now:HH:mm:ss}: another run of it was going"
                : $"finished as {result.Status} at {DateTimeOffset.Now:HH:mm:ss}";
            if (result.Busy)
            {
                // Kept per skill, not as one line about the last thing that happened anywhere: the panel is about the
                // skill on screen, and a refusal of another skill is not news about this one.
                _refused[id] = (DateTimeOffset.Now.ToString("HH:mm:ss"), result.Reason ?? "");
                _bridge.Refused = new Dictionary<string, (string At, string Reason)>(_refused);
            }
            // A run that stood aside for one already going says so in its own words: the status word would read
            // "busy" on the line where a person expects to see whether their skill worked.
            BeginInvoke(new Action(() => Post(result.Busy
                ? new { type = "busy", id, reason = result.Reason }
                : new
                {
                    type = "ran",
                    id,
                    status = result.Status,
                    // A run that cannot say the work happened does not get the page's tick, whatever its steps did.
                    verified = result.Verified && !result.Unverified,
                    ms = result.TotalMs,
                    reason = result.Reason,
                })));
        }
        catch (Exception ex)
        {
            BeginInvoke(new Action(() => Post(new { type = "ran", id, status = "failed", verified = false, ms = 0, reason = ex.Message })));
        }
    }

    /// <summary>
    /// Ask mode from the window: the person says what they want, the model works it out one step at a time on the
    /// screen, the app decides when it is finished, and what worked is kept as a skill. Every step goes to the page as
    /// it happens. No model configured is not a crash: it is a sentence saying so.
    /// </summary>
    private void Ask(string? goal)
    {
        if (string.IsNullOrWhiteSpace(goal))
        {
            Post(new { type = "asked", kept = false, reason = "nothing was asked" });
            return;
        }

        var options = AskModelOptions.Load(_library.Root);
        if (!options.IsConfigured)
        {
            // A question is not a recording. "What is on my screen" cannot be answered by watching the person do it, so
            // it keeps the sentence that says what is missing rather than starting something they did not ask for.
            if (!Dastur.Core.Ask.AskIntent.NamesATask(goal))
            {
                Post(new
                {
                    type = "asked", kept = false,
                    // A token the window has a sentence for, so an Arabic window does not show this in English. The
                    // sentence below stays as the record of what the app said, and as the fallback for a window whose
                    // table has no word for the code.
                    reasonCode = "ask-no-model",
                    reason = "no model is set up yet, so there is nothing to ask. Put an address and a name in the two fields "
                             + "under the box, or teach this one by hand instead",
                });
                return;
            }

            // No model, and the person named a task: do the thing this program is good at. The sentence is kept as the
            // skill's name and the person shows the task once, which is the path that needs no model at all - the steps
            // come from their hands, not from anything guessing.
            _askNoModelTaught = true;
            _askNoModelName = goal.Trim();
            StartTeaching(_askNoModelName);
            Post(new { type = "asked", kept = false, teaching = true, reason = "" });
            // The recording bar lives on the shelf, and the Ask view hides the shelf: a bar that is "shown" inside a
            // hidden page is a person recording with nothing on screen to tell them so. The box has done its job, so the
            // window goes where the recording is.
            Post(new { type = "view", view = "skills" });
            return;
        }

        // Dastur gets out of the way: the thing the person asked about is on the screen behind this window, and a
        // window sitting in front of it is what the model would be looking at instead. It comes back when the run
        // ends, whether it worked or not.
        _askStop = false;
        var asked = System.Diagnostics.Stopwatch.StartNew();
        // The window the person was looking at when they pressed Do it. Taken before the app gets out of the way,
        // because after that the window in front is whatever Windows picks - which on the runner was the app itself,
        // and the run then judged its own window instead of the one it was working on.
        Dastur.Core.Model.WindowInfo? working = null;
        try
        {
            using var look = new UiaObserver();
            working = look.ForegroundWindow();
            // The person presses Do it from this window, so the window in front is this program itself - and a program
            // that is about to step aside cannot work on itself. The window to work on is the one behind it, which is
            // where they were before they opened Dastur. Without this the ask fell back to whatever came forward when
            // the app minimised, which on a machine with a terminal open was the terminal.
            var mine = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
            if (working is null || string.Equals(working.Process, mine, StringComparison.OrdinalIgnoreCase))
            {
                var behind = look.WindowBehind();
                if (behind is not null) working = behind;
            }
        }
        catch { }
        _askWorkingSeen = (working?.Title ?? "") + " / " + (working?.Process ?? "");
        if (working is null)
        {
            // Nothing to work on that is not this program or its installer. Guessing here is what put a model in front
            // of the setup wizard, so the ask stops and says which window it needs rather than picking one.
            Post(new
            {
                type = "asked", kept = false, reasonCode = "ask-nowindow", reasonName = "",
                reason = "the window in front was Dastur, and there was nothing behind it to work on",
                steps = Array.Empty<object>(), evidence = "",
            });
            return;
        }
        WindowState = FormWindowState.Minimized;

        _ = Task.Run(() =>
        {
            try
            {
                using var observer = new UiaObserver();
                using var resolver = new UiaResolver();
                var capture = new ScreenCapture();
                var model = new AskModel(options);
                var session = new AskSession(resolver, new WinDesktop(), new AskOptions(),
                    () =>
                    {
                        var window = observer.ForegroundWindow();
                        _askWindowSeen = (window?.Title ?? "") + " / " + (window?.Process ?? "");
                        return window;
                    },
                    _ => capture.Capture(), ReadControls,
                    window => observer.ControlsFor(window.Process ?? "", window.Title), working);

                IReadOnlyList<Dastur.Core.Model.ElementTarget>? seen = null;
                var lastAimedAt = "";
                IReadOnlyList<Dastur.Core.Model.ElementTarget> ReadControls()
                {
                    var list = observer.Controls();
                    _askScreenSeen = string.Join(" | ", list.Take(40).Select(c => (c.Name ?? "?") + "=" + (c.Value ?? "")));
                    return list;
                }

                AskAction Next(AskContext context)
                {
                    var window = observer.ForegroundWindow();
                    _askWindowSeen = (window?.Title ?? "") + " / " + (window?.Process ?? "");
                    var controls = ReadControls();
                    if (seen is not null)
                    {
                        var changed = ScreenDiff.Between(seen, controls);
                        // "nothing visible changed" on its own leaves a model with nothing to act on, and a small model
                        // answers that by doing the same thing again. When the step before was aimed at a field, the app
                        // says which field and what it holds now - the same fact, from the screen, and something the
                        // model can use instead of repeating itself.
                        var aimedAt = lastAimedAt;
                        context.AlreadyDone.Add("the screen now shows: " + changed +
                            (changed == "nothing visible changed" ? ScreenDiff.AfterNothingChanged(aimedAt, controls) : ""));
                    }
                    seen = controls;
                    var next = model.Next(context, controls, window?.Title ?? "", null);
                    lastAimedAt = next.Target?.Name ?? "";
                    return next;
                }

                FinishAnswer IsDone(AskContext context) =>
                    model.IsDone(context, observer.Controls(), observer.ForegroundWindow()?.Title ?? "");

                // The ask can be stopped by the person, and it stops itself if it has run too long: a model that
                // never answers must not hold the window, which is the same rule a skill run already lives under.
                var result = session.Run(goal!, Next, IsDone, () => _askStop, () => asked.ElapsedMilliseconds);

                foreach (var step in result.Steps)
                {
                    var said = step;
                    BeginInvoke(new Action(() => Post(new
                    {
                        type = "ask-step",
                        index = said.Index + 1,
                        // The window reads the plain sentence; the machine's description of the control stays in the
                        // record, because an automation id is not something a person should ever have to read.
                        plain = Dastur.Core.Ask.AskText.Plainly(said.Action),
                        // A step the app refused was still taken, so it is in the list - but it is not one of the
                        // steps that were kept, and a person counting rows against "2 steps" deserves to see which.
                        refused = said.Refused is not null,
                        text = (said.Executed ? "" : "stopped: ") + said.Action.Kind + " " +
                               (said.Action.Target?.Describe() ?? said.Action.Text ?? ""),
                        ok = said.Executed,
                        ms = said.Ms,
                        // What the step actually resolved and used, so a person can see for themselves that the answer
                        // went to the wrong control. A value typed into a field that takes a secret is never sent: the
                        // count is, because "typed nothing" and "typed nine characters" are different diagnoses.
                        found = said.Found is null ? "" : (said.Found.Name ?? said.Found.AutomationId ?? said.Found.ControlType ?? ""),
                        foundKind = said.Found?.ControlType ?? "",
                        foundWindow = said.Found?.Process ?? "",
                        used = said.UsedSecret ? Dastur.Core.Model.SecretValues.Said(said.UsedChars) : (said.Action.Text ?? ""),
                        usedSecret = said.UsedSecret,
                    })));
                }

                if (result.Status != AskStatus.Done)
                {
                    // What the app could not decide for itself, written down where the person can find it: the safe list
                    // grows from what the app actually asked about, not from what someone imagined it might ask.
                    if (!string.IsNullOrEmpty(result.ReasonCode) && result.ReasonCode.StartsWith("ask-", StringComparison.Ordinal))
                    {
                        Dastur.Core.Ask.AskLedger.Append(_library.Root, result.ReasonCode,
                            result.Pending is null ? "" : result.Pending.Action.Kind.ToString().ToLowerInvariant(),
                            result.Pending?.Action.Target);
                    }
                    BeginInvoke(new Action(() =>
                    {
                        Post(new
                        {
                            type = "asked", kept = false,
                            // The kind of stopping, as a token: the window says what happened in its own language rather
                            // than printing this layer's English at a person reading Arabic. Six kinds, one word each.
                            // The control's own name, when the stop is about one: a question that says which control it is
                            // about is one a person can answer, and the sentence in the window is built from it.
                            reasonName = result.Pending?.Action.Target?.Name ?? "",
                            reasonCode = !string.IsNullOrEmpty(result.ReasonCode) ? result.ReasonCode : result.Status switch
                            {
                                Dastur.Core.Ask.AskStatus.Lost => "ask-lost",
                                Dastur.Core.Ask.AskStatus.GaveUp => "ask-gaveup",
                                Dastur.Core.Ask.AskStatus.Stuck => "ask-stuck",
                                Dastur.Core.Ask.AskStatus.NeedsApproval => "ask-needsapproval",
                                Dastur.Core.Ask.AskStatus.Stopped => "ask-stopped",
                                _ => "ask-failed",
                            },
                            // The sentence, not a status word in front of it: the window already says it was not kept,
                            // and "failed: " before a sentence a person can act on only makes it look like a crash.
                            reason = result.Message ?? "it stopped",
                            // The sentence for a code can be built from what the app saw, and the fact it is built on
                            // is the check's own words: "the check your words gave did not pass: <this>". The window
                            // formats it, so an Arabic window says the frame in Arabic and keeps this as it came.
                            reasonArgs = new { why = result.Message ?? "" },
                            detail = result.Detail ?? "",
                            // What the app decided to look for, and what it saw at each step. The window does not show
                            // it; the check reads it, because a run that says "not kept" has to be diagnosable from the
                            // run rather than from a person watching it.
                            evidence = result.Evidence ?? "",
                            steps = result.Steps.Select(st => new
                            {
                                index = st.Index + 1,
                                said = st.EvidenceSaid ?? "",
                                window = st.WindowAtCheck ?? "",
                                screen = st.ScreenSeen ?? "",
                                done = st.Executed,
                            }).ToList(),
                        });
                        ComeBack();
                    }));
                    return;
                }

                var promotion = SkillPromoter.Promote(result, goal!, _library);
                BeginInvoke(new Action(() =>
                {
                    Post(new
                    {
                        type = "asked",
                        kept = promotion.Promoted,
                        // The id, so the window can offer to run what was just kept instead of sending the person to
                        // the shelf to find it.
                        id = promotion.Skill?.Id ?? "",
                        name = promotion.Skill?.Name ?? "",
                        steps = promotion.Skill?.Steps.Count ?? 0,
                        reason = promotion.Promoted ? "" : promotion.Reason,
                        // Why it was not kept, as a token the window has a sentence for, and the skill's own faults
                        // beside it: the sentence is ours, the faults are the run's account of itself.
                        reasonCode = promotion.Promoted ? "" : promotion.ReasonCode,
                        problems = promotion.Problems,
                        evidence = result.Evidence ?? "",
                        stepEvidence = result.Steps.Select(st => new
                        {
                            index = st.Index + 1, said = st.EvidenceSaid ?? "", window = st.WindowAtCheck ?? "",
                            screen = st.ScreenSeen ?? "", done = st.Executed,
                        }).ToList(),
                    });
                    ComeBack();
                }));
            }
            catch (Exception ex)
            {
                BeginInvoke(new Action(() =>
                {
                    Post(new { type = "asked", kept = false, reason = ex.Message });
                    ComeBack();
                }));
            }
        });
    }

    /// <summary>
    /// Teaching, from the window rather than a terminal. The app watches what the person does, and when they press
    /// Stop it compiles what it saw into a skill and says whether it could be kept and why. Nothing here needs a
    /// command, a flag or a path: that is the whole point of a desktop app.
    /// </summary>
    /// <summary>
    /// Starts watching for a task worth suggesting, at the person's request.
    ///
    /// Everything about it is local: the events come from the same hooks the teach button uses, the suggestion is a
    /// file in the person's own library, and nothing is sent anywhere. It watches only while this is on, and it never
    /// runs what it notices - a suggestion is a card with a Keep button, not an action.
    /// </summary>
    private void StartWatching()
    {
        if (_observing) return;
        try
        {
            _proposals ??= new Dastur.Core.Learning.ProposalStore(Path.Combine(_library.Root, "proposals"));
            _observer = new Dastur.Core.Learning.Observer(
                new Dastur.Core.Learning.ObserverOptions { Enabled = true, IdleGapMs = _observeGapMs },
                _proposals,
                () => _library.List());
            _segments = _observer.NewSession();

            _watching = new HookRecorder();
            _watching.Recorded += OnWatched;
            _watching.Start();
            _observing = true;

            // A task ends when the person stops, not only when the next one starts: without this the third repeat of
            // something is never counted, because counting it needed a fourth thing to happen afterwards.
            _idleFlush = new System.Windows.Forms.Timer { Interval = Math.Clamp(_observeGapMs / 4, 200, 2_000) };
            _idleFlush.Tick += (_, _) =>
            {
                if (_segments is null || _segments.Pending == 0) return;
                if ((DateTime.UtcNow - _lastWatched).TotalMilliseconds < _observeGapMs) return;
                FlushWatch();
            };
            _idleFlush.Start();

            _bridge.PendingProposals = () => _proposals.Pending();
            _bridge.Observing = true;
        }
        catch
        {
            StopWatching();
        }
    }

    private void StopWatching()
    {
        _observing = false;
        try { _idleFlush?.Stop(); _idleFlush?.Dispose(); } catch { }
        _idleFlush = null;

        if (_watching is not null)
        {
            _watching.Recorded -= OnWatched;
            try { _watching.Stop(); _watching.Dispose(); } catch { }
            _watching = null;
        }

        lock (_watchGate)
        {
            _segments = null;
        }

        _observer = null;
        _bridge.Observing = false;
        _bridge.PendingProposals = null;
    }

    /// <summary>One event on its way past, from the hook's own thread. Kept to a copy and a stamp: the hook must not wait.</summary>
    private void OnWatched(Dastur.Core.Capture.RecordedEvent e)
    {
        // A person pressing Teach is asking for that recording by hand. Suggesting the same task at the same time is
        // noise on top of the thing they already asked for.
        if (_teaching is not null) return;

        Dastur.Core.Capture.Recording? finished = null;
        lock (_watchGate)
        {
            if (_segments is null) return;
            _lastWatched = DateTime.UtcNow;
            finished = _segments.Accept(e);
        }

        if (finished is not null) Offer(finished);
    }

    private void FlushWatch()
    {
        Dastur.Core.Capture.Recording? finished;
        lock (_watchGate)
        {
            finished = _segments?.Flush();
        }

        if (finished is not null) Offer(finished);
    }

    /// <summary>Turns one finished task into a suggestion, if it is the shape that has now happened enough times.</summary>
    private void Offer(Dastur.Core.Capture.Recording task)
    {
        var outcome = _observer?.Observe(task);
        // What the watch decided and why, kept so a check that sees no card can say which of the two it was: a task it
        // has not seen enough times, or a repeat it could not turn into a skill that checks itself.
        if (outcome is not null && !outcome.Proposed && !string.IsNullOrWhiteSpace(outcome.Skipped))
            lock (_watchNotes) _watchNotes.Add(outcome.Skipped);

        if (outcome is null || !outcome.Proposed || outcome.Proposal is null) return;

        var proposal = outcome.Proposal;
        // The page is the UI thread's, and this can be called from the hook's.
        try { BeginInvoke(new Action(() => ShowProposal(proposal))); } catch { }
    }

    private void ShowProposal(Dastur.Core.Learning.SkillProposal proposal)
    {
        _offered.Add(proposal.Id);
        try
        {
            Post(new
            {
                type = "proposal",
                proposal = new
                {
                    id = proposal.Id,
                    name = proposal.Skill.Name,
                    why = proposal.Why,
                    seen = proposal.Seen,
                    steps = proposal.Skill.Steps.Count,
                    refines = proposal.RefinesSkillId ?? "",
                },
            });
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
        }
        catch { }
    }

    /// <summary>Whether the point-at-a-control flow started, and what it saw. Read by a check that sees no proposal.</summary>
    /// <summary>Where a pick's read had got to, so a read that never returns can say which stage it was in.</summary>
    private sealed class PickStage
    {
        public volatile string Text = "not started";
    }

    public bool PickStarted { get; private set; }
    public string PickNote { get; private set; } = "";

    /// <summary>Whether the watch is running. Read by a check, which cannot see a global hook from outside.</summary>
    public bool Watching => _observing;

    /// <summary>What the watch decided about the tasks it saw, in its own words. Read by a check when no card appears.</summary>
    public IReadOnlyList<string> WatchNotes
    {
        get { lock (_watchNotes) return _watchNotes.ToList(); }
    }

    private readonly List<string> _watchNotes = new();

    /// <summary>
    /// Runs a line of the page's own script and answers what it said, for a check that presses what a person presses.
    /// Marshalled to the window's own thread, because the page belongs to it and calling into it from another thread
    /// is what makes a check hang instead of fail.
    /// </summary>
    public Task<string> ScriptAsync(string js)
    {
        var answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            BeginInvoke(new Action(async () =>
            {
                try
                {
                    if (_web.CoreWebView2 is null)
                        answer.TrySetException(new InvalidOperationException("the page is not there yet"));
                    else
                        answer.TrySetResult(await _web.CoreWebView2.ExecuteScriptAsync(js));
                }
                catch (Exception ex)
                {
                    answer.TrySetException(ex);
                }
            }));
        }
        catch (Exception ex)
        {
            answer.TrySetException(ex);
        }

        return answer.Task;
    }

    /// <summary>The suggestions this window has put on the screen, so a check can see the app offered one.</summary>
    public IReadOnlyList<string> Offered => _offered;
    private readonly List<string> _offered = new();

    /// <summary>
    /// Registers every skill that has a hotkey, and keeps the reason when one cannot be registered. A combination the
    /// system or another app already owns never fires, and saying nothing about it would leave a person pressing a key
    /// that does nothing. Runs on the UI thread, which is the thread that owns the window the keys are registered to.
    /// </summary>
    /// <summary>The keys that were registered last, so a change made outside the window can be noticed.</summary>
    private string _hotkeysSeen = "";

    /// <summary>Every key and the skill it runs, as one string that changes when any of them does.</summary>
    private string HotkeyMap()
    {
        var index = _library.ReadIndex();
        return string.Join(";", index.Hotkeys.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => kv.Key + "=" + kv.Value));
    }

    private void RegisterHotkeys()
    {
        _hotkeyProblems.Clear();
        // The same bridge, given the new answers: a new one would have none of what the window already told it.
        _bridge.HotkeyProblems = _hotkeyProblems;
        _bridge.ScheduleNext = _scheduleNext;
        _bridge.Observing = _observing;
        _bridge.LatestRelease = () => _release;
        if (_proposals is not null) _bridge.PendingProposals = () => _proposals.Pending();

        // The listener holds a named semaphore that says "this process owns the hotkeys", and a second listener in the
        // same process is refused by it: "another Dastur holds the hotkeys". Re-registering after a key was set in the
        // window made a second one, so the key a person had just chosen was reported as taken by itself and never
        // fired. The old listener goes first.
        try { _hotkeys?.Dispose(); } catch { }
        // The refresh timer is not a hotkey and must not be touched here. Disposing it with the listener stopped the
        // window re-reading its history for the rest of the session: a run started from the command line, a hotkey or
        // Windows' scheduler never appeared on the shelf, and the card kept showing the last run the window itself had
        // done. Found by a check that asks the card to show the outside run's own number.
        try { _tray.Visible = false; _tray.Dispose(); } catch { }
        _hotkeys = null;

        try
        {
            _hotkeys = new GlobalHotkeys();
            _hotkeys.Start();
        }
        catch (Exception ex)
        {
            _hotkeys = null;
            foreach (var skill in _library.List())
                if (_library.HotkeyFor(skill.Id) is not null)
                    _hotkeyProblems[skill.Id] = "hotkeys could not be started: " + ex.Message;
            return;
        }

        foreach (var skill in _library.List())
        {
            var chord = _library.HotkeyFor(skill.Id);
            if (string.IsNullOrWhiteSpace(chord)) continue;

            var id = skill.Id;
            // A run started by a key says so in the history: "app" would record a chord press as a person pressing Run.
            if (!_hotkeys.Register(chord!, () => RunSkill(id, "hotkey")))
                _hotkeyProblems[id] = _hotkeys.LastError ?? $"{chord} is already taken by another program";
        }

        // The page reads the state again, so a combination that is already taken is visible on the skill's row rather
        // than being pressed into silence.
        _bridge.HotkeyProblems = _hotkeyProblems;
        _bridge.ScheduleNext = _scheduleNext;
        _hotkeysSeen = HotkeyMap();
    }

    /// <summary>When each scheduled skill next runs, as Windows reports it, so a person can see it coming.</summary>
    private void ReadScheduleTimes()
    {
        _scheduleNext.Clear();
        _scheduleNextAt.Clear();
        var scheduler = new WindowsScheduler();
        foreach (var skill in _library.List())
        {
            if (!_library.ReadIndex().Schedules.ContainsKey(skill.Id)) continue;
            var facts = scheduler.Facts(skill.Id);
            if (facts.NextRunKnown && facts.NextRun is { } next)
            {
                _scheduleNext[skill.Id] = "next " + next.ToString("G", System.Globalization.CultureInfo.CurrentCulture);
                _scheduleNextAt[skill.Id] = next.ToString("o");
            }
        }
        _bridge.HotkeyProblems = _hotkeyProblems;
        _bridge.ScheduleNext = _scheduleNext;
        _bridge.ScheduleNextAt = _scheduleNextAt;
        NoticeMissedRuns(scheduler);
    }

    /// <summary>
    /// Tells the person, once, about a scheduled run that Windows never started - the machine was off or asleep at
    /// the time, so no run existed to fail, no record was written, and nothing else in the program can know. Windows'
    /// own record of the task is the only witness: when it last ran the task, against when the schedule was due.
    ///
    /// The sentence is English until its Arabic is reviewed, so an Arabic window is told nothing rather than told in
    /// English: a half-translated sentence in the one place a person reads when something did not happen is worse than
    /// the silence, which at least they can act on by opening the window on the skill. The count of what was held is in
    /// the report, so this is a decision the evidence shows rather than a gap it hides.
    /// </summary>
    private void NoticeMissedRuns(WindowsScheduler scheduler)
    {
        // Not reset per look: the page asks for its state more than once, and a report that only remembers the last
        // look would say the warning was never given because the second look had nothing new to say.
        var examined = 0;

        MissedRunStore store;
        try { store = MissedRunStore.Load(); }
        catch { return; }

        IReadOnlyDictionary<string, string> schedules;
        try { schedules = _library.ReadIndex().Schedules; }
        catch { return; }

        foreach (var skill in _library.List())
        {
            if (!schedules.TryGetValue(skill.Id, out var prose)) continue;
            ScheduleSpec spec;
            try { spec = ScheduleSpec.FromProse(prose); }
            catch { continue; }

            examined++;
            var facts = scheduler.Facts(skill.Id);
            if (!facts.LastRunKnown)
            {
                // Not the same fact as "it never ran": this program could not read when Windows last ran it, and
                // calling that "never" would either invent a missed run or hide one. Named in the report.
                _missedUnreadable.Add(skill.Id + (facts.Problem is { Length: > 0 } why ? ": " + why : ""));
                continue;
            }

            var now = DateTime.Now;
            var due = MissedRun.Missed(spec, facts.LastRun, facts.StartBoundary, now);
            if (due is not { } when) continue;
            if (store.Accounted(skill.Id) is { } accounted && accounted >= when) continue;

            // Judged either way: a due time is said once, and never looked at again.
            try { store.Record(skill.Id, when); } catch { }
            _missedFound.Add($"{skill.Id} at {when.ToString("yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture)}");

            // Bilal approved the Arabic on 24 December, so the window that speaks Arabic tells its own people now
            // instead of holding the sentence back.
            var arabic = _lang == "ar";
            var sentence = MissedRun.Sentence(skill.Name, when, now, arabic);
            _missedSaid.Add(sentence);
            _notifiedSkillId = skill.Id;
            ShowNotification(arabic ? "لم تُشغَّل مهارة" : "A skill did not run", sentence, ToolTipIcon.Warning);
        }

        _missedExamined = Math.Max(_missedExamined, examined);
    }

    private void StartTeaching(string? name = null)
    {
        if (_teaching is not null) return;
        try
        {
            _teaching = new HookRecorder();
            _teaching.Start();
            _teachStopProblem = "";
            // The key first, then the bar: the bar says which key stops this, so it must not say a key that was refused.
            if (_hotkeys is null)
            {
                try
                {
                    _hotkeys = new GlobalHotkeys();
                    _hotkeys.Start();
                }
                catch (Exception ex)
                {
                    _hotkeys = null;
                    _teachStopProblem = "the stop key could not be listened for: " + ex.Message;
                }
            }
            if (_hotkeys is not null && !_hotkeys.Register(TeachStopChord, StopTeachingByKey))
                _teachStopProblem = _hotkeys.LastError ?? $"{TeachStopChord} is already taken, so it cannot stop this";
            // The name the recording carries, when it was not the person who started it: a sentence typed into the Ask box
            // is the skill's name unless they change it in the bar, which is the same field the name is typed in.
            Post(new { type = "teaching", on = true, stopKey = Chord(TeachStopChord), stopProblem = _teachStopProblem, name = name ?? "" });
        }
        catch (Exception ex)
        {
            _teaching = null;
            Post(new { type = "taught", kept = false, reason = "recording could not start: " + ex.Message });
        }
    }

    /// <summary>
    /// The lesson ends from the keyboard, wherever the person is: the same thing the Stop button does, with the name
    /// they have typed so far, so pressing the key instead of the button is not a way to lose the name.
    /// </summary>
    private void StopTeachingByKey()
    {
        BeginInvoke(new Action(async () =>
        {
            var name = "";
            try
            {
                name = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('teachName')||{}).value || ''"), 80);
            }
            catch { }
            StopTeaching(string.IsNullOrWhiteSpace(name) ? null : name);
        }));
    }

    /// <summary>"ctrl+alt+q" as a person reads it: "Ctrl Alt Q".</summary>
    private static string Chord(string chord) =>
        string.Join(" ", chord.Split('+', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Length == 1 ? part.ToUpperInvariant() : char.ToUpperInvariant(part[0]) + part[1..]));

    private void StopTeaching(string? name)
    {
        var recorder = _teaching;
        if (recorder is null) return;
        _teaching = null;
        // The key was for this lesson only.
        try { _hotkeys?.Unregister(TeachStopChord); } catch { }
        LastRecordedEvents = recorder.Recording.Events.Count;

        try { recorder.Stop(); } catch { }

        _ = Task.Run(() =>
        {
            try
            {
                // Nothing recorded is the case the window has a sentence of its own for. Without the token it printed the
                // engine's exception - "nothing was recorded (Parameter 'runs')" - inside an Arabic window, which is the
                // shape of English leak the mechanical checks cannot see: the string was in the table and nothing ever
                // asked for it.
                if (recorder.Recording.Events.Count == 0)
                {
                    BeginInvoke(new Action(() => Post(new
                    {
                        type = "taught", kept = false, reasonCode = "nothing-recorded", reason = "nothing was recorded",
                    })));
                    return;
                }

                var skill = new SkillCompiler().Compile(recorder.Recording, new CompileOptions
                {
                    Name = string.IsNullOrWhiteSpace(name) ? "A task I taught" : name!.Trim(),
                });

                var problems = SkillStore.Validate(skill);
                if (problems.Count > 0)
                {
                    // A lesson that recorded nothing does not always throw: it compiles to a skill with no steps, and the
                    // sentence that says so is the engine's English - "skill has no steps; skill has no assertions, so a
                    // run could not tell success from a blank screen" - printed inside an Arabic window. That state has a
                    // sentence of its own in the table, so it is sent as a token; the sentence stays in the record for a
                    // log. Everything else the window cannot say yet keeps the engine's sentence.
                    var nothingRecorded = skill.Steps.Count == 0;
                    BeginInvoke(new Action(() => Post(new
                    {
                        type = "taught", kept = false,
                        reasonCode = nothingRecorded ? "nothing-recorded" : null,
                        reason = string.Join("; ", problems),
                    })));
                    return;
                }

                _library.Save(skill);
                // The skill is kept before anything is offered, so a person who closes the window has a skill rather than
                // a half-finished recording. Then the one check worth asking about: the strongest of the checks the run
                // itself can answer, which is the one whose failure is on the screen it left.
                var offer = OfferFor(skill);
                BeginInvoke(new Action(() => Post(new
                {
                    type = "taught", kept = true, name = skill.Name, steps = skill.Steps.Count, id = skill.Id, offer,
                })));
            }
            catch (Exception ex)
            {
                BeginInvoke(new Action(() => Post(new { type = "taught", kept = false, reason = ex.Message })));
            }
            finally
            {
                try { recorder.Dispose(); } catch { }
            }
        });
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        try { _hotkeys?.Dispose(); } catch { }
        try { _teaching?.Dispose(); } catch { }
    }

    private static string? Field(string json, string name)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    /// <summary>
    /// The person points at the control a step should have used. The window gets out of the way so they can see the thing
    /// they are pointing at, the click is read from the accessibility tree, and what came back is offered as a change to
    /// that one step - offered, not applied: the person presses once more to make it so.
    /// </summary>
    private async Task PickForStepAsync(string id, int index)
    {
        var was = WindowState;
        try
        {
            PickStarted = true;
            PickNote = "asked for a click";
            Post(new { type = "picking", id, index });
            WindowState = FormWindowState.Minimized;
            await Task.Delay(400);

            // The window stays out of the way until the read is done. It used to come back the moment the click was
            // seen, and the read then found the app's own window over the point the person had just clicked - "Pane in
            // msedgewebview2" where the test app's field should have been. A point means nothing once something else
            // covers it.
            var point = await Task.Run(() => ClickPicker.WaitForClick(TimeSpan.FromSeconds(60)));
            PickNote = point is null ? "no click was seen in 60 s" : $"the click was at {point.Value.X},{point.Value.Y}";

            if (point is null)
            {
                Post(new { type = "picked", id, index, found = false, said = "nothing was clicked, so nothing was changed" });
                return;
            }

            // Reading the tree at a point can be slow - a busy window, a deep tree - and a person who has just clicked
            // is owed an answer in a moment or a sentence saying it could not be read. Ten seconds is the moment.
            //
            // It reads on a thread of its own, in a single-threaded apartment, because that is what a COM UI client is
            // built for and the thread pool is not that. And it says which stage it was in when the ten seconds ran
            // out: on the runner this read never came back, and "it was asking for the control at that point" is worth
            // more than any guess about why - making the reader and asking it are the two places it can stop.
            ElementTarget? target = null;
            var stage = new PickStage();
            var read = Task.Run(() =>
            {
                var found = (ElementTarget?)null;
                var thread = new Thread(() =>
                {
                    try
                    {
                        stage.Text = "making the reader";
                        using var observer = new UiaObserver();
                        stage.Text = "asking for the control at that point";
                        found = observer.ElementAt(point.Value.X, point.Value.Y);
                        stage.Text = "the control came back";
                    }
                    catch (Exception ex)
                    {
                        stage.Text = "threw while reading: " + ex.Message;
                    }
                })
                { IsBackground = true, Name = "dastur-pick-read" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                // Abandoned rather than joined forever: a read that never returns must not keep the app waiting, and
                // the note above says where it stopped.
                if (!thread.Join(TimeSpan.FromSeconds(10))) return false;
                target = found;
                return true;
            });
            var readCameBack = await read;
            PickNote += "; the read " + (readCameBack ? "came back" : "did not come back in ten seconds") + ", it was " + stage.Text;
            if (!readCameBack)
            {
                Post(new { type = "picked", id, index, found = false, said = "that took too long to read, so nothing was changed" });
                return;
            }

            PickNote += target is null ? "; nothing named at that point" : "; " + Describe(target);
            if (target is null)
            {
                Post(new
                {
                    type = "picked", id, index, found = false,
                    said = "that point has no control a program can name, so nothing was changed",
                });
                return;
            }

            Post(new
            {
                type = "picked", id, index, found = true,
                said = Describe(target),
                target = JsonSerializer.Serialize(target),
            });
        }
        catch (Exception ex)
        {
            Post(new { type = "picked", id, index, found = false, said = ex.Message });
        }
        finally
        {
            // Back in every case, including the ones that gave up early: a window left minimized is a person with no app.
            try { WindowState = was == FormWindowState.Minimized ? FormWindowState.Normal : was; } catch { }
        }
    }

    /// <summary>A control as a person reads it: the name, the kind of control, and the program it belongs to.</summary>
    private static string Describe(ElementTarget target)
    {
        var bits = new List<string>();
        if (!string.IsNullOrWhiteSpace(target.Name)) bits.Add("\"" + target.Name + "\"");
        if (!string.IsNullOrWhiteSpace(target.ControlType)) bits.Add(target.ControlType!);
        if (!string.IsNullOrWhiteSpace(target.Process)) bits.Add("in " + target.Process);
        return bits.Count == 0 ? "a control with no name" : string.Join(" ", bits);
    }

    /// <summary>
    /// Teaches a skill from the installed window, the way a person does it: press Teach, do the task in the other
    /// window with a real hand on the keyboard and the mouse, press Stop, name it, and then run it from the window.
    /// The input is synthesised with SendInput, which is what a hand produces as far as the hook can tell; the run
    /// after it is the proof that what was recorded is a skill and not a list of events.
    /// </summary>
    /// <summary>
    /// The reason under a red verdict, read from the screen and from the window's own table at once: the words a person
    /// sees, the words the table renders from the record, and what is left of the line once the target's own words are
    /// taken out. Shared by every failure kind, so each proof asserts the same things about its own sentence.
    /// </summary>
    /// <summary>
    /// The history for a skill, read while the app may be appending to it. On Windows a file another handle is writing
    /// cannot be opened for reading, and the check that polls for a run is a second process by design - so a sharing
    /// violation here is the shape of the read, not a fault in the run. It reads again on the next poll.
    /// </summary>
    private static IReadOnlyList<Dastur.Core.History.RunRecord> ReadHistoryQuietly(Dastur.Core.History.SkillHistory history, string id)
    {
        try { return history.Read(id); }
        catch (IOException) { return new List<Dastur.Core.History.RunRecord>(); }
        catch (UnauthorizedAccessException) { return new List<Dastur.Core.History.RunRecord>(); }
    }

    private async Task<Dictionary<string, object?>> ReadReasonAsync(string skillId)
    {
        var report = new Dictionary<string, object?>();
        var raw = await _web.CoreWebView2.ExecuteScriptAsync(
            "(() => {" +
            " const s = (state.skills || []).find((x) => x.id === " + JsonSerializer.Serialize(skillId) + ");" +
            " const code = (s && s.reasonCode) || '';" +
            " const r = (s && s.reasonArgs) || null;" +
            " const f = code && typeof t === 'function' ? t()[code] : null;" +
            " const expected = (typeof f === 'function' && r) ? f(r) : '';" +
            " const el = document.querySelector('.card.sel .why') || document.querySelector('.panel .why');" +
            " const html = el ? el.innerHTML : '';" +
            " const text = el ? el.textContent : '';" +
            " const outside = html.replace(/<bdi[^>]*>[\\s\\S]*?<\\/bdi>/g, '').replace(/<[^>]*>/g, '');" +
            " const box = document.createElement('div'); box.innerHTML = expected;" +
            " const expectedText = box.textContent || '';" +
            // Every stretch of words the page marked as somebody else's direction. A check that reads them can say
            // whether the marking is being used to carry our own words past it, which is the one hole a check that only
            // looks outside the marks cannot see.
            " const marked = [...html.matchAll(/<bdi[^>]*>([\\s\\S]*?)<\\/bdi>/g)].map((m) => {" +
            "   const d = document.createElement('div'); d.innerHTML = m[1]; return (d.textContent || '').trim(); });" +
            " return JSON.stringify({ code: code, expectedText: expectedText, html: html, text: text," +
            "   outside: outside, marked: marked, hasBdi: /<bdi[^>]*dir=\"ltr\"/.test(html) }); })()");
        using var parsed = JsonDocument.Parse(JsonSerializer.Deserialize<string>(raw) ?? "{}");
        var root = parsed.RootElement;
        string Str(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? "" : "";
        report["reasonCode"] = Str("code");
        report["reasonText"] = Trim(Str("text"), 400);
        report["reasonHtml"] = Trim(Str("html"), 600);
        report["reasonOutsideBdi"] = Trim(Str("outside"), 400);
        report["reasonExpectedText"] = Trim(Str("expectedText"), 400);
        report["reasonHasBdi"] = root.TryGetProperty("hasBdi", out var bdi) && bdi.ValueKind == JsonValueKind.True
            ? "true" : "false";
        var marked = new List<string>();
        if (root.TryGetProperty("marked", out var markedList) && markedList.ValueKind == JsonValueKind.Array)
            foreach (var item in markedList.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                    marked.Add(item.GetString()!);
        report["reasonMarked"] = string.Join(" | ", marked);
        report["reasonIsTheTables"] = Str("expectedText").Length > 0 && Str("text") == Str("expectedText");
        return report;
    }

    /// <summary>
    /// The first decision kind, driven on purpose: a control found exactly where the skill recorded it. The sentence for
    /// it names two things at once - the position and the screen - and it only appears when the screen is the one the
    /// skill was recorded on, so the fixture writes a skill recorded on this screen with the editor's real bounds.
    /// </summary>
    /// <summary>
    /// The one check worth offering at the end of a recording, answered against the screen the run left behind. Only the
    /// strongest is offered: a person who has just taught something is not going to answer four questions, and the rest of
    /// the candidates live on the skill's own page. Nothing is offered when no candidate can be answered.
    /// </summary>
    private object? OfferFor(Skill skill)
    {
        try
        {
            using var resolver = new Dastur.Windows.UiaResolver();
            var desktop = new Dastur.Windows.WinDesktop();
            var offers = Dastur.Core.Replay.CheckOffers.For(skill, new Dictionary<string, string>(), resolver, desktop);
            var best = offers.FirstOrDefault();
            if (best is null) return null;
            return new
            {
                describes = best.Assertion.Describe(),
                wouldFail = best.WouldFail,
                kind = best.Assertion.Kind.ToString(),
                value = best.Assertion.Value,
                control = best.Assertion.Target?.Name ?? best.Assertion.Target?.AutomationId ?? "",
            };
        }
        catch
        {
            // A screen that cannot be read is not a reason to fail a recording that has already been kept.
            return null;
        }
    }

    /// <summary>
    /// The card for a run that cannot say it worked. Everything else about the three verdicts is machinery; what a person
    /// meets is one word and one line on a shelf, so the card is drawn from a real history record and read back out of
    /// the page - the word, the class that colours it, and the line under it. A run with no check that could fail must
    /// not come out looking like a run whose check passed, and the only way to know that is to look at both.
    /// </summary>
    private async Task ProveVerdictAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        var seeded = new List<string>();
        try
        {
            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            var now = DateTimeOffset.UtcNow;
            // Two skills, so the page shows both verdicts at once and the two cards can be compared on the same screen:
            // one whose press nothing could check, and one whose press a check could have caught. If those two ever come
            // out looking the same, the change has not done its job, and no assertion about a string would notice it.
            var plan = new (string Name, bool Unverified)[]
            {
                ("a press nobody checked", true),
                ("a press with a check", false),
            };
            foreach (var (name, unverified) in plan)
            {
                var id = "verdict-" + Guid.NewGuid().ToString("n")[..8];
                var skill = new Dastur.Core.Model.Skill
                {
                    Id = id,
                    Name = name,
                    RecordedAt = now,
                    RecordedOn = new Dastur.Core.Model.RecordedOn { Machine = "this PC", Windows = Environment.OSVersion.VersionString, ScreenWidth = 1024, ScreenHeight = 768, DpiScale = 1 },
                };
                // The card that says it was verified has to hold the check that made it say so, or the shelf shows a
                // skill claiming a verdict with nothing behind it - which is the fault the verdict is meant to end.
                if (!unverified)
                {
                    skill.Assertions.Add(new Dastur.Core.Model.Assertion
                    {
                        Kind = Dastur.Core.Model.AssertionKind.WindowPresent,
                        Value = "notepad",
                    });
                }
                _library.Save(skill);
                seeded.Add(id);
                // The record the engine writes for a skill like this one, through the same RunResult the engine returns,
                // so the word on the card is the one the engine produced rather than one this proof made up.
                history.Append(skill, new Dastur.Core.Replay.RunResult { TotalMs = 120, Verified = true, Unverified = unverified },
                    now, Environment.MachineName);
            }

            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await Task.Delay(900);

            foreach (var (name, unverified) in plan)
            {
                var wanted = JsonSerializer.Serialize(name);
                var said = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const cards = [...document.querySelectorAll('.card')];" +
                    $" const card = cards.find((c) => ((c.querySelector('h3') || {{}}).textContent || '').trim() === {wanted});" +
                    " if (!card) return JSON.stringify({ found: false });" +
                    " const pill = card.querySelector('.pill');" +
                    " const foot = card.querySelector('.foot');" +
                    " return JSON.stringify({ found: true, pill: (pill || {}).textContent || '', pillClass: (pill || {}).className || ''," +
                    " lines: (card.innerText || '').replace(/\\s+/g, ' ').trim(), foot: (foot || {}).textContent || '' }); })()");
                var card_ = JsonDocument.Parse(JsonSerializer.Deserialize<string>(said) ?? "{}").RootElement;
                var key = unverified ? "unverified" : "verified";
                report[key + "Found"] = card_.TryGetProperty("found", out var f) && f.GetBoolean();
                report[key + "Pill"] = card_.TryGetProperty("pill", out var pi) ? pi.GetString() : "";
                report[key + "Class"] = card_.TryGetProperty("pillClass", out var pc) ? pc.GetString() : "";
                report[key + "Lines"] = card_.TryGetProperty("lines", out var ls) ? ls.GetString() ?? "" : "";
                report[key + "Foot"] = card_.TryGetProperty("foot", out var ft) ? ft.GetString() ?? "" : "";
            }
            report["lang"] = _lang;
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        finally
        {
            foreach (var id in seeded)
            {
                try { _library.Delete(id); } catch { }
            }
        }
        try { File.WriteAllText(path + ".json", JsonSerializer.Serialize(report)); } catch { }
        Quit();
    }

    /// <summary>
    /// The shelf's order, driven on purpose: six skills, three of which have run at known times, and names that are
    /// deliberately not in alphabetical order so an unordered shelf cannot pass by accident.
    /// </summary>
    private async Task ProveShelfAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        var seeded = new List<string>();
        try
        {
            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            var now = DateTimeOffset.UtcNow;
            var plan = new (string Name, int? HoursAgo)[]
            {
                ("zeta note", 3),
                ("alpha save", 1),
                ("middle paste", 2),
                ("bravo keep", null),
                ("delta send", null),
                ("charlie open", null),
            };
            foreach (var (name, hoursAgo) in plan)
            {
                var id = "shelf-" + Guid.NewGuid().ToString("n")[..8];
                var skill = new Dastur.Core.Model.Skill
                {
                    Id = id,
                    Name = name,
                    RecordedAt = now,
                    RecordedOn = new Dastur.Core.Model.RecordedOn { Machine = "this PC", Windows = Environment.OSVersion.VersionString, ScreenWidth = 1024, ScreenHeight = 768, DpiScale = 1 },
                };
                _library.Save(skill);
                seeded.Add(id);
                if (hoursAgo is { } hours)
                {
                    // The shelf orders by the newest history record, not by anything in the skill file: a skill file alone
                    // has never run, and six of those would be six ties.
                    history.Append(skill, new Dastur.Core.Replay.RunResult { TotalMs = 120, Verified = true },
                        now.AddHours(-hours), Environment.MachineName);
                }
            }
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await Task.Delay(900);
            var orderSaid = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const cards = [...document.querySelectorAll('.card')];" +
                " const names = cards.map((c) => ((c.querySelector('h3') || {}).textContent || '').trim()).filter((n) => n.length > 0);" +
                " return JSON.stringify(names); })()")) ?? "[]";
            report["shelfOrder"] = Trim(orderSaid, 400);
            report["shelfCount"] = JsonSerializer.Deserialize<List<string>>(orderSaid)?.Count ?? 0;
            report["seeded"] = seeded.Count;
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        finally
        {
            // The suite must not leave its own skills in the person's library.
            foreach (var id in seeded)
            {
                try { _library.Delete(id); } catch { }
            }
        }
        try
        {
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        // The check closes what it opened: a self-test that leaves its window running holds the hotkeys, and the next leg's
        // instance is then not primary - which looks exactly like a hotkey that does not work.
        Quit();
    }

    /// <summary>
    /// The panel a person meets first: a skill that was just taught and has never run. It has no verdict, no decisions and
    /// no reason, and the one thing it can say honestly is what it will do.
    /// </summary>
    /// <summary>
    /// A task typed in words, answered by a model, run, and kept: the Ask view's success path.
    ///
    /// Every other leg asks the Ask view against a stub that answers the same thing to every question, so the flow always
    /// ends in a step that goes wrong and nothing is kept. That proves the refusal and leaves the thing the view exists
    /// for unread: that a task in words becomes steps, that the steps run in order, that a finished run keeps its skill,
    /// and that the skill arrives on the shelf with its checks. This check asks it with a stub that answers step by step,
    /// and reads the answer and the shelf rather than the answer alone - a kept skill is a card, not a sentence.
    /// </summary>
    private async Task ProveAskKeptAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        const string askAnswer = "(document.getElementById('askState')||{}).dataset.reason || ''";
        const string askMarkup = "(document.getElementById('askState')||{}).innerHTML || ''";
        const string askWhyExpr = "(document.getElementById('askState')||{}).dataset.why || ''";
        try
        {
            report["lang"] = _lang ?? "";
            report["stub"] = _stubModel ?? "";
            if (string.IsNullOrWhiteSpace(_stubModel))
            {
                report["ok"] = false;
                report["error"] = "this check needs a model to answer, and none was named";
                File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
                Quit();
                return;
            }

            // The model, typed and saved the way a person saves it.
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const u = document.getElementById('modelUrl'), n = document.getElementById('modelName');" +
                " u.focus(); u.value = " + JsonSerializer.Serialize(_stubModel) + ";" +
                " u.dispatchEvent(new Event('input', { bubbles: true }));" +
                " n.value = 'stub-plan'; n.dispatchEvent(new Event('input', { bubbles: true }));" +
                " document.getElementById('modelSave').click(); })()");
            report["modelSavedAfterMs"] = await WaitUntil(
                () => Task.FromResult(Dastur.Core.Store.ModelSettings.Load(_library.Root).IsConfigured), 20_000);

            // The window this check is about comes to the front before anything is asked: the ask is about the window a
            // person is looking at, and on the runner that was the setup wizard left over from installing the app - so
            // the model was asked about a page of the installer and answered about that instead of about this program.
            Activate();
            BringToFront();
            SetForegroundWindow(Handle);
            await Task.Delay(400);
            // And it says whether it got there. On the runner it did not: the setup wizard left over from installing the
            // app was still in front, so the model was asked about a page of the installer. A check that cannot take the
            // foreground has to say so rather than ask about whatever happened to be there.
            var inFront = GetForegroundWindow();
            report["foregroundIsThisWindow"] = inFront == Handle;
            report["foregroundTitle"] = inFront == Handle ? Text : WindowTitleOf(inFront);

            // The view a person opens to type a task: pressed, not told, because the box lives inside the page and a box
            // in a hidden page cannot be typed into.
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('navAsk').click()");
            report["viewShownAfterMs"] = await WaitForPage(
                "String((document.getElementById('askview')||{}).hidden === false)", v => v.Contains("true", StringComparison.Ordinal), 10_000);

            var goal = _askGoal ?? "put the words hello into the note";
            report["goal"] = goal;
            await TypeIntoAskBox(goal);
            await Task.Delay(700);
            report["cardsBefore"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('#grid .card').length)"), 10);

            await _web.CoreWebView2.ExecuteScriptAsync(
                "document.getElementById('askGoal').dispatchEvent(new KeyboardEvent('keydown', {key:'Enter', bubbles:true}))");

            var waited = 0;
            while (waited < 300_000)
            {
                await Task.Delay(500);
                waited += 500;
                var code = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askAnswer), 24);
                if (code is "kept" or "not-kept")
                {
                    // Read at the moment the answer lands, not after anything else has happened: a later answer's code
                    // standing in for this one is how a leg reports a proof it does not have.
                    report["answerCode"] = code;
                    report["answerSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(document.getElementById('askState')||{}).innerText || ''"), 300);
                    report["answerMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askMarkup), 400);
                    report["answerWhy"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askWhyExpr), 60);
                    report["answerWaitedMs"] = waited;
                    // The window's own next step after a kept skill: the button that runs what was just kept, rather
                    // than sending the person to the shelf to find it.
                    report["runItShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "String((document.getElementById('askRun')||{}).hidden === false)"), 10);
                    report["runItName"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(document.getElementById('askRun')||{}).dataset.name || ''"), 120);
                    break;
                }
            }
            // What the run did, as the window drew it: the answer alone does not say the steps ran in order.
            report["stepsSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askSteps')||{}).innerText || ''"), 800);

            // Which window the ask took as the one to work on, and which one it saw in front: two different facts, and
            // the run that read a terminal's controls for a task about a note is the reason both are written down. Read
            // here rather than at the top of this method - at the top they are empty, because the ask has not run yet,
            // and a field that is always empty looks exactly like a window that was never chosen.
            report["workingSeen"] = _askWorkingSeen;
            report["askWindowSeen"] = _askWindowSeen;

            // And the shelf, which is where a kept skill actually is.
            await Task.Delay(800);
            report["shelfCards"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('#grid .card').length)"), 10);
            report["shelfNames"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const cards = [...document.querySelectorAll('#grid .card')];" +
                " return cards.map((c) => ((c.querySelector('h3')||{}).textContent || '').trim()).join(' | '); })()"), 300);
            try
            {
                var state = JsonDocument.Parse(_bridge.State()).RootElement;
                if (state.TryGetProperty("skills", out var skills) && skills.ValueKind == JsonValueKind.Array
                    && skills.GetArrayLength() > 0)
                {
                    // The skill the window just kept, found by the name it said it kept it under - not the first card on
                    // the shelf, which on this check's own library is the sample skill that was there before the ask.
                    var wanted = report.TryGetValue("runItName", out var wantedName) ? wantedName as string ?? "" : "";
                    var kept = skills.EnumerateArray().FirstOrDefault(candidate =>
                        candidate.TryGetProperty("name", out var candidateName) &&
                        string.Equals(candidateName.GetString(), wanted, StringComparison.Ordinal));
                    if (kept.ValueKind != JsonValueKind.Object) kept = skills[0];
                    report["keptName"] = kept.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : "";
                    report["keptSteps"] = kept.TryGetProperty("steps", out var stepsProp) ? stepsProp.GetInt32() : -1;
                    report["keptAssertions"] = kept.TryGetProperty("assertions", out var checksProp) ? checksProp.GetInt32() : -1;
                    // A field the window's state does not carry at all says so, rather than arriving as an empty string.
                    // "" is also what a skill whose origin was never written reports, and telling those two apart took a
                    // red run: the check said the skill did not come from the Ask view when the truth was that the state
                    // never mentioned origin.
                    report["keptOrigin"] = kept.TryGetProperty("origin", out var originProp) && originProp.ValueKind == JsonValueKind.String
                        ? originProp.GetString() ?? "" : "(the window's state has no origin field)";
                    report["keptAsked"] = kept.TryGetProperty("asked", out var askedProp) && askedProp.ValueKind == JsonValueKind.String
                        ? askedProp.GetString() ?? "" : "(the window's state has no asked field)";
                }
            }
            catch (Exception ex)
            {
                report["stateError"] = ex.Message;
            }

            // The outcome, not the wiring. The run says it typed; the note is the thing a person would look at, and
            // those are two different facts - a plausible wrong step passes every check about steps and leaves the
            // note empty. So the note is read back out of the control itself, in the window the skill's own checks
            // name, and the kept skill's checks are run against the screen as it is now.
            try
            {
                var keptName = report.TryGetValue("keptName", out var keptNameValue) ? keptNameValue as string ?? "" : "";
                var skills = _library.List();
                var keptSkill = skills.FirstOrDefault(s => string.Equals(s.Name, keptName, StringComparison.Ordinal))
                                ?? skills.FirstOrDefault();
                if (keptSkill is null)
                {
                    report["noteError"] = "the shelf holds no skill, so there is nothing to read the note back for";
                }
                else
                {
                    var typed = keptSkill.Assertions.FirstOrDefault(a => a.Kind == AssertionKind.TextPresent);
                    var window = keptSkill.Assertions.FirstOrDefault(a => a.Kind == AssertionKind.WindowPresent);
                    // A check that names the window itself is reading a run that may have kept nothing, so it does not
                    // go looking for the skill's own target. Otherwise the skill says where it typed, which is the same
                    // window the run worked in.
                    var process = _readbackProcess ?? typed?.Target?.Process ?? "";
                    var windowTitle = _readbackProcess is null ? window?.Value : null;
                    report["noteProcess"] = process;
                    report["noteWindow"] = windowTitle ?? "";
                    using var look = new UiaObserver();
                    var controls = look.ControlsFor(process, windowTitle);
                    var note = controls.FirstOrDefault(c => string.Equals(c.ControlType, "Document", StringComparison.OrdinalIgnoreCase));
                    // The list a program with no window falls back to is whatever window happens to be in front. Reading
                    // that would report another program's text as the note - on the first real-model run it reported this
                    // app's own page as the note in notepad - so the control has to say it belongs to the program that
                    // was asked for, and when it does not, nothing is read and the proof says which program it saw.
                    var belongs = note is not null &&
                                  string.Equals(note.Process ?? "", process, StringComparison.OrdinalIgnoreCase);
                    report["noteControls"] = controls.Count;
                    report["noteControl"] = note?.Describe() ?? "(no Document control in " + process + ")";
                    report["noteControlProcess"] = note?.Process ?? "";
                    if (note is not null && !belongs)
                    {
                        report["noteWrongProgram"] = "the controls came from '" + (note.Process ?? "") + "' and not from '" + process + "', so nothing was read";
                    }
                    report["noteText"] = belongs ? Flatten(note!.Value ?? "", 200) : "";
                    if (!string.IsNullOrWhiteSpace(_readbackExpect))
                    {
                        report["noteExpect"] = _readbackExpect;
                        report["noteHolds"] = (note?.Value ?? "").Contains(_readbackExpect!, StringComparison.OrdinalIgnoreCase);
                    }

                    // Two fields, and which one got which words. A run can put both sets of words into the first field,
                    // or each set into the other's field, and "the words are in the window" is true of both - so the
                    // answer here names every field and what it holds, and the failure says which field got which
                    // words rather than that something was missing.
                    if (_readbackFields.Count > 0)
                    {
                        var read = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var asked in _readbackFields)
                        {
                            var field = controls.FirstOrDefault(c =>
                                string.Equals(c.ControlType, "Edit", StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(c.Name, asked.Name, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(c.Process ?? "", process, StringComparison.OrdinalIgnoreCase));
                            if (field is not null) read[asked.Name] = field.Value ?? "";
                        }
                        var readings = FieldReadbackCheck.Compare(_readbackFields, read);
                        report["fieldsAsked"] = _readbackFields.Count;
                        report["fieldsRead"] = read.Count;
                        report["fieldsSaid"] = Flatten(FieldReadbackCheck.Said(readings), 500);
                        report["fieldsAllRight"] = FieldReadbackCheck.AllRight(readings);
                        report["fieldsFault"] = Flatten(FieldReadbackCheck.Fault(readings), 700);
                        report["fields"] = readings
                            .Select(r => (object?)new Dictionary<string, object?>
                            {
                                ["name"] = r.Name,
                                ["expected"] = r.Expected,
                                ["actual"] = Flatten(r.Actual, 120),
                                ["verdict"] = r.Verdict,
                            })
                            .ToList();
                    }

                    // The kept skill's own checks, run against the screen rather than trusted. Reported, not required:
                    // a recording lifts what was typed into a parameter, and a check that cannot bind it says so in its
                    // detail. What the words landing means is settled by the note's text above.
                    using var resolver = new UiaResolver();
                    var outcomes = AssertionEvaluator.Evaluate(keptSkill, new Dictionary<string, string>(), resolver, new WinDesktop());
                    report["keptChecksRun"] = outcomes.Count;
                    report["keptChecksPassed"] = outcomes.Count(o => o.Ok);
                    report["keptChecksSaid"] = Flatten(string.Join(" | ",
                        outcomes.Select(o => (o.Ok ? "ok " : "no ") + o.Assertion + " - " + o.Detail)), 700);
                }
            }
            catch (Exception ex)
            {
                report["noteError"] = ex.Message;
            }
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        try
        {
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }
        Quit();
    }

    /// <summary>
    /// The shelf with nothing on it. It is the first screen of a fresh install whose sample could not be written, and the
    /// screen after a person deletes their last skill, and nothing has ever read it. It reports what the page says, which
    /// button is the first one a person can press, and whether the panel is talking about a skill that is not there.
    /// </summary>
    private async Task ProveEmptyAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            var waited = 0;
            string cards = "";
            while (waited < 10_000)
            {
                await Task.Delay(250);
                waited += 250;
                cards = await _web.CoreWebView2.ExecuteScriptAsync("String(document.querySelectorAll('#grid .card').length)");
                if (cards.Trim('"') == "0" && waited >= 900) break;
            }
            report["cardsWaitedMs"] = waited;
            report["cards"] = cards.Trim('"');
            report["shelfSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const e = document.querySelector('#grid .empty'); return e ? e.querySelector('p').textContent.trim() : ''; })()"), 300);
            report["hintSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const e = document.querySelector('#grid .empty .hint'); return e ? e.textContent.trim() : ''; })()"), 300);
            report["teachSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('teach'); return b ? b.textContent.trim() : ''; })()"), 80);
            report["teachEnabled"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('teach'); return b ? String(!b.disabled) : 'no-button'; })()"), 20);
            // The first thing a person can press on the shelf itself, in the order it is laid out: on an empty shelf that has
            // to be the button that fills it. Scoped to the shelf, not the whole window: the title bar's language button is
            // first in the document and has nothing to do with an empty shelf, so a check over the whole window would be
            // asking the title bar to be the answer.
            report["firstPressable"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const all = [...document.querySelectorAll('#grid button')].filter(b => !b.disabled && b.offsetParent !== null);" +
                " return all.length ? (all[0].id || all[0].className) + ' (' + all.length + ' pressable on the shelf)' : 'none pressable on the shelf'; })()"), 90);
            // The panel is about the chosen skill, so with nothing on the shelf it must be about nothing: no name in its
            // title and none of the controls that belong to a skill showing.
            report["panelTitle"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const t2 = document.getElementById('panelTitle'); return t2 ? t2.textContent.trim() : 'no-title'; })()"), 100);
            report["panelBodySaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('panelBody'); return b ? b.textContent.trim() : 'no-body'; })()"), 100);
            report["skillControlsShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const r = document.getElementById('rename'), d = document.getElementById('remove');" +
                " return String(!!(r && !r.hidden) || !!(d && !d.hidden)); })()"), 20);
            // The shelf's sentence is about the shelf, and it was also being used under a skill's Checks heading: a skill that
            // checks nothing said "Nothing on the shelf yet." in a list about the skill. A skill with nothing checked for is
            // the only thing that can say what a skill with nothing checked for says, so one is written here and read.
            var bareId = "empty-" + Guid.NewGuid().ToString("n")[..8];
            try
            {
                var bare = new Dastur.Core.Model.Skill
                {
                    Id = bareId,
                    Name = "a skill with nothing to check",
                    RecordedAt = DateTimeOffset.UtcNow,
                    RecordedOn = new Dastur.Core.Model.RecordedOn { Machine = "this PC", Windows = Environment.OSVersion.VersionString, ScreenWidth = 1024, ScreenHeight = 768, DpiScale = 1 },
                };
                bare.Steps.Add(new Dastur.Core.Model.Step { Index = 0, Kind = Dastur.Core.Model.StepKind.Launch, Text = "notepad.exe" });
                _library.Save(bare);
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                await Task.Delay(900);
                report["checksSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const c = document.querySelector('#panelBody [data-part=checks] ul'); return c ? c.textContent.trim() : 'no-checks-section'; })()"), 200);
                report["checksShelfCards"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "String(document.querySelectorAll('#grid .card').length)"), 10);
            }
            finally
            {
                try { _library.Delete(bareId); } catch { }
            }
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        try
        {
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }
        Quit();
    }

    private async Task ProveFreshAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        string? id = null;
        try
        {
            id = "fresh-" + Guid.NewGuid().ToString("n")[..8];
            var skill = new Dastur.Core.Model.Skill
            {
                Id = id,
                Name = "a skill that has never run",
                RecordedAt = DateTimeOffset.UtcNow,
                RecordedOn = new Dastur.Core.Model.RecordedOn { Machine = "this PC", Windows = Environment.OSVersion.VersionString, ScreenWidth = 1024, ScreenHeight = 768, DpiScale = 1 },
            };
            skill.Steps.Add(new Dastur.Core.Model.Step { Index = 0, Kind = Dastur.Core.Model.StepKind.Launch, Text = "notepad.exe" });
            skill.Steps.Add(new Dastur.Core.Model.Step { Index = 1, Kind = Dastur.Core.Model.StepKind.Wait, Text = "WindowPresent notepad" });
            skill.Assertions.Add(new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.ProcessRunning, Value = "notepad" });
            _library.Save(skill);
            report["seededSteps"] = skill.Steps.Count;
            report["seededAssertions"] = skill.Assertions.Count;

            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await Task.Delay(900);
            var freshSaid = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const f = document.querySelector('.panel .fresh');" +
                " if (!f) return JSON.stringify('');" +
                " return JSON.stringify(f.innerHTML.replace(/\\s+/g, ' ').trim()); })()")) ?? "";
            report["freshSaid"] = Trim(freshSaid, 400);
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        finally
        {
            if (id is not null) { try { _library.Delete(id); } catch { } }
        }
        try
        {
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }
        Quit();
    }

    private async Task ProveWhereAsync(string path, string mode = "where")
    {
        var report = new Dictionary<string, object?>();
        System.Diagnostics.Process? opened = null;
        try
        {
            opened = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe")
            {
                UseShellExecute = true,
                // A normal window, not a minimised one: the place this check reads has to be the place the run will find
                // the control at, and a minimised window reports a place that changes the moment it is restored.
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Normal,
            });
            Dastur.Core.Targeting.FoundElement? editor = null;
            Dastur.Core.Model.Bounds? frame = null;
            string? windowTitle = null;
            using (var resolver = new Dastur.Windows.UiaResolver())
            {
                // The place is read twice and has to agree with itself: a window that has just opened is still settling,
                // and a place read mid-animation is a place the run will not find the control at. That is exactly how the
                // first version of this check recorded a position the control had already left.
                Dastur.Core.Model.Bounds? settled = null;
                var deadline = DateTime.UtcNow.AddSeconds(25);
                while (DateTime.UtcNow < deadline && settled is null)
                {
                    foreach (var controlType in new[] { "Document", "Edit" })
                    {
                        var found = resolver.Find(new Dastur.Core.Model.ElementTarget
                        {
                            Process = Dastur.Core.Library.SampleSkill.Process,
                            ControlType = controlType,
                        });
                        editor = found.FirstOrDefault(f => f.Target.IsIdentifiable);
                        if (editor is not null) break;
                    }
                    if (editor?.Target.LastBounds is not { } now) { await Task.Delay(400); continue; }
                    await Task.Delay(700);
                    var again = editor;
                    foreach (var controlType in new[] { "Document", "Edit" })
                    {
                        var found = resolver.Find(new Dastur.Core.Model.ElementTarget
                        {
                            Process = Dastur.Core.Library.SampleSkill.Process,
                            ControlType = controlType,
                        });
                        var same = found.FirstOrDefault(f => f.Target.IsIdentifiable);
                        if (same is not null) { again = same; break; }
                    }
                    if (again?.Target.LastBounds is { } second && second.X == now.X && second.Y == now.Y)
                    {
                        editor = again;
                        settled = second;
                    }
                }
                report["settledAfterMs"] = deadline - DateTime.UtcNow;
                if (settled is null) editor = null;
                if (settled is not null && (mode == "windowright" || mode == "waiting" || mode == "help" || mode == "narrow"))
                {
                    // The window the step belongs to, by the name Windows gives it, so the sentence can say which window
                    // is on screen while the control it wants is not there.
                    // The same list the engine reads when it asks whether the step's window is on screen: the visible
                    // windows Windows reports, filtered to the program the skill is about. Reading it from anywhere else
                    // would let the check pass while the run saw a different list.
                    // The window this check opened, not the first window of its program: with several Notepads open the
                    // first one is whichever Windows lists first, and the step would name a window the run is not looking at.
                    windowTitle = opened is { HasExited: false }
                        ? resolver.WindowTitleOfProcess(opened.Id)
                        : resolver.WindowTitleOf(Dastur.Core.Library.SampleSkill.Process);
                }
                if (settled is not null && mode == "windowmoved")
                {
                    // The window's own rectangle, so the control's place inside it can be recorded. That anchor is what
                    // survives the window being moved, and it is the case this check drives.
                    frame = resolver.WindowBoundsOf(editor!);
                    if (frame is null)
                    {
                        report["ok"] = false;
                        report["error"] = "the notepad window has no rectangle, so a place inside it cannot be recorded";
                        return;
                    }
                }
                if (settled is not null && (mode == "moved" || mode == "windowmoved"))
                {
                    // The place is recorded first and the window moves after, so the skill holds the place the control
                    // used to be at while the screen it was recorded on has not changed. That is the case where the
                    // recorded place cannot be trusted and the control has to be found again.
                    var shifted = resolver.MoveWindowOf(editor!, 40, 30);
                    report["windowMoved"] = shifted ? "yes" : "no";
                    if (!shifted)
                    {
                        report["ok"] = false;
                        report["error"] = "the notepad window would not move, so the case where the control is not where the skill put it cannot be driven here";
                        return;
                    }
                    report["windowFrameBefore"] = frame is { } before ? $"{before.X},{before.Y}" : "";
                    await Task.Delay(1200);
                }
            }
            if (editor?.Target.LastBounds is not { } bounds)
            {
                report["ok"] = false;
                report["error"] = "no editor control with a place on the screen could be found in notepad, so there is nothing to record a position for";
            }
            else
            {
                var id = "where-check-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
                // Two decisions are driven by this one switch, and they are the two ways a control is recognised: by
                // where it was, and by the id Windows gives it. The id one has no recorded place, so the position rule
                // cannot answer and the id rule is the only one left.
                var byId = mode == "byid";
                var byName = mode == "byname";
                var moved = mode == "moved" || mode == "windowmoved";
                // The sixth kind: the window is on screen and the control it wants is not there at all, so the decision is
                // taken on low confidence and the engine looks again before it gives up.
                var absent = mode == "windowright" || mode == "learned" || mode == "waiting" || mode == "help" || mode == "narrow";
                var waiting = mode == "waiting";
                // The help beside the two buttons a failed step offers: the one place a person decides what to do next.
                var help = mode == "help";
                var learned = mode == "learned";
                if (byId && string.IsNullOrEmpty(editor.Target.AutomationId))
                {
                    report["ok"] = false;
                    report["error"] = "the editor in notepad has no automation id on this machine, so the by-id decision cannot be driven here";
                }
                else
                {
                var target = new Dastur.Core.Model.ElementTarget
                {
                    Process = editor.Target.Process,
                    ControlType = absent ? "Edit" : editor.Target.ControlType,
                    Name = byId ? null : absent ? "no-such-control-for-the-check" : editor.Target.Name,
                    // By name means by name and type: no id, because an id would decide it first, and no recorded place,
                    // because the position rule only answers on the screen the skill was recorded on.
                    // By id keeps the id and drops everything else, so the id is the only rule that can answer. By name
                    // drops the id, so a name and a type is all the matcher has left.
                    AutomationId = byName || absent ? null : editor.Target.AutomationId,
                    ClassName = byId || absent ? null : editor.Target.ClassName,
                    LastBounds = byId || byName || absent ? null : bounds,
                    // A skill recorded with its window still around the control carries the place inside the window, which
                    // is what tells a moved window from a moved control.
                    AnchorX = mode == "windowmoved" && frame is { } recordedFrame ? bounds.X - recordedFrame.X : null,
                    AnchorY = mode == "windowmoved" && frame is { } recordedFrameY ? bounds.Y - recordedFrameY.Y : null,
                };
                var skill = new Dastur.Core.Model.Skill
                {
                    Id = id,
                    Name = "where it was recorded " + id[^6..],
                    RecordedAt = DateTimeOffset.Now,
                    RecordedOn = new Dastur.Core.Model.RecordedOn
                    {
                        Machine = "this PC",
                        Windows = Environment.OSVersion.VersionString,
                        // A by-id decision must not be reachable through the position rule, and that rule only answers
                        // when the screen is the one the skill was recorded on. By name keeps a screen, because the
                        // sentence says which screen the control was found on and a zero would put "0x0" in it: it
                        // records a screen that is not this one, which is the situation the rule exists for.
                        ScreenWidth = byId ? 0 : byName ? 1280 : screen.Width,
                        ScreenHeight = byId ? 0 : byName ? 1024 : screen.Height,
                        DpiScale = 1,
                    },
                    // No launch step: the Notepad this check measured is the one the run must find the control in. A launch
                    // step opened a second window somewhere else, and the decision came out as "the screen moved" - which
                    // is the honest answer to the wrong question.
                    Steps =
                    {
                        new Dastur.Core.Model.Step
                        {
                            Index = 0, Kind = Dastur.Core.Model.StepKind.SetText, Text = "where it was recorded",
                            Target = target,
                            WindowTitle = absent ? windowTitle : null,
                            TimeoutMs = waiting ? 9000 : absent ? 4000 : 8000,
                        },
                    },
                };
                if (learned)
                {
                    // The seventh kind: the app has worked this screen out before, so the answer is remembered rather than
                    // asked for again. The key is computed the way the engine computes it - the same find, the same window
                    // list, the same screen - because a key built any other way would be a check asking a different
                    // question about the same fact.
                    using var keyResolver = new Dastur.Windows.UiaResolver();
                    var candidates = keyResolver.Find(target);
                    var key = Dastur.Core.Policy.ShapeKey.Of(
                        new Dastur.Core.Policy.ScreenInfo(screen.Width, screen.Height, 1),
                        keyResolver.WindowTitles().FirstOrDefault(),
                        candidates.Select(c => c.Target));
                    var real = candidates.FirstOrDefault(c => c.Target.LastBounds is not null) ?? candidates.FirstOrDefault();
                    if (real is null)
                    {
                        report["ok"] = false;
                        report["error"] = "the notepad editor is not among the candidates for a control that is not on the screen, so a learned answer cannot be attached to it";
                        return;
                    }
                    skill.Learned = new List<Dastur.Core.Model.LearnedTarget>
                    {
                        new()
                        {
                            ShapeKey = key,
                            StepIndex = 0,
                            Target = real.Target,
                            Confidence = 0.88,
                            Why = "the field the note goes in",
                            Consultant = "qwen2.5vl:3b",
                            At = DateTimeOffset.UtcNow,
                        },
                    };
                    report["learnedKey"] = key;
                    report["learnedWhy"] = "the field the note goes in";
                }
                report["recordedAt"] = $"{bounds.X},{bounds.Y}";
                report["windowTitle"] = windowTitle ?? "";
                report["recordedScreen"] = $"{screen.Width}x{screen.Height}";
                _library.Save(skill);
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                await Task.Delay(500);
                var name = JsonSerializer.Serialize(skill.Name);
                // The card has to be drawn before the run is asked for: the page renders the shelf from the state it was
                // last sent, and a check that posts a run at a card that is not there gets no run at all - which then reads
                // as an empty record rather than as the thing that went wrong.
                var clicked = "";
                for (var attempt = 0; attempt < 6 && clicked != "clicked"; attempt++)
                {
                    if (attempt > 0)
                    {
                        Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                        await Task.Delay(400);
                    }
                    clicked = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const cards = [...document.querySelectorAll('.card')];" +
                        " const c = cards.find((x) => (x.innerText || '').includes(" + name + "));" +
                        " if (c) c.click(); return JSON.stringify(c ? 'clicked' : 'no card'); })()")) ?? "";
                }
                report["cardClicked"] = clicked;
                await Task.Delay(600);

                var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'run',id:" + JsonSerializer.Serialize(id) + "})");
                if (waiting)
                {
                    // What the window says while the run waits for a control that is not there yet. This is the only
                    // moment a run sits still, and the only moment the program knows why.
                    await Task.Delay(1500);
                    var boxSaid = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const b = document.getElementById('running');" +
                        " if (!b || b.hidden) return JSON.stringify('');" +
                        " return JSON.stringify(b.innerHTML.replace(/\\s+/g, ' ').trim()); })()")) ?? "";
                    report["waitingBox"] = Trim(boxSaid, 400);
                }
                var waited = 0;
                Dastur.Core.History.RunRecord? record = null;
                while (waited < 120_000)
                {
                    await Task.Delay(500);
                    waited += 500;
                    record = ReadHistoryQuietly(history, id).LastOrDefault();
                    if (record is not null) break;
                }
                report["recordWaitedMs"] = waited;
                if (record is null)
                {
                    // A check that reads an empty record and reports an empty decision is a check lying about what it saw.
                    report["ok"] = false;
                    report["error"] = "the run wrote no record at all, so nothing about it can be read (the card was '" + clicked + "')";
                    return;
                }
                report["recordStatus"] = record?.Status ?? "";
                var decision = record?.Decisions.FirstOrDefault();
                report["decisionRule"] = decision?.Rule ?? "";
                report["decisionWhyKind"] = decision?.Why?.Kind ?? "";
                report["decisionControl"] = decision?.Why?.Control ?? "";
                report["decisionWhere"] = decision?.Why?.Where ?? "";
                report["decisionScreen"] = decision?.Why?.Screen ?? "";
                report["decisionCount"] = record?.Decisions.Count ?? 0;
                // The reason the run gave up, so a leg can assert the run failed for the reason this kind is about rather
                // than only that it failed.
                report["recordReasonCode"] = record?.ReasonCode ?? "";
                report["recordReason"] = Trim(record?.Reason ?? "", 400);
                // Where the run actually found it. Without this the record says "the window moved" and gives no way to
                // see by how much, which is the difference between a check that can be fixed and one that can only be
                // guessed at.
                var stepFound = record?.Steps.FirstOrDefault(st => st.Found is not null)?.Found;
                report["runFoundAt"] = stepFound?.LastBounds is { } foundAt ? $"{foundAt.X},{foundAt.Y}" : "";

                var forPage = 0;
                var markup = "";
                while (forPage < 30_000)
                {
                    await Task.Delay(500);
                    forPage += 500;
                    markup = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const li = document.querySelector('.card.sel .decision') || document.querySelector('.panel .decision');" +
                        " if (!li) return JSON.stringify(''); const s = li.querySelector('.says'); const small = li.querySelector('small');" +
                        " return JSON.stringify(((s ? s.innerHTML : '') + ' ' + (small ? small.innerHTML : '')).replace(/\\s+/g, ' ').trim()); })()")) ?? "";
                    if (markup.Length > 0) break;
                }
                report["cardWaitedMs"] = forPage;
                if (mode == "narrow")
                {
                    // The line's own geometry, in numbers: the head of the decision, the sentence under it that names the control,
                    // whether either stays inside its box in a narrow window, and whether every marked name stays on its line.
                    // Both are measured on purpose. The head is short ("1 · the window · 60%") and fits almost anywhere; the long
                    // sentence with the name in it is the one under it, and a check that measured only the head would pass on a
                    // page whose reason ran off the side.
                    var measured = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const li = document.querySelector('.card.sel .decision') || document.querySelector('.panel .decision');" +
                        " if (!li) return JSON.stringify({ found: false });" +
                        " const rect = (el) => { const r = el.getBoundingClientRect(); return { left: r.left, right: r.right, top: r.top, bottom: r.bottom }; };" +
                        " const line = (el) => el ? { lines: el.getClientRects().length, box: rect(el), clipped: el.scrollWidth - el.clientWidth } : null;" +
                        " const head = li.querySelector('.says'), why = li.querySelector('small');" +
                        " const marks = [...li.querySelectorAll('bdi')].map((b) => { const r = b.getBoundingClientRect();" +
                        " return { text: b.textContent || '', left: r.left, right: r.right, top: r.top, bottom: r.bottom, inReason: !!why && why.contains(b) }; });" +
                        " return JSON.stringify({ found: true, width: window.innerWidth, head: line(head), reason: line(why)," +
                        " column: rect(li.querySelector('.d') || li)," +
                        // The name at the top of the panel, and how much of the panel it was given. It is the person's own
                        // sentence - a task they asked for in words is a long one - and beside three buttons in the window's
                        // narrowest width it was squeezed to 61 px, a tower of one or two words a line.
                        " title: (() => { const t = document.getElementById('panelTitle'), ph = document.querySelector('.panel')," +
                        " a = document.querySelector('.phtop .acts'); if (!t || !ph) return null;" +
                        " return { width: Math.round(t.getBoundingClientRect().width), panel: Math.round(ph.getBoundingClientRect().width)," +
                        " acts: a ? Math.round(a.getBoundingClientRect().width) : -1," +
                        " lines: t.getClientRects().length }; })()," +
                        " pageOverflow: document.documentElement.scrollWidth - document.documentElement.clientWidth, marks }); })()")) ?? "";
                    report["narrowSaid"] = Trim(measured, 1200);
                }
                if (help)
                {
                    var helped = JsonSerializer.Deserialize<string>(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const h = document.querySelector('.step.failed .helped');" +
                        " if (!h) return JSON.stringify('');" +
                        " return JSON.stringify(h.innerHTML.replace(/\\s+/g, ' ').trim()); })()")) ?? "";
                    report["failedHelp"] = Trim(helped, 400);
                }
                report["decisionMarkup"] = Trim(markup, 500);
                try { _library.Delete(id); } catch { }
                report["ok"] = true;
                }
            }
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        finally
        {
            try { if (opened is { HasExited: false }) opened.Kill(); } catch { }
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// The second step-failure kind, driven on purpose: a control that nearly matched and did not reach the bar. The
    /// skill is the sample with its own control made nearly right - one letter more in the name - so the nearest thing on
    /// the screen really is the control the skill was written for, and the sentence has to name it in the window's own
    /// language rather than in the English sentence the engine built.
    /// </summary>
    private async Task ProveNearAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            var (seededNow, seedingSaid) = Dastur.Windows.SampleSeeder.Seed(_library, overwrite: true, budget: TimeSpan.FromSeconds(20), language: _lang);
            report["seededNow"] = seededNow;
            report["seedingSaid"] = seedingSaid;
            var source = _library.List().FirstOrDefault(sk => string.Equals(sk.Id, Dastur.Core.Library.SampleSkill.Id, StringComparison.OrdinalIgnoreCase));
            var step = source?.Steps.LastOrDefault(st => st.Target is not null);
            if (source is null || step?.Target is null)
            {
                report["ok"] = false;
                report["error"] = "the shelf has no sample skill with a control in it, so there is nothing to nearly match";
            }
            else
            {
                var id = "near-check-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                // A word the control's own name contains, and no automation id: an id would match outright, and a name
                // that is not a substring scores nothing at all. This lands between the two - close, and not close
                // enough - which is the only place the "nearly matched" sentence exists.
                var nearly = new Dastur.Core.Model.ElementTarget
                {
                    Process = step.Target.Process,
                    ControlType = step.Target.ControlType,
                    ClassName = step.Target.ClassName,
                    Name = "Text",
                    LastBounds = step.Target.LastBounds,
                };
                report["nearlyName"] = nearly.Name;
                var copy = new Dastur.Core.Model.Skill
                {
                    Id = id,
                    Name = source.Name + " (near miss)",
                    RecordedAt = DateTimeOffset.Now,
                    RecordedOn = source.RecordedOn,
                    Parameters = source.Parameters,
                    Steps = new List<Dastur.Core.Model.Step>(source.Steps),
                    Assertions = source.Assertions,
                    Origin = source.Origin,
                };
                var index = copy.Steps.FindIndex(st => ReferenceEquals(st, step));
                if (index < 0) index = copy.Steps.Count - 1;
                copy.Steps[index] = new Dastur.Core.Model.Step
                {
                    Index = step.Index,
                    Kind = step.Kind,
                    Text = step.Text,
                    Target = nearly,
                    TimeoutMs = 6000,
                    WindowTitle = step.WindowTitle,
                };
                _library.Save(copy);
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                await Task.Delay(500);
                var name = JsonSerializer.Serialize(copy.Name);
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const cards = [...document.querySelectorAll('.card')];" +
                    " const c = cards.find((x) => (x.innerText || '').includes(" + name + "));" +
                    " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
                await Task.Delay(600);

                var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'run',id:" + JsonSerializer.Serialize(id) + "})");
                var waited = 0;
                Dastur.Core.History.RunRecord? record = null;
                while (waited < 120_000)
                {
                    await Task.Delay(500);
                    waited += 500;
                    record = ReadHistoryQuietly(history, id).LastOrDefault();
                    if (record is not null) break;
                }
                report["recordWaitedMs"] = waited;
                report["recordStatus"] = record?.Status ?? "";
                report["recordReasonCode"] = record?.ReasonCode ?? "";
                report["recordReason"] = Trim(record?.Reason ?? "", 300);
                report["recordNearestKind"] = record?.ReasonInfo?.NearestKind ?? "";
                report["recordNearestName"] = record?.ReasonInfo?.NearestName ?? "";
                report["recordNearestId"] = record?.ReasonInfo?.NearestId ?? "";
                report["recordNearestProcess"] = record?.ReasonInfo?.NearestProcess ?? "";
                report["recordWindow"] = record?.ReasonInfo?.Window ?? "";

                var forPage = 0;
                Dictionary<string, object?> read = new();
                while (forPage < 30_000)
                {
                    await Task.Delay(500);
                    forPage += 500;
                    read = await ReadReasonAsync(id);
                    if ((read["reasonText"] as string ?? "").Length > 0) break;
                }
                report["cardWaitedMs"] = forPage;
                foreach (var pair in read) report[pair.Key] = pair.Value;
                try { _library.Delete(id); } catch { }
                report["ok"] = true;
            }
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// The fourth failure kind: an assertion that failed. The skill did its steps and then checked what it had done, and
    /// what it found was not what it expected - the one failure where both halves of the sentence are the target's own
    /// words: what it wanted and what it saw. The check copies the shelf's skill, adds that check with a value the field
    /// will not hold, runs it the way the window runs it, and reads the line under the red verdict.
    /// </summary>
    private async Task ProveAssertAsync(string path, string mode = "value")
    {
        var report = new Dictionary<string, object?>();
        try
        {
            // By id, not by position: the shelf carries whatever the checks before this one left on it, and the first
            // card was a taught skill whose window had been closed - so the run stopped at its first step, before any
            // check of its own ever ran. The sample is the one skill this check can be sure has a control on a machine
            // it just installed on, and it opens the program it types into itself.
            // The shelf this check gets is whatever the legs before it left behind, and one of them had already taken the
            // sample away. The sample is written again here, the way the installer writes it, so the check brings its own
            // subject instead of hoping the shelf still holds one.
            var (seededNow, seedingSaid) = Dastur.Windows.SampleSeeder.Seed(_library, overwrite: true, budget: TimeSpan.FromSeconds(20), language: _lang);
            report["seededNow"] = seededNow;
            report["seedingSaid"] = seedingSaid;
            var source = _library.List().FirstOrDefault(sk => string.Equals(sk.Id, Dastur.Core.Library.SampleSkill.Id, StringComparison.OrdinalIgnoreCase));
            if (source is null)
            {
                report["ok"] = false;
                report["error"] = "the shelf has no sample skill (" + Dastur.Core.Library.SampleSkill.Id + "), so there is nothing whose control this check could ask about";
            }
            else
            {
                var step = source.Steps.LastOrDefault(st => st.Target is not null);
                if (step?.Target is null)
                {
                    report["ok"] = false;
                    report["error"] = "no step in this skill has a control to check";
                }
                else
                {
                    // A name nobody has run before. Both checks shared one id, so the second leg read the first leg's
                    // record - it was in the history already, and the leg took the newest record for that id without
                    // waiting for its own. It reported the value check's failure as the presence check's, which is a
                    // green-looking proof of the wrong thing.
                    var id = mode + "-check-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    var copy = new Dastur.Core.Model.Skill
                    {
                        Id = id,
                        Name = source.Name + " (assertion check)",
                        RecordedAt = DateTimeOffset.Now,
                        RecordedOn = source.RecordedOn,
                        Parameters = source.Parameters,
                        Steps = source.Steps,
                        Assertions = source.Assertions,
                        Origin = source.Origin,
                    };
                    // Two kinds of check are proved by this one switch. The value check asks a control that is there
                    // what it holds; the presence check asks for a control that is not there at all, which is the one
                    // failure with a place and no values in it.
                    copy.Assertions.Add(mode switch
                    {
                        "present" => new Dastur.Core.Model.Assertion
                        {
                            Kind = Dastur.Core.Model.AssertionKind.ElementPresent,
                            Target = new Dastur.Core.Model.ElementTarget
                            {
                                Process = Dastur.Core.Library.SampleSkill.Process,
                                ControlType = "Edit",
                                Name = "no-such-control-for-the-check",
                            },
                        },
                        "text" => new Dastur.Core.Model.Assertion
                        {
                            Kind = Dastur.Core.Model.AssertionKind.TextPresent,
                            Target = step.Target,
                            Value = "a text the field will not contain",
                        },
                        "window" => new Dastur.Core.Model.Assertion
                        {
                            Kind = Dastur.Core.Model.AssertionKind.WindowPresent,
                            Value = "a window that is not open",
                        },
                        "process" => new Dastur.Core.Model.Assertion
                        {
                            Kind = Dastur.Core.Model.AssertionKind.ProcessRunning,
                            Value = "no-such-program-for-the-check",
                        },
                        "file" => new Dastur.Core.Model.Assertion
                        {
                            Kind = Dastur.Core.Model.AssertionKind.FileExists,
                            Value = Path.Combine(Path.GetTempPath(), "no-such-file-for-the-check.txt"),
                        },
                        _ => new Dastur.Core.Model.Assertion
                        {
                            Kind = Dastur.Core.Model.AssertionKind.ElementValue,
                            Target = step.Target,
                            Value = "a value the field will not hold",
                        },
                    });
                    _library.Save(copy);
                    Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                    await Task.Delay(500);
                    var name = JsonSerializer.Serialize(copy.Name);
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const cards = [...document.querySelectorAll('.card')];" +
                        " const c = cards.find((x) => (x.innerText || '').includes(" + name + "));" +
                        " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
                    await Task.Delay(600);

                    var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "window.chrome.webview.postMessage({type:'run',id:" + JsonSerializer.Serialize(id) + "})");
                    var waited = 0;
                    Dastur.Core.History.RunRecord? record = null;
                    while (waited < 120_000)
                    {
                        await Task.Delay(500);
                        waited += 500;
                        record = ReadHistoryQuietly(history, id).LastOrDefault();
                        if (record is not null) break;
                    }
                    report["recordWaitedMs"] = waited;
                    report["recordStatus"] = record?.Status ?? "";
                    report["recordReasonCode"] = record?.ReasonCode ?? "";
                    report["recordWanted"] = record?.ReasonInfo?.Wanted ?? "";
                    report["recordSaw"] = record?.ReasonInfo?.Saw ?? "";
                    report["recordWhereKind"] = record?.ReasonInfo?.WhereKind ?? "";
                    report["recordWhereName"] = record?.ReasonInfo?.WhereName ?? "";
                    report["recordWhereId"] = record?.ReasonInfo?.WhereId ?? "";
                    report["recordWhereProcess"] = record?.ReasonInfo?.WhereProcess ?? "";
                    // The same "saw" as a list, because the window's sentence marks each title on its own: a check that
                    // compares a mark against the joined sentence would reject every correct mark.
                    report["recordSawList"] = string.Join(" | ", record?.ReasonInfo?.SawList ?? new List<string>());
                    report["recordReason"] = Trim(record?.Reason ?? "", 300);

                    var forPage = 0;
                    Dictionary<string, object?> read = new();
                    while (forPage < 30_000)
                    {
                        await Task.Delay(500);
                        forPage += 500;
                        read = await ReadReasonAsync(id);
                        if ((read["reasonText"] as string ?? "").Length > 0) break;
                    }
                    report["cardWaitedMs"] = forPage;
                    foreach (var pair in read) report[pair.Key] = pair.Value;
                    try { _library.Delete(id); } catch { }
                    report["ok"] = true;
                }
            }
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// The second failure kind: the program is open and its window never came. A skill that waits for a window Dastur
    /// itself does not show - the window of this app in an Arabic window is titled in Arabic - is run the way the window
    /// runs it, and the line under the red verdict is read the same way the first kind's is.
    /// </summary>
    /// <summary>
    /// A step that types into a field which takes a secret. The window shows, under every step, the control it resolved
    /// and the value it used, so a person can see a wrong control for themselves - and that must never print a password.
    /// This runs such a step against the test app's passcode field and looks for the value in three places: the run's
    /// record, the window, and this report. Any of the three holding it is the failure.
    /// </summary>
    private async Task ProveSecretAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            // Every wait in the body is bounded, and so is the body: a page that stops answering would otherwise hang
            // this until the job gave up, and the job would then have nothing to say about what it saw. The watchdog
            // still writes the report, and the report names the stage it reached - which is the difference between "the
            // window printed the secret" and "the window never got that far".
            var body = ProveSecretBodyAsync(report);
            if (await Task.WhenAny(body, Task.Delay(90_000)) != body)
            {
                report["error"] = "the check did not finish within 90 seconds";
            }
        }
        catch (Exception ex)
        {
            report["error"] = ex.Message;
        }
        report["stage"] = _secretStage;
        report["ok"] = !report.ContainsKey("error");
        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }
        try { _library.Delete("secret-step-check"); } catch { }
        Quit();
    }

    /// <summary>How far the secret-step check got, for a report that has to explain a check that never finished.</summary>
    private string _secretStage = "starting";

    private async Task ProveSecretBodyAsync(Dictionary<string, object?> report)
    {
        const string secretValue = "hunter2-do-not-print";
        var id = "secret-step-check";
        var skill = new Dastur.Core.Model.Skill { Id = id, Name = "type a passcode" };
        skill.Steps.Add(new Dastur.Core.Model.Step
        {
            Index = 0, Kind = Dastur.Core.Model.StepKind.SetText, Text = secretValue, TimeoutMs = 5000,
            Target = new ElementTarget
            {
                Process = "Dastur.TestTarget", ControlType = "Edit", AutomationId = "passcode", Name = "Passcode",
            },
        });
        skill.Assertions.Add(new Dastur.Core.Model.Assertion
        {
            Kind = Dastur.Core.Model.AssertionKind.WindowPresent, Value = "Dastur Target",
        });
        _secretStage = "saving the skill";
        _library.Save(skill);

        _secretStage = "waiting for the page";
        Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
        await WaitForPage("String(document.querySelectorAll('.card').length)", v => v.Trim('"') is not ("0" or "-1"), 10_000);
        var name = JsonSerializer.Serialize(skill.Name);
        await _web.CoreWebView2.ExecuteScriptAsync(
            "(() => { const cards = [...document.querySelectorAll('.card')];" +
            " const c = cards.find((x) => (x.innerText || '').includes(" + name + "));" +
            " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");

        _secretStage = "waiting for the run";
        var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
        var idJson = JsonSerializer.Serialize(id);
        await _web.CoreWebView2.ExecuteScriptAsync(
            "window.chrome.webview.postMessage({type:'run',id:" + idJson + "})");
        var waited = 0;
        while (waited < 45_000 && !history.Read(id).Any())
        {
            await Task.Delay(500);
            waited += 500;
        }
        var run = history.Read(id).LastOrDefault();
        var step = run?.Steps.FirstOrDefault();
        report["runStatus"] = run?.Status ?? "no run recorded";
        report["recordUsed"] = step?.Used ?? "";
        report["recordSecret"] = step?.UsedSecret ?? false;
        report["recordChars"] = step?.UsedChars ?? 0;
        report["recordHoldsTheValue"] = (step?.Used ?? "").Contains(secretValue, StringComparison.Ordinal);

        // The panel is where a person reads the step, so the value has to be absent from what the page draws as well
        // as from what the record holds.
        _secretStage = "reading the panel";
        await WaitForPage("String(document.querySelectorAll('.step').length)", v => v.Trim('"') != "0", 15_000);
        report["panelSteps"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
            "String(document.querySelectorAll('.step').length)"), 10);
        report["panelStepSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
            "(() => { const s = document.querySelector('.step');" +
            " return s ? s.innerText.replace(/\\s+/g,' ').trim() : ''; })()"), 300);
        // The masked line is the one the page draws under a step whose value was a secret: it says how much was typed
        // and nothing else. Looking for the word "hidden" alone would pass on any sentence containing it, so the
        // element itself has to be the masked one.
        report["panelShowsHidden"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
            "document.querySelector('.step small.hidden') ? 'yes' : 'no'"), 5) == "yes";
        report["panelHiddenSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
            "(() => { const s = document.querySelector('.step small.hidden');" +
            " return s ? s.innerText.trim() : ''; })()"), 200);
        report["pageHoldsTheValue"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
            "(document.body.innerText || '').includes(" + JsonSerializer.Serialize(secretValue) + ") ? 'yes' : 'no'"), 5) == "yes";
        _secretStage = "done";
    }

    private async Task ProveWindowFailAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            // A program that is running with no window at all, and a skill that waits for its window. A program with a
            // visible window cannot be used here: the resolver counts a window as present if it belongs to the program
            // the name points at, so "notepad.exe" finds Notepad's window however it is titled. A console program run
            // without a window is the real shape of this failure - something is running, and the window a person expects
            // from it will never be there.
            var hidden = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ping", "-n 60 127.0.0.1")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            var started = System.Diagnostics.Stopwatch.StartNew();
            while (started.ElapsedMilliseconds < 20_000 &&
                   System.Diagnostics.Process.GetProcessesByName("PING").Length == 0)
                await Task.Delay(250);
            report["hiddenStarted"] = System.Diagnostics.Process.GetProcessesByName("PING").Length > 0;

            var id = "window-fail-check";
            var skill = new Dastur.Core.Model.Skill { Id = id, Name = "a window that never comes" };
            skill.Steps.Add(new Dastur.Core.Model.Step
            {
                Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.WindowPresent, Value = "PING" },
                TimeoutMs = 2000,
            });
            skill.Assertions.Add(new Dastur.Core.Model.Assertion
            {
                Kind = Dastur.Core.Model.AssertionKind.WindowPresent, Value = "PING",
            });
            _library.Save(skill);
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await WaitForPage("String(document.querySelectorAll('.card').length)", v => v.Trim('"') is not ("0" or "-1"), 10_000);

            var name = JsonSerializer.Serialize(skill.Name);
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const cards = [...document.querySelectorAll('.card')];" +
                " const c = cards.find((x) => (x.innerText || '').includes(" + name + "));" +
                " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
            await Task.Delay(600);

            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            await _web.CoreWebView2.ExecuteScriptAsync(
                "window.chrome.webview.postMessage({type:'run',id:" + JsonSerializer.Serialize(id) + "})");
            var waited = 0;
            Dastur.Core.History.RunRecord? record = null;
            while (waited < 120_000)
            {
                await Task.Delay(500);
                waited += 500;
                record = ReadHistoryQuietly(history, id).LastOrDefault();
                if (record is not null) break;
            }
            report["recordWaitedMs"] = waited;
            report["recordStatus"] = record?.Status ?? "";
            report["recordReasonCode"] = record?.ReasonCode ?? "";
            report["recordReason"] = Trim(record?.Reason ?? "", 300);

            var forPage = 0;
            Dictionary<string, object?> read = new();
            while (forPage < 30_000)
            {
                await Task.Delay(500);
                forPage += 500;
                read = await ReadReasonAsync(id);
                if ((read["reasonText"] as string ?? "").Length > 0) break;
            }
            report["cardWaitedMs"] = forPage;
            foreach (var pair in read) report["reason" + pair.Key[6..]] = pair.Value;

            try { _library.Delete(id); } catch { }
            try { if (hidden is { HasExited: false }) hidden.Kill(); } catch { }

            // The other window failure: the program is not on this machine at all, so its window was never going to come.
            // A person meets this when the program was renamed, moved or uninstalled - the fix is to open it, and the
            // sentence says so rather than naming a window that could not exist.
            var missingId = "missing-program-check";
            var missing = new Dastur.Core.Model.Skill { Id = missingId, Name = "a program that is not here" };
            missing.Steps.Add(new Dastur.Core.Model.Step
            {
                Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                Wait = new Dastur.Core.Model.WaitFor
                {
                    Kind = Dastur.Core.Model.WaitKind.WindowPresent,
                    Value = "no-such-program-for-the-check",
                },
                TimeoutMs = 2000,
            });
            missing.Assertions.Add(new Dastur.Core.Model.Assertion
            {
                Kind = Dastur.Core.Model.AssertionKind.WindowPresent, Value = "no-such-program-for-the-check",
            });
            _library.Save(missing);
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await Task.Delay(500);
            var missingName = JsonSerializer.Serialize(missing.Name);
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const cards = [...document.querySelectorAll('.card')];" +
                " const c = cards.find((x) => (x.innerText || '').includes(" + missingName + "));" +
                " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
            await Task.Delay(600);

            var missingHistory = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            await _web.CoreWebView2.ExecuteScriptAsync(
                "window.chrome.webview.postMessage({type:'run',id:" + JsonSerializer.Serialize(missingId) + "})");
            var missingWaited = 0;
            Dastur.Core.History.RunRecord? missingRecord = null;
            while (missingWaited < 120_000)
            {
                await Task.Delay(500);
                missingWaited += 500;
                missingRecord = missingHistory.Read(missingId).LastOrDefault();
                if (missingRecord is not null) break;
            }
            report["missingWaitedMs"] = missingWaited;
            report["missingStatus"] = missingRecord?.Status ?? "";
            report["missingReasonCode"] = missingRecord?.ReasonCode ?? "";
            report["missingReason"] = Trim(missingRecord?.Reason ?? "", 300);

            var missingForPage = 0;
            Dictionary<string, object?> missingRead = new();
            while (missingForPage < 30_000)
            {
                await Task.Delay(500);
                missingForPage += 500;
                missingRead = await ReadReasonAsync(missingId);
                if ((missingRead["reasonText"] as string ?? "").Length > 0) break;
            }
            report["missingCardWaitedMs"] = missingForPage;
            foreach (var pair in missingRead) report["missing" + pair.Key[6..]] = pair.Value;
            try { _library.Delete(missingId); } catch { }

            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// The tray is where a person meets Dastur when they are not looking at it, and its sentences are drawn by Windows:
    /// there is no page to ask. This writes a failure the way a scheduled run would, asks the window what it would tell
    /// them, and reads the words it would show - in the language the window is in, naming the skill, with no English of
    /// ours left in it, and said only once.
    /// </summary>
    private async Task ProveNotifyAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            // The skill's name is the person's own words, so the check uses Arabic ones: anything Latin left in the
            // notification after that is ours, not theirs.
            const string name = "مهارة الفحص";
            var id = "notify-check";
            var skill = new Dastur.Core.Model.Skill { Id = id, Name = name };
            skill.Steps.Add(new Dastur.Core.Model.Step { Index = 0, Kind = Dastur.Core.Model.StepKind.Wait, TimeoutMs = 1000 });
            _library.Save(skill);

            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            history.Append(skill, new Dastur.Core.Replay.RunResult
            {
                Verified = false,
                Reason = "the check wrote this failure to prove one reaches you",
                TotalMs = 5,
            }, DateTimeOffset.Now, Environment.MachineName, trigger: "schedule");

            var said = TellAboutFailures();
            report["said"] = string.Join(" || ", said);
            report["shown"] = LastNotification;
            report["toldTwice"] = TellAboutFailures().Count;
            report["saysSomething"] = LastNotification.Trim().Length > 0;
            report["namesTheSkill"] = LastNotification.Contains(name, StringComparison.Ordinal);
            report["englishInSaid"] = string.Join(",", System.Text.RegularExpressions.Regex
                .Matches(LastNotification, "[A-Za-z]{3,}").Select(m => m.Value).Distinct());
            try { _library.Delete(id); } catch { }

            // The other thing the tray says without the window: a timetable Windows would not take back. Its headline used
            // to name nothing - "A timetable could not be put back" - and it arrives over whatever the person was doing
            // and is gone in seconds, so it was the one line with no context around it to fill the gap in.
            //
            // A schedule the app cannot read is the honest way to make one fail: a library a person edited, or one
            // written by an older Dastur, and the timetable cannot be put back because what it says cannot be read. The
            // count of problems is whatever this machine has - a task left behind by another library is reported too,
            // and that is the design - so the check reads the shape rather than a number.
            const string timetableName = "إرسال التقرير";
            var timetableId = "notify-timetable";
            var timetableSkill = new Dastur.Core.Model.Skill { Id = timetableId, Name = timetableName };
            timetableSkill.Steps.Add(new Dastur.Core.Model.Step { Index = 0, Kind = Dastur.Core.Model.StepKind.Wait, TimeoutMs = 1000 });
            _library.Save(timetableSkill);
            var index = _library.ReadIndex();
            index.Schedules[timetableId] = "whenever it feels like it";
            _library.WriteIndex(index);

            var check = Dastur.Windows.ScheduledTimetables.Reconcile(_library, ScheduledExecutable());
            var names = TimetableNames(check.Problems);
            var title = Dastur.Core.Notify.TrayText.TimetableTitle(_lang == "ar", names);
            var detail = string.Join("; ", check.Problems.Take(3).Select(p => $"{p.SkillId}: {p.Detail}"));
            var body = Dastur.Core.Notify.TrayText.TimetableBody(_lang == "ar", check.Problems.Count, detail);
            ShowNotification(title, body, ToolTipIcon.Warning);
            report["timetableProblems"] = check.Problems.Count;
            report["timetableNames"] = string.Join(" | ", names);
            report["timetableTitle"] = title;
            report["timetableBody"] = body;
            report["timetableShown"] = LastNotification;
            report["timetableNamesTheSkill"] = title.Contains(timetableName, StringComparison.Ordinal);
            report["timetableIsGeneric"] =
                title.Trim() == Dastur.Core.Notify.TrayText.TimetableTitle(_lang == "ar", Array.Empty<string>()).Trim();
            report["timetableBodyNamesTheSkill"] = body.Contains(timetableId, StringComparison.Ordinal);
            report["timetableEnglishBody"] = string.Join(",", System.Text.RegularExpressions.Regex
                .Matches(body, "[A-Za-z]{3,}").Select(m => m.Value).Distinct());
            report["timetableDetailIsTheEngines"] = detail;
            report["timetableLatinInTitle"] = string.Join(",", System.Text.RegularExpressions.Regex
                .Matches(title, "[A-Za-z]{3,}").Select(m => m.Value).Distinct());

            // And the shelf is left as it was found: the schedule goes, and the skill with it.
            try
            {
                var after = _library.ReadIndex();
                after.Schedules.Remove(timetableId);
                _library.WriteIndex(after);
            }
            catch { }
            try { _library.Delete(timetableId); } catch { }

            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// A save that cannot be written has to say so in the window's own language. The window printed the exception's own
    /// words, in English, inside an Arabic one. This locks the file a rename has to write and asks the window to rename
    /// the skill, the way a person does it, then reads the line it leaves against the window's own table.
    /// </summary>
    private async Task ProveSaveFailedAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        FileStream? lock_ = null;
        var root = _library.Root;
        try
        {
            var id = "save-failed-check";
            var skill = new Dastur.Core.Model.Skill { Id = id, Name = "a skill whose file cannot be written" };
            skill.Steps.Add(new Dastur.Core.Model.Step { Index = 0, Kind = Dastur.Core.Model.StepKind.Wait, TimeoutMs = 1000 });
            var file = _library.Save(skill);
            report["file"] = Path.GetFileName(file);
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await WaitForPage("String(document.querySelectorAll('.card').length)", v => v.Trim('"') is not ("0" or "-1"), 10_000);

            var before = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('lastResult')||{}).innerText || ''"), 300);
            report["lineBefore"] = before;

            // The file the save has to write, held open the way another program would hold it. This is the fault a
            // person meets: their library is on a drive something else has open.
            lock_ = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            await _web.CoreWebView2.ExecuteScriptAsync(
                "window.chrome.webview.postMessage({type:'rename', id:" + JsonSerializer.Serialize(id) +
                ", name:'a new name that cannot be written'})");

            var said = before;
            var waited = 0;
            while (waited < 30_000)
            {
                await Task.Delay(500);
                waited += 500;
                said = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('lastResult')||{}).innerText || ''"), 300);
                if (said != before && said.Trim().Length > 0) break;
            }
            report["waitedMs"] = waited;
            report["said"] = said;
            report["saysSomethingNew"] = said != before && said.Trim().Length > 0;

            // The code the app chose, not a code the check picked in advance: a check that reads the sentence for
            // "save-failed" proves the table and says nothing about whether the app told permission from a file in
            // another program's hands.
            var code = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "((document.getElementById('lastResult')||{}).dataset||{}).reason || ''"), 100);
            report["reasonCode"] = code;
            var wanted = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(function(){var el=document.getElementById('lastResult');var c=el&&el.dataset?el.dataset.reason:'';" +
                "var s=(typeof t==='function'&&c)?(t()[c]||''):'';" +
                "return s.replace('{folder}'," + JsonSerializer.Serialize(root) + ");})()"), 400);
            report["tableSentence"] = wanted;
            report["tableSentenceIsArabic"] = System.Text.RegularExpressions.Regex.IsMatch(wanted, "[\u0600-\u06FF]");
            report["saysTheTablesSentence"] = wanted.Length > 0 && said.Contains(wanted, StringComparison.Ordinal);
            report["englishInSaid"] = string.Join(",", System.Text.RegularExpressions.Regex
                .Matches(said, "[A-Za-z]{3,}").Select(m => m.Value).Distinct());

            // The second case: a failure Windows names and the app does not pass on, which is the one of the four the
            // table has a sentence for that no run had ever shown. A library folder that is not there any more is the
            // honest way to produce one - the drive was pulled, the folder was moved, and what comes back is "path not
            // found", which is none of permission, in use or full. The sentence must then claim nothing and say where
            // the app looked.
            lock_?.Dispose();
            lock_ = null;
            var beforeUnknown = said;
            try { Directory.Delete(root, recursive: true); }
            catch (Exception ex) { report["unknownSetup"] = ex.Message; }
            report["unknownFolderGone"] = !Directory.Exists(root);

            await _web.CoreWebView2.ExecuteScriptAsync(
                "window.chrome.webview.postMessage({type:'rename', id:" + JsonSerializer.Serialize(id) +
                ", name:'a name that cannot be written either'})");

            var unknownSaid = beforeUnknown;
            var unknownWaited = 0;
            while (unknownWaited < 30_000)
            {
                await Task.Delay(500);
                unknownWaited += 500;
                unknownSaid = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('lastResult')||{}).innerText || ''"), 400);
                if (unknownSaid != beforeUnknown && unknownSaid.Trim().Length > 0) break;
            }
            report["unknownWaitedMs"] = unknownWaited;
            report["unknownSaid"] = unknownSaid;
            report["unknownSaysSomethingNew"] = unknownSaid != beforeUnknown && unknownSaid.Trim().Length > 0;
            report["unknownCode"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "((document.getElementById('lastResult')||{}).dataset||{}).reason || ''"), 100);
            var unknownWanted = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(function(){var el=document.getElementById('lastResult');var c=el&&el.dataset?el.dataset.reason:'';" +
                "var s=(typeof t==='function'&&c)?(t()[c]||''):'';" +
                "return s.replace('{folder}'," + JsonSerializer.Serialize(root) + ");})()"), 400);
            report["unknownTableSentence"] = unknownWanted;
            report["unknownSaysTheTablesSentence"] =
                unknownWanted.Length > 0 && unknownSaid.Contains(unknownWanted, StringComparison.Ordinal);
            report["unknownNamesTheFolder"] = unknownSaid.Contains(root, StringComparison.Ordinal);
            report["unknownFolder"] = root;

            // The third case: Windows refuses the write for permission. A library in a folder the person cannot write to
            // is a real fault - it is what happens when someone points Dastur at a folder under Program Files, or a
            // drive that is mounted read-only - and it is the one of the four that is neither in use nor full.
            try
            {
                if (File.Exists(root)) File.Delete(root);
                if (!Directory.Exists(root)) Directory.CreateDirectory(root);
                _library.Save(skill);
                var acl = new System.IO.DirectoryInfo(root).GetAccessControl();
                var me = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
                var deny = new System.Security.AccessControl.FileSystemAccessRule(
                    me,
                    System.Security.AccessControl.FileSystemRights.CreateFiles | System.Security.AccessControl.FileSystemRights.WriteData,
                    System.Security.AccessControl.AccessControlType.Deny);
                acl.AddAccessRule(deny);
                new System.IO.DirectoryInfo(root).SetAccessControl(acl);
                report["deniedApplied"] = true;

                var beforeDenied = unknownSaid;
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'rename', id:" + JsonSerializer.Serialize(id) +
                    ", name:'a name the folder will not take'})");

                var deniedSaid = beforeDenied;
                var deniedWaited = 0;
                while (deniedWaited < 30_000)
                {
                    await Task.Delay(500);
                    deniedWaited += 500;
                    deniedSaid = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(document.getElementById('lastResult')||{}).innerText || ''"), 400);
                    if (deniedSaid != beforeDenied && deniedSaid.Trim().Length > 0) break;
                }
                report["deniedWaitedMs"] = deniedWaited;
                report["deniedSaid"] = deniedSaid;
                report["deniedSaysSomethingNew"] = deniedSaid != beforeDenied && deniedSaid.Trim().Length > 0;
                report["deniedCode"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "((document.getElementById('lastResult')||{}).dataset||{}).reason || ''"), 100);
                var deniedWanted = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(function(){var el=document.getElementById('lastResult');var c=el&&el.dataset?el.dataset.reason:'';" +
                    "var s=(typeof t==='function'&&c)?(t()[c]||''):'';" +
                    "return s.replace('{folder}'," + JsonSerializer.Serialize(root) + ");})()"), 400);
                report["deniedTableSentence"] = deniedWanted;
                report["deniedSaysTheTablesSentence"] =
                    deniedWanted.Length > 0 && deniedSaid.Contains(deniedWanted, StringComparison.Ordinal);

                // The rule has to come off again or the shelf cannot be cleaned up, so it comes off here rather than in
                // the finally block where a failure would leave it on.
                var clean = new System.IO.DirectoryInfo(root).GetAccessControl();
                clean.RemoveAccessRule(deny);
                new System.IO.DirectoryInfo(root).SetAccessControl(clean);
                report["deniedRemoved"] = true;
            }
            catch (Exception ex)
            {
                report["deniedError"] = ex.Message;
            }
            // The Arabic sentence names no path on purpose - a Latin folder dropped into an Arabic line reorders the
            // words around it - so the folder is asserted on the English entry instead of on the screen.
            report["englishSaveFailedHasFolder"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(((strings.en['save-failed']||'').indexOf('{folder}') >= 0))"), 20);

            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }
        finally
        {
            try { lock_?.Dispose(); } catch { }
            try { _library.Delete("save-failed-check"); } catch { }
            // The library is a folder again whatever the check did to it: the next leg reads the same shelf.
            try
            {
                if (File.Exists(root)) File.Delete(root);
                if (!Directory.Exists(root)) Directory.CreateDirectory(root);
            }
            catch { }
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// A run ended by its ceiling has to say so in the window's own language. The record has carried the reason as an
    /// English sentence - "it stopped responding after 150 ms, before it finished its first step" - which is what an
    /// Arabic window printed. This seeds a skill that cannot finish inside a ceiling, runs it the way the window runs
    /// it, and reads the line the card leaves against the window's own table.
    /// </summary>
    private async Task ProveCeilingAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            var id = "ceiling-check";
            _library.Save(new Dastur.Core.Model.Skill
            {
                Id = id,
                Name = "a run that never comes back",
                Steps =
                {
                    new Dastur.Core.Model.Step
                    {
                        Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                        Wait = new Dastur.Core.Model.WaitFor
                        {
                            Kind = Dastur.Core.Model.WaitKind.WindowPresent,
                            Value = "no-such-window-for-the-ceiling",
                        },
                        TimeoutMs = 30_000,
                    },
                },
                Assertions =
                {
                    new Dastur.Core.Model.Assertion
                    {
                        Kind = Dastur.Core.Model.AssertionKind.WindowPresent,
                        Value = "no-such-window-for-the-ceiling",
                    },
                },
            });
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await WaitForPage("String(document.querySelectorAll('.card').length)", v => v.Trim('"') is not ("0" or "-1"), 10_000);

            // The card this check runs has to be the one the panel shows, and the line before the run has to be read:
            // the answer must be a line this run left, not the previous one still on screen.
            var name = JsonSerializer.Serialize("a run that never comes back");
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const cards = [...document.querySelectorAll('.card')];" +
                " const c = cards.find((x) => (x.innerText || '').includes(" + name + "));" +
                " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
            await Task.Delay(600);
            var before = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('.card.sel .why')||{}).textContent || ''"), 300);
            report["lineBefore"] = before;

            // A ceiling no run can meet: the step waits thirty seconds, the ceiling ends it in a fraction of one.
            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            RunSkill(id, "app", 150);
            var waited = 0;
            Dastur.Core.History.RunRecord? record = null;
            while (waited < 90_000)
            {
                await Task.Delay(500);
                waited += 500;
                record = ReadHistoryQuietly(history, id).LastOrDefault(r => r.TimedOut);
                if (record is not null) break;
            }
            report["recordWaitedMs"] = waited;
            report["recordStatus"] = record?.Status ?? "";
            report["recordReasonCode"] = record?.ReasonCode ?? "";
            report["recordReason"] = Trim(record?.Reason ?? "", 300);

            var said = before;
            var forPage = 0;
            while (forPage < 30_000)
            {
                await Task.Delay(500);
                forPage += 500;
                said = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.querySelector('.card.sel .why')||{}).textContent || ''"), 300);
                if (said != before && said.Trim().Length > 0) break;
            }
            report["cardWaitedMs"] = forPage;
            report["said"] = said;
            report["saysSomethingNew"] = said != before && said.Trim().Length > 0;

            // The sentence the window's own table holds, read from the window rather than typed here.
            var wanted = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(typeof t === 'function' ? (t()['ceiling'] || '') : '')"), 300);
            report["tableSentence"] = wanted;
            report["tableSentenceIsArabic"] = System.Text.RegularExpressions.Regex.IsMatch(wanted, "[\u0600-\u06FF]");
            report["saysTheTablesSentence"] = wanted.Length > 0 && said.Contains(wanted, StringComparison.Ordinal);
            report["englishInSaid"] = string.Join(",", System.Text.RegularExpressions.Regex
                .Matches(said, "[A-Za-z]{3,}").Select(m => m.Value).Distinct());

            try { _library.Delete(id); } catch { }
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        report["waits"] = Waits();
        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// A lesson that records nothing has to say so in the window's own language. This starts a lesson, does nothing at
    /// all, stops it, and reads the line the window leaves: the shelf must be unchanged, the line must be the sentence
    /// the table holds for that token, and it must have no English left in it. It runs the same way a person would -
    /// the button, then the stop - because a check that calls the compiler directly would prove the sentence and not
    /// that anybody ever sees it.
    /// </summary>
    private async Task ProveRefusalAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            var shelfBefore = _library.List().Select(s => s.Id).ToList();
            report["shelfBefore"] = shelfBefore.Count;

            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('teachTop').click()");
            await WaitForPage(
                "((document.getElementById('teaching')||{}).hidden === false) ? 'recording' : 'not-recording'",
                v => v.Contains("recording") && !v.Contains("not-recording"));
            report["barSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('teachWhat')||{}).innerText || ''"), 200);

            // What the line said before the stop, so the answer cannot be a line left by something else.
            var before = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('lastResult')||{}).innerText || ''"), 300);
            report["lineBefore"] = before;

            // The lesson is left alone: that is the case being proved.
            await Task.Delay(1200);
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('teachStop').click()");

            var waited = 0;
            var said = before;
            while (waited < 20_000 && (said == before || said.Trim().Length == 0))
            {
                await Task.Delay(500);
                waited += 500;
                said = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('lastResult')||{}).innerText || ''"), 300);
            }
            report["waitedMs"] = waited;
            report["said"] = said;
            report["saysSomethingNew"] = said != before && said.Trim().Length > 0;

            // The sentence the window's own table holds for the token, read from the window rather than typed here: a
            // copy in this file would agree with itself and prove nothing about what the person sees.
            var wanted = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(typeof t === 'function' ? (t()['nothing-recorded'] || '') : '')"), 300);
            report["tableSentence"] = wanted;
            report["saysTheTablesSentence"] = wanted.Length > 0 && said.Contains(wanted, StringComparison.Ordinal);
            report["tableSentenceIsArabic"] = System.Text.RegularExpressions.Regex.IsMatch(wanted, "[\u0600-\u06FF]");
            // Any English word left in the line is the leak this check exists for - the engine's exception printed
            // inside the window's sentence.
            var english = System.Text.RegularExpressions.Regex.Matches(said, "[A-Za-z]{3,}")
                .Select(m => m.Value).Distinct().ToList();
            report["englishInSaid"] = string.Join(",", english);

            var shelfAfter = _library.List().Select(s => s.Id).ToList();
            report["shelfAfter"] = shelfAfter.Count;
            report["shelfUnchanged"] = shelfAfter.Count == shelfBefore.Count && !shelfAfter.Except(shelfBefore).Any();
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        report["waits"] = Waits();
        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    private async Task ProveTeachAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            // The window a person would be working in: the small test app with a field and a Save button.
            var target = System.Diagnostics.Process.GetProcessesByName("Dastur.TestTarget").FirstOrDefault();
            report["targetRunning"] = target is not null;

            // A lesson ends from the keyboard, wherever the person is. The Stop button is behind this window, and the
            // person teaching is in the other one: this starts a lesson, reads what the bar says, presses the key the
            // way a hand would, and requires the lesson to end. It runs first so the lesson that is proved properly is
            // the last thing that happens.
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('teachTop').click()");
            await WaitForPage("((document.getElementById('teaching')||{}).hidden === false) ? 'recording' : 'not-recording'",
                v => v.Contains("recording") && !v.Contains("not-recording"));
            report["teachBarSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('teachWhat')||{}).innerText || ''"), 160);
            if (target is not null && target.MainWindowHandle != IntPtr.Zero)
            {
                SetForegroundWindow(target.MainWindowHandle);
                await Task.Delay(300);
            }
            new WinInput().PressKeys(new[] { "ctrl", "alt", "q" });
            report["teachStoppedByKeyAfterMs"] = await WaitFor("teachStopKey", 5_000, 0, async () =>
                    Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "((document.getElementById('teaching')||{}).hidden === true) ? 'stopped' : 'recording'"), 20) == "stopped",
                "pressing the key the bar names during a lesson did not end it, so a person in another window has no way " +
                "to stop a recording but to come back and find this window", 50);
            report["teachKeyAfterLesson"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('teaching'); return b.hidden ? 'bar hidden' : 'bar still there'; })()"), 30);

            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('teachTop').click()");
            var teachBarAfter = await WaitForPage(
                "((document.getElementById('teaching')||{}).hidden === false) ? 'recording' : 'not-recording'",
                v => v.Contains("recording") && !v.Contains("not-recording"));
            report["teachingBarAfterMs"] = teachBarAfter;
            var recording = await _web.CoreWebView2.ExecuteScriptAsync(
                "((document.getElementById('teaching')||{}).hidden === false) ? 'recording' : 'not-recording'");
            report["teachingBar"] = Trim(recording, 20);

            // The other window comes to the front first, the way a person switches to it. Without this the click and
            // the keys land on Dastur's own window, which is in front of it, and the recording catches almost nothing.
            if (target is not null && target.MainWindowHandle != IntPtr.Zero)
            {
                SetForegroundWindow(target.MainWindowHandle);
                await Task.Delay(700);
            }

            // The task itself, in the other window: focus it, type the words, press Save.
            using (var resolver = new UiaResolver())
            {
                // The controls are waited for, not sampled once: a window whose accessibility tree is a moment late
                // used to leave the recording catching a click and nothing else, and the check then failed on a step
                // count instead of saying that the field it meant to type into was never there.
                var field = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", AutomationId = "body" };
                Bounds? fieldBounds = null;
                report["fieldFoundAfterMs"] = await WaitFor("taughtField", 15_000, 68, () =>
                {
                    fieldBounds = ElementMatcher.Choose(field, resolver.Find(field)).Element?.Target.LastBounds;
                    return Task.FromResult(fieldBounds is not null);
                }, "the body field never appeared in Dastur.TestTarget, so the recording would have caught a click and nothing else", 250);

                // The title first, then the body. Two controls, because a skill that types into one is already covered
                // by the checks the compiler derives for it - the last typed step is the one it checks - so the offer
                // has nothing honest to say about that recording. The title is the fact the run establishes and the
                // compiler does not check, which is the whole case the offer exists for.
                var heading = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", AutomationId = "title" };
                Bounds? headingBounds = null;
                report["headingFoundAfterMs"] = await WaitFor("taughtHeading", 15_000, 68, () =>
                {
                    headingBounds = ElementMatcher.Choose(heading, resolver.Find(heading)).Element?.Target.LastBounds;
                    return Task.FromResult(headingBounds is not null);
                }, "the title field never appeared in Dastur.TestTarget, so the offer would have nothing it is right about", 250);

                new WinInput().Click(headingBounds.CenterX, headingBounds.CenterY);
                await Task.Delay(300);
                new WinInput().TypeText("a heading for the note");
                await Task.Delay(400);

                new WinInput().Click(fieldBounds.CenterX, fieldBounds.CenterY);
                await Task.Delay(300);
                new WinInput().TypeText("a note from a taught hand");
                await Task.Delay(400);

                var save = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Button", AutomationId = "save" };
                Bounds? saveBounds = null;
                report["saveFoundAfterMs"] = await WaitFor("taughtSave", 10_000, 49, () =>
                {
                    saveBounds = ElementMatcher.Choose(save, resolver.Find(save)).Element?.Target.LastBounds;
                    return Task.FromResult(saveBounds is not null);
                }, "the Save button never appeared in Dastur.TestTarget", 250);

                new WinInput().Click(saveBounds.CenterX, saveBounds.CenterY);
                await Task.Delay(700);
            }

            // The name is typed into the bar while the lesson is still running, the way a person types it. The hook sees
            // those keystrokes like any other, and a skill that replays them would type its own name into the window
            // instead of doing the work - so this types a word no step should ever contain, and the check looks for it.
            const string typedInTheBar = "zqxtypedinthebar";
            SetForegroundWindow(Handle);
            await Task.Delay(300);
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('teachName').focus()");
            await Task.Delay(200);
            new WinInput().TypeText(typedInTheBar);
            await Task.Delay(500);
            report["nameTypedSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('teachName')||{}).value || ''"), 80);
            report["typedInTheBar"] = typedInTheBar;

            // Stop, and name it, in the window's own bar.
            await _web.CoreWebView2.ExecuteScriptAsync(
                "document.getElementById('teachName').value = 'Save a note from a taught hand'");
            await Task.Delay(200);
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('teachStop').click()");

            var waited = 0;
            var kept = false;
            while (waited < 60_000)
            {
                await Task.Delay(1000);
                waited += 1000;
                if (_library.List().Any(s => s.Name == "Save a note from a taught hand"))
                {
                    kept = true;
                    break;
                }
            }

            // What the window itself said about the recording, and what is on the shelf afterwards: "not kept" alone
            // does not say whether the recording was empty, the compile refused it, or the name did not match.
            var said = await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('lastResult')||{}).innerText || ''");
            report["windowSaid"] = Trim(said, 300);
            report["recordedEvents"] = LastRecordedEvents ?? -1;
            report["skillsAfter"] = string.Join(" | ", _library.List().Select(x => x.Name + " (" + x.Steps.Count + " steps)"));

            // The panel should be showing what was just taught, not what was on screen before.
            var selectedCard = await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('.card.sel h3')||{}).innerText || ''");
            report["selectedCard"] = Trim(selectedCard, 80);

            var taught = _library.List().FirstOrDefault(s => s.Name == "Save a note from a taught hand");
            report["kept"] = kept;
            report["taughtId"] = taught?.Id ?? "";
            report["taughtSteps"] = taught?.Steps.Count ?? 0;
            report["taughtWaitMs"] = waited;
            report["stepsText"] = taught is null ? "" : string.Join(" | ", taught.Steps.Select(x => x.Describe()));
            // The word typed into the bar must be nowhere in the skill: not as a step's text, not inside one. The hook
            // used to record it, and a replayed skill then typed its own name into the window.
            report["barTypingInSteps"] = taught is not null &&
                taught.Steps.Any(x => (x.Text ?? "").Contains(typedInTheBar, StringComparison.OrdinalIgnoreCase));

            // The run comes before the offer, because the two answer different questions: what the skill does on its
            // own, and what a check would say about it. Running it after the check was added would let the check colour
            // the verdict the third state exists to report - and the offer is only honest if it is made about the skill
            // as the person just recorded it.
            async Task<Dastur.Core.History.RunRecord?> RunIt(string id)
            {
                var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                var before = history.Read(id).Count;
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'run',id:" + JsonSerializer.Serialize(id) + "})");
                var waited = 0;
                while (waited < 60_000 && history.Read(id).Count <= before)
                {
                    await Task.Delay(1000);
                    waited += 1000;
                }
                return history.Read(id).LastOrDefault();
            }

            if (taught is not null)
            {
                var alone = await RunIt(taught.Id);
                report["replayStatus"] = alone?.Status.ToString() ?? "";
                report["replayMs"] = alone?.TotalMs ?? 0;
                // And the word on the card, read off the page beside the numbers it sits with: "nothing checked" next to
                // "3 assertions" is one line contradicting itself, and only the page can say which word it drew.
                report["cardPill"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.querySelector('.card.sel .pill')||{}).innerText || ''"), 80);
                report["cardFoot"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.querySelector('.card.sel .foot')||{}).innerText || ''"), 80);
                // And what the panel says a run could not establish. A run that cannot say it worked has a reason - the
                // step nothing here checks - and the panel printed it only for a failure, so this reads the line a
                // person would act on rather than the verdict alone.
                report["unverifiedWhySaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const w = document.querySelector('#panelVerdict .why');" +
                    " return w ? w.innerText.replace(/\\s+/g,' ').trim() : ''; })()"), 240);
            }

            // The offer at the end of a recording: read off the page, answered, and then proved twice - once with the
            // check holding, once with its condition broken on disk, because a check that cannot fail is not a check and
            // an offer that only ever adds a green line has done nothing.
            if (taught is not null)
            {
                var offerSaid = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const b = document.getElementById('checkOffer');" +
                    " if (!b || b.hidden) return JSON.stringify({ shown: false });" +
                    " return JSON.stringify({ shown: true, said: (b.innerText || '').replace(/\\s+/g, ' ').trim()," +
                    " hasAdd: !!document.getElementById('offerAdd'), hasLater: !!document.getElementById('offerLater') }); })()");
                var offer = JsonDocument.Parse(JsonSerializer.Deserialize<string>(offerSaid) ?? "{}").RootElement;
                report["offerShown"] = offer.TryGetProperty("shown", out var sh) && sh.GetBoolean();
                report["offerSaid"] = offer.TryGetProperty("said", out var sd) ? sd.GetString() : "";
                report["offerHasBothAnswers"] = offer.TryGetProperty("hasAdd", out var ha) && ha.GetBoolean() &&
                                                offer.TryGetProperty("hasLater", out var hl) && hl.GetBoolean();
                // The check the page is offering, read off the page itself: the proof answers as the page answers, with
                // the name the page would send, rather than a name it worked out for itself.
                report["offerDescribes"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('checkOffer')||{}).dataset?.describes || ''"), 300);
                report["assertionsBeforeOffer"] = taught.Assertions.Count;
                var declineOffer = Environment.GetCommandLineArgs().Contains("--selfdecline");
                if (report["offerShown"] is true && declineOffer)
                {
                    // The answer nobody knows, sent the way the page sends it while the question is still open. It must
                    // never become a decision, it must be said out loud, and it must leave the question answerable: a
                    // complaint that consumes the request is silence with better manners.
                    var declinesBefore = _library.Load(taught.Id).DeclinedChecks.Count;
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "window.chrome.webview.postMessage({type:'check-answer', id:" + JsonSerializer.Serialize(taught.Id) +
                        ", describes:" + JsonSerializer.Serialize(report["offerDescribes"] ?? "") +
                        ", answer:'nonsense'})");
                    await Task.Delay(1500);
                    report["declinesBeforeNonsense"] = declinesBefore;
                    report["declinesAfterNonsense"] = _library.Load(taught.Id).DeclinedChecks.Count;
                    report["nonsenseSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(document.getElementById('checkOffer')||{}).innerText || ''"), 200);
                    report["answersAfterNonsense"] = string.Equals(
                        Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                            "(document.getElementById('offerAdd') && document.getElementById('offerLater')) ? 'both' : 'gone'"), 20),
                        "both", StringComparison.Ordinal);

                    // And now the real answer. The rule lives in Core and has its own test; this is the seam the test
                    // cannot see - whether pressing "Not now" ever writes the decline in the first place.
                    await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('offerLater').click()");
                    // Whether the page's own handler ran at all: it hides the box before it posts, so a box still on
                    // screen means the click never reached a button and no decline could have been sent.
                    await Task.Delay(400);
                    report["declineBoxHidden"] = string.Equals(
                        Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                            "((document.getElementById('checkOffer')||{}).hidden === true) ? 'hidden' : 'still there'"), 20),
                        "hidden", StringComparison.Ordinal);
                    var waitedDecline = 0;
                    while (waitedDecline < 10_000 && _library.Load(taught.Id).DeclinedChecks.Count == 0)
                    {
                        await Task.Delay(250);
                        waitedDecline += 250;
                    }
                    var declined = _library.Load(taught.Id);
                    report["declineOnFile"] = declined.DeclinedChecks.Count;
                    report["declinedDescribes"] = declined.DeclinedChecks.FirstOrDefault()?.Describes ?? "";
                    report["assertionsAfterDecline"] = declined.Assertions.Count;

                    // Declining a check while it holds must buy silence: the person has already said no, and the offer
                    // coming back on the next recording would make the answer worth nothing.
                    using (var quiet = new UiaResolver())
                    {
                        var holding = Dastur.Core.Replay.CheckOffers.For(
                            declined, new Dictionary<string, string>(), quiet, new Dastur.Windows.WinDesktop());
                        report["offersWhileHolding"] = holding.Count;
                    }

                    // And the one thing that brings it back: a run that shows the check would have failed. A declined
                    // check has no stored value to edit, so the condition is broken where it lives - on the screen the
                    // check reads - and then put back the way the run left it.
                    var bodyField = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", AutomationId = "title" };
                    using (var breaker = new UiaResolver())
                    {
                        var found = ElementMatcher.Choose(bodyField, breaker.Find(bodyField)).Element;
                        report["brokeTheField"] = found is not null &&
                            breaker.SetValue(found, "a line the check does not expect", out _);
                    }
                    using (var afterBreak = new UiaResolver())
                    {
                        var back = Dastur.Core.Replay.CheckOffers.For(
                            _library.Load(taught.Id), new Dictionary<string, string>(), afterBreak, new Dastur.Windows.WinDesktop());
                        report["offersWhenBroken"] = back.Count;
                        report["offerBackSays"] = back.FirstOrDefault()?.Assertion.Describe() ?? "";
                        report["offerBackWouldFail"] = back.FirstOrDefault()?.WouldFail ?? false;
                    }
                    using (var restorer = new UiaResolver())
                    {
                        var found = ElementMatcher.Choose(bodyField, restorer.Find(bodyField)).Element;
                        if (found is not null) restorer.SetValue(found, "a heading for the note", out _);
                    }
                }
                else if (report["offerShown"] is true)
                {
                    await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('offerAdd').click()");
                    var waited2 = 0;
                    while (waited2 < 10_000 && _library.Load(taught.Id).Assertions.Count == taught.Assertions.Count)
                    {
                        await Task.Delay(250);
                        waited2 += 250;
                    }
                    var afterAccept = _library.Load(taught.Id);
                    report["assertionsAfterAccept"] = afterAccept.Assertions.Count;
                    report["acceptedCheck"] = afterAccept.Assertions.LastOrDefault()?.Describe() ?? "";
                    taught = afterAccept;
                }
            }

            // And what the accepted check does to the same run. Two facts, and the second is the one that matters: with
            // the check holding, a taught skill still cannot claim it worked, because the press it ends with is silent
            // and no check covers it - the third verdict saying what it cannot prove. Broken, the same skill must fail,
            // and that is the accepted check being attached to the thing rather than to the panel.
            if (taught is not null)
            {
                // One instance, saved: the check is changed on the copy that is written back. Editing an assertion on a
                // separate load and saving the older instance discards the edit, which is how the first run of this leg
                // broke nothing and reported the same verdict twice.
                var withCheck = _library.Load(taught.Id);
                var added = withCheck.Assertions.LastOrDefault();
                if (added is not null)
                {
                    report["replayWithCheckStatus"] = (await RunIt(taught.Id))?.Status.ToString() ?? "";
                    var original = added.Value;
                    added.Value = "a sentence nothing on this screen says";
                    _library.Save(withCheck);
                    report["replayBrokenStatus"] = (await RunIt(taught.Id))?.Status.ToString() ?? "";
                    added.Value = original;
                    _library.Save(withCheck);
                }
            }


            report["ok"] = true;
            report["teachMs"] = clock.ElapsedMilliseconds;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        // Every bounded wait this proof made, with the time it took and whether it used half its bound: a run that only
        // just made it is a run that will fail on a slower machine.
        report["waits"] = Waits();

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// Tells the person about runs that failed while they were not looking, once each, and returns what it said.
    /// A run started from the window is not news (they watched it) and a paused run is a decision, not a failure.
    /// </summary>
    private IReadOnlyList<string> TellAboutFailures()
    {
        var said = new List<string>();
        try
        {
            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            foreach (var run in Dastur.Core.History.RunWatch.Unseen(history.ReadAll(), _watchingSince, _toldAbout))
            {
                _toldAbout.Add(run.RunId);
                // The sentence and its title come from TrayText in the language the window is in. The English one keeps
                // the engine's reason; the Arabic one names the skill and points at the window, because the reason is a
                // sentence the engine built in English and putting it inside an Arabic line is the fault this ends.
                var arabic = _lang == "ar";
                var sentence = Dastur.Core.Notify.TrayText.RunFailed(run.SkillName, run.Trigger, arabic);
                if (!arabic && !string.IsNullOrWhiteSpace(run.Reason)) sentence += ": " + run.Reason!.Trim();
                said.Add(sentence);
                _notifiedFailures.Add(sentence);
                _notifiedSkillId = run.SkillId;
                ShowNotification(Dastur.Core.Notify.TrayText.RunFailedTitle(arabic), sentence, ToolTipIcon.Warning);
            }
        }
        catch
        {
            // A history that cannot be read is not a reason to fail the refresh; the next one tries again.
        }
        return said;
    }

    /// <summary>Ends the program, which a person does from the tray icon rather than by closing the window.</summary>
    public void Quit()
    {
        _reallyExit = true;
        try { _watch?.Dispose(); _watch = null; } catch { }
        try { _parentWatch?.Dispose(); _parentWatch = null; } catch { }
        try { _refresh?.Stop(); } catch { }
        try { _tray.Visible = false; } catch { }
        Close();
    }

    /// <summary>
    /// Closing the window must not take the hotkeys with it. This hides the window the way a person does - the close
    /// button - then presses the chord that is on the shelf, and waits for the record. If the program had quit, or the
    /// key had gone with the window, there would be no record and the check would say so.
    /// </summary>
    private async Task ProveBackgroundAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            // The skill a person would press the key on: the one with the most steps. Taking the first one listed
            // meant a stray file in the library could stand in for a skill, and a check that runs nothing looks
            // exactly like a check that passed.
            var skill = _library.List().OrderByDescending(s => s.Steps.Count).FirstOrDefault();
            // Thrown rather than returned: the catch below is what writes the report, and a check that cannot run
            // anything has to say so in the same place as any other failure.
            if (skill is null || skill.Steps.Count == 0)
                throw new InvalidOperationException("the shelf has no skill with steps, so there is nothing to run");
            report["skillSteps"] = skill.Steps.Count;
            var chord = skill is null ? null : _library.HotkeyFor(skill.Id);
            report["skill"] = skill?.Name ?? "";
            report["chord"] = chord ?? "";
            report["hotkeysRegistered"] = _hotkeys?.Registered.Count ?? 0;
            // Why a chord was refused, when one was: a run that says only "no hotkey was registered" sends whoever reads it
            // looking for a bug in the app, when the answer is usually that something else already holds the chord.
            report["hotkeyLastError"] = _hotkeys?.LastError ?? "";
            report["hotkeyProblems"] = string.Join(" | ", _hotkeyProblems.Select(p => p.Value));

            // The close button, not Quit(): this is the thing a person does after teaching a skill.
            Close();
            var hidAfter = await WaitUntil(() => Task.FromResult(!Visible), 10_000, 100);
            report["windowHiddenAfterMs"] = hidAfter;
            report["windowVisibleAfterClose"] = Visible;

            var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            var before = skill is null ? 0 : history.Read(skill.Id).Count(r => r.Trigger == "hotkey");

            if (!string.IsNullOrWhiteSpace(chord))
            {
                var parsed = HotkeyChord.Parse(chord);
                var keys = new List<string>();
                if (parsed.Modifiers.HasFlag(HotkeyModifiers.Control)) keys.Add("ctrl");
                if (parsed.Modifiers.HasFlag(HotkeyModifiers.Alt)) keys.Add("alt");
                if (parsed.Modifiers.HasFlag(HotkeyModifiers.Shift)) keys.Add("shift");
                if (parsed.Modifiers.HasFlag(HotkeyModifiers.Win)) keys.Add("win");
                keys.Add(((char)parsed.VirtualKey).ToString().ToLowerInvariant());
                new WinInput().PressKeys(keys);
            }

            var waited = 0;
            Dastur.Core.History.RunRecord? run = null;
            while (waited < 60_000)
            {
                await Task.Delay(1000);
                waited += 1000;
                if (skill is null) break;
                run = history.Read(skill.Id).LastOrDefault(r => r.Trigger == "hotkey");
                if (history.Read(skill.Id).Count(r => r.Trigger == "hotkey") > before) break;
            }

            // And a run from outside the window - the scheduled task's command line - has to appear on the shelf
            // without the person touching anything, or the window is a photograph of yesterday.
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            // Waited for, not slept at: the card has to be drawn before it can be read, and how long that takes is the
            // machine's business.
            report["cardReadyAfterMs"] = await WaitForPage(
                "(document.querySelector('.card')||{}).innerText || ''", v => v.Trim().Length > 10);
            // The whole card is compared, not only its time line: a run that failed leaves the time line reading like
            // any other run, and the card is what a person actually looks at.
            var beforeText = await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('.card')||{}).innerText || ''");

            // The hotkey run left its own Notepad open, and a second run on top of it lands on a Save As dialog
            // rather than the window the skill was written for. One window at a time, as a person would have it.
            foreach (var notepad in System.Diagnostics.Process.GetProcessesByName("notepad"))
            {
                try { notepad.Kill(); } catch { }
            }
            // Wait for them to actually go: a Notepad that is still shutting down answers UI Automation slowly, and the
            // run after it then takes twenty seconds instead of half a second, which looks like the app being slow.
            var gone = 0;
            while (gone < 6000 && System.Diagnostics.Process.GetProcessesByName("notepad").Length > 0)
            {
                await Task.Delay(500);
                gone += 500;
            }
            report["notepadGoneAfterMs"] = gone;

            try
            {
                var cli = Path.Combine(AppContext.BaseDirectory, "cli", "dastur.exe");
                report["cliPath"] = cli;
                report["cliExists"] = File.Exists(cli);
                if (File.Exists(cli) && skill is not null)
                {
                    var start = new System.Diagnostics.ProcessStartInfo(cli)
                    {
                        UseShellExecute = false, CreateNoWindow = true,
                        RedirectStandardOutput = true, RedirectStandardError = true,
                    };
                    start.ArgumentList.Add("run");
                    start.ArgumentList.Add(skill.Id);
                    start.ArgumentList.Add("--library");
                    start.ArgumentList.Add(Path.GetFullPath(_library.Root));
                    using var process = System.Diagnostics.Process.Start(start);
                    if (process is not null)
                    {
                        var said = (process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd()).Trim();
                        report["cliExit"] = process.WaitForExit(45_000) ? process.ExitCode : -1;
                        report["cliSaid"] = Trim(said.Length > 0 ? said[^Math.Min(300, said.Length)..] : "", 300);
                    }
                }
            }
            catch { }

            // The whole card text is kept: comparing two strings cut at 80 characters is how a check passes on the
            // cut rather than on the change.
            var changed = "";
            var refreshWaited = 0;
            var beforeCard = Trim(beforeText, 4000);
            // The run the card is showing, not its words: two runs of 262 ms with "just now" on both are the same text,
            // and this check waited 45 seconds for a change that had already happened.
            var beforeRunId = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const c = document.querySelector('.card'); return c ? (c.dataset.run || '') : ''; })()"), 60);
            while (refreshWaited < 45_000)
            {
                // Read often enough that the number is the shelf's own latency rather than the check's polling.
                await Task.Delay(100);
                refreshWaited += 100;
                var now = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const c = document.querySelector('.card');" +
                    " return (c ? (c.dataset.run || '') : '') + '|' + (c ? c.innerText : ''); })()");
                var said = Trim(now, 4000);
                var pipe = said.IndexOf('|');
                if (pipe > 0 && said[..pipe] != beforeRunId) { changed = said[(pipe + 1)..]; break; }
            }
            report["outsideRunIdBefore"] = beforeRunId;

            report["cardBeforeOutsideRun"] = Trim(beforeText, 200);
            report["cardAfterOutsideRun"] = Trim(changed, 200);
            report["outsideRunWaitedMs"] = refreshWaited;

            // "The text changed" is too weak: two card texts cut at 120 characters differ in the cut, and a check that
            // passes on that proves nothing. What proves it is the card showing the outside run's own number - the
            // milliseconds that run took, which only the new record can carry.
            var outsideRecord = skill is null ? null : history.Read(skill.Id).LastOrDefault();
            report["outsideRunRecordedMs"] = outsideRecord?.TotalMs ?? 0;
            report["outsideRunShownWithoutTouching"] = outsideRecord is not null
                && changed != beforeText
                && changed.Contains($"{outsideRecord.TotalMs} ms", StringComparison.Ordinal);

            // Where the time went, step by step. A run that takes twenty seconds is not the app being slow until the
            // record says which step it was waiting on, and the check is the only place that can say it.
            report["outsideRunSteps"] = outsideRecord is null
                ? new List<string>()
                : outsideRecord.Steps.Select(st => $"{st.Index + 1}. {st.Step} {st.ElapsedMs} ms {(st.Ok ? "ok" : "FAIL")}").ToList();
            var slowest = Dastur.Core.History.RunTiming.Slowest(outsideRecord);
            report["outsideRunSlowest"] = slowest is null ? "" : $"{slowest.Index + 1}. {slowest.Step} {slowest.ElapsedMs} ms";
            report["outsideRunOneStepDominates"] = Dastur.Core.History.RunTiming.OneStepDominates(outsideRecord);

            // Two runs of the same skill at once is how a person ends up with two Notepads and half a sentence in each:
            // a hotkey pressed twice, or a schedule firing while they are already running it. The lease is per skill
            // and holds across processes, so this starts two command lines on the same skill at once and reads both.
            try
            {
                var holdId = "hold-the-line-for-the-check";
                _library.Save(new Dastur.Core.Model.Skill
                {
                    Id = holdId,
                    Name = "hold the line",
                    Steps =
                    {
                        new Dastur.Core.Model.Step
                        {
                            Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "4000" },
                        },
                    },
                    Assertions =
                    {
                        new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.FileExists, Value = _library.IndexPath },
                    },
                });

                var cli = Path.Combine(AppContext.BaseDirectory, "cli", "dastur.exe");
                var libraryRoot = Path.GetFullPath(_library.Root);

                // The first run needs a moment to take the lease, and there is no signal for that from outside it. What
                // is asserted is the refusal, so if the second one does not refuse the pair is tried again rather than
                // the check reporting a guard that never got the chance to work.
                var firstSaid = "";
                var secondSaid = "";
                var refused = false;
                var pairs = 0;
                while (pairs < 3 && !refused)
                {
                    pairs++;
                    var first = StartRun(cli, holdId, libraryRoot);
                    await Task.Delay(900);
                    var second = StartRun(cli, holdId, libraryRoot);
                    firstSaid = first is null ? "" : (first.StandardOutput.ReadToEnd() + first.StandardError.ReadToEnd()).Trim();
                    secondSaid = second is null ? "" : (second.StandardOutput.ReadToEnd() + second.StandardError.ReadToEnd()).Trim();
                    if (first is not null) first.WaitForExit(30_000);
                    if (second is not null) second.WaitForExit(30_000);
                    refused = secondSaid.Contains("already running", StringComparison.OrdinalIgnoreCase);
                }

                report["parallelAttempts"] = pairs;
                report["parallelFirstSaid"] = Trim(firstSaid, 300);
                report["parallelSecondSaid"] = Trim(secondSaid, 300);
                // The second run has to say it stood aside, and it has to have written no record of its own: a refused
                // run that still writes "failed" into the history is worse than no guard at all.
                report["parallelRefused"] = refused;
                report["parallelRunsRecorded"] = history.Read(holdId).Count;

                _library.Delete(holdId);
            }
            catch (Exception ex)
            {
                report["parallelError"] = ex.Message;
            }

            // Two *different* skills at once. The lease above is per skill; this one is the screen. A skill that types
            // into Notepad and a skill that clicks Save in another window are both driving one keyboard and one focus,
            // and both can end saying they worked. A scheduled skill firing while the person runs another one is enough
            // to do it, so the second run has to stand aside and name the one that is going.
            try
            {
                var holdingId = "holding-the-screen-for-the-check";
                var waitingId = "waiting-behind-the-screen-for-the-check";
                _library.Save(new Dastur.Core.Model.Skill
                {
                    Id = holdingId,
                    Name = "holding the screen",
                    Steps =
                    {
                        new Dastur.Core.Model.Step
                        {
                            Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "4000" },
                        },
                    },
                    Assertions = { new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.FileExists, Value = _library.IndexPath } },
                });
                _library.Save(new Dastur.Core.Model.Skill
                {
                    Id = waitingId,
                    Name = "waiting behind the screen",
                    Steps =
                    {
                        new Dastur.Core.Model.Step
                        {
                            Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "1000" },
                        },
                    },
                    Assertions = { new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.FileExists, Value = _library.IndexPath } },
                });

                var cliOther = Path.Combine(AppContext.BaseDirectory, "cli", "dastur.exe");
                var rootOther = Path.GetFullPath(_library.Root);
                var otherRefused = false;
                var otherSaid = "";
                var otherPairs = 0;
                while (otherPairs < 3 && !otherRefused)
                {
                    otherPairs++;
                    // Each attempt starts from a clean history for the skill that waits: an earlier attempt in which it
                    // got in before the other run had taken the lease would otherwise leave a record behind and make
                    // the last attempt look like a run that was not refused.
                    try { File.Delete(Path.Combine(_library.Root, "history", waitingId + ".jsonl")); } catch { }
                    var holding = StartRun(cliOther, holdingId, rootOther);
                    await Task.Delay(900);
                    var waiting = StartRun(cliOther, waitingId, rootOther);
                    if (waiting is not null) otherSaid = (waiting.StandardOutput.ReadToEnd() + waiting.StandardError.ReadToEnd()).Trim();
                    if (holding is not null) holding.WaitForExit(30_000);
                    if (waiting is not null) waiting.WaitForExit(30_000);
                    otherRefused = otherSaid.Contains("holding the screen", StringComparison.OrdinalIgnoreCase)
                                   && otherSaid.Contains("already running", StringComparison.OrdinalIgnoreCase);
                }

                report["otherSkillAttempts"] = otherPairs;
                report["otherSkillSaid"] = Trim(otherSaid, 300);
                report["otherSkillRefused"] = otherRefused;
                // A refused run that still writes a record of its own is worse than no guard: it would show on the shelf
                // as a run that happened.
                report["otherSkillRunsRecorded"] = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history")).Read(waitingId).Count;

                _library.Delete(holdingId);
                _library.Delete(waitingId);
            }
            catch (Exception ex)
            {
                report["otherSkillError"] = ex.Message;
            }

            // A skill that outlives the program it was taught against. The sentence has to name the program and say it is
            // not on this machine: the operating system's own words - "The system cannot find the file specified" - send
            // a person looking at the wrong thing.
            try
            {
                var cliPath = Path.Combine(AppContext.BaseDirectory, "cli", "dastur.exe");
                var libraryRootForMissing = Path.GetFullPath(_library.Root);

                var missingId = "no-such-program-for-the-check";
                _library.Save(new Dastur.Core.Model.Skill
                {
                    Id = missingId,
                    Name = "a program that is not here",
                    Steps =
                    {
                        new Dastur.Core.Model.Step
                        {
                            Index = 0, Kind = Dastur.Core.Model.StepKind.Launch,
                            Text = "no-such-program-here.exe", WindowTitle = "no-such-program-here", TimeoutMs = 2000,
                        },
                    },
                    Assertions =
                    {
                        new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.ProcessRunning, Value = "no-such-program-here" },
                    },
                });
                var missingSaid = RunCliAndRead(cliPath, missingId, libraryRootForMissing);
                report["missingSaid"] = Trim(missingSaid, 300);
                report["missingPlain"] = missingSaid.Contains("is not on this machine", StringComparison.OrdinalIgnoreCase)
                    && !missingSaid.Contains("system cannot find", StringComparison.OrdinalIgnoreCase)
                    && !missingSaid.Contains("HRESULT", StringComparison.OrdinalIgnoreCase);
                _library.Delete(missingId);

                var waitingId = "wait-for-a-program-that-is-not-running";
                _library.Save(new Dastur.Core.Model.Skill
                {
                    Id = waitingId,
                    Name = "wait for something that is not running",
                    Steps =
                    {
                        new Dastur.Core.Model.Step
                        {
                            Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.WindowPresent, Value = "no-such-program-here" },
                            TimeoutMs = 2000,
                        },
                    },
                    Assertions =
                    {
                        new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.ProcessRunning, Value = "no-such-program-here" },
                    },
                });
                var waitingSaid = RunCliAndRead(cliPath, waitingId, libraryRootForMissing);
                report["notRunningSaid"] = Trim(waitingSaid, 300);
                report["notRunningPlain"] = waitingSaid.Contains("is not running", StringComparison.OrdinalIgnoreCase)
                    && waitingSaid.Contains("open it", StringComparison.OrdinalIgnoreCase);
                _library.Delete(waitingId);
            }
            catch (Exception ex)
            {
                report["missingError"] = ex.Message;
            }

            // A run that will never finish has to end and say why, on the card, where a person looks. This is the
            // window's own run path with a ceiling no run can meet: the record has to be a failure naming the step and
            // the windows that were open, and the card has to show that instead of the last run's time.
            foreach (var notepad in System.Diagnostics.Process.GetProcessesByName("notepad"))
            {
                try { notepad.Kill(); } catch { }
            }
            await Task.Delay(1000);

            // Below any real run: the slowest measured four-step run is 1540 ms and the fastest is a few hundred, so a
            // ceiling of 150 ms proves the cut-off without depending on how slow the skill happens to be on the day.
            const int ceilingMs = 150;
            var ceilingClock = System.Diagnostics.Stopwatch.StartNew();
            if (skill is not null) RunSkill(skill.Id, "app", ceilingMs);
            var ceilingWaited = ceilingClock.ElapsedMilliseconds;
            var ceilingRecord = skill is null
                ? null
                : history.Read(skill.Id).LastOrDefault(r => r.TimedOut);
            report["ceilingMs"] = ceilingMs;
            report["ceilingWaitedMs"] = ceilingWaited;
            report["ceilingStatus"] = ceilingRecord?.Status ?? "";
            report["ceilingReason"] = Trim(ceilingRecord?.Reason ?? "", 220);

            var ceilingText = "";
            var ceilingWaitedForPage = 0;
            while (ceilingWaitedForPage < 20_000)
            {
                await Task.Delay(1000);
                ceilingWaitedForPage += 1000;
                ceilingText = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.querySelector('.card')||{}).innerText || ''");
                if (ceilingText.Contains("stopped responding")) break;
            }

            // A failure nobody was watching for has to reach the person, and only once. The check writes one the way a
            // scheduled run would, then asks the window whether it noticed - and whether it says it again.
            var watchHistory = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
            watchHistory.Append(skill, new Dastur.Core.Replay.RunResult
            {
                Verified = false,
                Reason = "the check wrote this failure to prove one reaches you",
                TotalMs = 5,
            }, DateTimeOffset.Now, Environment.MachineName, trigger: "schedule");

            var notified = TellAboutFailures();
            report["notifiedFailures"] = notified;
            report["notifiedOnce"] = TellAboutFailures().Count == 0;

            // That record has no steps in it, so the panel must not say every step did what the skill says: it would
            // contradict the failure printed above it. The section is left out for a run that stopped before its first
            // step, and this reads the panel to prove it.
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            await WaitForPage("(document.querySelector('.card')||{}).innerText || ''",
                v => v.Contains("the check wrote this failure", StringComparison.OrdinalIgnoreCase), 10_000);
            // The head of the panel, measured: the verdict on one line with the dot on that line, and the reason under it
            // lined up with the words. The picture showed the opposite - "Failed in 5 ms \u00b7 2 / assertions" in a narrow
            // column beside the reason, and a dot floating between the two - so this reads the geometry, not the words.
            //
            // The measurement is one function, used by the reading and by the probe below, so the probe tests the thing
            // that runs. Line boxes come from a range over the words, because a span that is a flex item reports one rect
            // however many lines it wraps to; the first line box is also what the dot has to sit on; and the edges are
            // compared at the inline start, so the same reading works with the window in Arabic.
            const string headMeasure =
                "const measure = () => {" +
                " const v = document.getElementById('panelVerdict');" +
                " const line = v.querySelector('.line'), text = line && line.querySelector('span:last-child');" +
                " const dot = line && line.querySelector('.dot'), why = v.querySelector('.why');" +
                " if (!line || !text || !dot) return { verdict: 'no line' };" +
                " const range = document.createRange(); range.selectNodeContents(text);" +
                " const boxes = range.getClientRects(), first = boxes[0];" +
                " const d = dot.getBoundingClientRect(), vb = v.getBoundingClientRect();" +
                " const rtl = getComputedStyle(v).direction === 'rtl';" +
                " const startOf = (r, pad) => rtl ? r.right - pad : r.left + pad;" +
                " const out = { verdict: 'line', lines: boxes.length," +
                "  dotOffLine: Math.round(Math.abs((d.top + d.bottom) / 2 - (first.top + first.bottom) / 2))," +
                "  reason: why ? 'shown' : 'none', reasonIndent: -1, reasonNarrow: -1 };" +
                " if (why) { const w = why.getBoundingClientRect();" +
                "  out.reasonIndent = Math.round(startOf(w, parseFloat(getComputedStyle(why).paddingInlineStart) || 0)" +
                "   - startOf(first, 0));" +
                "  out.reasonNarrow = Math.round(vb.width - w.width); }" +
                " return out; };";
            var headScript = "(() => { " + headMeasure + " return JSON.stringify(measure()); })()";

            // Waited for, not sampled: the panel has to be showing the failure's reason before the geometry of the
            // reason means anything, and a check that read it a moment early would measure an empty box and pass.
            // The condition asks for a plain token rather than for a piece of the JSON: the page's answer comes back
            // JSON-escaped, so a condition looking for `"reason":"shown"` with its quotes could never hold, and this
            // check failed on the runner for exactly that - a wait that could not fire, one commit after the fix for
            // waits that could not fire.
            const string headReady = "(() => { const v = document.getElementById('panelVerdict');" +
                " return (v.querySelector('.line') ? 'line' : 'no-line') + '|' +" +
                " (v.querySelector('.why') ? 'shown' : 'none'); })()";
            report["panelHeadWaitedMs"] = await WaitForPageTo("panelHead", headReady,
                v => v.Contains("|shown", StringComparison.Ordinal), 5_000, 0,
                "the panel of a skill whose last run failed never showed why it failed, so there was no head to read");
            report["panelHead"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(headScript), 300);

            // The condition above is only worth having if it can fail, so it is run against the two states it is meant to
            // catch before it is trusted: the head as it was before this change, with no line for the verdict, and a
            // verdict with no reason under it. A check that passes on the shape it was written to catch measures nothing,
            // and five conditions today were trusted without ever being seen to fail.
            //
            // The three readings happen inside one script. Between two round trips the page redraws itself from the app's
            // state - a run writes history, the app notices the file change and posts the state back - and a mutation made
            // in one call was gone by the next: the first version of this probe put the old head in, read the live one
            // back, and the run went red saying the check could not tell them apart. It could; the probe was the race.
            const string headProbe = "(() => { " + headMeasure +
                " const v = document.getElementById('panelVerdict'); const keep = v.innerHTML; const out = {};" +
                " v.innerHTML = \"<span class='dot failed'></span>Failed in 5 ms \u00b7 2 assertions" +
                "<div class='why'>the check wrote this failure</div>\";" +
                " out.oldShape = measure();" +
                " v.innerHTML = \"<div class='line'><span class='dot never'></span><span>Not run yet</span></div>\";" +
                " out.noReason = measure();" +
                " v.innerHTML = keep; out.afterRestore = measure();" +
                " return JSON.stringify(out); })()";
            report["panelHeadProbe"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(headProbe), 600);

            // A step that failed can be repaired where it is explained. A probe skill looks for a control that is not
            // there, fails, and the panel marks that step; the person points at the control it should have used, the
            // step is rewritten, and the file says so. This is the whole loop: fail, see, point, change.
            var probe = new Dastur.Core.Model.Skill
            {
                Id = "repair-probe",
                Name = "repair probe",
                Origin = "taught",
                Steps =
                {
                    new Dastur.Core.Model.Step
                    {
                        Index = 0,
                        Kind = Dastur.Core.Model.StepKind.SetText,
                        Target = new ElementTarget
                        {
                            Process = "notepad", ControlType = "Edit", Name = "no-such-field-for-the-check",
                        },
                        Text = "typed by the probe",
                    },
                },
            };
            _library.Save(probe);

            // Run the probe the way the engine does, rather than by posting the page's own run message: this check is
            // about what the panel offers for a step that failed, and the run itself is proved a dozen times over
            // elsewhere. Waiting for the page to start it made this check depend on a message round trip that had
            // nothing to do with what it measures.
            var probeRun = new SkillRunner(_library).Run(_library.Load("repair-probe"), trigger: "check");
            report["repairRunStatus"] = probeRun.Status;
            report["repairRunReason"] = Trim(probeRun.Reason, 160);

            // The probe has to be the card on screen before it is read: the panel is about the chosen card, and a check
            // that reads whichever card happened to be chosen before the probe existed proves nothing about the probe.
            // The card is pressed the way a person presses it.
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            // textContent, not innerText: innerText is what is *rendered*, and a card that exists but is not being
            // painted - behind another view, mid-redraw - answers with nothing at all, which reads exactly like a card
            // that was never drawn. What this asks is whether the card is in the page, and that is textContent.
            report["repairCardAfterMs"] = await WaitForPage(
                "(() => { const c = Array.from(document.querySelectorAll('.card')).find(x => (x.textContent || '').includes('repair probe'));" +
                " if (!c) return 'no card'; c.click(); return 'clicked'; })()",
                v => v.Contains("clicked"), 20_000);
            report["repairCardAnswer"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const all = Array.from(document.querySelectorAll('.card'));" +
                " return JSON.stringify({ count: all.length," +
                " texts: all.map(x => (x.textContent || '').slice(0, 40))," +
                " inners: all.map(x => (x.innerText || '').slice(0, 40)) }); })()"), 500);

            // When that fails, the useful thing is what the page looked like: which view was showing, what the search
            // box held, and the names of the cards that were there. A card inside a hidden view has no innerText at
            // all, which reads exactly like a card that was never drawn.
            if (report["repairCardAfterMs"] is int and < 0)
            {
                report["repairCards"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "JSON.stringify({view: (document.getElementById('activityview')||{}).hidden === false ? 'activity' :" +
                    " (document.getElementById('askview')||{}).hidden === false ? 'ask' : 'skills'," +
                    " find: (document.getElementById('find')||{}).value || ''," +
                    " cards: Array.from(document.querySelectorAll('.card h3')).map(e => e.innerText)," +
                    " mainHidden: (document.querySelector('.main')||{}).hidden === true})"), 400);
                try
                {
                    using var repairStream = new MemoryStream();
                    await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, repairStream);
                    File.WriteAllBytes(path + "-repair.png", repairStream.ToArray());
                    report["repairShot"] = path + "-repair.png";
                }
                catch (Exception shotProblem)
                {
                    report["repairShot"] = "not taken: " + shotProblem.Message;
                }
            }
            report["repairChosenAfterMs"] = await WaitForPage(
                "(document.getElementById('panelTitle')||{}).innerText || ''",
                v => v.Contains("repair probe", StringComparison.OrdinalIgnoreCase), 15_000,
                100);

            report["repairProbeInLibrary"] = _library.List().Any(sk => sk.Id == "repair-probe");
            report["repairFailedAfterMs"] = await WaitForPage(
                "(() => { const c = Array.from(document.querySelectorAll('.card')).find(x => (x.textContent || '').includes('repair probe'));" +
                " return c ? (c.textContent || '') : 'no card'; })()",
                v => v.Contains("Failed", StringComparison.OrdinalIgnoreCase),
                30_000);
            report["repairPickOffered"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.querySelector('.pick'); return b ? b.innerText : 'no picker'; })()"), 60);
            report["repairFoundLine"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const f = document.querySelector('#panelBody .step .found'); return f ? f.innerText : 'no line'; })()"), 120);

            // The test app's field, found the way the app finds it, so the check clicks the same control a person would.
            var probeField = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", AutomationId = "body" };
            Bounds? probeBounds = null;
            using (var resolver = new UiaResolver())
                probeBounds = ElementMatcher.Choose(probeField, resolver.Find(probeField)).Element?.Target.LastBounds;
            report["repairTargetFound"] = probeBounds is not null;

            // The one path a person takes that this check has never taken: press "Point at the control" with a real
            // click on the button, let the window get out of the way, and click the field in the test app. What the read
            // at that point does is recorded rather than required - it has never come back on the runner, and a red
            // would only repeat what STATUS already says. What is new is the stage the note names, and whether the
            // press and the click are seen at all.
            try
            {
                Invoke(new Action(() => Activate()));
                await Task.Delay(400);
                var rectJson = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const b = document.querySelector('.pick'); if (!b) return 'none';" +
                    " const r = b.getBoundingClientRect();" +
                    " return JSON.stringify({x: Math.round(r.left + r.width / 2), y: Math.round(r.top + r.height / 2)}); })()");
                var inner = JsonDocument.Parse(rectJson).RootElement.GetString() ?? "none";
                if (inner == "none")
                {
                    report["pickButtonAt"] = "no pick button on the panel";
                }
                else
                {
                    var origin = Invoke(new Func<System.Drawing.Point>(() => PointToScreen(new System.Drawing.Point(0, 0))));
                    var at = JsonDocument.Parse(inner).RootElement;
                    var bx = ((System.Drawing.Point)origin).X + at.GetProperty("x").GetInt32();
                    var by = ((System.Drawing.Point)origin).Y + at.GetProperty("y").GetInt32();
                    report["pickButtonAt"] = bx + "," + by;
                    // A press that lasts a tenth of a second, like a hand's, because the picker asks every 40 ms
                    // whether the button is down and a zero-length press is exactly the one it cannot see.
                    new WinInput().Click(bx, by, 100);
                    var started = 0;
                    while (started < 5_000 && !PickStarted)
                    {
                        await Task.Delay(100);
                        started += 100;
                    }

                    report["pickStartedAfterMs"] = PickStarted ? started : -1;
                    if (PickStarted && probeBounds is not null)
                    {
                        // The window has got out of the way by now; the test app's field is the thing a person clicks.
                        foreach (var target in System.Diagnostics.Process.GetProcessesByName("Dastur.TestTarget"))
                            SetForegroundWindow(target.MainWindowHandle);
                        await Task.Delay(900);
                        new WinInput().Click(probeBounds.CenterX, probeBounds.CenterY, 100);
                        var noted = 0;
                        while (noted < 15_000 && PickNote.Length == 0)
                        {
                            await Task.Delay(200);
                            noted += 200;
                        }

                        report["pickNoteAfterMs"] = noted;

                        // The proposal a pick makes: it names the control the read found, and pressing it is what a person
                        // does to accept the change. A pick that reads a control and offers nothing is a pick a person
                        // cannot finish, so this is the fact that matters, not that the flow started.
                        var proposalMs = -1;
                        var proposalWaited = 0;
                        while (proposalWaited < 20_000)
                        {
                            var have = await _web.CoreWebView2.ExecuteScriptAsync(
                                "String(document.querySelectorAll('#pickedUse').length)");
                            if (have.Trim('"') != "0")
                            {
                                proposalMs = proposalWaited;
                                break;
                            }

                            await Task.Delay(250);
                            proposalWaited += 250;
                        }

                        report["pickProposalAfterMs"] = proposalMs;
                        report["pickProposal"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                            "(() => { const p = document.querySelector('#panelBody .picked'); return p ? p.innerText : 'no proposal'; })()"), 200);
                        // Why there is no proposal is a fact the page can give: its own error list, what the panel is
                        // showing, and the line the page writes when the window has gone out of the way.
                        report["pickPageErrors"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                            "(() => { const e = window.__pageErrors || []; return e.length ? e.join(' | ') : 'none'; })()"), 300);
                        report["pickPanel"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                            "(() => { const b = document.getElementById('panelBody');" +
                            " const p = document.querySelector('#panelBody .picked');" +
                            " return (p ? 'block: ' + p.innerText : 'no block') +" +
                            " ' | title: ' + ((document.getElementById('panelTitle') || {}).innerText || 'none') +" +
                            " ' | panel children: ' + (b ? b.children.length : -1) +" +
                            " | line: ' + ((document.getElementById('lastResult') || {}).innerText || 'none'); })()"), 300);
                        if (proposalMs >= 0)
                        {
                            await _web.CoreWebView2.ExecuteScriptAsync(
                                "(() => { const b = document.getElementById('pickedUse'); if (b) b.click(); })()");
                            report["pickUsedByClick"] = true;
                        }
                        else
                        {
                            report["pickUsedByClick"] = false;
                        }
                    }
                }
            }
            catch (Exception pickProblem)
            {
                report["pickAttemptProblem"] = pickProblem.Message;
            }

            // A pick that is still waiting for a click keeps the window out of the way for a minute, and everything
            // after this needs it back. It is put back here rather than trusted to come back on its own.
            var back = 0;
            while (back < 20_000 && Invoke(new Func<bool>(() => WindowState == FormWindowState.Minimized)) is true)
            {
                await Task.Delay(500);
                back += 500;
            }

            if (Invoke(new Func<bool>(() => WindowState == FormWindowState.Minimized)) is true)
            {
                Invoke(new Action(() => WindowState = FormWindowState.Normal));
                report["windowPutBackByCheck"] = true;
            }

            // Where the read stopped, not just that it did: making the reader and asking it are the two places it can
            // stop, and the note names the one it was in when the ten seconds ran out.
            report["repairPickByClick"] = PickStarted
                ? "the flow started; " + Trim(PickNote, 200)
                : "not exercised";
            // When the pick made a proposal, pressing Use it above is what rewrote the step, and that is the whole path a
            // person takes. Only when it did not is the rewrite proved the old way, and the report says which path did it.
            if (report["pickUsedByClick"] is not true)
            {
                var chosen = new ElementTarget { Process = "Dastur.TestTarget", ControlType = "Edit", AutomationId = "body" };
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'retarget', id:'repair-probe', index:'0', target:" +
                    JsonSerializer.Serialize(JsonSerializer.Serialize(chosen)) + "})");
            }
            report["repairPickedAfterMs"] = await WaitForPage(
                "(document.getElementById('lastResult')||{}).innerText || ''",
                v => v.Contains("Changed") || v.Contains("now uses") || v.Contains("غُيّر"), 15_000);
            report["repairPickedSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('lastResult')||{}).innerText || ''"), 160);
            report["repairPickNote"] = Trim(PickNote, 200);
            report["repairSaidAfterMs"] = await WaitForPage(
                "(document.getElementById('lastResult')||{}).innerText || ''",
                v => v.Contains("Changed") || v.Contains("now uses"), 15_000);
            report["repairSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('lastResult')||{}).innerText || ''"), 160);

            // And the file: the step's own target is the one that was picked, not a correction appended beside it.
            var repaired = _library.Load("repair-probe");
            report["repairStepTarget"] = repaired.Steps[0].Target is { } fixedTarget
                ? $"{fixedTarget.Process} {fixedTarget.ControlType} {fixedTarget.AutomationId} {fixedTarget.Name}"
                : "no target";
            report["repairStepCount"] = repaired.Steps.Count;

            // The probe is taken away again: it was written for this check, and a skill nobody taught has no business on
            // the shelf a later check counts.
            report["repairProbeRemoved"] = _library.Delete("repair-probe");

            // The skill that stays on the shelf is put on a set of days, so the picture the workflow takes of the
            // installed window afterwards shows the shape a person asked for rather than the one that was already there.
            // By id: the sample's name follows the machine's language, and a lookup by the English words would find
            // nothing on an Arabic machine - which would report a sample that was written as one that was not.
            var seeded = _library.List().FirstOrDefault(sk => string.Equals(sk.Id, Dastur.Core.Library.SampleSkill.Id, StringComparison.OrdinalIgnoreCase));
            if (seeded is not null)
            {
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'schedule',id:" +
                    JsonSerializer.Serialize(seeded.Id) + ",when:'weekly mon,thu 09:00'})");
                await WaitForPage("(() => { const c = document.querySelector('.card.sel .sched'); return c ? c.innerText : ''; })()",
                    v => v.Contains("Monday", StringComparison.Ordinal), 15_000);
            }
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });

            // The shelf as it is now, photographed: the picture taken at install time is of a shelf that has not been
            // given a set of days yet, so it cannot show the shape a person asked for. This one is taken by the check
            // that set it, from the page itself rather than the screen, so it is the window at its own resolution
            // whether or not anything is in front of it.
            try
            {
                using var shelfStream = new MemoryStream();
                await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, shelfStream);
                File.WriteAllBytes(path + ".png", shelfStream.ToArray());
                report["weekdayShot"] = path + ".png";
                report["weekdayShotBytes"] = shelfStream.Length;
            }
            catch (Exception shotProblem)
            {
                report["weekdayShot"] = "not taken: " + shotProblem.Message;
            }

            // A green tick beside "Failed" is the window saying two things at once: the mark in the last-runs list has to
            // follow the run.
            report["failedTicksInHistory"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('#panelBody .tick.failed').length)"), 10);
            report["whyAfterNoStepRun"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const t = Array.from(document.querySelectorAll('#panelBody .assert .t')).map(e => e.innerText.trim());" +
                " return t.includes('Why it went there') ? 'shown' : 'hidden'; })()"), 20);

            report["ceilingCard"] = Trim(ceilingText, 220);
            report["ceilingShownOnCard"] = ceilingText.Contains("stopped responding");

            // And the same thing in Activity, which is where a person goes to ask what happened this morning: a run
            // that failed has to say why there, not only on the skill's own card.
            Post(new { type = "view", view = "activity" });
            // Any failed run's reason, not one particular run's: by this point the newest record is the failure the
            // check wrote on purpose, and which one is at the top is not what is being proved.
            report["activityReasonAfterMs"] = await WaitForPage(
                "(document.querySelector('.run .why')||{}).innerText || ''",
                v => v.Trim().Length > 10);
            report["activitySaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('.run')||{}).innerText || ''"), 300);

            // The reason is one sentence; the steps are what a person acts on. Opening a run in Activity has to show
            // what it did, how long each step was, and the sentence that says why each click went where it went.
            const string openable = "Array.from(document.querySelectorAll('.run')).find(r => r.querySelector('.rs'))";
            const string openedText = "(() => { const r = " + openable + "; const b = r && r.querySelector('.runsteps');" +
                                      " return b && !b.hidden ? b.innerText : ''; })()";
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const r = " + openable + "; if (r) r.click(); return 'ok'; })()");
            report["runOpenedAfterMs"] = await WaitForPage(openedText, v => v.Trim().Length > 20, 5_000);
            report["runOpenedSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(openedText), 400);
            report["runStepsShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const r = " + openable + "; return String(r ? r.querySelectorAll('.rs').length : 0); })()"), 10);
            report["runWhysShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const r = " + openable + "; return String(r ? r.querySelectorAll('.rs .why').length : 0); })()"), 10);

            // Nothing on this view may be wider than the view. A reason that runs off the right edge is a reason a
            // person cannot read, and the picture showed one doing it while the text was in the page all along.
            report["activityOverflow"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const a = document.getElementById('activityview'); return String(a.scrollWidth - a.clientWidth); })()"), 10);

            // The mark beside a run belongs on the skill's own line. A long reason made the text block's content
            // width huge, the wrapping row broke before it, and the dot ended up alone above the name.
            report["marksOffTheirLine"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { let n = 0; document.querySelectorAll('.run').forEach((r) => {" +
                " const d = r.querySelector('.dot'), b = r.querySelector('.what b'); if (!d || !b) return;" +
                " if (Math.abs(d.getBoundingClientRect().top - b.getBoundingClientRect().top) > 12) n++; });" +
                " return String(n); })()"), 10);

            // A picture of it, because the shape of this is the point and code does not show shape.
            try
            {
                using var shot = new MemoryStream();
                await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, shot);
                File.WriteAllBytes(_backgroundTo + "-activity.png", shot.ToArray());
            }
            catch (Exception ex)
            {
                report["activityPictureError"] = ex.Message;
            }

            Post(new { type = "view", view = "skills" });
            // The card has to be on screen for the keyboard to reach it, so this runs after the shelf is shown again.
            await WaitForPage("String(document.querySelectorAll('.card').length)", v => v.Trim() != "0", 5_000);
            // The shelf is the whole app for someone who does not use a mouse. A card has to be reachable by Tab, say
            // so when it has the keyboard, and open on Enter. Pressing Enter proves nothing if there is one card and it
            // was already the chosen one, so a second card is written for the length of this check and taken away again.
            const string probeId = "keyboard-probe-for-the-check";
            _library.Save(new Dastur.Core.Model.Skill
            {
                Id = probeId,
                Name = "keyboard probe",
                Steps =
                {
                    new Dastur.Core.Model.Step
                    {
                        Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                        Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "10" },
                    },
                },
            });
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            report["cardCount"] = await WaitForPage(
                "String(document.querySelectorAll('.card').length)", v => v.Replace("\"", "").Trim() == "2", 10_000);

            report["cardTabIndex"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const c = document.querySelector('.card'); return String(c ? c.tabIndex : -99); })()"), 10);
            report["cardFocusRing"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const c = document.querySelector('.card'); if (!c) return 'no card';" +
                " c.focus(); const s = getComputedStyle(c);" +
                " return document.activeElement === c ? (parseFloat(s.outlineWidth) > 0 ? 'ring' : 'no ring') : 'not focusable'; })()"), 20);
            report["cardChosenBefore"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const c = document.querySelector('.card.sel'); return c ? c.dataset.i : 'none'; })()"), 10);
            report["cardPressed"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const cards = Array.from(document.querySelectorAll('.card'));" +
                " const target = cards.find(c => !c.classList.contains('sel'));" +
                " if (!target) return 'only-one';" +
                " target.focus(); target.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));" +
                " return target.dataset.i; })()"), 10);
            report["cardChosenAfter"] = await WaitForPage(
                "(() => { const c = document.querySelector('.card.sel'); return c ? c.dataset.i : 'none'; })()",
                v => v.Replace("\"", "").Trim() == (report["cardPressed"] as string ?? "?"), 5_000);
            report["cardChosenAfterIndex"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const c = document.querySelector('.card.sel'); return c ? c.dataset.i : 'none'; })()"), 10);
            _library.Delete(probeId);
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });

            // When the two buttons drop under the title, they belong at the end of the row, not floating under the "1
            // skill" line: read where they end against the header's own end. Which end that is depends on the
            // direction - the right in an English window, the left in a mirrored one - and a measurement that assumed
            // the right would read the wrong side of the Arabic window and call it clean.
            report["headerActionsRight"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(HeaderActionsEnd), 10);

            // The search box finds a skill by what it does, not only by what it is called: a person looking for the one
            // that saves their note types "save" and expects it. A word in neither the name nor the steps finds nothing,
            // which is what makes the first half of this mean something.
            const string typeInSearch = "(() => { const f = document.getElementById('find');" +
                                        " f.value = 'ARG'; f.dispatchEvent(new Event('input', { bubbles: true }));" +
                                        " return 'ok'; })()";
            const string cardsNamed = "(() => { const c = document.querySelector('.card h3');" +
                                      " return String(document.querySelectorAll('.card').length) + '|' + (c ? c.innerText : ''); })()";
            await _web.CoreWebView2.ExecuteScriptAsync(typeInSearch.Replace("ARG", "WindowPresent"));
            report["searchByStep"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(cardsNamed), 120);
            await _web.CoreWebView2.ExecuteScriptAsync(typeInSearch.Replace("ARG", "zzz-not-here"));
            report["searchByNothing"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(cardsNamed), 120);

            // The box is cleared the way a person clears it. Everything after this reads the shelf, and a shelf still
            // filtered to a word that matches nothing has no cards on it at all - which is why a check looking for the
            // card it had just written found none, while the panel beside it showed the skill perfectly well.
            await _web.CoreWebView2.ExecuteScriptAsync(typeInSearch.Replace("ARG", ""));
            report["searchClearedAfterMs"] = await WaitForPage(
                "String(document.querySelectorAll('.card').length)", v => v.Trim('"').Trim() != "0", 5_000);
            await _web.CoreWebView2.ExecuteScriptAsync(typeInSearch.Replace("ARG", ""));

            report["ceilingChangedTheCard"] = Trim(ceilingText, 120) != Trim(changed, 120);
            // A run that finished is not a run that was cut off. The skill has to have steps for this to prove
            // anything, and the record has to be the one the ceiling wrote.
            report["ceilingRecorded"] = ceilingRecord is not null && ceilingRecord.TimedOut;
            foreach (var notepad in System.Diagnostics.Process.GetProcessesByName("notepad"))
            {
                try { notepad.Kill(); } catch { }
            }

            report["hotkeyRunStatus"] = run?.Status ?? "";
            report["hotkeyRunTrigger"] = run?.Trigger ?? "";
            report["hotkeyRunWaitedMs"] = waited;
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// Types a sentence into the Ask box, the way a person does: setting the value alone fires no input event, and the
    /// window says what it needs only when the box changes.
    /// </summary>
    private Task TypeIntoAskBox(string sentence)
    {
        var text = (sentence ?? "").Replace("'", "\\'");
        return _web.CoreWebView2.ExecuteScriptAsync(
            "(() => { const box = document.getElementById('askGoal');" +
            " box.value = '" + text + "';" +
            " box.dispatchEvent(new Event('input', { bubbles: true })); })()");
    }

    /// <summary>
    /// Types a sentence and presses it, the way a person asks - Enter, not a click; the button is still there for a
    /// mouse. One call for every leg of the check, because the leg that wrote the action out again forgot the press and
    /// waited for an answer nothing had asked for. Returns what the Stop button looked like in the same script: with no
    /// model the answer arrives a few milliseconds later, so a separate read would always find it already gone.
    /// </summary>
    private async Task<string> AskFor(string sentence)
    {
        var text = (sentence ?? "").Replace("'", "\\'");
        return await _web.CoreWebView2.ExecuteScriptAsync(
            "(() => { const box = document.getElementById('askGoal');" +
            " box.value = '" + text + "';" +
            " box.dispatchEvent(new Event('input', { bubbles: true }));" +
            " box.dispatchEvent(new KeyboardEvent('keydown', {key:'Enter', bubbles:true}));" +
            " const b = document.getElementById('askStop');" +
            " return b && !b.hidden ? 'shown' : 'hidden'; })()");
    }

    /// <summary>Brings the window back after an ask, whether the ask worked or not.</summary>
    private void ComeBack()
    {
        try
        {
            WindowState = FormWindowState.Normal;
            Activate();
        }
        catch { }
    }

    /// <summary>
    /// Asks the window for something in words, the way a person does: open Ask, type, press Do it, and read what the
    /// window says and how long it took to say it. With no model set up the honest answer is a sentence, and the
    /// point of this check is that the sentence arrives rather than the window sitting there.
    /// </summary>
    private async Task ProveAskAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var configured = AskModelOptions.Load(_library.Root).IsConfigured;
            report["modelConfigured"] = configured;
            // Which language this window was in, so the leg that reads it can say that the Arabic run was Arabic.
            report["lang"] = _lang ?? "";
            // The answers of the two lines this check waits on, as codes as well as sentences. The sentence is what a
            // person reads; the code is what this check reads, so it can say which answer arrived without knowing the
            // words of the language the window is in. Without that, this check could only ever run an English window.
            const string askAnswer = "(document.getElementById('askState')||{}).dataset.reason || ''";
            const string modelAnswer = "(document.getElementById('modelState')||{}).dataset.code || ''";
            const string modelMarkup = "(document.getElementById('modelState')||{}).innerHTML || ''";
            const string askMarkup = "(document.getElementById('askState')||{}).innerHTML || ''";
            // Which refusal the answer was, when the run finished and nothing was kept: the sentence says it in the
            // window's language, this says it in a word a check can read in any language.
            const string askWhyExpr = "(document.getElementById('askState')||{}).dataset.why || ''";

            // The rail is pressed, not the app told to switch: the point is that the button a person presses opens the
            // view. (The app sends "view" messages to the page; it does not accept them, which is why asking it to
            // switch did nothing at all.)
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('navAsk').click()");
            report["viewShownAfterMs"] = await WaitForPage(
                "(document.getElementById('askview')||{}).offsetHeight > 0 ? 'ask' : 'not-ask'",
                v => v.Contains("ask") && !v.Contains("not-ask"));

            var shown = await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askview')||{}).offsetHeight > 0 ? 'ask' : 'not-ask'");
            report["viewShown"] = Trim(shown, 20);

            // An example is not a value. The goal box and the model fields used to carry their examples in the same ink
            // as real text, so a person could not tell whether the words in the box were theirs or whether a model was
            // set up. The placeholder's colour is read here, and the box has to be empty behind it.
            // An empty box is answered about the empty box. Pressing Do it with nothing in it used to print the
            // example as though it were an error, which reads as "the words you typed were wrong" when there were none.
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('askGo').click()");
            // The code first, because it is the same in either language: the box was answered about being empty.
            // Waited for, then read: WaitForPage answers with how long the wait took, not with what it found.
            report["emptyBoxWaitedMs"] = await WaitForPage(askAnswer, v => v.Contains("empty", StringComparison.Ordinal), 5_000);
            report["emptyBoxCode"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askAnswer), 24);
            report["emptyBoxSaid"] = await WaitForPage(
                "(document.getElementById('askState')||{}).innerText || ''", v => v.Trim().Length > 5, 5_000);
            report["emptyBoxMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askMarkup), 300);
            report["emptyBoxText"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askState')||{}).innerText || ''"), 200);
            report["emptyBoxExample"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askGoal')||{}).placeholder || ''"), 200);

            // The guidance is on screen before anything is typed, not only after: a first-time person should know what
            // a usable sentence looks like before writing one.
            report["goalHintBeforeTyping"] = await WaitForPage(
                "(document.getElementById('askHint')||{}).innerText || ''", v => v.Trim().Length > 20, 5_000);
            report["goalHintSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askHint')||{}).innerText || ''"), 200);

            report["askGoalEmpty"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.getElementById('askGoal').value === '')"), 10);
            report["goalInkSameAsExample"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const el = document.getElementById('askGoal');" +
                " const v = getComputedStyle(el).color; const p = getComputedStyle(el, '::placeholder').color;" +
                " return String(v === p); })()"), 10);
            report["askGoalInk"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const el = document.getElementById('askGoal');" +
                " return getComputedStyle(el).color + ' / example ' + getComputedStyle(el, '::placeholder').color; })()"), 80);

            // Naming a model is the one thing Ask needs that a person could not do before: an .exe cannot set an
            // environment variable. The two fields are typed into and saved the way a person does it, and what is on
            // disk afterwards is what the next Ask will use.
            const string typedUrl = "127.0.0.1:9/v1";
            const string typedName = "self-test-model";
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => {" +
                "const u = document.getElementById('modelUrl'), n = document.getElementById('modelName');" +
                "u.value = '" + typedUrl + "'; n.value = '" + typedName + "';" +
                "n.dispatchEvent(new Event('input', { bubbles: true }));" +
                "document.getElementById('modelSave').click();" +
                "})()");
            // Waited for, not slept at: the disk and the line the window shows are two things that happen after the
            // press, and the check reads both.
            report["modelSavedAfterMs"] = await WaitUntil(
                () => Task.FromResult(Dastur.Core.Store.ModelSettings.Load(_library.Root).Model == typedName), 15_000);
            report["modelLineAfterMs"] = await WaitForPage(
                "(document.getElementById('modelState')||{}).innerText || ''", v => v.Contains(typedName));

            var savedModel = Dastur.Core.Store.ModelSettings.Load(_library.Root);
            var savedLine = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('modelState')||{}).innerText || ''"), 90);
            report["modelSavedName"] = savedModel.Model;
            report["modelSavedUrl"] = savedModel.Endpoint;
            report["modelSavedLine"] = savedLine;
            report["modelSavedToDisk"] = savedModel.Model == typedName && savedModel.Endpoint.EndsWith("/v1", StringComparison.Ordinal);
            report["modelSaveShown"] = savedLine.Contains(typedName, StringComparison.Ordinal);

            // Test, before anything is saved or run: the address the person typed is asked one small question, and the
            // window says whether it answered. The fields here still hold the address that answers nothing, which is the
            // case a person meets when their model is not started - so this is the sentence they would get.
            const string modelState = "(document.getElementById('modelState')||{}).innerText || ''";
            const string testBusy = "String(document.getElementById('modelTest').disabled)";
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('modelTest').click()");
            // The page answers with the word, quoted, so the condition looks for the word rather than comparing the
            // escaped text to it: `v.Trim() == "false"` is never true, and the timing was -1 on a run that passed.
            report["modelTestBadBusy"] = await WaitForPage(testBusy, v => v.Contains("true", StringComparison.Ordinal), 5_000);
            report["modelTestBadWaitedMs"] = await WaitForPage(testBusy, v => v.Contains("false", StringComparison.Ordinal), 40_000);
            report["modelTestBadSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(modelState), 200);
            report["modelTestBadCode"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(modelAnswer), 24);
            report["modelTestBadMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(modelMarkup), 400);
            report["modelTestBadInk"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const el = document.getElementById('modelState');" +
                " return el.className + ' / ' + getComputedStyle(el).color; })()"), 60);

            // And the other answer: an address that really is a model. The stub is started by the check, because a person
            // who has done everything right must be told so, and a Test button that only ever says "nothing answered" is
            // a button that teaches people to ignore it.
            if (!string.IsNullOrWhiteSpace(_stubModel))
            {
                // Focused, then typed, then pressed, in one script and with no input event: the field is redrawn from
                // the saved settings whenever anything changes, so a value set without focus was put back to the saved
                // address before the button read it - which is what made this leg test the wrong address and report the
                // sentence for an address nothing answers on. A person typing is focused, which is why they never meet it.
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const u = document.getElementById('modelUrl');" +
                    " u.focus(); u.value = '" + _stubModel + "';" +
                    " document.getElementById('modelTest').click(); })()");
                report["modelTestGoodBusy"] = await WaitForPage(testBusy, v => v.Contains("true", StringComparison.Ordinal), 5_000);
                report["modelTestGoodWaitedMs"] = await WaitForPage(testBusy, v => v.Contains("false", StringComparison.Ordinal), 40_000);
                report["modelTestGoodSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(modelState), 200);
                report["modelTestGoodCode"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(modelAnswer), 24);
                report["modelTestGoodMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(modelMarkup), 400);
                report["modelTestGoodOk"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "String(document.getElementById('modelState').className.indexOf('ok') >= 0)"), 10);
                // Back to the address that answers nothing, unsaved, so the rest of this check still runs against a model
                // that is not there.
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const u = document.getElementById('modelUrl'); u.value = '" + typedUrl + "';" +
                    " u.dispatchEvent(new Event('input', { bubbles: true })); })()");
            }

            // What a person sees when the model they set up is not there. The address answers nothing, and the sentence
            // has to say what to check - the exception's own words carry an address and a port, and a person reading
            // the window learns nothing from those except that something technical went wrong.
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => {" +
                "const box = document.getElementById('askGoal');" +
                "box.value = 'put the words hello into the note and save it';" +
                "box.dispatchEvent(new Event('input', { bubbles: true }));" +
                "})()");
            var modelClock = System.Diagnostics.Stopwatch.StartNew();
            await _web.CoreWebView2.ExecuteScriptAsync(
                "document.getElementById('askGoal').dispatchEvent(new KeyboardEvent('keydown', {key:'Enter', bubbles:true}))");
            var saidWithModel = "";
            var waitedWithModel = 0;
            while (waitedWithModel < 90_000)
            {
                await Task.Delay(250);
                waitedWithModel += 250;
                var text = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('askState')||{}).innerText || ''"), 400);
                var code = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askAnswer), 24);
                if (code == "not-kept" || text.Contains("not kept", StringComparison.OrdinalIgnoreCase)) { saidWithModel = text; break; }
            }
            report["askWithModelSaid"] = saidWithModel;
            // Read at the moment of that answer, not at the end of the check: the check asks again with no model set up,
            // and the last answer's refusal is a different one. A check that reads the wrong answer's code is a check
            // answering a different question, which is how this leg first failed.
            report["askWithModelWhy"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askWhyExpr), 40);
            report["askWithModelMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askMarkup), 400);
            report["askWithModelMs"] = modelClock.ElapsedMilliseconds;
            // What makes it a sentence for a person: no address, no port, no exception name.
            report["askWithModelPlain"] = saidWithModel.Length > 0
                && !saidWithModel.Contains("http", StringComparison.OrdinalIgnoreCase)
                && !saidWithModel.Contains("127.0.0.1", StringComparison.Ordinal)
                && !saidWithModel.Contains(":9", StringComparison.Ordinal)
                && !saidWithModel.Contains("Exception", StringComparison.OrdinalIgnoreCase);

            // Cleared again, because the rest of this check is about what the window does with no model at all.
            await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => {" +
                "document.getElementById('modelUrl').value = '';" +
                "document.getElementById('modelName').value = '';" +
                "document.getElementById('modelSave').click();" +
                "})()");
            report["modelClearedAfterMs"] = await WaitUntil(
                () => Task.FromResult(!Dastur.Core.Store.ModelSettings.Load(_library.Root).IsConfigured), 15_000);
            report["modelClearedToDisk"] = !Dastur.Core.Store.ModelSettings.Load(_library.Root).IsConfigured;

            // The goal is typed into the box the way a person types it, and Do it is pressed. What the model then does
            // is its own business; this check only holds the window to answering.
            // A question, not a task: with no model, a question is not a recording, and the sentence that says what is
            // missing is the answer. The task comes after this, because that one starts a recording.
            var goal = _askGoal ?? "what is on my screen";
            report["goal"] = goal;
            // Typed the way a person types it: setting the value alone fires no input event, so the window never had a
            // chance to say what it needs and the check was reading a hint that could not have appeared.
            await TypeIntoAskBox(goal);

            // The clock starts at the press, not at the typing: this number is how long the window takes to answer,
            // and the pause here is the moment a person would have while reading what the window says it needs.
            await Task.Delay(700);
            // A model can take minutes, so the window offers Stop while it is asking. This proves the control is wired
            // to the run's life: shown once the ask starts, gone when the answer lands. Whether the stop itself ends a
            // real model's run is proven in the engine tests, not here.
            clock.Restart();
            // Asked the way a person asks: Enter, not a click. The button is still there for a mouse.
            //
            // Stop is read in the same script that presses Enter: the page shows it as the ask starts, and with no model
            // the answer arrives a few milliseconds later, so a separate read would always find it already gone.
            // What the answer line said before the press. A line left over from an earlier leg reads exactly like an
            // answer, and the run on checks/ask proved it: with the press removed, this leg read the model leg's
            // sentence, found the word "kept" in it, and failed on a different assertion than the one that was true.
            report["askStateBefore"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askState')||{}).innerText || ''"), 200);
            report["askReasonBefore"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askAnswer), 24);
            // Two things make a line an answer rather than a leftover: its code has to be one of the two answers, and its
            // sentence has to be different from the one that was already there. The code alone is not enough - the model
            // leg and this one both end "not kept", and only the sentence tells them apart - and the sentence alone is not
            // enough either, because a check that reads sentences can only run in the language those sentences are in.
            var before = (string)report["askStateBefore"]!;
            report["stopButtonWhileAsking"] = Trim(await AskFor(goal), 20);

            // A model working out a screen takes tens of seconds; the no-model answer is immediate.
            // With a model, the window says "working it out" at once and the answer comes much later. The check waits
            // for the answer - "kept" or "not kept" - not for the first thing the window says, which is why the first
            // version of this recorded 518 ms and the progress line as though it were the result.
            // The slowest measured ask on a runner took 448,156 ms, so three minutes was a deadline below a real run:
            // the check killed the window while the model was still working, and reported its own deadline as though
            // the app had failed. The session stops itself at fifteen minutes; this waits past the slowest real run and
            // short of that ceiling, so a stuck ask still reports itself rather than being killed.
            var patience = configured ? 720_000 : 30_000;
            var said = "";
            var progress = "";
            var waited = 0;
            while (waited < patience)
            {
                await Task.Delay(500);
                waited += 500;
                var text = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('askState')||{}).innerText || ''");
                var line = Trim(text, 300);
                if (string.IsNullOrWhiteSpace(line)) continue;

                // "Kept as \"...\"" and "It was not kept: ..." are both answers; "Working it out on the screen" is not.
                // And an answer has to be new: a line that was already there before the press is the previous leg's.
                var code = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askAnswer), 24);
                var answered = code is "kept" or "not-kept";
                var finished = answered && !line.Equals(before, StringComparison.Ordinal);
                if (!finished)
                {
                    progress = line;
                    continue;
                }

                said = line;
                report["askReason"] = code;
                report["askWhy"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('askState')||{}).dataset.why || ''"), 40);
                report["askStateMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(askMarkup), 400);
                break;
            }

            // Every action the run took, as the window drew it: the answer alone does not say what was tried, and a
            // stuck run is only diagnosable from the list of steps that led to it.
            var hintText = await _web.CoreWebView2.ExecuteScriptAsync(
                "((document.getElementById('askHint')||{}).hidden === false) ? ((document.getElementById('askHint')||{}).innerText || 'shown') : ''");
            report["goalHintShown"] = Trim(hintText, 200);

            var stepsText = await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('askSteps')||{}).innerText || ''");
            report["askSteps"] = Trim(stepsText.Replace("\r", " ").Replace("\n", " | "), 800);

            // The answer is in: this is the number the window is held to, so it is taken before the photograph, which
            // is the check's own work and must not be counted as the app's time.
            var answerMs = clock.ElapsedMilliseconds;
            var waitedMs = waited;

            // The window gets out of the way while the model works, so the picture has to be taken after it comes back.
            // Nobody has looked at the Ask view with a real model: a photograph is the only way to see what a person
            // watching this actually gets, and every layout fault so far was invisible in the code and plain in a picture.
            report["windowBackMs"] = await WaitUntil(() => Task.FromResult(WindowState == FormWindowState.Normal), 30_000);
            await Task.Delay(900);
            try
            {
                var shot = new Dastur.Windows.ScreenCapture().Capture();
                if (shot is not null)
                {
                    // Not "selftest-ask.png": that name is the Ask view's own picture, taken earlier by --view ask. This
                    // one is the Ask view after an answer, and it had never been published at all under its old name.
                    var shotPath = Path.ChangeExtension(path, null) + "-answered.png";
                    File.WriteAllBytes(shotPath, shot);
                    report["picture"] = Path.GetFileName(shotPath);
                }
            }
            catch (Exception ex) { report["pictureError"] = ex.Message; }

            report["ok"] = true;
            report["askSaid"] = said;
            report["askWindowSeen"] = Trim(_askWindowSeen, 160);
            report["askScreenSeen"] = Trim(_askScreenSeen, 900);
            report["askEvidence"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.body.dataset.askEvidence || '')"), 400);
            report["askStepEvidence"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.body.dataset.askStepEvidence || '')"), 1200);
            report["askProgress"] = progress;
            report["askMs"] = answerMs;
            // The total is however many turns the model needed, which changes from run to run with the same code. The
            // app's own time is per step, and that is the number a bar can hold without measuring the model.
            // Read from the list the window drew, not from the engine's own numbers: this is the evidence a person has.
            report["askSlowestStepMs"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const ms = [...document.querySelectorAll('#askSteps .ms')]" +
                ".map(e => parseInt(e.textContent) || 0); return ms.length ? String(Math.max(...ms)) : '0'; })()"), 12);
            report["askStepCount"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('#askSteps li').length)"), 6);
            var stopAfter = await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('askStop'); return b && !b.hidden ? 'shown' : 'hidden'; })()");
            report["stopButtonAfterAnswer"] = Trim(stopAfter, 20);
            // What was just kept is the thing the person asked for, so the window offers to run it: the check reads the
            // button the same way a person would see it.
            report["runButtonAfterAnswer"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('askRun');" +
                "return b && !b.hidden ? 'shown:' + (b.dataset.id || '') : 'hidden'; })()"), 80);

            // Pressing it has to take the person somewhere the run is visible: the shelf draws the card as Running and
            // its steps arrive one by one, and the Ask view would show nothing while their task happened.
            if (!string.IsNullOrEmpty(said) && said.Contains("kept", StringComparison.OrdinalIgnoreCase))
            {
                await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('askRun').click()");
                // Waits for the shelf to be the view that is showing, rather than sleeping at it and reading whatever
                // the page happened to have done.
                report["viewSwitchMs"] = await WaitUntil(
                    async () => Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "document.querySelector('main.main').hidden ? '' : 'skills'"), 10) == "skills", 10_000);
                report["viewAfterRunPress"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('askview').hidden ? 'ask-hidden' : 'ask-shown') + ',' + " +
                    "(document.querySelector('main.main').hidden ? 'skills-hidden' : 'skills-shown')"), 40);
                // And the panel has to be about the skill that was just kept: a shelf showing one skill's card and
                // another skill's panel is the window contradicting itself.
                await WaitUntil(async () => Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('panelTitle') || {}).textContent || ''"), 80).Length > 0, 5_000);
                report["panelAfterRunPress"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('panelTitle') || {}).textContent || ''"), 120);
            }
            report["askWaitedMs"] = waitedMs;

            // And the same box with a sentence that names a task. With no model this is the thing the program is good
            // at: the sentence becomes the skill's name and the person shows the task once. The recording is left
            // running on purpose - this check is about what the box does, and stopping it would save a skill into the
            // library every later check is measured against. Quitting the window discards it.
            // Before the task is typed: the question that came before it must not have started a recording.
            report["teachBarAfterQuestion"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const b = document.getElementById('teaching'); return b && !b.hidden ? 'on' : 'off'; })()"), 10);
            const string task = "put the words hello into the note and save it";
            report["askTaskGoal"] = task;
            // The same action as the question above, through the same call: the version of this that wrote it out again
            // lost the press, and a check that cannot forget a step is worth more than one written carefully.
            await AskFor(task);
            // Drawn, not merely not hidden: the bar lives on the shelf, and the Ask view hides the shelf, so a bar that
            // was "on" inside a hidden page would be a person recording with nothing on screen to say so.
            const string teachDrawn = "(() => { const b = document.getElementById('teaching');" +
                " if (!b || b.hidden) return 'off';" +
                " const r = b.getBoundingClientRect();" +
                " return (r.width > 0 && r.height > 0) ? 'on' : 'hidden-by-the-page'; })()";
            report["teachBarFromAskMs"] = await WaitForPage(teachDrawn, v => v.Contains("on"), 15_000);
            report["teachBarFromAsk"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(teachDrawn), 20);
            report["viewAfterTeaching"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('main.main').hidden ? 'shelf-hidden' : 'shelf-shown') + ',' + " +
                "(document.getElementById('askview').hidden ? 'ask-hidden' : 'ask-shown')"), 40);
            report["teachNameFromAsk"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('teachName')||{}).value || ''"), 200);
            // The bar's name field is the one the name is typed in, so a sentence too long for a card is one edit away
            // from a name that fits - which is the condition for using a sentence as a name at all.
            report["teachNameField"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.getElementById('teachName').tagName)"), 10);
            report["askNoModelTaught"] = _askNoModelTaught;
            report["askNoModelName"] = Trim(_askNoModelName, 200);
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// Asks the release file which version exists and tells the page. Silent on every failure: no file, no network, a
    /// file that is not a release - a check that cannot answer says nothing, and the window says nothing with it.
    ///
    /// The request carries nothing we add about the person or the machine. No name, no id, no version, no counter. A
    /// program that phones home to ask whether it is current should be indistinguishable from anyone else asking for a
    /// public file, and this one is: it is a plain GET of a file the whole world can read.
    /// </summary>
    private async Task CheckForUpdateAsync()
    {
        if (_updateChecking) return;
        _updateChecking = true;
        try
        {
            string text;
            if (File.Exists(_updateUrl))
            {
                // The check's stub, so the runner proves the window's behaviour without the network deciding.
                text = await File.ReadAllTextAsync(_updateUrl);
            }
            else
            {
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                text = await http.GetStringAsync(_updateUrl);
            }
            _release = Dastur.Core.Updates.UpdateCheck.Parse(text);
        }
        catch (Exception)
        {
            // Offline, slow, a 404 on a file that has not been made yet: the app is not less useful for it.
            _release = null;
        }
        finally
        {
            _updateChecking = false;
        }

        // The answer comes back on a thread that is not the window's, and the page is redrawn with it whether or not
        // anything is newer: the page decides what to show, from the version it is running.
        try
        {
            if (_web.CoreWebView2 is not null)
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
        }
        catch { }
    }

    /// <summary>
    /// How far the header's buttons sit from the end of the header's own row: the right edge in an English window, the
    /// left in an Arabic one, because the end of a row moves with the direction. Zero means they end where the row ends.
    /// </summary>
    private const string HeaderActionsEnd =
        "(() => { const h = document.querySelector('main.main .head');" +
        " const a = h && h.querySelector('.actions'); if (!a) return 'no actions';" +
        " const rtl = getComputedStyle(h).direction === 'rtl';" +
        " const hr = h.getBoundingClientRect(), ar = a.getBoundingClientRect();" +
        " return String(Math.round(rtl ? ar.left - hr.left : hr.right - ar.right)); })()";

    /// <summary>
    /// Proves the update line the way a person meets it: a release file that says a newer version exists makes the
    /// window say so, and the button hands over the address in that file. Then the same file is changed to the version
    /// running, and the line has to go - a line that only ever appears proves nothing about the day there is nothing
    /// to say.
    /// </summary>
    private async Task ProveUpdateAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            const string barShown = "(() => { const b = document.getElementById('updatebar'); return String(!!b && !b.hidden); })()";
            const string barText = "(document.getElementById('updateText')||{}).innerText || ''";
            const string getLabel = "(document.getElementById('updateGet')||{}).innerText || ''";

            // What the app is running, read the way the page reads it, so the versions in the report are the page's own.
            // The app's own version, and the page's reading of it: a window that shows a version the build does not have
            // is a window nobody can report a bug against.
            report["running"] = UiBridge.Running;
            report["runningOnPage"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('updateText')||{}).dataset.running || ''"), 30);
            report["pageAgreesWithBuild"] = (report["runningOnPage"] as string) == UiBridge.Running;
            report["stub"] = _updateUrl;

            // The stub the check wrote says 0.2.0. The page asks when it opens; the answer is a state message, and the
            // line is in it.
            report["newerShownAfterMs"] = await WaitForPage(barShown, v => v.Contains("true", StringComparison.Ordinal), 25_000);
            var shownText = Trim(await _web.CoreWebView2.ExecuteScriptAsync(barText), 200);
            report["newerSaid"] = shownText;
            report["newerNamesVersion"] = shownText.Contains("0.2.0", StringComparison.Ordinal);
            report["newerSaysDownload"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(getLabel), 60).Length > 0;

            // The button a person presses. On the runner the press is recorded rather than handed to a browser: what
            // this check is about is that the address the window gives is the one the release file named.
            await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('updateGet').click()");
            report["openedAfterMs"] = await WaitUntil(() => Task.FromResult(_updateOpened.Length > 0), 10_000);
            report["openedUrl"] = _updateOpened;
            report["openedIsTheReleaseAddress"] = _updateOpened == "https://example.invalid/dastur-0.2.0-setup.exe";

            // A picture, because the line is a thing on a screen: its size, its place under the title bar and its ink
            // are not visible in the JSON above.
            try
            {
                var shot = new Dastur.Windows.ScreenCapture().Capture();
                if (shot is not null)
                {
                    // The name the workflow publishes. The first version wrote "selftest-update-update.png" beside
                    // it, so the picture the check says it took was never uploaded: a step whose evidence is a file has
                    // to write the file something publishes.
                    var shotPath = Path.ChangeExtension(path, ".png");
                    File.WriteAllBytes(shotPath, shot);
                    report["picture"] = Path.GetFileName(shotPath);
                }
            }
            catch (Exception ex) { report["pictureError"] = ex.Message; }

            // The same file, saying the version that is running. Nothing to say, so nothing said.
            var release = new Dictionary<string, string>
            {
                ["version"] = UiBridge.Running,
                ["download"] = "https://example.invalid/dastur-current-setup.exe",
            };
            File.WriteAllText(_updateUrl, JsonSerializer.Serialize(release));
            await _web.CoreWebView2.ExecuteScriptAsync("window.chrome.webview.postMessage({type:'update-check'})");
            report["sameHiddenAfterMs"] = await WaitForPage(barShown, v => v.Contains("false", StringComparison.Ordinal), 25_000);
            report["sameHidden"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(barShown), 6);

            // And a file that is not a release at all. A typo in a file must not make the window claim an update.
            File.WriteAllText(_updateUrl, "{ this is not json");
            await _web.CoreWebView2.ExecuteScriptAsync("window.chrome.webview.postMessage({type:'update-check'})");
            await WaitForPage(barShown, v => v.Contains("false", StringComparison.Ordinal), 25_000);
            report["brokenStillHidden"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(barShown), 6);

            // Newer again, because the two hidden answers above must be answers and not a page that stopped listening.
            File.WriteAllText(_updateUrl, JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["version"] = "9.9.9",
                ["download"] = "https://example.invalid/dastur-9.9.9-setup.exe",
            }));
            await _web.CoreWebView2.ExecuteScriptAsync("window.chrome.webview.postMessage({type:'update-check'})");
            await WaitForPage(barShown, v => v.Contains("true", StringComparison.Ordinal), 25_000);
            report["newerAgainShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(barShown), 6);
            report["newerAgainSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(barText), 200);
            report["newerAgainNamesVersion"] = report["newerAgainSaid"]?.ToString()?.Contains("9.9.9", StringComparison.Ordinal) == true;

            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// Renames a skill and then deletes it the way the window does it, by posting the messages the page posts, and
    /// writes down what the disk looked like afterwards. This is the check behind "you can rename and delete a skill
    /// from the window": the file, the hotkey, the schedule and the card all have to be gone, not just the row.
    /// </summary>
    private async Task ProveEditAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            var skills = _library.List();
            if (skills.Count == 0)
            {
                report["ok"] = false;
                report["error"] = "there was no skill on the shelf to rename or delete";
            }
            else
            {
                var id = skills[0].Id;
                var before = skills[0].Name;
                var idJson = JsonSerializer.Serialize(id);

                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'rename',id:" + idJson + ",name:'Renamed from the window'})");
                report["renamedAfterMs"] = await WaitUntil(
                    () => Task.FromResult(_library.Load(id).Name == "Renamed from the window"), 10_000);
                var renamed = _library.Load(id).Name;

                // A key and a time, set from the window the same way: the page posts what a press on the chip posts.
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'hotkey',id:" + idJson + ",chord:'ctrl+alt+8'})");
                report["hotkeyAfterMs"] = await WaitUntil(
                    () => Task.FromResult(_library.HotkeyFor(id) == "ctrl+alt+8"), 10_000);
                var hotkey = _library.HotkeyFor(id);

                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'schedule',id:" + idJson + ",when:'daily 09:15'})");
                report["scheduleAfterMs"] = await WaitUntil(
                    () => Task.FromResult(_library.ReadIndex().Schedules.ContainsKey(id)), 15_000);

                // And a set of days, set the way a person sets it: open the schedule, choose "on certain days", tick two
                // days, save. A weekday schedule is a set of days, not a mode, so the window has to be able to say it.
                //
                // The form is opened again if it is not there any more. The page redraws the panel whenever the app posts
                // state - a run finishing does it - and a redraw puts the form away, so a save clicked into a form that
                // had just been taken off the screen did nothing at all, silently: the index kept the daily schedule and
                // the check reported "the window cannot say a set of days". The script now says whether it found the
                // form and clicked Save, and the check believes the page's own words rather than its own click.
                var weeklyMs = -1;
                for (var attempt = 1; attempt <= 2 && weeklyMs < 0; attempt++)
                {
                    await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('setWhen').click()");
                    await WaitForPage("String(!!document.getElementById('whenKind'))", v => v.Contains("true"), 5_000);
                    report["weeklySave" + attempt] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const k = document.getElementById('whenKind'); if (!k) return 'the form is not there';" +
                        " k.value = 'days'; k.dispatchEvent(new Event('change'));" +
                        " const boxes = Array.from(document.querySelectorAll('#whenDays input'));" +
                        " if (boxes.length !== 7) return 'the days are not all there: ' + boxes.length;" +
                        " boxes.forEach((i) => { i.checked = i.value === 'mon' || i.value === 'thu'; });" +
                        " document.getElementById('whenTime').value = '09:15';" +
                        " const save = document.getElementById('whenSave');" +
                        " if (!save) return 'the form went away before Save';" +
                        " save.click(); return 'saved'; })()"), 60);
                    if (report["weeklySave" + attempt] is not string said || said != "saved") break;
                    // The index holds the sentence the window shows, not the command line's spec: "every Monday and
                    // Thursday at 09:15". Asking it for a value starting with "weekly" waited out its bound on a
                    // schedule that had in fact been set, which is the shape of a check that is wrong about the app
                    // rather than one that found a fault.
                    weeklyMs = await WaitUntil(
                        () => Task.FromResult(_library.ReadIndex().Schedules.TryGetValue(id, out var w)
                                              && w.Contains("Monday", StringComparison.Ordinal)
                                              && w.Contains("Thursday", StringComparison.Ordinal)),
                        15_000);
                }

                report["weeklySetAfterMs"] = weeklyMs;
                report["weeklyStored"] = _library.ReadIndex().Schedules.TryGetValue(id, out var weekly) ? weekly : "";
                report["weeklyOnCard"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const c = document.querySelector('.card.sel .sched'); return c ? c.innerText : 'no schedule on the card'; })()"), 120);
                // The same chip as the page draws it, marks and all: the tail that says when it next runs is the window's
                // own sentence from the instant Windows reports, and its number has to keep its own direction.
                report["weeklyOnCardMarkup"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const c = document.querySelector('.card.sel .sched'); return c ? c.innerHTML : 'no schedule on the card'; })()"), 400);
                var scheduler = new WindowsScheduler();
                var taskFacts = scheduler.Facts(id);
                report["weeklyTaskDays"] = Dastur.Core.Schedules.TaskFacts.DaysLine(taskFacts.Days);
                report["weeklyTaskEnabled"] = taskFacts.Enabled;
                report["weeklyTaskStart"] = taskFacts.StartBoundary?.ToString("yyyy-MM-ddTHH:mm:ss") ?? "";
                report["taskFactsProblem"] = taskFacts.Problem ?? "";

                var scheduled = _library.ReadIndex().Schedules.TryGetValue(id, out var when) ? when : "";
                var nextRun = taskFacts.NextRunKnown && taskFacts.NextRun is { } nextWhen
                    ? nextWhen.ToString("G", System.Globalization.CultureInfo.CurrentCulture)
                    : "";

                // The task in full, before anything is deleted: what it would actually run, and what Windows says
                // when asked to run it now. "Created" is not the same as "points at something that runs".
                var (verboseOk, verboseText) = (taskFacts.Found, taskFacts.CommandLine);
                var (ranOk, ranSaid) = scheduler.RunNow(id);
                if (!ranOk)
                {
                    var (ranFullOk, ranFullSaid) = scheduler.RunNow(id, fullName: true);
                    report["taskRunFullName"] = ranFullOk;
                    ranOk = ranFullOk;
                    ranSaid += " | " + ranFullSaid;
                }

                // A scheduled run has to write the same record a run from the window writes, or the shelf never
                // learns that the skill ran. Waiting for it here is the only way to tell the two apart.
                var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                var waited = 0;
                while (waited < 60_000 && !history.Read(id).Any(r => r.Trigger == "schedule"))
                {
                    await Task.Delay(2000);
                    waited += 2000;
                }

                var all = history.Read(id);
                var scheduledRuns = all.Where(r => r.Trigger == "schedule").ToList();

                // Pressing Run in the window is the path a person uses most, and it is a different entry point from
                // the scheduled task: the page posts, the app runs the skill on its own thread and reports each step.
                // The scheduled run left its own Notepad open. A second Notepad would give the skill two windows with
                // the same name, and which one it types into would be luck rather than the skill.
                foreach (var notepad in System.Diagnostics.Process.GetProcessesByName("notepad"))
                {
                    try { notepad.Kill(); } catch { }
                }
                await Task.Delay(1500);

                var appRunsBefore = history.Read(id).Count(r => r.Trigger == "app");
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'run',id:" + idJson + "})");
                var runWaited = 0;
                while (runWaited < 60_000 && history.Read(id).Count(r => r.Trigger == "app") <= appRunsBefore)
                {
                    await Task.Delay(1000);
                    runWaited += 1000;
                }

                var windowRuns = history.Read(id).Where(r => r.Trigger == "app").ToList();
                var lastWindowRun = windowRuns.LastOrDefault();
                var lastResult = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('lastResult')||{}).innerText || ''");
                report["windowRunStatus"] = lastWindowRun?.Status.ToString() ?? "";
                report["windowRunMs"] = lastWindowRun?.TotalMs ?? 0;
                report["windowRunWaitedMs"] = runWaited;
                report["windowRunSaid"] = Trim(lastResult, 200);

                // A picture of every step, when the person asks for it: the switch is pressed in the window, the same
                // skill runs again, and every step of that run has to have a picture of its own - three steps, three
                // pictures, and pictures that are not the same one three times. The run is started the way the page
                // starts one, by posting its own message; writing the message from here would talk to the page instead
                // of to the app, and nothing would run at all. That is how this check first came back red with zero
                // pictures: it had been waiting for a run that was never asked for.
                await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('evidenceToggle').click()");
                report["evidenceOnAfterMs"] = await WaitForPage(
                    "String(document.getElementById('evidenceToggle').dataset.on)", v => v.Contains("true"), 10_000);
                var settingsFile = Dastur.Core.Store.ModelSettings.PathFor(_library.Root);
                report["settingsEvidence"] = Trim(File.Exists(settingsFile) ? File.ReadAllText(settingsFile) : "no settings file", 160);
                var picturesRunsBefore = history.Read(id).Count(r => r.Trigger == "app");
                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'run',id:" + idJson + "})");
                var pictureWait = 0;
                Dastur.Core.History.RunRecord? pictured = null;
                // A run's record is written when the run finishes, so the record appearing is the run being over.
                while (pictureWait < 60_000)
                {
                    await Task.Delay(1000);
                    pictureWait += 1000;
                    var runs = history.Read(id).Where(r => r.Trigger == "app").ToList();
                    if (runs.Count > picturesRunsBefore) { pictured = runs.Last(); break; }
                }

                report["picturedWaitedMs"] = pictureWait;
                report["picturedRunFound"] = pictured is not null;
                report["picturedStatus"] = pictured?.Status.ToString() ?? "";
                report["picturedRunSteps"] = pictured?.Steps.Count ?? 0;
                var withPictures = pictured?.Steps.Where(st => !string.IsNullOrEmpty(st.Evidence)).ToList() ?? new();
                report["picturedSteps"] = withPictures.Count;
                report["picturedFiles"] = string.Join(",", withPictures.Select(st => Path.GetFileName(st.Evidence ?? "")));
                var hashes = new List<string>();
                foreach (var st in withPictures)
                {
                    try
                    {
                        using var sha = System.Security.Cryptography.SHA256.Create();
                        hashes.Add(Convert.ToHexString(sha.ComputeHash(File.ReadAllBytes(st.Evidence!)))[..12]);
                    }
                    catch { hashes.Add("unreadable"); }
                }

                report["picturedHashes"] = string.Join(",", hashes);
                report["picturesDiffer"] = hashes.Distinct().Count() == hashes.Count && hashes.Count > 0;

                // And the panel offers it: a button on the step, and pressing it puts a picture on the screen. The panel
                // redraws when the run's record comes back, so the button is waited for rather than read the moment the
                // run ends - a read that came too early would say 'no picture button' about a panel that was about to
                // offer one.
                report["pictureButtonAfterMs"] = await WaitForPage(
                    "String(document.querySelectorAll('#panelBody .step .shot').length)",
                    v => int.TryParse(v.Trim('"'), out var n) && n > 0, 15_000);
                report["pictureButton"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const b = document.querySelector('#panelBody .step .shot'); return b ? b.innerText : 'no picture button'; })()"), 40);
                await _web.CoreWebView2.ExecuteScriptAsync("(() => { const b = document.querySelector('#panelBody .step .shot'); if (b) b.click(); })()");
                report["pictureShownAfterMs"] = await WaitForPage(
                    "String(document.querySelectorAll('#panelBody .shotbox img').length)", v => v.Trim('"').Trim() == "1", 15_000);
                report["pictureShownBytes"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const i = document.querySelector('#panelBody .shotbox img'); return i ? String(i.src.length) : '0'; })()"), 12);
                report["pictureShownKind"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const i = document.querySelector('#panelBody .shotbox img');" +
                    " return i && i.src.startsWith('data:image/png') ? 'png' : 'not a picture'; })()"), 40);
                await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('evidenceToggle').click()");

                // A key press, the third way a skill starts. The chord was set from the window earlier in this check,
                // so pressing it here is the same path a person's hand takes.
                foreach (var notepad in System.Diagnostics.Process.GetProcessesByName("notepad"))
                {
                    try { notepad.Kill(); } catch { }
                }
                await Task.Delay(1200);

                report["hotkeyProblem"] = _hotkeyProblems.TryGetValue(id, out var keyProblem) ? keyProblem : "";
                report["hotkeysActive"] = _hotkeys is not null;

                var hotkeyRunsBefore = history.Read(id).Count(r => r.Trigger == "hotkey");
                var keyWaited = 0;

                // The keys are sent the way a hand sends them, with SendInput, because that is the path the engine
                // itself uses to type into another window. SendKeys is tried second: it posts through the message
                // queue instead, and a global hotkey may not see it.
                new WinInput().PressKeys(new[] { "ctrl", "alt", "8" });
                while (keyWaited < 10_000 && history.Read(id).Count(r => r.Trigger == "hotkey") <= hotkeyRunsBefore)
                {
                    await Task.Delay(1000);
                    keyWaited += 1000;
                }

                if (history.Read(id).Count(r => r.Trigger == "hotkey") <= hotkeyRunsBefore)
                {
                    report["hotkeySecondTry"] = "sendkeys";
                    System.Windows.Forms.SendKeys.SendWait("^%8");
                    while (keyWaited < 20_000 && history.Read(id).Count(r => r.Trigger == "hotkey") <= hotkeyRunsBefore)
                    {
                        await Task.Delay(1000);
                        keyWaited += 1000;
                    }
                }

                var hotkeyRun = history.Read(id).Where(r => r.Trigger == "hotkey").LastOrDefault();
                report["hotkeyRunStatus"] = hotkeyRun?.Status.ToString() ?? "";
                report["hotkeyRunMs"] = hotkeyRun?.TotalMs ?? 0;
                report["hotkeyRunWaitedMs"] = keyWaited;
                report["historyTriggersAfterKey"] = string.Join(",", history.Read(id).Select(r => r.Trigger));

                // Stopping a run: the button appears while a run is going, and pressing it pauses the run rather than
                // failing it. The record says "paused" with the sentence, because a person stopping a run is not the
                // skill going wrong.
                foreach (var notepad in System.Diagnostics.Process.GetProcessesByName("notepad"))
                {
                    try { notepad.Kill(); } catch { }
                }
                await Task.Delay(1000);

                // A run has to still be going when the press lands, and how long a real skill takes is not something a
                // check can assume: the sample finishes in a third of a second, so a press at 150 ms either arrives
                // after the run or lands in the middle of a step that then fails on its own. A skill that waits gives
                // the press somewhere to land, and the engine stops at the next step boundary - which is the thing the
                // button promises. The skill is this check's own and is deleted afterwards.
                var stopId = "take-your-time-for-the-check";
                _library.Save(new Dastur.Core.Model.Skill
                {
                    Id = stopId,
                    Name = "take your time",
                    Steps =
                    {
                        new Dastur.Core.Model.Step { Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "900" } },
                        new Dastur.Core.Model.Step { Index = 1, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "900" } },
                        new Dastur.Core.Model.Step { Index = 2, Kind = Dastur.Core.Model.StepKind.Wait,
                            Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "900" } },
                    },
                    Assertions =
                    {
                        new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.FileExists, Value = _library.IndexPath },
                    },
                });
                var stopIdJson = JsonSerializer.Serialize(stopId);
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                await Task.Delay(700);

                var stopVisible = "";
                var stopWaited = 0;
                Dastur.Core.History.RunRecord? stopped = null;
                var attempts = 0;

                while (attempts < 3 && stopped is null)
                {
                    attempts++;
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "window.chrome.webview.postMessage({type:'run',id:" + stopIdJson + "})");

                    // The button appears when the page hears that the run has started doing something, which for a
                    // skill that waits is after its first step. Reading it at a fixed moment is how a check passes or
                    // fails on the page's timing rather than on the button: wait for it, and say how long that took.
                    var shownAfter = 0;
                    while (shownAfter < 2000)
                    {
                        var now = await _web.CoreWebView2.ExecuteScriptAsync(
                            "((document.getElementById('stopRun')||{}).hidden === false) ? 'shown' : 'hidden'");
                        stopVisible = Trim(now, 20);
                        if (stopVisible == "shown") break;
                        await Task.Delay(100);
                        shownAfter += 100;
                    }
                    report["stopShownAfterMs"] = shownAfter;

                    // The title bar has to say what is running from any view, not only on the shelf: a run started by a
                    // hotkey while the person is reading Activity is still a run they should be able to see. Read from
                    // the Activity view, on purpose.
                    Post(new { type = "view", view = "activity" });
                    await Task.Delay(200);
                    report["runningBadge"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const b = document.getElementById('running');" +
                        " return b && !b.hidden ? b.innerText.trim() : ''; })()"), 80);
                    report["runningBadgeShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const b = document.getElementById('running'); return String(!!b && !b.hidden); })()"), 10);
                    Post(new { type = "view", view = "skills" });
                    await _web.CoreWebView2.ExecuteScriptAsync("document.getElementById('stopRun').click()");

                    var pauseWaited = 0;
                    while (pauseWaited < 8000)
                    {
                        await Task.Delay(250);
                        pauseWaited += 250;
                        stopped = history.Read(stopId).LastOrDefault(r => r.Status == "paused");
                        if (stopped is not null) break;
                    }

                    stopWaited += pauseWaited;
                    if (stopped is null) await Task.Delay(1500);
                }

                report["stopButtonWhileRunning"] = Trim(stopVisible, 20);
                report["runningBadgeAfter"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const b = document.getElementById('running'); return String(!!b && !b.hidden); })()"), 10);
                report["stopAttempts"] = attempts;
                report["stopStatus"] = stopped?.Status ?? "";
                report["stopReason"] = stopped?.Reason ?? "";
                report["stopWaitedMs"] = stopWaited;
                report["stopLastStatus"] = history.Read(stopId).LastOrDefault()?.Status ?? "";
                report["stopSkillSteps"] = 3;
                _library.Delete(stopId);
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                await Task.Delay(500);

                // The shelf was drawn before that run happened. Hand the page the new state and read back what it says
                // about a skill that has now run: the sentence under "why it went there" is the one worth checking.
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                report["badgeAfterMs"] = await WaitForPage(
                    "(document.querySelector('.card .pill')||{}).innerText || ''", v => v.Trim().Length > 2);
                var why = await _web.CoreWebView2.ExecuteScriptAsync(
                    "Array.from(document.querySelectorAll('#panelBody .assert')).map(e => e.innerText.replace(/\\s+/g,' ').trim()).join(' | ')");
                var badge = await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.querySelector('.card .pill')||{}).innerText || ''");
                report["panelAfterRun"] = Trim(why, 400);
                report["cardBadgeAfterRun"] = Trim(badge, 60);
                // The decision line under a completed run: which rule chose the control, in the window's words. Read
                // here because this is the window in the suite that has a finished run with a decision on it - the
                // Arabic window has not, and a token that counted zero lines would be a green that read nothing.
                report["decisionLineSays"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const l = document.querySelector('.panel .decision .says');" +
                    " return l ? l.innerText : 'no decision line'; })()"), 120);

                // What each step was called with: the control it resolved and the value it used. Read from the panel a
                // person reads, after a run that worked, so the recording is proved end to end - engine, history, state,
                // panel - and not only in a unit test.
                const string foundLines = "Array.from(document.querySelectorAll('#panelBody .step .found'))" +
                                          ".map((e) => e.innerText).join(' ; ')";
                report["panelFoundWaitedMs"] = await WaitForPage(
                    "String(document.querySelectorAll('#panelBody .step .found').length)", v => v.Trim() != "0", 5_000);
                report["panelFoundCount"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "String(document.querySelectorAll('#panelBody .step .found').length)"), 10);
                report["panelFound"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(foundLines), 300);

                await _web.CoreWebView2.ExecuteScriptAsync(
                    "window.chrome.webview.postMessage({type:'delete',id:" + idJson + "})");
                report["cardsGoneAfterMs"] = await WaitForPage(
                    "String(document.querySelectorAll('.card').length)", v => v.Trim('"').Trim() == "0");

                var safe = new string(id.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray());
                var cards = await _web.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('.card').length");

                report["ok"] = true;
                report["was"] = before;
                report["renamed"] = renamed;
                report["renamedOnDisk"] = renamed == "Renamed from the window";
                report["hotkey"] = hotkey;
                report["hotkeyFromWindow"] = hotkey == "ctrl+alt+8";
                report["scheduled"] = scheduled;
                // The last schedule the person set, which is the weekday set: the daily one was replaced above, so
                // comparing against it here was a check that could not pass once the weekday form existed.
                report["scheduleFromWindow"] = scheduled == "every Monday and Thursday at 09:15";
                report["taskNextRun"] = nextRun;
                report["taskCreated"] = nextRun.Length > 0;
                report["taskQueryOk"] = verboseOk;
                report["taskQuery"] = verboseText.Length > 700 ? verboseText[..700] : verboseText;
                report["taskCommand"] = verboseText;
                report["taskRunsTheCommandLine"] = verboseText.Contains("cli\\dastur.exe", StringComparison.OrdinalIgnoreCase);
                report["taskRunExit"] = ranOk ? 0 : 1;
                report["taskRunSaid"] = ranSaid.Length > 400 ? ranSaid[..400] : ranSaid;
                report["scheduledRunRecorded"] = scheduledRuns.Count > 0;
                report["scheduledRunWaitedMs"] = waited;
                report["scheduledRunStatus"] = scheduledRuns.LastOrDefault()?.Status.ToString() ?? "";
                report["scheduledRunReason"] = scheduledRuns.LastOrDefault()?.Reason ?? "";
                report["historyFile"] = history.FileFor(id);
                report["historyRecords"] = all.Count;
                report["historyTriggers"] = string.Join(",", all.Select(r => r.Trigger));
                report["taskGone"] = !scheduler.Facts(id).Found;
                report["fileGone"] = !File.Exists(Path.Combine(_library.Root, safe + ".json"));
                report["hotkeyGone"] = _library.HotkeyFor(id) is null;
                report["scheduleGone"] = !_library.ReadIndex().Schedules.ContainsKey(id);
                report["skillsLeft"] = _library.List().Count;
                report["cardsAfter"] = int.TryParse(cards, out var n) ? n : -1;
            }
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        Quit();
    }

    /// <summary>
    /// The switch for a control Windows cannot describe: run the skill again, letting the step that stopped use the
    /// place it was recorded at. Two runs, both started the way a person starts them - the page posts the message a
    /// press on the card posts - on a copy of the shelf's skill whose one step has been made unfindable on purpose.
    /// The first run has to fail on that step, and the panel under it has to offer the button; the second has to run
    /// that step by position. Without the second half, "it failed" and "the switch works" look the same.
    /// </summary>
    private async Task ProvePositionAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        var id = "position-check";
        try
        {
            var source = _library.List().FirstOrDefault();
            if (source is null)
            {
                report["ok"] = false;
                report["error"] = "there was no skill on the shelf to make unfindable";
            }
            else
            {
                var copy = new Skill
                {
                    Id = id,
                    Name = source.Name + " (position check)",
                    RecordedAt = DateTimeOffset.Now,
                    RecordedOn = source.RecordedOn,
                    Parameters = source.Parameters,
                    Steps = source.Steps,
                    Assertions = source.Assertions,
                    Origin = source.Origin,
                };
                // A step with a place recorded and a name Windows will never find. This is the shape of the fault the
                // button exists for: the control was there when the task was taught, and it is not describable now.
                var step = copy.Steps.LastOrDefault(st => st.Target is not null && st.Target.ControlType is not null);
                if (step?.Target is null)
                {
                    report["ok"] = false;
                    report["error"] = "no step in this skill has a control to make unfindable";
                }
                else
                {
                    // A place for the fallback to go. A skill written by the installer carries no recorded position -
                    // positions come from a hand - so one is found the way the engine finds a control: read the real one
                    // off the screen, and say where it came from. Without a place, "run it by position" has nothing to
                    // run, and the check would be testing its own fixture rather than the switch.
                    var bounds = (Bounds?)null;
                    var boundsFrom = "";
                    try
                    {
                        using var resolver = new UiaResolver();
                        var want = new ElementTarget
                        {
                            Process = step.Target.Process,
                            ControlType = step.Target.ControlType,
                            Name = step.Target.Name,
                            AutomationId = step.Target.AutomationId,
                            ClassName = step.Target.ClassName,
                        };
                        bounds = resolver.Find(want).Select(f => f.Target.LastBounds).FirstOrDefault(b => b is not null);
                        boundsFrom = bounds is null ? "" : "the control on screen";
                    }
                    catch (Exception ex)
                    {
                        boundsFrom = "the screen could not be read: " + ex.Message;
                    }
                    if (bounds is null)
                    {
                        // A rectangle of the check's own, in the middle of the screen: the point of this check is that the
                        // step ran by position at all, not that the click landed in the right control - that is what the
                        // skill's own assertions are for, and they run in the same pass.
                        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
                        bounds = new Bounds { X = area.X + area.Width / 2 - 150, Y = area.Y + area.Height / 2 - 80, Width = 300, Height = 160 };
                        boundsFrom = "a rectangle of the check's own";
                    }
                    step.Target.LastBounds = bounds;
                    report["boundsFrom"] = boundsFrom;
                    step.Target.AutomationId = "";
                    step.Target.ClassName = "";
                    step.Target.Name = "NoSuchControl9f3";
                    // The token the compiler writes for a control like this one. The sample the installer seeds was not
                    // compiled from a recording, so it carries none; the fixture has to have the shape a compiled skill
                    // has, or the panel has nothing to say and this checks the fixture instead of the window.
                    step.NoteCode = "no-identity";
                    report["step"] = step.Index + 1;
                    report["bounds"] = bounds.ToString();
                    _library.Save(copy);
                    // Read back what was written, not what was in hand: the run reads the file, and a position that did
                    // not survive the write is the difference between "the switch does nothing" and "the file lost it".
                    var writtenStep = _library.Load(id).Steps.FirstOrDefault(x => x.Index == step.Index);
                    report["fileBounds"] = writtenStep?.Target?.LastBounds?.ToString() ?? "none";
                    report["fileNote"] = writtenStep?.NoteCode ?? "none";
                    Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
                    await WaitForPage("String(document.querySelectorAll('.card').length)", v => v.Trim('"') is not ("0" or "1" or "-1"), 10_000);

                    var history = new Dastur.Core.History.SkillHistory(Path.Combine(_library.Root, "history"));
                    var idJson = JsonSerializer.Serialize(id);

                    // The run as a person starts it from the card.
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "window.chrome.webview.postMessage({type:'run',id:" + idJson + "})");
                    var plainMs = await WaitUntil(() => Task.FromResult(history.Read(id).Count() >= 1), 120_000, 200);
                    var plain = history.Read(id).LastOrDefault();
                    report["plainAfterMs"] = plainMs;
                    report["plainStatus"] = plain?.Status ?? "no record";
                    report["plainFailedAt"] = plain?.FailedAt ?? "";
                    report["plainReason"] = Trim(plain?.Reason ?? "", 200);
                    // And the panel under it: the button a person presses has to be there, on the step that stopped. The
                    // page draws the failed step when the app hands it the new state, which happens after the record is
                    // written - so the panel is waited for rather than read the instant the run ends.
                    // The panel has to be the one for THIS card. It draws whichever skill is selected, and the shelf
                    // had the other card selected - so the failed step, the note and the button were all read from the
                    // wrong skill, and the check called that a window with no way through. Pressed the way a person
                    // presses it.
                    var positionName = JsonSerializer.Serialize(copy.Name);
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const cards = [...document.querySelectorAll('.card')];" +
                        " const c = cards.find((x) => (x.innerText || '').includes(" + positionName + "));" +
                        " if (c) c.click(); return c ? 'clicked' : 'no card'; })()");
                    await WaitForPage("String(document.querySelectorAll('.panel .step.failed').length)",
                        v => v.Trim('"') != "0", 15_000);
                    // What the page was handed, and what it drew: a button that is missing can be the bridge not saying
                    // which step failed, or the page not drawing it, and those are different repairs.
                    report["pageFailedStep"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const s = (state.skills || []).find((x) => x.id === 'position-check');" +
                        " return s ? String(s.failedStep) : 'not in the state'; })()"), 20);
                    report["pageSteps"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "String(document.querySelectorAll('.panel .step').length)"), 10);
                    report["positionButtons"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "String(document.querySelectorAll('.panel .position').length)"), 10);
                    // What the panel says about that step, and what the button says: a token the window cannot say would
                    // be the engine's English sentence in an Arabic panel, which is the fault this whole line of work is
                    // about. Read from the screen, not from the table.
                    report["noteSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const n = document.querySelector('.panel .step.failed .note');" +
                        " return n ? n.textContent.replace(/\\s+/g,' ').trim() : 'no note on the failed step'; })()"), 200);
                    report["buttonSaid"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(() => { const b = document.querySelector('.panel .position');" +
                        " return b ? b.textContent.trim() : 'no button'; })()"), 60);
                    // The sentences the window's own table holds for those two tokens, read from the window. A copy in
                    // the check would agree with itself: what is being proved is that the screen says what the table
                    // says, in the language the window is in, with nothing of the engine's English left in it.
                    report["tableNote"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(typeof t === 'function' ? (t()['no-identity'] || '') : '')"), 240);
                    report["tableButton"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                        "(typeof t === 'function' ? (t()['runByPosition'] || '') : '')"), 60);

                    // The reason under the red verdict: the sentence a person reads when a step cannot find its
                    // control. Read by the same reader every failure kind uses, so a kind cannot assert less than the
                    // others by accident.
                    foreach (var pair in await ReadReasonAsync("position-check")) report[pair.Key] = pair.Value;

                    // The same skill again, with the switch: the message the button posts.
                    await _web.CoreWebView2.ExecuteScriptAsync(
                        "window.chrome.webview.postMessage({type:'run-by-position',id:" + idJson + "})");
                    var positionMs = await WaitUntil(() => Task.FromResult(history.Read(id).Count() >= 2), 120_000, 200);
                    var second = history.Read(id).LastOrDefault();
                    report["positionAfterMs"] = positionMs;
                    report["positionStatus"] = second?.Status ?? "no record";
                    report["positionFailedAt"] = second?.FailedAt ?? "";
                    // How the step was decided is the fact that matters: a step found by name and a step clicked where
                    // it was recorded are the same green otherwise.
                    // Both wordings: the policy stopping outright says "coordinate fallback", and a control that never
                    // turned up says it ran at the position it was recorded at. Looking for only the first made a run
                    // that verified report "no decision says it ran by position".
                    var fallback = second?.Decisions?.FirstOrDefault(d =>
                        (d.Reason ?? "").Contains("coordinate fallback", StringComparison.OrdinalIgnoreCase) ||
                        (d.Reason ?? "").Contains("position it was recorded at", StringComparison.OrdinalIgnoreCase));
                    report["positionFallback"] = fallback is null ? "no decision says it ran by position" : fallback.Reason;
                    report["positionReason"] = Trim(second?.Reason ?? "", 240);
                    report["positionDecisions"] = Trim(string.Join(" | ", second?.Decisions?.Select(d => d.Reason ?? "") ?? Array.Empty<string>()), 300);
                    report["positionSteps"] = second?.Steps?.Count ?? 0;
                    report["ok"] = true;
                }
            }
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }

        try { _library.Delete(id); } catch { }
        Quit();
    }

    /// <summary>
    /// What a scheduled task runs: the command line, which runs one skill and writes it to the history, and not this
    /// window. A task pointed at the window would open the window on a bogus library and never run anything, and the
    /// shelf would go on saying the skill had never run.
    /// </summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int count);

    /// <summary>The title of a window by its handle, for saying which window was in front when it mattered.</summary>
    private static string WindowTitleOf(IntPtr handle)
    {
        try
        {
            if (handle == IntPtr.Zero) return "";
            var text = new System.Text.StringBuilder(256);
            return GetWindowText(handle, text, text.Capacity) > 0 ? text.ToString() : "";
        }
        catch
        {
            return "";
        }
    }

    private static string ScheduledExecutable()
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "cli", "dastur.exe");
        if (File.Exists(beside)) return beside;

        throw new InvalidOperationException(
            "Dastur's command line is not installed next to the app, so a scheduled run would do nothing");
    }

    /// <summary>The "Next Run Time:" value of a task query, so the report says when Windows thinks it will run.</summary>
    /// <summary>
    /// Deletes the library folder underneath the open window and puts it back with a skill in it, and reads the shelf
    /// between the two. Nothing in the window is touched: what this proves is that the window still follows its folder
    /// after that folder disappeared, which a watcher on the folder alone does not - it goes on watching something that
    /// is not there, and the shelf quietly stops following the disk until the slow timer happens to fire.
    /// </summary>
    private async Task ProveWatchAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            var root = Path.GetFullPath(_library.Root);
            report["library"] = root;
            report["cardsBefore"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('.card').length)"), 10);

            Directory.Delete(root, recursive: true);
            report["goneAfterMs"] = await WaitForPage(
                "String(document.querySelectorAll('.card').length)", v => v.Trim('"').Trim() == "0", 10_000);

            Directory.CreateDirectory(root);
            var skill = new Dastur.Core.Model.Skill
            {
                Id = "back-from-the-dead",
                Name = "back from the dead",
                Steps =
                {
                    new Dastur.Core.Model.Step
                    {
                        Index = 0, Kind = Dastur.Core.Model.StepKind.Wait,
                        Wait = new Dastur.Core.Model.WaitFor { Kind = Dastur.Core.Model.WaitKind.Delay, Value = "50" },
                    },
                },
                Assertions =
                {
                    new Dastur.Core.Model.Assertion { Kind = Dastur.Core.Model.AssertionKind.FileExists, Value = _library.IndexPath },
                },
            };
            _library.Save(skill);

            report["backAfterMs"] = await WaitForPage(
                "String(document.querySelectorAll('.card').length)", v => v.Trim('"').Trim() != "0", 25_000);
            report["cardText"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('.card')||{}).innerText || ''"), 120);
            report["backName"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.querySelector('.card h3')||{}).innerText || ''"), 60);
            _library.Delete(skill.Id);
            report["ok"] = true;
        }
        catch (Exception ex)
        {
            report["ok"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", JsonSerializer.Serialize(report));
        }
        catch { }
        Quit();
    }

    /// <summary>
    /// Waits for something to become true and says how long it took, or -1 when it never did.
    ///
    /// A fixed delay followed by one read measures the machine, not the app: on a slower runner the read comes too early
    /// and the check reports a defect that is not there, and on a faster one it passes without proving anything. Every
    /// check in this file waits for the thing itself now.
    /// </summary>
    /// <summary>
    /// Waits for a condition, bounded, and says what never became true if it does not. Every wait a check makes should go
    /// through this: a fixed delay followed by a read is a race with a comment on it, and the failure it produces is
    /// always a number downstream - a step count, a length - rather than the thing that never arrived.
    ///
    /// The observed time is recorded, and a wait that used half its bound or more is marked: a run that only just made
    /// it is a run that will fail on a slower machine, and that should be visible as a number rather than as luck.
    /// </summary>
    private async Task<int> WaitFor(string name, int boundMs, int baselineMs, Func<Task<bool>> condition,
        string neverHappened, int pollMs = 100)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < boundMs)
        {
            if (await condition())
            {
                var ms = (int)clock.ElapsedMilliseconds;
                _waits.Add(new WaitRecord(name, ms, boundMs, baselineMs));
                return ms;
            }
            await Task.Delay(pollMs);
        }
        throw new InvalidOperationException($"{neverHappened} (waited {boundMs} ms for it)");
    }

    private Task<int> WaitForPageTo(string name, string script, Func<string, bool> ok, int boundMs, int baselineMs,
        string neverHappened) =>
        WaitFor(name, boundMs, baselineMs, async () => ok(await _web.CoreWebView2.ExecuteScriptAsync(script)), neverHappened);

    private sealed record WaitRecord(string Name, int Ms, int Bound, int BaselineMs);

    private readonly List<WaitRecord> _waits = new();

    /// <summary>What every bounded wait in this proof took, so a slow runner is a number rather than a mystery.</summary>
    /// <summary>
    /// The bound is a ceiling - the point past which the check gives up - and the baseline is what the wait actually took
    /// on the run that established it. A wait that takes more than five times its baseline is a regression worth saying
    /// out loud; a warning keyed to half a fifteen-second ceiling could never fire, and a warning that cannot fire is
    /// decoration.
    /// </summary>
    private object[] Waits() => _waits
        .Select(w => (object)new
        {
            name = w.Name, ms = w.Ms, bound = w.Bound, baseline = w.BaselineMs,
            slow = w.BaselineMs > 0 && w.Ms > w.BaselineMs * 5,
        })
        .ToArray();

    private async Task<int> WaitUntil(Func<Task<bool>> condition, int timeoutMs = 10_000, int pollMs = 100)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < timeoutMs)
        {
            if (await condition()) return (int)clock.ElapsedMilliseconds;
            await Task.Delay(pollMs);
        }
        return -1;
    }

    /// <summary>The same, for a read from the page: how long until the page's answer satisfied the test, or -1.</summary>
    private Task<int> WaitForPage(string script, Func<string, bool> ok, int timeoutMs = 10_000, int pollMs = 100) =>
        WaitUntil(async () => ok(await _web.CoreWebView2.ExecuteScriptAsync(script)), timeoutMs, pollMs);

    /// <summary>Writes down where the window is, so it opens there next time.</summary>
    private void RememberPlacement()
    {
        try
        {
            var maximized = WindowState == FormWindowState.Maximized;
            var bounds = maximized ? RestoreBounds : Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            // Nothing of the person's to keep: no place was read from this library and they never moved the window, so
            // this is the default size worked out from the screen. Writing it beside a library that has just moved puts
            // a default where their own file used to be.
            new Dastur.Core.Store.WindowPlacement
            {
                X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height, Maximized = maximized,
            }.Remember(_library.Root, _placementLoaded, _placementTouched);
        }
        catch
        {
            // Nothing about closing should fail because the window could not remember itself.
        }
    }

    /// <summary>Runs a skill from the command line and returns everything it said, for a check that reads the sentence.</summary>
    private static string RunCliAndRead(string cli, string skillId, string libraryRoot)
    {
        var process = StartRun(cli, skillId, libraryRoot);
        if (process is null) return "";
        var said = (process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd()).Trim();
        process.WaitForExit(60_000);
        return said;
    }

    /// <summary>Starts a command-line run of a skill with its output captured, for a check that needs two at once.</summary>
    private static System.Diagnostics.Process? StartRun(string cli, string skillId, string? libraryRoot = null)
    {
        if (!File.Exists(cli)) return null;
        var start = new System.Diagnostics.ProcessStartInfo(cli)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add(skillId);
        if (libraryRoot is not null)
        {
            start.ArgumentList.Add("--library");
            start.ArgumentList.Add(libraryRoot);
        }
        return System.Diagnostics.Process.Start(start);
    }

    /// <summary>
    /// The same flattening as <see cref="Trim"/>, for text that did not come from the page. A control's value is already
    /// a string, and putting it through the page's JSON reader would take a pair of quotes off a note that happened to be
    /// quoted - the read-back is the one fact that has to arrive as it is.
    /// </summary>
    private static string Flatten(string? text, int max)
    {
        var flat = (text ?? "").Replace("\r", " ").Replace("\n", " ");
        return flat.Length > max ? flat[..max] : flat;
    }

    private static string Trim(string jsonQuoted, int max)
    {
        // ExecuteScriptAsync hands back a JSON string literal; the text is what a person would read.
        var text = jsonQuoted;
        try { text = JsonSerializer.Deserialize<string>(jsonQuoted) ?? ""; } catch { }
        text = text.Replace("\r", " ").Replace("\n", " ");
        return text.Length > max ? text[..max] : text;
    }

    /// <summary>
    /// Opens the tray menu and photographs it. A tray whose words are tested and whose look has never been seen is a
    /// tray that can be right in strings and wrong in layout; this is one attempt at looking, and if the menu will not
    /// open on a headless runner it says so rather than pretending.
    /// </summary>
    private async Task ProveTrayAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        try
        {
            var menu = _trayMenu;
            if (menu is null)
            {
                report["shown"] = false;
                report["error"] = "the app has no tray menu";
            }
            else
            {
                var screen = System.Windows.Forms.Screen.PrimaryScreen?.Bounds ?? new System.Drawing.Rectangle(0, 0, 1024, 768);
                menu.Show(new System.Drawing.Point(screen.Left + 200, screen.Top + 200));
                await Task.Delay(900);
                var bounds = menu.Bounds;
                report["shown"] = menu.Visible;
                report["items"] = menu.Items.Cast<System.Windows.Forms.ToolStripItem>()
                    .Select(i => i.Text ?? "-").ToArray();
                report["width"] = bounds.Width;
                report["height"] = bounds.Height;
                if (bounds.Width > 0 && bounds.Height > 0)
                {
                    using var bmp = new System.Drawing.Bitmap(bounds.Width, bounds.Height);
                    using (var g = System.Drawing.Graphics.FromImage(bmp))
                        g.CopyFromScreen(bounds.Location, System.Drawing.Point.Empty, bounds.Size);
                    var dir = Path.GetDirectoryName(Path.GetFullPath(path));
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                menu.Close();
            }
        }
        catch (Exception ex)
        {
            report["shown"] = false;
            report["error"] = ex.Message;
        }

        try { File.WriteAllText(path + ".json", JsonSerializer.Serialize(report)); } catch { }

        // The app ends itself afterwards: a second Dastur left running holds its own .exe, and the uninstaller at the
        // end of the job cannot take away a file that is in use. That is what a check with no exit plan costs. It has
        // to be Quit() and not Close(): closing the window only hides it to the tray, so this proof used to leave a
        // process behind exactly as the comment said it must not.
        try { BeginInvoke(new Action(Quit)); } catch { }
    }

    /// <summary>
    /// Says the page has drawn, and how many cards are on it, only once the page says so itself. The number is the
    /// count it rendered, never a placeholder: a report that says "shown" with -1 cards is a report a check can pass
    /// on while the window is empty.
    /// </summary>
    private async Task ProveShownAsync(string path)
    {
        var report = new Dictionary<string, object?>();
        // The timetable pass runs beside the window opening; a report written before it finishes would say nothing about
        // it and a check would read that as nothing having happened.
        if (_timetableWork is not null) await Task.WhenAny(_timetableWork, Task.Delay(20_000));
        // A window that is a message is sized to the message, and that is a number a check can hold.
        report["windowWidth"] = Width;
        report["windowHeight"] = Height;
        // The two facts the sentence about a moved library rests on, so a check that sees no sentence can say which of
        // them was not true rather than only that the sentence was missing.
        report["settingsFileExists"] = File.Exists(Dastur.Core.Store.ModelSettings.PathFor(_library.Root));
        report["lastLibrary"] = Dastur.Core.Store.LastLibrary.Read() ?? "";

        // A folder that is not there: the same report shape the check reads, plus what the page itself says.
        if (_missingRoot is not null)
        {
            report["libraryMissing"] = true;
            report["path"] = _missingRoot;
            report["created"] = Directory.Exists(_missingRoot);
            try
            {
                var stateNow = _bridge.State();
                report["bridgeFlag"] = _bridge.LibraryMissing;
                report["stateHead"] = Trim(stateNow, 260);
                report["stateSaysLibraryMissing"] = stateNow.Contains("\"libraryMissing\":true");
                report["appHidden"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "String(!!(document.querySelector('.app')||{}).hidden)"), 10);
                report["pageErrors"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "((window.__pageErrors||[]).join(' | '))"), 400);
                report["libraryMissingShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('goneLine')||{}).textContent||''"), 200);
                report["libraryMissingPathShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('gonePath')||{}).textContent||''"), 300);
                report["libraryMissingClose"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "String(!!document.getElementById('goneClose'))"), 10);
                report["libraryMissingSub"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(document.getElementById('goneSub')||{}).textContent||''"), 400);
                // The sentences the window's own table holds for that view, read from the window: the view is the first
                // thing a person sees when their folder is gone, and it was English in every language.
                report["tableGoneTitle"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(typeof t === 'function' ? (t()['goneTitle'] || '') : '')"), 240);
                report["tableGoneSub"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(typeof t === 'function' ? (t()['goneSub'] || '') : '')"), 400);
            }
            catch (Exception ex)
            {
                report["libraryMissingShown"] = "unreadable: " + ex.Message;
            }
        }

        // What the page says about this library, read from the page: the sentence has to be on screen, not only in the
        // state the app handed over.
        report["libraryNote"] = _bridge.LibraryNote;
        try
        {
            report["libraryNoteShown"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('libraryNote')||{}).textContent||''"), 400);
            report["libraryNoteHidden"] = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String((document.getElementById('libraryNote')||{}).hidden)"), 10);
        }
        catch (Exception ex)
        {
            report["libraryNoteShown"] = "unreadable: " + ex.Message;
        }
        report["askNoModelTaught"] = _askNoModelTaught;
        report["askNoModelName"] = _askNoModelName;
        report["startupAction"] = _startupAction;
        report["startupLinkOn"] = StartupLink.IsOn();
        report["startupChosen"] = Dastur.Core.Store.StartupChoice.Read() is { } on ? (on ? "on" : "off") : "none";
        report["scheduleNext"] = _scheduleNext.ToDictionary(kv => kv.Key, kv => kv.Value);
        report["missedExamined"] = _missedExamined;
        report["missedFound"] = _missedFound.ToArray();
        report["missedSaid"] = _missedSaid.ToArray();
        report["missedUnreadable"] = _missedUnreadable.ToArray();
        report["missedHeldForReview"] = _missedHeldForReview;
        lock (_timetableNotes)
        {
            report["timetablesExamined"] = _timetableExamined;
            report["timetablesPutBack"] = _timetablePutBack.ToArray();
            report["timetableProblems"] = _timetableProblems.ToArray();
        }
        try
        {
            var drawn = await WaitForPage("document.body.dataset.drawn",
                v => int.TryParse(Trim(v, 20), out _), 20_000);
            if (drawn < 0)
            {
                report["shown"] = false;
                report["error"] = "the page never said it had drawn, so a picture of it would prove nothing";
            }
            else
            {
                var count = await _web.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('.card').length");
                if (int.TryParse(count, out var cards)) CardCount = cards;
                report["shown"] = true;
                report["cards"] = CardCount ?? -1;
                report["drawnMs"] = drawn;
                report["view"] = ViewCaptured;
            }
        }
        catch (Exception ex)
        {
            report["shown"] = false;
            report["error"] = ex.Message;
        }

        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path + ".json", System.Text.Json.JsonSerializer.Serialize(report));
        }
        catch
        {
            // Nothing about the app should fail because it could not write its own report.
        }
    }

    private async Task CaptureAsync(string path)
    {
        try
        {
            // A picture of a view that has not been opened is a picture of the shelf. The view is opened first, and
            // waited for, because a picture of a page mid-switch proves nothing about either screen.
            if (!string.IsNullOrWhiteSpace(_viewTo))
            {
                Post(new { type = "view", view = _viewTo });
                var shown = _viewTo switch
                {
                    "ask" => "document.getElementById('askview')",
                    "activity" => "document.getElementById('activityview')",
                    _ => "document.querySelector('main.main')",
                };
                // Named before the wait: a capture that fails still says which view it was meant to be, instead of
                // reporting an empty name and sending the next person looking at the wrong thing.
                ViewCaptured = _viewTo!;
                await WaitUntil(async () => Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const el = " + shown + "; return el && el.hidden === false ? 'shown' : ''; })()"), 10) == "shown",
                    10_000);
            }

            var count = await _web.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('.card').length");
            if (int.TryParse(count, out var cards)) CardCount = cards;

            // A label that does not fit is a label a person cannot read, and a picture half-hides it. Measured, not
            // eyeballed: each rail label's own width against the width it was given, and whether it wrapped inside a
            // row that is one line high.
            // The panel has to be about the card that is chosen. Two names that disagree is the window contradicting
            // itself on its first screen, and it is the first thing a person sees.
            // What the page threw while drawing, in its own words. A window whose script threw once draws a column of
            // nothing and looks like a layout choice; the panel was blank for four commits exactly that way.
            PageErrors = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const e = window.__pageErrors || []; return e.length ? e.join(' | ') : 'none'; })()"), 400);

            // The instrument is only worth having if it catches something, so one error is dispatched and taken back
            // out: an empty list that would be empty whatever happened proves nothing.
            PageErrorProbe = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const before = (window.__pageErrors || []).length;" +
                " window.dispatchEvent(new ErrorEvent('error', { message: 'a fault written on purpose', filename: 'probe', lineno: 1 }));" +
                " const caught = (window.__pageErrors || []).length > before;" +
                " if (window.__pageErrors) window.__pageErrors.length = before;" +
                " return caught ? 'caught' : 'missed'; })()"), 20);

            // Nothing may be wider than the view. The layout audit measures words against their own boxes, and a word
            // inside something that scrolls answers to the scroll host - so a schedule held on one line could be cut
            // off at the card's edge, and the card could push a scrollbar under the shelf, with the audit saying clean
            // because nothing was out of place. This asks the other question: is anything out of view.
            // One measurement, used twice: once on the window, and once on a card made too wide on purpose. It used to be
            // two scripts, and the copy used for the probe measured the page and the cards' own scroll widths - neither of
            // which grows when the thing that overflows is a child of a card inside the scrolling column. The probe then
            // said 'missed' about the very fault the measurement exists for, which is the probe doing its job.
            const string fitsMeasure =
                " (() => {" +
                " const vw = document.documentElement.clientWidth;" +
                " const label = (el) => el.id ? '#' + el.id :" +
                "  (typeof el.className === 'string' && el.className.trim() ? '.' + el.className.trim().split(/\\s+/).join('.') : el.tagName.toLowerCase());" +
                " const bad = [];" +
                " for (const el of Array.from(document.body.querySelectorAll('*'))) {" +
                "  const r = el.getBoundingClientRect(); if (r.width <= 0 || r.height <= 0) continue;" +
                "  if (r.right > vw + 1) { bad.push('past the edge of the window: ' + label(el) + ' by ' + Math.round(r.right - vw) + 'px'); continue; }" +
                // The other direction. In a mirrored window an element that is too wide starts at the right and runs off
                // the left, so a measurement that only looked at the right edge said "fits" about the very fault it is
                // for: the Arabic running window caught a 2000px probe as "fits" and nothing failed.
                "  if (r.left < -1) { bad.push('past the left edge of the window: ' + label(el) + ' by ' + Math.round(-r.left) + 'px'); continue; }" +
                "  const pos = getComputedStyle(el).position; if (pos === 'absolute' || pos === 'fixed') continue;" +
                "  const p = el.parentElement; if (!p) continue;" +
                "  const pr = p.getBoundingClientRect(); if (pr.width <= 0) continue;" +
                "  const pcs = getComputedStyle(p);" +
                "  const pad = (parseFloat(pcs.paddingRight) || 0) + (parseFloat(pcs.borderRightWidth) || 0);" +
                "  const padLeft = (parseFloat(pcs.paddingLeft) || 0) + (parseFloat(pcs.borderLeftWidth) || 0);" +
                "  if (r.right > pr.right - pad + 1) bad.push('past the edge of ' + label(p) + ': ' + label(el) + ' by ' + Math.round(r.right - (pr.right - pad)) + 'px');" +
                "  else if (r.left < pr.left + padLeft - 1) bad.push('past the left edge of ' + label(p) + ': ' + label(el) + ' by ' + Math.round((pr.left + padLeft) - r.left) + 'px');" +
                " }" +
                " return bad.length ? 'wider: ' + bad.slice(0, 3).join(' | ') : 'fits'; })()";
            ViewFits = Trim(await _web.CoreWebView2.ExecuteScriptAsync(fitsMeasure), 160);

            // And the measurement is shown something too wide before it is trusted: an element wider than the window is
            // put into the page for the length of one script and taken away again. It used to widen a card's schedule,
            // which borrowed the page's state - with a run in flight the card was not painted, so there was nothing to
            // widen and the probe answered 'missed'. A probe that cannot fail for the right reason cannot pass either.
            ViewFitsProbe = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                " (() => { const host = document.querySelector('.main') || document.body;" +
                " const probe = document.createElement('div');" +
                " probe.id = 'view-fits-probe'; probe.style.cssText = 'width:2000px;height:8px';" +
                " host.appendChild(probe);" +
                " const seen = " + fitsMeasure.Trim() + ";" +
                " probe.remove();" +
                " return seen === 'fits' ? 'missed: the page said it fits with a 2000px element in it' : 'caught'; })()"), 90);

            PanelAgreesWithCard = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const c = document.querySelector('.card.sel h3');" +
                " const p = document.getElementById('panelTitle');" +
                " if (!p) return 'no panel';" +
                " return (c ? c.innerText.trim() : 'no card chosen') + '|' + p.innerText.trim(); })()"), 200);

            HeaderActionsEndPx = Trim(await _web.CoreWebView2.ExecuteScriptAsync(HeaderActionsEnd), 10);

            RailAudit = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const rail = document.querySelector('.rail');" +
                " const items = Array.from(document.querySelectorAll('.rail .nav'));" +
                " const parts = items.map((it) => { const s = it.querySelector('span'); if (!s) return 'no-label';" +
                " const cs = getComputedStyle(s);" +
                " return s.innerText.trim() + ' w' + s.scrollWidth + '/' + s.clientWidth +" +
                " ' h' + s.scrollHeight + '/' + s.clientHeight +" +
                " ' row' + Math.round(it.getBoundingClientRect().height) + ' ' + cs.overflow + '/' + cs.textOverflow; });" +
                " return 'rail ' + (rail ? Math.round(rail.getBoundingClientRect().width) : -1) + 'px: ' + parts.join(' | '); })()"), 400);

            // The switch names the language it switches to, not the one you are in: a button that reads the current
            // language is the one control people get stuck on. Read in both modes so the rule is checked, not assumed.
            LangButton = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('lang')||{}).innerText || ''"), 40);

            // The rule is that the language decides: Arabic mode says اسأل and دستور, English mode says Ask and Dastur, and
            // no surface may say one while another says the other. That is enforced here rather than trusted: every
            // Arabic string the window can show is called with sample arguments and read for the Latin spelling, so a
            // ninth string added later cannot land in the wrong form without this failing.
            // What the panel actually says, in the language the window is in. The strings table can be all Arabic while
            // the sentences the engine builds are English - which is exactly what a fresh Arabic install showed: a card
            // named "notepad note" with "open notepad", type into "Text Editor", and ProcessRunning("notepad") under it,
            // in the middle of Arabic. So this reads the lines on the screen, not the table.
            StepSentences = Trim(await _web.CoreWebView2.ExecuteScriptAsync("String(stepSentencesToken())"), 240);

            // The panel's own lines: the note under a step and the "what it found" line. Those two were the last English
            // in the Arabic window - the engine glued "in" and "at" into the found line and sent the note as a sentence,
            // while the Arabic for both sat in the table unused. This reads the rendered lines.
            // Only an Arabic window can leak English into those lines: the English table's own glue is " in " and " at ",
            // which is right there. And the token counts the lines it looked at, because a quiet window has no run to
            // have found anything in - "ok:0" is a measurement of nothing, which is how this check passed the first time
            // it ran.
            PanelEnglish = _lang == "ar"
                ? Trim(await _web.CoreWebView2.ExecuteScriptAsync("String(panelEnglishToken())"), 240)
                : "not-arabic";

            // How many decision lines the panel actually has, and the first one's own words. The token's second number
            // comes from the page; this reads the same lines from here, so a report can say what the screen said in the
            // words it said it in, and a count of zero is visible as a count rather than as a token that looks green.
            // Every string the page asked for while drawing this screen, and every one the table did not have. A
            // computed lookup falls back to the raw token, so a missing entry is an English word or "undefined" in an
            // Arabic window with nothing anywhere saying so - the same fault as an option the help never names.
            StringsAuditProbe = Trim(await _web.CoreWebView2.ExecuteScriptAsync("String(stringsAuditProbe())"), 20);
            StringsAudit = Trim(await _web.CoreWebView2.ExecuteScriptAsync("String(stringsAuditToken())"), 300);
            // Every sentence the table builds from values, rendered with something in every place a value goes: a
            // template that names a field it was not given prints "undefined" or leaves a gap, and that gap is what
            // reached a screen in Arabic as "أقرب ما وُجد  بدرجة".
            TemplateAudit = Trim(await _web.CoreWebView2.ExecuteScriptAsync("String(templateAuditToken())"), 300);
            TemplateAuditProbe = Trim(await _web.CoreWebView2.ExecuteScriptAsync("String(templateAuditProbe())"), 20);

            DecisionLines = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('.panel .decision .says').length)"), 10);
            DecisionLineSays = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const l = document.querySelector('.panel .decision .says');" +
                " return l ? l.innerText.replace(/\\s+/g,' ').trim() : 'no decision line'; })()"), 200);
            // Every decision line as the page drew it, markup and all, so a check can see which words were marked as the
            // target's and which were not - the rule name and the sentence under it are both ours and must be Arabic.
            DecisionMarkup = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const items = [...document.querySelectorAll('.panel .decision')];" +
                " return items.map((li) => { const s = li.querySelector('.says'); const small = li.querySelector('small');" +
                "   return ((s ? s.innerHTML : '') + ' ' + (small ? small.innerHTML : '')).replace(/\\s+/g, ' ').trim(); })" +
                " .join(' ||| '); })()"), 900);

            LatinInArabic = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const bad = []; const ar = strings.ar;" +
                " for (const k of Object.keys(ar)) {" +
                "  let v; try { v = typeof ar[k] === 'function' ? ar[k]('X', 1, 'Y') : ar[k]; } catch { v = ''; }" +
                "  if (typeof v !== 'string') continue;" +
                "  if (/\\bAsk\\b|Dastur/.test(v)) bad.push(k + ': ' + v.slice(0, 60)); }" +
                " return bad.length ? bad.join(' | ') : 'none'; })()"), 300);

            // The next slot on the shelf, drawn as an invitation rather than left as a void: a shelf with one skill on it
            // was a card and then nothing, which reads as a page that failed to load. And the invitation must not be
            // counted as a skill, or every count of cards in this proof would be wrong by one.
            AddTile = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const a = document.getElementById('addSkill');" +
                " return a ? a.innerText.replace(/\\s+/g, ' ').trim() + ' / ' + a.tagName.toLowerCase() : 'no invitation'; })()"), 160);
            AddTileCards = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "String(document.querySelectorAll('.card').length)"), 10);

            // What the window says for one, two, three and eleven. Arabic counts in bands and one and two are said
            // without a numeral, and a count is the string a person reads most often on a shelf: "1 خطوات" is wrong in
            // a way that is invisible to anyone who does not read Arabic, so the window says its own counts here and
            // the check reads them in both languages.
            Bands = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(() => { const f = t(); return [1, 2, 3, 11].map((n) => n + ':' + f.steps(n) + '|' + f.assertions(n)).join(' ; '); })()"), 300);
            ShelfSub = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                "(document.getElementById('sub')||{}).innerText || ''"), 60);

            // The two faults a picture keeps showing and the code never does: words wider than the box that holds them,
            // and a mark that is not on the line of the words it belongs to. This is the general form of every layout
            // defect found today by squinting at a screenshot - the clipped reason, the dot between two lines, the
            // header buttons adrift - and it runs in both languages, because a mirrored window fails differently.
            //
            // The reading and its probe happen inside one script: the page redraws itself from the app's state between
            // two round trips, so a false state made in one call is gone before the next one reads it.
            // Waited for, not sampled: the audit of a page that has not been laid out yet is an audit of nothing, and
            // it reads as "clean". The Arabic window applies its language after the page loads, so this is not a
            // hypothetical race - it is the one that made the Arabic leg report nothing to find.
            // The condition answers with a word, not a number to parse: a height of 523.5 parses as no height at all,
            // and a gate that fails on the parse reads exactly like a window that never laid out. The bound is generous
            // because a second copy of the app starts a fresh WebView2, and a cold one on a loaded runner can take a
            // while to have a page at all; and when it does run out, the sentence carries what the page actually was, so
            // the next person is not left to guess between a slow start, a blank page and a bad selector.
            try
            {
                await WaitForPageTo("layoutAudit",
                    "(() => { const b = document.body;" +
                    " return (document.readyState === 'complete' && b && b.offsetHeight > 0) ? 'laid-out' : 'not-yet'; })()",
                    v => v.Contains("laid-out", StringComparison.Ordinal), 45_000, 0,
                    "the window never laid out a page, so there was nothing to measure");
            }
            catch (InvalidOperationException)
            {
                var why = Trim(await _web.CoreWebView2.ExecuteScriptAsync(
                    "(() => { const m = document.querySelector('main.main');" +
                    " const vs = ['#grid', '#activityview', '#askview'].map((s) => {" +
                    "  const e = document.querySelector(s); return s + ':' + (e ? Math.round(e.offsetHeight) : 'missing'); });" +
                    " return 'readyState ' + document.readyState + ', main ' + (m ? Math.round(m.offsetHeight) : 'missing') +" +
                    "  ', ' + vs.join(' ') + ', body ' + document.body.offsetHeight; })()"), 300);
                throw new InvalidOperationException(
                    "the window never laid out a page, so there was nothing to measure: " + why);
            }
            var audit = await _web.CoreWebView2.ExecuteScriptAsync(LayoutAuditScript);
            try
            {
                var doc = JsonDocument.Parse(Trim(audit, 4000));
                LayoutAudit = Join(doc.RootElement.GetProperty("clean"));
                LayoutAuditProbe = Join(doc.RootElement.GetProperty("probe"));
                LayoutAuditRestored = Join(doc.RootElement.GetProperty("restored"));
                LayoutAuditLooked = doc.RootElement.TryGetProperty("looked", out var looked)
                    ? looked.GetString() ?? "" : "";
                LayoutAuditSeen = doc.RootElement.TryGetProperty("seen", out var seen) && seen.TryGetInt32(out var boxes)
                    ? boxes.ToString() : "";
                LayoutAuditProbeSeen = doc.RootElement.TryGetProperty("probeSeen", out var probeSeen) && probeSeen.TryGetInt32(out var probed)
                    ? probed.ToString() : "";
                LayoutAuditOldHead = doc.RootElement.TryGetProperty("oldHead", out var oldHead)
                    ? Join(oldHead) : "";
                LayoutAuditRestoredHead = doc.RootElement.TryGetProperty("restoredHead", out var restoredHead)
                    ? Join(restoredHead) : "";
            }
            catch (Exception ex)
            {
                LayoutAudit = "the audit could not be read: " + ex.Message;
                LayoutAuditProbe = "";
                LayoutAuditRestored = "";
            }

            using var stream = new MemoryStream();
            await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
            var dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, stream.ToArray());
            Captured?.Invoke(path);
        }
        catch (Exception ex)
        {
            File.WriteAllText(path + ".error.txt", ex.ToString());
            Captured?.Invoke(path + ".error.txt");
        }
    }

    /// <summary>
    /// Re-reads the shelf and the history, and tells the person about anything that failed while they were not looking.
    /// Called when the files change and on the slow timer, so the window is right whether or not the change came from
    /// this window.
    /// </summary>
    /// <summary>Writes the first skill for this machine's Notepad, if the shelf is empty. Says nothing when it does
    /// not write one, which is every launch after the first.</summary>
    private async Task SeedIfEmptyAsync()
    {
        try
        {
            if (_library.List().Count > 0) return;
            var (wrote, said) = await Task.Run(() => SampleSeeder.Seed(_library, budget: TimeSpan.FromSeconds(12), language: _lang));
            if (wrote) _seeded = said;
        }
        catch
        {
            // A sample that could not be written is not a reason to fail to start: the shelf's own empty state says
            // what to do next.
        }
    }

    /// <summary>
    /// The program's own icon for the tray, taken from the file that ships beside it, and the generic Windows one only
    /// when that file is missing - a tray with no icon is a program a person cannot find.
    /// </summary>
    private static (System.Drawing.Icon Icon, string Source) AppIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "dastur.ico");
            if (File.Exists(path)) return (new System.Drawing.Icon(path), "file");
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var associated = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                if (associated is not null) return (associated, "exe");
            }
        }
        catch
        {
            // A bad icon file is not a reason to start without a tray.
        }
        return (System.Drawing.SystemIcons.Application, "generic");
    }

    /// <summary>Where the tray icon came from: the icon file beside the program, the program's own icon, or Windows'.
    /// Read by the installed check, because a tray with a generic icon is a program a person cannot pick out.</summary>
    public string TrayIconSource { get; private set; } = "generic";

    /// <summary>Which view the picture was taken of, so the report and the picture agree.</summary>
    public string ViewCaptured { get; private set; } = "skills";

    /// <summary>The chosen card's name and the panel's name, side by side: they have to be the same.</summary>
    public string PanelAgreesWithCard { get; private set; } = "";

    /// <summary>Whether anything on the shelf is wider than the view, or "wider: ...". Read by the installer check.</summary>
    public string ViewFits { get; private set; } = "";

    /// <summary>Whether that measurement caught a card made too wide on purpose: "caught" or "missed".</summary>
    public string ViewFitsProbe { get; private set; } = "";

    /// <summary>What the page threw while drawing, or "none". Read so a blank screen can say why it is blank.</summary>
    public string PageErrors { get; private set; } = "";

    /// <summary>Whether the page-error instrument caught an error written on purpose: "caught" or "missed".</summary>
    public string PageErrorProbe { get; private set; } = "";

    /// <summary>How far the header's buttons sit from the end of the header's row, in px: "0" when they end where it does.</summary>
    public string HeaderActionsEndPx { get; private set; } = "";

    /// <summary>What the rail's labels measure at the size the window was photographed at.</summary>
    public string RailAudit { get; private set; } = "";

    /// <summary>Words wider or taller than the box holding them, and marks off the line of their words: "clean" or a list.</summary>
    public string LayoutAudit { get; private set; } = "";

    /// <summary>What the language switch says in this window's language.</summary>
    public string LangButton { get; private set; } = "";

    /// <summary>Arabic strings that spell a name in Latin letters, which the language rule forbids: "none" or a list.</summary>
    public string LatinInArabic { get; private set; } = "";

    /// <summary>Whether the panel's note and found lines are in the window's language: "ok:&lt;n&gt;" or "bad:&lt;n&gt;:&lt;first&gt;".</summary>
    public string PanelEnglish { get; private set; } = "";

    /// <summary>How many decision lines the panel has, and the first one's words: a count of zero is a read of nothing.</summary>
    public string DecisionLines { get; private set; } = "";
    public string DecisionMarkup { get; private set; } = "";

    /// <summary>What the page asked its strings table for, and what it did not find: "ok:&lt;asked&gt;" or "bad:...".</summary>
    public string StringsAudit { get; private set; } = "";

    /// <summary>Every sentence the table builds from values, and whether each one rendered whole.</summary>
    public string TemplateAudit { get; private set; } = "";
    public string TemplateAuditProbe { get; private set; } = "";

    /// <summary>"caught" when the audit noticed a string asked for on purpose that no table has.</summary>
    public string StringsAuditProbe { get; private set; } = "";
    public string DecisionLineSays { get; private set; } = "";

    /// <summary>What the finished run left on the shelf and in the panel, when the picture is taken after a run.</summary>
    public string PanelRunSaid { get; private set; } = "";

    /// <summary>
    /// What the panel says about a run that was refused, read off the page: the line above the verdict, in the window's
    /// own words. Empty when the page drew nothing, which is the failure this leg exists to catch.
    /// </summary>
    public bool PanelRefusedShown { get; private set; }

    public string PanelRefusedSaid { get; private set; } = "";
    public int PanelRunWaitMs { get; private set; } = -1;
    public string PanelChosen { get; private set; } = "";
    public string PanelLinesBeforeRun { get; private set; } = "";

    /// <summary>How the run this check started ended, from the history: a failed run leaves no decision line either.</summary>
    public string PanelRunStatus { get; private set; } = "";

    /// <summary>The skill id the panel waited for, and when the wait began and ended.</summary>
    public string PanelWaitSkillId { get; private set; } = "";
    public string PanelWaitBegan { get; private set; } = "";
    public string PanelWaitEnded { get; private set; } = "";

    /// <summary>
    /// Whether the wait for the run's record came back at all, and whether it came back because it ran out of time. A
    /// report that gives up while both are false is a report about a wait that never returned - not about a run that
    /// never finished, which is what it looked like.
    /// </summary>
    public bool PanelWaitReturned { get; private set; }
    public bool PanelWaitExpired { get; private set; }
    /// <summary>How many times the wait for the record looked, so a wait that never looked is not read as a run that
    /// never wrote.</summary>
    public int PanelWaitPolls { get; private set; }
    /// <summary>What went wrong when the wait could not read the history at all - its own ending, not an expiry.</summary>
    public string PanelWaitError { get; private set; } = "";
    /// <summary>The wait's ending in one sentence, so a give-up report names it rather than leaving three flags.</summary>
    public string PanelWaitSaid { get; private set; } = "";

    /// <summary>
    /// The wait's own account of how it ended, as JSON fields, for every report this window writes - not only the one
    /// it writes when it gives up. The five markers were written by the give-up path alone, so a run that waited and
    /// found its record said nothing about the wait at all: the ending that matters most on a green run was the one
    /// nobody could read. Empty until the wait has run, so a capture that never waited carries no fields rather than
    /// fields that say zero.
    /// </summary>
    public string PanelWaitFields() => PanelWaitBegan.Length == 0 ? "" :
        ",\"panelWaitSkillId\":" + JsonSerializer.Serialize(PanelWaitSkillId) +
        ",\"panelWaitBegan\":" + JsonSerializer.Serialize(PanelWaitBegan) +
        ",\"panelWaitEnded\":" + JsonSerializer.Serialize(PanelWaitEnded) +
        ",\"panelWaitReturned\":" + (PanelWaitReturned ? "true" : "false") +
        ",\"panelWaitExpired\":" + (PanelWaitExpired ? "true" : "false") +
        ",\"panelWaitPolls\":" + PanelWaitPolls +
        ",\"panelWaitError\":" + JsonSerializer.Serialize(PanelWaitError) +
        ",\"panelWaitSaid\":" + JsonSerializer.Serialize(PanelWaitSaid);

    /// <summary>
    /// What the history holds at the moment the check gives up: the ids it has a file for, and why it could not be
    /// read. The candidate cause "the record was written under another id" is answered by this line rather than by an
    /// argument, and the same is true of the file simply not being there.
    /// </summary>
    public string HistoryIds
    {
        get
        {
            try
            {
                var history = Path.Combine(_library.Root, "history");
                if (!Directory.Exists(history)) return "there is no history folder at " + history;
                var ids = Directory.GetFiles(history, "*.jsonl").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToList();
                return ids.Count == 0 ? "the history folder holds no runs" : string.Join(", ", ids);
            }
            catch (Exception ex)
            {
                return "the history folder could not be read: " + ex.Message;
            }
        }
    }

    /// <summary>
    /// The last thing a run said about itself, for the proof that waits for a run to end. A wait that times out with only
    /// "waiting for the run's record" cannot tell a run that was refused because another was going from a run stuck
    /// inside a step, and those need different answers: the first never started, the second is somewhere on the screen.
    /// </summary>
    public string LastRunEvent { get; private set; } = "";

    /// <summary>
    /// The runs that were asked for and did not happen, by skill id: a refusal leaves no record in the history, so
    /// without this the panel shows the run before it. Cleared when that skill does run.
    /// </summary>
    private readonly Dictionary<string, (string At, string Reason)> _refused = new();

    /// <summary>
    /// How far the panel-after-a-run capture got before it gave up. The give-up record used to say only that the run and
    /// the panel never arrived, which cannot be told apart from a slow machine, an occluded window, or a run that never
    /// started - so the step it reached is written down as it reaches it.
    /// </summary>
    public string CaptureStage { get; private set; } = "not started";

    /// <summary>How long the window's data took to build the last time the page asked for it, in milliseconds.</summary>
    public int LastStateMs { get; private set; }

    /// <summary>Whether the step and assertion lines on screen are in the window's language. See the measurement.</summary>
    public string StepSentences { get; private set; } = "";

    /// <summary>What the next slot on the shelf says, and whether it was counted as a skill.</summary>
    public string AddTile { get; private set; } = "";

    /// <summary>How many cards the shelf says it has while the invitation is showing.</summary>
    public string AddTileCards { get; private set; } = "";

    /// <summary>The counts the window says for one, two, three and eleven things, in its own language.</summary>
    public string Bands { get; private set; } = "";

    /// <summary>What the shelf says it is holding, which is the count a person reads first.</summary>
    public string ShelfSub { get; private set; } = "";

    /// <summary>The same reading with two faults put into the page on purpose, to show the audit can see them.</summary>
    public string LayoutAuditProbe { get; private set; } = "";

    /// <summary>And the reading after those two were taken away again: a check that borrows the page has to give it back.</summary>
    public string LayoutAuditRestored { get; private set; } = "";

    /// <summary>How many views were on screen and where the probe went, so a red says why it saw nothing.</summary>
    public string LayoutAuditLooked { get; private set; } = "";

    /// <summary>How many boxes the audit actually measured. Zero is the number that means it was looking at nothing.</summary>
    public string LayoutAuditSeen { get; private set; } = "";

    /// <summary>And how many boxes of the fault it put in the page it measured.</summary>
    public string LayoutAuditProbeSeen { get; private set; } = "";

    /// <summary>The same audit on the panel head as it was before the fix, which it has to complain about.</summary>
    public string LayoutAuditOldHead { get; private set; } = "";

    /// <summary>And on the panel head put back, which it has to call clean.</summary>
    public string LayoutAuditRestoredHead { get; private set; } = "";

    private static string Join(JsonElement list)
    {
        var parts = new List<string>();
        foreach (var item in list.EnumerateArray()) parts.Add(item.GetString() ?? "");
        return parts.Count == 0 ? "clean" : string.Join("; ", parts);
    }

    /// <summary>
    /// One pass over the window for the faults a picture keeps showing and code never does. A mark is measured against
    /// the first line of the words beside it, taken from a range over the text nodes, because the words are often a bare
    /// text node rather than an element. Anything that clips on purpose is left alone: the shelf's thumbnails and a name
    /// that ends in an ellipsis are decisions, not faults.
    /// </summary>
    private const string LayoutAuditScript = "(() => {" +
        // Words inside something that scrolls belong to it, not to everything above it: the panel's body scrolls, so its
        // text legitimately sits below the window and counting it made the whole app look broken on the one screen where
        // the panel is busiest. A scroll host answers for its own content; the walk stops there.
        " const scrolls = (node, stop) => { let p = node.parentElement;" +
        "  while (p && p !== stop) { const cs = getComputedStyle(p);" +
        "   if (cs.overflowX !== 'visible' || cs.overflowY !== 'visible') return true; p = p.parentElement; }" +
        "  return false; };" +
        " const texts = (el) => { const out = [];" +
        "  const w = document.createTreeWalker(el, NodeFilter.SHOW_TEXT); let n;" +
        "  while ((n = w.nextNode())) { if (!n.nodeValue.trim()) continue; if (scrolls(n, el)) continue;" +
        "   const r = document.createRange(); r.selectNodeContents(n);" +
        "   Array.from(r.getClientRects()).forEach((b) => { if (b.width > 0 && b.height > 0) out.push(b); }); }" +
        "  return out; };" +
        " const name = (el) => { const id = el.id ? '#' + el.id : '';" +
        "  const cls = typeof el.className === 'string' && el.className.trim()" +
        "   ? '.' + el.className.trim().split(/\\s+/).join('.') : '';" +
        "  return (el.tagName.toLowerCase() + id + cls).slice(0, 48); };" +
        // The roots are given, so the same audit measures the whole window and, when a fault is put in the page, that
        // fault. What it looked at is counted, because an audit that measured nothing reports exactly what a clean
        // window reports - which is how this one spent an afternoon calling itself clean without looking at anything:
        // the shelf has no container of its own, so a list of three ids matched nothing on the screen a person sees.
        " const audit = (roots) => {" +
        "  const bad = []; let seen = 0;" +
        "  for (const root of roots) {" +
        "   if (!root || !root.offsetHeight) continue;" +
        // Words are measured against the box that holds them from the words themselves, not from scrollWidth: in a
        // right-to-left box the overflow goes the other way and scrollWidth reports nothing, which is the one direction
        // Arabic needs. An inline's box hugs its own words, so only the block-shaped boxes are measured.
        "   root.querySelectorAll('*').forEach((el) => {" +
        "    const cs = getComputedStyle(el);" +
        "    if (cs.position === 'absolute' || cs.position === 'fixed') return;" +
        "    if (cs.display === 'inline') return;" +
        "    if (cs.overflowX !== 'visible' || cs.overflowY !== 'visible') return;" +
        "    const t = texts(el); if (!t.length) return; seen++;" +
        "    const b = el.getBoundingClientRect();" +
        "    const left = Math.min(...t.map((r) => r.left)), right = Math.max(...t.map((r) => r.right));" +
        "    const top = Math.min(...t.map((r) => r.top)), bottom = Math.max(...t.map((r) => r.bottom));" +
        "    const outX = Math.max(b.left - left, right - b.right);" +
        "    const outY = Math.max(b.top - top, bottom - b.bottom);" +
        "    if (outX > 2) bad.push(name(el) + ' holds words ' + Math.round(outX) + ' px outside its box');" +
        "    else if (outY > 2) bad.push(name(el) + ' holds words ' + Math.round(outY) + ' px below its box'); });" +
        "   root.querySelectorAll('.dot, .tick').forEach((m) => {" +
        "    if (m.innerText.trim()) return; const host = m.parentElement; if (!host) return;" +
        "    const b = texts(host); if (!b.length) return; seen++;" +
        "    const c = m.getBoundingClientRect();" +
        "    const off = Math.abs((c.top + c.bottom) / 2 - (b[0].top + b[0].bottom) / 2);" +
        "    if (off > 4) bad.push(name(m) + ' is ' + Math.round(off) + ' px off the line of the words beside it'); }); }" +
        "  return { bad: bad, seen: seen }; };" +
        " const out = {};" +
        // The whole window: a hidden view's text has no rects, so it measures itself as nothing rather than as a fault.
        " const clean = audit([document.body]); out.clean = clean.bad; out.seen = clean.seen;" +
        // Two faults, put in on purpose: words that cannot fit their box, and a mark thirty pixels above its words.
        " const probe = document.createElement('div'); probe.id = 'audit-probe';" +
        " probe.innerHTML = \"<div id='audit-probe-wide' style='width:40px'>\" +" +
        "  \"<span style='white-space:nowrap'>a sentence that cannot fit in forty pixels</span></div>\" +" +
        // A block span, not an inline-block with a top margin: an inline-block shares the line's baseline, so the dot and
        // the words stayed on one line and the fault was not a fault. A block starts a line of its own, below the dot.
        "  \"<div style='width:120px'><span class='dot failed'></span>\" +" +
        "  \"<span style='display:block;margin-top:26px'>words</span></div>\";" +
        " document.body.appendChild(probe);" +
        " const p = audit([probe]); out.probe = p.bad; out.probeSeen = p.seen; probe.remove();" +
        " out.restored = audit([document.body]).bad;" +
        // And the layout the app actually had before the panel-head fix: the dot, the verdict and the reason as three
        // items of one flex row, which is what put the dot between two lines.
        " const head = document.getElementById('panelVerdict');" +
        " if (head) { const kept = head.innerHTML;" +
        "  head.style.display = 'flex'; head.style.alignItems = 'center'; head.style.gap = '8px';" +
        "  head.innerHTML = \"<span class='dot failed'></span>\" +" +
        "   \"<span>Failed in 5 ms \u00b7 2 assertions</span>\" +" +
        "   \"<div class='why'>the check wrote this failure to prove one reaches you, and this sentence is long\" +" +
        "   \" enough that it cannot sit on one line beside the verdict it belongs to</div>\";" +
        "  out.oldHead = audit([head]).bad;" +
        "  head.innerHTML = kept; head.removeAttribute('style'); out.restoredHead = audit([head]).bad; }" +
        " out.looked = 'body ' + document.body.offsetHeight + 'px, ' + clean.seen + ' boxes measured, probe ' + p.seen;" +
        " return JSON.stringify(out); })()";

    /// <summary>Which language the window was opened in, so a picture of it says which one it is.</summary>
    public string PageLanguage => _lang;

    private string _lang = "en";

    /// <summary>
    /// Turns "start with Windows" on or off, and rebuilds the menu so the tick tells the truth about what happened
    /// rather than about what was asked for.
    /// </summary>
    private void ToggleStartup()
    {
        var wanted = !StartupLink.IsOn();
        StartupLink.Set(wanted);
        // Written down, so a repair or an upgrade cannot put back what the person just turned off.
        try { Dastur.Core.Store.StartupChoice.Write(wanted); } catch { }
        RefreshTray();
    }

    /// <summary>
    /// Puts the Startup folder back in line with what the person chose. A choice never made is not invented: the
    /// installer's answer is written down as theirs and nothing is touched, which is what keeps an install that has it
    /// off from being flipped on by an update.
    /// </summary>
    private void KeepStartupAsChosen()
    {
        try
        {
            var chosen = Dastur.Core.Store.StartupChoice.Read();
            if (chosen is null)
            {
                Dastur.Core.Store.StartupChoice.Write(StartupLink.IsOn());
                _startupAction = "recorded";
                return;
            }

            switch (Dastur.Core.Store.StartupChoice.Decide(chosen, StartupLink.IsOn()))
            {
                case Dastur.Core.Store.StartupAction.TurnOn:
                    StartupLink.Set(true);
                    _startupAction = "turn-on";
                    break;
                case Dastur.Core.Store.StartupAction.TurnOff:
                    StartupLink.Set(false);
                    _startupAction = "turn-off";
                    break;
                default:
                    _startupAction = "leave";
                    break;
            }
        }
        catch (Exception ex)
        {
            _startupAction = "could not: " + ex.Message;
        }
    }

    /// <summary>Rebuilds the tray menu from the shelf. Cheap, and called whenever the shelf changes.</summary>
    private void RefreshTray()
    {
        try
        {
            var skills = _library.List();
            var old = _trayMenu;
            _trayMenu = TrayMenu.Build(
                skills,
                skill => _library.HotkeyFor(skill.Id),
                // Off the UI thread: a run drives another window and blocks while it waits, and a menu item that blocks
            // would freeze the window and hold the menu open for as long as the run takes.
            skill => _ = Task.Run(() => RunSkill(skill.Id, trigger: "tray")),
                () =>
                {
                    Show();
                    WindowState = FormWindowState.Normal;
                    Activate();
                },
                Quit, _lang == "ar", StartupLink.IsOn(), ToggleStartup);
            _tray.ContextMenuStrip = _trayMenu;
            old?.Dispose();
        }
        catch
        {
            // A shelf that cannot be read is the window's problem to report; the tray keeps the menu it had.
        }
    }

    private void RefreshFromDisk()
    {
        // The backstop also re-arms the watcher, so a folder that came back while nothing was watching is followed again
        // without waiting for the next change.
        EnsureWatcher();
        try
        {
            // A skill on a key or a schedule runs when nobody is watching, so a failure there is the one nobody would
            // ever notice: the shelf keeps showing the last thing that worked.
            TellAboutFailures();
            // The tray lists the skills, so it follows the shelf the same way the window does: a skill taught or kept
            // while the window is closed has to be in the menu without restarting the program.
            RefreshTray();

            // And the keys follow the disk too. A skill that arrives from outside the window - an import from an archive,
            // `dastur hotkey` in a terminal, a skill copied into the folder - showed its key on the card while nothing was
            // listening for it, so pressing it did nothing until the program was restarted. The shelf followed the disk
            // and the keys did not.
            if (HotkeyMap() != _hotkeysSeen)
            {
                RegisterHotkeys();
                Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
            }
            Post(new { type = "state", state = JsonDocument.Parse(_bridge.State()).RootElement });
        }
        catch
        {
            // The window is closing, or the page is not there yet: the next change or tick will do it.
        }
    }

    /// <summary>
    /// Makes sure the library folder is being watched, and stops watching it when it is not there. Called when the folder
    /// around it changes and when a watcher reports an error, because a watcher whose folder has gone never comes back on
    /// its own: it goes on watching something that no longer exists, silently, and the shelf stops following the disk.
    /// </summary>
    private void EnsureWatcher()
    {
        try
        {
            var root = Path.GetFullPath(_library.Root);
            if (!Directory.Exists(root))
            {
                _watch?.Dispose();
                _watch = null;
                return;
            }
            if (_watch is not null && _watch.EnableRaisingEvents) return;

            _watch?.Dispose();
            _watch = new FileSystemWatcher(root)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.DirectoryName,
            };
            _watch.Created += (_, _) => RefreshSoon();
            _watch.Changed += (_, _) => RefreshSoon();
            _watch.Deleted += (_, _) => RefreshSoon();
            _watch.Renamed += (_, _) => RefreshSoon();
            _watch.Error += (_, _) => LibraryMayHaveComeBack();
            _watch.EnableRaisingEvents = true;
        }
        catch
        {
            // A library on a path that cannot be watched is not a reason to refuse to open: the timer still runs.
        }
    }

    /// <summary>Something happened to the folder that holds the library: watch it again if it is back, and re-read.</summary>
    private void LibraryMayHaveComeBack()
    {
        EnsureWatcher();
        RefreshSoon();
    }

    /// <summary>One refresh per burst: a run writes several files, and the page does not need the state for each.</summary>
    private void RefreshSoon()
    {
        if (Interlocked.Exchange(ref _refreshQueued, 1) == 1) return;
        try
        {
            BeginInvoke(new Action(async () =>
            {
                await Task.Delay(250);
                Interlocked.Exchange(ref _refreshQueued, 0);
                RefreshFromDisk();
            }));
        }
        catch
        {
            Interlocked.Exchange(ref _refreshQueued, 0);
        }
    }

    private void Post(object payload) =>
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
}
