# Bauplan Heizarten 1.0

Stand 26.12.2026. Gebaut: Felix (Technik) und Emre (Bilder). Gegengeprüft: Leyla (Inhalt, Zahlen).
Grundlage: Kurzkonzept Leyla (`docs/Leyla_Inhalt/Konzept_Heizarten.md`), Norman 26.12.2026 R42-1 „Schaden, aber kein Einsturz“, OF-023.

## 1. Was der Spieler sieht

- **Vier Wege zu heizen:** Holz, Öl, Gas und Strom. Holz ist von Anfang an da, die anderen drei erforscht man der Reihe nach (Rubrik Versorgung).
- **Kessel im Technikraum:** Rechtsklick auf den Technikraum, dann „Ölkessel einbauen“ oder „Gaskessel mit Anschluss einbauen“. Der Ölkessel läuft nur, wenn ein Raum „Öltank“ im Haus steht.
- **Öltank:** neuer Raum ab 2 m, auch im Keller. Er darf nicht neben, über oder unter einem Gästezimmer liegen (Brandgefahr).
- **Heizungsrohr:** neues Werkzeug in der Gruppe Versorgung. Es wird gezogen wie ein Wasserrohr und beginnt am Kessel, nicht am Hausanschluss.
- **Heizkörper:** Rechtsklick auf ein Zimmer, dann „Heizkörper einbauen“ oder „Elektroheizkörper einbauen“. Der Holzofen heizt weiter, bis der Heizkörper fertig ist. Danach steht im Zimmer ein Heizkörper statt des Ofens.
- **Versorgungsansicht:** Heizungsrohre sind rot, der Rand zeigt wie bei Strom und Wasser die Auslastung. Ein kaltes Zimmer nennt den Grund.
- **Kessel oder Rohr zu klein:** die hintersten Zimmer bleiben kalt.
- **Gasunfall (R42-1):** Nur wenn der Technikraum unter 40 % Zustand fällt, droht am Tag mit 5 % eine Explosion. Der Technikraum ist dann kaputt, die Räume daneben leiden. Tragende Teile bleiben heil, das Haus stürzt nicht ein.

## 2. Werte (`src/Uprise.Core/Daten/heizung.json`, `einbauten.json`, `leitungen.json`)

| | Holz | Öl | Gas | Strom |
|---|---|---|---|---|
| Forschung | – | 20 FP, 300 € | 30 FP, 500 € | 35 FP, 600 € |
| Anschaffung | 40 € je Zimmer | Kessel 300 € (bis 26.12.2026: 450 €), Tank 150 € | 1.000 € mit Anschluss | – |
| Heizkörper je Zimmer | – | 30 € | 30 € | 60 € |
| Läuft er: Komfort, Zimmerpreis | – | +3, +3 € | +3, +3 € | +3, +3 € |
| Reicht für | 1 Zimmer | 12 Zimmer | 20 Zimmer | 1 Zimmer |
| Je belegtem Zimmer und Heiztag | 1,00 € | 0,90 € | 0,60 € | 2,00 € |
| Fest am Tag | – | 1 € | 2 € | – |
| Hausmeister je Ofen | 10 Minuten | – | – | – |

## 3. Nachgerechnet (Leyla, Prüffall 175)

Laufende Kosten je Spieljahr (28 Tage, davon 14 Heiztage), alle Zimmer belegt. Beim Holz ist jeder zusätzliche Hausmeister eingerechnet, den die Öfen brauchen. Der erste ist ohnehin da.

| Zimmer | Holz | Öl | Gas | Strom |
|---|---|---|---|---|
| 6 | 84 € | 104 € | 106 € | 168 € |
| 12 | 168 € | 179 € | 157 € | 336 € |
| 13 | 742 € | 220 € | 165 € | 364 € |
| 20 | 840 € | 308 € | 224 € | 560 € |
| 40 | 2.240 € | 616 € | 448 € | 1.120 € |

- Bis 12 Zimmer lohnt sich der Umstieg nicht über das Geld. Ab 13 Zimmern spart er den zweiten Hausmeister.
- Leylas erste Werte (Öl 1,20 €, Gas 0,80 €) waren teurer als Holz. Öl kostet jetzt 0,90 €, Gas 0,60 €.
- **Nachtrag 26.12.2026, mit dem Testspieler gemessen** (`docs/Leyla_Inhalt/Balance_Mehrere_Jahre.md`): Der zweite Hausmeister fällt im Spiel nicht weg, weil er schon wegen der Raumzahl nötig ist. Darum bringt ein laufender Heizkörper jetzt Komfort und einen höheren Zimmerpreis.
- Grenze der Rechnung: Sie ist eine Kostenrechnung, kein Lauf mit dem Testspieler. Strombedarf, Lage der Zimmer und Zimmerbrände sind nicht eingerechnet.

## 4. Bausteine

- Kern: `Versorgung/Waermenetz.cs`, `Versorgung/Gasunfall.cs`, `Versorgung/Heizung.cs`, `Medium.Waerme` mit `Medien` (Einheiten an einer Stelle), `Baufirma.HeizkoerperEinbauen`, `Raum.Heizkoerper`, `Raumplan.GefahrNebenan`.
- Darstellung: `Leitungswerkzeug` (Werkzeug Heizungsrohr), `Kontextaktionen.Heizkoerpereintraege`, `BauAnsicht.Versorgung`, `Grafiksatz.Raumbild`.
- Grafik: `raeume.py` (Öltank, Zimmer mit Heizkörper), `moebel.py` (Kessel, Heizkörper, Router), `forschung_icons.py`.
- Der Router (Internet 1) hatte noch kein eigenes Bild und hat jetzt eins.
- Probefoto: `--heizung=oel|gas|strom` stellt das geladene Haus um.

## 5. Prüffälle (`tests/Uprise.Core.Tests/HeizartenTests.cs`)

166 Forschungsweg · 167 Öltank nicht am Gästezimmer · 168 warm nur mit Rohr und Kessel · 169 zu klein: hintere Zimmer kalt · 170–172 Umbau, Strombedarf, Gasunfall · 173 alte Spielstände und Tank im Haus · 175 jede Heizart hat ihren Platz.

## 6. Annahmen

- H-1 ✅ (Norman 26.12.2026) Der Gasanschluss kommt aus der Straße, kein eigener Tank.
- H-2 ✅ (Norman 26.12.2026) Holz bleibt erlaubt, niemand muss umstellen.
- H-3 ✅ (Norman 26.12.2026) Photovoltaik gehört nicht zu diesem Paket.
- H-4 ✅ (Norman 26.12.2026) Der Öltank darf auch nicht über oder unter Gästezimmern liegen.

(Norman 26.12.2026: „Ja, alle vier so“.)
