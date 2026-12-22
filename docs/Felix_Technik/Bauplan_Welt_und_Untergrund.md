# Bauplan Paket „Welt und Untergrund“

**Fassung 1.0 · 21.12.2026** · Geschrieben: Felix (Technik) · Gegengeprüft: Leyla (Inhalt, Zahlen) ✅ · Bilder: Emre · Freigabe: Norman ✅ 21.12.2026 („Freigeben, loslegen“)

**Grundlage:** Konzept repo docs/Leyla_Inhalt/Konzept_Welt_und_Untergrund.md Fassung 0.2. Norman hat am 21.12.2026 entschieden: R29-1 Umfang „Ja, so“ ✅, R29-2 Funde „Ausstellen oder verkaufen“ ✅. R30 Grundwasser „je Karte verschieden“ ✅.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

## 1. Worum es geht (für Norman)

Der Boden wird ein eigener Spielteil. In jedem Spiel liegt er anders, und unter der Erde sieht man nur, was man erbohrt oder ausgegraben hat. Man kann bis zu fünf Geschosse tief bauen, findet dabei ab und zu etwas und nutzt den Platz unten für eine Tiefgarage und große Technik.

## 2. Teile

| Teil | Inhalt | Wer |
|---|---|---|
| A | **Bodenerzeugung:** neue Bodenarten Kies und Sand. Je Abschnitt (6–14 m) 3–5 Schichten bis ≈ 15 m, darunter Fels. Regeln: unter dem Motel oben nie Moor, je Karte 1–2 Moorlinsen, die Felstiefe streut von 4 bis 12 m. Alles aus der Startzahl, Werte in boden.json | Felix, Zahlen Leyla |
| B | **Verdeckt (Fog of War):** Bodenkarte merkt aufgedeckte Felder (1 m × 1 m). Aufgedeckt wird durch Bohrung (Säule), Graben (Grube + 1 m Rand) und die Forschung „Bodengutachten“ (5-m-Streifen). Steht im Spielstand. Bodenansicht zeigt nur Aufgedecktes | Felix, Bild Emre |
| C | **Tiefe Keller −1 bis −5:** Raumplan erlaubt Stockwerke bis −5. Ein Geschoss geht nur unter einem fertigen darüber. Forschung je Tiefe (siehe 4.). Aushub = Meter × Faktor der Schicht in der Tiefe × (1 + 0,5 je Geschoss unter −1). Wegenetz: Treppe und Aufzug reichen nach unten. Statik: Ein Fuß über einem Keller zählt weiter als Fundament (R26-1), die Tragkraft kommt aus der Schicht unter dem tiefsten Keller | Felix |
| D | **Funde:** Je neu gegrabenem Meter eine Chance nach Schicht und Tiefe (funde.json). Meldung mit Bild und zwei Knöpfen: **Ausstellen** (Raumart „Vitrine“, 1 m, Ruf +, Freizeit + in der Nähe) oder **Verkaufen** (einmalig Geld). Ölader nur verkaufen. Funde im Spielstand | Leyla, Felix |
| E | **Tiefgarage:** Raumart ab −1, ab 8 m breit. Je 2 m ein Stellplatz, der bei „Anbindung“ mehr zählt als einer auf dem Parkplatz. Forschung „Parkservice“ (1 Kraft, Komfort +) | Leyla, Felix |
| F | **Facility-Bereich:** Technikraum nur unten, 2 Plätze je Meter statt 1 | Felix |
| G | **Grundwasser** (R30 ✅ „je Karte verschieden“): Je Karte liegt der Grundwasserspiegel zufällig zwischen −2 und −5 (aus der Startzahl) und ist verdeckt wie der Boden; eine Bohrung zeigt ihn. Ein Kellerraum unter dem Spiegel ist ohne „Wasserhaltung“ nicht baubar; mit ihr braucht er eine Pumpe (Einbau im Technik-/Facility-Raum, 1 kW je Raum darunter). Fällt der Strom aus, läuft der Raum voll und ist gesperrt, bis wieder Strom da ist | Felix |
| H | **Bilder:** Kies, Sand, Schichtgrenzen, verdeckter Boden („?“), Funde (5 kleine Bilder), Vitrine, Tiefgarage mit Autos, Facility | Emre |
| I | **Balance:** 3 Jahre auf 6 Karten. Ziel: Karten fühlen sich verschieden an (Fundamentkosten streuen), aber keine Karte ist unspielbar; Funde bringen im Schnitt höchstens 10 % des Bau-Geldes | Leyla, Felix |

## 3. Zahlen (Vorschlag Leyla, in Dateien)

| Boden | Trägt (kN/m²) | Aushub-Faktor | Setzt sich |
|---|---|---|---|
| Fels | 1000 | 2,0 (mit Felsbohrer 1,0) | nein |
| Kies | 400 | 1,1 | nein |
| Lehm | 180 | 1,2 | wenig |
| Sand | 220 | 1,0 | wenig; Grube ab −2 nur mit „Verbau“ |
| Moor | 50 | 1,5 | ja (wie heute) |

## 4. Forschung „Untergrund“ (neues Thema)

| Forschung | Punkte | Geld | Braucht | Bringt |
|---|---|---|---|---|
| Bagger 1 | 10 | 200 € | Mauerwerk | Keller −2 |
| Verbau | 12 | 250 € | Bagger 1 | −3, Sandgruben sicher |
| Bodengutachten | 8 | 150 € | Bagger 1 | 5-m-Streifen aufdecken (150 € je Streifen) |
| Wasserhaltung | 15 | 300 € | Verbau | Keller unter dem Grundwasser (mit Pumpe) |
| Felsbohrer | 15 | 350 € | Verbau | −5, Fels zum normalen Preis |
| Parkservice | 10 | 200 € | Bagger 1 | Parkservice in der Tiefgarage |

## 5. Prüffälle (neu ab 106)

| Nr. | Was geprüft wird |
|---|---|
| 106 | Gleiche Startzahl → gleicher Boden; 100 Startzahlen: nie Moor oben unter dem Motel, Felstiefe 4–12 m |
| 107 | Verdeckt: vor der Bohrung unbekannt, nach Bohrung die Säule bekannt, nach dem Graben die Grube + 1 m; bleibt nach Laden |
| 108 | Keller −2 nur mit „Bagger 1“ und unter fertigem −1; Aushub mit Tiefenzuschlag |
| 109 | Statik: Fuß über Keller −3 trägt wie auf der Schicht unter −3 |
| 110 | Fund: Ausstellen hebt den Ruf, Verkaufen bucht Geld; Öl lässt sich nicht ausstellen |
| 111 | Tiefgarage zählt bei Anbindung mehr als Parkplatz; Parkservice hebt Komfort |
| 112 | Facility: 2 Plätze je Meter, nur unter der Erde |
| 113 | Balance 3 Jahre, 6 Karten |

## 6. Annahmen (Team, bis Norman anders entscheidet)

- **W1** Funde liegen nicht fest im Boden, sondern werden beim Graben gewürfelt (aus Startzahl und Stelle, also beim Neuladen gleich).
- **W2** Eine Vitrine gibt Ruf +0,05 (höchstens 3 Vitrinen zählen) und Freizeit +10 im Umkreis von 15 Wegmetern.
- **W3** Alte Spielstände behalten ihren Boden (Lehm mit Moorlinse) und gelten als ganz aufgedeckt.
- **W4** Kellergeschosse bleiben 3 m hoch wie oben.
- **W5–W7 von Norman bestätigt (21.12.2026, „Passt“) ✅**
- **W5** (Felix, 21.12.) Die Tabelle in 4. nennt −4 nicht: −4 braucht wie −5 den „Felsbohrer“. Steht in raumarten.json („tiefen“) und lässt sich dort ändern.
- **W7** (Felix, 21.12.) Die Pumpe steckt im Kellerraum selbst (+1 kW auf seinen Strombedarf), nicht als eigener Einbau im Technikraum. Grund: Ein Raum, der vollläuft, soll genau dort zeigen, warum. Kann später ein Einbau werden.
- **W6** (Felix, 21.12.) Ein Fuß über dem Keller zählt jetzt ab dem echten Kellerboden (−1 = 3 m statt bisher 1 m Fundamenttiefe), so wie Teil C es verlangt.

## 7. Reihenfolge

A → B → C → (R30) G → D → E → F → H → I. Nach jedem Teil Prüfung, Commit, PR; Exe nach dem Paket.

## 8. Umsetzungsstand

| Teil | Stand | Notiz |
|---|---|---|
| A | ✅ 21.12. | `Boden/Bodenerzeuger.cs`, Werte `Daten/boden.json`; Kies und Sand in statikregeln.json, Kies im Keller-Aushub 1,1. Prüffall 106 (BodenErzeugungTests). Felix gebaut, Leyla Zahlen gegengeprüft. Die Moorlinse liegt weiter rechts vom Motel, darunter jetzt die normale Schichtfolge statt Lehm |
| B | ✅ 21.12. | Bodenkarte merkt Felder 1 m × 1 m (Bitfeld je Meter, im Spielstand „aufgedeckt“). Bohrung = Säule bis Bohrtiefe, fertiger Kellerraum = Grube + 1 m Rand (Raumplan.Ausheben → Grundstueck.Graben). Alte Stände ohne Feld = alles bekannt (W3). Ansicht zeichnet nur Aufgedecktes. Gutachten kommt mit der Forschung in Teil C. Prüffall 107 (BodenVerdecktTests). Felix gebaut, Emre Ansicht geprüft (Probefoto `--graben=`) |
| C | ✅ 21.12. | Forschungsthema „Untergrund“ (Bagger 1, Verbau, Bodengutachten, Wasserhaltung, Felsbohrer; Parkservice folgt mit E). Kellerregeln: tiefstes Geschoss −5, Forschung je Geschoss, darüber fertiger Kellerraum auf ganzer Breite, Sand ab −2 nur mit Verbau, Aushub × (1 + 0,5 je Geschoss unter −1), Fels mit Felsbohrer Faktor 1. Statik: Bauwerk.KellerTiefe → Gründung ab Boden des tiefsten Kellers. Werkzeug „Bodengutachten“ (5-m-Streifen bis 15 m, 150 €). Prüffälle 108/109 (KellerTiefTests). Probefoto `--keller=x,n`. Felix gebaut, Leyla Regeln gegengeprüft |
| G | ✅ 21.12. | Spiegel je Karte 3–14 m (boden.json, aus der Startzahl; alte Stände ohne Grundwasser). Raum reicht ins Wasser, wenn sein Boden tiefer liegt. Ohne „Wasserhaltung“ nicht baubar; mit ihr +1 kW Pumpe (Versorgungssystem.Zusatzstrom/Bedarf). System `Versorgung/Grundwasser.cs`: ohne Pumpenstrom Raum.Ueberflutet (gesperrt, Meldung), mit Strom wieder trocken. Ansicht: blaue Linie in aufgedeckten Feldern, Wasser im Raum; Bohrung meldet den Spiegel. Tests GrundwasserTests. Felix gebaut, Leyla gegengeprüft |
| D | ✅ 21.12. | `Welt/Funde.cs` (Fundbuero, ISpielsystem) + `Daten/funde.json`: Ölader, Artefakt, Fossil, Münzschatz, Tonscherben mit Chance je neu ausgehobenem Meter (nach Boden und Tiefe, W1 fest aus Startzahl/Stelle). Fenster „Fund beim Graben“: Ausstellen / Verkaufen (Öl nur verkaufen). Raumart „Vitrine“ (1 m, 120 €): Ruf +0,05 je bestückte Vitrine (max. 3, Bewertungssystem.RufWirksam), Freizeit +10 für Zimmer bis 15 Wegmeter (W2). Spielstand „funde“. Prüffall 110 (FundeTests). Bild Vitrine gezeichnet (Emre). Felix gebaut, Leyla Werte gegengeprüft |
| E | ✅ 21.12. | Raumart „Tiefgarage“ (nur Keller, ab 8 m, 600 €; Raumart.NurKeller): 1 Stellplatz je 2 m (Gaestesystem.Stellplaetze = Parkplatz + Tiefgarage), Anbindung +25 statt +15. Forschung „Parkservice“ + Rolle „parkservice“ (Arbeitsplatz in der Tiefgarage): mit Kraft und Tiefgarage Komfort +5 für alle Gäste (Spielwelt.Parkservice). Bild mit Autos (Emre). Prüffall 111 |
| F | ✅ 21.12. | Facility-Bereich = Technikraum unter der Erde: 2 Plätze je Meter (einbauten.json facilityPlatzJeMeter, Einbauregeln.PlaetzeJeMeter). Prüffall 112 (TiefgarageTests) |
| H | ✅ 21.12. | Bilder: Kies-/Sand-Muster, Schichtgrenzen, verdeckter Boden als blasses „?“ je 5×5 m, Fund-Bilder (werkzeuge/grafik/funde.py → grafik/funde.png) im Fundfenster und in der Vitrine. Emre zeichnet, Felix prüft (Probefoto) |
| I | ✅ 21.12. | Balance: Prüffall 105 (3 Jahre, 6 Karten, neuer Boden) grün; Prüffall 113 (Balance10Tests): Aushub −1/−2 streut 16 %, Funde Ø 2,8 % des Bau-Geldes. Bericht docs/Leyla_Inhalt/Balance_Welt_und_Untergrund.md. Leyla misst, Felix prüft |
| R31 | ✅ 22.12. | **Ausstellungsraum** (Norman R31: erst eigener Raum, Skylobby später): Raumart 4 m, 450 €, auch im Keller; 4 Plätze, wird vor den Vitrinen gefüllt; Ruf +0,06 je Fund (bis 8 Funde), Freizeit +15 in 25 Wegmetern (funde.json „ausstellung“). Fundbuero.FundeIn, Bild mit 4 Glaskästen, Funde erscheinen darin. Prüffall 114 (FundeTests). Felix baut, Leyla prüft Werte, Emre Bild |
| Fundliste | ✅ 22.12. | **Norman 22.12.: alle 10 Vorschläge übernommen**, dazu Inventar und Plätze: Behaltene Funde liegen im Inventar (Verwaltung → Inventar, dort auch verkaufen). Vitrine (1 Platz) und Ausstellungsraum (4 Plätze) sind anfangs leer; im Infofenster-Reiter „Ausstellung“ legt man per Plus einen Fund hinein, Klick nimmt ihn heraus. Ruf-Faktor (Mammutzahn ×1,5, Dinosaurierknochen ×3). Blindgänger: Räumdienst 300 €, Baustelle ruht 24 Std. (**Annahme W8:** die ganze Baustelle, nicht nur der Keller). Funde Ø 5,5 % des Bau-Geldes (Prüffall 113). Prüffälle 114, 115. Felix baut, Leyla prüft Werte, Emre Bilder |
| Fund-Pop-up | ✅ 22.12. | **Norman 22.12.:** W8 ersetzt – bei einem Blindgänger ruht **nur die Kellerbaustelle**, alles andere wird weitergebaut. Jeder Fund öffnet ein Fenster mit kurzer Geschichte und Auswahlknöpfen; über den Knöpfen erscheinen nach kurzer Wartezeit die Auswirkungen (grün = bringt etwas, rot = kostet etwas). Normale Funde: Ins Inventar · An Händler verkaufen · Auf dem Schwarzmarkt verkaufen (Startwerte: ×1,6 Preis, 30 % Risiko: Strafe in Höhe des Werts und Ruf −0,2 für 7 Tage). Blindgänger: Räumdienst 300 € (24 Std.) oder Express 700 € (6 Std.) – **Norman 22.12.: Vorschlag A bestätigt ✅**. Werte in funde.json „markt“. Prüffälle 116, 117. Felix baut, Leyla prüft Texte und Werte, Emre prüft das Fenster |
