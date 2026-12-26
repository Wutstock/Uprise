# Bauplan: Karte der Umgebung (Paket Minikarte, Teil B)

Fassung 1.2 · 26.12.2026 · gebaut von Felix (Kern) und Emre (Bilder, Karte), gegengeprüft von Leyla (Inhalt)
Grundlage: `docs/Leyla_Inhalt/Konzept_Umgebungskarte.md`, Norman R43 (26.12.2026)

## 1. Schritte

| Schritt | Inhalt | Stand |
|---|---|---|
| 1 | Landschaft, Nebel, Entdecken, Zoom, Speichern | ✅ gebaut |
| 2 | Orte einmal gegen Geld anbinden, sie schicken Gäste, Balance-Lauf | ✅ gebaut |
| 3 | Nachbargrundstücke: Kauf, Abriss, weicher Boden | ✅ gebaut, R44 von Norman bestätigt (26.12.2026) |

## 2. Schritt 1 im Spiel

- Die Karte (F3) hat drei Stufen: Grundstück, Nachbarschaft, Region. Umschalten mit den Knöpfen oder dem Mausrad.
- Jedes Spiel hat seine eigene Landschaft mit Bergen, Wäldern, Seen und Straßen. Dazu 7 Orte: 2 Dörfer, 2 Ausflugsziele, 2 Städte, 1 Flughafen.
- Am Anfang sind 4 km rund ums Haus bekannt. Darin liegt immer ein Dorf.
- **Von allein:** Je 25 Gästenächte weicht der Nebel einen Kilometer. (Mit 15 war beim Testspieler schon im 2. Jahr alles bekannt, Ausflüge lohnten sich kaum.)
- **Ausflug:** Klick in den Nebel, dann losschicken. Er kostet 200 € und dauert 3 Tage. Er zeigt den Weg dorthin und 3 km links und rechts davon. Es ist immer nur einer unterwegs, höchstens 10 km über den bekannten Umkreis hinaus.
- Neue Orte melden sich in der Infoleiste.

## 2b. Schritt 2 im Spiel

- Klick auf einen entdeckten Ort zeigt Gäste und Preis. „Anbinden“ kostet einmal: Dorf 300 €, Ausflugsziel 600 €, Stadt 2.000 €, Flughafen 5.000 €.
- Ab dem nächsten Tag kommen von dort Gäste. Alle Orte zusammen bringen höchstens 3 am Tag. Bewertung, Ruf, Jahreszeit und Wetter wirken wie sonst.
- Geschäftsreisende und Premiumgäste kommen auch aus Stadt und Flughafen erst, wenn Ruf und Angebot passen (R39-1). Die Tafel sagt, was noch fehlt.
- Ist das Haus voll, warnt die Tafel davor, dass mehr Gäste gerade nichts bringen.

**Balance-Lauf (Prüffall 189, Startzahlen 1 und 4, je 3 Spieljahre, Vergleich im 3. Jahr):**

| | ohne Orte | mit Dorf, Ausflugsziel und Stadt |
|---|---|---|
| Ankünfte Startzahl 1 | 252 | 282 |
| Ankünfte Startzahl 4 | 252 | 296 |
| belegte Zimmer Startzahl 1 | 9,8 | 10,3 |
| belegte Zimmer Startzahl 4 | 10,5 | 10,5 |

- Es kommen 15 % mehr Gäste. Ein Gast bringt im Schnitt 100 €. Sind Zimmer frei, wären die 2.900 € nach etwa 22 Tagen wieder drin (gerechnet).
- Der Turm des Testspielers ist im 3. Jahr oft voll: Über 100 Gäste ziehen schon ohne Orte weiter, weil kein Zimmer frei ist. Dort bringen Orte fast nichts. Orte lohnen sich also erst zusammen mit mehr Zimmern.
- Bindet der Testspieler früh auf eigene Kosten an, fehlt ihm das Geld für Zimmer, und er steht schlechter da. Das ist gewollt: Erst bauen, dann anbinden.
- Nicht gemessen: der Flughafen, weil der Testspieler keine Premiumgäste freischaltet.

## 2c. Schritt 3 im Spiel

- Auf der Karte (Stufe „Grundstück“) steht rechts neben deinem Land das nächste Nachbargrundstück mit Schild. Ein Klick zeigt Art und Preis.
- Kaufen geht ab 3 Sternen. Einmal kommt dazu eine Meldung. Jeder Kauf bringt 10 m, höchstens viermal (30 m werden 70 m).
- Größe und Preis: Norman R44-2 (26.12.2026) „Viermal 10 m, ab 3.000 €“ ✅.
- Grundpreise: 3.000 €, 4.500 €, 6.750 €, 10.125 €. Freie Wiese zum vollen Preis. Altes Haus 20 % billiger, dazu 800 € Abriss und 3 Tage warten. Weicher Boden 30 % billiger, oben liegt überall Moor.
- Steht auf dem Grundstück ein Gästezimmer, kommen etwa 2 Gäste mehr am Tag (Balance 26.12.2026, B-2 ✅ Norman 26.12.2026, `docs/Leyla_Inhalt/Balance_Mehrere_Jahre.md`).
- Unter den ersten drei Grundstücken ist jede Art einmal dabei. Die Reihenfolge ist je Karte verschieden.
- Der neue Boden ist verdeckt wie der alte und lässt sich anbohren.
- Passt neben dem Haus kein Parkplatz mehr hin, zeichnet die Karte ihn hinter dem Haus.
- Nicht gemessen: ob sich die Preise im Balance-Lauf lohnen. Der Testspieler baut nur in die Höhe und kauft kein Land.

## 3. Bausteine

- Kern `src/Uprise.Core/Umgebung/`: `Landschaftserzeuger` (Gelände, Orte, Straßen aus der Startzahl), `Landschaft` (Ergebnis), `Erkundung` (Nebel, Ausflug, entdeckte Orte), `Ortsanbindung` (Preis, Gäste, Obergrenze), `Nachbarland` (Angebot, Kauf, Abriss), Werte in `Daten/umgebung.json`.
- Spielstand: Gästenächte, erkundete Ziele, laufender Ausflug, entdeckte und angebundene Orte. Die Landschaft selbst wird nicht gespeichert.
- Darstellung: `Kartenansicht` (Stufen), `Umgebungsbild` (Kartenblatt), `Umgebungstafel` (Text und Knopf), `Kartenbilder` mit `grafik/karte.png` aus `werkzeuge/grafik/karte.py`.
- Probefoto: `--umgebung=region|nachbarschaft[,Gästenächte]`, mit `--anbinden` zwei Orte angebunden. `--nachbarland=GEKAUFT` (mit `--ruf=3`).

## 4. Prüffälle (`UmgebungTests.cs`)

179 gleiche Startzahl, gleiche Landschaft · 180 vierzig Karten: alle Orte da, mit Straße ans Haus, ein nahes Dorf · 181 Nebel weicht, jeder Ort meldet sich einmal · 182 Ausflug kostet, dauert und deckt auf · 183 kein Ausflug ins Bekannte, zu weit oder ohne Geld · 184 Spielstand · 185 Anbinden kostet einmal, nur entdeckte Orte · 186 Obergrenze und Sommer · 187 anspruchsvolle Gäste erst mit Ruf und Angebot · 188 Spielstand der Anbindung · 189 Balance-Lauf · 190 erst ab 3 Sternen · 191 Preise und Breite · 192 Arten · 193 Abriss · 194 neuer Boden · 195 Spielstand von Land und Abriss.

## 5. Annahmen des Teams

- K-1 ✅ Norman R44-1 (26.12.2026) „Erst rechts, links später“. Links ist ein eigener späterer Schritt, weil dafür alte Spielstände umgerechnet werden.
- K-2 ✅ (Norman 26.12.2026 „Ja, alle drei so lassen“) Ältere Spielstände beginnen mit dem Umkreis von 4 km. Frühere Gästenächte zählen nicht nach.
- K-3 ✅ (Norman 26.12.2026 „Ja, alle drei so lassen“) Es ist immer nur ein Ausflug unterwegs.
- K-4 ✅ (Norman 26.12.2026 „Ja, alle drei so lassen“) Ist noch kein Premiumgast freigeschaltet, lässt sich der Flughafen trotzdem anbinden. Die Tafel warnt, dass noch niemand kommt.
