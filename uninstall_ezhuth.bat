@echo off
title Ezhuth (എഴുത്ത്) - Uninstaller
echo Stopping running Ezhuth processes...
taskkill /F /IM Ezhuth.exe >nul 2>&1
taskkill /F /IM EzhuthEditor.exe >nul 2>&1

echo Removing Desktop shortcuts...
del /Q "%USERPROFILE%\Desktop\Ezhuth.lnk" >nul 2>&1
del /Q "%USERPROFILE%\Desktop\Ezhuth Editor.lnk" >nul 2>&1

echo Removing C:\Ezhuth...
if exist "C:\Ezhuth" rmdir /S /Q "C:\Ezhuth"

echo Ezhuth has been uninstalled. (Installed open-source fonts remain available in Windows Fonts.)
pause
