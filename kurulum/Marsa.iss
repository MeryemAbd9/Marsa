; Marsa kurulum betiği (Inno Setup 6)
; Doğrudan derlemeyin: kurulum\yayinla.ps1 önce testleri çalıştırır, uygulamayı yayınlar, sonra bu betiği derler.
;
; Ne yapar?
;  - Kendi .NET'ini taşıyan (self-contained, x64) Marsa'yı Program Files\Marsa klasörüne kurar.
;  - SQL Server LocalDB bilgisayarda yoksa setup'ın içindeki SqlLocalDB.msi'yi sessizce kurar.
;  - Başlat menüsü ve (istenirse) masaüstü kısayolu ekler.
;  - Kaldırırken veritabanını SİLMEZ: finansal kayıtlar kalır.
; Veritabanını setup değil, Marsa ilk açılışta kendisi oluşturur (migration). İlk müdür şifresi de ilk açılışta sorulur.

#ifndef Surum
  #define Surum "1.0.0"
#endif
#ifndef YayinKlasoru
  #define YayinKlasoru "cikti\yayin"
#endif

[Setup]
; AppId değişmemeli: yeni sürüm eskisinin üstüne kurulur
AppId={{C5F7D071-E813-4D77-B5BB-09434A2E765A}
AppName=Marsa
AppVersion={#Surum}
AppVerName=Marsa {#Surum}
AppPublisher=Meryem
AppComments=Liman Araç Ücret Takip Sistemi
DefaultDirName={autopf}\Marsa
DefaultGroupName=Marsa
DisableProgramGroupPage=yes
OutputDir=cikti
OutputBaseFilename=Marsa_Kurulum_{#Surum}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Program Files'a yazmak ve LocalDB kurmak için yönetici izni gerekir
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
UninstallDisplayIcon={app}\Marsa.Arayuz.exe
UninstallDisplayName=Marsa

[Languages]
Name: "turkce"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek kısayollar:"

[Files]
; Yayınlanan uygulamanın tamamı (.NET, EF Core, DevExpress DLL'leri, Gorseller)
Source: "{#YayinKlasoru}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; LocalDB kurulum dosyası: sadece LocalDB yoksa geçici klasöre açılır, kurulumdan sonra silinir
Source: "SqlLocalDB.msi"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: not LocalDbKuruluMu

[Icons]
Name: "{group}\Marsa"; Filename: "{app}\Marsa.Arayuz.exe"; WorkingDir: "{app}"
Name: "{group}\Marsa'yı kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Marsa"; Filename: "{app}\Marsa.Arayuz.exe"; WorkingDir: "{app}"; Tasks: masaustu

[Run]
; LocalDB: sessiz kurulum; lisans kabulü komutta verilir
Filename: "msiexec.exe"; Parameters: "/i ""{tmp}\SqlLocalDB.msi"" /qn /norestart IACCEPTSQLLOCALDBLICENSETERMS=YES"; \
  StatusMsg: "SQL Server LocalDB kuruluyor (birkaç dakika sürebilir)..."; Flags: waituntilterminated; Check: not LocalDbKuruluMu
; Kurulum bitince Marsa'yı aç (kurulumu yapan Windows kullanıcısı olarak; veritabanı onun klasöründe oluşur)
Filename: "{app}\Marsa.Arayuz.exe"; Description: "Marsa'yı şimdi aç"; Flags: nowait postinstall skipifsilent

[Code]
// LocalDB kurulu mu? Kurulu her sürüm kayıt defterinde "Installed Versions" altında bir alt anahtardır (örn. 16.0, 17.0).
function LocalDbKuruluMu: Boolean;
var
  Surumler: TArrayOfString;
begin
  Result := RegGetSubkeyNames(HKLM64, 'SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions', Surumler)
            and (GetArrayLength(Surumler) > 0);
end;

// LocalDB msi'si başarısız olduysa kullanıcıyı uyar (Marsa açılışta da anlaşılır mesaj verir)
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and not LocalDbKuruluMu then
    MsgBox('SQL Server LocalDB kurulamadı. Marsa veritabanı olmadan açılamaz.' + #13#10 +
           'Bilgisayarı yeniden başlatıp kurulumu tekrar çalıştırın.', mbError, MB_OK);
end;
