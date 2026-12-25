@echo off
title CinemaBooking AngularJS Frontend (http://localhost:3000)
cd /d "%~dp0"
echo Dang khoi dong CinemaBooking AngularJS Frontend...
where node >nul 2>nul
if %errorlevel% neq 0 (
    echo [LOI] Khong tim thay Node.js tren may. Hay cai Node.js hoac mo bang VS Code Live Server!
    pause
    exit /b 1
)
start "" http://localhost:3000
node server.js
pause
