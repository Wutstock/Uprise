# Die Spiel-Exe bauen (T-191, R26-2)

**Entscheidung Norman 19.12.2026 (R26-2): „Exe-Ordner auf deinem PC“.** Nach jedem fertigen Stand baut das Team
die Exe und legt sie nach `F:\GitHub\Uprise\build\windows\Uprise.exe`. Auf dem Desktop liegt eine Verknüpfung
„Uprise“ mit dem Logo. **Norman 19.12. nachträglich:** kein eigener Ordner neben dem Repo, alles bleibt in `F:\GitHub\Uprise`; `build/` steht in `.gitignore`, landet also nicht auf GitHub. Norman muss nichts tun; `Sandkasten_starten.cmd` bleibt für Notfälle.

## Was die Exe ist
- **Eine einzige Datei** (`Uprise.exe`, etwa 190 MB): Spiel, Bilder, Daten und .NET stecken darin
  (Exporteinstellung `dotnet/embed_build_outputs`). Später für Steam genauso verwendbar.
- **Logo:** `godot/icon.png` (Pixelbild 32×32, auf 256 vergrößert) und `godot/icon.ico` (Fenster, Taskleiste,
  Exe-Symbol). Gezeichnet von Emre, Entwurf; Feinschliff, wenn Norman möchte.
- **Spielstände und Einstellungen** bleiben, wo sie waren (`%APPDATA%\Godot\app_userdata\Uprise`). Exe und Start
  über die CMD teilen sich also dieselben Spielstände.
- Versionsnummer in den Dateieigenschaften: kommt aus `src/Uprise.Core/Daten/version.json` (Regel: `docs/Versionen.md`), der Exe-Bau trägt sie ein.

## So baut das Team (Felix)
1. `werkzeuge/exe/exe_bauen.sh <Godot-Programm>` (Linux-Godot 4.7.2 .NET mit Windows-Exportvorlage).
2. Die Übertragung auf Normans PC schafft höchstens 25 MB je Datei. Darum: `split -b 24000000 -d -a 2 build/windows/Uprise.exe Uprise.exe.teil`
   und die Teile `Uprise.exe.teil00 …` nach `F:\GitHub\Uprise\build\windows` legen, dazu `icon.ico` und `werkzeuge/exe/starten.cmd`.
   Außerdem die Prüfsumme mitgeben: `sha256sum build/windows/Uprise.exe | cut -d' ' -f1 > Uprise.exe.sha256`. Reihenfolge: Prüfsumme zuerst, dann die Teile.
3. Die Desktop-Verknüpfung „Uprise“ (Logo) startet `starten.cmd` unsichtbar (minimiert): Liegen neue Teile da, setzt sie
   sie einmal zur `Uprise.exe` zusammen, löscht die Teile und startet das Spiel. Danach startet nur noch die Exe.
   Später bei Steam fällt das weg, dort lädt Steam die ganze Exe.
   Scheitert etwas (Platz, unvollständige Teile, Spiel noch offen), zeigt `starten.cmd` ein Fenster mit dem Grund.
   Die Verknüpfung immer auf Normans PC von Windows selbst erzeugen lassen und einmal testweise starten; eine im Container
   gebaute `.lnk` war am 29.12.2026 defekt, das Spiel startete nicht.
4. Kurz prüfen: Startet das Hauptmenü? (Gegenprobe im Container mit einem Linux-Export.)

## Für Steam später
- Steam startet einfach diese Exe. Dazu kommen später Steam-Anbindung (Erfolge, Cloud-Spielstände) und eine
  digitale Signatur. Beides braucht erst einen Steam-Partnerzugang (Designreferenz, Vertrieb).
