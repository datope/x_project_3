@echo off
:: Отключаем вывод лишнего, чтобы консоль была чистой
setlocal enabledelayedexpansion

:: ПУТИ (ОБЯЗАТЕЛЬНО В КАВЫЧКАХ)
set "SBOX_EXE=C:\sbox_server\sbox_bin\sbox-server.exe"
set "PROJECT_PATH=C:\sbox_server\game_code\xproject.sbproj"
set "MAP=thieves.rpdowntown3t"
set "HOSTNAME=[RU/UA] X-PROJECT | DOWNTOWN RPG"

:loop
cls
echo ======================================================
echo   X-PROJECT SERVER STARTER (s^&box 2026)
echo ======================================================
echo [%date% %time%] --- Updating from Git ---
cd /d "C:\sbox_server\game_code"
git pull

echo [%date% %time%] --- Starting Game Server ---
:: Запускаем сервер и ЖДЕМ его завершения
:: Используем ^ перед & чтобы батник не сошел с ума
"%SBOX_EXE%" +game "%PROJECT_PATH%" %MAP% +hostname "%HOSTNAME%"

echo.
echo [%date% %time%] --- SERVER CRASHED OR CLOSED ---
echo Restarting in 10 seconds... (Press Ctrl+C to stop)
timeout /t 10
goto loop
