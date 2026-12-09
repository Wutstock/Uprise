@echo off
rem Prueft den Stand: Kern-Tests und automatische Eingabeprobe im Spiel.
rem Ergebnis steht am Ende: "PRUEFUNG OK" oder "PRUEFUNG FEHLER".
cd /d "%~dp0"
dotnet test tests\Uprise.Core.Tests -nologo -v q
if errorlevel 1 exit /b 1
cd godot
dotnet build Uprise.csproj -nologo -v q
if errorlevel 1 exit /b 1
rem Neue oder geaenderte Bilder (godot/grafik) einlesen lassen, sonst findet das Spiel sie nicht.
"F:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path . --import >nul 2>&1
"F:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path . -- --eingabeprobe
