# Balance Stufe 0.4 – Auswertung erstes Spieljahr

**Fassung:** 1.0 · **Datum:** 09.12.2026 · **Rolle:** Leyla (Inhalt, Spielregeln und Zahlen) · **Gegenprüfung:** Felix (Technik) ✅, Abschnitt 7
**Grundlage:** `Zahlenpaket_v0_3.md` (Ziele Z1–Z4, Abschnitte 7.2–7.4, 8), Bauplan 0.4 (Prüffall 46, Annahme H-A1), Messung mit `tests/Uprise.Core.Tests/BalanceMessung.cs`
**Status:** ✅ Norman 09.12.2026: „Beides freigegeben“ – V1–V4 umgesetzt (Commit folgt diesem Eintrag). Früher: 🟡 Vorschläge warten auf Normans Okay.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

- **Das Ziel für Jahr 1 ist auf dem Papier erfüllt, aber nur knapp:** Der Testspieler hat nach einem Jahr 8–9 Zimmer, Mauerwerk erforscht und rund +250 € auf dem Konto. Spaß macht das so nicht: Nach dem ersten Ausbau verdient das Motel nur etwa **+15 € am Tag** statt der geplanten **+65 €**, und im Winter rutscht es ins Minus.
- **Hauptgrund:** Ein belegtes Zimmer bringt zu wenig übrig. Im Schnitt zahlt ein Gast 33 € die Nacht (geplant 40 €), davon gehen 9 € gleich wieder für Reinigung, Wäsche und Strom weg. Zimmer sind im Jahresschnitt nur zu zwei Dritteln belegt, im Winter unter der Hälfte. Ein neues Einfachzimmer hat sich so erst nach **etwa 25 Tagen** bezahlt gemacht, geplant waren 8 bis 14.
- **Zusätzlich:** Der Testspieler stellt früh eine dritte Kraft für die Rezeption ein. Sie kostet rund 630 € im Jahr und bringt kaum mehr Gäste. Das ist ein Fehler der Testspielweise, nicht der Zahlen.
- **Vorschlag:** drei Zahlen in den Datendateien ändern (Reinigung 3 € statt 5 €, Einfachzimmer 40 € statt 35 €, Winter-Anreise 0,75 statt 0,6) und die Testspielweise ohne dritte Kraft. Dann hat der Testspieler nach einem Jahr **12 Zimmer**, rund +400 € auf dem Konto und der Winter ist ausgeglichen. Gemessen, siehe Abschnitt 5.

---

## 2. Wie gemessen wurde

Der Testspieler aus Prüffall 46 (Annahme H-A1): Bushaltestelle, Reparatur des kaputten Zimmers, Mauerwerk erforschen, eine weitere Rezeptionskraft einstellen, dann nach fester Liste Einfachzimmer, Bäder und Treppe bauen, solange danach noch 300 € übrig bleiben. Er nimmt keinen Kredit. Gespielt werden 28 Tage (ein Jahr), mit 6 verschiedenen Startzahlen; alle Werte unten sind Mittelwerte.

Nachmessen kann jeder mit `UPRISE_BALANCE_BERICHT=PFAD dotnet test --filter BalanceMessung` (schreibt Tag für Tag Konto, Bilanz, Belegung, Ankünfte, Weitergezogene und alle Posten in eine Datei).

**Wichtig beim Lesen:** Der Kontostand am Jahresende sagt bei dieser Spielweise wenig, weil der Testspieler alles über 300 € sofort verbaut. Aussagekräftig sind die **Zahl der Zimmer**, die **Tagesbilanz im Winter** und der Fall **mit Kredit** (dort sind alle Zimmer früh gebaut, und „Konto minus Schuld“ zeigt, was das Motel wirklich verdient hat).

---

## 3. Ist und Ziel

| Ziel (Zahlenpaket) | Soll | Ist | |
|---|---|---|---|
| Z1 Neues Holzzimmer bezahlt sich | nach 8–14 Tagen | **≈ 25 Tage** (≈ 335 € Bau mit Tragwerk und Badanteil ÷ ≈ 13 € Gewinn am Tag) | 🔴 |
| Z2 Startmotel verliert langsam Geld | −20 bis −50 € am Tag | **−60 €** ohne alles, **−36 €** mit Haltestelle und Reparatur | 🟡 knapp drüber |
| Z3 Startgeld reicht für Haltestelle, Reparatur, ~4 Zimmer, 2. Bad | ja, mit Polster | ja, aber danach nur 0–100 € Polster | 🟡 |
| Z4 Jahr 1: 8–12 Zimmer, im Plus, Mauerwerk | ja | 8–9 Zimmer, +250 €, Mauerwerk ✅ | 🟡 knapp |
| Rechenprobe 7.4: nach erstem Ausbau | ≈ +65 € am Tag | **≈ +15 € am Tag**, Winter **−10 €** | 🔴 |

**Gäste je Jahreszeit** (Summe über 7 Tage):

| Jahreszeit | Ankünfte | weitergezogen | Belegung |
|---|---|---|---|
| Frühling | 27 | 11 | 68 % |
| Sommer | 39 | 22 | 78 % |
| Herbst | 27 | 12 | 66 % |
| Winter | 18 | 5 | 43 % |

Weitergezogen sind im Jahr rund 40 Gäste, weil kein Zimmer frei war, 7, weil die Rezeption nicht besetzt war, und 4, weil es zu teuer war. Nachfrage ist also da, vor allem im Sommer.

**Wohin das Geld geht** (je Tag im Jahresmittel): Löhne Rezeption und Hausmeister 42 € · dritte Kraft ≈ 22 € · Reinigung 29 € · Strom und Wasser 22 € · Wartung 13 € · Pacht 10 € · Verbrauch 9 € · Unterhalt 3 €. Einnahmen aus Zimmern ≈ 155 € am Tag.

---

## 4. Ursachen

1. **Zu wenig Gewinn je belegter Nacht.** Die Rechenprobe 7.4 rechnete mit 40 € je Nacht und 75 % Belegung. Gemessen sind 33 € (fast nur Rucksacktouristen im Einfachzimmer, die Zahlungsbereitschaft liegt meist unter dem Höchstwert) und 66 %. Von den 33 € gehen 9 € sofort weg (Reinigung 5, Verbrauch 2, Strom 2). Die Reinigung ist nach den Löhnen der größte laufende Posten.
2. **Bauen kostet mehr als in der Rechenprobe.** Ein Zimmer neben dem Motel braucht sein eigenes Tragwerk (Decke, Stützen); mit dem Anteil am Bad kostet ein nutzbares Zimmer rund 335 € statt 255 €. Zusammen mit Punkt 1 dauert es etwa 25 Tage, bis es sich bezahlt hat.
3. **Der Winter ist zu leer.** Mit Anreise-Faktor 0,6 ist weniger als die Hälfte der Zimmer belegt; die festen Kosten laufen weiter. Darum endet das Jahr im Minus, und jedes zusätzliche Zimmer macht den Winter eher schlechter (mehr Wartung und Strom).
4. **Der Testspieler stellt eine Kraft ein, die sich nicht lohnt.** Bei 3 bis 6 Ankünften am Tag schafft eine Rezeptionskraft (bis 12 Check-ins) das allein. Die zweite kostet rund 630 € im Jahr; trotzdem ziehen noch etwa 7 Gäste weiter, weil die Rezeption nicht besetzt ist. Im Fall mit Kredit, wo alle Zimmer früh stehen, verdient das Motel ohne die dritte Kraft rund 560 € mehr im Jahr.
5. **Der Kredit hilft nicht**, solange Punkt 1 gilt: Mit 2.000 € Kredit hat der Testspieler zwar 12 Zimmer, aber am Jahresende 1.470 € weniger, als er schuldet.

**Nebenbefund für Felix (Darstellung):** Die Statusleiste zeigt als Tagesbilanz auch Baukosten (am Bautag z. B. „−468 €/Tag“). Für Spieler sieht das aus, als liefe das Motel schlecht. Vorschlag: dort nur den Betrieb zeigen und Baukosten getrennt (🔴 offen, keine Spielregel).

---

## 5. Vorschläge (nur Daten, kein Code)

| Nr. | Datei | Wert alt → neu | Wirkung | Status |
|---|---|---|---|---|
| V1 | `Daten/kosten.json` | `reinigungJeBelegterNacht` 5 → **3** | +2 € je belegter Nacht, Reinigung ist dann nicht mehr teurer als Strom | ✅ umgesetzt 09.12.2026 |
| V2 | `Daten/gaeste.json` | `zimmer_einfach.grundpreis` 35 → **40** | +5 € je Nacht bei Rucksacktouristen (zahlen dann bis 44 €), kaum mehr „zu teuer“ | ✅ umgesetzt 09.12.2026 |
| V3 | `Daten/gaeste.json` | `anreise.jahreszeit` Winter 0,6 → **0,75** | Winter halb voll statt unter der Hälfte | ✅ umgesetzt 09.12.2026 |
| V4 | Prüffall 46 (Annahme H-A1) | Testspieler stellt **keine** dritte Kraft ein | Testspielweise wie ein ordentlicher Spieler | ✅ umgesetzt 09.12.2026 |

**Nachgemessen** (Jahresende, Mittel 6 Startzahlen):

| Fall | Zimmer | Konto | Konto minus Schuld (mit 2.000 € Kredit) | Bilanz Winter je Tag |
|---|---|---|---|---|
| heute | 8,5 | 250 € | −1.473 € | −10 € |
| nur V1 | 9,0 | 382 € | −1.213 € | −9 € |
| V1 + V3 | 9,0 | 433 € | −1.162 € | −2 € |
| V1 + V2 + V3 | 10,2 | 307 € | −530 € | −32 € * |
| **V1 + V2 + V3 + V4** | **12,0** | **411 €** | **+55 €** | **−2 €** (mit Kredit **+39 €**) |

\* Mit dritter Kraft und mehr gebauten Zimmern drückt der Winter stärker; erst ohne die dritte Kraft wird das Bild rund.

Z2 bleibt mit allen Vorschlägen bei −58 € (ohne alles) bzw. −26 € (Haltestelle und Reparatur). Das passt zur Rechenprobe (−50 / −20), ein Hauch strenger. **Z1** wird besser (≈ 19 Tage), bleibt aber über 14 Tagen. Um auch Z1 zu treffen, müsste das Bauen billiger werden (Tragwerk) oder Z1 auf „2–3 Jahreszeiten“ gelockert werden; das schlage ich erst nach Normans Test vor, weil es die Statik-Entscheidungen berührt (⏸).

**Prüffall 46** bleibt mit den Vorschlägen grün (12 Zimmer liegt gerade noch im Ziel 8–12). Nach Normans Okay: Werte ändern, Prüffall auf „ohne dritte Kraft“ umstellen, Zahlenpaket im Drive mit Datum nachtragen (V1: Abschnitt 7.3, V2: 8.1, V3: 8, Annahme H-A1).

---

## 6. Frage an Norman

**Sollen die drei Zahlen (Reinigung 3 €, Einfachzimmer 40 €, Winter 0,75) und die Testspielweise ohne dritte Kraft so übernommen werden?** Vorschlag: ja, alle vier zusammen; einzeln bringen sie wenig.

---

## 7. Gegenprüfung Felix (Technik) ✅ 09.12.2026

- **Messung:** Spielt genau den Prüffall 46 (gemeinsame Methode `ErstesJahrSpielen`), nichts doppelt programmiert. Weitergezogene Gäste werden kurz vor Mitternacht abgelesen, weil sie um Mitternacht geleert werden; Buchungen bleiben 56 Tage gespeichert, das ganze Jahr ist also drin. ✅
- **Vorsicht beim Lesen:** Nur 6 Startzahlen; Unterschiede unter etwa 50 € am Jahresende sind Zufall. Der Kontostand ist durch die 300-€-Regel des Testspielers nach oben begrenzt (steht in Abschnitt 2). ✅
- **Umsetzbar:** V1–V3 sind reine Datenänderungen in `kosten.json` und `gaeste.json`, sie werden beim Start geprüft; kein Code nötig. V4 ändert nur den Prüffall. ✅
- **Messwerkzeug:** `BalanceMessung` ist ein Test ohne Prüfung, der nur mit `UPRISE_BALANCE_BERICHT` läuft; im normalen `pruefen.cmd` endet er sofort. Für Varianten wurden die Datendateien nur kurz geändert und danach wiederhergestellt (Git zeigt keine Änderung). ✅
- **Grenzwert:** Mit allen Vorschlägen liegt Prüffall 46 bei genau 12 Zimmern, also am oberen Rand. Wer danach noch an Kosten dreht, muss den Prüffall nachmessen. 🟡

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 1.0 | 09.12.2026 | Erste Auswertung (Leyla), Gegenprüfung Felix; Vorschläge V1–V4 warten auf Norman |
| 1.1 | 09.12.2026 | Norman: freigegeben. V1–V3 in `kosten.json`/`gaeste.json`, V4 in Prüffall 46; Tests und Eingabeprobe an neue Werte angepasst (Einzelzimmer 40 €, Preisgrenzen 20–80 €, Reinigung 3 €, Winter 0,75). Offen: Nachtrag im Zahlenpaket (Drive, Leyla) |
