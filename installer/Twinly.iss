; Twinly installer (Inno Setup 6). Built by .github/workflows/build.yml.
; Before installing anything it checks what is already there: WebView2 and Bonjour are installed only if missing,
; firewall rules are replaced (never duplicated), an older Twinly is updated in place.

#ifndef AppVersion
  #define AppVersion "1.2.0"
#endif
#define Dist "..\dist"

[Setup]
AppId={{6E2B8C1F-6A3D-4C1E-9B7A-52D1F0A7C3E9}
AppName=Twinly
AppVersion={#AppVersion}
AppVerName=Twinly {#AppVersion}
AppPublisher=Twinly
DefaultDirName={autopf}\Twinly
DefaultGroupName=Twinly
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\out
OutputBaseFilename=Twinly-Setup-{#AppVersion}
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\Twinly.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
LicenseFile=..\LICENSE.txt
ShowLanguageDialog=auto

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "pt"; MessagesFile: "compiler:Languages\Portuguese.isl"

[CustomMessages]
en.Bonjour=Installing Apple Bonjour (lets the iPhone find this PC)...
it.Bonjour=Installo Apple Bonjour (serve all'iPhone per trovare il PC)...
es.Bonjour=Instalando Apple Bonjour (permite que el iPhone encuentre este PC)...
fr.Bonjour=Installation d'Apple Bonjour (permet à l'iPhone de trouver ce PC)...
de.Bonjour=Apple Bonjour wird installiert (damit das iPhone diesen PC findet)...
pt.Bonjour=A instalar o Apple Bonjour (permite ao iPhone encontrar este PC)...
en.WebView=Installing Microsoft Edge WebView2 Runtime...
it.WebView=Installo Microsoft Edge WebView2 Runtime...
es.WebView=Instalando Microsoft Edge WebView2 Runtime...
fr.WebView=Installation de Microsoft Edge WebView2 Runtime...
de.WebView=Microsoft Edge WebView2 Runtime wird installiert...
pt.WebView=A instalar o Microsoft Edge WebView2 Runtime...
en.Firewall=Allowing AirPlay through the firewall (private networks only)...
it.Firewall=Apro il firewall per AirPlay (solo reti private)...
es.Firewall=Permitiendo AirPlay en el firewall (solo redes privadas)...
fr.Firewall=Autorisation d'AirPlay dans le pare-feu (réseaux privés uniquement)...
de.Firewall=AirPlay in der Firewall freigeben (nur private Netzwerke)...
pt.Firewall=A permitir o AirPlay na firewall (só redes privadas)...
en.NoBonjour=Apple Bonjour could not be installed automatically. Twinly needs it so the iPhone can find this PC: install "Bonjour Print Services for Windows" from apple.com, then restart Twinly.
it.NoBonjour=Non sono riuscito a installare Apple Bonjour. Serve perché l'iPhone trovi il PC: installa "Bonjour Print Services for Windows" da apple.com e riapri Twinly.
es.NoBonjour=No se pudo instalar Apple Bonjour. Twinly lo necesita para que el iPhone encuentre este PC: instala "Bonjour Print Services for Windows" desde apple.com y vuelve a abrir Twinly.
fr.NoBonjour=Apple Bonjour n'a pas pu être installé. Twinly en a besoin pour que l'iPhone trouve ce PC : installez « Bonjour Print Services for Windows » depuis apple.com puis relancez Twinly.
de.NoBonjour=Apple Bonjour konnte nicht installiert werden. Twinly braucht es, damit das iPhone den PC findet: Installiere „Bonjour Print Services for Windows“ von apple.com und starte Twinly neu.
pt.NoBonjour=Não foi possível instalar o Apple Bonjour. O Twinly precisa dele para o iPhone encontrar o PC: instala o "Bonjour Print Services for Windows" a partir de apple.com e reabre o Twinly.
en.Autostart=Start Twinly with Windows
it.Autostart=Avvia Twinly con Windows
es.Autostart=Iniciar Twinly con Windows
fr.Autostart=Lancer Twinly avec Windows
de.Autostart=Twinly mit Windows starten
pt.Autostart=Iniciar o Twinly com o Windows

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#Dist}\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Dist}\engine\*"; DestDir: "{app}\engine"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Dist}\MicrosoftEdgeWebview2Setup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: NeedsWebView2
Source: "..\LICENSE.txt"; DestDir: "{app}"
Source: "..\THIRD-PARTY.txt"; DestDir: "{app}"

[InstallDelete]
; old engine files from a previous version
Type: filesandordirs; Name: "{app}\engine"

[Icons]
Name: "{autoprograms}\Twinly"; Filename: "{app}\Twinly.exe"
Name: "{autodesktop}\Twinly"; Filename: "{app}\Twinly.exe"; Tasks: desktopicon

[Run]
Filename: "{tmp}\MicrosoftEdgeWebview2Setup.exe"; Parameters: "/silent /install"; StatusMsg: "{cm:WebView}"; Check: NeedsWebView2; Flags: waituntilterminated
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""Twinly UxPlay TCP"""; Flags: runhidden waituntilterminated; StatusMsg: "{cm:Firewall}"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""Twinly UxPlay UDP"""; Flags: runhidden waituntilterminated
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""Twinly UxPlay TCP"" dir=in action=allow protocol=TCP profile=private,domain program=""{code:UxPlayExe}"""; Flags: runhidden waituntilterminated
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""Twinly UxPlay UDP"" dir=in action=allow protocol=UDP profile=private,domain program=""{code:UxPlayExe}"""; Flags: runhidden waituntilterminated
Filename: "{app}\Twinly.exe"; Description: "{cm:LaunchProgram,Twinly}"; Flags: nowait postinstall skipifsilent runasoriginaluser
; in-app update (/UPDATE=1): reopen Twinly by itself when the silent install is done
Filename: "{app}\Twinly.exe"; Flags: nowait runasoriginaluser; Check: IsUpdate

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM Twinly.exe"; Flags: runhidden; RunOnceId: "KillApp"
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM uxplay.exe"; Flags: runhidden; RunOnceId: "KillEngine"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""Twinly UxPlay TCP"""; Flags: runhidden; RunOnceId: "FwTcp"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""Twinly UxPlay UDP"""; Flags: runhidden; RunOnceId: "FwUdp"

[Registry]
; remove the "start with Windows" entry on uninstall (it is created by the app itself when the user turns it on)
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Twinly"; Flags: uninsdeletevalue dontcreatekey

[Code]
function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

var
  UxPath: String;

function FindUxPlay(Dir: String; Depth: Integer): String;
var
  FR: TFindRec;
begin
  Result := '';
  if FileExists(Dir + '\uxplay.exe') then begin Result := Dir + '\uxplay.exe'; exit; end;
  if Depth <= 0 then exit;
  if FindFirst(Dir + '\*', FR) then
  try
    repeat
      if (FR.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0) and (FR.Name <> '.') and (FR.Name <> '..') then
      begin
        Result := FindUxPlay(Dir + '\' + FR.Name, Depth - 1);
        if Result <> '' then exit;
      end;
    until not FindNext(FR);
  finally
    FindClose(FR);
  end;
end;

function UxPlayExe(Param: String): String;
begin
  if UxPath = '' then UxPath := FindUxPlay(ExpandConstant('{app}\engine'), 6);
  Result := UxPath;
end;

function NeedsWebView2: Boolean;
var
  V: String;
begin
  Result := not (
    (RegQueryStringValue(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', V) and (V <> '') and (V <> '0.0.0.0')) or
    (RegQueryStringValue(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', V) and (V <> '') and (V <> '0.0.0.0')));
end;

function BonjourInstalled: Boolean;
begin
  Result := RegKeyExists(HKLM, 'SYSTEM\CurrentControlSet\Services\Bonjour Service');
end;

procedure EnsureBonjour;
var
  Code: Integer;
begin
  if BonjourInstalled then
  begin
    { already there: just make sure it starts automatically and is running }
    Exec(ExpandConstant('{sys}\sc.exe'), 'config "Bonjour Service" start= auto', '', SW_HIDE, ewWaitUntilTerminated, Code);
    Exec(ExpandConstant('{sys}\net.exe'), 'start "Bonjour Service"', '', SW_HIDE, ewWaitUntilTerminated, Code);
    exit;
  end;
  WizardForm.StatusLabel.Caption := CustomMessage('Bonjour');
  Exec('winget.exe', 'install --id Apple.Bonjour -e --silent --accept-package-agreements --accept-source-agreements', '', SW_HIDE, ewWaitUntilTerminated, Code);
  if not BonjourInstalled then
    MsgBox(CustomMessage('NoBonjour'), mbInformation, MB_OK)
  else
    Exec(ExpandConstant('{sys}\net.exe'), 'start "Bonjour Service"', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then EnsureBonjour;
end;
