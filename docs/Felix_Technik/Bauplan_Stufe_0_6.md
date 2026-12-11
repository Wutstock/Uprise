# Bauplan Stufe 0.6 – Betrieb und Komfort

**Fassung:** 1.0 · **Datum:** 11.12.2026 · **Rollen:** Leyla (Spielregeln, Zahlen), Felix (Programmteile) · **Prüfung:** Emre (Verständlichkeit, Bedienung) ✅ und Felix (Technik) ✅, siehe Abschnitte 14 und 15
**Status:** ✅ freigegeben (Norman 11.12.2026: „1 und 2. So Freigegeben“ – F3 und F4). Früher: 🟡 Entwurf. Runde 1 beantwortet (Norman 11.12.2026: „1. Gleich alles 2. Vorschlag von selbst“): 0.6 wird **nicht** geteilt, Betrieb und Komfort kommen zusammen; Müllabfuhr kommt von selbst. Runde 2 beantwortet (Abschnitt 13).
**Grundlage:** Designreferenz v0.30 (3.6 Fenster und Tageslicht; 7.4 Bedürfnisse; 7.5 Lärm und Wärme als Mischform; 7.7 Raumklima „stickig“; 1.6 Ruf; 3.3 „Reichweite von Imbiss“ R12-1; 4.6 Müll mit Abstellraum T-62/R11; 7.x Reinigung; 8.4 „erst extern, dann eigen“; 9 Personal mit Stimmung R10/A-P1; Fahrplan 0.6), `kosten.json` (Reinigung extern 3 € je belegter Nacht, 3 € je Gemeinschaftsraum und Tag), `personal.json` (Stimmung A-P1), `docs/Code-Richtlinie.md`.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Im Fahrplan heißt 0.6 „Komfort“ (Lärm, Wärme, Tageslicht, Wohlfühl-Bedürfnisse, Ruf). Seitdem sind beim Testen drei Dinge dazugekommen, die du für 0.6 vorgemerkt hast: **eigene Reinigung mit Müll**, **Imbiss wirkt nur in der Nähe** und **die Stimmung des Personals wirkt**. Du hast entschieden (11.12.2026): **alles zusammen in 0.6**. Darum hat dieser Plan zwei Hälften, **Betrieb** (Abschnitte 4–8) und **Komfort** (Abschnitte 8a–8e). Gebaut wird in Teilen, nach jedem Teil ist das Spiel spielbar.

**Betrieb – was sich ändert:**

- **Räume werden schmutzig.** Jede belegte Nacht macht ein Zimmer etwas schmutziger, Bad und Imbiss jeden Tag. Schmutz kostet Zufriedenheit. Bisher hat eine Firma unsichtbar geputzt. Diese **Reinigungsfirma** gibt es weiter, aber jetzt siehst du, was sie kostet und wie sauber es ist.
- **Eigene Reinigungskräfte:** Nach einer kleinen Forschung („Hauswirtschaft 1“) kannst du eigene Kräfte einstellen. Ab etwa 6 belegten Zimmern sind sie günstiger als die Firma.
- **Müll:** Beim Putzen fällt Müll an. Die Reinigung trägt ihn in den **Abstellraum** (Sammelstelle, wie von dir festgelegt). Die **Müllabfuhr** holt ihn regelmäßig gegen Geld ab. Ist der Abstellraum voll, stinkt es: Nachbarräume verlieren Zufriedenheit. Ohne Abstellraum bleibt der Müll in den Räumen liegen.
- **Imbiss in der Nähe:** Ein Imbiss versorgt nur noch Zimmer auf seinem Stockwerk und ein Stockwerk darüber und darunter, und nur bis 12 m links und rechts. Wer weiter weg wohnt, braucht einen zweiten Imbiss. Den Bereich siehst du wie beim Bad (Wirkbereich).
- **Stimmung wirkt:** Eine überlastete Kraft arbeitet langsamer und schlechter. Bleibt sie eine Woche überlastet, kündigt sie (mit Warnung drei Tage vorher). Entspannte Kräfte arbeiten normal.

**Komfort – was sich ändert:**

- **Lärm:** Imbiss, Rezeption, Treppe, Baustellen und die Straße machen Lärm. Er geht durch Wände und Decken, Holz lässt mehr durch als Mauerwerk. Gäste im Zimmer daneben schlafen schlechter („Ruhe“). Rucksacktouristen stört das kaum, Standardgäste schon.
- **Wärme wandert:** Im Herbst und Winter kühlt ein Zimmer über Außenwände und Fenster aus und bekommt Wärme von beheizten Nachbarn. Zimmer am Rand brauchen mehr Holz, Zimmer in der Mitte weniger. Ein unbeheizter Raum daneben macht das Zimmer kühler.
- **Tageslicht:** Zimmer mit Fenster sind beliebter. Innen liegende Räume ohne Fenster werden **stickig** (Lichtschacht zählt als Fenster, kommt mit der Forschung).
- **Gesundheit** zählt jetzt: Sauberkeit, kein Gestank, nicht stickig.
- **Ruf zieht Gäste an:** Ein guter Ruf bringt mehr Gäste und eine höhere Zahlungsbereitschaft, ein schlechter weniger.
- **Ansichten „Lärm“ und „Wärme“** (T halten) zeigen das grob in Farben.

**Noch nicht dabei:** Müllraum, Müllschlucker, Recycling (Forschung später), feste Bewohner, die ihren Müll selbst tragen (kommen mit den Bewohnern), Gehaltsverhandlung und Überstunden.

---

## 2. Was du in Stufe 0.6 tun kannst

| # | Du kannst … | Wie |
|---|---|---|
| 1 | sehen, wie sauber ein Raum ist | Infofenster → neue Zeile **Sauberkeit** (in %); Ansicht **Zustand** zeigt Schmutz als braune Flecken |
| 2 | die Reinigungsfirma an- oder abbestellen | Verwaltung → **Dienstleister** → Reinigungsfirma (Kosten je Tag stehen dabei) |
| 3 | eigene Reinigungskräfte einstellen | erst Forschung **Hauswirtschaft 1**, dann Verwaltung → Personal → Bewerber „Reinigung“ |
| 4 | sehen, wie voll die Sammelstelle ist | Abstellraum anklicken: „Müll 14 von 20 Säcken“; Säcke sind im Raum zu sehen |
| 5 | den Rhythmus der Müllabfuhr wählen | Verwaltung → Dienstleister → Müllabfuhr: täglich, alle 2 Tage (Standard), alle 3 Tage; sie kommt von selbst (Norman F2) |
| 6 | sehen, wohin ein Imbiss reicht | Imbiss anklicken: Wirkbereich wird hell, Zimmer außerhalb gedimmt |
| 7 | sehen, wie es dem Personal geht | Personalakte: Stimmung mit Tagen („überlastet seit 2 Tagen“); Warnung ⚠ bei Kündigungsgefahr |
| 8 | sehen, wo es laut oder kalt ist | Ansichten **Lärm** und **Wärme** (T halten); Infofenster nennt den Grund |

---

## 3. Reihenfolge der Arbeit

| Teil | Inhalt | Spielbar danach |
|---|---|---|
| **A Sauberkeit** | Sauberkeit je Raum, Verschmutzung, Reinigungsfirma als Dienstleister mit sichtbaren Kosten, Wirkung auf Zufriedenheit | Schmutz ist sichtbar und kostet Zufriedenheit |
| **B Eigene Reinigung** | Rolle „Reinigung“, Forschung Hauswirtschaft 1, Arbeit je Kraft, Firma deckt nur den Rest | eigene Kräfte lohnen sich ab etwa 6 Zimmern |
| **C Müll** | Müll aus der Reinigung, Abstellraum als Sammelstelle, Müllabfuhr, Gestank bei voller Sammelstelle, Müll grün in der Versorgungsansicht | Abstellraum hat eine echte Aufgabe |
| **D Imbiss-Reichweite** | Wirkbereich nach Stockwerken und Breite, Zufriedenheit „Soziales“ nur im Bereich | große Häuser brauchen mehrere Imbisse |
| **E Stimmung wirkt** | Überlastung bremst die Arbeit, Kündigung nach 7 Tagen mit Warnung, Akte zeigt Tage | Personal braucht Pflege |
| **Grafik** (Emre) | Schmutzflecken je Raum, Müllsäcke im Abstellraum, Reinigungskraft als Figur mit Wagen (laufend), Müllwagen am Haus, Gesicht der Kraft je Stimmung | Stufe 0.6 in Pixelgrafik |
| **G Lärm** | Lärmquellen, Ausbreitung durch Wände und Decken je Material, Bedürfnis „Ruhe“, Ansicht „Lärm“ | ruhige Zimmer sind mehr wert |
| **H Wärme** | Wärme je Raum aus Ofen, Nachbarn, Außenwand, Fenster und Jahreszeit; Holzbedarf danach; Ansicht „Wärme“ | Lage im Haus zählt im Winter |
| **I Tageslicht und Raumklima** | Fenster an der Außenwand, „stickig“ ohne Fenster, Bedürfnis „Gesundheit“ aus Sauberkeit, Gestank, Luft | Grundriss zählt |
| **J Ruf** | Ruf wirkt auf Anreise und Zahlungsbereitschaft | gute Arbeit zahlt sich aus |
| **F Balance und Spielstand** | 0.5-Spielstand laden (alles sauber, Sammelstelle leer), Jahrestest „ordentlicher Spieler“ (Leyla) | Abnahme |

Jeder Teil endet mit grünem `pruefen.cmd`, Pull Request nach `main` und Eintrag im Prüfprotokoll 0.6.

---

## 4. Sauberkeit (DR 7.x „Reinigung“, 8.4)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Sauberkeit je Raum | 0–100 %, Start 100 % |
| Verschmutzung Zimmer | −20 % je belegter Nacht |
| Verschmutzung Gemeinschaftsbad, Imbiss | −10 % je Tag + −2 % je Gast, der ihn nutzt |
| Rezeption, Flur, Treppe | −5 % je Tag |
| Wirkung | unter 60 %: Komfort im Zimmer −15 Punkte, unter 30 %: −30 Punkte und Meldung „schmutzig“ in der Gästebewertung |
| Reinigung | macht einen Raum wieder 100 %; Zimmer nach jeder Abreise zuerst |

**Reinigungsfirma (extern, wie bisher):** putzt jeden Morgen alles, was sie bezahlt bekommt. Kosten wie heute (3 € je belegter Nacht, 3 € je Gemeinschaftsraum und Tag), aber jetzt als eigener Posten „Reinigungsfirma“ in der GuV. Abbestellen geht; dann putzt nur noch eigenes Personal.

---

## 5. Eigene Reinigung (DR 8.4, 9)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Forschung „Hauswirtschaft 1“ | 10 FP, 100 € |
| Rolle „Reinigung“ | Grundlohn 18 € je Tag, Bewerber wie bei anderen Rollen |
| Arbeit je Kraft | 8 Reinigungen am Tag (Zimmer = 1, Gemeinschaftsraum = 1, Rezeption/Flur zusammen = 1); Stufe und Eigenschaften wirken wie beim Hausmeister |
| Braucht | einen Abstellraum (Putzmittel und Müll); ohne Abstellraum arbeitet sie nur halb so schnell |
| Zusammenspiel mit der Firma | eigene Kräfte putzen zuerst (Zimmer nach Abreise, dann Gemeinschaftsräume, dann der Rest); die Firma putzt und berechnet nur, was übrig bleibt |
| Lohnt sich ab | etwa 6 belegten Zimmern (Firma ≈ 24 € + 6 € gegen 18 € Lohn) |

---

## 6. Müll (DR 4.6; T-62, R11)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Müll entsteht | beim Putzen: Zimmer 1 Sack je Reinigung, Imbiss 2 Säcke je Tag, Bad 0,5 Sack je Tag |
| Wer trägt | die Reinigung (Firma oder eigene Kraft) bringt ihn zur **Sammelstelle = Abstellraum** (bis ein Müllraum erforscht ist, R11) |
| Platz | 8 Säcke je Meter Abstellraum; im Herbst und Winter die Hälfte, weil dort auch das Holz liegt (R11: Holzlager und Sammelstelle zugleich) |
| Müllabfuhr | kommt morgens im gewählten Rhythmus (Standard alle 2 Tage, F2), holt alles: 5 € Anfahrt + 0,50 € je Sack |
| Voll | überzählige Säcke stehen im Raum daneben; Räume im Umkreis (gleiches Stockwerk ±1, 6 m) verlieren 10 Punkte Zufriedenheit („Gestank“), Meldung ⚠ |
| Ohne Abstellraum | Müll bleibt im geputzten Raum: Sauberkeit dort höchstens 70 % |
| Versorgungsansicht | Müll grün (DR 4.6): Füllstand-Punkt am Abstellraum wie bei Strom und Wasser |
| Später | Müllraum, Müllschlucker, Recycling (Forschung), Bewohner tragen selbst (DR 4.6) |

---

## 7. Imbiss-Reichweite (DR 3.3, R12-1)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Stockwerke | eigenes Stockwerk ±1 |
| Breite | 12 m links und rechts, gemessen von den Raumkanten des Imbiss |
| Wirkung | nur Zimmer im Bereich bekommen „Soziales mit Imbiss“ (75 statt 35) und Imbiss-Umsatz |
| Mehrere Imbisse | ein Zimmer zählt zum nächsten offenen Imbiss; jeder Imbiss braucht eine Imbisskraft |
| Anzeige | Wirkbereich wie beim Bad (T-75): Imbiss anklicken, Bereich hell, Rest gedimmt |

Im Startmotel ändert sich dadurch nichts (alle Zimmer liegen im Bereich).

---

## 8. Personal-Stimmung wirkt (DR 9; R10, A-P1)

| Stimmung (wie heute, A-P1) | Wirkung (Vorschlag Leyla) |
|---|---|
| entspannt (bis 70 % Arbeit) | normal |
| ausgelastet (bis 100 %) | normal |
| überlastet (über 100 %) | Tempo und Qualität −20 % (Rezeption: weniger Check-ins je Stunde, Imbiss: weniger Umsatz, Hausmeister und Reinigung: schaffen weniger) |
| 4 Tage überlastet am Stück | Warnung ⚠ „Doris ist überlastet und denkt an Kündigung“ |
| 7 Tage überlastet am Stück | Kündigung (Meldung); ein entspannter Tag setzt den Zähler zurück |
| Personalakte | „überlastet seit 3 Tagen“, Gesicht schaut müde (Emre) |

Die Arbeit je Kraft kommt aus `personal.json` („stimmung“), neu mit „reinigung“: 8.

---

## 8a. Lärm (DR 7.4 „Ruhe“, 7.5)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Lärmquellen (Lautstärke 0–100) | Imbiss 60 (6–22 Uhr), Rezeption 30, Treppe 25, Gemeinschaftsbad 20, Baustelle 70 (solange gebaut wird), Straße im Erdgeschoss 30, Rucksackgast im Zimmer 15 (abends) |
| Ausbreitung | je Wand oder Decke wird es leiser: Holz −15, Mauerwerk −30, Stahl −20, Stahlbeton −35; dazu −5 je Meter Abstand im selben Stockwerk |
| Ruhe im Zimmer | 100 − lautester ankommender Lärm (mindestens 0); fließt mit dem Gewicht der Gästeklasse ein (Rucksack 5, Standard 20, schon in `gaeste.json`) |
| Nachts | zählt doppelt (22–6 Uhr), weil Gäste schlafen wollen |
| Später | Dämmung, Lärmschutzfenster, Sensoren und Personal, das misst (DR 7.5) |

## 8b. Wärme mit Ausbreitung (DR 7.5; 4.8)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Wann | nur Herbst und Winter (Wärme-Pflicht wie bisher, nur Gästezimmer) |
| Wärme je Zimmer | Ofen an = warm; jede Außenwand −1 Stufe, jedes Fenster −0,5, beheizter Nachbar +0,5, unbeheizter Nachbar −0,5; Stufen: warm / kühl / kalt |
| Folgen | warm = Pflicht erfüllt; kühl = Pflicht erfüllt, aber Komfort −10; kalt = wie heute „ohne Wärme“ |
| Holz | Außenzimmer brauchen +50 % Holz je Außenwand, Innenzimmer −25 % (Ofen muss weniger heizen) |
| Material | Mauerwerk und Stahlbeton halten Wärme besser: Außenwand dort nur −0,5 Stufe |
| Ansicht | „Wärme“: blau kalt, weiß kühl, orange warm |

## 8c. Tageslicht und Raumklima (DR 3.6, 7.7)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Fenster | ein Zimmer an einer Außenwand hat ein Fenster (wie heute im Bild); Komfort +10 |
| Ohne Fenster | innen liegend = „stickig“: Gesundheit −20; Komfort-Zimmer brauchen weiter ein Fenster (Mindestregel aus 3.3) |
| Lichtschacht, Oberlicht | zählen als Fenster (Runde 19), kommen mit einer Forschung (Stufe 0.7) |
| Schimmel | Mini-Ereignis aus DR 7.7 kommt erst mit Lüftung (später) |

## 8d. Gesundheit und erste Wohlfühl-Bedürfnisse (DR 7.4)

| Bedürfnis | Ab 0.6 berechnet aus | Bisher |
|---|---|---|
| Ruhe | Lärm (8a) | fest 50 |
| Gesundheit | Sauberkeit (4), Gestank (6), stickig (8c): Start 80, Abzüge daraus | fest 50 |
| Komfort | wie bisher + Fenster (+10), kühl (−10), Sauberkeit (4) | Zimmerstufe, Größe, Zustand |
| Internet, Freizeit | bleiben neutral 50, bis es Räume dafür gibt (0.7) | fest 50 |

Der Reiter „Zufriedenheit“ (T-47) zeigt Ruhe und Gesundheit dann nicht mehr grau, sondern mit ✔/✘ und Tipp („Imbiss nebenan ist laut“).

## 8e. Ruf wirkt auf die Gäste (DR 1.6)

| Regel | Wert (Vorschlag Leyla) |
|---|---|
| Anreise | wie heute nach Bewertung, neu zusätzlich Ruf: je halber Stern über 2,5 +5 % Gäste, darunter −5 % |
| Zahlungsbereitschaft | je Stern Ruf über 3 +5 % (höhere Preise werden eher angenommen) |
| Anzeige | Kopfleiste ★ wie bisher; Tooltip nennt „Ruf bringt +10 % Gäste“ |

---

## 9. Ansicht und Bedienung (Emre)

- Infofenster Raum: Zeile **Sauberkeit**; Abstellraum: **Müll x von y Säcken**, nächste Abfuhr.
- Verwaltung → Dienstleister: **Reinigungsfirma** (an/aus, Kosten gestern) und **Müllabfuhr** (Rhythmus, Kosten).
- Verwaltung → Grafiken: Kuchen „Wofür das Geld weggeht“ bekommt die Posten Reinigungsfirma und Müllabfuhr.
- Meldungen: „Sammelstelle voll“ ⚠, „Zimmer 3 ist schmutzig“ ℹ, Kündigungswarnung ⚠, Kündigung ℹ.
- Tipp-Kärtchen beim ersten Schmutz und beim ersten vollen Abstellraum.
- Neue Ansichten **Lärm** und **Wärme** in der Auswahl (T halten), grob in drei Farben; genaue Zahlen im Infofenster (Frage F3).
- Infofenster Zimmer: „Ruhe 60 – Imbiss nebenan“, „Wärme: kühl (2 Außenwände)“, „Fenster ✔“.

---

## 10. Spielstand

Lärm, Wärme und Tageslicht werden aus dem Bau neu berechnet und nicht gespeichert. Neu gespeichert: Sauberkeit je Raum, Müll in der Sammelstelle, Rhythmus und nächster Tag der Müllabfuhr, Firma an/aus, Überlastungstage je Kraft. Ein 0.5-Spielstand lädt mit allen Räumen 100 % sauber, leerer Sammelstelle, Firma an und 0 Überlastungstagen.

---

## 11. Datendateien und Programmteile (Felix)

| Was | Wo | Aufgabe |
|---|---|---|
| `betrieb.json` (neu) | `src/Uprise.Core/Daten/` | alle Werte aus 4–8 (Verschmutzung, Arbeit, Müll, Abfuhr, Reichweite, Überlastung) |
| `Betrieb/Sauberkeit` | Kern | Sauberkeit je Raum, Verschmutzen am Tagesende, Wirkung auf Komfort |
| `Betrieb/Reinigungsplan` | Kern | wer welchen Raum putzt (eigene Kräfte zuerst, Rest Firma), Kosten, Müll daraus |
| `Betrieb/Muellsammelstelle` | Kern | Säcke, Platz je Jahreszeit, Abfuhr, Gestank-Bereich |
| `Gaeste/Reichweite` | Kern | Wirkbereich je Raumart (Bad wie bisher, Imbiss neu) |
| `Belegschaft/Stimmungsfolgen` | Kern | Faktor je Stimmung, Zähler, Warnung, Kündigung |
| `komfort.json` (neu) | `src/Uprise.Core/Daten/` | Lärmquellen, Dämpfung je Material, Wärmestufen, Fensterbonus, Ruf-Wirkung |
| `Komfort/Laermkarte` | Kern | Lärm je Raum aus Quellen und Bauteilen dazwischen, neu bei jeder Bauänderung |
| `Komfort/Waermekarte` | Kern | Wärmestufe je Zimmer aus Ofen, Nachbarn, Außenwänden, Fenstern, Material |
| `Komfort/Raumklima` | Kern | Fenster ja/nein, stickig |
| `Gaeste/Zufriedenheit` | Kern | Ruhe und Gesundheit aus den Karten statt fest 50 |
| `Gaeste/Anreise` | Kern | Ruf-Faktor |
| Ansichten Lärm, Wärme | Godot | Farbflächen wie die Zustand-Ansicht |
| `Spielwelt` | Kern | ruft die neuen Teile im Tagesabschluss in fester Reihenfolge auf: Verschmutzen → Putzen → Müll tragen → Abfuhr → Stimmung |
| Infofenster, Dienstleisterseite, Personalakte | Godot | nur Anzeige |

Alle Regeln als Klassen mit einer Aufgabe, Werte in Dateien, Abhängigkeiten über den Konstruktor (Code-Richtlinie).

---

## 12. Prüffälle (automatische Tests im Kern)

| Nr. | Fall | Erwartung |
|---|---|---|
| 61 | Zimmer 3 Nächte belegt, keine Reinigung | Sauberkeit 40 %, Komfort −15 |
| 62 | Firma an, 10 Zimmer belegt | alles 100 %, Kosten 30 € + Gemeinschaftsräume |
| 63 | 1 eigene Kraft, 10 Zimmer | 8 putzt sie, 2 die Firma; Firma berechnet nur 2 |
| 64 | Abstellraum 2 m, Herbst | Platz 8 Säcke; 9. Sack → Gestank im Umkreis, Meldung |
| 65 | Abfuhr alle 2 Tage | Kosten 5 € + 0,50 € je Sack, Sammelstelle danach leer |
| 66 | Imbiss in Stockwerk 0 bei x = 0–4, Zimmer in Stockwerk 2 und bei x = 20 | beide außerhalb, Soziales 35 |
| 67 | Rezeptionskraft 7 Tage überlastet | Warnung an Tag 4, Kündigung an Tag 7; ein entspannter Tag dazwischen setzt zurück |
| 68 | 0.5-Spielstand laden | alles sauber, keine Fehler |
| 70 | Zimmer neben Imbiss, Holzwand, 14 Uhr / 23 Uhr | Ruhe 55 / 100 (Imbiss nachts zu) |
| 70b | Zimmer neben Rucksackgast, Holzwand, 23 Uhr | Lärm 15 − 15 = 0, doppelt gezählt 0 → Ruhe 100; ohne Wand 15 × 2 = 30 → Ruhe 70 |
| 71 | gleiche Lage, Mauerwerkwand | Ruhe 70 |
| 72 | Eckzimmer mit 2 Außenwänden und Fenster, Winter, Ofen an | kühl, Holz +100 % |
| 73 | Innenzimmer zwischen zwei beheizten Zimmern | warm, Holz −25 % |
| 74 | innen liegender Raum ohne Fenster | stickig, Gesundheit −20 |
| 75 | Ruf 4 statt 2,5 | +15 % Gäste, Zahlungsbereitschaft +5 % |
| 69 | Jahrestest (Leyla) | ordentlicher Spieler bleibt im Plus, mindestens 8 Zimmer, Sauberkeit im Mittel über 70 %, Zufriedenheit nicht schlechter als in 0.5 bei gleicher Spielweise |

---

## 13. Fragen an Norman

**Runde 1 ✅** (beantwortet 11.12.2026: „1. Gleich alles 2. Vorschlag von selbst“)

| Nr. | Frage | Entscheidung |
|---|---|---|
| F1 ✅ | 0.6 teilen in Betrieb und Komfort? | **Nein, alles zusammen in 0.6** |
| F2 ✅ | Müllabfuhr fest oder auf Abruf? | **Von selbst** im festen Rhythmus, Standard alle 2 Tage, einstellbar unter Dienstleister |

**Runde 2 ✅** (beantwortet 11.12.2026: „1 und 2. So Freigegeben“, beide Vorschläge gelten)

| Nr. | Frage | Vorschlag |
|---|---|---|
| F3 ✅ | **Wie genau siehst du Lärm und Wärme?** Die Designreferenz sagt: Wie genau man die Werte sieht, steigt mit Forschung und Sensoren. | **Ab 0.6 grob in drei Farben** (ruhig/mittel/laut, kalt/kühl/warm) und im Infofenster ein Satz mit Grund („Imbiss nebenan“). **Genaue Zahlen** kommen mit einer kleinen Forschung „Messtechnik 1“ |
| F4 ✅ | **Plan freigeben?** Mit den Werten in 4–8e und den Annahmen B1–B10. | **Ja.** Die Werte stimmt Leyla nach dem Jahrestest ab, du kannst nach deinem Test alles ändern |

## 14. Prüfung Emre (Verständlichkeit, Bedienung) ✅ 11.12.2026

| Nr. | Befund | Eingearbeitet |
|---|---|---|
| E1 | „Sauberkeit“ statt „Hygiene“, für Laien klarer | ✅ überall „Sauberkeit“ |
| E2 | Müll-Füllstand braucht keine eigene Ansicht, der Füllstand-Punkt aus T-93 passt (grün) | ✅ Abschnitt 6 |
| E3 | Kündigung ohne Vorwarnung wäre unfair; Warnung mit Namen und Gesicht in der Akte | ✅ Abschnitt 8 |
| E4 | Imbiss-Bereich genauso zeigen wie beim Bad, nichts Neues lernen | ✅ Abschnitt 7 |
| E5 | Lärm/Wärme nicht als Zahlenwüste: drei Farben und ein Satz mit Grund reichen am Anfang (L13) | ✅ Abschnitt 9, Frage F3 |
| E6 | „kühl“ als Zwischenstufe, sonst springt ein Zimmer ohne Vorwarnung von warm auf kalt | ✅ 8b |
| E7 | Grauer Text im Reiter Zufriedenheit für Ruhe/Gesundheit muss weg, sobald sie zählen | ✅ 8d |

## 15. Prüfung Felix (Technik) ✅ 11.12.2026

| Nr. | Befund | Eingearbeitet |
|---|---|---|
| F-T1 | Reihenfolge im Tagesabschluss festlegen, sonst rechnen Tests je nach Aufruf anders | ✅ Abschnitt 11 |
| F-T2 | Wirkbereich (T-75) gibt es schon für das Bad; Imbiss als zweite Regel in dieselbe Klasse statt eigener Logik | ✅ `Gaeste/Reichweite` |
| F-T3 | Die bisherigen Kosten „Reinigung“ in `kosten.json` wandern nach `betrieb.json`; Balancetests 0.4/0.5 müssen gleich bleiben, solange die Firma an ist | ✅ Prüffall 62, Teil F |
| F-T4 | Holz liegt bisher nicht als Vorrat; „halber Platz im Herbst/Winter“ ist eine einfache Regel, kein Lager | ✅ Abschnitt 6, Annahme B3 |
| F-T5 | Lärm- und Wärmekarte nur bei Bauänderung neu rechnen (nicht jeden Takt), sonst wird es bei großen Türmen langsam; Lärm nach Tageszeit nur als Faktor | ✅ Abschnitt 11, 8a |
| F-T6 | Die Statik kennt schon Bauteile je Raumgrenze; die Karten lesen daraus Material und Lage, keine zweite Bauteil-Suche | ✅ Abschnitt 11 |
| F-T7 | Balancetests 0.4/0.5 laufen mit „Komfort aus“, damit alte Fälle gleich bleiben; der Jahrestest 0.6 prüft das Zusammenspiel | ✅ Prüffall 69 |

---

## 16. Annahmen des Teams (Norman kann widersprechen)

| Nr. | Annahme |
|---|---|
| B1 | Die Reinigungsfirma bleibt immer buchbar, auch mit eigenen Kräften (deckt den Rest) |
| B2 | Eine eigene Reinigungskraft putzt im ganzen Haus, Wege und Treppen kosten in 0.6 noch keine Zeit |
| B3 | Holz im Abstellraum belegt im Herbst und Winter pauschal die Hälfte des Platzes; ein echtes Holzlager mit Vorrat kommt später |
| B4 | Gestank wirkt über das Bedürfnis „Gesundheit“ (8d), zusätzlich zum Abzug in 6 |
| B5 | Kündigung betrifft nur Überlastung; Gehalt und Behandlung kommen mit der Personal-Erweiterung später (DR 9) |
| B6 | Die neue Rolle „Reinigung“ bekommt ein Porträt und eine Figur mit Putzwagen (Emre, im Stil von 11.12.2026) |
| B7 | Lärm und Wärme werden einfach gerechnet: über Nachbarräume und die Bauteile dazwischen, nicht als echte Schall- oder Wärmerechnung (DR 7.5 „einfache physikalische Form“) |
| B8 | Ein Zimmer an einer Außenwand hat automatisch ein Fenster; eigene Fenster setzen kommt mit dem Ausbau-Modus (0.7) |
| B9 | Kühlung im Sommer (DR 7.4) kommt erst mit der Klima-Forschung später; im Sommer zählt Wärme in 0.6 nicht |
| B10 | Internet und Freizeit bleiben neutral, bis es Räume dafür gibt |
| B12 | „Am Stück“: jeder Tag ohne Überlastung (auch „ausgelastet“) setzt den Zähler zurück (Teil E, 11.12.2026) |
| B13 | Hausmeister: 16 Räume je Kraft statt 8 (A-P1 war nur Anzeige). Mit 8 wäre der Hausmeister schon beim ersten Ausbau überlastet und kündigte nach einer Woche; das hätte die Balance aus 0.4/0.5 gekippt (Teil E, Leyla/Felix 11.12.2026) |
| B14 | Straßenlärm nur tagsüber (6–22 Uhr); sonst wären alle Zimmer im Erdgeschoss nachts „laut“ (Teil G) |
| B15 | „Messtechnik 1“: 10 Forschungspunkte, 100 € (Teil G) |
| B16 | Für die Zufriedenheit zählt der lauteste Moment des Tages (stündlich gerechnet, nachts doppelt) (Teil G) |
| B17 | Wärme geht in 0.6 nur seitlich (Nachbarn links/rechts und Außenwände); Decken und Böden zählen noch nicht. Ofen aus = kalt, auch zwischen beheizten Nachbarn (Teil H) |
| B18 | Die Balancetests 0.4/0.5 laufen mit allen 0.6-Wirkungen an und bleiben grün (kein „Komfort aus“ nötig). Fall 69 vergleicht stattdessen mit einem Lauf, in dem die 0.6-Wirkungen auf Gäste abgeschaltet sind. Mit gebuchter Reinigungsfirma ist am Tagesende alles sauber (Ø 100 %); Schmutz entsteht nur, wenn der Spieler die Firma abbestellt (Teil F) |
| B11 | Ein Gast spürt das Schlimmste aus seinem Zimmer, seinem zugeteilten Bad und dem offenen Imbiss (kein Aufsummieren); die Kostensätze der Firma bleiben in `kosten.json` (Teil A, 11.12.2026) |

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 11.12.2026 | Entwurf: Leyla (Regeln, Zahlen), Felix (Programmteile); Prüfung Emre und Felix eingearbeitet; Fragen F1/F2 an Norman |
| 1.0k | 11.12.2026 | Teil F und Grafik (Emre: Flecken, Müllsäcke, Müllwagen, Reinigungskraft mit Putzwagen, müdes Porträt). Prüffall 68 (0.5-Stand laden: alles sauber, Firma an) und 69 (6 Startwerte: 8–9 Zimmer, Kasse +266 bis +813 €, Ruf Ø 2,28–2,34 gegenüber 2,27–2,33 ohne 0.6-Wirkungen) grün; B18 (Felix, geprüft Leyla) |
| 1.0j | 11.12.2026 | Teile I und J umgesetzt (Felix, geprüft Leyla): `Komfort/Raumklima` (Fenster Komfort +10, stickig Gesundheit −20, Gesundheit aus Start 80 − Schmutz − Gestank − stickig), Ruf wirkt (`ruf` in `gaeste.json`: ±5 % Gäste je halber Stern um 2,5, +5 % Zahlungsbereitschaft je Stern über 3), Tooltip an den Sternen, Zeile „Fenster“ im Infofenster; Prüffälle 74, 75 |
| 1.0h | 11.12.2026 | Teil H Wärme umgesetzt (Felix, geprüft Leyla): `Komfort/Waermekarte` (warm ab −1, kühl ab −3, Komfort −10 bei kühl), Holz je Lage (+50 % je Außenwand, innen −25 %), Ansicht „Wärme“, Zeile im Infofenster; Annahme B17; Prüffälle 72, 73 |
| 1.0g | 11.12.2026 | Teil G Lärm umgesetzt (Felix, geprüft Leyla): `komfort.json`, `Komfort/Laermregeln` + `Laermkarte` (Wände/Decke nach Material, −5 je Meter, nachts doppelt), Ruhe im Reiter Zufriedenheit berechnet, Ansicht „Lärm“ grob in drei Farben, Zeile „Ruhe“ im Infofenster, Zahlen nach Forschung „Messtechnik 1“; Annahmen B14–B16; Prüffälle 70, 70b, 71 |
| 1.0e | 11.12.2026 | Teil E Stimmung wirkt umgesetzt (Felix, geprüft Leyla): `Belegschaft/Stimmungsfolgen` (−20 %, Warnung Tag 4, Kündigung Tag 7), Werte `stimmungsfolgen` in `personal.json`, Personalakte „überlastet seit …“, ⚠ in der Warnliste; Annahmen B12, B13; Prüffall 67 |
| 1.0d | 11.12.2026 | Teil D Imbiss-Reichweite umgesetzt (Felix, geprüft Leyla): `Gaeste/Imbissreichweite` (±1 Stockwerk, 12 m, je Imbiss eine Kraft, nächster offener zählt), Werte in `gaeste.json` beim Imbiss; Soziales, Umsatz, Wirkbereich und Imbiss-Schmutz nur im Bereich; Prüffall 66 |
| 1.0c | 11.12.2026 | Teil C Müll umgesetzt (Felix, geprüft Leyla): `Betrieb/Muellsammelstelle` + `muell` in `betrieb.json`, Abfuhr von selbst (Knopf täglich/2/3 Tage im Reiter Dienstleister), Gestank −10 Zufriedenheit und ⚠, grüner Füllstand-Punkt am Abstellraum, Infofenster „Müll x von y Säcken“; Prüffälle 64, 65 |
| 1.0b | 11.12.2026 | Teil B eigene Reinigung umgesetzt (Felix, geprüft Leyla): Forschung „Hauswirtschaft 1“, Rolle „Reinigung“ (erste Bewerbung sofort nach der Forschung), `Betrieb/Reinigungsplan`, Firma berechnet nur den Rest; Prüffall 63 |
| 1.0a | 11.12.2026 | Teil A Sauberkeit umgesetzt (Felix, geprüft Leyla): `betrieb.json`, `Betrieb/Sauberkeit`, Knopf „Reinigungsfirma abbestellen“, Zeile „Sauberkeit“ im Infofenster; Annahme B11 |
| 1.0 | 11.12.2026 | Norman Runde 2: F3 (grob in drei Farben + Grund, Zahlen nach „Messtechnik 1“) und F4 (Freigabe) ✅ |
| 0.2 | 11.12.2026 | Norman Runde 1: alles zusammen, Müllabfuhr von selbst. Komfort ergänzt (8a–8e: Lärm, Wärme mit Ausbreitung, Tageslicht/Raumklima, Gesundheit, Ruf), Teile G–J, Prüffälle 70–75, Annahmen B7–B10, Prüfung E5–E7/F-T5–F-T7; Runde 2 (F3, F4) |
