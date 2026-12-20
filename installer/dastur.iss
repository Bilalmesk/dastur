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
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
MinVersion=10.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: checkedonce

[Files]
Source: "..\publish\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\publish\cli\*"; DestDir: "{app}\cli"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; The first skill a person sees is written here, for the Notepad this machine actually has: Windows 11's Notepad calls
; its editor a Document with automation id 15, the classic one an Edit. It opens Notepad for a couple of seconds,
; reads what the editor is called, and closes it. runhidden hides the console, not Notepad.
Filename: "{app}\cli\dastur.exe"; Parameters: "sample --library ""{%LOCALAPPDATA}\Dastur\skills"""; Flags: runhidden; StatusMsg: "Writing a first skill for the Notepad on this PC"
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; The library and the history are the person's own work, so they are left alone unless they are inside {app}.
Type: filesandordirs; Name: "{app}"
