# Prüfprotokoll Stufe 0.7 – Leben im Haus

**Datum:** 11.12.2026 · **Rolle:** Leyla (Balance, Prüffälle) · **Gegengesehen:** Felix (Technik), Emre (Bild)
**Geprüfter Stand:** Bauplan 0.7 (Fassung 1.0, Annahmen M1–M10), PR 51–56 und dieser Stand
**Status:** 🟡 Maschinenprüfung bestanden; offen ist Normans Test von Hand

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Die Gäste leben jetzt im Haus. Sie kommen vom linken Rand, stellen sich an der Rezeption an, gehen über Gang und Treppe auf ihr Zimmer und morgens ins Bad, mittags und abends zum Imbiss. Wo viele gleichzeitig wollen, entsteht eine Schlange; wer länger als 15 Minuten wartet, bekommt eine kleine Denkwolke „…“, und wer zu lange warten müsste, gibt auf. Belegte Zimmer haben einen roten Türhänger und abends warmes Licht. Die Nähe zu Imbiss und Bad zählt jetzt als **Weglänge** (deine Entscheidung R16-1): In der neuen Ansicht **„Nähe Imbiss“** bzw. **„Nähe Bad“** (Taste Q) siehst du jedes Zimmer grün, gelb, rot oder grau. Klickst du einen Imbiss oder ein Bad an, zählt nur dieser, und eine gestrichelte Linie zeigt den weitesten Weg.

Alle automatischen Prüfungen sind grün. Deine alten Spielstände aus 0.6 laden ohne Fehler.

---

## 2. Automatische Prüfungen

| Prüfung | Ergebnis |
|---|---|
| Kern-Tests (`dotnet test`) | ✅ 410 von 410 bestanden (vor 0.7: 369) |
| Eingabeprobe im Spiel (`pruefen.cmd`) | ✅ „PRUEFUNG OK“ |
| Prüffälle 76–79 Wegenetz | ✅ Weglänge über Gang und Treppe, nähere Treppe kürzt, Lücke trennt, Treppe ins Leere führt nirgends hin |
| Prüffall 80 Nähe | ✅ Imbiss erreicht Zimmer nach Weglänge, breiter reicht weiter |
| Prüffall 81 Plätze | ✅ 3 Plätze, 6 Gäste: 3 warten 20 min |
| Prüffall 82 Rezeption | ✅ Schlange 0/5/10 min; wer zu lange warten müsste, zieht weiter |
| Prüffall 83 Geduld | ✅ Rucksacktourist wartet 50 min, Standardgast gibt auf |
| Prüffall 84 Spielstände 0.6 laden | ✅ „Hotel zur wilden Heidi“ und dein Sandkasten: Gäste im Zimmer, Erdgeschoss erreichbar, ein ganzer Tag mit Gängen läuft ohne Fehler |
| Prüffall 85 Jahrestest | ✅ siehe Abschnitt 3 |
| Teil E Bilder | ✅ Fensterlicht 19–6 Uhr, ab 23 Uhr schläft die Hälfte (ohne Flackern), Seufzer ab 15 min, „+N“ ab 7 Wartenden |
| Teil F Ansicht Nähe | ✅ Farben nach 66 % / 33 %, grau außer Reichweite, Weglinie |

## 3. Jahrestest (Prüffall 85, Leyla)

Der „ordentliche Spieler“ aus den Stufen 0.5/0.6 spielt das erste Jahr, sechs verschiedene Startzahlen. Vergleich: dieselbe Spielweise ohne Nähe-Bonus und ohne Warteabzug („wie 0.6“).

| Start | Zimmer | Kasse | Ruf Ø (wie 0.6) |
|---|---|---|---|
| 1 | 8 | 513 € | 2,28 (2,28) |
| 2 | 9 | 345 € | 2,31 (2,30) |
| 3 | 9 | 813 € | 2,34 (2,33) |
| 4 | 9 | 302 € | 2,35 (2,34) |
| 5 | 9 | 615 € | 2,33 (2,33) |
| 6 | 9 | 266 € | 2,33 (2,32) |

Ergebnis: immer im Plus, mindestens 8 Zimmer, Ruf gleich oder etwas besser als vorher. Kein Gast hat aufgegeben; die längste Schlange am Bad war 1 Gast.

**Wartezeit am Imbiss:** Dieser Spieler baut im ersten Jahr keinen Imbiss. Deshalb gibt es einen zweiten Lauf, in dem er einen 4-m-Imbiss mit einer Kraft bekommt, sobald das Erdgeschoss steht (nur zum Messen, ohne Strom-/Wasserprüfung). Ergebnis: 53–65 Mahlzeiten im Jahr, **Ø Wartezeit 0 Minuten** (Ziel unter 15), Ruf Ø 2,50–2,56. Ein kleines Haus mit 4 Imbissplätzen hat also noch keine Schlange; spürbar wird es erst bei vielen Zimmern (ab etwa 12 Gästen, die zur selben Stoßzeit essen).

## 4. Sichtprüfung (Emre)

| Foto | Was zu sehen ist |
|---|---|
| [01 Morgens](Pruefprotokoll_Stufe_0_7/01_Morgens_Gast_im_Bad_Tuerhaenger.png) | 8:15 Uhr: ein Gast steht im Bad oben, rote Türhänger an allen belegten Zimmern, kein Licht |
| [02 Abends](Pruefprotokoll_Stufe_0_7/02_Abends_Fensterlicht.png) | 20:30 Uhr: belegte Zimmer leuchten warm |
| [03 Nähe Bad](Pruefprotokoll_Stufe_0_7/03_Ansicht_Naehe_Bad_mit_Weglinie.png) | Bad gewählt: nah grün, mittel gelb, weit rot, oben grau (außer Reichweite dieses Bads), Weglinie zum weitesten Zimmer |

Hinweis Emre: Das Querschnittsbild hat nicht in jedem Zimmer ein festes Fenster, darum ist das „Fensterlicht“ ein warmer Schein über dem ganzen Zimmer (Annahme M10).

## 5. Offen

| Nr. | Punkt | Status |
|---|---|---|
| 1 | Normans Test von Hand (laufende Gäste, Schlangen, Ansicht Nähe, Gefühl für Abstände) | 🔴 |
| 2 | Imbiss-Schlangen bei großen Häusern: erst mit mehr Zimmern messbar, Werte ggf. nach Normans Test anpassen | 🟡 |
