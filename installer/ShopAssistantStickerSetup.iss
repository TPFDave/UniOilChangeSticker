; Installer for the Shop Assistant Sticker Utility (Inno Setup 6).
; Replaces ShopAssistant's SetUpStickerPrinter.cmd: it installs for the current
; Windows user only (no administrator password), registers the tpfsticker://
; link that ShopAssistant's buttons use, adds a Start menu entry and an
; uninstaller under Settings → Apps. It installs to the same folder the .cmd
; used, so it upgrades a PC set up the old way and keeps its settings.
;
; GitHub Actions builds it (.github/workflows/build.yml). By hand on Windows:
;   iscc /DAppVersion=1.4.0 installer\ShopAssistantStickerSetup.iss

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#define AppName "Shop Assistant Sticker Utility"
#define AppExe "ShopAssistantStickerUtility.exe"
#define BuildDir "..\source\bin\Release\net48"

[Setup]
AppId={{6F1D2C4B-8A37-4E52-9B0C-3D7E5A41F2C8}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=TPF Auto Services
AppPublisherURL=https://github.com/TPFDave/UniOilChangeSticker
AppCopyright=Copyright (C) 2026 TPF Auto Services
VersionInfoCompany=TPF Auto Services
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} setup
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\ShopAssistantStickerUtility
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
UsePreviousAppDir=no
CloseApplications=yes
RestartApplications=no
ChangesAssociations=yes
SetupIconFile=..\source\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputDir=..\dist
OutputBaseFilename=ShopAssistantStickerSetup

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Add a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#BuildDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\{#AppExe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\GettingStarted.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Sticker Utility"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\Sticker Utility"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; The tpfsticker:// link, for this Windows user only (same keys the .cmd wrote).
Root: HKCU; Subkey: "Software\Classes\tpfsticker"; ValueType: string; ValueName: ""; ValueData: "URL:{#AppName}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\tpfsticker"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\tpfsticker\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\{#AppExe}"",0"
Root: HKCU; Subkey: "Software\Classes\tpfsticker\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#AppExe}"" ""%1"""

; Setup files (1.4.0): double-clicking "<shop> sticker setup.tpfsticker" imports it.
Root: HKCU; Subkey: "Software\Classes\.tpfsticker"; ValueType: string; ValueName: ""; ValueData: "ShopAssistantStickerSetupFile"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\ShopAssistantStickerSetupFile"; ValueType: string; ValueName: ""; ValueData: "Sticker setup"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\ShopAssistantStickerSetupFile\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\{#AppExe}"",0"
Root: HKCU; Subkey: "Software\Classes\ShopAssistantStickerSetupFile\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#AppExe}"" ""%1"""

[Run]
Filename: "{app}\{#AppExe}"; Description: "Open the Sticker Utility now"; Flags: nowait postinstall skipifsilent
