# Kurzkonzept „Fassade: Reklame und Neonschilder“ – Fassung 1.0

Stand 25.12.2026 · Auftrag Norman 25.12.2026 21:53 („Fassade“) · Entwurf Leyla (Inhalt), geprüft Emre (Form) · Grundlage DR 3.11 und 8.5 („Reklame- und Neonschilder werden am Gebäude gebaut, sind sichtbar und über Marketing-Forschung freischaltbar; bringen mehr Gäste und Ruf.“)

## 1. Was es heute gibt
Nichts. Das Haus zeigt von außen nur die Räume im Schnitt. Es gibt keine Schilder, keinen Namen am Haus und keine Marketing-Forschung (Emre, Bestandsprüfung 25.12.).

## 2. Idee in einem Satz
Man hängt Schilder ans Haus. Sie zeigen den Namen der Pension, leuchten nachts und locken mehr Laufkundschaft an. Je größer und heller das Schild, desto mehr Gäste kommen, desto teurer ist es und desto mehr Strom braucht es.

## 3. Drei Schildarten (Vorschlag)

| Schild | Freischaltung | Preis | Strom | Wirkung | Wo |
|---|---|---|---|---|---|
| Holzschild | von Anfang an | 150 € | – | +0,3 Zufallsgäste je Tag | an der Außenwand, Erdgeschoss |
| Leuchtkasten | Forschung „Werbung 1“ (Betrieb, 10 FP, 150 €) | 600 € | 0,3 kW | +0,6 Gäste je Tag, auch abends | an jeder Außenwand |
| Neon-Dachschrift | Forschung „Werbung 2“ (Betrieb, 25 FP, 400 €) | 2.000 € | 1 kW | +1,0 Gäste je Tag und Ruf +0,1 | auf dem Dach, ab 2. Stockwerk |

- **Obergrenzen:** höchstens 3 Schilder und eine Dachschrift je Haus. Alle Schilder zusammen bringen höchstens +1,5 Gäste je Tag, damit Schilder den Ausbau nicht ersetzen.
- **Ohne Strom** bleiben Leuchtkasten und Neon dunkel und wirken nur halb.
- **Verschleiß:** Schilder altern wie Räume. Ab etwa 50 % Zustand flackert die Neonschrift, einzelne Buchstaben fallen aus („PEN ION“). Der Hausmeister repariert das.

## 4. Aussehen (Emre)
- Pixelstil wie das Haus. Holzschild mit geschnitzter Schrift, Leuchtkasten mit weißem Licht, Neon in einer wählbaren Farbe (Rot, Blau, Grün, Pink).
- **Schrift = Name des Hauses** (z. B. „Pension Morgentau“), gekürzt, wenn er zu lang ist.
- Nachts leuchten sie mit einem weichen Schein auf Wand und Boden. Das passt zur Tag-und-Nacht-Darstellung.
- Lesbar auch herausgezoomt (L13): Die Dachschrift bleibt als farbiger Balken mit Schein erkennbar.

## 5. Bedienung
Baumenü, Gruppe „Außen“ → Schild wählen → an die Wand oder aufs Dach klicken. Im Infofenster stehen Farbe, Zustand, Strom und Wirkung („+0,6 Gäste/Tag“).

## 6. Später, nicht in diesem Paket
Radio- und Fernsehwerbung (DR 8.5), Fassadenverkleidung, Begrünung, PV an der Fassade.

## 7. Prüffälle (Vorschlag)
141 Schild nur mit Forschung baubar. 142 Wirkung und Obergrenze. 143 Ohne Strom halbe Wirkung. 144 Verschleiß führt zu Flackern, Reparatur stellt es wieder her. 145 Spielstand speichert Schilder.

## 8. Entscheidungen (Runde R38)
- **R38-1 Norman 25.12.2026: „Ja, so“ ✅** – drei Schildarten wie in Abschnitt 3.
- **R38-2 Norman 25.12.2026: „Automatisch der Hausname“ ✅** – nur die Neonfarbe ist wählbar.

## 9. Umsetzungsstand (25.12.2026)
Gebaut von Felix (Kern, Bedienung) und Emre (Bilder), geprüft von Leyla.
- Kern `src/Uprise.Core/Welt/Reklame.cs`, Werte `Daten/reklame.json`, Forschung `werbung1`/`werbung2` (Thema Betrieb). Wirkung über `Gaestesystem.Reklamegaeste` (Anreise), Ruf über `Bewertung.Zusatz`, Strom über den Raum (`Versorgung.Zusatzstrom`). Spielstand `schilder`.
- Godot: Baumenü-Gruppe „Außen“ (neues Icon), `Schildwerkzeug` mit grün/roter Vorschau, Farbreihe für Neon, Rechtsklick auf ein Schild (Wirkung, Zustand, Reparieren, Farbe, Abnehmen), Abriss nimmt Schilder ab. Zeichnen `BauAnsicht.Reklame.cs`: Hausname, bei Platzmangel zweizeilig; nachts Schein, alte Neonschrift flackert.
- Prüffälle 141–145 (`ReklameTests`). Probefoto `--schilder[=FARBE[,ZUSTAND]]`.

**Annahmen des Teams (🟡, bitte bestätigen):**
- F-1 ✅ (Norman 26.12.2026): „Ab 2 Stockwerken“ heißt: Die Dachschrift sitzt auf einem Raum im 1. Obergeschoss oder höher, über dem nichts mehr steht.
- F-2 ✅ (Norman 26.12.2026): Wandschilder hängen als Ausleger an den Außenwänden links und rechts (wie ein Gasthausschild) und dürfen nicht über das Grundstück ragen. Beim Startmotel geht deshalb nur die rechte Seite.
- F-3 ✅ (Norman 26.12.2026): Abnehmen bringt ein Viertel des Preises zurück. Reparieren kostet wie bei Räumen 0,5 % des Preises je Prozent.
