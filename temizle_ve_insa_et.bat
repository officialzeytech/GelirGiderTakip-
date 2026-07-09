@echo off
set PATH=%SystemRoot%\System32;%SystemRoot%;%SystemRoot%\System32\Wbem;%SystemRoot%\System32\WindowsPowerShell\v1.0\;%PATH%
cmd /c chcp 65001 > nul 2>&1
setlocal
set MSBUILDDISABLENODEREUSE=1

echo ================================================
echo  ZEYTECH Teknoloji - Temizlik ve Insa
echo ================================================
echo.

set BASE=%~dp0
set PUBLISH=%BASE%Publish\PortableApp

echo [0/3] Acik uygulama ve derleme surecleri kapatiliyor...
taskkill /F /IM Zeytech.GelirGiderTakip.exe /T >nul 2>&1
taskkill /F /IM Zeytech.GelirGiderTakip.UI.exe /T >nul 2>&1
taskkill /F /IM MSBuild.exe /T >nul 2>&1
taskkill /F /IM VBCSCompiler.exe /T >nul 2>&1
cmd /c timeout /t 2 /nobreak >nul 2>&1
taskkill /F /IM Zeytech.GelirGiderTakip.exe /T >nul 2>&1
taskkill /F /IM Zeytech.GelirGiderTakip.UI.exe /T >nul 2>&1
taskkill /F /IM MSBuild.exe /T >nul 2>&1
taskkill /F /IM VBCSCompiler.exe /T >nul 2>&1
cmd /c timeout /t 1 /nobreak >nul 2>&1

echo [0.5/3] MSBuild derleme sunuculari kapatiliyor (Dosya kilitlerini kaldirmak icin)...
dotnet build-server shutdown >nul 2>&1


echo [1/3] Gereksiz dosyalar temizleniyor...

if exist "%BASE%.vs"                              rd /s /q "%BASE%.vs" >nul 2>&1
if exist "%BASE%YSL_GelirGiderTakip_v1.0"        rd /s /q "%BASE%YSL_GelirGiderTakip_v1.0" >nul 2>&1
if exist "%BASE%Zeytech_GelirGiderTakip_v1.0"    rd /s /q "%BASE%Zeytech_GelirGiderTakip_v1.0" >nul 2>&1
if exist "%BASE%Eytech_GelirGiderTakip_v1.0"      rd /s /q "%BASE%Eytech_GelirGiderTakip_v1.0" >nul 2>&1
if exist "%BASE%Publish"                          rd /s /q "%BASE%Publish" >nul 2>&1

if exist "%BASE%Zeytech.GelirGiderTakip.Cekirdek\bin"       rd /s /q "%BASE%Zeytech.GelirGiderTakip.Cekirdek\bin"
if exist "%BASE%Zeytech.GelirGiderTakip.Cekirdek\obj"       rd /s /q "%BASE%Zeytech.GelirGiderTakip.Cekirdek\obj"
if exist "%BASE%Zeytech.GelirGiderTakip.Cekirdek\Arayuzler" rd /s /q "%BASE%Zeytech.GelirGiderTakip.Cekirdek\Arayuzler"
if exist "%BASE%Zeytech.GelirGiderTakip.Cekirdek\Servisler" rd /s /q "%BASE%Zeytech.GelirGiderTakip.Cekirdek\Servisler"
if exist "%BASE%Zeytech.GelirGiderTakip.Cekirdek\Class1.cs" del /f    "%BASE%Zeytech.GelirGiderTakip.Cekirdek\Class1.cs"

if exist "%BASE%Zeytech.GelirGiderTakip.Veri\bin"     rd /s /q "%BASE%Zeytech.GelirGiderTakip.Veri\bin"
if exist "%BASE%Zeytech.GelirGiderTakip.Veri\obj"     rd /s /q "%BASE%Zeytech.GelirGiderTakip.Veri\obj"
if exist "%BASE%Zeytech.GelirGiderTakip.Veri\Depolar" rd /s /q "%BASE%Zeytech.GelirGiderTakip.Veri\Depolar"
if exist "%BASE%Zeytech.GelirGiderTakip.Veri\Class1.cs" del /f  "%BASE%Zeytech.GelirGiderTakip.Veri\Class1.cs"

if exist "%BASE%Zeytech.GelirGiderTakip.Raporlar\bin"      rd /s /q "%BASE%Zeytech.GelirGiderTakip.Raporlar\bin"
if exist "%BASE%Zeytech.GelirGiderTakip.Raporlar\obj"      rd /s /q "%BASE%Zeytech.GelirGiderTakip.Raporlar\obj"
rem Sablonlar klasoru rapor taslaklarini icerir - silinmeyecek
if exist "%BASE%Zeytech.GelirGiderTakip.Raporlar\Class1.cs" del /f   "%BASE%Zeytech.GelirGiderTakip.Raporlar\Class1.cs"

if exist "%BASE%Zeytech.GelirGiderTakip.UI\bin"              rd /s /q "%BASE%Zeytech.GelirGiderTakip.UI\bin"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\obj"              rd /s /q "%BASE%Zeytech.GelirGiderTakip.UI\obj"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\GorunumModelleri" rd /s /q "%BASE%Zeytech.GelirGiderTakip.UI\GorunumModelleri"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\Donusturuculer"   rd /s /q "%BASE%Zeytech.GelirGiderTakip.UI\Donusturuculer"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\Kaynaklar"        rd /s /q "%BASE%Zeytech.GelirGiderTakip.UI\Kaynaklar"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\MainWindow.xaml"    del /f "%BASE%Zeytech.GelirGiderTakip.UI\MainWindow.xaml"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\MainWindow.xaml.cs" del /f "%BASE%Zeytech.GelirGiderTakip.UI\MainWindow.xaml.cs"
if exist "%BASE%Zeytech.GelirGiderTakip.UI\AssemblyInfo.cs"   del /f  "%BASE%Zeytech.GelirGiderTakip.UI\AssemblyInfo.cs"

echo.
echo [1.5/3] Eski veritabani ve ayar dosyalari siliniyor (Temiz Kurulum)...
if exist "%APPDATA%\Zeytech.GelirGiderTakip" rd /s /q "%APPDATA%\Zeytech.GelirGiderTakip" >nul 2>&1
if exist "%APPDATA%\Eytech.GelirGiderTakip"  rd /s /q "%APPDATA%\Eytech.GelirGiderTakip"  >nul 2>&1
echo    TAMAM - Tum eski veriler ve veritabani silindi (Temiz kurulum hazir).
echo.

echo [1.6/3] Uygulama logolari ve ikonlari guncelleniyor...
if not exist "%BASE%logo\logo 1.png" goto NoLogo
copy /y "%BASE%logo\logo 1.png" "%BASE%Zeytech.GelirGiderTakip.UI\Assets\logo1.png" > nul
copy /y "%BASE%logo\logo 1.png" "%BASE%Zeytech.GelirGiderTakip.UI\Assets\app_icon.png" > nul

rem PNG dosyasini Windows Explorer icin ICO formatina donustur
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Drawing; $src = [System.Drawing.Image]::FromFile('%BASE%logo\logo 1.png'); $bmp = New-Object System.Drawing.Bitmap(256, 256); $g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::Transparent); $w = $src.Width; $h = $src.Height; $ratio = [Math]::Min(256 / $w, 256 / $h); $newW = [int]($w * $ratio); $newH = [int]($h * $ratio); $posX = [int]((256 - $newW) / 2); $posY = [int]((256 - $newH) / 2); $g.DrawImage($src, $posX, $posY, $newW, $newH); $ms = New-Object System.IO.MemoryStream; $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $pngBytes = $ms.ToArray(); $pngSize = $pngBytes.Length; $g.Dispose(); $bmp.Dispose(); $src.Dispose(); $b0 = $pngSize %% 256; $b1 = [math]::Floor($pngSize / 256) %% 256; $b2 = [math]::Floor($pngSize / 65536) %% 256; $b3 = [math]::Floor($pngSize / 16777216) %% 256; $header = [byte[]] @(0,0,1,0,1,0,0,0,0,0,1,0,32,0,$b0,$b1,$b2,$b3,22,0,0,0); $icoBytes = New-Object byte[] (22 + $pngSize); [System.Buffer]::BlockCopy($header, 0, $icoBytes, 0, 22); [System.Buffer]::BlockCopy($pngBytes, 0, $icoBytes, 22, $pngSize); [System.IO.File]::WriteAllBytes('%BASE%Zeytech.GelirGiderTakip.UI\Assets\app_icon.ico', $icoBytes)"

echo    TAMAM - Logo 1 ve Masaustu ikonu (app_icon.ico) uygulandi.
goto LogoDone

:NoLogo
echo    UYARI - "%BASE%logo\logo 1.png" bulunamadi! Varsayilan logolar kullanilacak.

:LogoDone
echo.

echo [2/3] Portable EXE olusturuluyor (Release)...
dotnet publish "%BASE%Zeytech.GelirGiderTakip.UI\Zeytech.GelirGiderTakip.UI.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=none ^
    -p:DebugSymbols=false ^
    -p:UseSharedCompilation=false ^
    -p:BuildInParallel=false ^
    -m:1 ^
    /nodeReuse:false ^
    -o "%PUBLISH%" ^
    --nologo

if errorlevel 1 (
    echo.
    echo HATA: Publish basarisiz! Yukaridaki hatalari inceleyin.
    pause
    exit /b 1
)
echo    TAMAM - Portable EXE olusturuldu.
echo.

echo [3/3] Sonuc:
echo ================================================
echo  EXE Konumu:
echo  %PUBLISH%\Zeytech.GelirGiderTakip.exe
echo ================================================
echo.
echo  NOT: Bu EXE kurulum gerektirmez. Herhangi bir
echo  Windows bilgisayara kopyalanip calistirilabilir.
echo.
echo  Veritabani: AppData\Roaming\Zeytech.GelirGiderTakip\Finans.db
echo  (ilk acilista otomatik olusturulur)
echo.

explorer "%PUBLISH%"
pause

