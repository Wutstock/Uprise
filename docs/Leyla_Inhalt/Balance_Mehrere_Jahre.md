# Balance über mehrere Spieljahre

Stand 26.12.2026. Auftrag Norman: „Balance messen und nachstellen“. Gemessen: Leyla (Inhalt). Testspieler, Regeln und Tests: Felix (Technik). Texte im Spiel: Emre (Form).

## Kurz

- **Geld:** Ein ordentlicher Spieler geht nie pleite. Nach 6 Jahren hat er rund 33.000 €, nach 7 Jahren rund 53.000 €. Ab dem 5. Jahr fehlt ihm etwas, wofür sich das Geld lohnt.
- **Orte anbinden:** lohnt sich, Preise bleiben.
- **Heizung:** lohnte sich vorher nie. Ein laufender Heizkörper bringt jetzt Komfort +3 und 3 € mehr je Nacht. Gas ist damit nach gut 3 Jahren bezahlt.
- **Nachbarland:** lohnte sich vorher nicht. Ein bebautes Grundstück bringt jetzt etwa 2 Gäste mehr am Tag. Es ist damit nach gut 3 Jahren bezahlt. Normans Preise (R44-2) sind unverändert.
- **Engpass Strom:** Ein Haus kommt über etwa 32 Zimmer nicht hinaus, weil am Hausanschluss nur zwei Kabel mit je 25 kW abgehen.

## So wurde gemessen

Testspieler auf 6 Karten, je 6 bis 7 Spieljahre, mit Wetter und Belohnungen. Bis zum Tag der Entscheidung spielen alle Pläne gleich. Der Unterschied danach kommt also von der einen Entscheidung. Überschuss heißt: Einnahmen minus laufende Kosten, ohne Bau und Forschung. Alle Zahlen sind Mittelwerte; Unterschiede unter etwa 300 € im Jahr sind Zufall.

## Ergebnisse

| Haus | Zimmer | belegt | Überschuss Jahr 6 | Überschuss Jahr 7 |
|---|---|---|---|---|
| Turm mit Holzöfen (Vergleich) | 32 | 22 bis 24 | 18.100 € | 19.900 € |
| Turm, alle 6 Orte angebunden | 32 | 26 bis 27 | 20.400 € | 21.400 € |
| Turm mit Öl, 10 Zimmer (neu) | 32 | 23 | 18.300 € | 19.900 € |
| Turm mit Gas, 22 Zimmer (neu) | 32 | 23 bis 24 | 19.500 € | 21.100 € |
| Niedriges Haus bis 2. Stock (Vergleich) | 19 | 16 bis 17 | 13.700 € | 14.600 € |
| Niedriges Haus mit 1 Grundstück (vorher) | 24 | 18 bis 19 | 13.200 € | nicht gemessen |
| Niedriges Haus mit 1 Grundstück (neu) | 24 | 21 | 15.900 € | 15.900 € |

- **Orte:** kosten zusammen rund 5.700 € und bringen 1.500 bis 2.300 € im Jahr.
- **Warum Heizung nichts brachte:** Heizen kostet im ganzen Haus nur rund 230 € im Jahr. Selbst geschenktes Gas hätte die rund 4.000 € für Forschung, Kessel, Rohre und Heizkörper kaum hereingeholt. Den gesparten zweiten Hausmeister (Bauplan Heizarten, Abschnitt 3) gibt es im Spiel nicht: Er ist wegen der vielen Räume ohnehin da.
- **Warum Land nichts brachte:** Mehr Zimmer allein holen keine Gäste. Der Turm zieht welche an (R27), ein breites Haus tat das bisher nicht.
- **Öl** bleibt ein Zwischenschritt zum Gas. Für sich allein bringt es kaum Geld. Der Kessel kostet deshalb 300 € statt 450 € (gerechnet, danach nicht neu gemessen).
- **Strom** passt nur für einzelne Zimmer: Im vollen Turm reichte das Kabel nur für 1 bis 2 Elektroheizkörper.

## Was geändert wurde

| Wert | vorher | jetzt | Datei |
|---|---|---|---|
| Heizkörper (Rohr und Strom), solange er läuft | nichts | Komfort +3, Zimmerpreis +3 € | `heizung.json` |
| Ölkessel | 450 € | 300 € | `einbauten.json` |
| Gäste je bebautem Nachbargrundstück | 0 | 2 am Tag (vor Jahreszeit und Ruf) | `umgebung.json` |

## Annahmen und offene Punkte

- B-1 ✅ (Norman 26.12.2026 „Ja, beide so lassen“) Heizkörper zählen wie eine Aufrüststufe: Komfort +3, Preis +3 €.
- B-2 ✅ (Norman 26.12.2026 „Ja, beide so lassen“) Ein bebautes Nachbargrundstück bringt etwa 2 Gäste mehr am Tag.
- B-3 🔴 Stärkeres Stromnetz als nächstes Ziel für das späte Spiel (dickeres Kabel, größerer Hausanschluss)?
- Mehr als ein Grundstück ist nicht belastbar gemessen: Schon beim ersten reicht der Strom nur für etwa 5 neue Zimmer.
- Der Testspieler verstärkt früh: Ohne Stützen und Fundamente unter dem 1. Stock stürzte sein Haus auf allen 6 Karten um Tag 100 ein.

## Prüffälle

196 sechs Jahre ohne Einsturz und Pleite · 197 Höhe lohnt sich · 198 Gas lohnt sich, kein Zimmer kalt · 199 Land lohnt sich (alle `Balance11Tests.cs`, Karten 2 und 3) · 200 Gäste durch Nachbarland · 201 Komfort und Preis nur bei laufendem Heizkörper.
