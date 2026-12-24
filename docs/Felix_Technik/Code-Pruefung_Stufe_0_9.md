# Code-Prüfung nach Stufe 0.9: Abgleich mit üblichen Standards

**Datum:** 22.12.2026 · **Prüfer:** Felix (Technik) · **Gegengelesen:** Emre (Verständlichkeit), Leyla (Reihenfolge nach Nutzen)
**Auftrag:** Norman 22.12.2026: Standards für Aufbau, Vorgehen und Optimierung prüfen, Fehlendes in die Stellenakten.
**Geprüft:** Stand `e0d6ea0`, gelesen und im Kern gemessen, nichts umgebaut. Das Zeichnen im laufenden Spiel ist **nicht** gemessen.
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

## 1. Kurz für Norman

Der Aufbau entspricht dem, was für solche Spiele empfohlen wird: Spiellogik getrennt von der Anzeige, Zahlen in Dateien, 526 automatische Tests, alte Spielstände laden weiter. Die Rechnung ist schnell. Wichtigster Fund: Stürzt der PC genau beim Speichern ab, kann dieser Spielstand kaputtgehen.

## 2. Was schon passt ✅

| Punkt | Befund |
|---|---|
| Trennung | Kern ohne Godot, Darstellung zeigt nur an |
| Tests | 526 Kern-Tests grün in 26 s (Release, 22.12.2026) |
| Bildrate egal | `stock_09.json`, 2 Spieltage bei 30, 60 und 144 Bildern/s: Spielstand gleich bis auf Rundung der Uhrzeit (unter 1 Millionstel Minute) |
| Rechenzeit | gleicher Spielstand (38 Bauteile, 15 Räume), Tempo 4: im Mittel höchstens 0,04 ms je Bild; einzelne Ausreißer bis 122 ms, Ursache nicht untersucht (schwanken je Lauf). Größere Türme nicht gemessen |
| Speichern | 2,5 ms für den Inhalt, ohne Festplatte |
| Alte Stände | echte Spielstände aus 0.6 bis 0.9 als Prüffälle |

## 3. Vorschläge, nach Nutzen sortiert

| # | Stelle | Befund | Vorschlag | Aufwand | Status |
|---|---|---|---|---|---|
| D-01 | `godot/Darstellung/Spielstandablage.cs`, `Schreiben` | `File.WriteAllText` schreibt direkt über den alten Stand. Absturz oder Stromausfall dabei kann ihn zerstören. Im Fundament-Modus gibt es nur eine Datei, dort wäre das ganze Spiel weg. | Hilfsdatei schreiben, austauschen, vorigen Stand als `.bak` behalten und beim Laden anbieten | klein | 🔴 |
| D-02 | GitHub | Tests laufen nur, wenn jemand sie startet. Zwei Threads arbeiten inzwischen gleichzeitig. | Kern-Tests bei jedem PR automatisch auf GitHub laufen lassen | klein | 🔴 |
| D-03 | `BauAnsicht._Draw`, `HervorhebungWeiter` | Läuft die Zeit, wird rund neunmal je Sekunde (alle 110 ms) alles neu gezeichnet. `ZeichneRaeume` und die Bauteil-Schleife prüfen nicht, ob etwas im Bild ist. Bei großen Türmen vermutlich die erste Bremse. | Erst mit einem großen Turm messen. Dann: Unsichtbares überspringen, Figuren auf eigene Zeichenfläche | mittel | ✅ 23.12.2026 (Felix, geprüft Emre): gemessen mit `--zeichenmessung=N` (Sandkasten, Stahlbetonrahmen, Räume auf jedem Stockwerk, 10 s bei 4×). In der Cloud (langsamer Software-Grafik): 4 Stockwerke 1,2 ms, 12 Stockwerke 2,7 ms, 20 Stockwerke 5,8 ms je Zeichnung. Räume und Bauteile außerhalb des Bildes werden jetzt übersprungen: 20 Stockwerke 4,6 ms. Kein Problem mehr in Sicht; eigene Zeichenfläche für Figuren erst, wenn Gäste in großen Türmen bremsen. |
| D-04 | `Spielstand.cs` (991 Zeilen), `Hauptszene.cs` (978), `Spielwelt.cs` (759), `Gaestesystem.cs` (689), `Baufirma.cs` (617) | Weit über dem Richtwert von 300 Zeilen; 48 Methoden über 40 Zeilen (grobe Zählung). `Hauptszene` war beim letzten Umbau (C-01) schon einmal Thema. | Zwischen zwei Stufen teilen, zuerst `Spielstand` (je Bereich eine Datei) und `Hauptszene` | mittel bis groß | ✅ 23.12.2026 (Felix, geprüft Leyla): als Teildateien derselben Klasse aufgeteilt, ohne eine Codezeile zu ändern (per Skript nachgezählt). Spielstand 991 → 357 Zeilen + 6 Teile (Geld, Gäste, Betrieb, Bau, Welt, Statik), Hauptszene 978 → 397 + 4 (Eingabe, Verbinden, Anzeige, Prüfhilfen), Spielwelt 759 → 414 + 3 (Aktionen, Tagesablauf, Spielstart), Gästesystem 689 → 400 + 4, Baufirma 617 → 175 + 4. Noch über 300: Konstruktor/_Ready-Verdrahtung; echte Zerlegung in eigene Klassen erst, wenn dort ohnehin gebaut wird. |
| D-05 | Repo-Wurzel | Keine `.editorconfig`, Schreibweise wird nicht automatisch geprüft. | `.editorconfig` anlegen, Regeln schrittweise einschalten (jede Warnung bricht bei uns den Bau) | klein | ✅ 24.12.2026: angelegt, Stilregeln als Hinweis (suggestion) |
| D-06 | `docs/START_HIER.md` | Nennt noch Stufe 0.5/0.6 als aktuell und keine Volldurchsicht. | Beim nächsten Stand aktualisieren | klein | ✅ 24.12.2026: Stand, Baupläne, Exe, Volldurchsicht nachgetragen |

**Bewusst nicht vorgeschlagen:** fester Rechentakt (bringt laut Messung oben nichts), Umstieg auf C++ oder mehrere Rechenkerne, eigenes Datenbank- oder ECS-System. Dafür gibt es derzeit keinen gemessenen Grund.

## 4. Quellen

- Godot: [Szenen aufbauen](https://docs.godotengine.org/en/4.8/tutorials/best_practices/scene_organization.html) · [Optimieren allgemein](https://docs.godotengine.org/en/4.8/tutorials/performance/general_optimization.html) · [CPU](https://docs.godotengine.org/en/4.8/tutorials/performance/cpu_optimization.html) · [Eigenes Zeichnen in 2D](https://docs.godotengine.org/en/4.8/tutorials/2d/custom_drawing_in_2d.html) · [C#-Grundlagen und Leistung](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_basics.html) · [C#-Signale](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_signals.html)
- Microsoft: [Code-Analyse](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/overview) · [File.Replace](https://learn.microsoft.com/dotnet/api/system.io.file.replace)
- Spielstände: [Sicher schreiben, Sicherung, Umwandlung](https://uhiyama-lab.com/en/notes/unity/unity-save-data-versioning-migration/) (Unity, gilt für C# genauso)
- Balance: [How to tune a simulation game](https://gamedeveloper.com/design/how-to-tune-a-simulation-game)
- Barrierefreiheit: [Game Accessibility Guidelines, Basis](https://gameaccessibilityguidelines.com/basic/)
- Steam: [Next Fest](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest)

Die Regeln zu Aufräumtermin, neuen Godot-Fassungen, Fehlermeldungen und „eine Stellschraube auf einmal“ sind Erfahrungswerte des Teams, keine Zitate aus diesen Quellen.
