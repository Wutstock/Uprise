#!/bin/bash
# Baut die Windows-Exe von Uprise (R26-2, Norman 19.12.2026): eine einzelne Datei build/windows/Uprise.exe
# mit Logo (godot/icon.ico) und eingebetteten .NET-Dateien. Braucht Godot 4.7.2 .NET und dessen
# Exportvorlage windows_release_x86_64.exe unter ~/.local/share/godot/export_templates/4.7.2.stable.mono/.
# Aufruf: werkzeuge/exe/exe_bauen.sh /pfad/zu/Godot_v4.7.2-stable_mono_linux.x86_64
set -e
G="${1:?Pfad zur Godot-Programmdatei angeben}"
cd "$(dirname "$0")/../.."
# Spielversion fürs Esc-Menü (Norman 22.12.2026): Buildnummer = Zahl der Commits, Datum, Kurz-Commit.
# Versionsnummer aus version.json in die Exe-Eigenschaften (docs/Versionen.md); so bleiben Menü und Exe gleich.
NUMMER="$(sed -n 's/.*"nummer": *"\([0-9.]*\).*/\1/p' src/Uprise.Core/Daten/version.json)"
[ -n "$NUMMER" ] || { echo "Keine Versionsnummer in version.json gefunden"; exit 1; }
sed -i "s/\(application\/\(file\|product\)_version=\)\"[^\"]*\"/\1\"$NUMMER.0\"/" godot/export_presets.cfg
BUILD_JSON=src/Uprise.Core/Daten/build.json
printf '{ "build": %s, "datum": "%s", "commit": "%s" }\n' "$(git rev-list --count HEAD)" "$(date +%d.%m.%Y)" "$(git rev-parse --short HEAD)" > "$BUILD_JSON"
trap 'rm -f "$BUILD_JSON"' EXIT
"$G" --headless --path godot --import > /dev/null 2>&1 || true
rm -rf build/windows && mkdir -p build/windows
"$G" --headless --path godot --export-release "Windows" ../build/windows/Uprise.exe > build/export.log 2>&1
ls -la build/windows/Uprise.exe
