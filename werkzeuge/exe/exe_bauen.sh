#!/bin/bash
# Baut die Windows-Exe von Uprise (R26-2, Norman 19.12.2026): eine einzelne Datei build/windows/Uprise.exe
# mit Logo (godot/icon.ico) und eingebetteten .NET-Dateien. Braucht Godot 4.7.2 .NET und dessen
# Exportvorlage windows_release_x86_64.exe unter ~/.local/share/godot/export_templates/4.7.2.stable.mono/.
# Aufruf: werkzeuge/exe/exe_bauen.sh /pfad/zu/Godot_v4.7.2-stable_mono_linux.x86_64
set -e
G="${1:?Pfad zur Godot-Programmdatei angeben}"
cd "$(dirname "$0")/../.."
"$G" --headless --path godot --import > /dev/null 2>&1 || true
rm -rf build/windows && mkdir -p build/windows
"$G" --headless --path godot --export-release "Windows" ../build/windows/Uprise.exe > build/export.log 2>&1
ls -la build/windows/Uprise.exe
