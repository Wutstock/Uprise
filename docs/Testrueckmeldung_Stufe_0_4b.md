# Testrückmeldung Stufe 0.4b – geordnete Liste

**Fassung:** 1.3 · **Datum:** 09.12.2026 · **Quelle:** Normans zweiter Test am PC (09.12.2026 abends, 15 Bildschirmfotos)
**Zusammengestellt:** Felix (Technik) · **Gegengeprüft:** Emre (Form, Verständlichkeit) ✅, Leyla (Inhalt, Regeln) ✅
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

Die Nummern schließen an die erste Liste an (`Testrueckmeldung_Stufe_0_4.md`, T-01 bis T-25). Gruppen wie dort:

- **A Fehler:** werden direkt behoben.
- **B Fragen von Norman:** werden beantwortet.
- **C Größere Wünsche ans Konzept:** brauchen eine Entscheidung von Norman (Fragerunden unten), dann Designreferenz und OFFEN.md.
- **D Kleinigkeiten:** schnell gemacht, ändern nichts am Konzept.

---

## A Fehler (direkt behoben)

| Nr. | Was Norman gesehen hat | Ursache (Felix) | Behebung | Status |
|---|---|---|---|---|
| T-29 | Die Pfeile der neuen 1-m-Stützen im Fenster „Raum einrichten“ erscheinen erst verzögert | Die Ansicht wurde nach dem Neurechnen der Stützen nicht sofort neu gezeichnet | Wird jetzt sofort neu gezeichnet | ✅ 09.12. |
| T-30 | Karte am Mauszeiger sagt „Bringt Geld“, daneben steht −6 € | Gäste zahlen erst bei der Abreise. Bis dahin zählen nur die Kosten; der Text schaute nicht auf die Zahl | Steht der Schnitt im Minus, obwohl ein Gast da ist, heißt es jetzt: „Ein Gast wohnt hier und zahlt bei der Abreise. Bis dahin zählen nur die Kosten …“ | ✅ 09.12. |
| T-31 | Infofenster zeigt −7 €, die Karte am Mauszeiger −6 € | Das offene Infofenster wurde bei neuen Buchungen nicht aufgefrischt | Infofenster frischt sich bei jeder Buchung auf | ✅ 09.12. |
| T-34 | Oben leuchten „1“ und „4“ gleichzeitig (Norman: „Schwierigkeit“; gemeint sind die Tempo-Knöpfe 1× und 4×) | Eigenheit von Godot: Knöpfe einer Gruppe, die das Spiel selbst umschaltet, schalten die anderen nicht aus | Es leuchtet immer nur ein Knopf (gilt auch für Baugruppe, Material, Last, Tiefe) | ✅ 09.12. |
| T-35 | Bei offenem Baumenü (z. B. Tragwerk) sollen Rechtsklick und Esc erst das Menü unten schließen | Rechtsklick öffnete gleich das Kontextmenü | Erst schließt die Baugruppe (zurück zu „Auswählen“), erst danach öffnen Rechtsklick/Esc Kontext- bzw. Pausemenü. Ein halb gezogener Rahmen wird wie bisher zuerst verworfen | ✅ 09.12. |
| T-36 | Eine Überlastung verschwand, ohne dass man einen Einsturz sah; die Räume oben blieben stehen („Steht auf keiner Decke mehr“) | Eingebrochen war der lange Boden des Flurs (9 m frei zwischen 9 und 18 m) unter dem Komfortzimmer. Die Räume darauf wurden nicht mitgenommen | Räume ohne Decke stürzen jetzt mit ein: großes rotes **X**, Schrift „eingestürzt“, Zustand 0 %, der Gast geht ohne zu zahlen. Reparieren geht erst, wenn wieder eine Decke darunter ist (Norman: „erstmal mit einem großen X ausxen“) | ✅ 09.12. |

## B Fragen von Norman (beantwortet)

| Nr. | Frage | Antwort | Status |
|---|---|---|---|
| T-26 | Braucht die Rezeption Personal oder wird automatisch jemand eingestellt? | Sie braucht Personal. Zum Start ist schon eine Kraft angestellt (Doris Klingel, 6–22 Uhr, 12 Check-ins am Tag). Weitere stellt man in der Verwaltung unter „Personal“ ein; ab zwei Kräften ist rund um die Uhr offen. Eine feste Zuordnung „diese Person an diese Rezeption“ gibt es noch nicht (Wunsch T-51) | ✅ |
| T-27 | Warum steht beim Zimmer plötzlich +13 €? | Der Gast hat bei der Abreise bezahlt. Die Zahl ist der Schnitt der letzten 7 Tage, darum springt sie nach einer Zahlung nach oben | ✅ |
| T-28 | Was sind die braunen Haufen? | Trümmer von eingestürzten Teilen, sie liegen am Boden. Wegräumen mit dem Knopf „Trümmer räumen“. Das **Absinken** ist das Einsinken der Fundamente in weichen Boden (Moorlinse); tiefere Fundamente oder Probebohrung vorher helfen | ✅ |
| T-32 | Der Flur war beim Bau des Bads plötzlich weg – abgerissen? | Nein. Auf dem Foto vom Bad-Rahmen gab es noch keinen Flur: Der Flur-Rahmen war gezogen, aber nicht mit „Bauen“ bestätigt; ein neuer Rahmen verwirft den alten. Verbesserung siehe D-Punkt T-32a | ✅ |
| T-33 | War meine nachträgliche Stütze nötig? | Damals nicht: Das Tragwerk war höchstens zu 19 % belastet. Der spätere Einsturz kam vom langen Flurboden (T-36) | ✅ |

## C Größere Wünsche ans Konzept (Entscheidung Norman)

| Nr. | Wunsch | Vorschlag Team | Status |
|---|---|---|---|
| T-38 | Raumgruppe „Gästezimmer“: erst Rahmen ziehen, dann Einfach/Standard/Komfort wählen | Ja: unter „Räume“ ein Eintrag „Gästezimmer“; im Fenster nach dem Ziehen drei Knöpfe mit Preis, was nicht passt (z. B. Komfort ohne Fenster), ist grau mit Grund | ✅ 09.12. (Norman R5-1: ja) |
| T-39 | Spielfeld und Texte getrennt skalieren (Texte sind jetzt zu groß) | Ja: zwei Regler „Oberflächengröße“ und „Schriftgröße“; der Spielfeld-Zoom bleibt beim Mausrad | ✅ 09.12. (Norman R5-2: ja) |
| T-40 | Hotelname beim Spielstart, oben angezeigt | Eingabe im Fenster „Neues Spiel“ mit Zufallsvorschlag, oben links in der Statusleiste | ✅ 09.12. (Norman R6-1: ja) |
| T-41 | Wege zu Bad und Imbiss beeinflussen Komfort und Preis | Mit echtem Laufen der Gäste (gehört zu Flur/Wege, später) | 🔴 |
| T-42 | Bedürfnisse mit Warteschlange und Plätzen je Raum; Imbiss bringt Geld | Gehört zu Stufe 0.5/0.6 (Versorgung, Bedürfnisse) | 🔴 |
| T-43 | Baupläne und Raumvorlagen als Forschung | In den Tech-Tree aufnehmen | 🔴 |
| T-44 | Ausklappbare Übersicht rechts: wird gebaut, wird geforscht, Personal | Passt zur „Turmübersicht“ im UI-Konzept; als Klapp-Liste | ✅ 09.12. (Norman R7-1: ja) |
| T-45 | Warnsymbol oben mit Liste dringender Probleme, per Rechtsklick eine Zeit lang ausblendbar | Baut auf der vorhandenen Problemliste auf | ✅ 09.12. (Norman R6-2: ja) |
| T-46 | Reihenfolge von Bauliste und Forschung per Ziehen ändern, Fortschritt bleibt | Gebaut: Griff ⠿ in der Baustellenliste und in der Warteschlange der Forschung. Aufträge an derselben Stelle und Voraussetzungen bleiben in ihrer Reihenfolge | ✅ 09.12. |
| T-47 | Reiter „Zufriedenheit“ im Rauminfo (rot/grün je Punkt) | Gebaut: ✔ grün / ✘ rot je Bedürfnis, wichtigstes zuerst, „fehlt am meisten“ mit Tipp; freie Zimmer zeigen, was sie bieten | ✅ 09.12. |
| T-48 | Geld: links Einnahmen, rechts Ausgaben, rot/grün, Summenzeile | Ja, für die Verwaltung „Geld“ | ✅ 09.12. (Norman R7-2: ja, als GuV/Bilanz) |
| T-51 | Personal gezielt der Rezeption zuteilen | Kommt mit mehreren Rezeptionen | 🔴 |

## D Kleinigkeiten

| Nr. | Wunsch | Umsetzung | Status |
|---|---|---|---|
| T-32a | Ein gezogener, nicht bestätigter Rahmen geht beim nächsten Ziehen still verloren | Gebaut: Meldung „Voriger Rahmen … nicht gebaut, verworfen“; ist der neue Rahmen rot, bleibt der alte offen | ✅ 10.12. |
| T-37 | Überlastete Teile deutlicher, bevor sie brechen | Gebaut: Teil blinkt rot (auch in der Pause, in jeder Ansicht), am Teil steht „bricht in ~3 Std.“ bzw. „bricht gleich!“ | ✅ 10.12. |
| T-49 | Höchstens eine Nachkommastelle, lieber keine | Meterangaben jetzt mit höchstens einer Stelle; Geld und Prozent ohne Stelle | ✅ 09.12. |
| T-50 | Karte am Mauszeiger: aktueller Gewinn/Verlust und dringendstes Bedürfnis | Gewinn/Verlust steht jetzt auch in der normalen Ansicht. Das dringendste Bedürfnis steht jetzt auch in der Karte („Fehlt am meisten“) | ✅ 09.12. |

## Regeln und Personal

| Nr. | Was | Umsetzung | Status |
|---|---|---|---|
| T-52 | Neue Leitplanke von Norman: „Alle Informationen sollen schnell und klar für den Spieler ersichtlich sein und es soll intuitiv sein.“ | Designreferenz v0.26, Leitplanke L13 | ✅ 09.12. |
| T-54 | Token sparen in allen Abläufen (Norman 09.12.2026) | `docs/Sparsam_arbeiten.md`, `CLAUDE.md`, DR-Leitplanke L14, Vorschlag für die Akten an Sabine | ✅ 09.12. |
| T-53 | Stellenakte „UI-/UX-Experte“ für Sabine – nur zur Überlegung, projektübergreifend (auch Mining Inc.) | Entwurf im Ordner `00_Personal_Allgemein` | ✅ 09.12. |

---

## Entscheidungen

| Datum | Frage | Entscheidung Norman |
|---|---|---|
| 09.12.2026 | R5-1 Gästezimmer als ein Eintrag (T-38) | ✅ Ja: Rahmen ziehen, dann Einfach/Standard/Komfort mit Preis wählen; was nicht passt, grau mit Grund |
| 09.12.2026 | R5-2 Schrift getrennt skalieren (T-39) | ✅ Ja: eigener Regler „Schriftgröße“ neben „Oberflächengröße“, Spielfeld-Zoom mit dem Mausrad |
| 09.12.2026 | R6-1 Hotelname (T-40) | ✅ Ja: Name beim neuen Spiel mit Zufallsvorschlag, oben links |
| 09.12.2026 | R6-2 Warnsymbol oben (T-45) | ✅ Ja: ⚠ mit Zahl, Klick = Liste, Rechtsklick blendet einen Eintrag einen Spieltag aus |
| 09.12.2026 | R7-1 Klapp-Übersicht rechts (T-44) | ✅ Ja |
| 09.12.2026 | R7-2 Geld links/rechts (T-48) | ✅ Ja, „möglichst alles als Bilanz bzw. GuV, damit es einen buchhalterischen Stil hat“ |
| 09.12.2026 | Token sparen (T-54) | Auftrag: Möglichkeiten ausarbeiten und in Akten und Projekt festschreiben → `docs/Sparsam_arbeiten.md` |

**Umsetzung 09.12.2026, Runde 5 (Felix, geprüft von Emre):**
- **T-38:** In der Gruppe „Räume“ steht vorne „Gästezimmer“ statt drei Zimmerknöpfen. Nach dem Ziehen zeigt „Raum einrichten“ Einfach, Standard und Komfort mit Preis und Bauzeit. Was nicht passt, ist grau, der Grund steht klein direkt darunter. Der Rahmen ist grün, sobald eine Stufe passt.
- **T-39:** Pause- und Hauptmenü haben „Schriftgröße“ mit 70 / 80 / 90 / 100 / 115 / 130 % (Klick = nächste Stufe). Es ändert nur die Texte, auch die im Spielfeld und auf der Karte; Knöpfe und Bild bleiben bei der Oberflächengröße. Der Wert bleibt gespeichert.

**Umsetzung 09.12.2026, Runde 6 (Felix, geprüft von Emre und Leyla):**
- **T-40:** Im Hauptmenü steht über „Neues Spiel“ ein Feld „Name:“ mit Zufallsvorschlag (z. B. „Pension Alte Mühle“), 🎲 würfelt neu. Der Name steht im Spiel groß oben links und wird mitgespeichert. Alte Spielstände heißen „Motel“.
- **T-45:** Oben in der Statusleiste steht ⚠ mit der Zahl der dringenden Probleme (gelb, bei 0 grau). Klick öffnet die Liste: Klick auf einen Eintrag springt zur Stelle, Rechtsklick blendet ihn einen Spieltag aus, Esc schließt. Neu in der Liste: „Niemand arbeitet an der Rezeption“ bzw. „keine benutzbare Rezeption“.

**Umsetzung 09.12.2026, Runde 7 (Felix, geprüft von Leyla):**
- **T-44:** Rechts neben der Turmübersicht stehen „Wird gebaut“, „Wird geforscht“ und „Personal“ mit Anzahl, zum Start zugeklappt; Klick klappt auf. Bau und Forschung mit Restzeit und Fortschrittsbalken.
- **T-48:** Verwaltung → Finanzen als **Gewinn- und Verlustrechnung**: links Erträge (grün), rechts Aufwendungen (rot), Summen, Betriebsergebnis (ohne Bau und Forschung), Ergebnis; Zeile „Gestern“. Darunter eine kleine **Bilanz**: Aktiva Kasse, Passiva Kredit und Eigenkapital. Kredit aufnehmen/tilgen ist kein Ertrag und steht nicht in der GuV, die Zinsen schon.
- **T-54:** Regeln zum Sparen von Tokens: `docs/Sparsam_arbeiten.md` (S-01 bis S-18), Verweis in `CLAUDE.md`, Leitplanke L14 in der Designreferenz, Vorschlag für die Stellenakten an Sabine.

## Fragerunden an Norman

- **Runde 5:** R5-1 Raumgruppe „Gästezimmer“ (T-38) · R5-2 Texte und Spielfeld getrennt skalieren (T-39)
- **Runde 6:** R6-1 Hotelname (T-40) · R6-2 Warnsymbol oben (T-45)
- **Runde 7:** R7-1 Klapp-Übersicht rechts (T-44) · R7-2 Geld als GuV/Bilanz (T-48)
- **Runde 8 (09.12., Norman: beides ja):** R8-1 Reiter „Zufriedenheit“ im Rauminfo (T-47) ✅ · R8-2 Reihenfolge von Bau- und Forschungsliste ziehen (T-46) ✅

Antworten werden hier und in der Designreferenz mit Datum eingetragen.
- **Runde 9 (10.12., Norman: beides ja):** R9-1 Meldung bei verworfenem Rahmen (T-32a) ✅ · R9-2 Blinken mit Restzeit am Teil (T-37) ✅
