; ============================================================
;  IRON PEAK GYM - Windows Installer script (Inno Setup 6)
;
;  Build (from repo root):
;    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" /DMyAppVersion=2.0.1 setup\installer.iss
;
;  Produces:
;    release\IRON-PEAK-GYM-Setup-v<version>.exe
;
;  What it does:
;    - Proper Windows installer (wizard)
;    - Installs to C:\Program Files\Iron Peak Gym
;    - Desktop shortcut + Start Menu shortcut
;    - Uninstall entry in Control Panel (Apps & Features)
;    - Creates D:\GYM BACKUP (data home) - NEVER deleted on
;      uninstall, so data survives uninstall + Windows reinstall
; ============================================================

#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif
#define MyAppName "IRON PEAK GYM"
#define MyAppExeName "IronPeakGym.exe"

[Setup]
AppId={{7C9E4B12-3D5F-4A8E-9C21-5A1E9C7A2F4D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppName}
DefaultDirName={autopf}\Iron Peak Gym
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir=..\release
OutputBaseFilename=IRON-PEAK-GYM-Setup-v{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Branded icon: desktop shortcut + installer + uninstall entry
SetupIconFile=..\desktop\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
; The published app (EXE + appsettings.json) produced by build-and-push.ps1
Source: "..\release\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Dirs]
; Data home - created at install time. Survives uninstall and
; Windows reinstall. The app also re-creates it at startup if missing.
Name: "D:\GYM BACKUP"; Check: DirExists('D:\')
Name: "D:\GYM BACKUP\snapshots"; Check: DirExists('D:\')

[Icons]
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

; NOTE: nothing under D:\GYM BACKUP is ever added to [UninstallDelete] -
; gym data must remain on disk after uninstall so a reinstall picks it up.
