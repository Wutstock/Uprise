# Kurzkonzept: Minikarte und Karte

Fassung 0.1 · 26.12.2026 · Emre (Form), Technik-Teil Felix. Die Gegenprüfung durch Leyla folgt mit dem Bauplan.

## 1 Worum es geht
Norman 26.12.2026: „Die minikarte wird sowieso ein größerer Abschnitt.“ Im Spiel gibt es zwei Dinge, die so heißen könnten:

| | Turmübersicht | Karte |
|---|---|---|
| Wo | kleines Bild rechts oben | eigene Ansicht, Taste F3 |
| Zeigt heute | den Turm als farbige Kästchen, Rahmen für den Ausschnitt, rote Punkte | das eigene Grundstück von oben mit Haltestelle und Parkplatz |
| In der Designreferenz | UI-Konzept F-UI-07 | 2.3 Außenwelt, OF-078 (zurückgestellt) |

Frage R42-2 klärt, welche gemeint ist. Vorschlag: beide, erst A, dann B.

## 2 Teil A: Turmübersicht
✅ Gebaut am 26.12.2026, siehe `docs/Felix_Technik/Bauplan_Turmuebersicht.md`.

- Rahmen und Farben im Pixel-Holz-Stil.
- Größe umschaltbar: klein, groß, zugeklappt.
- Der Keller ist mit drauf. Heute endet das Bild am Boden.
- Der Rahmen lässt sich ziehen, die Kamera folgt.
- Die Farben folgen der gewählten Ansicht, zum Beispiel Statik, Geld oder Versorgung.
- Probleme und Neuigkeiten bekommen dieselben Zeichen wie in der Infoleiste.

## 3 Teil B: Karte der Umgebung (Ebene 2)
Grundlage ist Designreferenz 2.3.
- Jedes Spiel erzeugt eine eigene Landschaft mit Bergen, Wäldern und Straßen.
- Unbekanntes liegt im Nebel. Städte und Flughäfen werden mit der Zeit entdeckt.
- Man zoomt vom Grundstück bis zur ganzen Region.
- Nachbargrundstücke sind sichtbar und kaufbar (ab 3 Sternen, jeder Kauf 50 % teurer, R10).
- Später: Außenanlagen, Straßenausbau, Lieferketten.

Was eine entdeckte Stadt genau bringt und wie schnell entdeckt wird, ist noch offen. Dafür kommt ein eigenes Inhaltskonzept von Leyla.

## 4 Technik in Kürze (Felix)
- Teil A: `Turmuebersicht.cs` wird erweitert. Neu gezeichnet wird weiter nur bei Änderungen.
- Teil B: Die Landschaft entsteht im Kern aus der Startzahl, wie der Boden. Gespeichert wird nur, was entdeckt und gekauft ist.

## 5 Frage an Norman
**R42-2:** Welche Karte meinst du? Vorschlag: beide, zuerst die Turmübersicht, danach die Karte der Umgebung in eigenen Schritten.

✅ Norman 26.12.2026: „Beide, erst die kleine“.
