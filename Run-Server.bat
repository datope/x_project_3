@echo off
:: Отключаем вывод лишнего, чтобы консоль была чистой
setlocal enabledelayedexpansion

:: ПУТИ (ОБЯЗАТЕЛЬНО В КАВЫЧКАХ)
set "SBOX_EXE=C:\sbox_server\sbox_bin\sbox-server.exe"
set "GAME_ID=teamx.xproject"
set "MAP=meteorlab.driftworld"
set "HOSTNAME=x racing test"
set "SCENE=scenes/racing.scene"

:loop
cls
echo ======================================================
echo   X-PROJECT CLOUD SERVER STARTER (s&box 2026)
echo ======================================================
echo [%date% %time%] --- Updating Launcher from Git ---
cd /d "C:\sbox_server\game_code"
git pull

echo [%date% %time%] --- Starting Cloud Game Server ---
:: Запуск по облачному ID: +game [PackageID] [MapID]
"%SBOX_EXE%" +game %GAME_ID% %MAP% +scene %SCENE% +hostname "%HOSTNAME%"

echo.
echo [%date% %time%] --- SERVER CRASHED OR CLOSED ---
echo Restarting in 10 seconds... (Press Ctrl+C to stop)
timeout /t 10
goto loop
