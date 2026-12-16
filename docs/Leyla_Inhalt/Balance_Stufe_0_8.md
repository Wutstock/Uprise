# Balance nach Stufe 0.8 – ein Spieljahr durchgespielt

Stand 17.12.2026 · Leyla (Messung und Auswertung), gegengeprüft von Felix (Rechenweg, Test `Balance08Tests`).
Auftrag Norman 16.12.2026: „Geld, Statik und Versorgung fair zusammen“, mit dem Imbiss-Gewinn je Gast.

## Wie gemessen wurde

Der „ordentliche Spieler“ aus den früheren Balance-Läufen spielt ein Jahr (4 Jahreszeiten à 7 Tage) auf allen 6 Startkarten. Er baut nach einer festen Liste, legt Leitungen und Öfen, stellt Personal ein, forscht Mauerwerk und Wohnkomfort 1. Neu für 0.8: Er baut einen Technikraum mit Generator, sobald der Strom nicht mehr reicht, und rüstet Zimmer auf, wenn über 1.500 € in der Kasse sind. Zweimal gespielt: einmal ohne Imbiss, einmal mit Imbiss als erstem Raum im 1. Stock.

## Befund 1: Die alten Läufe hatten einen Fehler in der Bauliste

Seit Stufe 0.7 führt eine Treppe von ihrem Stockwerk **nach oben**. Die Bauliste der Prüfläufe setzte die Treppe aber in den 1. Stock. Deshalb war dort oben **kein Zimmer erreichbar**, und Gäste konnten nicht hin. Die neue Liste setzt die Treppe ins Erdgeschoss (27–29 m) und baut den 1. Stock von dort aus nach links. Das betrifft nur die Testläufe, nicht das Spiel. Die älteren Prüffälle 46, 60, 69 und 85 laufen weiter mit der alten Liste; sie sollten bei Gelegenheit umgestellt werden (Felix).

## Ergebnis Jahr 1 (Mittel der 6 Startkarten)

| | ohne Imbiss | mit Imbiss |
|---|---|---|
| Zimmer am Jahresende | 7 | 5 |
| Kasse am Jahresende | ≈ 440 € | ≈ 150 € |
| kurz im Minus | ja, bis −60 € (5 von 6) | ja, bis −130 € (3 von 6) |
| Pleite | nie | nie |
| Statik höchste Auslastung | 29–95 % | 29–61 % |
| Einstürze | 1 (Startkarte 2) | 0 |
| Zimmertage ohne Strom/Wasser | gut 2 % (neues Zimmer wartet einen Tag auf die Leitung) | gut 2 % |
| Technikraum nötig | nie (Strom 8 von 12 kW) | nie |
| Zimmer aufgerüstet | nie (Kasse nie über 1.500 €) | nie |

**Geld:** knapp, aber fair. Der Spieler schafft 7 Zimmer und endet im Plus; kurze Minus-Tage entstehen, wenn er große Räume bezahlt. Das passt zu Normans Entscheidung R17 („Start 1 nur 7 Zimmer“ ist ok).

**Versorgung:** fair. Der Hausanschluss reicht im ersten Jahr; Generator und Wassertank werden erst im zweiten Jahr oder bei Komfortzimmern wichtig. Aufrüsten kann sich im ersten Jahr niemand leisten – das ist eher etwas für Jahr 2.

## Befund 2: Imbiss trägt sich im ersten Jahr nicht

- Gewinn je Gast: **8 €** (Umsatz 14 €, Ware 6 €) – rechnet richtig.
- Bei 5 Zimmern sind im Schnitt 4 belegt, davon essen nur **1 bis 2 Gäste am Tag** im Imbiss.
- Die Imbisskraft kostet **22 € am Tag**. Der Imbiss macht dadurch **etwa −15 € am Tag** Verlust.
- Er trägt sich erst ab rund **3 Essern am Tag, also etwa 8 belegten Zimmern**. Geplant waren 6 (Bauplan 0.7b).
- Der Ruf steigt mit Imbiss kaum (2,7 → 2,7–2,8), weil er spät im Jahr kommt.

**Vorschlag Leyla:** Gewinn je Gast von 8 auf **11 €** (Umsatz 16 €, Ware 5 €). Dann trägt sich der Imbiss ab etwa 6 belegten Zimmern, wie geplant. → Frage an Norman (R23-1).

## Befund 3: Setzung bricht eine Decke ohne Vorwarnung

Auf Startkarte 2 wird im 1. Stock ein Gemeinschaftsbad fertig. In der Stunde danach sinkt eine Stütze im Erdgeschoss 2 cm ein, eine Stunde später noch 1 cm. Die Decke darunter springt von 46 % auf 96 % und dann auf **197 %** – und bricht sofort, zusammen mit dem halben 1. Stock. Eigentlich soll der Spieler bei Überlast **24 Stunden** Zeit zum Reagieren haben (R15-1, „mehr Zeit vor dem Bruch“). Hier hatte er eine Stunde.

**Vorschlag Felix/Leyla:** Setzung kommt nie schneller als in kleinen Schritten über einen Tag (z. B. höchstens 0,5 cm je Spielstunde). Dann knarzt es erst, die Warnung kommt, und es bleibt Zeit für eine Stütze oder ein Fundament. → Frage an Norman (R23-2).

## Nächste Schritte

1. Normans Antworten zu R23 einbauen und den Jahreslauf wiederholen.
2. Prüffälle 46/60/69/85 auf die neue Bauliste umstellen (Felix).
3. Für Jahr 2: messen, ab wann Technikraum und Aufrüsten sich lohnen (gehört in den Bauplan 0.9).

## 6. Nachtrag 16.12.2026 abends: Runde R23 umgesetzt (Felix, geprüft Leyla)

- **R23-1 ✅ Imbiss 11 € je Gast** (Umsatz 16, Ware 5; `gaeste.json`). Neuer Lauf mit Imbiss: Gewinn je Gast genau 11,0 €. Bei 4 belegten Zimmern kommen 1–2 Gäste am Tag, der Imbiss macht damit noch −4 bis −14 € am Tag (vorher −15), auf der schwachen Karte 5 −26 €. Er trägt sich ab 2 Gästen am Tag (22 € Lohn ÷ 11 €), das sind etwa 6 belegte Zimmer – so wie geplant.
- **R23-2 ✅ Setzung langsam** (`statikregeln.json` „hoechstensCmJeStunde“). Die Karte nannte 0,5 cm je Spielstunde. Nachrechnung auf Karte 2: schon 0,5 cm in einer Stunde treiben die Decke auf 116 %, Bruch nach 5 Stunden – das ist nicht „Zeit zum Reagieren“. Darum gilt **0,1 cm je Spielstunde (2,4 cm am Tag)**: Die Decke knarzt (86–93 %), bricht aber nicht mehr. Einstürze im Jahreslauf: 0 auf allen 12 Läufen (vorher 1).
- Prüffall 23 (Boden) angepasst: Schräglage jetzt nach spätestens 5 Tagen sichtbar (vorher 2), zwischen Überlast-Warnung und Bruch liegen mindestens 4 Stunden.
