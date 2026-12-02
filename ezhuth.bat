@echo off
:: Ezhuth (എഴുത്ത്) Local Launcher (open-source replacement for lipika.bat — no remote telemetry)
set "APP_DIR=%~dp0"
if exist "%APP_DIR%Ezhuth.exe" (
    start "" "%APP_DIR%Ezhuth.exe"
) else if exist "C:\Ezhuth\Ezhuth.exe" (
    start "" "C:\Ezhuth\Ezhuth.exe"
) else (
    echo Ezhuth.exe is not built yet. Running install_ezhuth.bat...
    call "%APP_DIR%install_ezhuth.bat"
)
