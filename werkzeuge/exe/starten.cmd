@echo off
rem Startet Uprise (R26-2). Liegt ein neuer Stand in Teilen da, wird er erst zusammengesetzt und geprueft.
rem Jeder Fehler erscheint als Fenster, weil dieses Skript selbst minimiert laeuft (29.12.2026).
rem Meldungen ohne Umlaute, Klammern und Hochkommas halten: cmd und PowerShell verstehen sie sonst falsch.
setlocal
cd /d "%~dp0"
if not exist "Uprise.exe.teil00" goto starten

copy /b /y "Uprise.exe.teil*" "Uprise.exe.neu" >nul
if errorlevel 1 (
  set "MELDUNG=Die neue Version konnte nicht zusammengesetzt werden. Ist auf dem Laufwerk noch genug Platz? Es startet die bisherige Version."
  goto fehler
)

rem Pruefsumme vergleichen, wenn eine mitgeliefert wurde.
if not exist "Uprise.exe.sha256" goto tauschen
set "SOLL="
set "IST="
set /p SOLL=<"Uprise.exe.sha256"
for /f "skip=1 delims=" %%H in ('certutil -hashfile "Uprise.exe.neu" SHA256') do if not defined IST set "IST=%%H"
if /i "%IST: =%"=="%SOLL%" goto tauschen
set "MELDUNG=Die neue Version ist nicht komplett angekommen. Bitte dem Team Bescheid geben. Es startet die bisherige Version."
goto fehler

:tauschen
move /y "Uprise.exe.neu" "Uprise.exe" >nul
if errorlevel 1 (
  del /q "Uprise.exe.neu" 2>nul
  set "MELDUNG=Die neue Version konnte nicht eingesetzt werden. Wahrscheinlich ist Uprise noch offen. Bitte das Spiel beenden und noch einmal starten."
  goto melden
)
del /q "Uprise.exe.teil*" "Uprise.exe.sha256" 2>nul

:starten
if not exist "Uprise.exe" (
  set "MELDUNG=Die Spieldatei Uprise.exe fehlt. Bitte dem Team Bescheid geben."
  goto melden
)
start "" "%~dp0Uprise.exe"
if errorlevel 1 (
  set "MELDUNG=Windows konnte Uprise.exe nicht starten. Bitte dem Team Bescheid geben."
  goto melden
)
exit /b 0

:fehler
del /q "Uprise.exe.neu" 2>nul
call :fenster
goto starten

:melden
call :fenster
exit /b 1

:fenster
powershell -NoProfile -Command "[void](New-Object -ComObject WScript.Shell).Popup($env:MELDUNG, 0, 'Uprise', 4144)"
exit /b 0
