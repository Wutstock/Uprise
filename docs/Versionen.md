# Versionsnummern von Uprise

**Entschieden von Norman am 30.12.2026.** Grundlage ist der gängige Standard [Semantic Versioning](https://semver.org/lang/de/). Verfasst von Felix, gegengelesen von Leyla.

## Aufbau: Haupt . Neben . Korrektur

Die Punkte sind keine Kommas, sie trennen drei einzelne Zähler. Auf 0.9 folgt deshalb 0.10, wie Kapitel 9 und Kapitel 10 in einem Buch.

| Zähler | Beispiel | Wann er steigt |
|---|---|---|
| **Hauptnummer** | **1**.0.0 | 0 heißt „noch in Entwicklung“, 1 ist der Verkaufsstart. Danach nur bei sehr großen Umbauten. |
| **Nebennummer** | 0.**10**.0 | plus 1 bei jedem neuen Paket. Die Korrekturnummer springt auf 0. |
| **Korrekturnummer** | 0.9.**1** | plus 1, wenn nur Fehler behoben oder Kleinigkeiten verbessert werden. |

**Vorabversionen** bekommen ein Wort dahinter: `alpha` (früh und unfertig), `beta` (Inhalt weitgehend fertig, Fehlersuche), `rc.1` (Kandidat für die Veröffentlichung). Reihenfolge: 1.0.0-alpha → 1.0.0-beta → 1.0.0-rc.1 → 1.0.0.

## So setzt das Team die Nummer
1. Die Nummer steht nur in `src/Uprise.Core/Daten/version.json`. Hauptmenü und Esc-Menü lesen sie dort.
2. `werkzeuge/exe/exe_bauen.sh` trägt sie in `godot/export_presets.cfg` ein, also in die Dateieigenschaften der Exe. Wer die Nummer ändert, passt die beiden Zeilen dort gleich mit an; Prüffall 233 wird sonst rot.
3. Jeder Stand, den Norman als Exe bekommt, erhält eine neue Nummer und eine Zeile in der Tabelle unten.

## Vergebene Nummern

| Version | Datum | Inhalt |
|---|---|---|
| 0.9.0 | 30.12.2026 | Stand bis PR 160 (Rückmeldung T-210 bis T-225) |
| 0.9.1 | 30.12.2026 | Versionsnummer im Hauptmenü, eine gemeinsame Stelle für Menü und Exe |
| 0.10.0 | 31.12.2026 | Paket Hochbau mit Stahl, Schritt 1: 150 m, Wind, Windverband, starke Stützen, Baukran |
| 0.11.0 | 01.01.2027 | Paket Bauformen, Schritt 1: Überstand, Eckzimmer, Terrasse |
