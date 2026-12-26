# Bauplan: Meilensteine mit Belohnung und zentrale Infoleiste

Fassung 1.0 · 26.12.2026 · Felix (Technik), geprüft von Leyla (Inhalt) · nach Kurzkonzept 0.1 und R41-1 („Mischung je Gruppe“)

## Teile
- **A Daten:** `meilensteine.json` mit Gruppe, Stufe (bronze/silber/gold) und Belohnung (geld, fp oder boost mit prozent/tage), `abholenNachTagen` 3. 29 Meilensteine, davon 24 in 8 Gruppen mit Belohnung, 5 Einzelstücke nur als Abzeichen.
- **B Kern:** `Meilensteine` meldet neue Meilensteine über das Ereignis `Neu` (nicht beim Laden). `Welt/Belohnungen.cs` hält Wartendes und Boosts: Abholen per Klick, sonst nach 3 Spieltagen automatisch; Boosts derselben Art verlängern sich (M-2). Geld als Buchung „Prämie“ in der Gruppe Finanzierung (zählt nicht als Tagesgewinn), FP als `Forschung.Gutschrift` (geht bei leerer Schlange nicht verloren).
- **C Messwerte neu:** fertige Forschungen, Tage ohne Einsturz (`Spielwelt.LetzterEinsturzTag` über `Bauwerk.Eingestuerzt`), erster Gast je neuer Klasse, Skylobby.
- **D Wirkung:** Boost „gaeste“ auf den Anreisefaktor, Boost „forschung“ auf die Forschungsrate.
- **E Spielstand:** wartende Belohnungen, Boosts, letzter Einsturz, FP-Gutschrift. Ein alter Stand bekommt nichts nachgezahlt: Was der Rekord schon erreicht hatte, gilt beim Laden als erreicht.
- **F Infoleiste oben:** drei runde Knöpfe mit eigenen Pixel-Icons (`werkzeuge/grafik/infoleiste.py`): ★ Erfolge (Pokal, gold) links, ⚠ Probleme (Warndreieck) in der Mitte, Neuigkeiten (Brief, vorher „ℹ“) rechts. Unter ★ stehen die wartenden Belohnungen; Klick auf eine Zeile holt ab, dazu „Alle abholen“. Verwaltung → Turm zeigt alle Meilensteine mit Stufe und Belohnung.

## Annahmen (Team)
- M-1 ✅ (Norman 26.12.2026): Neuigkeiten verschwinden wie bisher nach 2 Spielstunden (nicht 2 Tagen, wie im Kurzkonzept stand): so war es seit T-94, und die Liste bleibt kurz.
- M-2 ✅ (Norman 26.12.2026): Boosts derselben Art verlängern sich, statt sich zu stapeln.
- M-2b ✅ (Norman 26.12.2026): „Mehr Gäste“ zählt ab dem Tag nach dem Abholen, weil die Gäste von heute schon geplant sind.
- M-3 ✅ (Norman 26.12.2026): Im Sandkasten gibt es keine Belohnungen.
- M-4 ✅ (Norman 26.12.2026): Die Problem-Liste bleibt in der Mitte (statt ganz links), damit das gewohnte Warnsymbol an seinem Platz bleibt.

## 8 Umsetzungsstand (26.12.2026)
- Gebaut wie oben. Prüffälle 155–160 (`MeilensteinBelohnungTests`), 579 Kerntests grün, Eingabeprobe OK (neue Schritte für ★).
- **Balance-Befund (Leyla):** Mit 300 € je Bronze-Prämie lagen die Prämien im ersten Jahr bei 15–19 % der Einnahmen (900 € bei 4.600–6.200 €). Die Leitplanke aus R41-1 sind höchstens etwa 10 %. Deshalb Bronze-Geld **150 €** (Silber 1.000 €, Gold 3.000 € unverändert, kommen erst später). Prüffall 160 prüft die 10 %.
- Die alten Jahrestests laufen ohne Prämien (Schalter `BelohnungenAn`, wie beim Wetter); Prüffall 160 spielt mit.
- Probefoto `--erfolge` (drei wartende Belohnungen, Liste offen).
