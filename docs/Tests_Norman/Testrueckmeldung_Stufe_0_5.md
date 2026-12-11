# Testrückmeldung Stufe 0.5 – geordnete Liste

**Fassung:** 1.0 · **Datum:** 10.12.2026 · **Quelle:** Normans Test von Stufe 0.5 am PC (10.12.2026, 16 Bildschirmfotos, Kopie unter `/mnt/project-files/stufe-0-5-test/fotos/01.png` … `16.png`)
**Zusammengestellt:** Emre (Form) · **Gegengeprüft:** Felix (Technik) ✅, Leyla (Inhalt, Regeln) ✅
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

Die Nummern schließen an die Liste 0.4b an (bis T-54). Gruppen wie dort:

- **A Fehler:** werden direkt behoben.
- **B Fragen von Norman:** werden beantwortet.
- **C Größere Wünsche ans Konzept:** brauchen eine Entscheidung von Norman (Fragerunden unten), dann Designreferenz und OFFEN.md.
- **D Kleinigkeiten und klare Wünsche:** werden umgesetzt, ändern nichts Grundsätzliches am Konzept.

---

## A Fehler

| Nr. | Was Norman gesehen hat (Foto) | Ursache (Felix) | Behebung | Status |
|---|---|---|---|---|
| T-55 | Schriftgröße 70 %: Leiste oben wird kleiner, aber Statik-Legende und Baufirma-Kasten nicht (Fotos 1, 2) | Diese beiden Kästen setzen ihre Schrift selbst und fragen den Regler nicht | Alle Kästen nehmen die Schriftgröße aus dem Regler | ✅ 10.12. (PR 19) |
| T-56 | Abgerissene zweite Rezeption hinterlässt ein Loch im Haus (Foto 7) | Abriss entfernt den Raum ganz; das Tragwerk bleibt, sonst nichts | Norman: Liegt der Raum zwischen anderen, bleibt ein **leerer Flur** stehen (kostenlos, kein Ausbau) | ✅ 10.12. (PR 19) |
| T-57 | Imbiss ohne Strom zeigt nicht, dass er geschlossen ist (Fotos 13, 14) | Die Regel „Imbiss ohne Strom/Wasser geschlossen“ wirkt, wird aber nicht gezeichnet | Räume, die gerade nicht arbeiten (Imbiss, Bad, Rezeption ohne Strom, gesperrt), bekommen **Absperrband** und das Wort „geschlossen“ | ✅ 10.12. (PR 19) |
| T-58 | Versorgungsansicht: zwei Balken am Hausanschluss ohne Erklärung beim Drüberfahren; Leitungen grün/rot/lila schwer auseinanderzuhalten, gleiche Leitung auf zwei Höhen (Fotos 3, 14, 15) | Die Farbe zeigt die Auslastung und überdeckt, ob Strom oder Wasser; der Hausanschluss hat keine Mauskarte | Leitung in ihrer **Medienfarbe** (Strom gelb, Wasser blau), Auslastung als schmaler Rand (grün/gelb/rot); Mauskarte am Hausanschluss „Strom: x von 12 kW“ / „Wasser: …“ | ✅ 10.12. (PR 19) |
| T-59 | Nach dem Speichern soll man im Pausemenü bleiben | Speichern schloss das Pausemenü | Speichern bleibt im Pausemenü, Meldung „Gespeichert“ | ✅ 10.12. (PR 19) |
| T-60 | Komfortzimmer ohne Strom und Wasser: Reiter Zufriedenheit nennt nur „Soziales“ (Fotos 9, 10, 11) | Ohne Versorgung ist die Zufriedenheit auf 30 gedeckelt (Bauplan 0.5, 6.1), das stand aber nirgends | Überblick und Zufriedenheit zeigen „⚠ Kein Strom, kein Wasser – höchstens 30 zufrieden, nur Tiefstpreis“ als Erstes | ✅ 10.12. (PR 19) |

## B Fragen von Norman

| Nr. | Frage | Antwort | Status |
|---|---|---|---|
| T-61 | Warum kann ich zweimal Kabel ziehen? (Foto 5) | Jede Leitung ist ein eigener Strang mit eigener Sicherung. Zwei Kabel nebeneinander sind **nicht** verbunden (A16), jedes versorgt die Räume, die an ihm am kürzesten hängen. So verteilt man Last. Normans Gedanke passt schon: In der Zwischendecke ist der **Platz begrenzt** (Platz je Viertelmeter, dicke Leitungen brauchen mehr). Ist sie voll, geht es nur über eine **Installationswand** senkrecht weiter (Steigleitung) | ✅ |
| T-62 | Wofür ist der Abstellraum? | In 0.5 ist er das **Holzlager** (ohne ihn kostet Holz 50 % mehr). Normans Bild (Müll sammeln, Reinigung holt ab; nur feste Bewohner tragen Müll selbst hin, Touristenzimmer reinigt das Personal) **widerspricht dem Konzept nicht**: DR 4.6 Müll und 8.4 Reinigung passen dazu. Wird so in die Designreferenz eingetragen (kommt mit Müll, nach 0.5) | ✅ |
| T-63 | Warum fällt fast das ganze Haus aus, als der Imbiss gebaut ist? (Fotos 13, 14) | Der Imbiss braucht 4 kW und hing am selben dünnen Kabel wie 5 andere Räume (137 %). Die **Sicherung fliegt** und alles an diesem Kabel ist ohne Strom. Abhilfe: eigenes Kabel für den Imbiss oder dickes Kabel (Elektrik 1). Dass das nicht auffiel, beheben T-57 (Absperrband) und T-60 | ✅ |
| T-64 | Ofen in Rezeption, Planungsbüro usw. weglassen? | Leyla: einverstanden, spielerisch zählt die Wärme im Gästezimmer. Ofen-Pflicht nur noch in **Gästezimmern**; Rezeption, Bad, Imbiss, Büro brauchen keinen mehr (ändert Normans Runde-19-Regel, DR 4.8 mit Datum) | ✅ 10.12. (PR 19) |

## C Größere Wünsche (Fragerunden)

| Nr. | Wunsch | Vorschlag Team | Status |
|---|---|---|---|
| T-65 | **Optionen im Hauptmenü** mit Reitern (Grafik, Anzeige …), links Name, rechts Schieberegler in 5-%-Schritten (Oberflächen-, Schriftgröße) | Reiter „Anzeige“, „Grafik“, „Spiel“, „Ton“ (leer bis Ton kommt); Regler 70–130 % in 5-%-Schritten; auch aus dem Pausemenü erreichbar | ✅ 10.12. (PR 21): Fenster „Optionen“ aus Haupt- und Pausemenü, Reiter Anzeige/Grafik/Spiel/Ton, Regler Oberfläche 75–150 % und Schrift 70–130 % in 5-%-Schritten, Schalter Vollbild und Tipps |
| T-66 | Übersicht rechts (gebaut/geforscht/Personal) **am Bildschirmrand versteckt**, Knopf zum Ausklappen | Schmale Lasche am rechten Rand, Klick fährt die Liste heraus | ✅ 10.12. (PR 20) |
| T-67 | **Warnsymbol** als eigenes Symbol (Kreis/Quadrat mit Zeichen), nicht nur das Dreieck in der Leiste | Runder Knopf mit ⚠ und Zahl unter der Leiste, pulsiert bei neuer Warnung | ✅ 10.12. (PR 20) |
| T-68 | Baufirma-Kasten links unten weg, steht schon in „Wird gebaut“ | Weg; Ziehen zum Sortieren geht in „Wird gebaut“ | ✅ 10.12. (PR 20) |
| T-69 | Leiste (Geld, Sterne, Belegung, Zeit, Tempo) **als eigener Balken weiter oben**, Schrift ruhig enger | Eine Leiste ganz oben über die volle Breite; die bisherige Kopfzeile wird schlanker | ✅ 10.12. (PR 20): Geld, Sterne, Gäste, Zeit und Tempo stehen jetzt in der obersten Leiste |
| T-70 | **Zoomstufe** oben weg, nur kurz am Mauszeiger beim Zoomen | So umsetzen | ✅ 10.12. (PR 20) |
| T-71 | Bauteile/Gewicht/Auslastung oben weg → **Turm-Übersicht** mit Rohdaten und **Meilensteinen** (Höchststand Gäste, höchster Gewinn …) | Fenster „Turm“ (Knopf unten rechts): Rohdaten + Meilensteine; Vorschläge siehe unten | ✅ 10.12. (PR 22): Verwaltung → Reiter „Turm“ mit Rohdaten (Bauteile, Gewicht, Kosten, Räume, Stockwerke, Leitungen), Bestwerten mit Tag und 15 Meilensteinen (Datei meilensteine.json, Meldung beim Erreichen, im Spielstand) |
| T-72 | **Bewohnerzahl** mit Pfeil (mehr/weniger) und kleiner Zahl; Maus drüber = Änderung der letzten 24 Std. | „👤 12 ▲2“; Mauskarte: angekommen/abgereist seit gestern | ✅ 10.12. (PR 20) |
| T-73 | Belegung auch in **Prozent**, Klick schaltet um | So umsetzen | ✅ 10.12. (PR 20) |
| T-74 | **Schwebende Anzeigen** über Räumen („Komfort ▲“, „+85 €“), steigen auf und verblassen; in den Optionen abschaltbar | So umsetzen (Option „Schwebende Anzeigen“) | ✅ 10.12. (PR 23): Geld eines Raums (+85 € grün, −12 € rot) und Zufriedenheit ▲/▼ (ab 5 Punkten) steigen über dem Raum auf; Schalter „Schwebende Anzeigen“ in Optionen → Spiel |
| T-75 | **Wirkbereich** des Imbiss im Infofenster als Blöcke sehen (über Treppen/Wege) | Beim Auswählen des Imbiss werden betroffene Räume hell umrandet | ✅ 10.12. (PR 23): Bad oder Imbiss auswählen → versorgte Zimmer hell umrandet mit „versorgt“, Infofenster nennt die Zahl. Heute wirkt der Imbiss aufs ganze Haus, das Bad auf bis zu 4 Zimmer (±1 Stockwerk). R12-1 Norman 10.12.: ab 0.6 Reichweite begrenzt nach Stockwerken und Breite (DR) |
| T-76 | **Personal sichtbar** in Rezeption, Büro usw. (steht einfach da); fehlt jemand, sieht man das | Figur am Tresen; fehlt sie, leerer Tresen + kleines Schild „unbesetzt“ | ✅ 10.12. (PR 20): vorerst eingefärbte Gästefigur, eigene Personalbilder zeichnet Emre später |
| T-77 | **Personalakte**: Klick auf „Doris Klingel“ öffnet Akte mit Name, Alter, Bild im Spielstil, Erfahrungsstufe, Kosten, angestellt seit | Dazu Vorschläge: Lieblingsspruch, Stärke (z. B. „freundlich“: +5 % Zufriedenheit an der Rezeption), Stimmung/Müdigkeit | ✅ PR 24: Klick auf Namen (Verwaltung → Personal oder Übersicht) öffnet die Akte: Pixelbild, Alter, Erfahrung, Lohn, angestellt seit, Eigenschaft mit Wirkung (neu „freundlich“: +5 % Zufriedenheit an der Rezeption), Stimmung (entspannt/ausgelastet/überlastet, Team-Annahme A-P1, wirkt erst ab 0.6) |
| T-78 | **Kurze Meldungen** „3 Gäste angekommen, 1 abgereist“, „Zimmer 4 belegt“, Klick springt hin, verschwindet von selbst | Kleine graue Meldungen links unten, 6 Sekunden | ✅ 10.12. (PR 20): Ankunft/Abreise einzeln, links unten |
| T-79 | Rahmen und Kästen schöner, weniger kantig (nicht jetzt) | Emre: eigener Stil für Fenster (runde Ecken, Holz/Messing-Rand passend zum Motel) | ⏸ später |
| T-80 | Bewohner bewegen sich etwas im Raum (links/rechts drehen, andere Stelle) | So umsetzen, ohne neue Grafik (Spiegeln + Versetzen) | ✅ 10.12. (PR 20) |
| T-81 | Versorgungsansicht: senkrechte **Verbindung** Leitung → Raum zeigen; Raum leuchtet je Medium (gelb Strom, blau Wasser, grün Müll, rot Wärme) | Kurze Stichleitung vom Kabel in den Raum; kleiner Farbpunkt je Medium in der Raumecke | ✅ 10.12. (PR 23): Stichleitung vom Anschlusspunkt in den Raum (gelb/blau), Farbpunkte oben links (gelb Strom, blau Wasser, rot Ofen brennt; grün Müll kommt mit dem Müll) |
| T-82 | **Breitenwachstum**: Grundstück seitlich dazukaufen, freigeschaltet über Forschung/Ruf/Meilenstein und Geld | DR hat schon „Grundstückskauf auf Ebene 2“. Ergänzung: Kauf erst ab Ruf-Stufe oder Meilenstein, Preis steigt je Kauf. Kommt mit Ebene 2 | 🔴 |

## Zweiter Test (Norman, 10.12.2026 abends, 9 Fotos in `stufe-0-5-test/fotos2/`)

| Nr. | Beobachtung / Wunsch | Team | Stand |
|---|---|---|---|
| T-83 | ⚠-Knopf oben Mitte ok, anderes Design später; die Liste soll **unter/neben dem Knopf** erscheinen | Liste „Dringend“ klappt unter dem Knopf auf; Design → Emre später | ✅ PR 27: Liste unter ⚠, schließt sich, wenn nichts mehr ansteht; Design ⏸ (T-100) |
| T-84 | Leiste rechts: grauer Griff soll beim Überfahren leicht **herausfahren** | Griff gleitet heraus | ✅ PR 26: fährt beim Überfahren 10 px heraus |
| T-85 | Meldungen oben rechts **überlagern sich** (Foto 2: Meilenstein hinter „Dringend“) | Meldungen in eine gemeinsame Spalte | ✅ PR 27: Hinweise (Meilenstein, Forschung fertig) gehen unter ℹ, oben rechts bleibt nur die Statik-Warnkarte |
| T-86 | Listen: beim Überfahren **sanfte Umrandung** statt großem Kreuz, überall (auch Personalliste) | Gemeinsamer Hover-Stil für alle klickbaren Zeilen | ✅ PR 28: sanfte Umrandung beim Überfahren (Personal, Übersicht, Meldungen, Warnungen, Bau-/Forschungsliste), kein Zieh-Kreuz mehr |
| T-87 | Ziehen in Listen: sieht nicht, wo es einrastet → **Animation**, andere rutschen weg; sonst Pfeile ↑↓ (Umschalt = Anfang/Ende, Strg = 5 Plätze) | Beides: Rutsch-Animation + Pfeile | ✅ PR 28: beim Ziehen rutschen die anderen Zeilen zur Seite (gezogene Zeile halb durchsichtig, neben der Liste loslassen = zurück); ▲▼ rechts, Umschalt = Anfang/Ende, Strg = 5 Plätze |
| T-88 | **Installationswand** nicht direkt neben eine Wand setzbar (nur darauf oder 1 m daneben, Foto 3) | IW rastet auf 0,5 m | ✅ PR 26: IW rastet frei auf 0,5 m (nicht mehr auf Wand-Enden) |
| T-89 | Personalakte auch per Klick aufs **Bild** öffnen | | ✅ PR 26 |
| T-90 | Personalakte im Look einer **alten Papierakte** (später) | Emre, vorgemerkt | ⏸ |
| T-91 | Verwaltung → Turm: Mausrad **zoomt im Hintergrund** das Spiel | Mausrad über Fenstern nicht ans Spielfeld | ✅ PR 26 |
| T-92 | Verwaltung: **Grafiken** (Finanzen, Personal, Gäste: Verlauf, Kosten, Kuchen) | R13-1 ✅ ja (Norman 10.12.). Neuer Reiter „Grafiken“ (letzte 14 Tage): Einnahmen/Ausgaben je Tag, Kuchen „Wofür das Geld weggeht“, Belegung % + Zufriedenheit je Tag, Kuchen Lohnkosten je Aufgabe; Maus zeigt Tageswerte (Kern `Welt/Verlaufszahlen`) | ✅ |
| T-93 | Versorgung: warum links rot, rechts grün? Sollte es nicht vom Verteiler weg schlechter werden? | Antwort: Farbe = Auslastung des Stücks; Stück am Verteiler trägt alles (Bleirohr 120 %). Ankommende Stärke (Wasser 83 %) als Punkt am Raum: seit 11.12. Füllstand-Punkt (voll = alles da, halb = halb so viel, leerer Ring = nichts) und Zahl daneben unter 100 % | ✅ |
| T-94 | „Gast zieht weiter“ = kurze Meldung, die verschwindet; kurze Meldungen weg von unten, eigenes **ℹ-Symbol** oben, blendet sich aus; **Rechtsklick auf ℹ löscht alle** | Paket 2 | ✅ PR 27: runder ℹ-Knopf neben ⚠ mit Zahl, Liste darunter (Klick springt hin), Rechtsklick löscht alle, Meldungen verschwinden nach 2 Spielstunden (in der Pause nicht); Ankunft, Abreise, „zieht weiter“ (einzeln mit Grund) statt Laufschrift unten links und statt Dauerwarnung |
| T-95 | „5/5 belegt, aber −110 €/Tag“ irreführend → öfter nachrechnen, z. B. alle 5 Spielminuten | Hochrechnung „heute“ statt Ergebnis von gestern | ✅ PR 26: „≈ … €/Tag“ = Gäste im Haus je Nacht − Löhne − Betrieb, alle 5 Spielminuten neu |
| T-96 | Docs übersichtlich: Ordner je Mitarbeiter, Einstieg „was gilt jetzt“, regelmäßige Volldurchsicht; welches Dokument für Screenshots? | Antwort: Foto-Checkliste Teil 1. Ordnung = R13-2 ✅ ja, dazu in Stellenakten festschreiben, wo/wie/wann jede Rolle liest und dokumentiert. Erledigt: docs/START_HIER.md + Rollenordner (PR 29), Drive 00_START_HIER + LIESMICH_*, Stellenakten v3 „Lesen und Dokumentieren“ | ✅ |
| T-97 | Je Decke/Wand nur **eine Leitung je Art** (Strom, Wasser, Klima …); voll → größere Ausführung, zweite Wand/Schacht oder dickere Decke (Ausbau, gleiche Höhe) | Regel ab sofort; Decken-Ausbau später | ✅ PR 26: Regel gilt in Decke, Wand, IW, Zwischendecke. Startmotel: ein Kabel, ein Rohr. Damit eine Leitung den Hausanschluss tragen kann: dünnes Kupfer 5→12 kW, verzinkt 40→60 l/min, dick 11→25 kW / 70→150 l/min (Leyla, Fall 60: 9 Zimmer, Kasse +300–780 €). Dickere Decke ⏸ später |
| T-98 | Warum war die **Rezeption nicht besetzt**? (Foto 9) | Antwort: eine Kraft = 6–22 Uhr, Gast kam nachts. Neu: nachts Tresen leer + „geschlossen 22–6“, Meldung rät zu 2. Kraft; „1 Gäste“ → „1 Gast“ | ✅ PR 26 |
| T-99 | **Pause** stoppt Figuren auf dem Spielfeld (nicht die Fenster), 2×/4× macht sie schneller | | ✅ PR 26 (Warn-Blinken läuft weiter, damit man es in der Pause sieht) |
| T-100 | Info-Knöpfe anderes Design (später) | Emre, vorgemerkt mit T-83 | ⏸ |

Abgleich Foto-Checkliste (Emre): Zeilen 17–20 (Abschnitt 1.5) von diesen Fotos nicht abgedeckt, bleiben 🔴.

## Abgleich mit der Foto-Checkliste (Emre)

Die Fotos treffen keine der offenen Zeilen 11–16 (Boden, Fundament, Abriss-Rückfrage, Leertaste). Für 0.5 gab es noch keine Fotobitten; die Fotos decken ab: Versorgungsansicht mit „fehlt: Strom“ (Fotos 3, 14) ✅, Reiter Versorgung mit „Hängt an“ (Fotos 8, 13) ✅, Sicherung raus bei Überlast (Foto 13) ✅, Hausmeister-Tipp Versorgung (Foto 3) ✅. Neu in die Foto-Checkliste: Abschnitt 1.5 Stufe 0.5.

## Fragerunden an Norman

- **Runde 10:** R10-1 Optionen-Menü (T-65) · R10-2 Oberfläche aufräumen: Leiste oben, Übersicht am Rand, Baufirma weg, Zoom und Bauteile weg (T-66, T-68–T-71)


## Antwort Runde 10 (Norman, 10.12.2026)
- R10-1 ✅ Ja: Personalakte bekommt eine Eigenschaft mit Wirkung (z. B. „freundlich“ +5 % an der Rezeption) und eine Stimmung.
- R10-2 ✅ Ja: Grundstück seitlich dazukaufen ab 3 Sternen, jeder Kauf teurer, kommt mit der Außenkarte (Ebene 2).

## Antwort Runde 11 (Norman, 10.12.2026)
- R11-1 ✅ Rahmen nach Turmmaterial, anteilig für **jedes** verbaute Material (auch bei 3+), in 5-/10-%-Schritten.
- R11-2 ✅ Abstellraum = Holzlager und Müll-Sammelstelle, bis ein Müllraum erforscht ist.
- Dazu ✅: zufällige Parzellen und +50 % je Grundstückskauf übernommen.
