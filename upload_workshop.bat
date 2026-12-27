@echo off
title Relic Archive - Steam Workshop Upload
echo ==========================================
echo   Relic Archive - Steam Workshop Upload
echo ==========================================
echo.
set "STEAM_USER="
set /p STEAM_USER=Enter your Steam login username: 
if "%STEAM_USER%"=="" (
    echo Username cannot be empty.
    pause
    exit /b 1
)
echo.
echo Starting SteamCMD...
"C:\Users\yus\Downloads\steamcmd.exe" +login "%STEAM_USER%" +workshop_build_item "D:\gitProject\relic-mod\workshop.vdf" +quit
echo.
echo Done. If succeeded, publishedfileid is saved in workshop.vdf.
pause
