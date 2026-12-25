; Dipanggil oleh build.ps1, yang mengisi Versi dan Sumber.
#ifndef Versi
  #error Jalankan lewat build.ps1
#endif

[Setup]
AppId={{B1D0A7C4-5E1B-4C53-9C1D-7A0E5B0C2F11}
AppName=Baca Nota
AppVersion={#Versi}
AppVerName=Baca Nota {#Versi}
AppPublisher=Aka
; Dipasang untuk pengguna ini saja, jadi tidak perlu kata sandi administrator.
PrivilegesRequired=lowest
DefaultDirName={autopf}\Baca Nota
DisableProgramGroupPage=yes
DisableDirPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
SetupIconFile=..\src\BacaNota.App\ikon.ico
UninstallDisplayIcon={app}\BacaNota.exe
Compression=lzma2/max
SolidCompression=yes
OutputDir=..\dist
OutputBaseFilename=BacaNota-{#Versi}-pasang

[Files]
Source: "{#Sumber}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[InstallDelete]
; Versi lama dibersihkan dulu supaya pustaka yang sudah tidak dipakai tidak tertinggal.
Type: files; Name: "{app}\*.dll"
Type: filesandordirs; Name: "{app}\models"

[Tasks]
Name: "desktop"; Description: "Buat ikon di desktop"

[Icons]
Name: "{autoprograms}\Baca Nota"; Filename: "{app}\BacaNota.exe"
Name: "{autodesktop}\Baca Nota"; Filename: "{app}\BacaNota.exe"; Tasks: desktop

[Run]
Filename: "{app}\BacaNota.exe"; Description: "Buka Baca Nota sekarang"; Flags: nowait postinstall skipifsilent

; Data nota di %LOCALAPPDATA%\AplikasiNota sengaja tidak dihapus saat program dilepas.

[Messages]
SetupAppTitle=Pasang
SetupWindowTitle=Pasang %1
UninstallAppTitle=Lepas program
UninstallAppFullTitle=Lepas %1
ExitSetupTitle=Batalkan pemasangan
ExitSetupMessage=Pemasangan belum selesai. Kalau dibatalkan sekarang, program tidak terpasang.%n%nBatalkan pemasangan?
ButtonBack=< &Kembali
ButtonNext=&Lanjut >
ButtonInstall=&Pasang
ButtonCancel=Batal
ButtonYes=&Ya
ButtonNo=&Tidak
ButtonFinish=&Selesai
WizardSelectTasks=Pilihan tambahan
SelectTasksDesc=Apa lagi yang perlu disiapkan?
SelectTasksLabel2=Pilih yang Anda inginkan saat [name] dipasang, lalu klik Lanjut.
WizardReady=Siap dipasang
ReadyLabel1=[name] siap dipasang di komputer ini.
ReadyLabel2a=Klik Pasang untuk melanjutkan, atau Kembali untuk mengubah pilihan.
ReadyLabel2b=Klik Pasang untuk melanjutkan.
ReadyMemoTasks=Pilihan tambahan:
WizardPreparing=Menyiapkan pemasangan
PreparingDesc=[name] sedang disiapkan untuk dipasang.
ApplicationsFound=Aplikasi berikut memakai berkas yang perlu diperbarui. Sebaiknya izinkan aplikasi itu ditutup otomatis.
ApplicationsFound2=Aplikasi berikut memakai berkas yang perlu diperbarui. Sebaiknya izinkan aplikasi itu ditutup otomatis. Setelah selesai, aplikasi akan dibuka lagi.
CloseApplications=&Tutup aplikasi otomatis
DontCloseApplications=&Jangan tutup aplikasi
WizardInstalling=Memasang
InstallingLabel=Tunggu sebentar, [name] sedang dipasang.
FinishedHeadingLabel=[name] sudah terpasang
FinishedLabelNoIcons=[name] sudah terpasang di komputer ini.
FinishedLabel=[name] sudah terpasang. Buka dari menu Start kapan saja.
ClickFinish=Klik Selesai untuk menutup jendela ini.
StatusClosingApplications=Menutup aplikasi...
StatusCreateDirs=Membuat folder...
StatusExtractFiles=Menyalin berkas...
StatusCreateIcons=Membuat ikon...
StatusCreateRegistryEntries=Mencatat program...
StatusSavingUninstall=Menyimpan informasi pelepasan...
StatusRunProgram=Menyelesaikan pemasangan...
ConfirmUninstall=Lepas %1 dari komputer ini? Data nota dan foto Anda tidak ikut dihapus.
UninstallStatusLabel=Tunggu sebentar, %1 sedang dilepas.
UninstalledAll=%1 sudah dilepas. Data nota tetap ada di folder AplikasiNota.
WizardUninstalling=Melepas program
StatusUninstalling=Melepas %1...
