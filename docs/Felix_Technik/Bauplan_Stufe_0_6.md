# Bauplan Stufe 0.6 – Betrieb: Sauberkeit, Müll, Imbiss-Reichweite, Personal-Stimmung

**Fassung:** 0.1 · **Datum:** 11.12.2026 · **Rollen:** Leyla (Spielregeln, Zahlen), Felix (Programmteile) · **Prüfung:** Emre (Verständlichkeit, Bedienung) ✅ und Felix (Technik) ✅, siehe Abschnitte 14 und 15
**Status:** 🟡 Entwurf zur Freigabe. Fragen an Norman in Abschnitt 13 (Runde 1, zwei Punkte).
**Grundlage:** Designreferenz v0.30 (3.3 „Reichweite von Imbiss“ R12-1; 4.6 Müll mit Abstellraum T-62/R11; 7.x Reinigung; 8.4 „erst extern, dann eigen“; 9 Personal mit Stimmung R10/A-P1; Fahrplan 0.6), `kosten.json` (Reinigung extern 3 € je belegter Nacht, 3 € je Gemeinschaftsraum und Tag), `personal.json` (Stimmung A-P1), `docs/Code-Richtlinie.md`.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Im Fahrplan heißt 0.6 „Komfort“ (Lärm, Wärme, Tageslicht, Wohlfühl-Bedürfnisse). Seitdem sind beim Testen drei Dinge dazugekommen, die du ausdrücklich für 0.6 vorgemerkt hast: **eigene Reinigung mit Müll**, **Imbiss wirkt nur in der Nähe** und **die Stimmung des Personals wirkt**. Das alles auf einmal wäre ein sehr großer Schritt. Leyla schlägt deshalb vor, 0.6 zu teilen (Frage F1):

- **0.6 „Betrieb“ (dieser Plan):** Sauberkeit, Müll, Imbiss-Reichweite, Stimmung.
- **0.6b „Komfort“ (eigener Plan danach):** Lärm und Wärme mit Ausbreitung, Tageslicht, erste Wohlfühl-Bedürfnisse.

Was sich in 0.6 „Betrieb“ für dich ändert:

- **Räume werden schmutzig.** Jede belegte Nacht macht ein Zimmer etwas schmutziger, Bad und Imbiss jeden Tag. Schmutz kostet Zufriedenheit. Bisher hat eine Firma unsichtbar geputzt. Diese **Reinigungsfirma** gibt es weiter, aber jetzt siehst du, was sie kostet und wie sauber es ist.
- **Eigene Reinigungskräfte:** Nach einer kleinen Forschung („Hauswirtschaft 1“) kannst du eigene Kräfte einstellen. Ab etwa 6 belegten Zimmern sind sie günstiger als die Firma.
- **Müll:** Beim Putzen fällt Müll an. Die Reinigung trägt ihn in den **Abstellraum** (Sammelstelle, wie von dir festgelegt). Die **Müllabfuhr** holt ihn regelmäßig gegen Geld ab. Ist der Abstellraum voll, stinkt es: Nachbarräume verlieren Zufriedenheit. Ohne Abstellraum bleibt der Müll in den Räumen liegen.
- **Imbiss in der Nähe:** Ein Imbiss versorgt nur noch Zimmer auf seinem Stockwerk und ein Stockwerk darüber und darunter, und nur bis 12 m links und rechts. Wer weiter weg wohnt, braucht einen zweiten Imbiss. Den Bereich siehst du wie beim Bad (Wirkbereich).
- **Stimmung wirkt:** Eine überlastete Kraft arbeitet langsamer und schlechter. Bleibt sie eine Woche überlastet, kündigt sie (mit Warnung drei Tage vorher). Entspannte Kräfte arbeiten normal.

**Noch nicht dabei:** Lärm, Wärme-Ausbreitung, Tageslicht, Wohlfühl-Bedürfnisse (0.6b), Müllraum, Müllschlucker, Recycling (Forschung später), feste Bewohner, die ihren Müll selbst tragen (kommen mit den Bewohnern), Gehaltsverhandlung und Überstunden.

---

## 2. Was du in Stufe 0.6 tun kannst

| # | Du kannst … | Wie |
|---|---|---|
| 1 | sehen, wie sauber ein Raum ist | Infofenster → neue Zeile **Sauberkeit** (in %); Ansicht **Zustand** zeigt Schmutz als braune Flecken |
| 2 | die Reinigungsfirma an- oder abbestellen | Verwaltung → **Dienstleister** → Reinigungsfirma (Kosten je Tag stehen dabei) |
| 3 | eigene Reinigungskräfte einstellen | erst Forschung **Hauswirtschaft 1**, dann Verwaltung → Personal → Bewerber „Reinigung“ |
| 4 | sehen, wie voll die Sammelstelle ist | Abstellraum anklicken: „Müll 14 von 20 Säcken“; Säcke sind im Raum zu sehen |
| 5 | den Rhythmus der Müllabfuhr wählen | Verwaltung → Dienstleister → Müllabfuhr: täglich, alle 2 Tage, alle 3 Tage (falls Norman F2 so entscheidet) |
| 6 | sehen, wohin ein Imbiss reicht | Imbiss anklicken: Wirkbereich wird hell, Zimmer außerhalb gedimmt |
| 7 | sehen, wie es dem Personal geht | Personalakte: Stimmung mit Tagen („überlastet seit 2 Tagen“); Warnung ⚠ bei Kündigungsgefahr |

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

## 9. Ansicht und Bedienung (Emre)

- Infofenster Raum: Zeile **Sauberkeit**; Abstellraum: **Müll x von y Säcken**, nächste Abfuhr.
- Verwaltung → Dienstleister: **Reinigungsfirma** (an/aus, Kosten gestern) und **Müllabfuhr** (Rhythmus, Kosten).
- Verwaltung → Grafiken: Kuchen „Wofür das Geld weggeht“ bekommt die Posten Reinigungsfirma und Müllabfuhr.
- Meldungen: „Sammelstelle voll“ ⚠, „Zimmer 3 ist schmutzig“ ℹ, Kündigungswarnung ⚠, Kündigung ℹ.
- Tipp-Kärtchen beim ersten Schmutz und beim ersten vollen Abstellraum.

---

## 10. Spielstand

Neu gespeichert: Sauberkeit je Raum, Müll in der Sammelstelle, Rhythmus und nächster Tag der Müllabfuhr, Firma an/aus, Überlastungstage je Kraft. Ein 0.5-Spielstand lädt mit allen Räumen 100 % sauber, leerer Sammelstelle, Firma an und 0 Überlastungstagen.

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
| 69 | Jahrestest (Leyla) | ordentlicher Spieler bleibt im Plus, mindestens 8 Zimmer, Sauberkeit im Mittel über 70 % |

---

## 13. Fragen an Norman (Runde 1, höchstens zwei Punkte)

| Nr. | Frage | Vorschlag |
|---|---|---|
| F1 🔴 | **0.6 teilen?** Erst „Betrieb“ (Sauberkeit, Müll, Imbiss-Reichweite, Stimmung), danach 0.6b „Komfort“ (Lärm, Wärme-Ausbreitung, Tageslicht, Wohlfühl-Bedürfnisse) mit eigenem Plan. | **Ja, teilen.** Kleinere Schritte, du kannst früher testen, und die Komfort-Regeln bauen auf Sauberkeit auf |
| F2 🔴 | **Müllabfuhr: fester Rhythmus oder auf Abruf?** Fest heißt: du wählst täglich, alle 2 oder 3 Tage, sie kommt von selbst. Auf Abruf heißt: sie kommt erst, wenn du sie rufst oder der Abstellraum voll ist. | **Fester Rhythmus**, Standard alle 2 Tage, einstellbar unter Dienstleister. Weniger Klicks, und das Abwägen (öfter = teurer, seltener = Gestank) bleibt |

---

## 14. Prüfung Emre (Verständlichkeit, Bedienung) ✅ 11.12.2026

| Nr. | Befund | Eingearbeitet |
|---|---|---|
| E1 | „Sauberkeit“ statt „Hygiene“, für Laien klarer | ✅ überall „Sauberkeit“ |
| E2 | Müll-Füllstand braucht keine eigene Ansicht, der Füllstand-Punkt aus T-93 passt (grün) | ✅ Abschnitt 6 |
| E3 | Kündigung ohne Vorwarnung wäre unfair; Warnung mit Namen und Gesicht in der Akte | ✅ Abschnitt 8 |
| E4 | Imbiss-Bereich genauso zeigen wie beim Bad, nichts Neues lernen | ✅ Abschnitt 7 |

## 15. Prüfung Felix (Technik) ✅ 11.12.2026

| Nr. | Befund | Eingearbeitet |
|---|---|---|
| F-T1 | Reihenfolge im Tagesabschluss festlegen, sonst rechnen Tests je nach Aufruf anders | ✅ Abschnitt 11 |
| F-T2 | Wirkbereich (T-75) gibt es schon für das Bad; Imbiss als zweite Regel in dieselbe Klasse statt eigener Logik | ✅ `Gaeste/Reichweite` |
| F-T3 | Die bisherigen Kosten „Reinigung“ in `kosten.json` wandern nach `betrieb.json`; Balancetests 0.4/0.5 müssen gleich bleiben, solange die Firma an ist | ✅ Prüffall 62, Teil F |
| F-T4 | Holz liegt bisher nicht als Vorrat; „halber Platz im Herbst/Winter“ ist eine einfache Regel, kein Lager | ✅ Abschnitt 6, Annahme B3 |

---

## 16. Annahmen des Teams (Norman kann widersprechen)

| Nr. | Annahme |
|---|---|
| B1 | Die Reinigungsfirma bleibt immer buchbar, auch mit eigenen Kräften (deckt den Rest) |
| B2 | Eine eigene Reinigungskraft putzt im ganzen Haus, Wege und Treppen kosten in 0.6 noch keine Zeit |
| B3 | Holz im Abstellraum belegt im Herbst und Winter pauschal die Hälfte des Platzes; ein echtes Holzlager mit Vorrat kommt später |
| B4 | Gestank wirkt wie ein Abzug auf die Zufriedenheit, nicht auf ein eigenes Bedürfnis (Gesundheit kommt mit 0.6b) |
| B5 | Kündigung betrifft nur Überlastung; Gehalt und Behandlung kommen mit der Personal-Erweiterung später (DR 9) |
| B6 | Die neue Rolle „Reinigung“ bekommt ein Porträt und eine Figur mit Putzwagen (Emre, im Stil von 11.12.2026) |

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 11.12.2026 | Entwurf: Leyla (Regeln, Zahlen), Felix (Programmteile); Prüfung Emre und Felix eingearbeitet; Fragen F1/F2 an Norman |
