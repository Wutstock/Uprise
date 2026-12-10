# Bauplan Stufe 0.1 – Bau-Sandkasten

**Fassung:** 0.5 · **Datum:** 08.12.2026 · **Rolle:** Felix (Entwicklung) · **Prüfung:** Emre (Verständlichkeit) ✅, siehe Abschnitt 10
**Status:** ✅ freigegeben von Norman am 08.12.2026 („Beides ja“: Plan, F1 und F2 wie vorgeschlagen). Umsetzung läuft.
**Grundlage:** Designreferenz v0.19 (Abschnitte 0, 1.5, 1.8, 3.1, 3.2, 5.7, 12, 13, 14), `Zahlenpaket_v0_2.md` (Abschnitte 2, 3.1, 3.2), `Foto-Checkliste.md`, Rollenakte Felix v2.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Stufe 0.1 ist ein **leeres Baugelände zum Ausprobieren**. Du kannst dort Stützen, Träger, Decken und Wände aus Holz, Mauerwerk, Stahl und Stahlbeton setzen und wieder löschen. Verschieben gibt es noch nicht: Man löscht und setzt neu. Du kannst deinen Bau speichern und wieder laden.

Das Ziel ist, dass du **das Raster im Spiel siehst und fühlst**: Ist 1 Kästchen = 1 Meter gut lesbar? Wirkt ein Stockwerk mit 3 Kästchen richtig hoch? Reichen 25-cm-Schritte für Stützen und Träger?

**Noch nicht dabei:** Geld, Gäste, Räume, Zeit, Bauzeit-Ablauf, Versorgung. Und noch **keine echte Kräfteberechnung**: Die kommt laut Roadmap in Stufe 0.2. In 0.1 gibt es nur eine einfache Prüfung, ob ein Bauteil **mit dem Boden verbunden ist oder in der Luft hängt** (Abschnitt 5, dazu Frage F1).

---

## 2. Was du in Stufe 0.1 tun kannst

| # | Du kannst … | Wie (Vorschlag) |
|---|---|---|
| 1 | dich auf dem Baugelände umsehen | Mausrad zoomt; mittlere Maustaste gedrückt halten oder Pfeiltasten/WASD verschieben die Ansicht |
| 2 | ein Bauteil wählen | Leiste unten: **Stütze · Träger · Decke/Boden · Wand** |
| 3 | ein Material wählen | Leiste unten: **Holz · Mauerwerk · Stahl · Stahlbeton** (im Sandkasten ist alles freigeschaltet) |
| 4 | ein Bauteil setzen | **Linksklick** am Anfangspunkt, Maus ziehen, loslassen am Endpunkt. Während des Ziehens stehen Länge, Preis, Gewicht und Bauzeit daneben |
| 5 | ein Bauteil ansehen | Mit dem Auswahlwerkzeug anklicken: kleines Infofenster mit Art, Material, Länge, Preis, Gewicht, Bauzeit |
| 6 | ein Bauteil löschen | Auswählen, dann **Entf**-Taste oder Werkzeug „Abriss“ in der Leiste. **Nicht per Rechtsklick** (Designreferenz 1.8) |
| 7 | etwas rückgängig machen | **Strg+Z** (und Strg+Y für Wiederholen) |
| 8 | sehen, ob etwas „steht“ | Bauteile ohne Verbindung zum Boden werden **rot** angezeigt, verbundene normal (Abschnitt 5) |
| 9 | den Bau speichern und laden | Knöpfe **Speichern** und **Laden** oben rechts, dazu Strg+S |
| 10 | Summen sehen | Oben: Anzahl Bauteile, Gesamtpreis, Gesamtgewicht (nur zur Anzeige, kein Kontostand) |

Der **Rechtsklick** bleibt in 0.1 frei. Das Kontextmenü (Designreferenz 1.8) gehört zur UI-Struktur OF-029 und kommt später.

---

## 3. Raster und Maße, so wie du sie siehst

Alles nach Designreferenz 3.2 (vorläufig, OF-012):

| Was | Wert | Im Spiel |
|---|---|---|
| Maßstab | 1 m = 32 Pixel | bei Zoom 100 % |
| Raumraster | 1 m | feine graue Linien = 1 Kästchen |
| Stockwerk | 3 m | **kräftigere Linie alle 3 Kästchen** |
| Tragwerksraster | 0,25 m | sehr feine Linien, **nur sichtbar, wenn man hineinzoomt** |
| Detailraster | 0,125 m | in 0.1 noch nicht genutzt (gehört zu Fenstern, Leitungen usw.) |
| Gebäudetiefe | 6 m | unsichtbar; nur für Preis und Gewicht wichtig (ein Bauteil steht für die ganze Tiefe) |
| Baugelände | 64 m breit, 60 m hoch (20 Stockwerke) | Vorschlag; Bodenlinie ganz unten, darunter Erde |

**Zur Einordnung:** Auf einem Full-HD-Bildschirm siehst du bei 100 % etwa **60 m Breite und 11 Stockwerke**. Ein Holzmotel mit zwei Etagen füllt also ungefähr ein Drittel der Bildhöhe.

**Zoomstufen:** 25 %, 50 %, 100 %, 200 %, 400 %. Ab 100 % bleiben die Pixel gestochen scharf, darunter ist es eine Übersicht.

**Wo welches Bauteil einrastet:**

| Bauteil | Richtung | rastet ein auf |
|---|---|---|
| Stütze | senkrecht | 25-cm-Raster |
| Träger | waagerecht | 25-cm-Raster |
| Decke (= Boden des Stockwerks darüber) | waagerecht | 25-cm-Raster, **springt bevorzugt auf die Stockwerkslinien** |
| Wand | senkrecht | 1-m-Raster (Raumraster, Designreferenz 3.1) |

**Nicht erlaubte Kombinationen** (aus Zahlenpaket 3.1, weil echt so): kein Träger und keine Decke aus Mauerwerk (Mauerwerk trägt nur von oben nach unten), keine Wand aus Stahl. Diese Knöpfe sind dann ausgegraut, mit kurzem Hinweis, warum.

Bauteile dürfen sich **nicht überlappen**. Eine Stütze mitten in einem späteren Raum ist erlaubt (Designreferenz 3.1).

---

## 4. Werte, die angezeigt werden

Alle Zahlen aus `Zahlenpaket_v0_2.md` 3.1 und 3.2 (🟡 Startwerte), nur zur Anzeige:

| | Holz | Mauerwerk | Stahl | Stahlbeton |
|---|---|---|---|---|
| Preis Stütze/Träger | 6 €/m | 20 €/m (als Pfeiler) | 45 €/m | 35 €/m |
| Preis Decke | 8 €/m | – | 50 €/m | 40 €/m |
| Preis Wand | 5 €/m | 18 €/m | – | 38 €/m |
| Bauzeit je Meter (Spielzeit, in 0.1 nur angezeigt) | 0,5 Std. | 1,5 Std. | 2 Std. | 3 Std. + 2 Tage Aushärten |

Gewichte ebenfalls aus 3.1 (Decke und Wand je m², mal 6 m Tiefe gerechnet). Die Werte liegen in **einer Datei** (`materials.json`), damit Leyla sie ohne Programmieren ändern kann.

---

## 5. „Hält es oder nicht?“ in Stufe 0.1

> ⚪ **Überholt durch Abschnitt 13.1** (Auflager-Regel, 08.12.2026). Text bleibt stehen.

Laut Roadmap gehört die echte Statik (Kräfte, Durchbiegung, Belastungsansicht) in **Stufe 0.2**. Damit der Sandkasten trotzdem schon eine erste Antwort gibt, schlage ich für 0.1 eine **einfache Verbindungsprüfung** vor:

- Ein Bauteil **steht**, wenn es auf dem Boden steht oder über andere Bauteile mit dem Boden verbunden ist.
- Ein Bauteil, das **in der Luft hängt** (z. B. ein Träger ohne Stütze), wird **rot** markiert. Es fällt nicht herunter; es ist nur ein Hinweis.
- Gewicht, Spannweite und Material spielen dabei **noch keine Rolle**. Ein 30 m langer Holzträger auf zwei Stützen gilt in 0.1 als „steht“, obwohl er in 0.2 durchbrechen würde.

**Entschieden ✅** (Norman 08.12.2026, F1): ja, einfache Verbindungsprüfung in 0.1.

---

## 6. Wie das Bauteil aussieht

Die richtige Pixelgrafik (Stilgrundlage Probe v2, Designreferenz 1.5) braucht Zeit je Bauteil und Material. Für 0.1 schlage ich **einfache, aber stimmige Bauteile** vor: klare Farben je Material in Anlehnung an die Probe v2 (Holz warmbraun mit Maserungsstreifen, Mauerwerk rot mit Fugen, Stahl blaugrau, Stahlbeton hellgrau), dunkle Kontur, keine Verläufe. Daran sieht man Maßstab und Lesbarkeit gut; die Detailgrafik folgt später.

**Entschieden ✅** (Norman 08.12.2026, F2): ja, einfache Bauteile in Materialfarben mit Kontur.

---

## 7. Arbeitsschritte

Jeder Schritt endet mit einem Stand, der startet und dessen automatische Prüfungen (Tests) alle bestanden sind. Danach wird der Stand **auf GitHub gesichert** (Commit und Upload).

| Schritt | Inhalt | Am Ende kann man … |
|---|---|---|
| A | Grundgerüst: Godot-Projekt mit C#, Testprojekt, leeres Fenster | das Spiel starten (leerer Bildschirm mit Boden) |
| B | Kamera und Raster | zoomen, die Ansicht verschieben, Raster und Stockwerkslinien sehen |
| C | Bauteile setzen | Stützen, Träger, Decken, Wände in allen erlaubten Materialien ziehen, mit Werten |
| D | Auswählen, Löschen, Rückgängig | Bauteile anklicken, Infos sehen, löschen, Strg+Z |
| E | Verbindungsprüfung | „steht“ / rot für hängende Bauteile (je nach F1) |
| F | Speichern und Laden | einen Bau speichern, das Spiel schließen, wieder laden |
| G | Prüfung | Emre führt das Prüfprotokoll (Vorhersage gegen Verhalten), Felix sieht gegen; dann Fotobitten an Norman |

---

## 8. Fertig, wenn …

Aus Roadmap Stufe 0.1: **ein einfacher Bau erstellt, bearbeitet und gespeichert werden kann.** Konkret:

1. Ein kleines Holzgerüst mit 2 Stockwerken, 6 m breit (4 Stützen, 2 Decken, Wände) lässt sich in wenigen Minuten bauen.
2. Bauteile lassen sich auswählen, löschen und mit Strg+Z zurückholen.
3. Nach Speichern, Schließen und Laden ist der Bau **genau gleich**.
4. Ein Träger ohne Stütze wird als hängend angezeigt (falls F1 = Vorschlag).
5. Norman hat das Raster ausprobiert und sagt, ob es so bleibt (OF-012).

**Fotobitten** für die Foto-Checkliste schlägt das Team mit der Freigabe vor (siehe Abschnitt 11).

---

## 9. Technik (für das Team)

Diesen Abschnitt muss Norman nicht lesen.

- **Engine:** Godot 4.7.2 .NET (liegt unter `F:\Godot\`), C#, .NET-SDK vorhanden. Projekt im Ordner `godot/` des Repos.
- **Aufteilung nach Leitplanken L2–L4, L8, L9:**
  - `src/Uprise.Core/` – reines C# **ohne Godot** (eigenes Projekt, damit die Tests ohne Godot laufen): `Bauteil` (eindeutige ID, Art, Material-ID, Start- und Endpunkt in **Metern**), `Bauwerk` (Hinzufügen, Entfernen, Überlappungsprüfung, Abfragen), `Raster` (Einrasten 1 m / 0,25 m), `Materialkatalog` (liest `materials.json`), `Verbindungspruefung` (Graph aus Bauteilen, Suche ab Bodenlinie), `Befehle` für Rückgängig/Wiederholen, `Spielstand` (Speichern/Laden).
  - `godot/Darstellung/` – Godot-Knoten: Kamera, Raster-Zeichnung, Bauteil-Zeichnung, Eingabe, Leisten und Infofenster. Umrechnung Meter → Pixel nur hier (`PIXELS_PER_METER = 32`).
  - `src/Uprise.Core/Daten/materials.json` – Werte aus Zahlenpaket 3.1/3.2, im Kern eingebettet, damit Spiel und Tests dieselben Zahlen nutzen.
  - `tests/Uprise.Core.Tests/` – xUnit-Tests für den Kern, laufen mit `dotnet test` ohne Godot.
- **Koordinaten:** intern in Metern als Vielfache von 0,25 m (ganzzahlig in Viertelmetern gespeichert, damit es keine Rundungsfehler gibt).
- **Verbindung:** Zwei Bauteile sind verbunden, wenn sie sich berühren oder kreuzen (bei der Umsetzung erweitert: ein Träger, der durch eine Stütze läuft, zählt als verbunden; Prüfprotokoll P-01). Geerdet ist, was die Bodenlinie berührt. Die Prüfung läuft nach jeder Änderung neu; sie ist Vorstufe, nicht Teil des späteren Statik-Kerns (0.2).
- **Spielstand:** JSON-Datei im Benutzerordner (`user://saves/`), mit **Versionsnummer** des Formats (Vorgabe allgemeine Akte), Bauteile mit ID, Art, Material, Punkten. Spätere Stufen ergänzen Felder über eine Migration.
- **Fehlerfestigkeit (L8):** Ein kaputter Spielstand führt zu einer Meldung, nicht zum Absturz.
- **Nicht in 0.1:** Chunks (L5), Statik-Solver, Zeitsteuerung, Wirtschaft.
- **Vor jedem Commit:** Build ohne Fehler, Tests grün.

**Erste Tests (Auszug):** Einrasten auf 25 cm und 1 m · keine Überlappung · verbotene Material-Kombinationen · Preis- und Gewichtssummen · hängender Träger wird erkannt, Träger auf zwei Stützen nicht · Löschen einer Stütze macht den Träger darauf hängend · Rückgängig stellt den Zustand genau wieder her · Speichern → Laden ergibt denselben Bau · beschädigte Datei wird abgelehnt ohne Absturz.

---

## 10. Prüfvermerk Emre (Verständlichkeit)

**Geprüft:** 08.12.2026, Emre, auf Verständlichkeit für Laien und Widersprüche zu Designreferenz v0.19 und Zahlenpaket v0.2.

| # | Befund | Erledigt |
|---|---|---|
| ⚠️ E-1 | Abschnitt 1: „verschieben ist nicht nötig“ war missverständlich. Klarer formuliert. | ✅ |
| ⚠️ E-2 | Norman spricht von „Böden“, die Designreferenz von „Decken“. Der Knopf heißt jetzt **Decke/Boden**. | ✅ |
| ⚠️ E-3 | „Tests grün“ und „committet“ sind Fachwörter. In Abschnitt 7 erklärt. | ✅ |
| ⚠️ E-4 | „zieht sich an Stockwerkslinien fest“ war unklar. Jetzt: „springt bevorzugt auf die Stockwerkslinien“. | ✅ |
| ⚠️ E-5 | Bauzeit läuft in 0.1 nicht ab; die Tabelle hätte das Gegenteil vermuten lassen. Vermerk „nur angezeigt“ ergänzt. | ✅ |
| ⚠️ E-6 | Die Mauerwerk-Stütze heißt im Zahlenpaket „Pfeiler“. In der Preistabelle ergänzt. | ✅ |
| ⚠️ E-7 | Widerspruch außerhalb dieses Plans: Designreferenz 12 nennt als Repo-Pfad noch `F:\GitHub\Tower-Architect`, OF-018 steht auf ⏸, das Repo `F:\GitHub\Uprise` gibt es aber schon. Geht als Hinweis an die Pflege von `OFFEN.md`. | 🟡 gemeldet |
| ⚠️ E-8 | Der Roadmap-Text zu 0.1 enthält keine Statik, der Auftrag nennt „hält es oder nicht“. Der Plan trennt das sauber (Abschnitt 5) und fragt Norman (F1). | ✅ |

**Ergebnis:** verständlich, kann Norman vorgelegt werden. Sachlich (stimmt es mit der Designreferenz) prüft Leyla nach Normans Freigabe.

---

## 11. Vorschläge für OFFEN.md und Foto-Checkliste

Werden an die Pflege von `OFFEN.md` und `Foto-Checkliste.md` gegeben, nicht hier eingetragen.

---

## 12. Fragen an Norman

| # | Frage | Vorschlag |
|---|---|---|
| F1 | Soll 0.1 schon zeigen, ob etwas **in der Luft hängt**, oder soll „Hält es?“ ganz bis 0.2 warten? | **Ja, einfache Verbindungsprüfung in 0.1** (rot = hängt in der Luft). Die echte Prüfung mit Gewicht und Material kommt direkt danach in 0.2. ✅ Norman 08.12.2026: ja |
| F2 | Wie sollen die Bauteile in 0.1 aussehen? | **Einfache Bauteile in Materialfarben der Probe v2**, mit Kontur. Die richtige Pixelgrafik kommt später, damit 0.1 schnell spielbar ist. ✅ Norman 08.12.2026: ja |

---

## 13. Nachtrag nach Normans Test (08.12.2026)

**Normans Rückmeldung** (mit 4 Bildern): „wir brauchen beim Bauen auf jeden Fall Hilfslinien und ein Snappen zu bestehenden Teilen“ · „Die Schrift war an sich gut lesbar“ · „es darf nicht passieren, dass Balken, Träger etc. frei in der Luft hängen“ · „was ist der Unterschied zwischen Träger und Decke bzw. wann verwende ich es“.

**Abgleich der Bilder:** Auf den Bildern standen innere Stützen, die unten auf nichts stehen, sondern nur Träger kreuzen. Die Regel aus Abschnitt 5 („verbunden, wenn sie sich berühren oder kreuzen“) war zu großzügig; diese Stützen galten als „steht“. Außerdem ließ sich ein hängendes Teil überhaupt erst setzen.

### 13.1 Neue Regel: Auflager statt Verbindung (ersetzt Abschnitt 5)

Einfach gesagt: **Alles muss auf etwas liegen.**

| Bauteil | steht, wenn … |
|---|---|
| Stütze, Wand | ihr **unteres Ende** auf dem Boden steht oder auf einem Träger bzw. einer Decke, die selbst steht |
| Träger, Decke | sie auf dem Boden liegen oder auf **mindestens zwei** stehenden Stützen oder Wänden. Die Stützen dürfen oben am Träger enden oder durch ihn hindurchlaufen. Über die äußerste Stütze darf ein Ende **höchstens 1 m hinausragen** (Frage F4) |

- **Nur Kreuzen trägt nicht.** Eine Stütze, die einen Träger kreuzt, aber unten auf nichts steht, hängt.
- **Hängende Teile lassen sich nicht mehr setzen.** Die Vorschau wird rot und sagt, warum (z. B. „liegt bisher nur auf einer Stütze“).
- **Abreißen tragender Teile wird verweigert**, solange etwas nur darauf liegt: „Trägt noch Träger Nr. 9 … Erst diese abreißen.“ (Frage F3)
- Ältere Spielstände mit hängenden Teilen werden trotzdem geladen; die Teile sind rot schraffiert.
- Gewicht, Spannweite und Material zählen weiterhin nicht. Das kommt mit der Statik in Stufe 0.2.

### 13.2 Fangen und Hilfslinien

Beim Bauen springt der Mauszeiger, in dieser Reihenfolge:

1. **an das Ende eines Teils** (gelbes Quadrat), z. B. an den Kopf einer Stütze,
2. **auf ein Teil** (gelbe Raute), z. B. eine neue Stütze genau auf einen Träger,
3. **auf eine Hilfslinie** (gelb gestrichelt) durch das Ende eines anderen Teils, z. B. damit alle Stützen gleich hoch werden,
4. sonst aufs Raster.

Dazu ein zartes **Fadenkreuz** über den ganzen Bildschirm und beim Aufziehen eines Trägers **grüne Dreiecke** dort, wo er aufliegt. Der Fangbereich ist 12 Bildschirmpixel, egal wie weit gezoomt ist. Wände bleiben auf dem 1-m-Raster.

### 13.3 Träger oder Decke – was ist der Unterschied?

| | **Träger** | **Decke/Boden** |
|---|---|---|
| Was es ist | ein **Balken**: schmal, trägt Last und leitet sie zu den Stützen | eine **Fläche**, auf der man steht, über die ganze Gebäudetiefe (6 m) |
| Wann man es nimmt | um weite Abstände zwischen Stützen zu überbrücken, als Unterzug unter einer Decke, als Sturz über Öffnungen | als Fußboden eines Stockwerks und als Decke des Stockwerks darunter. **Räume brauchen ab Stufe 0.4 eine Decke darunter** (Designreferenz 3.1) |
| Gewicht und Preis | leicht, je Meter (Holz 6 €/m, 20 kg/m) | schwer, weil 6 m tief (Holz 8 €/m, 480 kg je Meter) |
| Im Bild | schmaler Balken (0,2 m) | dickere Platte (0,3 m) mit hellem Belag oben |

In der Seitenansicht sehen beide wie ein waagerechter Strich aus, darum waren sie schwer zu unterscheiden. Jetzt sind sie anders gezeichnet, und die Knöpfe erklären es beim Darüberfahren. Ab Stufe 0.2 zeigt die Statik den Unterschied auch: Eine Decke ohne Träger darunter kann nur kurze Abstände überbrücken.

### 13.4 Prüfung Leyla (Spielregel)

Die Auflager-Regel ist eine Spielregel; Felix schlägt vor, Leyla prüft (Vier-Augen).

| # | Befund | Erledigt |
|---|---|---|
| ⚠️ L-01 | Regel passt zu Designreferenz 3.1 („Ein Raum braucht eine tragende Decke darunter“) und 5.6 („Fundament muss mitwachsen“): Lasten müssen einen Weg nach unten haben. | ✅ |
| ⚠️ L-02 | Kragarm 1 m ist ein Startwert. Echte Auskragungen (Balkon, Vordach) hängen von Material und Statik ab und kommen in 0.2; bis dahin genügt eine feste Grenze. Frage an Norman: F4. | ✅ F4 ja |
| ⚠️ L-03 | Abriss-Sperre statt Einsturz: In 0.1 gibt es noch keinen Einsturz (kommt in 0.3). Die Sperre verhindert, dass der Bau in einen Zustand gerät, den 0.1 nicht darstellen kann. Frage an Norman: F3. | ✅ F3 ja |
| ⚠️ L-04 | Eine Decke direkt auf Stützen (ohne Träger) ist erlaubt. Real gibt es das (Flachdecke); die Spannweite begrenzt später die Statik. | ✅ |

### 13.5 Fragen an Norman

| # | Frage | Vorschlag |
|---|---|---|
| F3 | Was passiert, wenn man eine Stütze abreißen will, auf der noch etwas liegt? | **Abriss wird verweigert**, mit Hinweis, was noch darauf liegt („erst diese abreißen“). Ab Stufe 0.3 könnte stattdessen der Teil darüber einstürzen. ✅ Norman 08.12.2026: ja |
| F4 | Wie weit darf ein Träger oder eine Decke über die letzte Stütze hinausragen (Balkon, Vordach)? | **Bis 1 m**. Längere Auskragungen erst mit der Statik in 0.2, dann je nach Material. ✅ Norman 08.12.2026: ja |

### 13.6 Dickere Decke mit Zwischenboden (Norman 08.12.2026)

Norman: „Der Boden sollte dann etwas dicker sein, damit ich wie einen Zwischenboden habe, in dem die Grundversorgung verlegt werden kann.“

| Was | Umsetzung |
|---|---|
| Dicke | **0,5 m** (vorher 0,3 m im Bild). Aufbau von oben: Belag, tragende Platte 0,15 m, **Zwischenboden 0,25 m** (dunkel, mit Balkenlage alle 1 m), Verkleidung 0,1 m |
| Lage | Die **Oberkante ist der Fußboden** und liegt auf der Stockwerkslinie; die Decke hängt nach unten. Das Stockwerk bleibt 3 m (Raster unverändert), die **lichte Raumhöhe ist 2,5 m** |
| Leitungen | Kommen mit Stufe 0.5. Der Zwischenboden nimmt die Grundversorgung auf (Designreferenz 4.4: normale Decken nehmen wenige dünne Leitungen auf). Für viele oder dicke Leitungen bleibt die **noch dickere Zwischendecke** aus 4.4 (Stufe 0.5) |
| Werte | Preis und Gewicht bleiben wie im Zahlenpaket (der Zwischenboden ist größtenteils hohl). Leyla prüft das mit OF-048 |

**Prüfung Leyla:** ⚠️ L-05 passt zu Designreferenz 3.2 („Deckenstärke materialabhängig; Zwischendecken dicker“) und 4.4. Der Wert 0,5 m gilt vorerst für alle Materialien; materialabhängige Dicken kommen mit der Statik (0.2). 🟡 Vorschlag für die nächste Fassung der Designreferenz: 3.2 um „Decke 0,5 m mit Zwischenboden, lichte Höhe 2,5 m“ ergänzen.

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 08.12.2026 | Erste Fassung (Felix) |
| 0.2 | 08.12.2026 | Prüfung Emre E-1 bis E-8 eingearbeitet |
| 0.3 | 08.12.2026 | Freigabe Norman („Beides ja“), F1/F2 entschieden; Kern als eigenes Projekt unter `src/`, Materialdatei im Kern |
| 0.5 | 08.12.2026 | F3, F4 von Norman bestätigt; Decke 0,5 m mit Zwischenboden (13.6) |
| 0.4 | 08.12.2026 | Nachtrag nach Normans Test (Abschnitt 13): Auflager-Regel ersetzt Verbindungsprüfung, Fangen und Hilfslinien, Träger/Decke erklärt und anders gezeichnet; Prüfung Leyla; Fragen F3, F4 |
