# Bauplan Hochbau mit Stahl, Schritt 1 – 1.0

Stand 31.12.2026, Version 0.10.0. Gebaut: Felix (Technik) und Emre (Bilder, Bedienung). Gegengeprüft: Leyla (Zahlen, Messung).
Grundlage: `docs/Leyla_Inhalt/Konzept_Hochbau_Stahl.md`, Norman 31.12.2026 R45-1 „Ja, mit Wind bauen“ ✅. Schritt 2 (Expressaufzug, weitere Skylobbys, Turmkrone) bekommt ein eigenes Konzept.

## 1. Was der Spieler sieht

- **Bauraum:** 150 m statt 60 m, also 50 Stockwerke. Das Mausrad zoomt eine Stufe weiter hinaus (12,5 %), damit der ganze Turm ins Bild passt.
- **Wind:** drückt auf alles über dem 8. Stockwerk (24 m). Bei Sturm voll, sonst ein Drittel.
- **Schalter „Bei Sturm“** in der Legende der Statik-Ansicht: färbt das Haus so, wie es im Sturm belastet wäre. Er erscheint, sobald das Haus in den Wind ragt. Die Kurzinfo am Mauszeiger nennt beide Werte.
- **Sturmwarnung:** Hielte ein Teil den nächsten Sturm nicht aus, warnt das Spiel 12 Stunden vorher, nennt die Stelle und was hilft.
- **Windverband** (Tragwerk): gekreuzte Stahlstreben. Ein Klick auf ein Feld zwischen zwei Stützen genügt; am Mauszeiger steht vorher, wie sehr das Kreuz hilft.
- **Stahl stark** (Material): dickere, dunkle Stahlstützen. Räume mit diesem Material bekommen Decken aus normalem Stahl.
- **Baukran** (Tragwerk): steht neben dem Haus und wächst mit.
- **Meilensteine:** 20, 30 und 50 Stockwerke.

## 2. Werte (`hochbau.json`, `materials.json`, `forschung.json`, `gaeste.json`, `personal.json`, `meilensteine.json`)

| Was | Wert |
|---|---|
| Wind bei Sturm | 0,5 kN/m² (50 kg je m² Seitenwand), sonst ein Drittel |
| Windverband | 120 €, 6 Stunden, höchstens 12 m breit und ein Stockwerk hoch |
| Stahl stark | 81 €/m, trägt 4.800 kN, nur Stützen |
| Forschung Hochbau 1 | 150 FP, 4.000 €, nach Stahl; bringt Windverband und Stahl stark |
| Forschung Baukran | 100 FP, 3.000 €, nach Hochbau 1 |
| Baukran | 6.000 € aufstellen, 40 € Miete am Tag; oben bauen dauert nicht länger als unten, Stahlteile halb so lang |
| Zufallsgäste | 2,5 je Stockwerk ab dem 5., jetzt bis 120 am Tag (vorher ab dem 10. Stockwerk Schluss) |
| Bewerber | 3 je Jahreszeit wie bisher, dazu 1 je 8 Zimmer über 30 |
| Meilensteine | 50, 80 und 120 Forschungspunkte |

## 3. Rechenregeln

- **Windkraft:** Jede Decke bekommt den Wind auf die Wand zwischen ihr und der Decke darunter (6 m Gebäudetiefe). Gerechnet wird aus dem, was wirklich steht: Ein niedriger Anbau bekommt nichts ab. Das passt auch zu verwinkelten Bauformen (`Konzept_Bauformen.md`).
- **Planen für den Sturm:** Bauvorschau, „Raum einrichten“ und „Aufwerten“ rechnen im Motel immer mit dem Sturm, nicht mit dem Wetter von jetzt.
- **Windverband** nimmt nur Schub auf. Nichts kann darauf stehen, Räume dahinter bleiben nutzbar.
- **Alte Spielstände:** Ein Haus, das beim Laden schon über 24 m hoch ist, bleibt vom Wind verschont, bis der Spieler höher baut oder Hochbau 1 erforscht.
- **Sandkasten:** kein Wind im Lauf, aber der Schalter „Bei Sturm“ zeigt die Wirkung.

## 4. Gemessen

**So hoch trägt der Turm** (Felix; Stützen alle 3 m, durchgehende Fundamentplatte; „Kreuze“ = Windverbände je Stockwerk; die Rechnung endet bei 50):

| Breite | Stahl, still | Stahl, Sturm ohne / 1 / 2 Kreuze | Stahl stark, still | Stahl stark, Sturm ohne / 1 / 2 Kreuze |
|---|---|---|---|---|
| 12 m | 40 | 23 / 28 / 30 | 50 | 38 / 45 / 47 |
| 18 m | 38 | 27 / 31 / 32 | 50 | 44 / 50 / 50 |
| 30 m | 35 | 29 / 31 / 32 | 50 | 50 / 50 / 50 |

- **Der Stützenabstand zählt am meisten:** 30 m breit mit Stützen alle 4 m schaffen 42 bis 46 Stockwerke, alle 5 m rund 36, alle 6 m rund 30 (jeweils stark, mit Sturm und Kreuzen). Wer 50 will, braucht Stützen etwa alle 3 bis 4 m.
- Ein Turm mit 50 Stockwerken, 30 m breit, ist im Sturm zu 87 % belastet.
- **Tempo:** Statik unter 10 ms. Zeichnen bei 50 Stockwerken samt Kran und Streben im Mittel 11 ms je Bild, wenn der ganze Turm zu sehen ist, einzelne Bilder bis 81 ms (Messrechner ohne Grafikkarte, ohne Gäste).

**Lohnt es sich?** (Leyla; `Balance12Tests`, fertige Türme 15 m breit, zweites Spieljahr mit Wetter und Wind, Karte 3):

| Stockwerke | Zimmer | belegt | Überschuss im Jahr | Baupreis Turm und Räume | Rezeption / Hausmeister |
|---|---|---|---|---|---|
| 5 | 19 | 10 | 1.200 € | 15.700 € | 2 / 3 |
| 10 | 37 | 29 | 9.600 € | 32.100 € | 4 / 5 |
| 16 | 58 | 48 | 18.200 € | 53.600 € | 6 / 8 |
| 26 | 93 | 80 | 32.700 € | 89.300 € | 9 / 12 |

- **Ja:** Jedes Stockwerk mehr bringt mehr, das Haus ist zu gut 80 % voll. Turm und Räume sind nach rund 3 Jahren bezahlt. Kein Turm stürzt im Sturm ein.
- **Fund beim Messen:** Mit nur 3 Bewerbern je Jahreszeit bekam der 16-stöckige Turm zu wenig Personal. Alle waren überlastet und kündigten, das Haus stand leer und machte 7.800 € Verlust. Deshalb ziehen große Häuser jetzt mehr Bewerber an.
- **Vereinfacht:** Alles ist erforscht, Strom und Wasser reichen immer und kosten die alte Pauschale. **Nicht gemessen:** Kosten für Leitungen, Trafostation und Wassertanks, der Weg vom Motel bis zum Hochhaus und Häuser über 26 Stockwerke.

**Installationswand im Hochhaus** (Schacht für dicke Kabel und Rohre, 0,5 m neben der Außenstütze, höchste Auslastung):

| Stockwerke | Holz | Mauerwerk | Stahlbeton | Stahl (neu) |
|---|---|---|---|---|
| 10 | 137 % | 113 % | 60 % | – |
| 16 | 232 % | 180 % | 99 % | 17 % |
| 26 | 415 % | 300 % | 169 % | 26 % |
| 40 | – | – | – | 41 % |

Die Wand ist fest eingebaut und trägt mit; Holz und Stein sind dafür zu schwach. Darum gibt es sie nun auch aus Stahl
(70 € je Meter, 40 kg/m², trägt wie eine Stahlstütze; Prüffall 250). Eine normale Stahlwand gibt es weiterhin nicht.
Bei alten Häusern ändert sich nichts.

## 5. Bausteine

| Aufgabe | Klasse |
|---|---|
| Wann und wie stark der Wind weht, Warnung | `Wetter/Windlage`, `Wetter/Windregeln` |
| Windkraft und Streben in der Rechnung | `Statik/Windlast`, `Statik/Stabwerk` |
| Feld unter der Maus | `Statik/Windfeld` |
| Kran, Bauzeit | `Welt/Baukran`, `Welt/Bauzeit` |
| Mehr Bewerber | `Belegschaft/Personalregeln` (`Zusatzbewerber`) |
| Bedienung und Bilder | `Werkzeuge/Windverbandwerkzeug`, `Kransteuerung`, `BauAnsicht.Hochbau`, `Oberflaeche/Legende` |

Prüffälle 234 bis 250 (`HochbauTests`, `Balance12Tests`), Eingabeprobe Abschnitt 27. Bilder: `--probefoto … --hochbau=16,kran`, `--beisturm`, `--tragwerk`; Zeichenzeit: `--zeichenmessung=50`.

## 6. Annahmen 🟡 (Norman kann sie beim Testen kippen)

- **HB-1:** Der Wind kommt immer von links.
- **HB-2:** Kran abbauen ist kostenlos, vom Aufstellpreis kommt nichts zurück.
- **HB-3:** Alte hohe Häuser sind geschützt, bis man höher baut oder Hochbau 1 erforscht.
- **HB-4:** Große Häuser bekommen mehr Bewerber (1 je 8 Zimmer über 30).

## 7. Offen

- Schritt 2: Expressaufzug, weitere Skylobbys, Turmkrone (OF-096).
