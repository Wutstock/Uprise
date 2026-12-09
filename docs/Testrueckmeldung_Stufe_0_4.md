# Testrückmeldung Stufe 0.4 – geordnete Liste

**Fassung:** 1.4 · **Datum:** 09.12.2026 · **Quelle:** Normans erster Test am PC (09.12.2026, 16 Bildschirmfotos)
**Zusammengestellt:** Felix (Technik) · **Gegengeprüft:** Emre (Form, Verständlichkeit) ✅, Leyla (Inhalt, Regeln) ✅
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

Jeder Punkt hat eine Nummer **T-xx**, damit wir uns darauf beziehen können. Drei Gruppen:

- **A Fehler:** Das Spiel tut etwas anderes, als es soll. Werden direkt behoben.
- **B Kleine Verbesserungen an der Bedienung:** schnell gemacht, ändern nichts am Spielkonzept.
- **C Größere Wünsche ans Konzept:** brauchen eine Entscheidung von Norman und kommen in Designreferenz und OFFEN.md.

Dazu **D**: Dinge, die dem Team beim Durchsehen der Bilder selbst aufgefallen sind.

---

## A Fehler (werden direkt behoben)

| Nr. | Was Norman gesehen hat | Ursache (Felix) | Behebung | Status |
|---|---|---|---|---|
| T-01 | Spiel startet im Fenster statt im Vollbild | Fenstermodus ist nicht eingestellt | Start im Vollbild; Alt+Enter wechselt (Vollbild an/aus kommt später ins Optionsmenü) | ✅ 09.12. |
| T-02 | Rahmen aus Versehen gezogen: Rechtsklick öffnet „Raum hier bauen“, statt abzubrechen. Esc schließt nur das Kontextmenü, der Rahmen bleibt | Rechtsklick bricht nur das Ziehen ab, nicht das schon offene Fenster „Raum einrichten“ | Rechtsklick und Esc brechen einen gezogenen Rahmen samt Fenster ab; das Kontextmenü kommt erst beim nächsten Rechtsklick | ✅ 09.12. |
| T-03 | Nach dem Loslassen wird der Rahmen grün, obwohl dort nichts gebaut werden kann; Stützen lassen sich wählen, Bauen aber nicht | Das Fenster färbt den Rahmen immer grün | Rahmen bleibt rot, oben im Fenster steht in Rot, warum es nicht geht; Stützen-Knöpfe nur, wenn gebaut werden kann | ✅ 09.12. |
| T-04 | Ziehen von links oben nach rechts unten landet ein Stockwerk zu hoch | Das Stockwerk wird nur vom Startpunkt bestimmt (oberer Rand liegt oft schon im Stockwerk darüber) | Stockwerk nach der Mitte des gezogenen Rahmens | ✅ 09.12. |
| T-05 | Infofenster eines Raums (rechts oben): kein ✕, schließt nicht bei Klick daneben, lässt sich nicht verschieben, steht weit weg vom Raum | So gebaut nach UI-Konzept 5 (fest rechts) | ✕-Knopf; Linksklick daneben schließt es (angeheftete bleiben); es öffnet sich schräg über dem Raum; an der Kopfzeile verschiebbar | ✅ 09.12. |
| T-06 | Neue Stützen im Fenster „Raum einrichten“ sieht man kaum | Neue Teile sind nur halb durchsichtig gezeichnet | Neue Teile gestrichelt umrandet und kräftiger | ✅ 09.12. |

## B Kleine Verbesserungen an der Bedienung

| Nr. | Wunsch | Vorschlag | Wer | Status |
|---|---|---|---|---|
| T-07 | „(kaputt)“ beim Raumnamen in Rot | Nur die Schrift rot, wie gewünscht | Emre | ✅ 09.12. |
| T-08 | Tempo und Pause deutlicher | Gewähltes Tempo als heller Knopf; bei Pause ein großes „PAUSE“ oben in der Mitte | Emre | ✅ 09.12. |
| T-09 | Leertaste springt zum Ereignis: Stelle kurz hervorheben | Kamera zentriert schon; dazu blinkt an der Stelle 2 Sekunden ein Rahmen | Emre | ✅ 09.12. |
| T-10 | Raster im Hintergrund und Hilfslinien am Mauszeiger nur beim Bauen | Siehe Frage R1-2 (hängt am „Baumodus“) | Emre | ✅ 09.12. |
| T-11 | Raumart zuerst wählen, dann ziehen | Siehe Frage R1-2. So stand es auch im Bauplan 0.4 (Ablauf 2), umgesetzt wurde es anders | Felix | ✅ 09.12. |
| T-12 | Woher kommen die „−2 €/Tag“ je Raum, was kann ich tun? | Erklärung in der Info am Mauszeiger (T-13): leere Zimmer kosten Wartung, Reinigung und Strom, belegte bringen Miete. Upgrades/Ausstattung gibt es in 0.4 noch nicht | Leyla | ✅ 0.4b |

## C Größere Wünsche ans Konzept (Entscheidung Norman)

| Nr. | Wunsch | Einschätzung und Vorschlag des Teams | Status |
|---|---|---|---|
| T-13 | **Info am Mauszeiger:** in der Geldansicht ½ Sekunde über einem Raum bleiben, ein Kringel füllt sich, dann klappt eine kleine Karte auf: Zustand, warum Geld oder nicht, Zufriedenheit, Bewohner (bewohnt ja/nein, gern als kleines Bild) | Gute Idee, passt zu allen Ansichten. Vorschlag: in **jeder** Ansicht, Inhalt passend zur Ansicht (Geld: Einnahmen/Kosten mit Grund; Statik: Auslastung; Normal: Belegung, Gäste, Zufriedenheit, Zustand). Machbar in kurzer Zeit, kommt vor 0.5 | ✅ 0.4b |
| T-14 | **Raumgröße nachträglich ändern** (Doppelpfeil am Rand, ziehen) | Machbar, braucht aber Regeln (Leyla): Verkleinern gibt Teil des Geldes zurück, Vergrößern kostet die Differenz und geht als Baustelle an die Baufirma; Stützen werden neu gesetzt, die Statik prüft vorher. Vorschlag: eigener Schritt nach 0.5 | ✅ 0.4b |
| T-15 | **Treppe als eigenes Bauteil**, auch nachträglich; später Rolltreppe als Forschung | Die Treppe gibt es schon einzeln unter **Wege → Treppe**; sie steht aber auch doppelt in der Raumliste (verwirrend). Vorschlag: aus der Raumliste nehmen, nur noch unter Wege. „Nachträglich in einen Raum“: siehe Frage R2. Rolltreppe und Aufzug kommen mit dem Forschungsbaum (0.7) | ✅ 0.4b |
| T-16 | **Raum über einer Lücke bauen**, wenn die Statik es zulässt; sonst klarer Hinweis | Heute braucht jeder Raum eine Decke direkt darunter. Vorschlag: Der Raum bringt seinen eigenen Boden mit (Decke als Brücke zwischen den Stützen darunter); die Statik entscheidet; reicht es nicht, steht der Grund rot im Fenster | ✅ 0.4b |
| T-17 | **Begehbarkeit:** Treppe rechts, neue Räume oben links – kommen Gäste da hin? Braucht es einen „Leerraum“ bis zur Treppe? | Heute (vereinfacht für 0.4): Ein Raum oben gilt als erreichbar, sobald es **irgendwo** auf jedem Stockwerk darunter eine Treppe gibt. Die Gäste laufen noch nicht wirklich. Vorschlag: Mit echten Laufwegen (eigener Schritt, spätestens mit dem Aufzug) braucht jedes Stockwerk einen durchgehenden Weg: Räume grenzen aneinander oder ein günstiger **Flur** füllt die Lücke | ✅ 0.4b |
| T-18 | **Forschung als Grafikbaum** statt Liste | Ja, die Liste ist vorübergehend. Entscheidung F2 im Bauplan 0.4: Der große Forschungsbaum als Grafik kommt in Stufe 0.7 | ✅ bestätigt |
| T-19 | **Karte (M) mit Zoomebenen:** frei herauszoomen oder in eine Weltansicht wechseln, dort weiter zoomen; zeigt, was entdeckt ist | Passt zu den Ebenen der Designreferenz (Turm → Grundstück → Stadt/Welt). Vorschlag: stufenloser Zoom innerhalb jeder Ebene, Wechsel der Ebene per Knopf oder beim Herauszoomen über eine Grenze; „entdeckt“ als Nebel. Kommt mit der Stadt-Ebene (nach 0.7), bis dahin nur Grundstück | ⏸ nach 0.7 |
| T-20 | **Lichter bei Nacht:** nachts 80–90 % aus, Rezeption immer an, zufällig verteilt, gegen Morgen mehr, am hellen Tag alle aus (je nach Jahreszeit) | Sehr stimmungsvoll, gehört zu „Tag und Nacht“ (ist in 0.4 noch nicht drin). Vorschlag: zusammen mit Tag und Nacht als eigener Grafik-Schritt (Emre); die Gäste schalten das Licht ihres Zimmers | ⏸ mit Tag/Nacht |
| T-21 | **Ansicht „Zustand“** für Reparaturen | Passt in die Ansichtenliste (T halten): Räume und Teile nach Zustand eingefärbt (grün neu … rot kaputt), dazu Reparaturpreis in der Info am Mauszeiger. Klein, Vorschlag: kommt mit T-13 vor 0.5 | ✅ 0.4b |

## D Vom Team beim Durchsehen der Bilder gefunden

| Nr. | Beobachtung | Vorschlag | Status |
|---|---|---|---|
| T-22 | Der Hinweis am Mauszeiger („Rahmen ziehen: Treppe bauen“) bleibt irgendwo stehen, wenn die Maus über Leisten oder Fenster fährt | Hinweis ausblenden, sobald die Maus die Spielfläche verlässt | ✅ 09.12. |
| T-23 | Erwins Tipp liegt über der Statik-Legende (beide oben links) | Tipp unter die Legende oder nach unten links | ✅ 09.12. |
| T-24 | Oben steht „−2.236 €/Tag“: Das ist die Bilanz von Tag 1 mit allen Baukosten, wirkt wie laufende Kosten | Oben nur laufenden Betrieb zeigen (ohne Bau und Forschung), Baukosten getrennt in der Verwaltung | ✅ 0.4b |
| T-25 | Auf deinem Bildschirm (3840 × 2100) ist alles sehr klein: Schrift, Knöpfe, Raumnamen | Die Oberfläche wächst mit der Bildschirmgröße mit (bei 4K doppelt so groß), Regler im Optionsmenü | ✅ 0.4b |

---

## Entscheidungen

| Datum | Frage | Entscheidung Norman |
|---|---|---|
| 09.12.2026 | R1-1 Reihenfolge | ✅ Ja: Rückmeldungen als **Stufe 0.4b vor 0.5**. Fehler und Kleinigkeiten zuerst, dazu Info am Mauszeiger und Ansicht „Zustand“. Große Konzeptpunkte in Designreferenz und OFFEN.md |
| 09.12.2026 | R2-1 Treppe / Flur (T-15, T-17) | ✅ Ja, mit Zusatz: Beim Platzieren einer Treppe zeigt das Spiel genau an, **welche Räume verkleinert oder abgerissen** werden müssten. Flur kommt in 0.4b, durchgehender Weg wird erst mit echtem Laufen Pflicht |
| 09.12.2026 | R2-2 Raum über einer Lücke (T-16) | ✅ Ja, erstmal so umsetzen (eigener Boden als Brücke, Statik entscheidet, sonst roter Grund mit Tipp); Norman schaut es sich dann an |
| 09.12.2026 | R3-1 Raumgröße ziehen (T-14) | ✅ Gemeint ist der Rahmen im Baumodus: nach dem Ziehen an den Rändern mit Griffen anpassen, bevor gebaut wird. Das Ändern fertiger Räume bleibt ein späterer Schritt |
| 09.12.2026 | R3-2 Oberfläche bei 4K (T-25) | ✅ Ja: wächst mit der Bildschirmgröße mit (4K = doppelt so groß), dazu ein Regler |
| 09.12.2026 | R4-1 Info am Mauszeiger (T-13) | ✅ Ja: in jeder Ansicht, Inhalt passend zur Ansicht, noch in 0.4b |
| 09.12.2026 | R4-2 Weltkarte und Nachtlichter (T-19, T-20) | ✅ Ja: beides später. Nachtlichter mit Tag und Nacht (eigener Grafik-Schritt), Weltkarte mit der Stadt-Ebene nach 0.7 |
| 09.12.2026 | R1-2 Baumodus | ✅ Ja: Gruppe → Raumart wählen → Rahmen ziehen → Fenster nur noch Stützen, Preis, Bauen. Raster und Hilfslinien nur bei offener Baugruppe; ohne Gruppe = Auswählen. Treppe nur unter „Wege“ |

**Umsetzung 09.12.2026 (Felix, geprüft von Emre):** T-01 bis T-09, T-22 und T-23 sind gebaut, Kern-Tests und Eingabeprobe grün (neue Prüfschritte für T-02 bis T-05, T-08, T-09). Vollbild: F11 schaltet um. Das Infofenster lässt sich an der Kopfzeile „⠿ Info“ verschieben.

**Umsetzung 09.12.2026, Runde 2 (Felix, geprüft von Leyla):**
- **T-15:** Zieht man eine Treppe (oder einen Raum) über bestehende Räume, werden diese Räume rot markiert und der Hinweis nennt sie mit Lage, z. B. „Hier stehen schon: Rezeption (1–4 m), Zimmer Einfach (4–7 m). Diese Räume müssten dafür verkleinert oder abgerissen werden.“
- **T-16:** Ein Raum oben darf über einer Lücke stehen: Er bringt seinen eigenen Boden mit, der bis zu den nächsten Stützen darunter reicht; die Statik entscheidet. Fehlt darunter eine zweite Stütze, sagt der Hinweis, wo genau (Meter) und was hilft.
- **T-17:** Neue Raumart **Flur** unter „Wege“ (ab 1 m, 30 € Ausbau, 1 Stunde), mit eigener Pixelgrafik. Ein durchgehender Weg wird erst mit echtem Laufen Pflicht.

**Umsetzung 09.12.2026, Runde 3 (Felix, geprüft von Emre):**
- **T-14:** Ist „Raum einrichten“ offen, hat der Rahmen links und rechts weiße Griffe. Am Rand wird der Mauszeiger zum Doppelpfeil; Ziehen ändert die Breite, Stockwerk und anderer Rand bleiben, Preis und Stützen werden neu gerechnet.
- **T-25:** Die Oberfläche wächst mit der Bildschirmgröße mit (Grundmaß Full HD; 4K = doppelt so groß, höchstens dreifach). Im Hauptmenü und im Pause-Menü stellt „Oberflächengröße“ zusätzlich 75 / 100 / 125 / 150 % ein (Klick = nächste Stufe); der Wert bleibt gespeichert.

**Umsetzung 09.12.2026, Runde 4 (Felix, geprüft von Leyla):**
- **T-13:** Maus eine halbe Sekunde auf einem Raum oder Bauteil: gelber Kringel füllt sich, dann klappt eine kleine Karte auf. Normal: Zustand, frei/bewohnt, Gast, Zufriedenheit. Geld: Schnitt am Tag, laufende Kosten, Grund in einem Satz. Statik: Belastung des Tragwerks. Zustand: Reparaturpreis. Nur ohne offene Baugruppe.
- **T-12:** Die Geld-Karte erklärt das Minus: leeres Zimmer = „kein Gast, Wartung, Reinigung und Strom kosten trotzdem“; Rezeption/Bad = „bringt selbst kein Geld, hilft aber den Gästen“.
- **T-21:** Neue Ansicht **„Zustand“** (T halten oder „Ansicht ▾“): Räume und Bauteile grün (neu) über gelb bis rot (kaputt), Prozent im Raum.
- **T-24:** Oben steht nur noch der laufende Betrieb des Vortags (Einnahmen minus laufende Kosten), ohne Bauen und Forschung. Die Baukosten stehen weiter in der Verwaltung.

## Fragerunden an Norman

- **Runde 1:** R1-1 Reihenfolge (Rückmeldungen vor 0.5?) · R1-2 Baumodus (Raumart zuerst, Raster nur beim Bauen)
- **Runde 2:** R2-1 Treppe in bestehende Räume / Flur (T-15, T-17) · R2-2 Raum über einer Lücke (T-16)
- **Runde 3:** R3-1 Raumgröße ändern (T-14) · R3-2 Oberfläche größer bei 4K (T-25)
- **Runde 4:** R4-1 Info am Mauszeiger in allen Ansichten (T-13) · R4-2 Zeitpunkt für Weltkarte und Nachtlichter (T-19, T-20)

Antworten werden hier und in der Designreferenz mit Datum eingetragen.
