; Net & CPU/RAM Monitor - Native Windows 10 DeskBand Installer (Inno Setup 6)
#define MyAppName "Net & CPU/RAM Monitor (Taskbar)"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "NetCpuRamDeskBand"
#define RegAsmPath "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"

[Setup]
AppId={{7C4F8E21-3B9A-4D62-A1C5-9E0F2B4D6A81}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\NetCpuRamDeskBand
DefaultGroupName={#MyAppName}
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=NetCpuRamDeskBand-Setup-{#MyAppVersion}
SetupIconFile=..\Assets\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
CloseApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\NetCpuRamDeskBand.dll"; DestDir: "{app}"; Flags: ignoreversion restartreplace uninsrestartdelete
Source: "..\ShowDeskBand.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Enable Toolbar.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Disable Toolbar.bat"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Enable Taskbar Monitor"; Filename: "{app}\Enable Toolbar.bat"
Name: "{group}\Hide Taskbar Monitor"; Filename: "{app}\Disable Toolbar.bat"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

[Registry]
; Guarantee CATID_DeskBand and friendly toolbar name under HKLM\Software\Classes (64-bit)
Root: HKLM64; Subkey: "Software\Classes\CLSID\{{7C4F8E21-3B9A-4D62-A1C5-9E0F2B4D6A81}"; ValueType: string; ValueName: ""; ValueData: "Net & CPU/RAM Monitor"; Flags: uninsdeletekey
Root: HKLM64; Subkey: "Software\Classes\CLSID\{{7C4F8E21-3B9A-4D62-A1C5-9E0F2B4D6A81}\Implemented Categories\{{00021492-0000-0000-C000-000000000046}"; Flags: uninsdeletekey

[Run]
Filename: "{#RegAsmPath}"; Parameters: "/codebase ""{app}\NetCpuRamDeskBand.dll"""; Flags: runhidden waituntilterminated; StatusMsg: "Registering taskbar DeskBand with Windows Explorer..."
Filename: "{app}\ShowDeskBand.exe"; Parameters: "show"; Flags: runhidden waituntilterminated postinstall skipifsilent runasoriginaluser; StatusMsg: "Adding monitor to your taskbar..."

[UninstallRun]
Filename: "{app}\ShowDeskBand.exe"; Parameters: "hide"; Flags: runhidden waituntilterminated skipifdoesntexist; RunOnceId: "HideDeskBand"
Filename: "{#RegAsmPath}"; Parameters: "/unregister ""{app}\NetCpuRamDeskBand.dll"""; Flags: runhidden waituntilterminated; RunOnceId: "UnregDeskBand"
