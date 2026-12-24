; Dastur's installer. One obvious .exe: double-click, Next, Next, done. Per user, so it never asks for an
; administrator password, and it puts a shortcut where a person expects to find it.
;
; Built by .github/workflows/installer.yml, which then installs it, launches the app, photographs it and uninstalls
; it again on a Windows runner. Nothing here is claimed to work until that run is green.

#define AppName "Dastur"
#define AppVersion "0.1.0"
#define AppPublisher "Bilal Meskine"
#define AppExe "Dastur.exe"

[Setup]
AppId={{6E1B6C3A-9F41-4E2C-9B4D-2C7E5B1A0D31}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=Dastur-Setup-{#AppVersion}
SetupIconFile=..\src\Dastur.App\dastur.ico
; The wizard carries the app's own panel: the cream, the green spine, the mark and the name, the same artwork the
; program draws. A first screen that looks like a different program is a first screen that says the app is a wrapper.
WizardImageFile=dastur-wizard.bmp
WizardSmallImageFile=dastur-wizard-small.bmp
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; The wizard opens in the language the machine is in when Inno has it, and offers the other otherwise.
ShowLanguageDialog=auto
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
MinVersion=10.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
; The window is bilingual, and the first thing a person meets is the installer: an Arabic-speaking person should not
; have to read English to put an Arabic program on their machine. The Arabic text is Inno's own translation, not
; something written here, so it is a real translation rather than a machine one.
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[CustomMessages]
; Inno's own Arabic covers the wizard's chrome, not the words this installer adds. These are the words it adds, in both
; languages, so an Arabic wizard has no English left in it. Written by me, not a native speaker: they are in the review
; table in docs/DESIGN.md like every other Arabic string in this project.
english.desktopicon=Create a desktop shortcut
arabic.desktopicon=أنشئ اختصاراً على سطح المكتب
english.shortcutgroup=Shortcuts:
arabic.shortcutgroup=الاختصارات:
english.startupicon=Start Dastur when Windows starts
arabic.startupicon=شغّل دستور عند بدء تشغيل ويندوز
english.startupgroup=Startup:
arabic.startupgroup=بدء التشغيل:
english.launch=Launch Dastur
arabic.launch=شغّل دستور

[Tasks]
Name: "desktopicon"; Description: "{cm:desktopicon}"; GroupDescription: "{cm:shortcutgroup}"; Flags: checkedonce
; A hotkey that stops working after a reboot is a hotkey a person cannot trust, and the tray is where a failure while
; they were not looking reaches them. So the app starts with Windows unless they say otherwise, and the box is on the
; wizard for anyone who would rather it did not.
Name: "startupicon"; Description: "{cm:startupicon}"; GroupDescription: "{cm:startupgroup}"; Flags: checkedonce

[Files]
Source: "..\publish\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\publish\cli\*"; DestDir: "{app}\cli"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon
Name: "{userstartup}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: startupicon

[Run]
; The first skill is written by the app on its first run, not here: an elevated setup with a hidden window is the
; wrong place to start a desktop program, and the app can write it as the person, in their own session. The command
; line still has "dastur sample" for anyone who wants it.
Filename: "{app}\{#AppExe}"; Description: "{cm:launch}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; A timetable is a task in Windows' own scheduler, and it points at this program. Removing the program without removing
; its tasks leaves Windows firing them at an .exe that is not there, every day, for ever - and by the time one of those
; failures is noticed nobody connects it to the program that was uninstalled months ago. The program takes its own tasks
; away, before its files go: the command line is installed beside it, and if it is not there the entry is skipped rather
; than showing a person an error they cannot do anything about. It asks for --all: every task in Dastur's own folder,
; including the ones whose skill was deleted by hand and which no index entry names - the debris a sweep driven by the
; index would leave in the one place a person is most entitled to expect none. The library keeps the timetables, so a
; reinstall puts them back.
Filename: "{app}\cli\dastur.exe"; Parameters: "tasks --prune --all"; Flags: runhidden skipifdoesntexist; StatusMsg: "Taking Dastur's timetables off Windows' scheduler..."

[UninstallDelete]
; The library and the history are the person's own work, so they are left alone unless they are inside {app}.
Type: filesandordirs; Name: "{app}"
