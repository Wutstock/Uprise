# Kurzkonzept: Figuren und Zimmer

Fassung 0.1 · 25.12.2026 · Emre (Form), geprüft von Leyla (Inhalt)

## 1 Worum es geht
Norman 25.12.2026 hat das Paket „Figuren und Zimmer“ gewählt: mehr Bewegungen und mehr Abwechslung bei der Einrichtung.

Heute laufen Figuren nur (6 Laufbilder) oder stehen. Im Zimmer wandern sie alle paar Sekunden an einen neuen Platz. Jede Zimmerart hat 2 Einrichtungsvarianten in 4 Zustandsstufen (neu bis kaputt). Gäste gibt es in 5 Klassen mit je 8 Personen, das Personal in 5 Berufen.

## 2 Neue Bewegungen (Daumenkino, 4–8 Bilder, DR 1.5)
Das Spiel entscheidet, was eine Figur tut; das Bild zeigt es nur.

| Wer | Neue Bewegung | Wann |
|---|---|---|
| Gäste | **Schlafen** im Bett, kleine „Zzz“ | nachts im eigenen Zimmer (Schlafzeit gibt es schon) |
| Gäste | **Sitzen und essen** am Tisch | im Imbiss und Restaurant |
| Gäste | **Sitzen und schauen** auf dem Sessel | Skylobby, Komfortzimmer mit Sessel |
| Gäste | **Freuen** (kurzer Hüpfer, Herzchen) und **Ärgern** (Fuß aufstampfen) | beim Abreisen, je nach Zufriedenheit |
| Gäste | **Koffer ziehen** beim Ankommen und Abreisen | auf dem Weg zur Rezeption und hinaus |
| Rezeption | **Tippen** am Tresen, **Schlüssel geben** | bei jedem Check-in |
| Hausmeister | **Reparieren** mit Werkzeug, kleine Funken | an kaputten Räumen und Leitungen |
| Reinigung | **Wischen** (Mopp schwingt) | in schmutzigen Zimmern |
| Forscher | **Am Tisch arbeiten**, Glühbirne bei Fortschritt | im Forschungsraum |
| Imbiss | **Kochen**, Pfanne schwenken | während Gäste essen |

Herausgezoomt bleiben die Figuren einfach (nur Stehbild), damit große Türme flüssig laufen.

## 3 Mehr Abwechslung in den Zimmern (Vorschlag, Frage R41-2)
- **4 statt 2 Einrichtungen** je Zimmerart (andere Möbelstellung, Bild an der Wand, Teppich, Pflanze).
- **Farben je Zimmer:** Tapete und Bettwäsche wählt der Zufall aus einer Palette, fest je Zimmer (bleibt nach dem Laden gleich).
- **Spuren der Gäste:** In belegten Zimmern liegt ein offener Koffer oder Rucksack, passend zur Gästeklasse; nach dem Auszug ist das Bett zerwühlt, bis die Reinigung da war.
- **Gute Zimmer sehen gut aus:** Komfortzimmer bekommen eigene Möbel (Sessel, Schrank, Lampe), Standard etwas weniger, einfach nur das Nötigste. Das gibt es teilweise schon; es wird klarer.

Der Spieler wählt die Einrichtung **nicht** selbst (Vorschlag), damit das Spiel schlank bleibt (Leitplanke L15). Eine Wahl je Zimmer mit Aufpreis und kleinem Bonus wäre möglich, kostet aber Bedienung und Balance (Frage R41-2).

## 4 Technik in Kürze (Felix)
- Kern: neue Tätigkeiten (`Tun`: Schlaeft, Isst, Sitzt, Freut, Aergert) und Personalarbeiten als Zustand; Figuren und Farben fest aus der Startzahl, kein Speichern nötig.
- Grafik: `figuren.py` bekommt je Bewegung eine Bildreihe; neue Reihen kommen hinten an, alte Bilder bleiben pixelgleich (wie bei den Gästeklassen). `raeume.py` bekommt Varianten 3 und 4 sowie Farbpaletten.
- Prüffälle (Vorschlag 161–165): Tätigkeit passt zur Uhrzeit und zum Raum, Einrichtung und Farbe bleiben nach dem Laden gleich, Grafik hat jede Bewegung für jede Klasse, Bildrate großer Türme bleibt im Rahmen (Zeichenmessung).

## 5 Annahmen des Teams
- Z-1: Figuren schlafen sichtbar im Bett; die Zimmertür zeigt dann ein Schild „Bitte nicht stören“.
- Z-2: Freuen und Ärgern dauern nur wenige Sekunden und kommen nur beim Abreisen.
- Z-3: Neue Bewegungen zuerst für Gäste und Personal, Bauarbeiter bleiben wie sie sind.
