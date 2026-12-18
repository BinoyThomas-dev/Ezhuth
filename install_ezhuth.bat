@echo off
setlocal EnableDelayedExpansion
title Ezhuth (എഴുത്ത്) - Standalone Open-Source Installer v1.6.1

echo =====================================================================
echo   Ezhuth (Malayalam ^& English Open-Source Typing Suite) - Setup v1.6.1
echo   Developed by Binoy Thomas (MIT Open Source License)
echo =====================================================================
echo.

:: Stop any running Ezhuth instances so executables can be updated cleanly
taskkill /F /IM Ezhuth.exe >nul 2>&1
taskkill /F /IM EzhuthEditor.exe >nul 2>&1

set "SRC_DIR=%~dp0"
set "INSTALL_DIR=C:\Ezhuth"

set "CSC="
if exist "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" (
    set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
) else if exist "%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" (
    set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if "%CSC%"=="" (
    echo [ERROR] Built-in .NET Framework 4.0 C# compiler ^(csc.exe^) was not found.
    pause
    exit /b 1
)

echo [1/5] Preparing installation directory: %INSTALL_DIR%
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"
if not exist "%INSTALL_DIR%\convertor" mkdir "%INSTALL_DIR%\convertor"
if not exist "%INSTALL_DIR%\dict" mkdir "%INSTALL_DIR%\dict"
if not exist "%INSTALL_DIR%\fonts\malayalam" mkdir "%INSTALL_DIR%\fonts\malayalam"
if not exist "%INSTALL_DIR%\fonts\english" mkdir "%INSTALL_DIR%\fonts\english"
if not exist "%INSTALL_DIR%\src" mkdir "%INSTALL_DIR%\src"

echo [2/5] Copying layouts, dictionaries, snippets, converters, icons, charts, and 25 open-source fonts...
del /Q "%INSTALL_DIR%\*4C*.ini" >nul 2>&1
copy /Y "%SRC_DIR%BASE.INI" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%*.ini" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%*.config" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%Ignore.txt" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%UnicodetoASCIIML.txt" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%Ezhuth.ico" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%Ezhuth.svg" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%Ezhuth.png" "%INSTALL_DIR%\" >nul
copy /Y "%SRC_DIR%Script.pdf" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%Inscript.pdf" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%README.md" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%LICENSE" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%ezhuth.bat" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%build_exe.bat" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%uninstall_ezhuth.bat" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%install_more_fonts.ps1" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%sign_ezhuth.ps1" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%CHANGELOG.md" "%INSTALL_DIR%\" >nul 2>&1
copy /Y "%SRC_DIR%convertor\*.*" "%INSTALL_DIR%\convertor\" >nul
copy /Y "%SRC_DIR%dict\*.*" "%INSTALL_DIR%\dict\" >nul
copy /Y "%SRC_DIR%fonts\FONTS_CATALOG.json" "%INSTALL_DIR%\fonts\" >nul
copy /Y "%SRC_DIR%fonts\malayalam\*.*" "%INSTALL_DIR%\fonts\malayalam\" >nul
copy /Y "%SRC_DIR%fonts\english\*.*" "%INSTALL_DIR%\fonts\english\" >nul
copy /Y "%SRC_DIR%src\*.cs" "%INSTALL_DIR%\src\" >nul

echo [3/5] Building native standalone Ezhuth.exe and EzhuthEditor.exe (v1.6.1)...
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%INSTALL_DIR%\Ezhuth.ico" /out:"%INSTALL_DIR%\Ezhuth.exe" ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Configuration.dll ^
    "%INSTALL_DIR%\src\AssemblyInfo.cs" "%INSTALL_DIR%\src\EzhuthEngine.cs" "%INSTALL_DIR%\src\EzhuthFeatures.cs" "%INSTALL_DIR%\src\Ezhuth.cs"
if errorlevel 1 (
    echo [ERROR] Failed to compile Ezhuth.exe
    pause
    exit /b 1
)

"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%INSTALL_DIR%\Ezhuth.ico" /out:"%INSTALL_DIR%\EzhuthEditor.exe" ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Configuration.dll ^
    "%INSTALL_DIR%\src\AssemblyInfo.cs" "%INSTALL_DIR%\src\EzhuthEngine.cs" "%INSTALL_DIR%\src\EzhuthFeatures.cs" "%INSTALL_DIR%\src\EzhuthEditor.cs"
if errorlevel 1 (
    echo [ERROR] Failed to compile EzhuthEditor.exe
    pause
    exit /b 1
)

echo [3.5/5] Signing Ezhuth.exe and EzhuthEditor.exe as "Blue Moon foundation"...
powershell -NoProfile -ExecutionPolicy Bypass -File "%INSTALL_DIR%\sign_ezhuth.ps1" -TargetDir "%INSTALL_DIR%"

echo [4/5] Installing all 25 bundled open-source Malayalam ^& English fonts (per-user)...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$userFonts = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Fonts'; " ^
  "if (-not (Test-Path $userFonts)) { New-Item -ItemType Directory -Path $userFonts -Force | Out-Null }; " ^
  "$regPath = 'HKCU:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts'; " ^
  "Get-ChildItem -Path '%INSTALL_DIR%\fonts' -Recurse -Include *.ttf,*.otf | ForEach-Object { " ^
  "  $dest = Join-Path $userFonts $_.Name; " ^
  "  Copy-Item $_.FullName $dest -Force; " ^
  "  $label = $_.BaseName + ' (TrueType)'; " ^
  "  if ($_.Extension -eq '.otf') { $label = $_.BaseName + ' (OpenType)' }; " ^
  "  New-ItemProperty -Path $regPath -Name $label -Value $dest -PropertyType String -Force | Out-Null " ^
  "}"

echo [5/5] Creating Desktop shortcuts with custom Ezhuth icon...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ws = New-Object -ComObject WScript.Shell; " ^
  "$desk = [Environment]::GetFolderPath('Desktop'); " ^
  "$s1 = $ws.CreateShortcut((Join-Path $desk 'Ezhuth.lnk')); " ^
  "$s1.TargetPath = '%INSTALL_DIR%\Ezhuth.exe'; $s1.WorkingDirectory = '%INSTALL_DIR%'; $s1.IconLocation = '%INSTALL_DIR%\Ezhuth.ico,0'; $s1.Save(); " ^
  "$s2 = $ws.CreateShortcut((Join-Path $desk 'Ezhuth Editor.lnk')); " ^
  "$s2.TargetPath = '%INSTALL_DIR%\EzhuthEditor.exe'; $s2.WorkingDirectory = '%INSTALL_DIR%'; $s2.IconLocation = '%INSTALL_DIR%\Ezhuth.ico,0'; $s2.Save();"

echo.
echo =====================================================================
echo   Installation Complete! (Ezhuth v1.6.1)
echo   Installed to: %INSTALL_DIR%
echo =====================================================================
echo.
start "" "%INSTALL_DIR%\Ezhuth.exe"
pause
