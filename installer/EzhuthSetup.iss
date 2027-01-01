#define MyAppName "Ezhuth (എഴുത്ത്)"
#define MyAppShortName "Ezhuth"
#define MyAppVersion "1.8.0"
#define MyAppPublisher "Blue Moon foundation"
#define MyAppURL "https://github.com/BinoyThomas-dev/Ezhuth"
#define MyAppExeName "Ezhuth.exe"

[Setup]
AppId={{9A7F4C2B-6E1D-4A8B-9F3E-2D1C8B7A6E5F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={localappdata}\{#MyAppShortName}
DefaultGroupName={#MyAppShortName}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..
OutputBaseFilename=Ezhuth-Setup-Windows
SetupIconFile=..\Ezhuth.ico
UninstallDisplayIcon={app}\Ezhuth.ico
LicenseFile=..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
DisableProgramGroupPage=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"
Name: "startupicon"; Description: "Start Ezhuth automatically with Windows"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "contextmenu"; Description: "Add ''Edit with Ezhuth Editor'' to Windows right-click menu"; GroupDescription: "Notepad Alternative Integration:"
Name: "assoctxt"; Description: "Associate .txt files with Ezhuth Editor (optional Notepad alternative)"; GroupDescription: "Notepad Alternative Integration:"; Flags: unchecked

[Files]
Source: "..\release_stage\Ezhuth\*"; DestDir: "{app}"; Excludes: "snippets.ini,dict\custom_words.txt"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\release_stage\Ezhuth\snippets.ini"; DestDir: "{app}"; Flags: onlyifdoesntexist
Source: "..\release_stage\Ezhuth\dict\custom_words.txt"; DestDir: "{app}\dict"; Flags: onlyifdoesntexist

[Icons]
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Ezhuth.ico"
Name: "{group}\Ezhuth Editor"; Filename: "{app}\EzhuthEditor.exe"; IconFilename: "{app}\Ezhuth.ico"
Name: "{group}\Uninstall {#MyAppShortName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Ezhuth.ico"; Tasks: desktopicon
Name: "{userstartup}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Ezhuth.ico"; Tasks: startupicon

[Registry]
Root: HKCU; Subkey: "Software\Classes\*\shell\EditWithEzhuth"; ValueType: string; ValueName: ""; ValueData: "Edit with Ezhuth Editor"; Tasks: contextmenu; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\*\shell\EditWithEzhuth"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\Ezhuth.ico"""; Tasks: contextmenu
Root: HKCU; Subkey: "Software\Classes\*\shell\EditWithEzhuth\command"; ValueType: string; ValueName: ""; ValueData: """{app}\EzhuthEditor.exe"" ""%1"""; Tasks: contextmenu
Root: HKCU; Subkey: "Software\Classes\.txt"; ValueType: string; ValueName: ""; ValueData: "EzhuthTextFile"; Tasks: assoctxt
Root: HKCU; Subkey: "Software\Classes\EzhuthTextFile"; ValueType: string; ValueName: ""; ValueData: "Text Document (Ezhuth Editor)"; Tasks: assoctxt; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\EzhuthTextFile\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\Ezhuth.ico"""; Tasks: assoctxt
Root: HKCU; Subkey: "Software\Classes\EzhuthTextFile\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\EzhuthEditor.exe"" ""%1"""; Tasks: assoctxt

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
