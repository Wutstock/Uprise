@echo off
rem Startet den Bau-Sandkasten (Stufe 0.1): erst bauen, dann Godot starten.
cd /d "%~dp0godot"
dotnet build Uprise.csproj -nologo -v q
if errorlevel 1 (
  echo Bauen fehlgeschlagen.
  pause
  exit /b 1
)
rem Bilder (godot/grafik) einlesen lassen, falls neu.
"F:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path . --import >nul 2>&1
start "" "F:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" --path .
