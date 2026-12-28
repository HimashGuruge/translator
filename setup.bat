@echo off
setlocal EnableExtensions
cd /d "%~dp0"
title Translator - one-click setup
echo ==============================================
echo    Sinhala to English Translator - Setup
echo ==============================================
echo.

REM ---- 0. Required files ----
for %%f in (translator-server.js translator-popup.html sinhala-to-english.html open-translator.vbs translator-hotkey.cs) do (
  if not exist "%~dp0%%f" (
    echo [ERROR] Missing file: %%f
    echo         Run setup.bat from inside the translator folder.
    pause
    exit /b 1
  )
)
echo [OK] All program files found.

REM ---- 1. Node.js (the server needs it) ----
where node >nul 2>nul
if not errorlevel 1 goto node_ok
if exist "%ProgramFiles%\nodejs\node.exe" (
  set "PATH=%ProgramFiles%\nodejs;%PATH%"
  goto node_ok
)
echo [..] Node.js not found - installing now, this may take a few minutes...
where winget >nul 2>nul
if errorlevel 1 (
  echo [ERROR] winget is not available on this PC.
  echo         Install Node.js LTS manually from https://nodejs.org, then run setup.bat again.
  pause
  exit /b 1
)
winget install -e --id OpenJS.NodeJS.LTS --accept-source-agreements --accept-package-agreements
if exist "%ProgramFiles%\nodejs\node.exe" set "PATH=%ProgramFiles%\nodejs;%PATH%"
where node >nul 2>nul
if errorlevel 1 (
  echo [ERROR] Node.js installation did not finish.
  echo         Install it manually from https://nodejs.org, then run setup.bat again.
  pause
  exit /b 1
)
:node_ok
echo [OK] Node.js is ready.

REM ---- 2. Hotkey helper (Ctrl+Alt+T popup) - built with Windows' own compiler ----
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if exist "%CSC%" goto csc_found
echo [ERROR] The Windows compiler csc.exe was not found.
pause
exit /b 1
:csc_found
taskkill /IM translator-hotkey.exe /F >nul 2>nul
"%CSC%" /nologo /target:winexe /out:"%~dp0translator-hotkey.exe" "%~dp0translator-hotkey.cs"
if errorlevel 1 (
  echo [ERROR] Could not build translator-hotkey.exe
  pause
  exit /b 1
)
echo [OK] Hotkey helper built.

REM ---- 3. Auto-start the helper at every login ----
powershell -NoProfile -Command "$s=New-Object -ComObject WScript.Shell; $l=$s.CreateShortcut('%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\Translator Hotkey.lnk'); $l.TargetPath='%~dp0translator-hotkey.exe'; $l.Save()"
echo [OK] Startup shortcut created - the hotkey works automatically after login.

REM ---- 4. Start the helper now ----
start "" "%~dp0translator-hotkey.exe"
ping -n 2 127.0.0.1 >nul

REM ---- 5. Open the app (reuse a running server, or start one) ----
set "PORT="
if exist "%~dp0translator-port.txt" set /p PORT=<"%~dp0translator-port.txt"
if not defined PORT goto start_app
netstat -ano | findstr /c:"LISTENING" | findstr /c:":%PORT% " >nul 2>nul
if errorlevel 1 goto start_app
echo [OK] The server is already running on port %PORT% - opening the app.
start "" rundll32 url.dll,FileProtocolHandler "http://localhost:%PORT%"
goto done

:start_app
echo [..] Starting the app...
start "" wscript "%~dp0open-translator.vbs"

:done
echo.
echo ==============================================
echo    All done! The translator is ready.
echo.
echo    First time after a reset? Your API keys are
echo    not stored in the code. Open Settings in the
echo    app and paste them there (free Gemini keys:
echo    https://aistudio.google.com/app/apikey).
echo ==============================================
pause