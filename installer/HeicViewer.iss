; Compile with Inno Setup 6.3+ or 7, or run scripts/Build-Installer.ps1.
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef AppSource
  #define AppSource AddBackslash(SourcePath) + "..\artifacts\HeicViewer-NativeAOT-Portable"
#endif
#ifndef InstallerOutput
  #define InstallerOutput AddBackslash(SourcePath) + "..\artifacts\installer"
#endif

[Setup]
AppId={{73E46B49-AB5F-487E-A410-CC58317A8156}
AppName=HEIC Viewer
AppVersion={#AppVersion}
AppVerName=HEIC Viewer {#AppVersion}
DefaultDirName={localappdata}\Programs\HEIC Viewer
DefaultGroupName=HEIC Viewer
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
UninstallDisplayIcon={app}\HeicViewer.Native.exe
OutputDir={#InstallerOutput}
OutputBaseFilename=HeicViewer-Setup-{#AppVersion}-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#AppSource}\HeicViewer.Native.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppSource}\Magick.Native-Q8-x64.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppSource}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppSource}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppSource}\THIRD_PARTY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppSource}\ThirdParty\*"; DestDir: "{app}\ThirdParty"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\HEIC Viewer"; Filename: "{app}\HeicViewer.Native.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\HEIC Viewer"; Filename: "{app}\HeicViewer.Native.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\HeicViewer.Native.exe"; Description: "Launch HEIC Viewer"; Flags: nowait postinstall skipifsilent
