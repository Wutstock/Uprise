# Bauplan „Neue Gästeklassen und Internet“ · Fassung 1.0

Stand 25.12.2026 · Grundlage: Konzept `docs/Leyla_Inhalt/Konzept_Gaesteklassen.md`, R39-1 „Ja, Ruf und Angebot“ ✅, R39-2 „Ja, Router, sonst Internet 0“ ✅ (Norman 25.12.2026) · Entwurf Felix (Technik), geprüft Leyla (Inhalt) · OF-014

## Teile
- **A Daten:** `gaeste.json` bekommt drei neue Klassen mit Werten aus Zahlenpaket v0.3 (8.1, 9.2, 9.3): `geschaeft`, `premium` und `vip`. Jede Klasse hat einen Block `freischaltung` (Ruf, Zimmerarten, Zimmer ab Stockwerk, nötige Räume) und einen Block `anreise` (je Tag, Ankunftszeit). Der VIP hat zusätzlich `presse`. Ein Faktor 0 heißt: Diese Zimmerart bucht die Klasse nie.
- **B Freischaltung:** `Gaeste/Klassenfreischaltung.cs` liefert die Bedingungen je Klasse mit Haken, für Anzeige und Regel. Gezählt wird der wirksame Ruf, auf eine Stelle gerundet, und fertige, benutzbare Räume.
- **C Anreise:** Freigeschaltete Klassen kommen zusätzlich, nach dem gleichen Faktor wie alle Gäste (Bewertung × Jahreszeit × Ruf × Wetter). Ohne freie Klasse bleibt der Tagesplan genau wie bisher.
- **D Zimmerwahl:** Ein Gast bekommt nur Zimmer angeboten, die er überhaupt nimmt (Faktor > 0, ab dem nötigen Stockwerk). Gibt es keins, zieht er weiter mit dem Grund „kein passendes Zimmer“.
- **E VIP und Presse:** Reist ein VIP zufrieden ab (ab 65), steigt der Ruf um 0,05. Ist er unzufrieden (unter 50), sinkt der Ruf um 0,1.
- **F Internet:** Neue Forschung „Internet 1“ (Versorgung, braucht Elektrik 1). Danach lässt sich ein Router in den Technikraum einbauen (1 Platz, 250 €, 1 €/Tag, 0,2 kW Strom). Hat der Router Strom, zählt Internet 100. Ohne Router zählt Internet 0 statt wie bisher neutral 50. Im Sandkasten bleibt Internet neutral.
- **G Anzeige:** Die Turmseite „Firmendaten“ zeigt den Fortschritt je Klasse. Beim ersten Freischalten kommt eine Meldung „Erste Geschäftsreisende fragen an!“, die im Spielstand gemerkt wird.
- **H Prüfen:** Prüffälle 146–151, Jahreslauf, Eingabeprobe, Exe.

## Annahmen (Team)
- G-1 ✅ (Norman 26.12.2026): Die neuen Klassen kommen mit Taxi oder Limousine und belegen keinen Stellplatz.
- G-2 ✅ (Norman 26.12.2026): Lärm von Rucksacktouristen nebenan stört Premium- und VIP-Gäste schon heute über die Lärmkarte („Ruhe“). Dafür kommt kein eigener Abzug dazu.
- G-3 ✅ (Norman 26.12.2026): Die Spezialisierung (Herberge/Gasthaus) wirkt nur auf Rucksack- und Standardgäste.
- G-4 ✅ (Team, gebaut): ~~Eigene Figuren kommen später~~ → gleich mitgebaut (der Grafik-Test verlangt eine Figur je Klasse): Geschäftsreisende im dunklen Anzug mit Aktentasche, Premium hell und edel mit Lederkoffer, VIP schwarz mit goldener Krawatte und Sonnenbrille.

## 8 Umsetzungsstand (25.12.2026)
Gebaut von Felix (Kern, Anzeige) und Emre (Figuren, Icon), geprüft von Leyla gegen Konzept und Zahlenpaket.
- Kern: `Gaeste/Klassenfreischaltung.cs` (Bedingungen mit Haken, Ruf auf eine Stelle gerundet), `gaeste.json` (Klassen geschaeft/premium/vip mit freischaltung, anreise, presse), `Anreise.Plan(anspruchsvolle:)` (ohne freie Klasse bleibt der Plan bitgenau gleich), `Zimmermarkt` filtert mit `Gaesteklasse.Nimmt`, VIP-Presse über `Bewertungssystem.RufAendern`.
- Internet: Forschung `internet1` (12 FP, 200 €, nach Elektrik 1), Einbau `router` (250 €, 1 €/Tag, 0,2 kW) im Technikraum, `Spielwelt.InternetDa` (Router + Strom), Zufriedenheit „Internet“ 100 oder 0 (vorher neutral 50, kostet ohne Router etwa 5 Punkte).
- Meldung „Erste … fragen an!“ einmal je Klasse, Spielstand `klassenFrei`.
- Anzeige: Firmendaten „Neue Gäste“ mit ✓/✗ und Zeile Internet; Router im Kontextmenü grau mit „Erst erforschen“. Probefoto `--ruf=3.2 --umbau=zimmer_standard --verwaltung=6`.
- Grafik: `figuren.py` (neue Klassen hinter dem Personal, alte Figuren pixelgleich), Icon `internet1` in `forschung_icons.py`.
- Prüffälle 146–151 (`GaesteklassenTests`), 572 Kerntests grün, Jahrestests unverändert grün, Eingabeprobe OK.
