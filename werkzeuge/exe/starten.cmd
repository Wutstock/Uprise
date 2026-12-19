@echo off
rem Startet Uprise (R26-2). Liegt ein neuer Stand in Teilen da, wird er erst zusammengesetzt.
cd /d "%~dp0"
if exist "Uprise.exe.teil00" (
  copy /b /y Uprise.exe.teil* Uprise.exe.neu >nul && move /y Uprise.exe.neu Uprise.exe >nul && del /q Uprise.exe.teil*
)
start "" "%~dp0Uprise.exe"
