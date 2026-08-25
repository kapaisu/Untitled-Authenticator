; Untited Authenticator - Inno Setup script

#define AppName        "Untited Authenticator"
#define AppShortName   "UntitedAuthenticator"
#define AppVersion     "1.0.0"
#define AppPublisher   "Untited"
#define AppExeName     "UntitedAuthenticator.exe"
#define AppId          "{{7B4C6D82-1E71-4E36-9E2A-1F1F9C4A0F42}"

[Setup]
AppId={#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppMutex=UntitedAuthenticator.Singleton
VersionInfoVersion={#AppVersion}
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} Setup
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
OutputDir=..\dist
OutputBaseFilename=UntitedAuthenticator-{#AppVersion}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline dialog
SetupIconFile=..\src\UntitedAuthenticator.App\Assets\app.ico
AppSupportURL=
AppUpdatesURL=

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "startupicon"; Description: "Start {#AppName} when Windows starts"; GroupDescription: "Startup:"; Flags: unchecked

[Files]
Source: "..\publish\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon
Name: "{userstartup}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: startupicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\*.log"

[Code]
procedure InitializeUninstallProgressForm();
var
  Msg: String;
  R: Integer;
begin
  Msg := 'Do you also want to delete your saved accounts (vault) at:' + #13#10 +
         ExpandConstant('{userappdata}\UntitedAuthenticator') + #13#10 + #13#10 +
         'Click No to keep them for a future install (recommended).';
  R := MsgBox(Msg, mbConfirmation, MB_YESNO or MB_DEFBUTTON2);
  if R = IDYES then
    DelTree(ExpandConstant('{userappdata}\UntitedAuthenticator'), True, True, True);
end;
