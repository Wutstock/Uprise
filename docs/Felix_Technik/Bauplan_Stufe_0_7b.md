# Bauplan Stufe 0.7b – Versorgung selbst bauen, Imbiss-Gewinn, Tech-Baum

**Fassung 1.0 · 13.12.2026** · Geschrieben: Felix (Technik) · Gegengeprüft: Leyla (Regeln, Zahlen) ✅ · Freigabe: Norman ✅ (13.12.2026) · Umgesetzt ✅

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

**Grundlage:** Normans Test 0.7 (T-142, T-143, T-146, T-149), Entscheidungen R17 (12.12.) und R18 (13.12.): „Technikraum, auch im Keller“ und „Erst 0.7b, dann nächster Block“.

---

## 1. Kurz für Norman

Du kannst Strom und Wasser künftig selbst dazubauen. Dafür gibt es einen neuen **Technikraum** mit Generator oder Wassertank. Du kannst ihn neben andere Räume setzen oder **in den Keller**. Der Keller kostet Aushub und dauert länger. Außerdem lohnt sich der **Imbiss** spürbar mehr, und die Forschung bekommt eine einfache **Baum-Ansicht**.

## 2. Was du in 0.7b tun kannst

1. **Technikraum bauen** (2 m breit, ab Spielbeginn ohne Forschung): Beim Bauen wählst du **Generator** (+10 kW Strom) oder **Wassertank mit Pumpe** (+50 l/min Wasser). Mehrere Technikräume zählen zusammen.
2. **Keller graben:** Im Baumenü gibt es „Keller“ als Stockwerk −1. Kellerräume liegen unter der Erdoberfläche und sind über eine Treppe nach unten erreichbar. Erlaubt sind im Keller zunächst **Technikraum und Abstellraum**; Gästezimmer nicht (kein Fenster).
3. **Imbiss:** bringt je Gast etwa 8 € statt 5 € Gewinn.
4. **Forschung als Baum:** Im Forschungsfenster gibt es einen Umschalter „Liste / Baum“. Der Baum zeigt die Forschungen in Spalten nach Voraussetzungen, mit Linien dazwischen. Mini-Techs sind klein und hell markiert.

## 3. Teile und Reihenfolge

| Teil | Inhalt | Rolle |
|---|---|---|
| A | Technikraum mit Generator/Wassertank, Hausanschluss + Technik = Gesamtleistung | Felix |
| B | Keller: Stockwerk −1, Aushub, Bauzeit, Treppe nach unten, Wegenetz | Felix |
| C | Bild: Technikraum, Kellerwände im Erdreich, Aushub-Baustelle | Emre |
| D | Imbiss-Gewinn (Zahlen), Balance-Prüfung | Leyla |
| E | Tech-Baum-Ansicht | Emre, Felix |

## 4. Technikraum (Teil A)

- Raumart `technikraum`, Mindestbreite 2 m, Ausbau 250 €, 6 Std.
- Ausstattung beim Bau gewählt (wie der Ofen): **Generator** +10 kW, Betrieb 3 €/Tag (Diesel), ist eine **Lärmquelle**; **Wassertank** +50 l/min, Betrieb 1 €/Tag.
- Die zusätzliche Leistung zählt zum Hausanschluss dazu (ein Netz). Der Technikraum braucht selbst eine Leitung zum Netz (sonst „nicht angeschlossen“).
- Strom-Überlast wie seit R17-2: nur die hintersten Räume bleiben dunkel.

## 5. Keller (Teil B)

- **Stockwerk −1**, Raumhöhe wie oben (3 m). Ein Kellerraum braucht darüber Boden oder einen Raum (kein „schwebender“ Keller), in der Breite des Grundstücks.
- **Aushub:** 150 € je Meter Raumbreite, nach Bodenart: Sand ×1, Lehm ×1,2, Moor ×1,5, Fels ×2. Bauzeit des Kellerraums ×1,5.
- **Erreichbar:** nur über eine **Treppe im Erdgeschoss, die nach unten führt** (Treppe im Keller direkt darunter). Wegenetz: Stockwerk −1 als eigene Ebene, eine Treppe = 6 Wegmeter wie oben.
- **Statik:** Kellerwände zählen als Fundament (tragen den Raum darüber wie ein Fundament der Tiefe 3 m). Keine eigene Erdrucks-Rechnung in 0.7b.
- **Wasser im Moor:** ⏸ später (Grundwasser, Pumpe) – in 0.7b keine Folgen.

## 6. Imbiss-Gewinn (Teil D, Leyla)

- Heute: Umsatz 10 €, Wareneinsatz 5 € je Gast → 5 € Gewinn; 60 % der Gäste essen.
- Neu: **Umsatz 14 €, Wareneinsatz 6 € → 8 € Gewinn** (mit Mini-Tech „Neue Speisekarte“ +15 % Umsatz → rund 10 €). Lohn der Imbisskraft bleibt.
- Ziel: Ein Imbiss mit 1 Kraft trägt sich ab etwa 6 belegten Zimmern und bringt bei 12 Zimmern rund 40–50 € am Tag.

## 7. Tech-Baum (Teil E)

- Umschalter im Forschungsfenster: **Liste** (wie heute, mit Warteschlange) und **Baum**.
- Baum: Spalte 0 = ohne Voraussetzung, Spalte n = braucht etwas aus Spalte n−1. Linien von der Voraussetzung zum Projekt. Erforscht grün, läuft gelb, gesperrt grau. Klick auf ein Feld = Einreihen.

## 8. Prüffälle

| Nr. | Fall | Erwartung |
|---|---|---|
| 86 | Hausanschluss 12 kW + 1 Generator | Netz liefert 22 kW, Kosten +3 €/Tag |
| 87 | Technikraum ohne Leitung | bringt nichts, Meldung „nicht angeschlossen“ |
| 88 | Kellerraum 2 m auf Fels | Aushub 600 €, Bauzeit ×1,5 |
| 89 | Keller ohne Treppe nach unten | „nicht erreichbar“ |
| 90 | Gästezimmer im Keller | nicht erlaubt, mit Grund |
| 91 | Jahrestest mit Imbiss | im Plus, Imbiss bringt mehr als er kostet ab 6 Zimmern |

## 9. Annahmen des Teams (Norman kann widersprechen)

| Nr. | Annahme |
|---|---|
| N1 | Technikraum ohne Forschung; Generator laut (Lärmquelle wie Imbiss) |
| N2 | Keller nur Technik- und Abstellraum in 0.7b; andere Raumarten später |
| N3 | Keine Grundwasser-/Erddruck-Regeln in 0.7b |
| N4 | Zahlen (Preise, Leistung, Aushub) sind Startwerte; Leyla prüft sie im Jahrestest |
| N5 | Bei der Umsetzung: Generator und Wassertank sind zwei Raumarten im Baumenü („Technikraum Generator“, „Technikraum Wassertank“) statt einer Wahl im Fenster – gleiche Wirkung, einfacher zu bedienen |
| N6 | Bei der Umsetzung: Die Treppe steht **im Keller** und führt hinauf ins Erdgeschoss (wie alle Treppen nach oben); das Erdgeschoss ist Gelände, darüber braucht es keine eigene Treppe |
| N7 | Bodenart für den Aushub: die Schicht in 1,5 m Tiefe, je Meter einzeln |
| N8 | Nach Normans Test (T-152): Technikräume brauchen keinen Weg für Gäste, sie laufen von selbst |

## 10. Fragen an Norman

Keine offenen Fragen – R18 ist entschieden. Bitte nur **freigeben** oder Änderungen nennen.

## Änderungsverlauf

| Fassung | Datum | Was |
|---|---|---|
| 0.1 | 13.12.2026 | Erster Entwurf (Felix), gegengeprüft Leyla |
| 1.0 | 13.12.2026 | Norman: „Freigeben, loslegen“. Umgesetzt (Teile A–E), Annahmen N5–N7, Prüffälle 86–91 als Tests (Stufe07bTests) ✅ |
