# Bauplan Bauformen – Fassung 1.0 ✅

Stand 31.12.2026 · geschrieben von Felix (Technik), gegengeprüft von Leyla (Zahlen) und Emre (Bild, Bedienung) · Grundlage: `docs/Leyla_Inhalt/Konzept_Bauformen.md` 0.2, Norman R46 ✅ („Dazu gleich Hindernisse“, „Nach dem Stahlturm“) · baut auf 0.10.0 auf · **freigegeben von Norman am 01.01.2027 (R47-1 „Ja, gleich bauen“).** Schritt 1 ist gebaut (Version 0.11.0, Stand siehe Abschnitt 10), Schritt 2 folgt nach Normans Test.

## 1 In zwei Schritten

| Schritt | Version | Inhalt | Danach |
|---|---|---|---|
| **1 Bauformen** | 0.11.0 | Überstand, Eckzimmer, Terrasse | Norman testet |
| **2 Herausforderungen** | 0.12.0 | Hindernisse auf neuem Land, Bauwünsche | Norman testet |

## 2 Vorab gemessen: so weit darf es herausragen

Mit der neuen Statik aus 0.10.0 und der geplanten neuen Auflager-Regel (Abschnitt 3A). Haus 12 m breit, Stützen alle 3 m; ein Träger unter Boden und Decke, der 3 m ins Haus zurückreicht. Höchste Auslastung im ganzen Haus, über 100 % bricht es:

| Überstand | Holz, 3 Stockwerke, 1 Etage | Stahlbeton, 6 Stockwerke, 1 / 3 Etagen | Stahl, 6 Stockwerke, 1 / 3 Etagen | Stahl, 16 Stockwerke im Sturm, 1 / 3 Etagen |
|---|---|---|---|---|
| keiner | 65 % | 43 % | 18 % | 56 % |
| 2 m | 66 % | 43 / 51 % | 18 / 20 % | 60 / 66 % |
| 3 m | 88 % | 52 / 77 % | 18 / 26 % | 62 / 70 % |
| 4 m | **125 %** | 85 / **111 %** | 23 / 35 % | 65 / 74 % |
| 5 m | **191 %** | **132 / 154 %** | 34 / 46 % | 68 / 80 % |
| 6 m | **277 %** | **192 / 206 %** | 49 / 59 % | 72 / 86 % |

- **Merksatz fürs Spiel:** Holz bis 3 m, Stahlbeton bis 4 m, Stahl bis 6 m.
- Der Träger muss nur bis zur nächsten Stütze zurückreichen. 6 m statt 3 m bringen fast nichts (höchstens 6 Prozentpunkte).
- Nicht gemessen: Einsinken, Schnee, Alterung. Das kommt mit den Prüffällen.

## 3 Schritt 1: Bauformen

| Teil | Was | Wo |
|---|---|---|
| **A Auflager** | Eine Decke gilt auch als getragen, wenn ein stehender Träger höchstens 0,5 m darunter sie ganz abdeckt. Heute fällt so ein Stück still aus der Rechnung | `Tragpruefung` |
| **B Überstand bauen** | „Raum einrichten“ schlägt den Träger unter Boden und Decke gleich mit vor, zurück bis zur zweiten Stütze. Auslastung und Preis stehen vor dem Bauen da; über 100 % ist gesperrt, mit Grund und Tipp | `Welt/Raumbau`, neu `Welt/Ueberstand` |
| **C Eckzimmer** | Fenster links **und** rechts mit je 3 m freiem Raum: Komfort +5, +5 € je Nacht (Entwurf: +3 €) | neu `Gaeste/Bauformbonus`, `bauformen.json` |
| **D Terrasse** | Neue Fläche, 2 bis 4 m, neben einem Zimmer, auf Dach oder Überstand; darüber frei; ohne Stützen, Wände und Decke. Komfort +10, +10 € je Nacht (Entwurf: +6 €), 100 €, keine laufenden Kosten. Sie nimmt dem Zimmer **nicht** das Fenster | `raumarten.json`, `Raumplan` |
| **E Bild und Bedienung** | Kleine Sonne an jeder freien Seite beim Ziehen, daneben der Gewinn. Geländer, Schirm, Pflanzen, abends Lichterkette | `godot/Darstellung`, `werkzeuge/grafik` |
| **F Balance** | Lohnt sich verwinkelt gegen gerade? Gleich viele Zimmer, zwei Häuser, zwei Spieljahre | `Balance13Tests` |

Preis und Zahlungsbereitschaft steigen immer zusammen, wie bei der Aussicht. Der alte Fensterbonus bleibt unverändert.

## 4 Schritt 2: Herausforderungen

| Teil | Was | Wo |
|---|---|---|
| **G Hindernis** | Eiche, Brunnen, Kiosk auf zwei von vier Nachbargrundstücken, nie auf weichem Boden. **Eigene Auslosung**, damit sich das Angebot in laufenden Spielen sonst nicht ändert. Steht im Spielstand; schon gekauftes Land bleibt frei | neu `Umgebung/Hindernisse`, `umgebung.json` |
| **H Sperrfläche** | Räume, Tragwerk und Keller werden dort abgelehnt, mit Grund. Beim Ziehen rot schraffiert | `Bauwerk`, `Raumplan` |
| **I Formen erkennen** | Findet Überstand, Stufe, Brücke, Öffnung, Terrasse, Eckzimmer im gebauten Haus und misst sie | neu `Welt/Formerkennung` |
| **J Bauwünsche** | Acht Wünsche aus dem Konzept, einer zur Zeit, 21 Tage Frist, 7 Tage halten. Auszahlung über die vorhandenen Belohnungen | neu `Welt/Bauwuensche`, `bauwuensche.json` |
| **K Brief** | Im Abzeichen ✉, mit Porträt, Umriss der Form, Belohnung und Restzeit; annehmen oder ablehnen | `Oberflaeche/Infoanzeige` |
| **L Balance** | Bauwünsche höchstens rund 10 % der Einnahmen im Jahr | `Balance13Tests` |

Ein Wunsch kommt nur, wenn er mit Material und Platz geht: Der Stuntman mit seinen 4 m wartet auf Stahl oder Stahlbeton.

## 5 Prüffälle (ab 251)

| Nr. | Prüft |
|---|---|
| 251 | Decke auf herausragendem Träger zählt als getragen und wird gerechnet; ohne Träger nicht |
| 252 | Zimmer 3 m über die Kante in Holz geht, 5 m nicht, mit Grund; in Stahl geht 6 m |
| 253 | Bricht der Träger, stürzt der Überstand mit ein |
| 254 | Alte Spielstände: gleiche Auslastung wie in 0.10.0 |
| 255 | Eckzimmer erst ab 3 m freiem Raum auf beiden Seiten |
| 256 | Terrasse: Bonus nur für das Nachbarzimmer, Fenster bleibt, darüber bauen gesperrt |
| 257 | Einseitiger Überstand: Einsinken und Schieflage werden vorher gewarnt |
| 258 | Balance verwinkelt gegen gerade |
| 259 | Hindernisse: zwei je Karte, nie auf weichem Boden, alte Spielstände bleiben frei |
| 260 | Nichts baut in die Sperrfläche; darüber geht es, auch mit Holzbrücke |
| 261 | Kiosk zieht nach 2 Spieljahren oder gegen 1.500 € aus |
| 262 | Jede Form wird erkannt, ein gerader Turm hat keine |
| 263 | Wunsch: nur machbare, einer zur Zeit, Ablehnen kostet nichts |
| 264 | Belohnung erst nach 7 Tagen Bestand, nur einmal |
| 265 | Speichern und Laden mit offenem Wunsch und Hindernis |

## 6 Risiken

- **Auflager-Regel (A):** Sie gilt für alle Häuser. Prüffall 254 vergleicht deshalb vorhandene Spielstände, bevor es weitergeht.
- **Leitungen und Wege** in Überständen und über Brücken sind noch nie so gebaut worden; Probelauf vor der Freigabe.
- **Reklame** an der Hauswand steht einem Überstand im Weg: Der Raum wird dort abgelehnt, bis das Schild ab ist.

## 7 Annahmen 🟡

- **BF-1:** Ein Überstand darf nicht über das eigene Grundstück hinausragen.
- **BF-2:** Terrassen haben im Winter dieselbe Wirkung wie im Sommer (einfach zu verstehen).
- **BF-3:** Im Sandkasten gibt es keine Bauwünsche, Überstände und Terrassen aber schon.

## 8 Gegenprüfung

- **Leyla:** Zahlen stimmen mit dem Konzept überein. Die Tabelle dort galt für eine durchgehende Decke; maßgeblich ist ab jetzt Abschnitt 2. Ein Holzhaus schafft 3 m, also genau ein einfaches Zimmer: So lernt man Überstände schon früh kennen.
- **Emre:** Sonne und Gewinn beim Ziehen sind Pflicht für Schritt 1, sonst merkt niemand den Vorteil. Die Terrasse braucht im Baumenü kein eigenes Fach, sie steht bei den Räumen.

## 9 Frage an Norman (Runde R47) ✅

- **Antwort 01.01.2027: „Ja, gleich bauen“.**
- **R47-1:** Bauplan freigeben und Schritt 1 gleich bauen, oder erst den Stahlturm testen? **Vorschlag: gleich bauen**, dann testest du Stahlturm und Bauformen zusammen.

## 10 Umsetzung Schritt 1 (01.01.2027, Version 0.11.0)

Gebaut: Felix (Technik) und Emre (Bild, Bedienung). Gegengeprüft: Leyla (Zahlen, Messung).

**Gemessen mit echten Räumen als Last** (höchste Auslastung bei einem / zwei Zimmern übereinander):

| Überstand | Holz | Stahlbeton | Stahl |
|---|---|---|---|
| 3 m | 52 / 79 % | | |
| 4 m | 90 % / gesperrt | 74 / 89 % | |
| 5 m | gesperrt | gesperrt | |
| 6 m | | | 34 / 43 % |
| 9 m | | | 77 / 92 % |

**Altbestand:** Acht vorhandene Spielstände haben genau dieselbe Auslastung wie in 0.10.0.

**Balance** (neun Zimmer, Stahl, zweites Spieljahr, Mittel aus sechs Läufen mit unterschiedlichem Zufall):

| Haus | Baukosten | Überschuss im Jahr |
|---|---|---|
| gerade | 8.100 € | 3.010 € |
| verwinkelt (3 Terrassen, 2 Überstände) | 10.400 € | 3.740 € |

Die 2.300 € Mehrkosten sind nach gut drei Spieljahren wieder da. Mit den Werten aus dem Entwurf (+3 €/+6 € und 1,50 € Wartung am Tag je Terrasse) hätte es über neun Jahre gedauert, darum hat Leyla die Zuschläge angehoben.

**Anders als geplant:**

- Der Träger reicht bis zur nächsten Stütze zurück, die mindestens 3 m hinter der Kante steht. 2 m waren zu wenig.
- Träger dürfen Ende an Ende aneinandergeschraubt werden, sonst fiele ein angesetztes Stück aus der Rechnung.
- Ab 85 % Auslastung warnt das Fenster „Knapp“, weil Schnee und Alter noch dazukommen.
- Auf dem leeren Dach hält ein Überstand schlechter. Der Tipp heißt dann: erst im Haus daneben ein Zimmer bauen.
- Ein Reklameschild an der Hauswand sperrt neue Räume auf jedem Stockwerk, nicht nur Überstände.
- Liegt unter der Decke schon ein Träger (Zimmer zwischen zwei Überständen), wird die Stütze dort geteilt. Ohne diese Regel brach die Baufirma den Auftrag ab; gefunden in der Bedienprobe.

**Gespielt geprüft:** Gäste erreichen und mieten Zimmer im Überstand, Kabel und Rohre lassen sich hineinlegen, die Baufirma baut ihn Stück für Stück.
