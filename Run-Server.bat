@echo off
setlocal
set SBOX_SERVER=C:\sbox_server\sbox_bin\sbox-server.exe
set PROJECT_PATH=C:\sbox_server\game_code\xproject.sbproj
set MAP=thieves.rpdowntown3t
set HOSTNAME="[RU/UA] X-PROJECT | DOWNTOWN RPG"

:loop
echo [%date% %time%] --- Updating from Git ---
git pull

echo [%date% %time%] --- Starting s^&box Dedicated Server ---
if not exist "%SBOX_SERVER%" (
    echo [ERROR] File %SBOX_SERVER% not found! 
    echo Please make sure Step 2 (SteamCMD) finished successfully.
    pause
    exit /b
)
"%SBOX_SERVER%" +game "%PROJECT_PATH%" %MAP% +hostname %HOSTNAME%

echo [%date% %time%] --- Server closed/crashed. Restarting in 10 seconds... ---
timeout /t 10
goto loop
