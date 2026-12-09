# Bauplan Stufe 0.3 – Versagen und Fundament

**Fassung:** 0.5 · **Datum:** 09.12.2026 · **Rolle:** Felix (Entwicklung) · **Prüfung:** Emre (Verständlichkeit) ✅ und Leyla (Spielregeln, Zahlen) ✅, siehe Abschnitte 12 und 13
**Status:** 🟡 vorläufig freigegeben. Norman hat am 09.12.2026 geschrieben: „Bis dahin bauen wir bitte erstmal weiter, was geht.“ Gebaut wird mit den **Annahmen A1 bis A4** (Abschnitt 14). Norman bestätigt sie später in zwei kurzen Runden. Was er anders will, wird nachgezogen. **Stand 09.12.2026: Norman hat A1 bis A4 beantwortet** (A1 geändert: Start in Pause, Leertaste springt zu Meldungen, Pause auf Q; A2 bis A4 wie vorgeschlagen). Offen bleibt nur seine Handprüfung (OF-073).
**Grundlage:** Designreferenz v0.23 (Abschnitte 1.7, 5.5, 5.6, 6.1, 6.4, 13, 14), `Zahlenpaket_v0_3.md` (Abschnitte 3.4, 5, 5.1), Bauplan Stufe 0.2 (Fassung 0.3).

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

In Stufe 0.2 rechnet das Spiel aus, **wie stark jedes Teil belastet ist**, aber nichts passiert. In Stufe 0.3 bekommt das **Folgen**:

- **Überlastete Teile geben nach.** Erst gibt es Warnzeichen: Risse, dann Knarzen und eine Warnmeldung mit Sprung zur Stelle. Ein Teil hält noch eine Weile, je nachdem, wie stark es überlastet ist. Reagierst du nicht, bricht es. Dann rechnet das Spiel neu: Die Last verteilt sich auf die Nachbarn. Halten die das nicht, brechen auch sie.
- **Bei extremer Überlast** (über 150 %) kracht es **sofort**.
- **Tragende Teile darf man jetzt abreißen.** Das Spiel fragt vorher, wenn dabei etwas mit einstürzt.
- **Der Boden ist nicht überall gleich.** Es gibt drei Bodenarten: **Fels** (trägt fast alles), **Lehm** (mittel) und **Moor** (sehr schlecht). Was unter der Oberfläche liegt, zeigt eine **Probebohrung**.
- **Fundamente** verteilen das Gewicht auf mehr Boden. Ein **breiteres** Fundament drückt weniger stark, ein **tieferes** reicht bis in eine bessere Bodenschicht.
- Ist der Boden zu schwach, **sinkt der Bau ein**. Sinkt eine Seite schneller als die andere, **steht er schief**: erst klemmen die Türen, dann wird es gefährlich, ab 3 Grad kippt er.
- Damit das Zeit braucht, läuft ab 0.3 eine **Uhr** mit **Pause, 1×, 2× und 4×**. Kommt eine Warnung, springt das Spiel auf 1× zurück (wie am 08.12. entschieden).

**Noch nicht dabei:** Geld (Preise werden nur angezeigt), Gäste, Räume, Evakuierung, Versicherung, Ton. Diese Folgen eines Einsturzes kommen ab Stufe 0.4.

---

## 2. Was du in Stufe 0.3 tun kannst

| # | Du kannst … | Wie |
|---|---|---|
| 1 | alles aus Stufe 0.1 und 0.2 | Bauen, Statik-Ansicht, Testlast, Beispielbauten bleiben gleich |
| 2 | die Zeit steuern | Knöpfe **⏸ 1× 2× 4×** oben. Tasten: **Q** = Pause an/aus (Norman 09.12.2026), **1**, **2**, **3** = 1×, 2×, 4×, **Leertaste** = zur letzten Warnung bzw. zum letzten Ereignis springen (jeder weitere Druck: das davor). Das Spiel startet in Pause (Norman 09.12.2026, A1). Daneben steht die Uhrzeit, zum Beispiel „Tag 2 · 14:30“ |
| 3 | Warnungen sehen und hinspringen | Warnmeldung oben: „Stütze Nr. 12 ist überlastet und gibt in etwa 4 Stunden nach.“ Knopf **„Zur Stelle“** |
| 4 | tragende Teile abreißen | Werkzeug **Abriss** wie bisher. Stürzt dabei etwas mit ein, fragt das Spiel nach. **Strg+Z** holt alles zurück |
| 5 | Fundamente bauen | Werkzeug **„Fundament“**: auf der Bodenlinie ziehen. Die Breite ist die gezogene Länge, die Tiefe wählst du mit **1 m, 2 m oder 3 m**. Material: Mauerwerk (Stein) oder Stahlbeton |
| 6 | den Boden erkunden | Werkzeug **„Probebohrung“**: auf den Boden klicken. Die Schichten bis 10 m Tiefe werden dort sichtbar. Für den Sandkasten gibt es den Schalter **„Boden zeigen“**, der alles aufdeckt |
| 7 | sehen, wie stark der Boden gedrückt wird | Fuß einer Stütze oder Fundament anklicken. Das Infofenster zeigt Bodenart, Bodendruck in Prozent und wie weit es schon eingesunken ist |
| 8 | Trümmer wegräumen | Nach einem Einsturz bleiben Trümmer liegen. Wegräumen mit dem Abriss-Werkzeug oder dem Knopf **„Trümmer räumen“** |
| 9 | neue Beispielbauten laden | Überlast mit Vorwarnung, Stütze entfernen, sofortiger Einsturz, Turm auf Moor, Turm mit Fundament, halb Fels und halb Moor |

---

## 3. Vorwarnung und Versagen (Designreferenz 5.5, Zahlenpaket 3.4)

„Auslastung“ heißt wie in 0.2: wie viel Prozent seiner Kraft ein Teil gerade braucht.

| Auslastung | Was passiert | Wer es sieht |
|---|---|---|
| unter 70 % | nichts | – |
| 70 bis 85 % | gelb | nur in der Statik-Ansicht |
| 85 bis 100 % | sichtbare **Risse** am Teil | alle, auch ohne Statik-Ansicht |
| 100 bis 150 % | **Knarzen** (Sprechblase „*knarz*“) und **Warnmeldung** mit Sprung zur Stelle. Das Teil hält noch eine Weile, dann bricht es | alle |
| über 150 % | **sofortiger Einsturz** | alle |

**Wie lange ein überlastetes Teil noch hält:**

| Auslastung | Haltezeit (Holz, Stahlbeton) | bei 1× in echten Minuten |
|---|---|---|
| 100 % | 6 Spielstunden | 3 Minuten |
| 115 % | 1 Spielstunde | 30 Sekunden |
| 150 % | 15 Spielminuten | 7,5 Sekunden |

Dazwischen gleitend. **Stahl** ist zäh und hält 1,5-mal so lange, **Mauerwerk** ist spröde und hält nur halb so lange.

Ein Teil merkt sich, wie viel von seiner Haltezeit schon verbraucht ist. Nimmst du ihm Last ab, bevor es bricht (zum Beispiel mit einer Stütze darunter), hält es wieder unbegrenzt. Der verbrauchte Anteil bleibt aber: Wird es später wieder überlastet, bricht es früher. Das Infofenster zeigt: „Hält noch etwa 4 Std.“

**Mauerwerk mit Riss:** In 0.2 stand im Infofenster „Der Riss hat ab Stufe 0.3 Folgen“. Ab jetzt zählt ein Riss wie 100 % Überlast. Ein gerissenes Mauerwerk hält also noch 3 Spielstunden.

**Wenn ein Teil bricht:** Es fällt heraus und wird zu Trümmern. Das Spiel rechnet sofort neu (Lastumlagerung). Teile, die danach nicht mehr aufliegen, fallen mit. Teile, die jetzt über 150 % kommen, brechen sofort. Das wiederholt sich, bis der Rest steht. **Wie weit ein Einsturz reicht, entscheidet also die Rechnung** (OF-032, Vorschlag: so lassen und im Test anschauen).

**Meldungen:** Neue Warnung: „⚠ Stütze Nr. 12 ist überlastet und gibt in etwa 4 Stunden nach.“ Einsturz: „Krach! 3 Teile sind eingestürzt.“ Beides mit **„Zur Stelle“**. Bei jeder Warnung und jedem Einsturz springt die Zeit von 2× oder 4× auf 1× zurück. Die Optionen „Pause“ oder „aus“ kommen, sobald es ein Optionsmenü gibt (⏸).

---

## 4. Boden und Fundament (Designreferenz 5.6, 6.1, 6.4; Zahlenpaket 5)

### 4.1 Bodenarten in 0.3

| Bodenart | Trägt (kN/m²) | in Tonnen je m² | Verhalten |
|---|---|---|---|
| Fels | 1.000 | etwa 100 t | trägt fast alles |
| Lehm | 180 | etwa 18 t | mittel |
| Moor | 50 | etwa 5 t | sehr schlecht, sinkt **ungleichmäßig** |

Der Boden hat **Schichten**: Unter Moor liegt meist Lehm, unter Lehm Fels. Wie dick jede Schicht ist, ist zufällig. Das Baugelände (64 m breit) ist in Abschnitte von 6 bis 14 m geteilt, jeder mit eigenen Schichten. **In der Mitte des Geländes liegt nie Moor oben** (Zahlenpaket 5: „unter dem Motel garantiert kein Moor“).

### 4.2 Bodendruck

**Bodendruck = Gewicht, das ein Fuß in den Boden gibt ÷ Fläche, auf der er steht.**

- **Ohne Fundament** steht eine Stütze oder Wand nur auf ihrer eigenen Fußfläche: Dicke × 6 m Tiefe. Eine Holzstütze hat 0,2 m × 6 m = 1,2 m². Das reicht für leichte Bauten auf festem Boden.
- **Mit Fundament** zählt die ganze Fundamentfläche: Breite × 6 m. Ein 3 m breites Fundament hat 18 m², also 15-mal so viel wie die Holzstütze.
- **Tiefe:** Das Fundament steht auf der Bodenschicht an seiner Unterkante. Liegt oben 2 m Moor, reicht ein 3 m tiefes Fundament bis in den Lehm darunter.
- Steht ein Fundament auf zwei Bodenarten, zählt an jedem Ende der Boden dort. So kann ein einzelnes Fundament schief einsinken.

### 4.3 Einsinken (Zahlenpaket 5.1)

| Bodendruck (Anteil von dem, was der Boden trägt) | Einsinken |
|---|---|
| unter 80 % | keins |
| 80 bis 100 % | 0,5 cm je Spieltag |
| 100 bis 120 % | 3 cm je Spieltag |
| über 120 % | 10 cm je Spieltag |

Auf **Moor** sinkt jede Stelle etwas anders ein: zwischen 70 % und 130 % des Tabellenwerts. Darum steht ein Bau auf Moor nach einer Weile schief, auch wenn er gleichmäßig gebaut ist.

Sinken die Füße eines Baus **unterschiedlich** ein, verbiegt sich das Tragwerk: Träger und Decken zwischen ihnen bekommen zusätzliche Last. Das sieht man in der Statik-Ansicht. So entstehen Risse und Brüche durch Setzung.

### 4.4 Schräglage (Zahlenpaket 5.1)

| Schräglage | Folge in 0.3 |
|---|---|
| ab 0,5° | sichtbar, Meldung „Im Bau klemmen die Türen.“ |
| ab 1,5° | rote Warnung „Der Bau steht gefährlich schief.“ Das Gewicht drückt zur tiefen Seite (Schieflast) |
| ab 3° | „Der Bau kippt!“ Die Schieflast wächst weiter, Teile auf der tiefen Seite brechen |

Die Schieflast wird immer gerechnet, sie ist unter 1,5° nur klein. Zufriedenheit −5 und −15 aus dem Zahlenpaket kommen mit den Gästen in 0.4 (⏸).

### 4.5 Fundament

| Fundament | Preis (nur Anzeige) | Bauzeit (nur Anzeige) |
|---|---|---|
| Mauerwerk (Stein), 1 m tief | 25 € je m Breite | 2 Std. je m |
| Stahlbeton, 1 m tief | 40 € je m Breite | 3 Std. je m |
| je weiterer Meter Tiefe | +20 € (Stein) / +30 € (Stahlbeton) je m | +1,5 Std. je m |

Beide tragen in 0.3 gleich gut, denn es zählt nur die Fläche und die Tiefe. Unterschiede beim Material (Alterung, Wasser) kommen später. Pfähle und Platten sind ⏸ (Paket Welt und Untergrund).

Ein Fundament liegt **im Boden**: Es wird auf der Bodenlinie gezogen und nach unten gezeichnet. Auf ihm kann wie auf dem Boden gebaut werden. Es zählt nicht zum Tragwerk, sein Gewicht wird nicht extra gerechnet (es ersetzt den ausgehobenen Boden).

### 4.6 Probebohrung

Klick auf den Boden zeigt die Schichten an dieser Stelle (1 m breit) bis 10 m Tiefe, zum Beispiel: „0–2 m Moor · 2–5 m Lehm · ab 5 m Fels“. Die Bohrung bleibt sichtbar und wird gespeichert. Preis 150 € wird nur angezeigt.

---

## 5. Zeit (Designreferenz 1.7)

- Pause, 1×, 2×, 4×. Bei 1× vergehen **2 Spielminuten je echter Sekunde**. Ein Spieltag dauert bei 1× 12 Minuten, bei 4× 3 Minuten.
- Die Uhr beginnt bei **Tag 1 · 08:00**, im Sandkasten **mit 1×** (Annahme A1).
- Uhrzeit, Tempo, Einsinken und Schäden werden gespeichert.
- Bauen, Abreißen und Testlasten gehen in jedem Tempo, auch in der Pause.

---

## 6. Was sich an den Bauregeln ändert

| Regel | bis 0.2 | ab 0.3 |
|---|---|---|
| Abriss tragender Teile | gesperrt | erlaubt; Rückfrage, wenn dabei etwas mit einstürzt (A3) |
| Rückgängig | Setzen und Abriss | wie bisher; ein Abriss mit allem, was dabei mit einstürzt, ist **ein** Schritt. Einstürze durch die Zeit lassen sich nicht rückgängig machen (A3) |
| Fußpunkte am Boden | fest eingespannt, sinken nie | sinken je nach Boden und Fundament ein |
| Fundament | gibt es nicht | neues Bauteil auf der Bodenlinie, 1 bis 3 m tief |
| Teil mit über 150 % setzen | erlaubt, wird rot | erlaubt, bricht aber sofort |

---

## 7. Prüffälle (Designreferenz 14, ergänzt)

| # | Prüffall | Erwartung |
|---|---|---|
| 6 | Überlastete Stütze | Warnung bei über 100 %; bei 110 % bricht sie nach etwa 2,7 Spielstunden (Holz), Stahl 1,5-mal später |
| 7 | Stütze entfernen | Neuberechnung: Die Nachbarstützen tragen danach mehr; der Träger darüber biegt sich stärker |
| 8 | Unsymmetrischer Turm | Steht er schief, wächst die Verschiebung oben durch die Schieflast; ab 3° kippt er |
| 10 | Pause und 4× | Pause hält alles an, 4× läuft viermal so schnell; Warnung bremst auf 1× |
| 17 | Extreme Überlast | Über 150 % sofortiger Einsturz, auch in der Pause |
| 18 | Einsturzkette | Bricht eine Stütze, fallen die Teile, die nur auf ihr lagen, sofort mit |
| 19 | Abriss mit Rückgängig | Abriss reißt alles Abhängige mit; Strg+Z stellt alles wieder her |
| 20 | Bodendruck | Fuß ohne Fundament: Gewicht ÷ (Dicke × 6 m); mit Fundament: Gewicht ÷ (Breite × 6 m) |
| 21 | Einsinken je Bodenart | Werte aus Tabelle 4.3; Fels mit 4-stöckigem Holzbau sinkt nicht, Moor schon |
| 22 | Tiefes Fundament | Reicht durch Moor in Lehm, der Bau sinkt nicht mehr |
| 23 | Halb Fels, halb Moor | Bau steht schief; Meldungen bei 0,5°, 1,5° und 3° |
| 24 | Gleichmäßiges Einsinken | Sinkt ein Bau überall gleich (oder genau schräg) ein, ändert sich an den Kräften nichts |
| 25 | Ungleiches Einsinken | Sinkt die mittlere von drei Stützen ein, wächst die Biegung im Träger, doppeltes Einsinken gibt doppelte Zusatzbiegung |
| 26 | Spielstand | Boden, Bohrungen, Fundamente, Einsinken, Schäden, Trümmer und Uhr bleiben erhalten; Spielstände aus 0.1 und 0.2 laden weiter |
| 27 | Leistung | Mit Uhr und Versagen bleibt ein Rechenschritt bei 10.000 Teilen unter 100 ms (Release) |

Prüffall 9 (Chunk-Grenze) bleibt ⏸, bis es Chunks gibt.

---

## 8. Arbeitsschritte

| # | Schritt | Ergebnis |
|---|---|---|
| 1 | Regelwerte als Datei (`statikregeln.json`): Vorwarnung, Haltezeiten, Bodenarten, Einsinken, Schräglage | Zahlen änderbar ohne Code |
| 2 | Bodenkarte mit Schichten, Zufall mit Startzahl, Probebohrung | Tests für Schichten und „kein Moor in der Mitte“ |
| 3 | Fundament als Bauteil (Tiefe 1–3 m, nur Stein und Stahlbeton) | Setzen, Prüfen, Speichern |
| 4 | Statik mit eingesunkenen Fußpunkten und Schieflast | Prüffälle 8, 24, 25 |
| 5 | Versagen: Haltezeit, sofortiger Bruch, Einsturzkette, Trümmer | Prüffälle 6, 7, 17, 18 |
| 6 | Einsinken und Schräglage über die Zeit | Prüffälle 20 bis 23 |
| 7 | Abriss tragender Teile mit Rückfrage und Rückgängig | Prüffall 19 |
| 8 | Uhr mit Tempo und Bremse | Prüffall 10 |
| 9 | Darstellung: Risse, Knarzen, Warnmeldung, Boden, Fundament, Trümmer, eingesunkener und schiefer Bau | Fotos |
| 10 | Beispielbauten 0.3, Spielstand, Eingabeprobe, Leistung | Prüffälle 26, 27 |
| 11 | Prüfprotokoll mit Fotos (Emre) | `docs/Pruefprotokoll_Stufe_0_3.md` |

---

## 9. Fertig, wenn …

- alle Prüffälle aus Abschnitt 7 automatisch grün sind (außer ⏸),
- Überlast, das Entfernen einer Stütze und ein zu schwaches Fundament im Spiel **nachvollziehbare Folgen** haben (Designreferenz 13),
- die Eingabeprobe die neuen Werkzeuge und die Uhr durchspielt,
- Emre das Prüfprotokoll mit Fotos abgezeichnet hat,
- Norman es ausprobiert und die Annahmen A1 bis A4 bestätigt hat.

---

## 10. Technik (für das Team)

- **Eingesunkene Fußpunkte:** Bodenknoten (Y = 0) bleiben gesperrt, bekommen aber eine **vorgegebene Verschiebung**: senkrecht −Setzung, Drehung = Neigung ihres Gebäudes. Die Neigung je zusammenhängendem Tragwerk ist die Ausgleichsgerade der Setzungen über X. Vorgegebene Verschiebungen gehen als Ersatzlast −K_fs·u_s auf die rechte Seite; bei der Auswertung stehen sie in den Stabverschiebungen. Starre Verschiebungen erzeugen so keine Kräfte (Prüffall 24).
- **Schieflast:** Die Schwerkraft wird je Tragwerk um −Neigung gedreht: Last je Meter global (−sin θ · q, −cos θ · q), ebenso die Testlasten.
- **Setzungszustand:** je Fundament die Setzung am linken und rechten Ende (dazwischen gerade), je freiem Fuß eine Setzung je X. Ein Fuß auf einem Fundament nimmt dessen Setzung.
- **Bodendruck:** Bodenkraft je Knoten aus der Statik, zusammengefasst je Fundament bzw. Fuß, geteilt durch die Fläche. Bodenart je Ende an der Unterkante (Tiefe 0 für freie Füße).
- **Versagen:** Schaden D je Teil (0 bis 1), D += Δt / Haltezeit(Auslastung) · Faktor. D ≥ 1 oder Auslastung > 150 % → Bruch. Danach Kette: Stehen-Prüfung, Neuberechnung, Sofortbrüche, bis stabil (höchstens 100 Runden). Beweglicher Bau (Rechenfehler): kein Fortschritt, Fehlermeldung wie in 0.2.
- **Zeitschritt:** Versagen jeden Bildschirmtakt mit der vergangenen Spielzeit; Einsinken in Schritten von höchstens 1 Spielstunde mit Neuberechnung danach.
- **Spielstand:** Format bleibt 1, neue Felder sind optional (Boden, Bohrungen, Tiefe, Setzungen, Schäden, Trümmer, Uhr). Spielstände ohne Boden bekommen den festen Standardboden (Startzahl 0).
- **Leitplanken:** Kern ohne Godot (L4), wirft nie (L8), IDs nie wiederverwendet (L2), Meter statt Pixel (L3).

---

## 11. Was ich bewusst einfach halte

| Punkt | In 0.3 | Später |
|---|---|---|
| Bodenarten | Fels, Lehm, Moor | Kies, Sand (Zahlenpaket 5) |
| Einsinken | Rate nach Tabelle, hört nicht von selbst auf | Abklingen bei Sand und Kies |
| Fundamentgewicht | zählt nicht extra | bei tiefen Untergeschossen |
| Trümmer | Bild, behindern nichts, Räumen kostenlos | Kosten und Räumzeit (0.4) |
| Knarzen | Sprechblase | Ton mit der Tonausstattung |
| Folgen für Geld, Ruf, Gäste | keine | ab 0.4 |

---

## 12. Prüfvermerk Emre (Verständlichkeit)

| # | Befund | Erledigt |
|---|---|---|
| E-01 | „Vorgegebene Verschiebung“, „Ausgleichsgerade“ und „K_fs“ standen im Teil für Norman. | ✅ Nur noch in Abschnitt 10 |
| E-02 | kN/m² sagt einem Spieler nichts. | ✅ Tonnen je m² daneben (4.1); im Spiel zeigt das Infofenster den Bodendruck in Prozent |
| E-03 | Haltezeiten nur in Spielstunden sind schwer vorstellbar. | ✅ Spalte „bei 1× in echten Minuten“ |
| E-04 | Unklar, ob man einen Einsturz zurücknehmen kann. | ✅ Abschnitt 6: Abriss ja, Einstürze durch die Zeit nein (A3) |
| E-05 | Warnungen nur in Farbe gehen bei Farbschwäche unter. | ✅ Risse als Zickzack, Knarzen als Sprechblase, Warnzeichen ⚠, Meldung als Text |
| E-06 | Der Boden ist verdeckt; Norman könnte rätseln, warum etwas einsinkt. | ✅ Infofenster nennt den Bodendruck auch ohne Bohrung; Schalter „Boden zeigen“ im Sandkasten |

**Ergebnis:** ✅ verständlich.

---

## 13. Prüfvermerk Leyla (Spielregeln und Zahlen)

| # | Befund | Erledigt |
|---|---|---|
| L-01 | Mit Tabelle 4.3 sinkt ein 4-stöckiger Holzbau **ohne** Fundament auf Lehm schnell ein (Fuß 1,2 m² trägt nur 22 t). Zahlenpaket 5 sagt „auf Lehm hält er“, meint aber **mit** Streifenfundament. | ✅ Prüffall 21 prüft mit Fundament; ohne Fundament sinkt er, das ist gewollt |
| L-02 | Ohne Zeit gäbe es keine Haltezeit und kein Einsinken. Die Uhr gehört eigentlich erst zum Motel (0.4). | ✅ Nur Uhr und Tempo in 0.3, kein Kalender, keine Kosten |
| L-03 | Unendliches Einsinken wirkt seltsam. | ✅ Bewusst einfach (Abschnitt 11). Ungleiches Einsinken führt vorher zu Brüchen; im Test beobachten |
| L-04 | Mauerwerksriss mit 3 Std. Haltezeit könnte Mauerwerk zu schwach machen. | ✅ Risse treten seit den gelenkigen Anschlüssen (0.2, T-01) nur bei echtem Zug auf. Im Test prüfen (Prüffall in den Beispielbauten) |
| L-05 | Alte Beispielbauten aus 0.2 stehen ohne Fundament und sinken auf Zufallsboden ein. | ✅ Beispielbauten bekommen festen Boden (Fels) und, wo nötig, Fundamente |
| L-06 | Moor-Streuung ±30 % ist eine neue Zahl. | ✅ Vorschlag für Zahlenpaket v0.4 |

**Ergebnis:** ✅ passt zu Designreferenz v0.23 und Zahlenpaket v0.3.

---

## 14. Annahmen für Norman (gebaut wird mit dem Vorschlag)

**Runde 1**

| # | Frage | Vorschlag (so gebaut) |
|---|---|---|
| A1 | Läuft die Zeit im Sandkasten gleich los oder startet sie in Pause? | ~~Gleich mit 1×, Leertaste pausiert~~ → ✅ **Norman 09.12.2026: startet in Pause**, damit man sich einen Überblick verschafft; **Leertaste springt zu Ereignissen und Warnungen** und zentriert dort. Pause liegt deshalb auf Taste **Q** (Norman 09.12.2026: „0 ist auch weit weg von den Ziffern für die Geschwindigkeit“) |
| A2 | Darf eine Stütze ohne Fundament direkt auf dem Boden stehen? | ✅ **Norman 09.12.2026: ja, so lassen.** Sie drückt nur mit ihrer kleinen Fußfläche; für alles Schwere braucht man ein Fundament |

**Runde 2**

| # | Frage | Vorschlag (so gebaut) |
|---|---|---|
| A3 | Was lässt sich rückgängig machen? | ✅ **Norman 09.12.2026: so in Ordnung.** Ein **Abriss** samt allem, was dabei mit einstürzt: ja, ein Schritt. Einstürze durch **Zeit** (Überlast, Einsinken): nein |
| A4 | Ist der Boden verdeckt? | ✅ **Norman 09.12.2026: so in Ordnung.** Nur Probebohrungen zeigen ihn. Im Sandkasten gibt es zusätzlich den Schalter „Boden zeigen“ |

Team-Entscheidungen, die keine Frage an Norman brauchen: Mauerwerksriss zählt wie 100 % (Abschnitt 3); Einsturzumfang entscheidet die Rechnung (OF-032); Moor-Streuung ±30 %; Knarzen als Sprechblase; Fundamentgewicht zählt nicht extra.

---

## 15. Vorschläge für OFFEN.md und Foto-Checkliste

- **OFFEN.md:** neu „Bauplan Stufe 0.3“ (🟡 vorläufig freigegeben, Annahmen A1 bis A4 offen); OF-032 Einsturzumfang: 🟡 „Rechnung entscheidet, im Test anschauen“; neu „Moor-Streuung ±30 % ins Zahlenpaket v0.4“; neu „Optionen Bremse: Pause/aus, sobald es ein Optionsmenü gibt“ (⏸).
- **Foto-Checkliste 0.3:** Warnmeldung mit Knarzen; Einsturz mit Trümmern; Turm auf Moor schief; Probebohrung mit Schichten; Fundament im Boden; Infofenster Bodendruck.

---

## 16. Umsetzung (Stand 09.12.2026)

| # | Schritt | Status |
|---|---|---|
| 1–8 | Kern: Regelwerte, Bodenkarte, Fundament, Statik mit Einsinken, Versagen, Einsinken über die Zeit, Abriss, Uhr | ✅ 123 Tests grün |
| 9 | Darstellung und Bedienung im Spiel | ✅ Uhr und Tempo, Fundament mit Tiefe, Probebohrung, „Boden zeigen“, Risse und Knarzen auch ohne Statik-Ansicht, Warnmeldung mit „Zur Stelle“, Rückfrage beim Abriss, Trümmer, eingesunkener und schiefer Bau, Infofenster mit Boden und „Hält noch etwa …“ |
| 10 | Beispielbauten, Spielstand, Eingabeprobe, Leistung | ✅ Beispiele 7, 17, 21, 22, 23 neu; Eingabeprobe 37 Schritte; 10.000 Teile mit Einsinken 63 ms |
| 11 | Prüfprotokoll mit Fotos | ✅ `docs/Pruefprotokoll_Stufe_0_3.md` (Emre), Norman 🔴 offen |

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 09.12.2026 | Entwurf Felix |
| 0.2 | 09.12.2026 | Befunde Emre E-01 bis E-06 und Leyla L-01 bis L-06 eingearbeitet; Annahmen A1 bis A4 gesammelt |
| 0.3 | 09.12.2026 | Abschnitt 16 Umsetzung ergänzt; Stufe gebaut und maschinell geprüft |
| 0.5 | 09.12.2026 | Norman: Pause auf **Q**; A3 und A4 bestätigt – alle Annahmen geklärt |
| 0.4 | 09.12.2026 | Normans Antworten A1 (Start in Pause, Leertaste springt zu Ereignissen, Pause auf 0) und A2 (ja) eingearbeitet |
