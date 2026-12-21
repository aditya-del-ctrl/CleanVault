[Setup]
AppId=CleanVault.Desktop
AppName=CleanVault
AppVersion=0.2.0
AppPublisher=aditya-del-ctrl
AppPublisherURL=https://github.com/aditya-del-ctrl/CleanVault
VersionInfoProductName=CleanVault
VersionInfoVersion=0.2.0.0
VersionInfoProductVersion=0.2.0.0
DefaultDirName={localappdata}\Programs\CleanVault
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
WizardStyle=modern
OutputDir=Debug
OutputBaseFilename=CleanVault-Setup
UninstallDisplayIcon={app}\CleanVault.exe
LicenseFile=LICENSE
MinVersion=10.0
[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked
[Files]
Source: "Debug\CleanVault.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\CleanVault"; Filename: "{app}\CleanVault.exe"
Name: "{userdesktop}\CleanVault"; Filename: "{app}\CleanVault.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\CleanVault.exe"; Description: "Launch CleanVault"; Flags: postinstall nowait skipifsilent
