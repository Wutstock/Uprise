# Prüfprotokoll Stufe 0.2 – Tragwerk (echte Statik)

**Datum:** 08.12.2026 · **Rolle:** Emre (Qualität & Doku) · **Gegengesehen:** Felix (Technik), Leyla (Zahlen)
**Geprüfter Stand:** Bauplan 0.2 (Fassung 0.3), Code nach Commit `122bb1c` plus Statik-Ansicht
**Status:** 🟡 Maschinenprüfung bestanden; offen ist Normans Prüfung von Hand

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Die Statik rechnet, und alle Prüffälle aus dem Bauplan sind grün. Im Spiel gibt es den Knopf **„Statik (T)“**, den Knopf **„Verformung (V)“**, das Werkzeug **„Testlast“** mit 0,5 t, 1 t und 5 t und oben die Liste **„Beispiel laden …“** mit zehn fertigen Bauten. Ich habe vier Dinge gefunden, die schlecht zu verstehen waren. Felix hat sie behoben (Abschnitt 5). Zwei kleine Punkte bleiben offen.

---

## 2. Automatische Prüfungen

| Prüfung | Ergebnis |
|---|---|
| Kern-Tests (`dotnet test`) | ✅ 82 von 82 bestanden (vorher 49) |
| Eingabeprobe im Spiel (`pruefen.cmd`) | ✅ 21 von 21 Schritten, „PRUEFUNG OK“ |
| Prüffälle 1, 2, 3, 5 gegen Handrechnung | ✅ Abweichung unter 1 % |
| Gelenkig auf Mauerwerk (Einfeldträger wie im Lehrbuch) | ✅ unter 1 % |
| Prüffall 4 Materialvergleich (Decke 4 m) | ✅ Holz 58 %, Stahlbeton 18 %, Stahl 12 % |
| Prüffall 6 Überlastete Stütze | ✅ rot mit ⚠, kein Absturz |
| Prüffall 8 Ungleich belasteter Bau | ✅ schwere Seite gibt mehr in den Boden |
| Prüffall 11 Zielspannweiten | ✅ Holz 5 m → 90 %, Stahlbeton 10 m → 94 %, Stahl 12 m → 90 %; je 1 m weiter → über 100 % |
| Prüffall 12 Zielstockwerke | ✅ Holz 4, Mauerwerk 5, Stahlbeton 18, Stahl über 40 |
| Prüffall 13 Mauerwerk unter Zug | ✅ Risszeichen; unter Druck kein Riss |
| Prüffall 14 Rechenfehler | ✅ Meldung statt Absturz (kaputte Materialwerte, unbekanntes Material) |
| Prüffall 15 Spielstand aus Stufe 0.1 | ✅ lädt und wird sofort gerechnet |
| Prüffall 16 Leistung (10.000 Teile, Normans PC) | ✅ breiter Bau mit 20 Stockwerken 64 ms, sehr hoher Turm (ungünstigster Fall) 99 ms; Ziel unter 100 ms |
| Prüffälle 7, 9, 10 | ⏸ wie im Bauplan begründet (Abriss erst 0.3, Chunks und Spielzeit später) |
| Alle zehn Beispielbauten | ✅ lassen sich mit den normalen Bauregeln bauen; nur Beispiel 6 ist überlastet, nur Beispiel 13 hat einen Riss |

---

## 3. Bilder

Alle Bilder liegen in `docs/Pruefprotokoll_Stufe_0_2/`.

| Bild | Was man sieht |
|---|---|
| `01_Materialvergleich.png` | Dreimal derselbe Rahmen; Infofenster der Holzdecke mit Auslastung 58 % |
| `02_Kragarm_Verformung.png` | Stahlträger 3 m über die Stütze hinaus, lila Verformungslinie, linker Fuß „zieht 0,4 t“ |
| `03_Ueberlastet.png` | Holzstütze unter 30 t: rot, dicker Rand, Warnzeichen, oben „1 überlastet ⚠“ |
| `04_Mauerwerk_Riss.png` | Mauerwerksstütze wird gezogen: orange, Zickzack, Infofenster „gerissen“ |
| `05_Tuerme.png` | Türme aus Holz (4), Mauerwerk (5) und Stahlbeton (18 Stockwerke), Zoom 25 % |
| `06_Spannweiten.png` | Größte Spannweiten: alle drei Decken orange („am Limit“), keine rot |
| `07_Ziehen_mit_Vorschau.png` | Träger beim Aufziehen: „Auslastung etwa 1 %“ neben Länge und Preis |
| `08_Motel_Statik.png` | Das Holzmotel aus Stufe 0.1 in der Statik-Ansicht: obere Decke mit 6-m-Feldern orange (91 %) |

---

## 4. Was das Programm nicht prüfen kann – Norman bitte von Hand

1. **Farben und Ränder:** Erkennst du grün, gelb, orange und rot sofort, auch weit herausgezoomt?
2. **Infofenster:** Verstehst du „Auslastung“, „wird zusammengedrückt mit … t“ und „biegt sich durch“ ohne Erklärung?
3. **Testlast:** Fühlt sich das Setzen und Wegnehmen der Sandsäcke richtig an?
4. **Spielgefühl:** Passen die Grenzen? Zum Beispiel trägt eine Holzdecke 5 m weit, Stahlbeton 10 m und Stahl 12 m. Ein Holzturm wird 4 Stockwerke hoch.

---

## 5. Befunde

| # | Befund | Schwere | Stand |
|---|---|---|---|
| P2-01 | Gerissene Mauerwerksstütze zeigte „Auslastung 0 % – entspannt“ und war grün. Das widerspricht dem Risszeichen. | mittel | ✅ Jetzt „Auslastung: gerissen – Mauerwerk hält keinen Zug aus“, mindestens orange |
| P2-02 | Bei 25 % Zoom liefen die Tonnen-Beschriftungen der Pfeile ineinander (Turmbild). | klein | ✅ Beschriftungen, die sich überdecken würden, werden ausgelassen |
| P2-03 | Die Liste „Beispiel laden …“ war so breit, dass der Knopf „Laden“ aus dem Bild rutschte. | mittel | ✅ Liste hat eine feste Breite |
| P2-04 | Die Gewichtsknöpfe der Testlast waren gesperrt, bis man das Werkzeug gewählt hatte. Ein Klick darauf tat nichts. Gefunden von der Eingabeprobe. | mittel | ✅ Ein Klick auf ein Gewicht wählt jetzt gleich das Werkzeug |
| P2-05 | Die Begrüßungsmeldung unten kann kurz die Tonnen-Beschriftungen der Pfeile verdecken (Bild 08). Sie verschwindet nach 4 Sekunden. | klein | 🟡 offen, beim nächsten Oberflächen-Durchgang |
| P2-06 | Sandsäcke werden von Strg+Z nicht erfasst; man nimmt sie per Klick wieder weg. | klein | 🟡 offen, steht als Hinweis im Bauplan |
| P2-07 | Bei großen Bauten verdeckt die lila Verformungslinie die Farben. | Hinweis | ⚪ gewollt: Die Verformung ist ein eigener Schalter |

**Ergebnis:** ✅ verständlich und bereit für Normans Test. P2-05 und P2-06 sind klein und blockieren nichts.
