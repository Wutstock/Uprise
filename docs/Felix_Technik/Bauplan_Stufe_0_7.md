# Bauplan Stufe 0.7 – Leben im Haus

**Fassung:** 1.0 · **Datum:** 11.12.2026 · **Rollen:** Felix (Programmteile), Leyla (Spielregeln, Zahlen), Emre (Bilder, Ansicht) · **Prüfung:** Leyla (Regeln) ✅ und Emre (Bedienung) ✅, siehe Abschnitte 13 und 14
**Status:** ✅ freigegeben (Norman 11.12.2026: „Freigeben, loslegen“). Früher: 🟡 Entwurf.
**Grundlage:** Konzept `docs/Leyla_Inhalt/Konzept_Stufe_0_7_Leben_im_Haus.md` (Fassung 0.2, von Norman freigegeben 11.12.2026), Antworten R16-1 „Ja, Weglänge“ und R16-2 „Türhänger + Fensterlicht“, Designreferenz v0.30 (1.5 Animation, 3.3 Reichweite, 7.4 Bedürfnisse), Testliste 0.6 T-134–T-137, `docs/Code-Richtlinie.md`.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

In 0.7 werden die Gäste lebendig. Sie kommen vom linken Rand, stellen sich an der Rezeption an und gehen über Flure und Treppen auf ihr Zimmer. Morgens gehen sie ins Bad, mittags und abends zum Imbiss.

**Das ändert sich beim Spielen:**

- **Wege zählen.** Wie weit ein Gast zum Imbiss oder Bad hat, misst das Spiel in **Wegmetern**: Meter über den Flur plus 6 je Stockwerk auf der Treppe. Eine Treppe in der Nähe macht Wege kurz. Die alte feste Grenze „±1 Stockwerk und 12 m“ entfällt (deine Entscheidung R16-1).
- **Größe zählt.** Ein größerer Imbiss hat mehr Plätze und reicht weiter.
- **Schlangen.** Sind alle Plätze belegt, stellen sich Gäste sichtbar an. Kurzes Warten ist egal, langes Warten kostet Zufriedenheit. Sehr langes Warten: Der Gast gibt auf. An der Rezeption zieht er dann weiter.
- **Belegt sieht man.** Ein roter Türhänger an der Tür, nachts ein warmes Fenster (R16-2).
- **Neue Ansicht „Nähe“** (Q halten): Klick auf Imbiss oder Bad färbt die Zimmer grün, gelb, rot oder grau. Eine feine Linie zeigt den Weg.

**Noch nicht dabei:** Aufzug, Balkon, Restaurant, Bar, Wege für das Personal.

---

## 2. Was du in Stufe 0.7 tun kannst

| # | Du kannst … | Wie |
|---|---|---|
| 1 | Gästen beim Ankommen, Warten und Laufen zusehen | einfach hinschauen; bei 4× laufen sie schneller |
| 2 | sehen, welche Zimmer belegt sind | roter Türhänger, nachts warmes Fenster |
| 3 | sehen, wie nah ein Zimmer an Imbiss oder Bad liegt | Ansicht **Nähe**, dann den Dienst anklicken |
| 4 | sehen, ob ein Dienst überlastet ist | Dienst anklicken: Plätze, Schlange, Wartezeit heute |
| 5 | Wege verkürzen | Treppe näher an Zimmer und Dienste bauen |
| 6 | Schlangen abbauen | Imbiss breiter bauen oder einen zweiten; mehr Rezeptionskräfte |

---

## 3. Reihenfolge der Arbeit

| Teil | Inhalt | Spielbar danach |
|---|---|---|
| **A Wegenetz** | Stockwerke als Gänge, Treppen als Verbindung, Wegmeter von Raum zu Raum, Erreichbarkeit über echte Wege | Erreichbarkeit stimmt mit dem Bau überein |
| **B Nähe** | Reichweite in Wegmetern nach Raumgröße für Imbiss und Bad, Nähe-Wert 0–100 %, Wirkung auf die Bedürfnisse | Treppe und Lage zählen |
| **C Plätze und Schlangen** | Plätze und Bedienzeit je Dienst, Schlange, Geduld, Aufgeben, Meldung „zieht weiter: Wartezeit“ | Größe der Dienste zählt |
| **D Tagesablauf** | Gast-Zustände (im Zimmer, unterwegs, wartet, wird bedient), Ankunft vom Rand, Abreise, Figuren folgen dem Weg | Haus lebt |
| **E Bilder** (Emre) | Türhänger, Fensterlicht, Stehbilder in der Schlange, Treppe hoch/runter laufen, Seufzer-Blase | Stufe 0.7 in Pixelgrafik |
| **F Ansicht „Nähe“** | Farben je Zimmer, Weglinie, Raumfenster mit Plätzen und Wartezeit | alles ist sichtbar |
| **G Balance und Spielstand** | 0.6-Stände laden, Jahrestest (Leyla) | Abnahme |

Jeder Teil endet mit grünem `pruefen.cmd`, Pull Request nach `main` und einer Zeile im Prüfprotokoll 0.7.

---

## 4. Wegenetz (Teil A)

- **Gang je Stockwerk:** Auf jedem Stockwerk läuft ein gedachter Gang vor den Räumen entlang (das Haus ist 6 m tief). Man kann überall dort gehen, wo auf diesem Stockwerk ein fertiger Raum steht. Eine **Lücke ohne Raum unterbricht** den Gang (Annahme M1).
- **Treppe:** Eine Treppe auf Stockwerk k verbindet k mit k+1, und zwar an ihrer eigenen Stelle (x). Oben muss dort ein Raum stehen, sonst führt sie ins Leere (Annahme M2).
- **Erdgeschoss:** Der linke Rand (Bushaltestelle/Parkplatz) ist mit dem Erdgeschoss-Gang verbunden.
- **Wegmeter:** waagerecht 1 je Meter, je Stockwerk auf der Treppe 6 (Konzept L4). Kürzester Weg mit einem einfachen Suchverfahren über die Knoten „Raummitte“ und „Treppe unten/oben“.
- **Erreichbar** heißt jetzt: Es gibt einen Weg vom linken Rand. Bisher reichte irgendeine Treppe auf jedem Stockwerk darunter. Neu ist ein Raum auch dann nicht erreichbar, wenn die Treppen nicht übereinander passen oder eine Lücke im Weg liegt.
- **Sicherung für alte Häuser:** Ist ein Zimmer nach der neuen Regel nicht mehr erreichbar, nach der alten aber schon, erscheint ⚠ „Kein Weg zu Zimmer …“ mit Sprung zur Stelle. Gäste darin bleiben bis zur Abreise. Neue Gäste kommen erst wieder, wenn ein Weg da ist (Annahme M3).
- Das Wegenetz wird nach jeder Bauänderung neu gerechnet und nicht gespeichert.

---

## 5. Nähe (Teil B, R16-1)

| Dienst | Reichweite | Plätze (gleichzeitig) |
|---|---|---|
| Imbiss | 24 Wegmeter bei 3 m, je Meter mehr +4 (L5) | 1 je Meter Breite |
| Gemeinschaftsbad | 18 Wegmeter bei 3 m, je Meter mehr +3 (Annahme M4) | 1 je 1,5 m Breite; versorgt weiter 4 Zimmer bei 3 m, +1 je m, höchstens 8 (R14-1) |
| Rezeption | ganzes Haus (jeder Gast muss einmal hin) | 1 je Rezeptionskraft |

- **Nähe-Wert** = 100 % direkt daneben, fällt gleichmäßig bis 0 % am Rand der Reichweite. Außerhalb: nicht versorgt.
- **Zuteilung:** Jedes Zimmer zählt zum nächsten Dienst (kürzester Weg), der noch Platz hat. Beim Bad zählt dabei weiter die Zimmerzahl je Bad.
- **Wirkung (Leyla):** Imbiss: Soziales = 35 ohne, 75 mit Imbiss wie bisher, dazu bis +10 bei 100 % Nähe. Bad: Mangel wie bisher ohne Bad; mit Bad bis +5 Komfort bei 100 % Nähe (Annahme M5). Nähe soll belohnen, nicht bestrafen. Ein vernünftig gebautes 0.6-Haus wird nicht schlechter.
- Bisherige Klasse `Imbissreichweite` wird zu `Gaeste/Naehe` (eine Aufgabe: Reichweite und Nähe für alle Dienste). `Zimmermarkt.BadZuteilung` nutzt sie.

---

## 6. Plätze und Schlangen (Teil C)

| Dienst | Bedienzeit (Spielmin.) |
|---|---|
| Rezeption | Check-in 5, Check-out 3 |
| Imbiss | 20 |
| Bad | 15 |

- **Schlange:** Wer keinen Platz bekommt, stellt sich an. Wer zuerst kommt, wird zuerst bedient.
- **Geduld:** Rucksacktouristen ×1,5, Standardgäste ×1 (Annahme M6).
- **Warten (L3):**

| Wartezeit (× Geduld) | Folge |
|---|---|
| bis 15 Spielmin. | keine |
| 15–45 Spielmin. | Zufriedenheit des Tages sinkt bis −10, Seufzer-Blase über dem Gast |
| über 45 Spielmin. | gibt auf: Imbiss ohne Essen (wie ohne Imbiss), Bad wie ohne Bad an diesem Tag, Rezeption: zieht weiter (Meldung wie „zu teuer“) |

- **Stoßzeiten:** Damit Schlangen entstehen können, wollen die Gäste nicht gleichmäßig, sondern zu Zeiten: Bad 6–9 Uhr, Imbiss 12–14 und 18–21 Uhr, jeder Gast mit eigenem Zufallsversatz.
- **Raumfenster eines Dienstes:** „Plätze 2 von 3 belegt · Schlange 4 · Wartezeit heute Ø 12 min“.

---

## 7. Tagesablauf (Teil D)

- **Zustand je Gast** im Kern: `ImZimmer`, `Unterwegs(von, nach, ab, bis)`, `Wartet(dienst, seit)`, `WirdBedient(dienst, bis)`, `Weg` (abgereist). Gerechnet wird nur, wenn sich der Zustand ändert (Ereignisliste nach Uhrzeit), nicht jedes Bild.
- **Ablauf:** Ankunft am linken Rand → Rezeption (Schlange, Check-in) → Zimmer → Bedürfnisse nach Stoßzeit → nachts im Zimmer → Abreisetag: Rezeption (Check-out) → linker Rand.
- **Wegzeit:** 1 Wegmeter = 0,1 Spielminute (L1). Ein Weg von 30 m dauert 3 Spielminuten. Das Bild spielt ihn passend zur Spielzeit ab (bei 1× rund 1,5 echte Sekunden).
- **Figuren:** `Figurenweg` wird erweitert: Statt Plätzen im Raum folgt die Figur den Knoten des Weges, auf der Treppe schräg. Gezeichnet werden nur Figuren im sichtbaren Ausschnitt.
- **Gast weg, Zimmer belegt:** Der Türhänger bleibt, solange der Gast eingecheckt ist, auch wenn er gerade beim Imbiss sitzt.
- **Bisherige Tagesrechnung bleibt der Kern der Abrechnung** (Belegung, Preis, Zufriedenheit am Tagesende). Die Wege liefern nur zusätzliche Werte (Wartezeit, Aufgeben, Nähe) in die Tagesrechnung. So bleiben Geld und Balance aus 0.6 nachvollziehbar (Annahme M7).

---

## 8. Bilder und Ansicht (Teile E und F, Emre)

- **Türhänger:** 4 × 7 Pixel, rot, an der Tür jedes belegten Zimmers; Zusatzbild über dem Zimmerbild.
- **Fensterlicht:** Ab 19 Uhr bis 6 Uhr leuchtet das Fenster belegter Zimmer warm gelb. Um 23 Uhr wird es bei der Hälfte dunkler („schläft“), Zufall je Zimmer.
- **Schlange:** Stehbilder vor dem Raum, 0,6 m Abstand; mehr als 6 Wartende: „+3“ über der Schlange.
- **Treppe:** Laufbilder schräg (vorhandene Laufbilder, um 1 Pixel je Bild versetzt).
- **Seufzer-Blase:** kleine Wolke „…“ über wartenden Gästen ab 15 Minuten.
- **Ansicht „Nähe“:** im Q-Menü. Ohne Auswahl: jedes Zimmer nach Nähe zum nächsten Imbiss (Umschalter Imbiss/Bad oben). Mit Klick auf einen Dienst: dessen Zimmer. Farben grün ≥ 66 %, gelb ≥ 33 %, rot > 0 %, grau = außer Reichweite; die Farben wie bei Lärm und Wärme. Die Weglinie geht zum gewählten Zimmer bzw. beim Dienst zum entferntesten versorgten Zimmer.
- **Zahlen in %** erst nach Forschung „Messtechnik 1“, vorher nur Farben (wie F3 in 0.6).

---

## 9. Spielstand

Gespeichert wird neu: Zustand je Gast (Ort, seit wann, Ziel) und Wartezeit heute je Dienst. Wegenetz und Nähe werden aus dem Bau gerechnet. **0.6-Stände** laden mit allen eingecheckten Gästen „im Zimmer“, leeren Schlangen. Normans Stände bleiben spielbar (Prüffall 84).

---

## 10. Datendateien und Programmteile (Felix)

| Was | Wo | Aufgabe |
|---|---|---|
| `leben.json` (neu) | `src/Uprise.Core/Daten/` | Wegmeter Treppe, Wegzeit, Reichweiten, Plätze, Bedienzeiten, Geduld, Stoßzeiten, Warte-Stufen |
| `Wege/Wegenetz` | Kern | Knoten und Kanten aus Raumplan, neu bei Bauänderung |
| `Wege/Wegsuche` | Kern | kürzester Weg in Wegmetern, mit Zwischenspeicher je Bauzustand |
| `Gaeste/Naehe` | Kern | Reichweite, Nähe-Wert, Zuteilung Zimmer → Dienst (ersetzt `Imbissreichweite`) |
| `Gaeste/Dienststelle` | Kern | Plätze, Schlange, Bedienen eines Dienstes |
| `Gaeste/Tagesablauf` | Kern | Zustände und Ereignisliste je Gast |
| `Raumplan.Erreichbar` | Kern | fragt das Wegenetz |
| `Figurenweg` | Kern | Figur folgt Wegknoten |
| `BauAnsicht.Leben` | Godot | Türhänger, Fensterlicht, Schlangen, Blasen |
| Ansicht „Nähe“ | Godot | Farbflächen und Weglinie |

Alle Regeln als Klassen mit einer Aufgabe, Werte in Dateien, Abhängigkeiten über den Konstruktor (Code-Richtlinie).

---

## 11. Prüffälle (automatische Tests im Kern)

| Nr. | Fall | Erwartung |
|---|---|---|
| 76 | Zimmer Stockwerk 1 bei x = 20, Treppe bei x = 0–2 | Weg vom Rand = 1 + 6 + 19 ≈ 26 Wegmeter |
| 77 | Gleiches Zimmer, zweite Treppe bei x = 18 | Weg wird kürzer (über die nähere Treppe) |
| 78 | Lücke von 3 m ohne Raum auf Stockwerk 1 | Zimmer dahinter nur über eine eigene Treppe erreichbar |
| 79 | Treppe auf Stockwerk 1, darüber kein Raum | führt ins Leere, Stockwerk 2 nicht erreichbar |
| 80 | Imbiss 3 m, Zimmer 20 / 30 Wegmeter entfernt | Nähe ≈ 17 % / außer Reichweite |
| 81 | Imbiss 3 m, 6 Gäste um 12 Uhr | 3 bedient, 3 warten; nach 20 min die nächsten |
| 82 | Rezeption 1 Kraft, 15 Ankünfte in 1 Stunde | Schlange; wer über 45 min warten müsste, zieht weiter, mit Meldung |
| 83 | Rucksacktourist wartet 50 min | gibt nicht auf (Geduld ×1,5 = 67 min) |
| 84 | 0.6-Spielstand (auch „Hotel zur wilden Heidi“) laden | Gäste im Zimmer, keine Fehler, kein Zimmer verliert den Weg (Startmotel) |
| 85 | Jahrestest (Leyla) | ordentlicher Spieler bleibt im Plus, mindestens 8 Zimmer, Zufriedenheit nicht schlechter als in 0.6 bei gleicher Spielweise, Ø Wartezeit Imbiss unter 15 min |

---

## 12. Fragen an Norman

Das Konzept ist freigegeben, R16 ist beantwortet. **Einzige Frage: Freigabe dieses Bauplans** (die Annahmen M1–M7 kannst du einzeln ablehnen).

---

## 13. Prüfung Leyla (Regeln, Zahlen) ✅ 11.12.2026

- Reichweiten passen zur alten Regel: Ein 3-m-Imbiss mit Treppe daneben erreicht ±1 Stockwerk und gut 12 m nach links und rechts (24 − 6 − Weg zur Treppe). Ein ordentliches 0.6-Haus verliert also nichts.
- Nähe wirkt nur als Bonus (M5), Wartezeit nur bei Überlast. Darum kippt die Balance aus 0.6 nicht. Prüffall 85 sichert das ab.
- Hinweis: Die Rezeption bekommt mit 5 min Check-in bei 12 Check-ins je Kraft und Tag (gaeste.json) keine Dauerschlange. Die Schlange entsteht nur bei Busankunft. Das ist gewollt.

## 14. Prüfung Emre (Bedienung, Bild) ✅ 11.12.2026

- Türhänger und Fensterlicht sind ohne Text verständlich (Norman R16-2). Fensterlicht hilft vor allem in weiter Zoomstufe.
- Ansicht „Nähe“ nutzt dieselben drei Farben wie Lärm/Wärme, keine neue Legende nötig. Grau für „außer Reichweite“ ist neu und kommt in die Legende.
- Bei sehr vielen Wartenden „+3“ statt einer endlosen Reihe, damit Nachbarräume nicht verdeckt werden.

---

## 15. Annahmen des Teams (Norman kann widersprechen)

| Nr. | Annahme |
|---|---|
| M1 | Jedes Stockwerk hat einen gedachten Gang vor den Räumen; eine Lücke ohne Raum unterbricht ihn |
| M2 | Eine Treppe auf Stockwerk k führt an ihrer Stelle nach k+1; oben muss ein Raum stehen |
| M3 | Alte Häuser: Zimmer ohne Weg bekommen ⚠ „Kein Weg“, Gäste bleiben bis zur Abreise |
| M4 | Bad-Reichweite 18 Wegmeter bei 3 m, +3 je Meter |
| M5 | Nähe gibt nur Bonus (Imbiss bis +10 Soziales, Bad bis +5 Komfort) |
| M6 | Geduld: Rucksack ×1,5, Standard ×1 |
| M7 | Die Tagesabrechnung bleibt, Wege liefern nur Zusatzwerte |
| M9 | Teil C rechnet die Schlangen an Bad und Imbiss am Tagesende aus den Stoßzeiten; Warteabzug zählt bei der Abreise im Schnitt je Nacht |
| M10 | Teil F: Der Umschalter Imbiss/Bad ist als zwei Einträge im Q-Menü umgesetzt („Nähe Imbiss“, „Nähe Bad“), ohne eigenen Knopf oben. Fensterlicht (Teil E) ist ein warmer Schein über dem ganzen Zimmer, weil das Querschnittsbild kein festes Fenster hat |
| M8 | Durch eine Baustelle kann man gehen (der Boden ist da), durch einen eingestürzten Raum nicht |
| L1–L5 | aus dem Konzept (Wegzeit, Plätze, Warte-Stufen, Treppe 6 Wegmeter, Imbiss 24 Wegmeter) |

---

## Änderungsverlauf

| Fassung | Datum | Was |
|---|---|---|
| 0.1 | 11.12.2026 | Erster Entwurf nach Konzeptfreigabe (Felix), geprüft Leyla und Emre |
| 1.1 | 11.12.2026 | Teil C: Andrang an Bad und Imbiss wird am Tagesende gerechnet (Annahme M9); die Schlange an der **Rezeption** (Prüffall 82) kommt mit Teil D, wenn die Gäste live ankommen |
| 1.2 | 11.12.2026 | Teile E und F umgesetzt (Annahme M10) |
| 1.3 | 11.12.2026 | Teil G: Prüffälle 84/85 grün, Prüfprotokoll 0.7 (Zufriedenheit über den Ruf verglichen; Imbiss-Wartezeit in eigenem Lauf mit Imbiss gemessen) |
| 1.0 | 11.12.2026 | Von Norman freigegeben. Teil A: Baustellen zählen als begehbarer Gang (Annahme M8), eingestürzte Räume nicht |
