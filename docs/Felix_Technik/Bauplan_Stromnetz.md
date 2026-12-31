# Bauplan Stromnetz 1.0

Stand 26.12.2026. Gebaut: Felix (Technik) und Emre (Bilder, Bedienung). Gegengeprüft: Leyla (Zahlen, Messung).
Grundlage: `docs/Leyla_Inhalt/Konzept_Stromnetz.md`, Norman 26.12.2026 N-1 „Ja, beide Stufen“ und N-2 „Ja, Wasser gleich mit“.

## 1. Was der Spieler sieht

- **Starkstrom (Forschung Elektrik 2):** ein drittes, dickeres Stromkabel und eine dritte Stufe am Hausanschluss.
- **Mehr Wasser (Forschung Sanitär 3):** Hauptrohr und größerer Wasseranschluss.
- **Trafostation (Forschung Elektrik 3):** neuer Raum ab 4 m Breite, nur im Keller oder Erdgeschoss. Jedes Kabel, das über, unter oder neben ihr liegt, bekommt von ihr Strom. Sie braucht kein Kabel zum Hausanschluss und versorgt so auch einen Anbau rechts.
- **Aufwerten:** in der Versorgungsansicht Rechtsklick auf ein Kabel oder Rohr. Zur Wahl stehen dieses Stück oder der ganze Weg bis zum Anschluss. Der Weg bleibt, die alte Leitung versorgt weiter, bis die neue fertig ist.
- **Kabel und Rohr in derselben Decke:** Das Menü fragt zuerst, welche Leitung gemeint ist. Vorher ließ sich nur eine davon anklicken.
- **Stärkere Leitungen** sind in der Versorgungsansicht dicker gezeichnet.
- **Am Limit** nennt die Warnung immer den nächsten Schritt: Forschung, Anschluss vergrößern, Trafostation.

## 2. Werte (`versorgung.json`, `leitungen.json`, `forschung.json`, `raumarten.json`, `komfort.json`)

| | Strom, bisher | Strom, neu | Wasser, bisher | Wasser, neu |
|---|---|---|---|---|
| Forschung | Elektrik 1 | Elektrik 2: 60 FP, 1.500 € | Sanitär 1 | Sanitär 3: 50 FP, 1.000 € (nach Sanitär 2) |
| Leitung | 25 kW, 7 €/m | 60 kW, 14 €/m | 150 l/min, 9 €/m | 400 l/min, 14 €/m |
| Hausanschluss | 25 kW, 400 € | 60 kW, 3.000 € | 150 l/min, 300 € | 400 l/min, 1.500 € |

- **Trafostation:** Elektrik 3 (120 FP, 3.000 €), 8.000 €, 10 € am Tag, +100 kW, Bauzeit 48 Stunden, Lärm 55 (Technikraum 50).
- **Aufwerten kostet** den neuen Preis minus 30 % des alten, wie Entfernen und neu Legen.

## 3. Rechenregel mit mehreren Startpunkten

- Jeder Raum holt seinen Strom vom nächsten Startpunkt. Ein Kabel trägt nur die Last bis dorthin.
- Verbundene Startpunkte liefern gemeinsam. Getrennte Netze zählen je für sich, ein Generator zählt bei dem Netz, an dem er hängt.
- Ohne Trafostation rechnet das Spiel genau wie vorher (Prüffall 209). Alte Spielstände laden unverändert.

## 4. Gemessen (Leyla, Testspieler, Karten 2 und 3, 9 Spieljahre)

| | Zimmer | belegt | Überschuss im 8. Jahr | im 9. Jahr | Kasse nach 9 Jahren |
|---|---|---|---|---|---|
| bisher (2 dicke Kabel) | 32 | 24 von 32 | 20.000 € | 18.400 € | 92.500 € |
| mit Starkstrom und Hauptrohr | 47 | 30 von 47 | 24.000 € | 23.400 € | 59.800 € |

- Das größere Haus steht ohne Einsturz, alle Räume haben Strom und Wasser. Der Testspieler tauscht dafür Holz gegen Stahl (rund 5.000 €).
- Es verdient 4.000 bis 5.000 € mehr im Jahr. Die Mehrkosten sind nach 9 Jahren noch nicht wieder drin: In der Kasse liegen rund 33.000 € weniger.
- **Grund:** Es kommen kaum mehr Gäste, etwa 400 statt 340 im Jahr. Jetzt bremst die Nachfrage, nicht mehr der Strom.
- 60 kW reichen für 47 Zimmer, nicht für 55 wie im Konzept geschätzt.
- **Nicht gemessen:** die Trafostation über mehrere Jahre. Ihre Regeln sind geprüft (Prüffälle 206 bis 211), ob sie sich lohnt, ist offen. Bei der heutigen Nachfrage voraussichtlich nicht.
- Wasser: 400 l/min reichen gerechnet für etwa 50 bis 60 Zimmer. Darüber hilft wie bisher ein Wassertank oder eine Pumpe im Technikraum.

## 4a. Mehr Gäste für hohe Häuser (N-3, Norman 26.12.2026 ✅)

**Regel:** Bis zum 4. Stock bleibt alles wie bisher (ab dem 2. Stock je Stockwerk 0,5 Zufallsgäste mehr am Tag). Ab dem 5. Stock zählt jedes Stockwerk 2,5, zusammen höchstens 15 (erreicht im 10. Stock); seit dem Paket Hochbau (31.12.2026) höchstens 120. Werte: `gaeste.json`, `anreise.turm*`.

**Warum nicht nur die Obergrenze:** Das Haus des Testspielers endet im 6. Stock und erreichte die alte Grenze von 3 gar nicht. Eine höhere Grenze allein änderte im Test nichts.

Gemessen (Leyla, Testspieler, Karten 2 / 3; die Zeilen mit 47 Zimmern haben Starkstrom):

| | belegt im 9. Jahr | Überschuss im 9. Jahr | Kasse nach 9 Jahren |
|---|---|---|---|
| 32 Zimmer, 4. Stock | 23 / 23 | 18.400 / 18.300 € | 90.900 / 94.000 € |
| 47 Zimmer, Bonus wie bisher | 30 / 29 | 24.200 / 23.100 € | 57.300 / 62.000 € |
| 47 Zimmer, 1,5 je Stockwerk | 33 / 33 | 27.900 / 27.700 € | 63.700 / 75.000 € |
| **47 Zimmer, 2,5 je Stockwerk (gewählt)** | 36 / 36 | 31.800 / 31.800 € | 75.300 / 83.800 € |

- Der Ausbau ist damit bezahlt: auf Karte 3 im 10. Jahr, auf Karte 2 im 11. Jahr. Nach 12 Jahren hat das hohe Haus 16.800 / 36.300 € mehr in der Kasse.
- Die ersten Jahre bleiben unverändert, weil das Haus dort noch keinen 5. Stock hat.
- Beobachtung am Rand: Das Vergleichshaus aus Holz stürzt im 12. Jahr teilweise ein, weil Holz altert und der Testspieler es nicht erneuert. Das hohe Haus mit Stahl steht.
- Nicht gemessen: Häuser über dem 6. Stock und die Trafostation.

## 5. Bausteine

- Kern: `Versorgung/Stromnetz.cs` (Netze mit mehreren Startpunkten), `Lastrechnung.cs` (`Startpunkt`), `Versorgungssystem.Abhilfe` und `WegZumAnschluss`, `Leitungsplan.AufwertenGrund`, `Welt/Leitungsaufwertung.cs`, `Baufirma.LeitungenAufwerten`, `Raumart.BisStockwerk`.
- Darstellung: `Kontextaktionen.Leitungsaufwertungen`, `BauAnsicht.Dicke`.
- Grafik: `raeume.py` und `moebel.py` (Trafostation), `forschung_icons.py` (drei Symbole).
- Probefoto: `--stromnetz` setzt eine Trafostation in den Keller des geladenen Hauses.

## 6. Prüffälle

`StromnetzTests.cs`: 202 Forschungsweg · 203 erst nach Forschung · 204 Aufwerten behält den Weg, auch über Speichern hinweg · 205 dicke Leitung nicht in normaler Wand · 206 Anbau ohne Kabel zum Haus · 207 gemeinsame Startpunkte · 208 Generator im getrennten Netz · 209 ohne Station wie vorher · 210 Einspeisung, Kosten, Lärm · 211 nur Keller oder Erdgeschoss · 212 Tipp nennt den nächsten Schritt · 213 ganzer Weg. `Balance11Tests.cs`: 214 größeres Haus ohne Einsturz verdient mehr · 216 der Ausbau lohnt sich (mindestens 6.000 € mehr im 8. Jahr). `Stufe09bTests.cs`: 215 Gäste-Bonus ab dem 5. Stock.

## 7. Offen

- N-3 ✅ Mehr Gäste für hohe Häuser (Norman 26.12.2026 „Ja, mehr Gäste je Stockwerk“), siehe Abschnitt 4a.
