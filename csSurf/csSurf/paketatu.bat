@echo off
REM ==========================================
REM csSurf: Windows-erako .exe paketea sortu
REM ==========================================
REM Emaitza: publish\csSurf-win-x64\csSurf.exe (+ karpeta osoa .zip batean)
REM .NET eta Windows App SDK barnean doaz (self-contained), beraz beste
REM ordenagailu batean ez da ezer instalatu behar.

cd /d "%~dp0"

echo csSurf paketatzen (Release, win-x64)...
dotnet publish csSurf.csproj -f net9.0-windows10.0.19041.0 -c Release -r win-x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -o publish\csSurf-win-x64
if errorlevel 1 (
    echo.
    echo ERROREA: paketatzeak huts egin du. Begiratu goiko mezuak.
    pause
    exit /b 1
)

REM Karpeta osoa zip batean bildu, entregatzeko
powershell -NoProfile -Command "Compress-Archive -Path 'publish\csSurf-win-x64\*' -DestinationPath 'publish\csSurf-win-x64.zip' -Force"

echo.
echo Ondo! Exekutagarria: publish\csSurf-win-x64\csSurf.exe
echo Entregatzeko zip-a:   publish\csSurf-win-x64.zip
pause
