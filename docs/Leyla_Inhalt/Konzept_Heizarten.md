# Kurzkonzept: Heizarten

Fassung 0.1 · 26.12.2026 · Leyla (Inhalt), Technik-Teil Felix. Die Gegenprüfung durch Emre folgt mit dem Bauplan.

## 1 Worum es geht
Norman 26.12.2026: „Dann bitte heizarten und minikarte.“ Heute heizt jedes Gästezimmer mit einem eigenen Holzofen. Dazu kommen Öl, Gas und Strom.

**Schon entschieden (Designreferenz 4.8 und 3.4):**
- Forschungsweg Holz → Öl → Gas → Strom.
- Öl und Gas laufen über eine Zentralheizung mit Kessel und Heizungsrohren. Sie ersetzt die Einzelöfen nach und nach, also Zimmer für Zimmer.
- Lager für Öl und Gas sind neben Gästezimmern verboten.
- Wärme ist nur in Gästezimmern Pflicht.

## 2 Die vier Heizarten im Spiel

| Heizart | Was man baut | Vorteil | Nachteil |
|---|---|---|---|
| Holz (heute) | Ofen im Zimmer | sofort da, kein Netz | Hausmeister muss nachlegen, kleines Ofenfeuer möglich |
| Öl | Ölkessel im Technikraum, Raum „Öltank“, Rohre, Heizkörper | niemand legt nach | Tank braucht Platz und Abstand, etwas Geruch neben dem Tank |
| Gas | Gaskessel im Technikraum, Gasanschluss am Haus, Rohre, Heizkörper | günstig im Betrieb, kein Tankraum | Explosionsgefahr bei schlechtem Zustand (Frage R42-1) |
| Strom | Elektroheizkörper im Zimmer | keine Rohre, kein Kessel, sauber | teuer im Betrieb, braucht viel Strom |

**So stellt man um:** Forschen, Kessel einbauen, Heizungsrohre ziehen (wie Wasserrohre), dann je Zimmer per Rechtsklick „Heizkörper einbauen“. Bis dahin brennt der Ofen weiter, kein Zimmer wird beim Umbau kalt.

**Reicht der Kessel nicht,** bleiben die Zimmer am Ende der Leitung kalt, wie heute beim Strom. Die Versorgungsansicht bekommt dafür „Wärme“ als dritte Leitungsart.

## 3 Startwerte (Vorschlag Leyla, zu OF-023)
Alle Zahlen sind Vorschläge. Sie werden vor der Übergabe mit dem Testspieler nachgemessen.

| Wert | Holz | Öl | Gas | Strom |
|---|---|---|---|---|
| Anschaffung | 40 € je Zimmer | Kessel 450 €, Tank 150 € | Kessel 700 €, Anschluss 300 € | – |
| Heizkörper je Zimmer | – | 30 € | 30 € | 60 € |
| Plätze im Technikraum | – | 2 | 1 | – |
| Reicht für | 1 Zimmer | 12 Zimmer | 20 Zimmer | 1 Zimmer |
| Verbrauch je Zimmer und Heiztag | 1,00 € | 0,90 € (zuerst 1,20 €) | 0,60 € (zuerst 0,80 €) | 2,00 € und 1 kW |
| Fester Betrag am Tag | – | 1 € | 2 € | – |
| Hausmeister je Zimmer und Heiztag | 10 Minuten | keine | keine | keine |

Heizungsrohre: Eisen 5 € je Meter (bis 12 Zimmer), Kupfer 9 € je Meter (bis 30 Zimmer).

**Warum sich Öl trotz höherem Verbrauch lohnen kann:** Ein Hausmeister schafft 12 Öfen am Tag und kostet 20 € Lohn. Bei 20 Zimmern mit Öfen braucht man zwei. Mit Zentralheizung reicht einer für die übrigen Aufgaben. Ob der Abstand passt, zeigt die Messung.

## 4 Technik in Kürze (Felix)
- `Medium` bekommt „Wärme“. Das Netz beginnt am Kessel, nicht am Hausanschluss.
- `Raum.Ofen` (ja/nein) wird zu einer Heizart je Raum. Alte Spielstände laden weiter: Ofen = Holz.
- Heizarten und Werte stehen in `heizung.json`, damit Zahlen ohne Programmieren änderbar bleiben.
- Das Zimmerteil „Heizung“ (Komfort) heißt heute in Stufe 2 „Besserer Ofen“ und in Stufe 3 „Heizkörper“. Die Namen passen dann nicht mehr und werden neutral.

## 5 Prüffälle (Vorschlag 166–173)
Forschungsweg · Öltank neben Gästezimmer wird abgelehnt · Zimmer mit Heizkörper warm nur mit Rohr und Kessel · Kessel zu klein: hintere Zimmer kalt · Umbau ohne kalten Tag · Strombedarf der Elektroheizung · Gasunfall nur bei schlechtem Zustand · alter Spielstand heizt weiter mit Holz.

## 6 Annahmen
- H-1 🟡 Der Gasanschluss kommt aus der Straße, ein eigener Gastank entfällt.
- H-2 🟡 Holz bleibt erlaubt, man muss nicht umstellen.
- H-3 🟡 Photovoltaik gehört nicht zu diesem Paket.

## 7 Frage an Norman
**R42-1:** Was passiert, wenn ein vernachlässigter Gaskessel hochgeht? Vorschlag: Schaden im Technikraum und in den Räumen daneben, aber kein Einsturz.

✅ Norman 26.12.2026: „Schaden, aber kein Einsturz“. Gebaut und nachgerechnet: `docs/Felix_Technik/Bauplan_Heizarten.md`.
