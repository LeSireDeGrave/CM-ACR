#define AppName "CM-ACR"
#define AppVersion "1.0.1"
#define AppExeName "CM-ACR.exe"
#define AppPublisher "Pilote X — N° 68"

[Setup]
AppId={{742C357A-45E4-4980-9D53-C1D1443E71F6}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} V{#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://github.com/LeSireDeGrave/CM-ACR
AppSupportURL=https://discord.gg/Y4zg9tPHQ
AppUpdatesURL=https://github.com/LeSireDeGrave/CM-ACR/releases
DefaultDirName={localappdata}\Programs\CM-ACR
DefaultGroupName=CM-ACR
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
SetupIconFile=..\assets\cm-acr.ico
UninstallDisplayIcon={app}\CM-ACR.exe
LicenseFile=..\LICENSE
OutputDir=..\artifacts\CM-ACR-V1.0.1
OutputBaseFilename=CM-ACR-Setup-v1.0.1-win-x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UsePreviousAppDir=yes
CloseApplications=yes
RestartApplications=no
Uninstallable=yes
VersionInfoVersion=1.0.1.0
VersionInfoProductName=CM-ACR
VersionInfoProductVersion=1.0.1
VersionInfoCompany=Pilote X
VersionInfoDescription=Content Manager for Assetto Corsa Rally
VersionInfoCopyright=Copyright (c) 2026 Pilote X

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "da"; MessagesFile: "compiler:Languages\Danish.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "zh_CN"; MessagesFile: "languages\ChineseSimplified.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIconTask}"; GroupDescription: "{cm:ShortcutTasks}"; Flags: unchecked

[Files]
Source: "..\artifacts\CM-ACR-1.0.1\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\CM-ACR"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\CM-ACR"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[CustomMessages]
fr.DesktopIconTask=Créer un raccourci sur le Bureau
fr.ShortcutTasks=Raccourcis supplémentaires :
en.DesktopIconTask=Create a desktop shortcut
en.ShortcutTasks=Additional shortcuts:
de.DesktopIconTask=Desktopverknüpfung erstellen
de.ShortcutTasks=Zusätzliche Verknüpfungen:
da.DesktopIconTask=Opret en genvej på skrivebordet
da.ShortcutTasks=Ekstra genveje:
it.DesktopIconTask=Crea un collegamento sul desktop
it.ShortcutTasks=Collegamenti aggiuntivi:
es.DesktopIconTask=Crear un acceso directo en el escritorio
es.ShortcutTasks=Accesos directos adicionales:
zh_CN.DesktopIconTask=创建桌面快捷方式
zh_CN.ShortcutTasks=其他快捷方式：
ja.DesktopIconTask=デスクトップにショートカットを作成
ja.ShortcutTasks=追加のショートカット：
ko.DesktopIconTask=바탕 화면 바로 가기 만들기
ko.ShortcutTasks=추가 바로 가기:
