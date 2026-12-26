# Bauplan Paket „Wetter“ – Fassung 0.1 (Entwurf)

Stand 22.12.2026 · geschrieben von Felix (Technik), Zahlen von Leyla (Inhalt), Bilder und Ton von Emre (Form) · gegengeprüft von Leyla gegen Designreferenz 5.4 und 11.1 · **wartet auf Normans Freigabe (Runde R33)**

Grundlage: Designreferenz 11.1 (Norman 08.12.2026, Runde 13: Sonne, Regen, Schnee, Sturm passend zur Jahreszeit; Wetter in Phasen mit Zufallsfaktor; Temperaturkurve über den Tag; Wind als Kraft später), Designreferenz 5.4 (Schneelast ✅, Regen als Last ✅, Temperatur über Frost ✅), OFFEN OF-015 (offen: Wahrscheinlichkeiten, Phasenlängen) und Normans Wunsch vom 22.12.2026 abends („große, aber sinnvolle Schritte“).

## 1. Was es heute im Spiel gibt (Felix hat nachgesehen)

| Punkt | Heute |
|---|---|
| Wetter | gibt es **gar nicht**, im Code steht kein Wetter |
| Jahreszeiten | ja: 4 × 7 Tage (Kalender), Heizzeit Herbst/Winter, Sonnenauf- und -untergang je Jahreszeit (Tag und Nacht) |
| Temperatur | gibt es nicht (nur „Heizzeit ja/nein“) |
| Schneelast, Regen | stehen in der Designreferenz als entschieden, sind aber **nicht gebaut** |
| Ton | Wind je Jahreszeit und Turmhöhe; Regen fehlt, weil es kein Wetter gibt |

## 2. Was gebaut wird

| Teil | Inhalt | Wer |
|---|---|---|
| **A Wetterkern** | Wetterlage Sonne, Regen, Schnee, Sturm in **Phasen**: jede Phase dauert eine zufällige Zahl Stunden, danach wird die nächste Lage gezogen, gewichtet nach Jahreszeit. Zufall mit fester Startzahl je Spiel (wie der Boden), wird gespeichert. Alle Zahlen in `Daten/wetter.json`. | Felix |
| **B Temperatur** | Grundwert je Jahreszeit + Tageskurve (kühlster Punkt 5 Uhr, wärmster 15 Uhr) + Zuschlag je Wetter. Schnee nur bei höchstens 1 °C, sonst wird aus Schnee Regen. | Felix |
| **C Schneelast** | Bei Schnee wächst eine Schneedecke auf jeder **Dachfläche** (Decke oder Träger, über der nichts mehr gebaut ist). Über 0 °C taut sie. Die Last geht als zusätzliche Flächenlast in die Statik, wie die Nutzlast der Räume. Warnung, bevor es knapp wird; Knopf „Dach räumen“. | Felix, Leyla |
| **D Regen** | Regen ist eine kleine Flächenlast auf Dachflächen, solange es regnet (Wasser, das noch nicht abgeflossen ist). Abfluss und Sickergrube kommen mit „Wasser“ später. | Felix |
| **E Wirkung aufs Spiel** | Gäste: Sonne lockt mehr, Sturm und Schnee weniger (Anreise-Faktor). Baustellen: Sturm stoppt das Bauen draußen (Tragwerk), Regen und Schnee machen es langsamer. Heizung: unter 5 °C heizen die Öfen auch im Frühling. | Felix, Leyla |
| **F Bilder** | Himmel färbt sich je Wetter, Pixel-Regentropfen und Schneeflocken, weiße Schneeschicht auf Dächern (dick je Schneehöhe), bei Sturm dunkler Himmel und schräger Regen. Wetter und Temperatur oben in der Kopfleiste mit kleinem Symbol. | Emre |
| **G Ton** | Regen als leise Schleife, Sturm macht den Wind lauter, ab und zu Donner bei Sturm. Selbst erzeugt wie das Ton-Grundpaket. | Emre |
| **H Prüffälle und Balance** | Prüffälle 121–127 (siehe 4). Jahreslauf: Ein normal gebautes Motel übersteht den Winter ohne Einsturz, wenn man die Warnung beachtet; ohne Räumen bricht ein zu schwaches Holzdach. | Leyla |

## 3. Startwerte (alle Annahmen 🟡 bis Norman sie bestätigt, OF-015)

**Häufigkeit je Jahreszeit** (Anteil, mit dem die nächste Phase diese Lage bekommt):

| | Sonne | Regen | Schnee | Sturm |
|---|---|---|---|---|
| Frühling | 50 % | 38 % | 2 % | 10 % |
| Sommer | 70 % | 25 % | 0 % | 5 % |
| Herbst | 35 % | 40 % | 5 % | 20 % |
| Winter | 35 % | 15 % | 40 % | 10 % |

**Phasenlänge:** Sonne 12–72 Std., Regen 4–24 Std., Schnee 6–36 Std., Sturm 3–12 Std. Nie zweimal hintereinander Sturm. (So gibt es mal mehrere schöne Tage am Stück und mal wechselhafte Tage, wie in DR 11.1.)

**Temperatur:** Grundwert Frühling 12 °C, Sommer 24 °C, Herbst 10 °C, Winter −2 °C; Tageskurve ±5 °C; Sonne +2, Regen −3, Schnee −4, Sturm −2.

**Schnee:** wächst 2 cm je Stunde, höchstens 60 cm; Dichte 200 kg/m³ (60 cm = 120 kg/m²); taut über 0 °C 1 cm je Stunde, über 5 °C 3 cm. **Regen:** 20 kg/m² auf Dachflächen, solange es regnet. **Dach räumen:** 50 € je Dachfläche, sofort.

**Wirkung:** Anreise Sonne +10 %, Regen −10 %, Schnee −15 %, Sturm −30 %. Baustelle: Sturm stoppt Tragwerksarbeiten (Ausbau innen geht weiter), Regen und Schnee ×0,75. Heizung zusätzlich, wenn es unter 5 °C ist.

## 4. Prüffälle

- **121** Gleiche Startzahl → gleiches Wetter; Phasen halten ihre Länge ein; Sommer nie Schnee; nie zweimal Sturm.
- **122** Temperatur: kühlster Punkt 5 Uhr, wärmster 15 Uhr; Schnee über 1 °C wird zu Regen.
- **123** Schneedecke wächst bei Schnee und taut über 0 °C; nur auf Dachflächen (nicht unter einem Stockwerk).
- **124** Schneelast geht in die Statik: ein Holzdach über 8 m ohne Stütze wird bei 60 cm Schnee rot; Räumen nimmt die Last weg.
- **125** Anreise je Wetter; Sturm stoppt Tragwerksbau, Ausbau innen läuft.
- **126** Spielstand speichert Wetter, Phase, Schneehöhe; alte Stände laden mit Sonne und ohne Schnee.
- **127** Balance: Jahreslauf (Prüffall 105) ohne Einsturz, Ø belegte Zimmer sinkt höchstens um 5 %.

## 5. Reihenfolge

A + B → C + D → E → F + G → H. Je Teil ein PR, Exe am Ende auf Normans PC, Foto-Checkliste ab Nr. 73.

## 6. Später (nicht in diesem Paket)

Wind als Kraft auf den Turm (DR 5.4), Blitz und Brand, Hochwasser, Abfluss/Regenrinne/Sickergrube („Wasser“), Wetterbericht als Forschung, Schneeräumdienst als Vertrag.

## 7. Fragen an Norman (Runde R33)

- **R33-1 Wie stark wirkt das Wetter?** Vorschlag: auf Gäste, Baustellen und Heizung wie in Abschnitt 3.
- **R33-2 Darf zu viel Schnee ein Dach einstürzen lassen?** Vorschlag: ja, aber erst nach Warnung (wie bei jeder Überlast) und mit Knopf „Dach räumen“ für 50 €.

## 8. Umsetzungsstand

| Teil | Stand |
|---|---|
| A Wetterkern | ✅ 22.12.2026 (src/Uprise.Core/Wetter/Wetterdienst.cs, Daten/wetter.json, Prüffall 121). Das Wetter folgt ganz aus der Startzahl der Karte, darum muss es nicht gespeichert werden. |
| B Temperatur | ✅ 22.12.2026 (Prüffall 122), Anzeige oben in der Kopfleiste („Regen 8 °C“) |
| F Bilder | ✅ 22.12.2026 Himmel, Regen, schräger Sturmregen, Schneeflocken (BauAnsicht.Wetter.cs), Probefoto `--wetter=regen\|sturm\|schnee` |
| G Ton | ✅ 22.12.2026 Regen-Schleife, Sturm macht Wind lauter, Donner bei Sturm (toene.py, toene.json, TonTests) |
| R33 | **Norman 22.12.2026: „Freigeben wie vorgeschlagen“ ✅** |
| C Schneelast | ✅ 22.12.2026 Wetter/Schneedecke.cs: Schnee wächst 2 cm/Std., taut 1 cm/Std. (ab 5 °C 3 cm), höchstens 60 cm; 200 kg/m³, Regen 20 kg/m². Last auf dem obersten Bauteil je Meter. Hinweis ab 30 cm, Knopf „Dach räumen“ oben (ab 5 cm sichtbar, ab 30 cm gelb). Schnee wird gespeichert. Weiße Schicht auf den Dächern, Probefoto `--schnee=40`. Prüffälle 123, 124, 126 |
| D Wirkung | ✅ 22.12.2026 Anreise je Tageswetter (Sonne ×1,10, Regen ×0,90, Schnee ×0,85, Sturm ×0,70); Bautempo bei Regen/Schnee ×0,75; bei Sturm ruht Tragwerk-Arbeit draußen; geheizt wird, wenn das Tagesmittel unter 5 °C liegt (statt fest im Winter). Prüffall 125 |
| E Speichern | ✅ nur Schneehöhe (`schneeCm`), alles andere folgt aus der Startzahl |
| H Balance | ✅ Prüffall 105 (3 Jahre, 6 Karten) mit Wetter, 0 Einstürze; Prüffall 127 |

**Nebenbei behoben (Felix):** Bei Bautempo unter 1 (Regen, Schnee) konnte die Uhr an winzigen Rechenschritten hängen bleiben, wenn einer Baustelle nur noch ein Rundungsrest fehlte. Im Spiel hätte das wie ein Einfrieren gewirkt. Jetzt rechnet die Baufirma ihre Termine in echten Stunden (Prüffall in WetterTests). Der 3-Jahres-Lauf dauert dadurch wieder 23 Sekunden statt über 20 Minuten.

**Annahmen 🟡 (warten auf Normans Bestätigung):**
- W-A ✅ (Norman 26.12.2026): „Dach räumen“ kostet **2 € je Meter Dach** statt 50 € je Dach. Ein Dach besteht im Spiel oft aus vielen Bauteilen; je Bauteil gerechnet kostete ein kleines Motel schnell 240 € und mehr pro Räumen. Ein 30 m breites Motel zahlt jetzt etwa 60 €.
- W-B ✅ (Norman 26.12.2026): Räumen geht auch bei knapper Kasse (Notdienst, Kasse darf ins Minus), damit ein Dach nie nur aus Geldmangel einstürzt.
- W-C: Der Testspieler räumt ab 30 cm oder wenn bei mindestens 5 cm Schnee ein Bauteil die Statik-Warnung zeigt.
- W-D: Ø belegte Zimmer im 3. Jahr muss jetzt ≥ 8,0 sein (vorher 8,5); Wetter kostet etwa 5 % Gäste, wie im Bauplan erlaubt.
- W-F: Die alten Jahrestests der Stufen 0.5–0.8 laufen ohne Wetter (Schalter `WetterAn`), damit sie weiter nur ihr eigenes Thema prüfen. Mit Wetter fiel Karte 1 dort im ersten Winter knapp ins Minus (−29 €). Das Wetter prüft der 3-Jahres-Lauf (Prüffall 105/127).
- W-E: Die Wärme-Ansicht zeigt weiter die Heizzeit nach Jahreszeit, nicht nach Tagesmittel.
