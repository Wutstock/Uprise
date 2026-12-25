# Paket „Lebendige Baustelle und Klangwelt“

Stand 25.12.2026 · Auftrag Norman 25.12.2026 08:38 („Ja bitte so umsetzen“) · OF-041

## Was es jetzt gibt

| Teil | Was man sieht/hört | Gebaut | Geprüft |
|---|---|---|---|
| Bauarbeiter | Je Baustelle 2 Arbeiter mit Helm und Warnweste: einer hämmert, einer trägt Bretter hin und her | Emre (Bild), Felix (Kern) | Leyla |
| Gerüst | Wächst mit dem Baufortschritt von unten nach oben (Start 30 %) | Emre | Felix |
| Ofenrauch | Rauch aus einem kleinen Schornstein auf dem Dach über jedem brennenden Holzofen (Herbst/Winter) | Felix | Emre |
| Funken | Kurze Funkenschauer an überlasteten Stromkabeln („Stromkabel zu dünn“) | Felix | Emre |
| Einsturzstaub | Staubwolke an der Einsturzstelle, mehr Trümmer = mehr Staub, verfliegt in 3,5 s | Felix | Emre |
| Raumgeräusche | Küchengeklapper (Imbiss/Restaurant 7–22 Uhr), Ofenknistern, Technik-Summen; lauter mit mehr Räumen, gedeckelt | Felix (Kern), Emre (Klang) | Leyla |
| Draußen | Vögel tagsüber (je Jahreszeit, leiser bei Schlechtwetter), Grillen in Sommernächten | Felix, Emre | Leyla |
| Baustellengeräusche | Hämmern, bei Holz auch Sägen, bei Stahl Schweißen | Felix, Emre | Leyla |
| Warnzeichen | Holz knarzt hörbar, sobald ein Bauteil in die Warnzone kommt | Felix | Leyla |
| Aufzug-Pling, Bus | Pling bei fahrendem Aufzug (nach Gästezahl), Busgeräusch bei Busankunft | Felix | Leyla |

Alle Klänge werden vom Werkzeug `werkzeuge/ton/toene.py` erzeugt (keine fremden Dateien, keine Lizenzfragen).
Werte stehen in `src/Uprise.Core/Daten/klangwelt.json`, `toene.json` und `effekte.json`.

## Tests

Prüffälle 133–135 (`KlangweltTests`): Baugeräusch je Material, Raumgeräusche mit Grenzen, Vögel/Grillen; dazu Pling und „jeder Klang hat eine Datei“.
Prüffälle 136–139 (`EffekteTests`): Bauarbeiter an der Baustelle + Gerüst wächst, Rauch aus dem Dach, Funken nur stoßweise, Staub wächst mit Trümmern und verfliegt.

Probefoto-Hilfen: `--fensterzu` (Verwaltungsfenster zu), `--staub=X0,X1,TONNEN`.

## Hinweise

- Sicherungen gibt es seit R17-2 nicht mehr; Funken hängen deshalb an der Überlast, nicht an Sicherungen.
- Musik: **R37 Norman 25.12.2026 „Gut, so ins Spiel“ ✅.** Tagstück 6–21 Uhr, Nachtstück 21–6 Uhr (im Sandkasten immer Tag), nach jedem Durchlauf 20 s Pause, beim Wechsel 4 s ausblenden. Eigener Regler „Musik“ (Start 60 %). Kern `Ton/Musikwahl.cs`, Werte `toene.json` → `musik`. Dateien `godot/musik/tag.ogg`, `nacht.ogg` aus `python3 werkzeuge/ton/musik.py --spiel`. Prüffall 140 + Bedienprobe „Musik läuft“. Gebaut Felix (Technik) und Emre (Klang), geprüft Leyla.
- Später, nicht in diesem Paket: Fassade, mehr Figuren, Zimmereinrichtung.
