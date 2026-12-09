# Uprise

Arbeitstitel des Spiels; Titel-Favorit: **Uprise: Check-In to Skyline**.

Ein Spielprojekt mit **Godot 4** und **C#**.

## Wo liegt was?

| Ordner | Inhalt |
|---|---|
| `godot/` | Das Godot-Projekt: Darstellung, Kamera, Leisten (`godot/Darstellung/`) |
| `src/Uprise.Core/` | Der Spielkern ohne Godot: Bauteile, Raster, Prüfungen, Spielstand, Materialwerte |
| `tests/Uprise.Core.Tests/` | Automatische Prüfungen des Kerns |
| `docs/` | Baupläne, Prüfprotokolle, Notizen |

## Starten und prüfen

- **Spielen:** Doppelklick auf `Sandkasten_starten.cmd` (baut das Spiel und startet Godot 4.7.2 aus `F:\Godot\`).
- **Prüfen:** `pruefen.cmd` führt alle Kern-Tests und eine automatische Eingabeprobe im Spiel aus. Am Ende steht `PRUEFUNG OK`.

Aktueller Stand: **Stufe 0.3 Zeit, Versagen, Boden und Fundament**, siehe `docs/Bauplan_Stufe_0_3.md` und
`docs/Pruefprotokoll_Stufe_0_3.md`. Im Spiel: Uhr oben rechts (startet in Pause; **Q** = Pause, **1 2 3** = Tempo, **Leertaste** = zur letzten Meldung),
Werkzeuge „Fundament“ (Tiefe 1–3 m) und „Probebohrung“, Schalter „Boden zeigen“, „Trümmer räumen“.
Überlast knarzt und bricht nach einer Weile, weicher Boden gibt nach. Frühere Stufen: `docs/Bauplan_Stufe_0_2.md`
(Statik, Taste **T** und **V**, „Testlast“, „Beispiel laden …“) und `docs/Bauplan_Stufe_0_1.md`.

## Konzept und Designreferenz

Das Spielkonzept und die Designreferenz liegen **nicht** in diesem Repo, sondern im Drive:

`G:\SN Service & Technik\11_Spielprojekte\Tower_Architect`

## Sicherung

Dieses Repo liegt lokal unter `F:\GitHub\Uprise` und als privates Repo auf GitHub
(`Wutstock/Uprise`). Jeder Commit mit anschließendem Push ist eine Sicherung des Standes.
