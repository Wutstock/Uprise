# Bauplan Figuren und Zimmer 1.0

Stand 26.12.2026. Gebaut: Felix (Technik) und Emre (Form). Gegengeprüft: Leyla (Inhalt).
Grundlage: Kurzkonzept Emre 0.1 (`docs/Emre_Form/Konzept_Figuren_und_Zimmer.md`), Norman 25.12.2026 R41-2 „Zufall, ohne Wahl“.

## 1. Was der Spieler sieht

- **Schlafen:** Nachts schlafen die Gäste. Über dem Kopfende des Betts steigt ein „z Z Z“ auf. Es kommt, sobald das Fensterlicht des Zimmers ausgeht (dieselbe Regel wie Tag und Nacht, OF-079).
- **Koffer:** In einem belegten Zimmer steht das Gepäck am Fußende des Betts. Die Klasse erkennt man am Gepäck: Rucksack (grün), Standard (roter Koffer), Geschäft (grau), Premium (Leder), VIP (schwarz mit Goldrand).
- **Zerwühltes Bett:** Ist der Gast abgereist und das Zimmer noch nicht sauber, liegt die Decke zerknüllt auf dem Bett, das Kissen schief. Nach dem Putzen ist das Bett wieder glatt.
- **Sitzen:** Wer im Imbiss oder Restaurant bedient wird, sitzt.
- **Personal arbeitet:** Rezeption, Koch und Imbisskraft arbeiten am Tresen (zwei Bilder im Wechsel, kurz umschauen). Forscher arbeiten, solange eine Forschung läuft. Hausmeister und Reinigung arbeiten, wenn sie stehen.
- **Gesten beim Abreisen:** Zufriedene Gäste (ab 65) freuen sich mit erhobenen Armen und Herz, unzufriedene (unter 40) ärgern sich mit grauer Wolke. Die Geste dauert 4 Sekunden.
- **4 Einrichtungen je Zimmerart:** Einfach, Standard und Komfort gibt es jetzt in 4 Einrichtungen (Tapete, Bettwäsche, Möbelanordnung). Welche ein Zimmer bekommt, entscheidet der Zufall über die Zimmernummer, ohne Auswahl (R41-2).

## 2. Werte (Datei `src/Uprise.Core/Daten/gaeste.json`, Abschnitt `leben`)

| Wert | Zahl | Bedeutung |
|---|---|---|
| freuenAb | 65 | Zufriedenheit, ab der ein Gast sich beim Abreisen freut |
| aergernUnter | 40 | darunter ärgert er sich |
| gesteSekunden | 4 | so lange ist die Geste zu sehen |

## 3. Bausteine

- Kern: `Gaeste/Lebenszeichen.cs` (Schlaeft, Abschied, Spur), `Gaestesystem.Bewegung` trägt Klasse, Gast und Zufriedenheit.
- Darstellung: `godot/Darstellung/BauAnsicht.Figuren.cs` (Zzz, Gesten, Koffer, zerwühltes Bett, Arbeitstakt), `Grafiksatz.Bett/VariantenVon/Gast(…, haltung)`.
- Grafik: `werkzeuge/grafik/figuren.py` (Haltungen sitzen, arbeit0, arbeit1, freuen, aergern; Bogen 12 Spalten, alte Bilder pixelgleich), `grafik_zeichnen.py` (4 Einrichtungen für Zimmer, Bettlage in grafik.json, `--nur-zimmer`).

## 4. Prüffälle (`tests/Uprise.Core.Tests/FigurenZimmerTests.cs`)

- 161 Gäste schlafen nachts, nicht tagsüber, nur im belegten Zimmer.
- 162 Abschiedsgeste nach Zufriedenheit; die Abreise meldet Klasse, Gast und Zufriedenheit.
- 163 Gepäck im belegten Zimmer, zerwühltes Bett bis geputzt.
- 164 Gästezimmer haben 4 Einrichtungen mit Bettlage für jede Breite.
- 165 Jede Figur hat alle Haltungen.

## 8. Umsetzungsstand und Annahmen

✅ gebaut (PR 140). 584 Kerntests grün, PRUEFUNG OK.

| Nr. | Annahme | Status |
|---|---|---|
| Z-1 | Geändert: Statt Türschild „Bitte nicht stören“ zeigt ein „z Z Z“ über dem Bett den Schlaf (die Figur liegt nicht sichtbar im Bett, das Bett ist zu klein dafür). | ✅ Norman 26.12.2026 |
| Z-2 | Freuen und Ärgern nur beim Abreisen, 4 Sekunden. | ✅ Norman 26.12.2026 |
| Z-3 | Neue Bewegungen nur für Gäste und Personal, Bauarbeiter bleiben. | ✅ Norman 26.12.2026 |
| Z-4 | Farben je Zimmer kommen über die 4 Einrichtungen (Tapete, Bettwäsche), keine freie Farbwahl. Freie Stile später als DLC-06. | ✅ Norman 26.12.2026 |
