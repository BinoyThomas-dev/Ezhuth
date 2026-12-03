@echo off
setlocal
title Ezhuth (എഴുത്ത്) v1.5.0 - Portable EXE Builder (MIT Open Source)

taskkill /F /IM Ezhuth.exe >nul 2>&1
taskkill /F /IM EzhuthEditor.exe >nul 2>&1

set "DIR=%~dp0"
set "CSC="
if exist "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" (
    set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
) else if exist "%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" (
    set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if "%CSC%"=="" (
    echo [ERROR] Built-in .NET Framework 4.0 C# compiler ^(csc.exe^) not found.
    pause
    exit /b 1
)

echo Building portable Ezhuth.exe (v1.5.0)...
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%DIR%Ezhuth.ico" /out:"%DIR%Ezhuth.exe" ^
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Configuration.dll ^
    "%DIR%src\AssemblyInfo.cs" "%DIR%src\EzhuthEngine.cs" "%DIR%src\EzhuthFeatures.cs" "%DIR%src\Ezhuth.cs"
if errorlevel 1 ( echo [ERROR] Failed building Ezhuth.exe & pause & exit /b 1 )

echo Building portable EzhuthEditor.exe (v1.5.0)...
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%DIR%Ezhuth.ico" /out:"%DIR%EzhuthEditor.exe" ^
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Configuration.dll ^
    "%DIR%src\AssemblyInfo.cs" "%DIR%src\EzhuthEngine.cs" "%DIR%src\EzhuthFeatures.cs" "%DIR%src\EzhuthEditor.cs"
if errorlevel 1 ( echo [ERROR] Failed building EzhuthEditor.exe & pause & exit /b 1 )

echo.
echo [SUCCESS] Built portable Ezhuth.exe and EzhuthEditor.exe (v1.5.0) in %DIR%
pause
