; Inno Setup Desktop - own installer
; Build with: .\build-installer.ps1
; Note: the generated installer installs Inno Setup Desktop only. It does NOT
; bundle the Inno Setup compiler; the app can guide users to download it.

#define MyAppName "Inno Setup Desktop"
#define MyAppVersion "1.0.2"
#define MyAppPublisher "isbanzhiniaoya"
#define MyAppExeName "InnoSetupDesktop.exe"

#ifdef INSTALLER_TEST
#define MyOutputDir "..\verify-installer"
#define MyOutputBase "InnoSetupDesktop-Setup-test"
#else
#define MyOutputDir "..\release-artifacts"
#define MyOutputBase "InnoSetupDesktop-Setup-1.0.2"
#endif

[Setup]
AppId={{6EA15893-6865-4F59-9DD5-D82ACA1672AD}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright=Copyright (c) 2026 isbanzhiniaoya. Licensed under MITNC-1.1.
VersionInfoVersion=1.0.2.0
VersionInfoProductVersion=1.0.2.0
VersionInfoProductTextVersion=1.0.2
VersionInfoDescription=Inno Setup Desktop Setup
VersionInfoProductName=Inno Setup Desktop
VersionInfoCompany=isbanzhiniaoya
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#MyOutputDir}
OutputBaseFilename={#MyOutputBase}
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
AllowNoIcons=yes
LicenseFile=..\LICENSE
#ifdef INSTALLER_TEST
CreateUninstallRegKey=no
#endif

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\dist\InnoSetupDesktop.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\使用说明.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

#ifndef INSTALLER_TEST
[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
#endif

[UninstallDelete]
Type: files; Name: "{app}\settings.ini"
Type: filesandordirs; Name: "{app}\_work"
