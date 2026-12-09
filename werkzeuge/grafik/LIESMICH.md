# Pixelgrafik von Uprise (Emre, Stufe 0.4)

Die ganze Spielgrafik wird von einem Programm **gezeichnet**, nicht von Hand gemalt. Vorbild ist die freigegebene
Probegrafik OF-028 (Drive: `Art_konzept/Probegrafik_OF-028`): gleiche Farben, gleiches Licht, gleicher Maßstab
(1 m = 32 Bildpunkte, ein Raum ist 2,5 m = 80 Bildpunkte hoch).

## Neu zeichnen

```
python werkzeuge/grafik/grafik_zeichnen.py
```

Dauer etwa eine Minute. Gleiche Eingabe ergibt immer die gleichen Bilder. Danach `pruefen.cmd` laufen lassen: Es
liest neue Bilder in Godot ein und prüft, dass zu jeder Raumart, jeder Gästeklasse und jedem Material Grafik da ist.
Nötig ist Python 3 mit Pillow (`pip install pillow`).

**Wann neu zeichnen?** Wenn in `src/Uprise.Core/Daten/raumarten.json` eine Raumart oder in `gaeste.json` eine
Gästeklasse dazukommt (der Test `GrafikTests` meldet das), oder wenn sich am Aussehen etwas ändern soll.

## Was entsteht (`godot/grafik/`)

| Datei | Inhalt |
|---|---|
| `raeume/<raumart>.png` | Jede Raumart in jeder Breite von der Mindestbreite bis 10 m, je **2 Einrichtungen** und **4 Zustände** (neu, gebraucht, verwittert, kaputt). Ganz rechts ein 1-m-Wandstück für Räume über 10 m |
| `gaeste.png` | 8 Rucksacktouristen (Rucksack, oft kurze Hose) und 8 Standardgäste (Koffer, oft Krawatte) |
| `kacheln/*.png` | Bauteile je Material (Stütze/Wand, Träger, Decke mit Zwischenboden, Fundament), Baugerüst, Erde, Gras, Landschaft |
| `grafik.json` | Verzeichnis: wo im Bild welcher Ausschnitt liegt, ab welchem Zustand welche Stufe gezeigt wird |

## Regeln, die die Bilder einhalten

- **Möbel springen nicht:** Die Anordnung hängt nur von Raumart, Breite und Einrichtung ab, nicht vom Zustand. Ein
  Zimmer altert also an Ort und Stelle (Flecken, abgelöste Tapete, Spinnweben, Moos, Kakerlaken; kaputt: Loch in der
  Wand, Eimer unter dem Tropfen, Licht aus, Bett eingesackt).
- **Die Tapete bleibt:** Die Wand hängt nur von Raumart und Einrichtung ab.
- **Einrichtung im Spiel:** Raum-Nummer modulo 2. **Zustandsstufe:** ab 75 % neu, ab 40 % gebraucht, darunter
  verwittert, „kaputt“ immer kaputt (Schwellen in `grafik.json`, reine Anzeige, keine Spielregel).
- **Stützen am Rand:** Möbel halten 4 Bildpunkte Abstand zur Raumkante, weil dort die Stützen gezeichnet werden.

## Aufbau des Programms

| Datei | Aufgabe |
|---|---|
| `pixel.py` | Leinwand, Farbrampen, Licht (gestufte Bänder wie Probe OF-028) |
| `moebel.py` | Möbel und Kleinkram, je eine Funktion |
| `raeume.py` | Wand, Abnutzung und Einrichtung je Raumart |
| `figuren.py` | Gästefiguren |
| `bauteile.py` | Kacheln für Bauteile, Gerüst, Erde, Gras, Landschaft |
| `grafik_zeichnen.py` | Ruft alles auf, schreibt Bilder und Verzeichnis |

Im Spiel liest `godot/Darstellung/Grafik/Grafiksatz.cs` das Verzeichnis; `BauAnsicht.Grafik.cs` zeichnet damit.
Fehlt die Grafik, zeichnet das Spiel die alten Platzhalter.
