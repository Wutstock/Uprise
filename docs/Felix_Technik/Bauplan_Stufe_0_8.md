# Bauplan Stufe 0.8 – Technik und Aufrüsten

**Fassung 1.0 · 16.12.2026** · Geschrieben: Felix (Technik) · Gegengeprüft: Leyla (Regeln, Zahlen) ✅, Emre (Bilder) ✅ · Freigabe: Norman ✅ 16.12.2026 · Umgesetzt ✅ (Prüfprotokoll 0.8)

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

**Grundlage:** Konzept „Technik und Aufrüsten“ Fassung 1.0 (docs/Leyla_Inhalt), Entscheidungen R19 (13.12.) und R20 (16.12.2026), Normans Test 0.7b (T-156 bis T-160).

## 1. Kurz für Norman

In 0.8 werden Räume **eingerichtet und aufgerüstet**:
- **Technikraum:** Es gibt nur noch einen. Beim Bau wählst du die Einbauten, je Meter Breite ist 1 Platz frei.
- **Zimmer:** Du rüstest sie Teil für Teil auf.
- **Installationswand:** Sie ist anfangs leer und fasst mehr, je breiter sie ist.
- **Baumenü:** Die Räume stehen in Gruppen.
- **Fundament:** Ab dem 3. Stock oder auf Moor ist es Pflicht.

## 2. Teile und Reihenfolge

| Teil | Inhalt | Rolle |
|---|---|---|
| A | Einbauten-System im Kern: Einbau (Art, Stufe, Plätze, Wirkung), Platz je Meter, Spielstand, Umwandlung der alten Technikräume | Felix |
| B | Technikraum: Fenster „Einrichten“ (Generator 2, Wassertank 1, Pumpe 1 Platz), Aufrüsten (z. B. Effizienz-Generator: −30 % Diesel) | Felix, Emre |
| C | Zimmer aufrüsten: Teile Bett, Bad, Heizung, Boden, Wand mit je 3 Stufen; Komfort +3 je Stufe und Teil, Preis +2 €; Forschungsgruppen „Wohnkomfort 1/2“, „Sanitär 2“ | Leyla, Felix |
| D | Installationswand leer, Platz = 6 je 0,5 m Breite (breiter ziehen erlaubt) | Felix |
| E | Baumenü in Gruppen: Wohnen, Betrieb, Technik, Wege | Emre |
| F | Fundament-Pflicht: ab 3. Stockwerk oder auf Moor setzen sich Stützen ohne Fundament (Setzung ×3), Warnung „Fundament fehlt“; Keller zählt als Fundament | Felix |
| G | Bilder: Einbauten je Stufe, Zimmerteile je Stufe (Emre); Balance-Jahrestest (Leyla) | Emre, Leyla |

## 3. Zahlen (Startwerte, Leyla)

| Was | Wert |
|---|---|
| Einbau Generator | 2 Plätze, 400 €, +10 kW, 3 €/Tag; Stufe 2 „Effizienz“ 300 €, 2 €/Tag |
| Einbau Wassertank | 1 Platz, 150 €, +30 l/min, 0,5 €/Tag |
| Einbau Pumpe | 1 Platz, 150 €, +20 l/min (nur mit Tank), 0,5 €/Tag |
| Zimmerteil Stufe 2 / 3 | ~~60 € / 150 €, Preis +2 € / +4 €~~ → **30 € / 70 € je Teil, Komfort +3 / +6, Preis +3 € / +6 €** (Balance Teil G, P6) |
| Forschung Wohnkomfort 1 | Bett, Boden, Wand Stufe 2 (20 FP, 300 €) |
| Forschung Sanitär 2 | Bad Stufe 2, Heizung Stufe 2 (25 FP, 400 €) |
| Forschung Wohnkomfort 2 | alle Teile Stufe 3 (40 FP, 800 €) |
| Installationswand | 6 Leitungen je 0,5 m |
| Fundament fehlt | Setzung ×3 an der Stütze; Warnung ab Stufe 1 |

## 4. Prüffälle

| Nr. | Fall | Erwartung |
|---|---|---|
| 92 | Technikraum 2 m: Generator + Tank | geht nicht (3 Plätze > 2), mit Grund |
| 93 | Technikraum 3 m: Generator + Tank | +10 kW, +30 l/min |
| 94 | Alter Spielstand mit „Technikraum Generator“ | wird Technikraum mit Generator |
| 95 | Zimmer Bett Stufe 2 ohne Forschung | gesperrt mit Grund; mit „Wohnkomfort 1“ möglich, Komfort +3 |
| 96 | Installationswand 1 m breit | fasst 12 Leitungen, neue ist leer |
| 97 | 3. Stock ohne Fundament auf Lehm | Setzung ×3 an den Stützen, Warnung |
| 98 | Jahrestest | Aufrüsten lohnt sich in 1–2 Jahreszeiten |

## 5. Annahmen des Teams (Norman kann widersprechen)

| Nr. | Annahme |
|---|---|
| P1 | Die Bilder kommen schrittweise: Erst gibt es ein Zeichen je Stufe, danach volle Bilder (Emre, um Tokens zu sparen). |
| P2 | Ölheizkessel und Batteriespeicher kommen später, zusammen mit einer Zentralheizung. In 0.8 gibt es nur Strom und Wasser. |
| P3 | Aufrüsten geht nur, solange das Zimmer frei ist. Belegte Zimmer werden nach dem Auszug aufgerüstet. |
| P4 | Bestehende Installationswände behalten ihre Leitungen. „Leer“ gilt nur für neue Wände. |
| P5 | Alte Spielstände: „Technikraum Strom“ wird Technikraum mit Generator, „Technikraum Wasser“ wird Technikraum mit Wassertank (jetzt 30 statt 50 l/min). |
| P6 | Balance (Leyla/Felix): Mit 60/150 € und +2/+4 € hätte sich Aufrüsten erst nach 4–6 Jahreszeiten gelohnt. Jetzt 30/70 € und +3/+6 €: knapp 2 Jahreszeiten (Prüffall 98). |
| P7 | Bedienung: Beim Bau eines Technikraums stehen 5 Ausstattungen zur Wahl (Generator, Tank, Tank+Pumpe, Generator+Tank, alles). Nachrüsten und Aufrüsten per Rechtsklick; im Zimmer öffnet „Aufrüsten…“ die fünf Teile. Belegtes Zimmer: Eintrag grau mit Grund (P3 vereinfacht, kein Vormerken). |

## 6. Fragen an Norman

Keine. R19 und R20 sind entschieden. Bitte nur **freigeben** oder Änderungen nennen.

## Änderungsverlauf

| Fassung | Datum | Was |
|---|---|---|
| 0.1 | 16.12.2026 | Erster Entwurf (Felix), gegengeprüft Leyla, Emre |
| 1.0 | 16.12.2026 | Freigabe Norman, umgesetzt; Annahmen P5–P7 |
