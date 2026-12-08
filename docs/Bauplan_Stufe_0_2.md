# Bauplan Stufe 0.2 – Tragwerk (echte Statik)

**Fassung:** 0.3 · **Datum:** 08.12.2026 · **Rolle:** Felix (Entwicklung) · **Prüfung:** Emre (Verständlichkeit) ✅ und Leyla (Spielregeln, Zahlen) ✅, siehe Abschnitte 11 und 12
**Status:** ✅ freigegeben von Norman am 08.12.2026 („F1 und F2 ja“, „Ja ist freigegeben“). Umgesetzt, maschinell geprüft (`docs/Pruefprotokoll_Stufe_0_2.md`); 🟡 Normans Test von Hand steht aus.
**Grundlage:** Designreferenz v0.21 (Abschnitte 3.1, 3.2, 4.4, 5.2 bis 5.8, 13, 14), `Zahlenpaket_v0_2.md` (Abschnitte 3.1, 3.3, 3.4, 4), Bauplan Stufe 0.1 (Fassung 0.5), Rollenakte Felix v2.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

In Stufe 0.1 prüft das Spiel nur, **ob ein Teil auf etwas liegt**. In Stufe 0.2 rechnet es zum ersten Mal **echt**: Wie schwer ist jedes Teil, wie viel drückt von oben darauf, wie stark biegt sich ein Träger durch, und **wie viel Prozent seiner Kraft braucht jedes Teil gerade?** Diese Prozentzahl heißt **Auslastung**.

Du baust weiter im Sandkasten wie bisher. Neu ist ein Knopf **„Statik“**. Er färbt jedes Teil nach seiner Auslastung ein: grün heißt entspannt, gelb heißt gut beschäftigt, orange heißt am Limit, rot heißt überlastet. Klickst du ein Teil an, steht dort zum Beispiel: *„Stütze Holz · Auslastung 64 % · wird zusammengedrückt mit 19 t“*.

**In 0.2 bricht noch nichts zusammen.** Ein überlastetes Teil wird nur rot und bekommt ein Warnzeichen. Knarzen, Risse, Nachgeben und Einsturz kommen in Stufe 0.3 („Versagen“), genau wie das Abreißen tragender Teile (bis dahin gesperrt, wie am 08.12. entschieden).

**Noch nicht dabei:** Geld, Gäste, Räume, Zeit, Schnee, Regen, Wind, Alterung. Für die Last der späteren Räume schlage ich einen Platzhalter vor (Frage F1).

---

## 2. Was du in Stufe 0.2 tun kannst

| # | Du kannst … | Wie (Vorschlag) |
|---|---|---|
| 1 | alles aus Stufe 0.1 | Bauen, Fangen, Hilfslinien, Rückgängig, Speichern, Laden bleiben gleich |
| 2 | die Statik-Ansicht ein- und ausschalten | Knopf **„Statik“** in der oberen Leiste oder Taste **T** |
| 3 | die Auslastung eines Teils lesen | Teil anklicken: Infofenster zeigt Auslastung in %, Druck oder Zug, Biegung, Durchbiegung in cm |
| 4 | sehen, was ein neues Teil bewirkt | Beim Ziehen steht neben Länge und Preis die **voraussichtliche Auslastung** des neuen Teils. Nach dem Loslassen färbt sich der ganze Bau neu |
| 5 | sehen, wohin die Last fließt | In der Statik-Ansicht zeigen Pfeile am Boden, wie viel Gewicht jeder Fußpunkt in den Boden gibt (in Tonnen) |
| 6 | die Durchbiegung sehen | Schalter **„Verformung zeigen“**: Der Bau wird übertrieben verbogen gezeichnet, damit man sieht, wo er nachgibt |
| 7 | Lasten zum Ausprobieren setzen | Werkzeug **„Testlast“**: einen Sandsack-Stapel (0,5 t, 1 t oder 5 t) auf eine Decke oder einen Träger stellen und wieder entfernen |
| 8 | Beispielbauten laden | Fertige Bauten zu jedem Prüffall (Abschnitt 6) zum Anschauen |

---

## 3. Was „Auslastung“ bedeutet und welche Farbe was heißt

Jedes Teil hat eine **Tragkraft**, die vom Material abhängt (Zahlenpaket 3.1). Die Auslastung sagt, **wie viel davon gerade gebraucht wird**. 50 % heißt: Das Teil könnte noch einmal so viel tragen.

Ein Teil kann auf zwei Arten belastet sein, und beides zählt zusammen:
- **Druck oder Zug:** Eine Stütze wird von oben zusammengedrückt, ein Zugband auseinandergezogen.
- **Biegung:** Ein Träger biegt sich unter einer Last in der Mitte nach unten durch.

| Auslastung | Farbe in der Statik-Ansicht | Was in 0.2 passiert | Was ab 0.3 dazukommt (Zahlenpaket 3.4) |
|---|---|---|---|
| unter 70 % | grün | nichts | nichts |
| 70 bis 85 % | gelb | nichts | nichts |
| 85 bis 100 % | orange | nichts | sichtbare Risse, Durchbiegung |
| über 100 % | rot mit Warnzeichen ⚠ | Hinweis „überlastet“ | Knarzen, Nachgeben, Einsturz |

Damit man die Stufen auch ohne Farben erkennt, bekommen gelbe Teile einen dünnen Rand, orange einen dicken Rand und rote das Warnzeichen (Prüfpunkt Emre E-03).

**Besonderheit Mauerwerk:** Mauerwerk hält nur Druck aus. Wird eine Mauerwerkswand irgendwo **auseinandergezogen**, zeigt die Statik-Ansicht dort ein **Risszeichen**. In 0.2 bleibt das bei der Anzeige; ab 0.3 fällt das Teil dann aus der Rechnung (Zahlenpaket 3.1).

---

## 4. Welche Lasten gerechnet werden

| Last | In 0.2 | Woher die Zahl kommt |
|---|---|---|
| **Eigengewicht** jedes Teils | ✅ | Gewichte aus `materials.json` (Zahlenpaket 3.1), Decken und Wände mal 6 m Gebäudetiefe |
| **Nutzlast** auf Decken (Menschen, Möbel) | ✅ als Platzhalter | Frage F1. Vorschlag: jede Decke trägt die Zimmerlast von 200 kg je m², also 1,2 t je Meter Deckenbreite (Zahlenpaket 4) |
| **Testlast** (Sandsäcke) | ✅ | 0,5 t, 1 t oder 5 t, frei setzbar |
| Nutzlast je Raumart (Bad, Lager, Treppe …) | ⏸ | kommt mit den Räumen; die Werte aus Zahlenpaket 4 sind schon vorbereitet |
| Schnee, Regen, Wind | ⏸ | später laut Designreferenz 5.5 |
| Alterung (Zustand senkt Tragkraft) | ⏸ | Zahlenpaket 3.3; in 0.2 ist jedes Teil „neu“ (Zustand 100 %) |

---

## 5. Was sich an den Bauregeln ändert

- **Die Auflager-Regel bleibt.** Ein Teil muss weiterhin auf etwas liegen (Bauplan 0.1, Abschnitt 13.1). Sie entscheidet, **ob** ein Teil gesetzt werden darf. Die neue Rechnung sagt, **wie gut** es hält.
- **Überlastete Teile darf man setzen.** Sie werden rot. So kann man ausprobieren, wo die Grenze liegt. Erst ab 0.3 hat das Folgen.
- **Längere Überstände (Auskragungen):** Bisher ist ein Überstand bis 1 m erlaubt, „längere erst mit der echten Statik“ (Designreferenz 3.1). Wie es ab 0.2 sein soll, ist Frage F2.
- **Abriss tragender Teile bleibt gesperrt** bis 0.3.

---

## 6. Prüffälle (Designreferenz 14, ergänzt)

Jeder Prüffall wird als **automatischer Test** gebaut, der gegen eine Handrechnung prüft, und als **Beispielbau**, den du im Spiel laden und ansehen kannst.

| # | Prüffall | Was herauskommen muss | Status in 0.2 |
|---|---|---|---|
| 1 | Eine Stütze mit Last | Was oben draufliegt plus Eigengewicht kommt genau unten im Boden an | 🔴 geplant |
| 2 | Zwei Stützen, Träger in der Mitte belastet | Jede Stütze trägt die Hälfte | 🔴 geplant |
| 3 | Träger mit Last in der Mitte | Durchbiegung und Biegung wie im Lehrbuch (Abweichung unter 1 %) | 🔴 geplant |
| 4 | Materialvergleich | Gleicher Bau aus Holz, Stahl, Stahlbeton: Holz am stärksten ausgelastet, Stahl am wenigsten | 🔴 geplant |
| 5 | Auskragung (Kragarm) | Biegung und Durchbiegung wie im Lehrbuch; am Fußpunkt am größten | 🔴 geplant |
| 6 | Überlastete Stütze | Wird rot mit Warnzeichen, Spiel läuft weiter | 🔴 geplant |
| 7 | Stütze entfernen | Last wandert auf die Nachbarn | ⏸ Stufe 0.3 (Abriss tragender Teile bis dahin gesperrt) |
| 8 | Asymmetrischer Turm | Die stärker belastete Seite ist stärker ausgelastet; Bau lehnt in der Verformungsansicht zur schweren Seite | 🔴 geplant |
| 9 | Über eine Chunk-Grenze | Last läuft ohne Sprung über die Grenze | ⏸ kommt, wenn die Welt in Chunks geteilt wird; in 0.2 rechnet ein Stück |
| 10 | Pause / 4-fache Geschwindigkeit | Ergebnis unabhängig vom Tempo | ⏸ kommt mit der Spielzeit |
| 11 | **Neu:** Zielspannweiten | Decke ohne Stütze in der Mitte erreicht mit Nutzlast knapp 100 %: Holz bei etwa 5 m, Stahlbeton bei etwa 10 m, Stahl bei etwa 12 m (Zahlenpaket 3.1) | 🔴 geplant |
| 12 | **Neu:** Zielstockwerke | Einfacher Turm aus einem Material erreicht etwa: Holz 3 bis 4, Mauerwerk 5 bis 6, Stahlbeton 15 bis 20, Stahl über 25 Stockwerke | 🔴 geplant |
| 13 | **Neu:** Mauerwerk unter Zug | Risszeichen erscheint, keine Abstürze | 🔴 geplant |
| 14 | **Neu:** Rechenfehler | Ein Bau, den die Rechnung nicht lösen kann, gibt eine Meldung statt eines Absturzes (Leitplanke L8) | 🔴 geplant |
| 15 | **Neu:** Laden | Ein gespeicherter Bau aus 0.1 lädt und wird sofort gerechnet | 🔴 geplant |
| 16 | **Neu:** Leistung | 10.000 Teile werden in unter 0,1 Sekunden durchgerechnet (Abschnitt 7) | 🔴 geplant |

Die Prüffälle 11 und 12 sind **Abgleich, keine harte Grenze**: Weichen sie ab, stimmen Felix und Leyla die Werte nach und tragen das Ergebnis ins Zahlenpaket ein (OF-048).

---

## 7. Leistungsziel (OF-038)

Die Rechnung läuft nach **jeder Änderung** am Bau einmal ganz durch. Damit sich das Bauen flüssig anfühlt, schlage ich als Ziel vor:

- **10.000 Teile in unter 0,1 Sekunden** auf einem Mittelklasse-PC (gemessen auf Normans Rechner und im Prüfskript).
- Zum Vergleich: Ein 40-stöckiger Turm mit 20 m Breite hat grob 3.000 bis 5.000 Teile.

Wird das Ziel verfehlt, gibt es drei Wege, in dieser Reihenfolge: nur den geänderten Teil des Baus neu rechnen, die Rechnung im Hintergrund laufen lassen, oder den Rechenkern später in C++ schreiben (Leitplanke L7). Die gemessenen Zahlen kommen in den Prüfbericht und nach OFFEN.md.

---

## 8. Arbeitsschritte

| # | Schritt | Ergebnis |
|---|---|---|
| 1 | Rechenmodell aus dem Bau ableiten | Aus Stützen, Trägern, Decken und Wänden werden Knoten (Verbindungspunkte) und Stäbe; Tests |
| 2 | Materialwerte ergänzen | Steifigkeit, Dichte, Tragkraft-Kennzahlen und Querschnitte in `materials.json` |
| 3 | Lasten | Eigengewicht, Platzhalter-Nutzlast (F1), Testlast; Tests |
| 4 | Rechenkern | Gleichungslöser mit Schutz gegen Fehler (L8); Prüffälle 1, 2, 3, 5 gegen Handrechnung |
| 5 | Auswertung | Kräfte, Biegung, Durchbiegung, Auslastung je Teil; Prüffälle 4, 6, 8, 13, 14 |
| 6 | Statik-Ansicht im Spiel | Farben, Ränder, Warnzeichen, Pfeile am Boden, Verformungsansicht, Infofenster, Vorschau beim Ziehen, Testlast-Werkzeug |
| 7 | Abgleich mit Leyla | Prüffälle 11 und 12; Querschnitte nachstimmen |
| 8 | Leistungsmessung | Prüffall 16; Ergebnis in den Prüfbericht |
| 9 | Prüfrunde Emre | Prüfprotokoll Stufe 0.2 mit Bildern, wie bei 0.1 |
| 10 | Dir zum Testen vorlegen | Startdatei wie bisher, Beispielbauten zum Laden |

Nach jedem fertigen Schritt wird committet und hochgeladen.

---

## 9. Fertig, wenn …

- alle Prüffälle mit Status 🔴 in Abschnitt 6 als automatischer Test grün sind,
- die Handrechnungs-Fälle (1, 2, 3, 5) auf unter 1 % genau stimmen,
- die Leistungsmessung gemacht und eingetragen ist (Ziel erreicht oder Weg nach Abschnitt 7 beschlossen),
- kein Bau das Spiel abstürzen lässt,
- Emre die Statik-Ansicht als verständlich abgenommen hat,
- und du die Statik-Ansicht selbst ausprobiert und für gut befunden hast.

---

## 10. Technik (für das Team)

**Aufteilung (Leitplanken L2, L4, L6, L8):**
- `Uprise.Core/Statik/` enthält alles Rechnerische, ohne Godot: `Rechenmodell` (Knoten, Stäbe), `Lastfall`, `Loeser`, `Auswertung`. Keine Godot-Physik.
- Der spätere `Versagensmanager` (0.3) bekommt nur das Ergebnis der Auswertung. Rechnung und Versagen bleiben getrennt.
- `godot/Darstellung/StatikAnsicht.cs` zeichnet nur, was die Auswertung liefert.

**Modell:**
- Ebenes Stabwerk, 3 Freiheitsgrade je Knoten (waagrecht, senkrecht, Drehung), Gleichung K · u = F (Designreferenz 5.2).
- Knoten entstehen an jedem Endpunkt und an jedem Auflagerpunkt der Auflager-Regel (Stütze steht auf Träger → Knoten im Träger). Stäbe werden an Knoten geteilt.
- Element: Knoten-IDs, Material-ID, Fläche A, Trägheitsmoment I, Länge L, E-Modul E, Status (Designreferenz 5.3).
- Verbindungen biegesteif; Fußpunkte auf dem Boden eingespannt. Ob Holz- und Mauerwerksanschlüsse besser gelenkig sind, entscheidet der Abgleich in Schritt 7.
- Einheiten intern: kN, m, kN·m. Gewichte aus kg mit 9,81 / 1000. Koordinaten aus Viertelmetern (L3).
- Wände rechnen als breite Stäbe in der Wandachse, Decken als waagrechte Stäbe; 6 m Gebäudetiefe steckt in A, I und den Lasten.

**Werte:**
- E-Modul: Holz 11 GPa, Mauerwerk 5, Stahl 210, Stahlbeton 30. Dichte: 500 / 1800 / 7850 / 2400 kg/m³ (Designreferenz 5.8).
- Tragkraft aus den Indizes in Zahlenpaket 3.1. Druck 100 = 300 kN; Zug und Biegung werden auf dieselbe Skala bezogen, der Bezug wird in Schritt 2 festgelegt und ins Zahlenpaket übernommen.
- Auslastung = Druck- oder Zuganteil + Biegeanteil (einfach addiert, Zahlenpaket 3.1).
- Knicken: Die Drucktragkraft sinkt mit der Länge, Faktor 1 / (1 + (L / L₀)²), L₀ je Material und Bauteil, in Schritt 7 nachgestimmt.
- Zustandsfaktor 0,5 + 0,5 · Zustand (Zahlenpaket 3.3) ist schon eingebaut, steht in 0.2 aber immer auf 1.

**Rechenkern:**
- Eigener Löser für dünn besetzte, symmetrische Matrizen: Umsortieren (Reverse Cuthill-McKee), dann Profil-Cholesky (LDLᵀ). Keine zusätzliche Bibliothek.
- Ist die Matrix nicht lösbar (bewegliches Bauwerk), gibt der Löser ein Ergebnis „nicht berechenbar“ mit den betroffenen Teilen zurück. Keine Ausnahme bis in die Oberfläche (L8).
- Teile, die nach der Auflager-Regel hängen (alte Spielstände), werden nicht mitgerechnet und bleiben rot schraffiert.
- Berechnet wird nach jeder Änderung (Ereignis `Bauwerk.Geaendert`). Die Vorschau beim Ziehen rechnet nur, solange die Messung (Schritt 8) es zulässt; sonst zeigt sie eine Schätzung aus dem Einzelteil.

**Tests:** xUnit in `tests/Uprise.Core.Tests/Statik/`; `pruefen.cmd` bekommt die Leistungsmessung als eigenen Schritt.

**Spielstand:** Format bleibt 1. Testlasten kommen als neue, optionale Liste dazu; alte Spielstände laden unverändert.

---

## 11. Prüfvermerk Emre (Verständlichkeit)

| # | Befund | Erledigt |
|---|---|---|
| E-01 | Im Teil für Norman standen „FEM“, „Freiheitsgrade“ und „Steifigkeitsmatrix“. | ✅ Nur noch im Technikteil (Abschnitt 10) |
| E-02 | „Auslastung“ war nicht erklärt. | ✅ Abschnitt 3: „wie viel Prozent seiner Kraft ein Teil gerade braucht“ |
| E-03 | Farben allein reichen nicht (Farbschwäche, kleine Zoomstufen). | ✅ Zusätzlich Ränder und Warnzeichen |
| E-04 | Kräfte in kN versteht ein Spieler nicht. | ✅ Anzeige in Tonnen, intern kN |
| E-05 | Nicht klar, dass in 0.2 nichts einstürzt. | ✅ Steht in Abschnitt 1 und in der Farbtabelle |
| E-06 | Prüffälle 7, 9, 10 ohne Begründung offen. | ✅ Als ⏸ mit Grund markiert |

**Ergebnis:** ✅ verständlich, freigegeben zur Vorlage bei Norman.

---

## 12. Prüfvermerk Leyla (Spielregeln und Zahlen)

| # | Befund | Erledigt |
|---|---|---|
| L-01 | Zielspannweiten und Zielstockwerke aus Zahlenpaket 3.1 müssen geprüft werden, sonst stimmt das Spielgefühl nicht. | ✅ Prüffälle 11 und 12, Schritt 7 |
| L-02 | Ohne Räume trägt eine Decke nur sich selbst; dann wirkt alles zu stark. | ✅ Platzhalter-Nutzlast, Frage F1 |
| L-03 | OF-063 (Preis und Gewicht der 0,5-m-Decke): Die heutigen Werte passen schon, weil die tragende Platte nur 0,15 m dick ist und der Zwischenboden fast nichts wiegt (Stahlbeton 450 kg/m² entspricht etwa einer 0,18-m-Platte). | ✅ Vorschlag: Werte so lassen, OF-063 schließen |
| L-04 | Überlastete Teile sollen setzbar sein, damit man die Grenze erleben kann. | ✅ Abschnitt 5 |
| L-05 | Mauerwerk-Risse ohne Folge könnten verwirren. | ✅ Infofenster sagt „Riss: hat ab Stufe 0.3 Folgen“ |

**Ergebnis:** ✅ passt zu Designreferenz v0.21 und Zahlenpaket v0.2.

---

## 13. Fragen an Norman

**F1 – Welche Last tragen die Decken, solange es noch keine Räume gibt?**
Ohne Räume läge auf einer Decke nur ihr eigenes Gewicht; dann hielte fast alles und die Statik wäre langweilig.
**Vorschlag:** Jede Decke trägt vorläufig die **Zimmerlast** aus dem Zahlenpaket (200 kg je m², also 1,2 t je Meter Deckenbreite), als wären überall Gäste und Möbel. Sobald es Räume gibt, ersetzt die echte Last je Raumart den Platzhalter. Zusätzlich gibt es das Testlast-Werkzeug.
**Entscheidung ✅** (Norman 08.12.2026): wie vorgeschlagen.

**F2 – Wie lang darf ein Überstand ab 0.2 sein?**
Bisher gilt: höchstens 1 m über die letzte Stütze hinaus.
**Vorschlag:** Die 1-m-Grenze fällt weg. Ein Überstand ist so lang erlaubt, wie die **Rechnung ihn hält (Auslastung unter 100 %)**. Ein Stahlträger kann dann deutlich weiter auskragen als einer aus Holz. Längere Überstände, die überlastet wären, lassen sich wie hängende Teile nicht setzen.
**Entscheidung ✅** (Norman 08.12.2026): wie vorgeschlagen.

---

## 14. Vorschläge für OFFEN.md und Foto-Checkliste

- **OF-038** Leistungsziel: Vorschlag 10.000 Teile unter 0,1 s, Messung in 0.2 → 🟡 (Ziel vorgeschlagen, Messung offen).
- **OF-039** Testplan erweitern: Prüffälle 11 bis 16 → 🟡 (Vorschlag im Bauplan 0.2).
- **OF-063** Decke 0,5 m Preis und Gewicht: Werte bleiben → ✅ nach Normans Freigabe (Leyla L-03).
- **Neu:** Statik-Ansicht mit Farben, Rändern und Warnzeichen (Bauplan 0.2, Abschnitt 3) → 🔴 bis Freigabe.
- **Neu:** Bezug von Zug- und Biege-Index auf die Druckskala festlegen → 🔴, Felix in Schritt 2.
- **Neu:** Gelenkige oder biegesteife Anschlüsse je Material → 🔴, Felix und Leyla in Schritt 7.
- **Foto-Checkliste:** Bild „Statik-Ansicht mit allen vier Farbstufen“ und Bild „Verformungsansicht“ ergänzen.

---

## 15. Umsetzung (08.12.2026)

### 15.1 Was gebaut ist

- **Rechenkern** in `src/Uprise.Core/Statik/`: Stabwerk aus dem Bau, Profil-Löser mit Umsortierung, Auslastung je Teil, Bodenkräfte, Verformungslinie, Fehlerschutz (L8). Keine Godot-Teile darin.
- **Testlasten** im Bauwerk und im Spielstand (Format bleibt 1, neue Liste ist freiwillig).
- **Überstand nach Statik (F2):** Bis 1 m wird nicht nachgerechnet. Darüber wird das neue Teil probehalber gerechnet und abgelehnt, wenn es über 100 % käme („Der Überstand von 3 m hält nicht …“).
- **Spiel:** Knöpfe „Statik (T)“ und „Verformung (V)“, Legende, Werkzeug „Testlast“ mit 0,5 t / 1 t / 5 t, Auslastung im Infofenster und beim Ziehen, Pfeile mit Tonnen am Boden, zehn Beispielbauten in der Liste „Beispiel laden …“.

### 15.2 Entscheidungen im Team (Schritt 7, gegengeprüft von Leyla)

| # | Entscheidung | Warum |
|---|---|---|
| T-01 | **Decken und Träger liegen auf Mauerwerk gelenkig auf**, sonst sind alle Anschlüsse biegesteif. | Mauerwerk nimmt kaum Biegung auf; biegesteif gerechnet rissen die oberen Mauerwerkswände eines ganz normalen Turms. |
| T-02 | **Mauerwerk reißt**, wenn es gezogen wird oder die Kraft weiter als ein Sechstel der Dicke aus der Mitte wandert (Kernregel). | Fachlich übliche Regel; ersetzt die Biegezahl 0 aus Zahlenpaket 3.1. |
| T-03 | **Zug und Druck auf derselben Skala:** Index 100 = 300 kN. | Bezug war offen (Bauplan Abschnitt 14). |
| T-04 | **Testlast auch auf einem Stützenkopf.** | Für Prüffall 1 und 6 nötig, sonst braucht man einen Hilfsträger. |
| T-05 | **Prüffall 11 gilt für die Decke**, nicht für den Träger. | Nur Decken tragen die Gästelast (F1); ein Träger allein trägt nur sich selbst. |
| T-06 | **Testlasten sind nicht im Rückgängig.** | Klein gehalten; man nimmt sie per Klick weg (P2-06). |

### 15.3 Abgleich der Zahlen (Vorschlag für OF-048, Leyla)

Damit die Zielwerte aus Zahlenpaket 3.1 herauskommen, wurden diese Startwerte gegenüber den Indizes angepasst. Sie stehen in `materials.json`:

| Wert | Index laut Zahlenpaket | Jetzt | Grund |
|---|---|---|---|
| Druck Stahlbeton | 1000 (3.000 kN) | 600 (1.800 kN) | Mit 1000 wurde der Stahlbetonturm 31 Stockwerke hoch, Ziel 15 bis 20 |
| Biegung Stahl- und Stahlbetonstütze | 500 bzw. 350 | 170 kNm bzw. 225 kNm | Sonst wären die Stützen der größten Spannweite überlastet, obwohl die Decke hält |
| Biegung Decken | – | Holz 52, Stahl 265, Stahlbeton 335 kNm | Aus den Zielspannweiten 5 m, 12 m, 10 m |
| Knicken (L₀) | – | Holz und Mauerwerk 6 m, Stahl 10 m, Stahlbeton 15 m | Holz 3 bis 4 und Mauerwerk 5 bis 6 Stockwerke |

**Hinweis Leyla:** Stahl schafft über 40 Stockwerke, das Baugelände ist aber nur 60 m (20 Stockwerke) hoch. Ob das Gelände für Stahlbauten höher werden soll, ist eine Frage für später.

### 15.4 Leistung (OF-038)

Gemessen auf Normans PC, 10.000 Teile, volle Neuberechnung: **64 ms** (breiter Bau, 20 Stockwerke) bis **99 ms** (sehr hoher, schmaler Turm, ungünstigster Fall). Ziel „unter 100 ms“ erreicht. Die Vorschau beim Ziehen rechnet nur, solange eine Rechnung unter 30 ms bleibt.

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.3 | 08.12.2026 | Freigabe; Abschnitt 15 Umsetzung, Team-Entscheidungen T-01 bis T-06, Zahlenabgleich, Leistung. |
| 0.2 | 08.12.2026 | F1 und F2 von Norman entschieden (beide wie vorgeschlagen). |
| 0.1 | 08.12.2026 | Erste Fassung von Felix; geprüft von Emre (E-01 bis E-06) und Leyla (L-01 bis L-05). |
