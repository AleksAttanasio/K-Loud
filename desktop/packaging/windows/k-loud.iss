; Salvato in UTF-8 con BOM: Inno Setup legge così i testi accentati.
; Installer Windows di K-Loud (Inno Setup 6). Uno script, due installer:
;   app:        ISCC /DAppVersion=1.2.0 /DSourceDir=<publish> k-loud.iss
;   combinato:  ISCC /DAppVersion=1.2.0 /DSourceDir=<publish> /DWithFirmware k-loud.iss
; <publish> contiene K-Loud.exe e, per il combinato, K-Loud-Firmware.exe (vedi build-windows.ps1).
; Il combinato installa anche l'installer del firmware e lo avvia a fine installazione.
; Stesso AppId: app e combinato si aggiornano a vicenda e hanno un'unica disinstallazione.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\..\..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\..\dist"
#endif

[Setup]
AppId={{6F1C2B7E-4D3A-4E8B-9C21-5A7D3E0B1F42}
AppName=K-Loud
AppVersion={#AppVersion}
AppVerName=K-Loud {#AppVersion}
AppPublisher=K-Loud
AppPublisherURL=https://github.com/AleksAttanasio/K-Loud
AppSupportURL=https://aleksattanasio.github.io/K-Loud/
DefaultDirName={autopf}\K-Loud
DefaultGroupName=K-Loud
DisableProgramGroupPage=yes
; Senza privilegi di amministratore si installa per l'utente corrente; il dialogo permette di scegliere.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 2004, come l'app.
MinVersion=10.0.19041
OutputDir={#OutputDir}
#ifdef WithFirmware
OutputBaseFilename=K-Loud-{#AppVersion}-setup
#else
OutputBaseFilename=K-Loud-{#AppVersion}-app-setup
#endif
SetupIconFile=k-loud.ico
UninstallDisplayIcon={app}\K-Loud.exe
UninstallDisplayName=K-Loud
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Chiude K-Loud se è in esecuzione (aggiornamento).
CloseApplications=yes
RestartApplications=no
ShowLanguageDialog=auto

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[CustomMessages]
en.DesktopIcon=Create a desktop shortcut
it.DesktopIcon=Crea un collegamento sul desktop
en.FirmwareShortcut=K-Loud Firmware Installer
it.FirmwareShortcut=Installer del firmware K-Loud
en.FirmwareTask=Install the firmware on the K-Loud now (USB cable needed)
it.FirmwareTask=Installa ora il firmware sul K-Loud (serve il cavo USB)
en.FirmwareNotInstalled=The firmware was not installed on the device. K-Loud is installed anyway: you can install the firmware later from Start menu > K-Loud Firmware Installer.
it.FirmwareNotInstalled=Il firmware non è stato installato sul device. K-Loud è comunque installato: puoi installare il firmware in seguito da menu Start > Installer del firmware K-Loud.
en.RunApp=Start K-Loud
it.RunApp=Avvia K-Loud

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; Flags: unchecked
#ifdef WithFirmware
Name: "firmware"; Description: "{cm:FirmwareTask}"
#endif

[Files]
Source: "{#SourceDir}\K-Loud.exe"; DestDir: "{app}"; Flags: ignoreversion
#ifdef WithFirmware
Source: "{#SourceDir}\K-Loud-Firmware.exe"; DestDir: "{app}"; Flags: ignoreversion
#endif

[Icons]
Name: "{group}\K-Loud"; Filename: "{app}\K-Loud.exe"
Name: "{autodesktop}\K-Loud"; Filename: "{app}\K-Loud.exe"; Tasks: desktopicon
#ifdef WithFirmware
Name: "{group}\{cm:FirmwareShortcut}"; Filename: "{app}\K-Loud-Firmware.exe"
#endif

[Registry]
; Avvio automatico impostato dall'app (AutoStart.cs): rimosso con la disinstallazione.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "K-Loud"; Flags: uninsdeletevalue dontcreatekey

[UninstallDelete]
; esptool estratto dall'installer del firmware al primo uso.
Type: filesandordirs; Name: "{localappdata}\K-Loud\esptool-*"

[Run]
Filename: "{app}\K-Loud.exe"; Description: "{cm:RunApp}"; Flags: nowait postinstall skipifsilent

#ifdef WithFirmware
[Code]
// Dopo la copia dei file: installer del firmware in primo piano, nella lingua del setup.
// Codici di uscita: 0 completato, 1 errore, 2 interrotto dall'utente. L'app resta installata in ogni caso.
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('firmware') and not WizardSilent then
  begin
    if not Exec(ExpandConstant('{app}\K-Loud-Firmware.exe'),
                '--from-installer --lang=' + ActiveLanguage, '', SW_SHOW, ewWaitUntilTerminated, ResultCode)
       or (ResultCode <> 0) then
      MsgBox(CustomMessage('FirmwareNotInstalled'), mbInformation, MB_OK);
  end;
end;
#endif
