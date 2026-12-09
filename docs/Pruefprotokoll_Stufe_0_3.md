# Prüfprotokoll Stufe 0.3 – Zeit, Versagen, Boden und Fundament

**Datum:** 09.12.2026 · **Rolle:** Emre (Qualität & Doku) · **Gegengesehen:** Felix (Technik), Leyla (Zahlen)
**Geprüfter Stand:** Bauplan 0.3 (Fassung 0.2), Code nach Commit `c55cc06` plus Feinschliff der Anzeige
**Status:** 🟡 Maschinenprüfung bestanden; offen sind Normans Prüfung von Hand und die Annahmen A1 bis A4

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Im Sandkasten läuft jetzt die Zeit. Oben rechts stehen die Uhr („Tag 1 · 08:00“) und die Knöpfe ⏸, 1×, 2× und 4×. Das Spiel startet in Pause; die Leertaste springt zur letzten Warnung (Nachtrag 09.12.2026 nach Normans Antwort zu A1). Überlastete Teile bekommen Risse, knarzen und brechen nach einer Weile; was danach nicht mehr aufliegt, stürzt mit ein und bleibt als Trümmerhaufen liegen. Der Boden ist verdeckt. Mit dem Werkzeug **„Probebohrung“** siehst du die Schichten an einer Stelle, mit **„Boden zeigen“** im ganzen Sandkasten. Mit dem neuen Werkzeug **„Fundament“** (1, 2 oder 3 m tief) verteilst du das Gewicht auf mehr Boden. Steht ein Bau auf weichem Boden, sinkt er mit der Zeit ein und kann schief werden.

Alle automatischen Prüfungen sind grün. Ich habe beim Ansehen der Fotos vier Dinge gefunden, Felix hat sie behoben (Abschnitt 5). Drei kleine Punkte bleiben offen.

---

## 2. Automatische Prüfungen

| Prüfung | Ergebnis |
|---|---|
| Kern-Tests (`dotnet test`) | ✅ 123 von 123 bestanden (vorher 82) |
| Eingabeprobe im Spiel (`pruefen.cmd`) | ✅ 40 von 40 Schritten, „PRUEFUNG OK“ (vorher 21); mit Start in Pause, Taste 0 und Sprung per Leertaste |
| Prüffall 6 Überlastete Stütze | ✅ Holz bei 110 % bricht nach 2,7 Spielstunden (±0,1), Stahl 1,5-mal später |
| Prüffall 7 Stütze entfernen | ✅ Nachbarstützen tragen mehr, Träger biegt sich stärker |
| Prüffall 8 Schieflast | ✅ über die Beispiele 23 (Turm kippt) und die Neigungstests |
| Prüffall 10 Pause und 4× | ✅ Pause hält die Uhr an, 4× viermal so schnell, Warnung bremst auf 1× |
| Prüffall 17 Extreme Überlast | ✅ über 150 % sofort, auch in der Pause |
| Prüffall 18 Einsturzkette | ✅ was nur auf dem gebrochenen Teil lag, fällt mit |
| Prüffall 19 Abriss mit Rückgängig | ✅ Rückfrage, Abbrechen, Abriss mit Träger, Strg+Z holt beides zurück (auch im Spiel per Eingabeprobe) |
| Prüffall 20 Bodendruck | ✅ Fuß ohne Fundament und Fundament gegen Handrechnung |
| Prüffall 21 Einsinken je Bodenart | ✅ Fels hält, Moor sinkt; Holzhaus auf Moor bleibt heil |
| Prüffall 22 Tiefes Fundament | ✅ 1 m tief sinkt im Moor, 3 m tief steht im Lehm |
| Prüffall 23 Halb Fels, halb Moor | ✅ Türen klemmen nach 18 Std., Warnung nach 46 Std., Einsturz nach 51 Std. |
| Prüffall 24 Gleichmäßiges Einsinken | ✅ keine Zusatzkräfte |
| Prüffall 25 Ungleiches Einsinken | ✅ doppeltes Einsinken gibt doppelte Zusatzbiegung |
| Prüffall 26 Spielstand | ✅ Boden, Bohrungen, Fundamente, Einsinken, Schäden, Trümmer und Uhr bleiben; alte Spielstände laden |
| Prüffall 27 Leistung (10.000 Teile, Release, Normans PC) | ✅ mit Einsinken: hoher Turm 63 ms, breiter Bau 63 ms; ohne Einsinken unverändert; Ziel unter 100 ms |
| Prüffall 9 Chunk-Grenze | ⏸ bis es Chunks gibt |

---

## 3. Bilder

Alle Bilder liegen in `docs/Pruefprotokoll_Stufe_0_3/`.

| Bild | Was man sieht |
|---|---|
| `01_Fels_und_Moor_Boden_gezeigt.png` | Beispiel 23 mit „Boden zeigen“: links Fels, rechts Moor über Lehm, Stahlbetonturm auf grauem Fundament |
| `02_Fels_und_Moor_nach_46_Stunden.png` | Derselbe Turm an Tag 3: steht 1,2° schief, eine Stütze knarzt, Meldung oben rechts mit „Zur Stelle“ |
| `03_Holzhaus_auf_Moor_Infofenster.png` | Infofenster einer Stütze: „Steht ohne Fundament auf dem Boden. Boden: Moor … Bodendruck 73 %“ |
| `04_Ueberlast_knarzt_normale_Ansicht.png` | Normale Ansicht (ohne Statik): Riss und Warnzeichen an der überlasteten Holzstütze, Warnmeldung |
| `05_Einsturz_Truemmer.png` | Nach 3 Stunden: „Krach! Stütze Nr. 1 ist eingestürzt.“, Trümmerhaufen auf dem Boden |
| `06_Tiefes_Fundament_Probebohrungen.png` | Beispiel 22 mit vier Probebohrungen; rechts die 3 m tiefen Fundamente im Boden |
| `07_Holzhaus_auf_Moor_nach_3_Tagen.png` | Holzhaus nach drei Tagen auf Moor: eingesunken, 0,5° schief, heil |

---

## 4. Was das Programm nicht prüfen kann – Norman bitte von Hand

1. **Uhr und Tempo:** Ist 1× (2 Spielminuten je Sekunde) angenehm, oder läuft es zu schnell bzw. zu langsam?
2. **Vorwarnung:** Merkst du rechtzeitig, dass etwas knarzt, auch wenn die Statik-Ansicht aus ist?
3. **Rückfrage beim Abriss:** Ist die Frage verständlich, und stört sie nicht zu oft?
4. **Boden:** Verstehst du ohne Erklärung, warum ein Bau einsinkt (Infofenster, Probebohrung)?
5. **Fundament:** Ist klar, dass man es auf der Bodenlinie zieht und die Tiefe rechts in der Leiste wählt?
6. **Einsinken im Bild:** Der Bau wird in echter Größe tiefer und schief gezeichnet. Ein paar Zentimeter sieht man kaum; die Schräglage steht oben in der Zeile. Reicht dir das?

---

## 5. Befunde aus der Fotoprüfung

| # | Befund | Erledigt |
|---|---|---|
| P-01 | Die Uhr verdeckte die Legende der Statik-Ansicht, die Warnmeldung lag darüber. | ✅ Uhr oben rechts, darunter Warnmeldung und Infofenster (unten verdeckte die Meldung die Bodenlinie) |
| P-02 | Der Name der Bodenschicht stand auf der Grasnarbe und war kaum lesbar. | ✅ Etwas tiefer in die Schicht gesetzt |
| P-03 | Entf auf einer tragenden Stütze riss in 0.2 nichts ab; jetzt öffnet sich die Rückfrage. Die alte Eingabeprobe blieb daran hängen. | ✅ Eingabeprobe prüft jetzt Rückfrage und Abbrechen |
| P-04 | Der Trümmerhaufen einer Holzstütze war nur ein Strich. | ✅ Mindesthöhe 35 cm |

**Offen (klein):**

| # | Punkt | Status |
|---|---|---|
| P-05 | Lange Hinweistexte unten (Beispiel-Erklärung, Tastenhilfe) laufen bei 1600 Pixel Breite aus dem Bild. Schon in 0.2 so. | 🔴 offen, mit der Oberflächen-Überarbeitung |
| P-06 | Die Sprechblase „*knarz*“ blinkt; auf einem einzelnen Foto ist sie oft gerade aus. | 🟡 gewollt, im Spiel sichtbar; Ton kommt später |
| P-07 | Bei tiefen Fundamenten überdecken die Bodenpfeile der Statik-Ansicht die Fundamente teilweise. | 🟡 lesbar, beim Feinschliff der Grafik |

---

## 6. Abzeichnung

| Rolle | Ergebnis |
|---|---|
| Emre (Qualität & Doku) | ✅ Maschinenprüfung und Fotos in Ordnung, Befunde P-01 bis P-04 behoben |
| Felix (Technik) | ✅ Leistung mit Einsinken unter 100 ms, Spielstand rückwärtskompatibel |
| Leyla (Zahlen) | ✅ Haltezeiten, Bodenwerte und Einsinken wie im Bauplan 0.3 |
| Norman | 🔴 Prüfung von Hand (Abschnitt 4); A1 und A2 ✅ beantwortet (09.12.2026), A3 und A4 offen |
