# Bauplan Stufe 0.4 – Das Motel

**Fassung:** 1.9 · **Datum:** 09.12.2026 · **Rolle:** Felix (Entwicklung) · **Prüfung:** Emre (Verständlichkeit, Bedienung) ✅ und Leyla (Spielregeln, Zahlen) ✅, siehe Abschnitte 17 und 18
**Status:** ✅ freigegeben (Norman 09.12.2026: F1 ja, F2 ja). Früher: 🟡 Entwurf zur Freigabe. Norman hat am 09.12.2026 Stufe 0.4 freigegeben, „Bauplan zuerst“. Gebaut wird erst, wenn die zwei Fragen in Abschnitt 19 beantwortet sind; den **Umbau (Teil A)** beginnen wir schon vorher, weil er für Spieler nichts ändert.
**Grundlage:** Designreferenz v0.24 (Abschnitte 1.2, 1.6, 1.7, 2.3, 3.1, 3.3, 3.8, 7.3, 7.4, 8.1–8.7, 9, 10, 13; Leitplanke L12), `Zahlenpaket_v0_3.md` (Abschnitte 3.2, 3.3, 4, 6–12), `UI-Konzept_v0_4.md` (freigegeben, OF-029 ✅), `docs/Code-Richtlinie.md`, `docs/Code-Pruefung_Stufe_0_3.md`.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Bis 0.3 war Uprise ein **Bau-Sandkasten mit echter Statik**. Ab 0.4 wird daraus ein **Spiel**: Du übernimmst ein heruntergekommenes Holzmotel mit einem einzigen bewohnbaren Bett und musst es zum Laufen bringen.

- **Räume bauen:** Rahmen aufziehen, im Popup Material wählen, „Bauen“. Eine externe Baufirma baut dann sichtbar, Stück für Stück.
- **Gäste kommen:** Rucksacktouristen (meist mit dem Bus) und Standardgäste (oft mit dem Auto). Sie zahlen, schlafen, sind zufrieden oder nicht und geben eine Bewertung ab.
- **Geld zählt:** Einnahmen, Löhne, Reinigung, Wartung, Strom. Das Startmotel verliert am Anfang etwa 50 € am Tag (so entschieden, N1). Es gibt einen Bankkredit; wer zu lange im Minus bleibt, ist pleite.
- **Kalender:** 4 Jahreszeiten mit je 7 Tagen. Am Ende jeder Jahreszeit gibt es einen Bericht.
- **Außenwelt im Kleinen:** Bushaltestelle und Parkplatz bringen mehr Gäste.
- **Personal:** Startteam aus Rezeptionskraft und Hausmeister. Weitere Leute aus einem Bewerberpool, Planungsbüro mit Forscher.
- **Die Statik bleibt voll wirksam.** Wer schlecht baut, dem knarzt das Motel unter den Gästen weg.

**Vorher räumen wir auf (Teil A):** Wie in der Code-Prüfung beschrieben, bauen wir die vier zu großen Programmteile um. Das sieht man im Spiel nicht, macht aber alles Weitere schneller und sicherer. Zusätzlich kommen alle Texte in eine Sprachdatei und alle Tasten in eine Tastentabelle (Voraussetzung für Englisch und Tastenbelegung).

**Noch nicht dabei:** Strom-, Wasser- und Heizleitungen (0.5), Wärme und Lärm (0.6), großer Forschungsbaum (0.7), Wetter, Brand, weitere Gästeklassen, animierte Bauarbeiter.

---

## 2. Was du in Stufe 0.4 tun kannst

| # | Du kannst … | Wie |
|---|---|---|
| 1 | ein neues Spiel starten | Hauptmenü → **Neues Spiel**: Schwierigkeit (Entspannt/Normal/Anspruchsvoll), Name des Motels. Das Spiel startet pausiert |
| 2 | Räume bauen | Baumenü → Gruppe **Räume** → Raumart wählen → Rahmen ziehen → Popup → **Bauen** |
| 3 | Tragwerk weiter selbst bauen | Gruppe **Tragwerk** wie im Sandkasten (Stütze, Träger, Decke, Wand, Fundament) |
| 4 | zusehen, wie gebaut wird | Baustelle mit Gerüst und Fortschritt; Rechtsklick → **Vorziehen** oder **Bau abbrechen** |
| 5 | das kaputte Zimmer reparieren | Rechtsklick auf das Zimmer → **Reparieren (90 €)** |
| 6 | Gäste beobachten | Gäste kommen an, checken an der Rezeption ein, gehen auf ihr Zimmer, reisen ab. Infofenster zeigt Belegung und Zufriedenheit |
| 7 | Geld im Blick haben | Statusleiste: Kontostand mit Tagesbilanz; Ansicht **Geld** zeigt Gewinn/Verlust je Raum |
| 8 | die Verwaltung öffnen | Knopf **Verwaltung**: Übersicht, Finanzen (mit Kredit), Berichte, Preise, Personal, Dienstleister, Bauaufträge |
| 9 | Personal einstellen und entlassen | Verwaltung → Personal: 3 Bewerber je Jahreszeit |
| 10 | forschen | Planungsbüro bauen, Forscher einstellen, Forschung wählen (einfache Liste, siehe Frage F2) |
| 11 | Bushaltestelle und Parkplatz bauen | Knopf **Karte** → Draufsicht aufs Grundstück → Popup |
| 12 | speichern und laden | Esc → Pause-Menü (ein Speicherplatz) |
| 13 | weiterhin den Sandkasten nutzen | Hauptmenü → **Sandkasten** (siehe Frage F1) |

---

## 3. Reihenfolge der Arbeit

| Teil | Inhalt | Spielbar danach |
|---|---|---|
| **A Umbau** (U1–U5) | Code nach Richtlinie aufteilen, Sprachdatei, Tastentabelle. Kein neues Verhalten | Sandkasten wie 0.3, alle Prüfungen grün |
| **B Grundgerüst** | Spielwelt mit Kalender, Startmotel, Grundstück 30 m, Hauptmenü, Pause-Menü, Statusleiste | Startmotel steht, Zeit läuft, Kalender zählt · ✅ 09.12.2026, siehe Abschnitt 5a |
| **C Räume und Bau** | Raumarten, Raum-bauen-Popup, Baufirma mit Warteschlange, Zustand und Reparatur | Motel ausbauen ohne Gäste · ✅ 09.12.2026, siehe Abschnitt 9a |
| **D Geld** | Kasse, laufende Kosten, Kredit, Pleite, Bericht je Jahreszeit, Geld-Ansicht | Motel verliert Geld wie geplant · ✅ 09.12.2026, siehe Abschnitt 10a |
| **E Gäste** | Anreise, Rezeption, Belegung, Zahlungsbereitschaft, Zufriedenheit, Bewertung, Ruf | **erste echte Spielrunde** – Zwischenprüfung durch Norman · ✅ gebaut 09.12.2026, siehe Abschnitt 11a; 🔴 Zwischenprüfung durch Norman steht aus |
| **F Personal und Forschung** | Startteam, Bewerberpool, Hausmeister, Planungsbüro, Forschungsliste | ✅ 09.12.2026, siehe Abschnitt 12a |
| **G Außenwelt** | Mini-Ebene 2 mit Bushaltestelle und Parkplatz | ✅ 09.12.2026, siehe Abschnitt 13a |
| **H Rest-UI** | Kontextmenü, Infofenster mit Reitern, Tipp-Kärtchen, Turmübersicht | Stufe 0.4 vollständig · ✅ gebaut 09.12.2026 (ohne Grafik), siehe Abschnitt 14a |
| **Grafik** (Emre) | Pixelgrafik für Räume, Gäste, Bauteile, Baustelle, Umgebung nach Probe OF-028 | ✅ 09.12.2026, siehe Abschnitt 14b |

Jeder Teil endet mit grünem `pruefen.cmd`, Commit, Push und einem Eintrag im Prüfprotokoll.

---

## 4. Teil A – Umbau nach Code-Richtlinie

Grundlage: `docs/Code-Pruefung_Stufe_0_3.md` (Befunde C-01 bis C-11). Jeder Schritt einzeln, ohne neues Verhalten.

| Schritt | Was | Ergebnis |
|---|---|---|
| **U1** Werkzeuge (C-01, C-10) | Aus `Hauptszene.cs` werden Klassen: `IWerkzeug` mit `Bauwerkzeug`, `Auswahlwerkzeug`, `Abrisswerkzeug`, `Testlastwerkzeug`, `Bohrwerkzeug`, `Fundamentwerkzeug`. Dazu `Eingabesteuerung` (Tasten), `Meldungsverlauf` (Leertaste), `SpielstandDienst` (Speichern/Laden). Prüfhilfen nach `godot/Pruefung/` | ✅ 09.12.2026: `Hauptszene` setzt nur noch zusammen (708 → 375 Zeilen, wird mit U2 und U4 weiter kleiner); 9 Werkzeuge in `godot/Darstellung/Werkzeuge/` |
| **U2** Oberfläche (C-02) | Aus `Oberflaeche.cs` werden Bausteine: `Werkzeugleiste`, `Uhranzeige`, `Infofenster`, `Legende`, `Warnkarte`, `Rueckfrage`. Jeder Baustein eine Klasse, Verbindung über Ereignisse | ✅ 09.12.2026: 9 Bausteine in `godot/Darstellung/Oberflaeche/`; `Oberflaeche` setzt nur noch zusammen (550 → 85 Zeilen). Platz für Statusleiste, Baumenü, Verwaltung |
| **U3** Statik (C-03) | `Statikrechnung` aufteilen in `Statikmodell` (Knoten und Stäbe aus Bauteilen), `Lastaufstellung`, `Skylineloeser` (vorhanden), `Auswertung`. Die Rechenschleifen bleiben, wie sie sind | ✅ 09.12.2026: `Stabwerk`, `Bodenneigung`, `Freiheitsgrade`, `Gleichungssystem`, `Auswertung`, `Stabmatrizen`, `Gelenkmatrizen`; `Statikrechnung` 682 → 78 Zeilen. Alle 123 Tests gleich; Zeit bei 10.000 Teilen unverändert (Median 59–122 ms vorher wie nachher, der breite Bau liegt wie schon in 0.3 knapp über 100 ms) |
| **U4** Spielwelt (C-04, C-05, C-08) | `Bauwerk` nur noch Tragwerk. Neu: `Grundstueck` (Boden, Setzungen, Trümmer), `Spielwelt` (hält alles, ein Takt), `Spieluhr` mit Kalender, Schnittstelle `ISpielsystem` (`Versagenssystem`, `Setzungssystem`; ab Teil C/D/E kommen `Bausystem`, `Kasse`, `Gaestesystem` dazu). Regelwerk über Konstruktor | ✅ 09.12.2026: `Grundstueck`, `ISpielsystem`, `Versagenssystem`, `Setzungssystem`; `Zeitlauf` übernimmt die Rolle der Spieluhr (Name bleibt, damit Tests und Spielstände gleich bleiben), neue Systeme mit `Anmelden`. 🟡 `Spielwelt` und Kalender kommen mit Teil B. 2 neue Tests (125) |
| **U5** Texte und Tasten (C-06, C-07) | Alle Spieler-Texte in `godot/texte/de.csv` (Godot-Übersetzung, Schlüssel wie `MELDUNG_EINSTURZ`). Kern liefert Meldungen als Schlüssel + Werte. Alle Tasten als benannte Aktionen in der Godot-Eingabetabelle (`tempo_pause`, `tempo_1`, `zur_meldung`, `ansicht_statik` …) | ✅ 09.12.2026: 271 Texte in `godot/texte/texte.csv`; Schlüssel ist der deutsche Satz selbst statt `MELDUNG_…` (Richtlinie 1.1, Grund dort). Der Kern liefert fertige Texte über `T(…)`, Englisch kommt als zweite Spalte dazu. 16 Tastenaktionen in `Tastenbelegung`. 129 Tests, Eingabeprobe und Probefoto unverändert |

**Absicherung:** Vor U1 werden 5 Probefotos aufgenommen (Beispiele 1, 6, 12, 13, 14); nach jedem Schritt müssen Probefotos, 123 Kern-Tests und die Eingabeprobe (40 Schritte) gleich bleiben.

**Neu für T-Taste (UI-Konzept 6):** Mit U5 wird „T antippen = zuletzt benutzte Ansicht, T halten = Auswahlliste“ eingebaut, weil die Tastentabelle das ohnehin neu verdrahtet.

> **Nachtrag 09.12.2026 (Felix):** T antippen/halten ist neues Verhalten und kommt deshalb nicht in Teil A, sondern mit den weiteren Ansichten in Teil H (Oberfläche). Die Aktion `statik_ansicht` steht schon bereit.

---

## 5. Spielwelt, Kalender und Grundstück (DR 1.7, Zahlenpaket 0, 7.1)

- **Zeit:** 1 Spielstunde = 30 Sekunden bei 1×. 1 Tag = 24 Stunden. **1 Jahreszeit = 7 Tage**, **1 Jahr = 28 Tage**, Reihenfolge Frühling, Sommer, Herbst, Winter. Start: Frühling, Tag 1, 8:00 Uhr.
- **Anzeige:** „Frühling · Tag 3/7 · 14:20“ in der Statusleiste. Wetter und Temperatur kommen später (⏸).
- **Tagesabschluss** um 0:00: Kosten buchen, Bewertung und Ruf fortschreiben, Hausmeister repariert.
- **Jahreszeitabschluss:** Zinsen, Bericht, neuer Bewerberpool.
- **Grundstück:** 30 m breit (statt 64 m im Sandkasten). Das Motel steht auf 14 m, 16 m sind frei. Höhe zunächst 60 m wie im Sandkasten. Boden des Startgrundstücks: Lehm, an einer zufälligen Stelle eine Moorlinse (Startzahl), damit Probebohrung und Fundament schon am Anfang Sinn haben.

### 5a. Stand Teil B (09.12.2026, Felix) ✅

| Punkt | Stand |
|---|---|
| Kalender | ✅ „Frühling · Tag 3/7 · 14:20“, Tages- und Jahreszeitabschluss als Ereignisse für Teil D und E (`Welt/Kalender`, `Kalendersystem`) |
| Grundstück | ✅ 30 m Lehm, Moorlinse 3 bis 5 m breit und 1 bis 3 m dick, zufällig rechts vom Motel (`Daten/start.json`). Sandkasten bleibt 64 m |
| Startmotel | ✅ Tragwerk aus 6 Holzstützen und einer Holzdecke über 14 m, höchste Auslastung 28 %. Räume und Zustand 60 % kommen mit Teil C |
| Hauptmenü | ✅ Weiterspielen · Neues Spiel · Sandkasten · Optionen (gesperrt, kommt später) · Beenden. „Laden“ steht nicht extra da, weil es mit einem Speicherplatz dasselbe ist wie „Weiterspielen“ |
| Pause-Menü | ✅ Esc, wenn nichts aufgezogen oder ausgewählt ist: Weiter · Speichern · Laden · Hauptmenü; die Zeit steht, solange es offen ist |
| Statusleiste | 🟡 Kalender und Tempo ✅; Kontostand und Tagesbilanz ✅ (Teil D); Sterne und Belegung ✅ (Teil E) |
| Spielstand | ✅ speichert die Spielart; alte Stände laden als Sandkasten |
| Prüfung | 142 Kern-Tests, Eingabeprobe um 9 Schritte erweitert (Menüs, neues Spiel, Grenze 30 m, Kalender, Speichern und Laden) |

**Hinweise an Leyla (Zahlen) 🔴:** Mit einem zweiten Holzstockwerk kommt das Startmotel auf höchstens 45 % Auslastung. Abschnitt 6 will „knapp“. Selbst mit Zustand 60 % (trägt nur noch 80 %) wären es erst etwa 56 %. Bitte bei Teil C prüfen, ob dünnere Stützen im Startmotel oder ein niedrigerer Zustand gewollt sind.

**Offen für später:** Die Spielzeit (`Spielminuten`) liegt noch im Bauwerk und nicht in der Spielwelt. Das stört nicht und zieht mit Teil D um, wenn die Kasse dazukommt. 🟡 Stand Teil D: noch nicht umgezogen; die Kasse liest den Tag über die Spielwelt, ein Umzug ändert also nur eine Stelle. Kommt mit Teil E, wenn die Gäste ebenfalls die Uhr brauchen.

---

## 6. Das Startmotel (Zahlenpaket 7.1)

Ein Stockwerk Holz, **Zustand 60 %**:

| Raum | Breite | Zustand |
|---|---|---|
| Rezeption | 3 m | bewohnbar |
| Zimmer Einfach („das eine Bett“) | 3 m | bewohnbar |
| Zimmer Einfach | 3 m | **kaputt**, Reparatur 90 € |
| Gemeinschaftsbad | 3 m | in Ordnung |
| Abstellraum | 2 m | in Ordnung |

- Das Tragwerk ist echt (Holzstützen, Holzträger, Holzdecke) und wird von der Statik gerechnet. Mit Zustand 60 % trägt es nur 80 % (Zahlenpaket 3.3). Es ist so ausgelegt, dass es **trägt, aber ein zweites Stockwerk Holz darauf knapp wird** – ein erster Anlass, über Verstärkung nachzudenken.
- **Start-Bewertung 2 Sterne, Ruf 2,0.** Keine Bushaltestelle: etwa 1 Zufallsgast am Tag.

---

## 7. Räume (DR 3.1, 3.3; Zahlenpaket 4, 6; UI-Konzept 3.3)

### 7.1 Raumarten

| Raumart | Mindestbreite | Ausbau | Ausbauzeit | Nutzlast |
|---|---|---|---|---|
| Zimmer Einfach | 3 m | 180 € | 4 Std. | 200 kg/m² |
| Zimmer Standard | 4 m | 300 € | 6 Std. | 200 kg/m² |
| Zimmer Komfort | 5 m + Fenster | 480 € + 40 € | 9 Std. | 200 kg/m² |
| Rezeption | 3 m | 250 € | 6 Std. | 250 kg/m² |
| Treppe (je Stockwerk) | 2 m | 120 € | 4 Std. | 350 kg/m² |
| Gemeinschaftsbad | 3 m | 400 € | 8 Std. | 300 kg/m² |
| Abstellraum | 2 m | 80 € | 2 Std. | 500 kg/m² |
| Kleiner Imbiss | 4 m | 600 € | 10 Std. | 300 kg/m² |
| Planungsbüro | 4 m | 500 € | 8 Std. | 250 kg/m² |

Alle Werte stehen in `Daten/raumarten.json`, nicht im Code. **Raumhöhe** fest 3 m (ein Stockwerk). Größer bauen: +5 % Zahlungsbereitschaft je Meter über Mindestbreite, höchstens +25 %.

### 7.2 Regeln

- Ein Raum braucht eine **tragende Decke darunter** (oder Boden bzw. Fundament im Erdgeschoss) und belastet sie mit seiner Nutzlast (× 6 m Gebäudetiefe). Damit löst die neue Raumlast die bisherige Platzhalter-Nutzlast von 200 kg/m² ab.
- Räume überlappen nicht. Höhere Stockwerke brauchen eine **Treppe** im Gebäude, die das Stockwerk erreicht; sonst ist der Raum „nicht erreichbar“ und wird nicht belegt.
- **Gemeinschaftsbad** versorgt bis zu 4 Zimmer auf demselben oder dem direkt angrenzenden Stockwerk. Zimmer ohne Bad: nur Tiefstpreis (40 %).
- **Komfortzimmer** braucht ein Fenster an einer Außenwand. In 0.4 gilt: Der Raum berührt die linke oder rechte Gebäudekante.
- **Rezeption** ist Pflicht; ohne Rezeption checkt niemand ein.
- **Reißt** man einen Raum ab, gibt es 30 % des Ausbaupreises zurück (Annahme A4). Das Tragwerk bleibt stehen.

### 7.3 Bauen (Ablauf aus UI-Konzept 3.3)

1. **Rahmen ziehen** – Breite und Höhe am Mauszeiger, rot bei zu klein oder ohne Decke darunter, mit Grund im Text.
2. **Popup „Raum einrichten“** neben dem Rahmen: Material für Boden/Decke, Stützen, Wände (Holz; Mauerwerk erst nach Forschung). **Standard-Tragwerk** vorausgewählt: Boden, Decke, Stützen an den Ecken. **Vorhandene Teile werden mitgenutzt** und in grau gezeigt, die Kosten sagen, wie viel gespart wird. Dazu Bauzeit, Gewicht und wie viele Baustellen davor warten.
3. **Verschieben** von Stützen in der Vorschau kommt als zweiter Schritt in Teil H (UI-Konzept F-02).
4. **Bauen** → der Raum wird als Baustelle eingereiht.

**Statikprüfung vor dem Bauen:** Das Popup rechnet die Statik mit dem fertigen Raum einmal durch. Würde etwas über 100 % kommen, steht dort „⚠ Das wird knapp“ (ohne Zahlen, solange „Statik-Grundlagen“ nicht erforscht ist; danach mit Stelle). Bauen bleibt erlaubt – Fehler sind Teil des Spiels.

---

## 8. Bauzeit und Baufirma (DR 3.8; Zahlenpaket 3.2)

- **Ein Bautrupp** der externen Baufirma arbeitet die **Bauaufträge** nacheinander ab. Bezahlt wird beim Auftrag (Preis enthält die Baufirma).
- Bauzeit = Tragwerk (Holz 0,5 Std./m, Mauerwerk 1,5, Stahl 2, Stahlbeton 3 + 2 Tage Aushärten) + Ausbauzeit des Raums. Ab dem 3. Stockwerk +15 % je Stockwerk.
- **Sichtbar:** Baustelle mit Gerüst, Teile erscheinen nacheinander (erst Stützen, dann Decke, dann Ausbau). Ein Teil zählt für die Statik **erst, wenn es fertig ist**.
- Einzelne Tragwerksteile (Gruppe Tragwerk) gehen ebenfalls über die Baufirma. **Im Sandkasten** bleibt alles sofort.
- **Zweiter Bautrupp** dazumieten: 40 €/Tag (Verwaltung → Dienstleister).
- **Bau abbrechen:** Geld für nicht gebaute Teile kommt voll zurück, für gebaute 50 % (Annahme A4).
- Im **Minus** werden keine neuen Bauaufträge angenommen; laufende werden fertig gebaut.

---

## 9. Zustand, Alterung, Wartung (Zahlenpaket 3.3, 7.3; DR 8.4)

- Jedes Bauteil und jeder Raum hat einen **Zustand** 0–100 %. Tragkraft = Grundwert × (0,5 + 0,5 × Zustand).
- Alterung je Jahr: Holz 8 %, Mauerwerk 2 %, Stahl 3 %, Stahlbeton 1 % (täglich anteilig). Regen ⏸ bis Wetter.
- **Wartung extern:** 1,50 € je Raum und Tag; Reparatur auf Auftrag nach Aufwand (1 % Zustand = 0,5 % des Baupreises), Rechtsklick → **Reparieren**.
- **Hausmeister:** +2 % Zustand am Tag am schlechtesten Raum, senkt die externen Wartungskosten um 30 %.
- **Sichtbar:** unter 40 % Zustand dunkler gefärbt (Platzhalter für Moos und Farbe, OF-041).
- **Reinigung extern:** 5 € je belegter Nacht + 3 €/Tag für Gemeinschaftsräume. Sauberkeit ist in 0.4 immer erfüllt (Schmutzfaktor der Gäste wirkt auf die Reinigungskosten).

---

### 9a. Stand Teil C (09.12.2026, Felix) ✅

| Punkt | Stand |
|---|---|
| Raumarten | ✅ 9 Raumarten mit Mindestbreite, Ausbaupreis, Ausbauzeit und Nutzlast in `Daten/raumarten.json` |
| Regeln | ✅ Mindestbreite, keine Überlappung, Decke darunter, Fenster für Komfortzimmer (linke oder rechte Kante frei), Treppe für obere Stockwerke („nicht erreichbar“), Abriss mit 30 % zurück |
| Raumlast | ✅ Im Motel bringt jeder Raum seine Nutzlast als Last je Meter auf die Decke darunter; die Platzhalter-Last von 200 kg/m² gilt nur noch im Sandkasten |
| Raum bauen | ✅ Werkzeug „Raum“: Rahmen ziehen, Fenster „Raum einrichten“ mit Preis und Bauzeit je Raumart. Was nicht passt, ist gesperrt und nennt den Grund |
| Standard-Tragwerk | ✅ fehlende Decke darunter, Stützen an den Ecken und Decke darüber werden mitgebaut; vorhandene und schon beauftragte Teile werden mitgenutzt, das Fenster zeigt die Ersparnis. „⚠ Das wird knapp“, wenn mit dem fertigen Raum etwas über 100 % käme. Bauen bleibt erlaubt |
| Baufirma | ✅ ein Bautrupp, Aufträge der Reihe nach; Teile erscheinen nacheinander und tragen erst, wenn sie fertig sind. Baustellenliste unten links mit Fortschritt und „✕“ zum Abbrechen (nicht Gebautes voll, Gebautes zur Hälfte zurück). Im Sandkasten alles sofort |
| Zustand | ✅ Bauteile und Räume 0–100 %, Tragkraft × (0,5 + 0,5 × Zustand), Alterung täglich nach Material (nur im Motel), unter 40 % dunkler. Infofenster zeigt Zustand und den Knopf „Reparieren (Preis)“. Startmotel 60 %, das kaputte Zimmer kostet 90 € |
| Spielstand | ✅ Räume, Baustellen, Aufträge und Zustand werden gespeichert |
| Prüfung | 171 Kern-Tests (Prüffälle 31–35), Eingabeprobe um die Schritte 24a–24c erweitert (Raum bauen, Fenster, Reparieren, Baufirma, Abbrechen) |

**Annahmen des Teams in Teil C (bitte gegenprüfen):**

| Nr. | Annahme | Prüft |
|---|---|---|
| C-A1 🟡 | Höhenaufschlag „ab dem 3. Stockwerk“ = ab dem dritten Stock über dem Erdgeschoss (+15 % im 3. Stock, +30 % im 4.) | Leyla |
| C-A2 🟡 | Räume altern wie Holz mit 8 % im Jahr (Abschnitt 9 nennt nur Materialien) | Leyla |
| C-A3 🟡 | Strg+Z wirkt im Motel nur auf Abriss; Bauaufträge nimmt man über „✕“ in der Baustellenliste zurück | Emre |
| C-A4 🟡 | Auf einer Baustelle kann man erst weiterbauen, wenn das Teil darunter fertig ist. Ausnahme: Räume nebeneinander teilen geplante Stützen | Emre |

**Noch nicht drin, kommt mit späteren Teilen:** Bezahlen, Erstattung und „im Minus keine neuen Aufträge“ (Teil D) · Bad-Versorgung, Tiefstpreis ohne Bad, Rezeption als Pflicht (Teil E) · zweiter Bautrupp, Hausmeister, Mauerwerk im Raumfenster (Teil F) · Stützen in der Vorschau verschieben, Rechtsklick „Reparieren“ (Teil H) · Gerüst-Grafik statt Streifen (Grafik).

**Hinweis an Leyla (Zahlen) 🔴, Messung zu Abschnitt 6:** Mit Zustand 60 % und echter Raumlast kommt ein zweites Holzstockwerk aus drei Zimmern und einem Bad (je 3 m) auf höchstens 41 % (Eckstütze). Ein einzelner 14 m langer Abstellraum oben überlastet dagegen die neue Dachdecke („⚠ Das wird knapp“). „Knapp“ für ein normales zweites Stockwerk ist es also noch nicht. Vorschlag zur Wahl: dünnere Holzstützen im Startmotel oder Startzustand 40 %.

---

## 10. Geld (DR 8.1–8.7; Zahlenpaket 7.2, 7.3, 12)

| Posten | Wert („Normal“) | Wann gebucht |
|---|---|---|
| Startgeld | 3.000 € | Start |
| Zimmerpreis | Grundpreis (35 / 55 / 85 €) | bei Abreise je Nacht |
| Imbiss | 10 € Umsatz, 5 € Wareneinsatz | täglich |
| Löhne | je Person, Tagesgehalt | 0:00 |
| Pacht | 10 €/Tag | 0:00 |
| Wartung, Reinigung, Verbrauch, Strom/Wasser pauschal | Zahlenpaket 7.3 | 0:00 |
| Materialunterhalt | 0,25 % (Holz) … 0,05 % (Stahlbeton) vom Baupreis je Tag | 0:00 |
| Bushaltestelle, Parkplatz Unterhalt | 2 €/Tag, 0,50 € je Stellplatz | 0:00 |
| Kredit | Rahmen 5.000 € (+1.000 € je ganzem Ruf-Stern über 2), Zinsen 2 % je Jahreszeit, Tilgung frei | Zinsen am Jahreszeitende |
| Pleite | nach 7 Tagen im Minus; Warnungen am 1., 4. und 6. Tag | – |

- **Kasse** führt jede Buchung mit Tag, Gruppe (Einnahmen Zimmer, Imbiss; Ausgaben Personal, Dienstleister, Betrieb, Bau, Kredit) und Raum. Daraus entstehen Statusleiste, Geld-Ansicht, Finanzen und Berichte.
- **Bericht je Jahreszeit:** Einnahmen und Ausgaben nach Gruppen, Belegung, Bewertung, Vergleich zur vorigen Jahreszeit. **Jahresabschluss** nach Winter mit Vorjahresvergleich. Archiv in der Verwaltung.
- **Pleite:** Meldung, Spiel endet mit Jahresbericht; „Weiter mit letztem Spielstand“ oder Hauptmenü. Bei „Entspannt“ ist „ohne Pleite“ vorausgewählt.
- **Preise** kann man erst mit der Forschung „Buchhaltung 1“ ändern (Zahlenpaket 11). Davor zeigt der Reiter „Preise“ die festen Grundpreise mit Schloss.
- **Schwierigkeitsgrade** aus Zahlenpaket 12 in `Daten/schwierigkeit.json`. Feinregler ⏸ (kommt mit dem Optionsmenü).

---

### 10a. Stand Teil D (09.12.2026, Felix) ✅

| Punkt | Stand |
|---|---|
| Zahlen | ✅ `Daten/schwierigkeit.json` (Zahlenpaket 12), `Daten/kosten.json` (Zahlenpaket 7.3), Startteam mit Löhnen in `start.json`, Materialunterhalt je Tag in `materials.json` |
| Kasse | ✅ jede Buchung mit Tag, Gruppe und Raum. Im Sandkasten gibt es kein Geld |
| Bezahlen | ✅ Bauauftrag beim Beauftragen; Abbrechen gibt nicht Gebautes ganz, Gebautes zur Hälfte zurück; Raumabriss 30 %; Reparatur; Probebohrung 150 € (wo schon gebohrt wurde, kostenlos) |
| Laufende Kosten | ✅ um 0:00: Löhne (Rezeption 22 €, Hausmeister 20 €), Pacht 10 €, Wartung 1,50 € und Strom/Wasser 1 € je Raum, Reinigung 3 € je Gemeinschaftsraum, Materialunterhalt. Alles × Kosten-Faktor der Schwierigkeit. Startmotel ohne Gäste: etwa 68–71 € am Tag |
| Kredit | ✅ Rahmen nach Schwierigkeit, +1.000 € je ganzem Ruf-Stern über 2; Zinsen am Ende jeder Jahreszeit; Tilgung jederzeit |
| Pleite | ✅ Warnungen am 1., 4. und 6. Tag im Minus, Pleite am 7. Tag (Anspruchsvoll: 4 Tage). Fenster „Pleite“ mit „Weiter mit letztem Spielstand“ oder „Hauptmenü“. „Ohne Pleite“ bei Entspannt |
| Berichte | ✅ Bericht je Jahreszeit und Jahresabschluss nach dem Winter, mit Vergleich zum vorigen; Archiv in der Verwaltung |
| Oberfläche | ✅ Statusleiste „2.864 € ▼ −68 €/Tag“ (am ersten Tag geschätzt); Verwaltung mit Taste O oder Klick auf den Kontostand: Reiter Übersicht, Finanzen (mit Kredit-Knöpfen), Berichte; Knopf „Geld-Ansicht“ färbt jeden Raum grün oder rot mit Euro am Tag; Schwierigkeit im Hauptmenü |
| Spielstand | ✅ Kontostand, Buchungen, Kredit, Pleite-Zähler, Ruf, Schwierigkeit und Berichte |
| Prüfung | 183 Kern-Tests (Prüffälle 36 ohne Gäste, 38, 44), Eingabeprobe um Schritt 24d erweitert (Statusleiste, Bezahlen, Mitternacht, Verwaltung, Kredit, Bericht) |

**Annahmen des Teams in Teil D (bitte gegenprüfen):**

| Nr. | Annahme | Prüft |
|---|---|---|
| D-A1 🟡 | Ein Auftrag geht nur, wenn das Geld dafür reicht (nicht nur „nicht im Minus“). So rutscht man nie durch einen einzelnen Auftrag ins Minus | Leyla |
| D-A2 🟡 | Gruppen: Reparatur und Probebohrung zählen zu „Bau“; Wartung und Reinigung zu „Dienstleister“; Pacht, Strom/Wasser und Materialunterhalt zu „Betrieb“. Kredit aufnehmen und tilgen zählt nicht als Gewinn | Leyla |
| D-A3 🟡 | Der erste Tag kostet voll, obwohl das Spiel um 8:00 beginnt | Leyla |
| D-A4 🟡 | Bei kürzerer Pleite-Frist warnt das Spiel am 1. Tag, 3 Tage und 1 Tag vor Schluss (bei 4 Tagen: am 1. und 3. Tag) | Leyla |
| D-A5 🟡 | Der Bericht öffnet am Ende jeder Jahreszeit die Verwaltung von selbst; das Spiel läuft weiter | Emre |
| D-A6 🟡 | Schwierigkeit als Auswahl über „Neues Spiel“ im Hauptmenü; der Name des Motels kommt später | Emre |
| D-A7 🟡 | „Geld-Ansicht“ ist ein Knopf in der Statusleiste, bis das Ansichten-Menü (T halten) gebaut ist (Teil H) | Emre |
| D-A8 🟡 | Kredit in Schritten zu 1.000 € und „Alles tilgen“ | Emre |

**Noch nicht drin, kommt mit späteren Teilen:** Einnahmen und Kosten je belegter Nacht (Teil E) · Bewertung, Belegung und „3 dringendste Probleme“ in der Übersicht (Teil E) · Reiter Preise, Personal, Dienstleister, Bauaufträge (Teile E und F) · Hausmeister senkt die Wartung um 30 % (Teil F) · Unterhalt Bushaltestelle und Parkplatz (Teil G) · Option „Verwaltung pausiert das Spiel“ und Feinregler (Optionsmenü).

---

## 11. Gäste (DR 7.3; Zahlenpaket 8)

### 11.1 Anreise

- **Ohne Bushaltestelle:** etwa 1 Zufallsgast am Tag (zufällige Uhrzeit, Startzahl).
- **Bushaltestelle:** 4 Busse (8, 12, 16, 20 Uhr), je im Schnitt 0,8 Interessenten; 90 % Rucksacktouristen, 10 % Standardgäste.
- **Parkplatz:** je Stellplatz 0,3 Standardgäste am Tag; Stellplatz belegt, solange der Gast bleibt.
- **Multiplikatoren:** Bewertung (1★ ×0,6 … 5★ ×1,5), Jahreszeit (Frühling ×1,0, Sommer ×1,3, Herbst ×0,9, Winter ×0,6).

### 11.2 Ablauf eines Gasts

1. Kommt an, geht zur **Rezeption**. Ist sie besetzt (Rezeptionskraft 6–22 Uhr, 12 Check-ins am Tag) und ein passendes Zimmer frei, wird eingecheckt; sonst zieht er weiter (humorvolle Meldung, einmal am Tag gesammelt).
2. **Zimmerwahl:** das Zimmer mit dem besten Verhältnis aus Zahlungsbereitschaft (Grundpreis × Faktor der Gästeklasse) und Preis. Liegt der Preis über der Zahlungsbereitschaft, bucht er mit sinkender Wahrscheinlichkeit.
3. **Bleibt** 1–3 Nächte (Rucksack) bzw. 2–4 (Standard). Bezahlt bei Abreise.
4. **Bewertet** bei Abreise mit seiner Zufriedenheit.

**Sichtbar:** Gäste als einfache Pixelfiguren (Platzhalter), die zur Rezeption und zum Zimmer laufen. Die Wege sind in 0.4 einfach (gerade Linie, Treppe senkrecht), echte Wegfindung ⏸.

### 11.3 Zufriedenheit, Bewertung, Ruf (DR 1.6, 7.4; Zahlenpaket 9)

- **Pflicht:** Wasser und Strom gelten in 0.4 als erfüllt, Wärme ab 0.5. Fehlt das **Bad**, gilt das Zimmer als mangelhaft.
- **Wohlfühlen** nach Gewichten aus Zahlenpaket 9.2. In 0.4 gerechnet: **Komfort** (Zimmerstufe, Größe, Zustand), **Anbindung** (20 ohne alles, 50 Haltestelle, +15 Parkplatz), **Soziales** (Imbiss vorhanden), **Preis-Leistung** (Preis unter Zahlungsbereitschaft). Ruhe, Internet, Freizeit, Gesundheit zählen neutral 50.
- **Bewertung** = Durchschnitt der Zufriedenheit der letzten 3 Tage, als Kommazahl 1,0–5,0 (30 → 2,0; 50 → 3,0; 65 → 4,0; 80 → 5,0); angezeigt in halben Sternen.
- **Ruf** wandert täglich um 5 % des Abstands zur Bewertung.
- **Erwartung (gewollt):** In 0.4 sind höchstens etwa 4 Sterne erreichbar.

### 11a. Stand Teil E (09.12.2026, Felix) ✅

**Was jetzt geht:** Gäste kommen an (ohne Haltestelle etwa einer am Tag, mit Haltestelle per Bus, mit Parkplatz per Auto), checken an der Rezeption ein, wohnen im Zimmer und zahlen bei der Abreise um 10 Uhr. Wer nicht unterkommt, zieht weiter; das meldet der Morgen gesammelt („Gestern sind 3 Gäste weitergezogen: 2× kein Zimmer frei, 1× zu teuer.“). Jede belegte Nacht kostet Reinigung, Verbrauch und Strom. Bewertung und Ruf bewegen sich. Oben steht „★★☆☆☆ · 2/3 belegt“. In der Verwaltung zeigt die Übersicht Bewertung, Ruf und Belegung, der Bericht Belegung und Bewertung, und ein neuer Reiter **Außenanlagen** baut Haltestelle und Parkplatz. Ein Klick auf ein Zimmer zeigt Preis, Bad und den Gast mit seiner Zufriedenheit. Die Gäste stehen als einfache Figuren im Zimmer oder kurz an der Rezeption. Alles wird gespeichert.

**Gemessen (Tests):** Startmotel mit Gästen im Schnitt −40 bis −60 € am Tag (Prüffall 36 ✅). Bus bei 3 Sternen im Frühling etwa 3 Interessenten am Tag (39 ✅). Rezeption nachts zu, 12 Check-ins je Kraft (40 ✅). Fünftes Zimmer am selben Bad ist mangelhaft, Zufriedenheit höchstens 30 (41 ✅). Eckwerte der Bewertung und rund 58 Tage von 2 auf 3 Sterne (42 ✅). 

**Für Leyla zur Gegenprüfung (Prüffall 37):** Nach dem ersten Ausbau (Haltestelle, Reparatur, 4 Einfachzimmer, zweites Bad) messe ich etwa **+38 €** am Tag statt der geplanten +40 bis +90 €. Belegung rund 80 %, Einnahmen rund 170 €, Kosten rund 130 € (geplant etwa 115 €). Der Unterschied ist vor allem die Wartung, die der Hausmeister erst ab Teil F um 30 % senkt. Der Test lässt vorerst +30 zu. 🟡 Nachtrag Teil F: Mit dem Hausmeister-Rabatt sind es **+42 €**, der Test prüft wieder +40 bis +90. Liegt knapp am unteren Rand, Leyla bitte trotzdem ansehen.

**Annahmen des Teams (zur Gegenprüfung, Leyla und Emre):** 🟡
- **E-A1** Komfortwerte der Zimmerstufen (Einfach 35, Standard 55, Komfort 85) und +4 je Meter über der Mindestbreite; der Zustand zählt zur Hälfte mit.
- **E-A2** Soziales: 35 ohne Imbiss, 75 mit laufendem Imbiss (Raum plus Imbisskraft). Im Startteam gibt es noch keine Imbisskraft, der Imbiss bringt also erst mit Teil F Geld.
- **E-A3** Ist der Preis höher als die Zahlungsbereitschaft, bucht der Gast mit der Wahrscheinlichkeit 1 − 3 × (Preis/Bereitschaft − 1), also ab einem Drittel zu teuer gar nicht mehr.
- **E-A4** Ein Bad versorgt 4 Zimmer im selben oder im Nachbar-Stockwerk; die nächstgelegenen Zimmer bekommen es zuerst.
- **E-A5** Die Gäste laufen noch nicht: Sie stehen eine halbe Spielstunde an der Rezeption und dann im Zimmer. Laufwege ⏸ (kommt mit der Grafik).
- **E-A6** Haltestelle und Parkplatz baut man vorerst im Reiter „Außenanlagen“ der Verwaltung; mit Teil G wandern sie auf die kleine Außenkarte. ✅ Mit Teil G erledigt, der Reiter ist wieder weg.
- **E-A7** Verliert ein Gast sein Zimmer (Abriss, kaputt), geht er sofort ohne zu zahlen und bewertet mit 0.
- **E-A8** Die Anreise eines Tages ist aus Startzahl und Tag fest berechnet: Wer dasselbe Spiel neu lädt, bekommt dieselben Gäste.

**Noch nicht drin, kommt mit späteren Teilen:** Preise selbst einstellen (Reiter Preise, Teil H) · Imbisskraft und weitere Rezeptionskräfte einstellen (Teil F) · „3 dringendste Probleme“ mit Sprung-Knopf (Teil H) · laufende Figuren. Die Spielzeit liegt weiterhin im Bauwerk (siehe Abschnitt 5); die Gäste lesen sie über die Spielwelt, ein Umzug bleibt eine Stelle.

---

## 12. Personal und Forschung (DR 9, 10; Zahlenpaket 10, 11)

- **Startteam:** 1 Rezeptionskraft (22 €/Tag), 1 Hausmeister (20 €/Tag), je Stufe 1, mit Name und Eigenschaft (Personalakte, humorvolle Texte von Leyla).
- **Bewerberpool:** 3 Bewerber je Jahreszeit (Rezeption, Hausmeister, Imbisskraft, Forscher gemischt). Eigenschaften fleißig, langsam, gründlich.
- **Einstellen und Entlassen** mit Rückfrage (U9). Aufstieg, Zufriedenheit und Kündigung ⏸ bis 0.6 (zu wenig Spielzeit in 0.4, um sie zu prüfen).
- **Zweite Rezeptionskraft** deckt die Nacht ab.
- **Imbisskraft** (22 €/Tag) nötig für den Imbiss.
- **Forschung:** Grundforschung 0,5 FP je Mitarbeiter und Tag, Forscher im Planungsbüro 3 FP/Tag (Stufe 1, 80 €/Tag). Eine Forschung läuft zur Zeit, sie kostet FP und Geld (beim Start bezahlt).
- **Forschungen in 0.4:** Statik-Grundlagen, Haltestelle Stufe 2, Mauerwerk, Buchhaltung 1, Stahl, Stahlbeton (Zahlenpaket 11). Material-Freischaltung wirkt im Baumenü und Popup.
- **Boost durch Tun:** je 100 m verbautes Holz +5 FP auf Mauerwerk usw. (Zahlenpaket 11).

### 12a. Stand Teil F (09.12.2026, Felix) ✅

**Was jetzt geht:** Das Startteam hat Namen (Doris Klingel an der Rezeption, Erwin Schraube als Hausmeister, Platzhalter bis Leylas Texte kommen). In der Verwaltung gibt es den Reiter **Personal**: das Team mit „Entlassen“ (mit Rückfrage) und 3 Bewerbungen mit „Einstellen“, neue zu jeder Jahreszeit. Eine zweite Rezeptionskraft hält die Rezeption nachts offen, eine Imbisskraft öffnet den Imbiss. Der **Hausmeister** macht die Wartung 30 % billiger und bessert jeden Tag den schlechtesten Raum um 2 % aus. Taste **R** öffnet die **Forschung**: oben die Punkte am Tag nach Herkunft, darunter die 6 Forschungen mit Stand, „Einreihen“ (bezahlt sofort) und „Abbrechen“ (Geld zurück). Mauerwerk, Stahl und Stahlbeton sind im Motel bis zur Forschung grau. Alles wird gespeichert.

**Gemessen (Tests):** Startteam allein schafft 1 Punkt am Tag, Statik-Grundlagen dauert 15 Tage (rund 2 Jahreszeiten). Mit Forscher im Planungsbüro 4,5 Punkte am Tag, Mauerwerk nach 7 Tagen (Prüffall 43 ✅, Ziel „etwa 8 Tage“). Startmotel mit Gästen −52 € am Tag (36 ✅), nach dem ersten Ausbau +42 € (37 ✅, knapp).

**Annahmen des Teams (zur Gegenprüfung, Leyla und Emre):** 🟡
- **F-A1** Fundamente aus Stein gehen auch ohne die Forschung Mauerwerk; sonst ließe sich die Moorlinse am Anfang nicht bebauen. Gesperrt sind Mauerwerk-Stützen, -Wände und -Decken.
- **F-A2** Bewerber: 3 je Jahreszeit, möglichst verschiedene Aufgaben, 20 % kommen mit Stufe 2, 40 % ohne Eigenschaft. Einstellen kostet nichts extra, Entlassen auch nicht.
- **F-A3** Der Hausmeister bessert nur Räume aus, nicht das Tragwerk, und keine kaputten Räume (die braucht die Baufirma). „Gründlich“ wirkt als +15 % auf die Ausbesserung.
- **F-A4** Abbrechen einer Forschung gibt das Geld voll zurück, die Punkte bleiben. Wer eine abgebrochene Forschung voraussetzt, fliegt mit aus der Warteschlange.
- **F-A5** Übung zählt alles, was gerade aus dem Material steht (nicht, was je gebaut wurde); Abreißen nimmt also keine Punkte weg, bringt aber auch keine neuen.
- **F-A6** Das Planungsbüro braucht 2 m je Forscher; ohne Platz forscht ein Forscher nicht (Hinweis im Reiter Personal).

**Noch nicht drin, kommt mit späteren Teilen:** Mauerwerk im Raumfenster (das Raum-Popup baut weiter Holz; Teil H) · zweiter Bautrupp (Reiter Dienstleister, Teil H) · Warnzeichen aus „Statik-Grundlagen“ in der Bau-Vorschau (Teil H) · Preise einstellen nach „Buchhaltung 1“ (Teil H) · Mitarbeiter als Figuren, Personalakte mit Sprüchen (Grafik, Leyla) · Aufstieg, Zufriedenheit, Kündigung ⏸ bis 0.6.

---

## 13. Außenwelt im Kleinen (DR 2.3; OF-035; UI-Konzept 10)

- Knopf **Karte** (Taste M) wechselt in eine **Draufsicht** des eigenen Grundstücks mit Straße davor. Fog of War, Nachbargrundstücke und Straßenausbau ⏸ (spätere Stufe).
- **Bushaltestelle:** 400 €, Popup mit Bild, Preis, Wirkung. Ausbau auf Stufe 2 (+800 €) erst nach Forschung.
- **Parkplatz:** erste 4 Stellplätze 300 €, je weitere 4 200 €, höchstens 20.
- Zurück mit Knopf **Turm** oder Esc. Statusleiste und Meldungen bleiben.

### 13a. Stand Teil G (09.12.2026, Felix) ✅

**Was jetzt geht:** Taste **M** oder der Knopf **Karte** in der Statusleiste zeigt das Grundstück von oben: Motel als Dach, Zufahrt, Gehweg, Landstraße. Klick auf die Haltestelle oder den Parkplatz öffnet ein kleines Fenster mit Wirkung, Preis und „Bauen“. Gebaute Stellplätze sieht man einzeln, belegte mit Auto. Der Knopf heißt dann **Turm**; M oder Esc führen zurück. Statusleiste und Meldungen bleiben sichtbar, die Bauleiste verschwindet solange. Der Reiter „Außenanlagen“ in der Verwaltung ist dafür wieder weg.

**Annahmen des Teams (zur Gegenprüfung, Emre):** 🟡
- **G-A1** Die Karte ist eine schlichte Platzhalter-Zeichnung (Flächen und Linien), keine Pixelgrafik. Grundstück 22 m tief, Motel 6 m tief nah an der Straße, Parkplatz rechts neben dem Motel, Haltestelle auf dem Gehweg vorne links.
- **G-A2** Die Karte pausiert das Spiel nicht (wie die Verwaltung, F-UI-03). Tempo-Tasten gehen weiter.
- **G-A3** Der Knopf „Karte“ sitzt vorerst in der Statusleiste neben „Geld-Ansicht“, nicht unten rechts, weil die Hauptleiste unten erst mit Teil H umgebaut wird.

**Noch nicht drin:** Fog of War, Nachbargrundstücke, Straßenausbau (spätere Stufe) · Bilder im Popup (Grafik).

---

## 14. Bedienung und Oberfläche (UI-Konzept v0.4, Abschnitt 16)

| Teil | In 0.4 | Teil der Arbeit |
|---|---|---|
| Sprachdatei, Tastentabelle | alle Texte und Tasten | A (U5) |
| Hauptmenü | Weiterspielen · Neues Spiel · Sandkasten · Laden · Optionen (nur Auto-Bremse und Währung) · Beenden | B |
| Pause-Menü (Esc) | Weiter · Speichern · Laden · Hauptmenü (ein Speicherplatz, OF-056) | B |
| Statusleiste | Kontostand + Tagesbilanz, Sterne, Belegung, Kalender, Tempo, Menü | B, D, E |
| Baumenü | Gruppen Räume, Tragwerk, Wege (Treppe), Werkzeuge; Kacheln mit Kurzinfo; Schloss für die nächste Forschung | C |
| Raum-bauen-Popup | Material, Standard-Tragwerk, geteilte Teile, Kosten, Bauzeit; Verschieben als zweiter Schritt | C, H |
| Meldungskärtchen | Info, Hinweis, Warnung; stapeln unten rechts; Klick springt hin; Leertaste reihum (Warnungen vor Hinweisen vor Infos) | E |
| Verwaltung | Übersicht, Finanzen, Berichte, Preise, Personal, Dienstleister, Bauaufträge | D, E, F |
| Geld-Ansicht | Gewinn/Verlust je Raum, grün/rot mit ▲▼ | D |
| Karte | Draufsicht mit Popups | G |
| Kontextmenü (Liste) | Einträge nach UI-Konzept 4, Gefährliches unten und rot | H |
| Infofenster mit Reitern | Überblick, Bau, Geld (Bedürfnisse ab 0.6, Versorgung ab 0.5) | H |
| Turmübersicht | rechter Rand, Warnungen als rote Punkte | H |
| Tipp-Kärtchen | vom Hausmeister, abschaltbar | H |

### 14a. Stand Teil H (09.12.2026, Felix) ✅ Hauptumfang

**Was jetzt geht:**
- **Rechtsklick-Menü** als Liste: auf einem Raum „Info“, „Preis…“, „Gleichen Raum daneben bauen“ und unten rot „Abreißen…“ (fragt immer nach); auf einem Bauteil „Info“ und „Statik-Ansicht“; auf einer Baustelle Fortschritt und „Bau abbrechen…“; auf freier Fläche „Raum hier bauen“. Esc oder ein Klick daneben schließt es. Ein Rechtsklick reißt nie selbst etwas ab.
- **Infofenster** eines Raums mit Reitern **Überblick**, **Bau** (Tragwerk, Gewicht, stärkste Auslastung, Zustand) und **Geld** (Einnahmen heute, letzte Tage, Schnitt je Tag, laufende Kosten; nur im Motel).
- **Turmübersicht** oben rechts: der ganze Turm im Kleinen, gelber Rahmen für den sichtbaren Ausschnitt, rote Punkte für Probleme. Klick springt dorthin.
- **Tipp-Kärtchen** von Erwin, dem Hausmeister: zehn Tipps, jeder einmal, sobald die Lage eintritt (kaputtes Zimmer, keine Haltestelle, kein Bad, keine Treppe, Knarzen, knappe Kasse, Buchhaltung erforscht …). „Tipps aus“ schaltet sie ab, im Pause-Menü wieder an.
- **Verwaltung:** Übersicht beginnt mit den **3 dringendsten Problemen** und „Zur Stelle“. Neue Reiter **Preise** (nach „Buchhaltung 1“: Preis je Zimmerart in 5-€-Schritten, daneben, was die Gästeklassen höchstens zahlen) und **Dienstleister** (Baufirma mit Bauaufträgen, zweiten Bautrupp für 40 € am Tag mieten, Wartung und Reinigung).
- **Zweiter Bautrupp:** baut den nächsten Auftrag gleichzeitig, wenn er nicht an derselben Stelle baut.
- **Statik-Grundlagen** wirkt: In der Raum-Vorschau stehen rote Warnzeichen mit Prozent an den Stellen, die überlastet wären, und das Raumfenster nennt sie. Vorher steht nur „⚠ Das wird knapp“; auch die Bauteil-Vorschau zeigt im Motel erst danach Zahlen.
- **Mauerwerk im Raumfenster:** Räume bauen ihr Tragwerk aus dem Material, das unten gewählt ist, wenn es erforscht ist; sonst aus Holz.

**Gemessen (Prüffall 46):** Feste Bauliste (Haltestelle, Reparatur, Mauerwerk einreihen, eine Rezeptionskraft dazu, dann Zimmer und Bäder, gebaut wird, solange 300 € übrig bleiben), sechs Startzahlen: nach 28 Tagen 8–9 Zimmer, Mauerwerk erforscht, keine Pleite, im Mittel rund +250 € auf dem Konto. **Hinweis an Leyla:** Das ist knapp. Die letzte Woche (Winter) liegt bei einigen Startzahlen im Minus (bis −43 € am Tag). Z4 ist damit gerade so erfüllt; Stellschrauben wären Winter-Anreise oder Reinigungskosten.

**Annahmen des Teams (zur Gegenprüfung, Emre und Leyla):** 🟡
- **H-A1** Prüffall 46 nutzt die oben genannte feste Bauliste als „ordentlichen Spieler“ (Leyla).
- **H-A2** Der zweite Bautrupp darf nur gleichzeitig bauen, wenn sein Auftrag mindestens 1 m vom vorherigen entfernt ist (sonst teilen sie sich Stützen). Er kostet 40 € am Tag (Zahlenpaket N3), Gruppe Dienstleister, jederzeit abbestellbar.
- **H-A3** Eigene Preise: zwischen halbem und doppeltem Grundpreis, in 5-€-Schritten. Wer schon wohnt, zahlt seinen alten Preis (Leyla).
- **H-A4** Der Reiter „Bauaufträge“ steckt im Reiter „Dienstleister“ (Baufirma mit ihren Aufträgen), damit die Verwaltung nicht zu viele Reiter hat. Die Baustellenliste unten links bleibt (Emre).
- **H-A5** „Raum hier bauen“ schlägt 3 m Breite vor; andere Breiten mit dem Werkzeug „Raum“.
- **H-A6** Das Raum-Tragwerk nimmt das unten gewählte Material, wenn es Stützen und Decken kann und erforscht ist. Ein eigener Material-Schalter im Raumfenster kommt mit dem Umbau der Hauptleiste.
- **H-A7** Tipps spricht Erwin, der Hausmeister; Wortlaut in `Daten/tipps.json` (Leyla prüft den Ton). Was schon gesehen wurde, merkt sich das Spiel für den Spieler, nicht im Spielstand. Kasse „knapp“ ab unter 500 €.
- **H-A8** Reihenfolge der dringendsten Probleme: Einsturzgefahr, Minus, kaputter Raum, unerreichbarer Raum, weitergezogene Gäste, Zimmer ohne Bad, Abnutzung unter 40 %. Jede Art höchstens einmal.
- **H-A9** Stützen im Raumfenster werden mit Knöpfen verschoben (◀ ▶ in 1-m-Schritten, ✕ weglassen, „+ Stütze“ in die größte Lücke, „Standard“), nicht mit der Maus in der Szene gezogen. Mindestens 2 Stützen; die Decke läuft immer über die ganze Breite, ob ein Überstand hält, rechnet die Statik. Ziehen mit der Maus kann mit der Grafik nachkommen (Emre).
- **H-A10** Ansichten in 0.4: Normal, Statik, Geld (nur im Motel). Der Knopf „Ansicht ▾“ oben ersetzt die Knöpfe „Statik (T)“ und „Geld-Ansicht“. T antippen springt zuerst zur Statik. „Verformung (V)“ bleibt als eigener Knopf.

**Nachtrag 09.12.2026 (Felix):** Nach dem UI-Konzept 3.3 zeigen die Warnzeichen in der Raum-Vorschau **keine Zahlen**, nur die Stelle („⚠ Hohe Belastung: Decke/Boden“). Die zuerst gebaute Prozentanzeige ist wieder entfernt. Die Bauteil-Vorschau (Stütze, Träger …) zeigt nach „Statik-Grundlagen“ weiter Prozent, wie die Statik-Ansicht.

**Reste von Teil H, nachgezogen am 09.12.2026:** ✅ Stützen im Raumfenster verschieben (7.3 Punkt 3, H-A9) · ✅ Ansichten-Auswahl mit T antippen/halten und Knopf „Ansicht ▾“ (D-A7, Nachtrag Teil A, H-A10) · ✅ Testlast nur im Sandkasten.

✅ Hauptleiste unten nach UI-Konzept 2 B: Gruppen Räume, Tragwerk, Wege (Treppe), Werkzeuge; rechts Karte, Verwaltung, Forschung (G-A3 damit erledigt, H-A11) · ✅ Infofenster anheften (H-A12).

- **H-A11** Im Sandkasten zeigt die Hauptleiste nur Tragwerk und Werkzeuge (Testlast unter Werkzeuge), ohne Karte, Verwaltung, Forschung. Ein Klick auf eine Gruppe wählt ihr zuletzt benutztes Werkzeug. Kacheln mit Bildern und Schloss-Symbol kommen mit der Grafik (Emre).
- **H-A12** Das angeheftete Infofenster zeigt den Stand beim Anheften (es rechnet nicht mit) und hat keine Knöpfe zum Reparieren oder Abreißen. Es steht links neben dem normalen Infofenster; es gibt höchstens eins (Emre).

**Noch nicht drin:** Bilder und Pixelgrafik (Grafik) · Stützen mit der Maus ziehen (H-A9).

### 14b. Stand Grafik (09.12.2026, Emre) ✅

**Was jetzt zu sehen ist:** Das Motel sieht aus wie die freigegebene Probegrafik OF-028 (gleiche Farben, gleiches warmes Licht mit Lampen- und Ofenschein, 1 m = 32 Bildpunkte).
- **Alle 9 Raumarten** sind eingerichtet: Zimmer Einfach (Einzelbett, Holzofen, Nachttisch), Standard (breiteres Bett, Schrank, Teppich), Komfort (Fenster mit Vorhang, Sessel, zwei Nachttische, große Pflanze), Rezeption (Tresen mit Klingel, Gästebuch, Kasse, Schlüsselbrett, Uhr, Sitzbank, Prospektständer), Treppe, Gemeinschaftsbad (Kabinen, Waschbecken mit Spiegel, Dusche), Abstellraum (Regale, Kisten, Mopp, Farbeimer, Leiter), Imbiss (Theke mit Fritteuse, Menütafel, Kühlschrank, Hocker, Tischchen), Planungsbüro (Zeichentisch mit Bauplan, Aktenschrank, Schreibtisch).
- **Jede Breite** von der Mindestbreite bis 10 m hat ihr eigenes Bild (breitere Räume bekommen mehr Möbel), darüber wird mit Wand verlängert. **Zwei Einrichtungen** je Raumart, damit nebeneinanderliegende Zimmer nicht gleich aussehen.
- **Zustand sichtbar** in vier Stufen: neu (ab 75 %), gebraucht (ab 40 %; so sieht das Startmotel aus), verwittert (Flecken, abgelöste Tapete, Spinnweben, Moos, Kakerlake) und kaputt (Loch in der Wand, Eimer unter dem Tropfen, Ofen kalt, Licht aus, Bett eingesackt, Stuhl umgekippt). Die Möbel bleiben dabei an ihrem Platz.
- **Gäste:** 8 Rucksacktouristen (Rucksack, teils Isomatte, Mütze, kurze Hose) und 8 Standardgäste (Koffer, teils Krawatte), mit dunkler Kontur, damit sie vor jeder Tapete lesbar sind.
- **Bauteile** je Material mit eigener Oberfläche (Holzmaserung, Ziegel, Stahlprofil mit Nieten, Beton), Decke mit Dielen, Platte, Zwischenboden mit Balken und Verkleidung. **Baustelle:** Rohbau mit Baugerüst und Absperrband statt Streifen. **Umgebung:** Erde mit Steinchen, Grasnarbe, Hügel mit Nadelbäumen hinter dem Motel.
- **Raumnamen** stehen mit Grafik klein oben im Raum; die Geld-Ansicht färbt das Bild rot oder grün ein.

**Wie es gebaut ist:** Ein Zeichenprogramm (`werkzeuge/grafik/`, Anleitung in `LIESMICH.md`) erzeugt alle Bilder aus den Spieldaten; gleiche Eingabe gibt immer gleiche Bilder. Im Spiel liest `Grafiksatz` das Bildverzeichnis, `BauAnsicht.Grafik` zeichnet damit. Fehlt ein Bild, zeichnet das Spiel den alten Platzhalter. `pruefen.cmd` und `Sandkasten_starten.cmd` lesen neue Bilder automatisch in Godot ein. Der Test `GrafikTests` meldet, wenn eine neue Raumart, Gästeklasse oder ein neues Material noch keine Grafik hat.

**Annahmen (zur Gegenprüfung):** 🟡
- **Gr-A1** Etwas heller als die Probe (Grundlicht 0,42 statt 0,33), damit man im Spiel Möbel und Gäste gut erkennt. Verwittert und kaputt sind dunkler.
- **Gr-A2** Welche Einrichtung ein Raum bekommt, entscheidet seine Nummer (gerade/ungerade). Die Zustandsstufen-Schwellen (75 % / 40 %) sind reine Anzeige und stehen im Bildverzeichnis, nicht in den Spielregeln.
- **Gr-A3** Gäste schauen an der Rezeption nach links, im Zimmer je nach Nummer. Laufwege bleiben ⏸ (E-A5).
- **Gr-A4** Kein Dach und kein „MOTEL“-Schild in 0.4: Das Dach müsste das Spiel als Bauteil kennen (Statik); kommt mit einer späteren Stufe.

**Noch nicht drin:** ⏸ Bilder in der Hauptleiste und Schloss-Symbol (H-A11), Mitarbeiter als Figuren, Laufanimation, Moos auf Bauteilen, Tag und Nacht. Stützen mit der Maus ziehen (H-A9) bleibt offen.

**Gegenprüfung Felix (Technik) ✅ 09.12.2026:** Code gegen Richtlinie durchgesehen. Darstellung entscheidet keine Spielregel; Grafiksatz hat eine Aufgabe und bekommt alles aus dem Verzeichnis; keine neuen Spielertexte; Platzhalter bleiben als Rückfall. Befund 1: Godot braucht eingelesene Bilder, sonst fehlen sie nach frischem Herunterladen → Einlese-Schritt in beiden Startdateien ergänzt. Befund 2: Zufallszahlen in Möbeln hingen teils vom Zustand ab (Möbel wären beim Altern verrutscht) → behoben, jede Möbelfunktion verbraucht in jedem Zustand gleich viele. Speicherbedarf der Bilder rund 40 MB im Grafikspeicher, für PC unkritisch. `pruefen.cmd`: PRUEFUNG OK (232 Tests).

---

## 15. Spielstand

- Speichert zusätzlich: Kalender, Kasse mit Buchungen, Kredit, Räume, Baustellen, Gäste, Personal, Forschung, Außenanlagen, Bewertung, Ruf, Startzahl.
- **Rückwärtskompatibel:** Ein Spielstand aus 0.3 lädt weiter als Sandkasten.
- Ein Speicherplatz (OF-056); mehrere Plätze ⏸.

---

## 16. Prüffälle (automatische Tests im Kern)

| Fall | Prüft | Erwartung |
|---|---|---|
| 30 | Kalender | 7 Tage = 1 Jahreszeit, 28 Tage = 1 Jahr, Tagesabschluss genau einmal je Tag auch bei 4× |
| 31 | Startmotel | 5 Räume, Zustand 60 %, Statik ohne Warnung |
| 32 | Raum setzen | Mindestbreite, Decke darunter, keine Überlappung, Treppe nötig ab 1. OG |
| 33 | Geteiltes Tragwerk | Nachbarzimmer billiger als Einzelzimmer, nie teurer als Tabellenwert |
| 34 | Baufirma | Reihenfolge, Bauzeit je Material, Höhenaufschlag, Teil zählt erst fertig für die Statik |
| 35 | Zustand | Tragkraft bei 60 % = 80 %, Alterung je Jahr, Reparaturkosten |
| 36 | Kasse | Startmotel ohne Ausbau: −40 bis −60 € am Tag (Ziel Z2) |
| 37 | Erster Ausbau | Rechenprobe 7.4: 2.360 € kaufbar, danach +40 bis +90 € am Tag |
| 38 | Kredit und Pleite | Rahmen, Zinsen je Jahreszeit, Warnungen Tag 1/4/6, Pleite Tag 7, „ohne Pleite“ |
| 39 | Anreise | Bus bei 3★ im Frühling ≈ 3 Interessenten am Tag (Mittel über 100 Tage mit fester Startzahl) |
| 40 | Rezeption | nachts kein Check-in, 12 je Kraft und Tag |
| 41 | Bad | 5. Zimmer am selben Bad gilt als mangelhaft |
| 42 | Zufriedenheit, Bewertung, Ruf | Eckwerte 30/50/65/80, Ruf-Weg von 2,0 auf 3,0 in rund 58 Tagen |
| 43 | Personal, Forschung | Grundforschung, Forscher 3 FP, Mauerwerk mit Forscher nach ≈ 8 Tagen |
| 44 | Schwierigkeit | Startgeld, Kreditrahmen, Pleite-Frist je Grad |
| 45 | Spielstand | Speichern und Laden ergibt denselben Zustand; 0.3-Spielstand lädt |
| 46 | Ziel Z1/Z4 | Spielsimulation „ordentlicher Spieler“ (feste Bauliste) über 28 Tage: im Plus, 8–12 Zimmer möglich · ✅ gemessen: 8–9 Zimmer, Mauerwerk erforscht, im Mittel rund +250 € (knapp, siehe 14a) |

Dazu wird die **Eingabeprobe** um jeden neuen Bedienschritt erweitert (Raum bauen, Popup, Verwaltung, Karte, Kontextmenü, Pause-Menü).

---

## 17. Prüfung Emre (Verständlichkeit, Bedienung) ✅ 09.12.2026

| # | Befund | Erledigt |
|---|---|---|
| E-01 | Der Plan nannte die Teile A–H nur mit Fachwörtern. Abschnitt 3 sagt jetzt je Teil, was man danach spielen kann. | ✅ |
| E-02 | „Bau abbrechen“ und „Raum abreißen“ müssen zeigen, wie viel Geld zurückkommt (U9). | ✅ in 7.2 und 8, im Popup der Rückfrage |
| E-03 | Gäste, die weiterziehen, könnten viele Meldungen erzeugen. Jetzt einmal am Tag gesammelt. | ✅ 11.2 |
| E-04 | Leertaste soll nach UI-Konzept 7 Warnungen vor Hinweisen vor Infos anspringen; 0.3 springt nach Zeit. In 0.4 umstellen. | ✅ 14 |
| E-05 | Ohne Wegfindung könnten Gäste durch Wände laufen. Für 0.4 als Platzhalter in Ordnung, aber ehrlich als ⏸ vermerken. | ✅ 11.2 |

## 18. Prüfung Leyla (Spielregeln, Zahlen) ✅ 09.12.2026

| # | Befund | Erledigt |
|---|---|---|
| L-01 | Ohne Moor am Startgrundstück wird das Fundament aus Z3 nie gebraucht. Moorlinse ergänzt. | ✅ 5 |
| L-02 | Fall 36 prüft das Ziel −50 €/Tag; mit Rechenprobe 7.4 abgeglichen (Löhne 42 + Pacht 10 + Wartung 7,5 + 13 + 2 = 74,5; Einnahmen ≈ 21). | ✅ |
| L-03 | Aufstieg und Kündigung von Personal brauchen mehrere Jahreszeiten Spielzeit; in 0.4 nicht prüfbar. ⏸ bis 0.6 vorgeschlagen. | ✅ 12 |
| L-04 | Rückgabe beim Abriss und Bauabbruch steht nicht im Zahlenpaket. Als Annahme A4 vermerkt, Nachtrag im Zahlenpaket v0.4. | 🟡 A4 |
| L-05 | Sauberkeit hat in 0.4 keine Folgen; Schmutzfaktor wirkt nur auf Reinigungskosten. Genügt für 0.4. | ✅ 9 |

---

## 19. Annahmen des Teams und Fragen an Norman

**Annahmen (Team entscheidet, Norman kann widersprechen):**

| Nr. | Annahme |
|---|---|
| A1 | Grundstück 30 m, Startboden Lehm mit Moorlinse |
| A2 | Raumhöhe fest 3 m, Fenster in 0.4 = Raum an der Gebäudekante |
| A3 | Gäste ohne echte Wegfindung (Platzhalter) |
| A4 | Abriss gibt 30 % des Ausbaus zurück; Bauabbruch: Ungebautes 100 %, Gebautes 50 % |
| A5 | Personal-Aufstieg und Kündigung ⏸ bis 0.6 |
| A6 | Wetter und Temperatur in der Statusleiste ⏸ |

**Fragen an Norman (Runde 1, zwei Punkte):** beantwortet am 09.12.2026: „1. Ja 2. Ja“, beide Vorschläge gelten.

| Nr. | Frage | Vorschlag |
|---|---|---|
| F1 ✅ | **Sandkasten behalten?** Der Bau-Sandkasten aus 0.1–0.3 (alles frei, kein Geld, sofort gebaut, Beispielbauten) bleibt als eigener Eintrag im Hauptmenü. | **Ja**, als „Sandkasten“ im Hauptmenü. Gut zum Ausprobieren und für unsere Tests |
| F2 ✅ | **Forschung in 0.4:** Laut Plan kommt der große Forschungsbaum erst in 0.7. Ohne Forschung gibt es in 0.4 aber nur Holz. | **Einfache Liste** mit den 6 ersten Forschungen in der Verwaltung; der richtige Baum kommt in 0.7 |

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 09.12.2026 | Erste Fassung nach Normans Freigabe von 0.4; Umbau nach Code-Richtlinie als Teil A; Prüfung Emre und Leyla eingearbeitet |
| 1.0 | 09.12.2026 | Norman: F1 ja (Sandkasten im Hauptmenü), F2 ja (einfache Forschungsliste). Teil A fertig, Teil B beginnt |
| 1.1 | 09.12.2026 | Teil B und C fertig (Abschnitte 5a und 9a); Annahmen C-A1 bis C-A4 zur Gegenprüfung, Messung zum Startmotel für Leyla |
| 1.2 | 09.12.2026 | Teil D fertig (Abschnitt 10a); Annahmen D-A1 bis D-A8 zur Gegenprüfung |
| 1.3 | 09.12.2026 | Teil E fertig (Abschnitt 11a); Annahmen E-A1 bis E-A8 und Prüffall 37 zur Gegenprüfung; Zwischenprüfung durch Norman steht aus |
| 1.4 | 09.12.2026 | Teil F fertig (Abschnitt 12a); Annahmen F-A1 bis F-A6 zur Gegenprüfung |
| 1.5 | 09.12.2026 | Teil G fertig (Abschnitt 13a); Annahmen G-A1 bis G-A3 zur Gegenprüfung |
| 1.6 | 09.12.2026 | Teil H Hauptumfang fertig (Abschnitt 14a); Prüffall 46 gemessen; Annahmen H-A1 bis H-A8 zur Gegenprüfung; Reste aufgelistet |
| 1.7 | 09.12.2026 | Teil-H-Reste: Stützen verschieben, Ansichten-Auswahl, Testlast nur im Sandkasten; Annahmen H-A9, H-A10; Warnzeichen ohne Zahlen nach UI-Konzept 3.3 |
| 1.8 | 09.12.2026 | Hauptleiste nach UI-Konzept, Infofenster anheften; Annahmen H-A11, H-A12. Teil H damit bis auf Grafik vollständig |
| 1.9 | 09.12.2026 | Grafik (Emre): Pixelgrafik für alle Raumarten, Gäste, Bauteile, Baustelle, Umgebung (Abschnitt 14b); Annahmen Gr-A1 bis Gr-A4; Gegenprüfung Felix |
