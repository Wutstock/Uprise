# Vorschlag Stufe 0.9b „Mehr Gäste für den Turm“ (Fassung 0.1, Leyla, geprüft Felix)

Stand 19.12.2026. Wartet auf Runde R27 (Norman).

## Warum die Nachfrage bei etwa 7 Zimmern stehen bleibt
Gemessen im Balance-Lauf 0.9 und im Code nachgesehen (`Gaeste/Anreise.cs`, `gaeste.json` „anreise“):
- Am Tag kommen im Schnitt **1 Zufallsgast + 4 Busse × 0,8 Gäste ≈ 4,2 Gäste**, mal Bewertung und Jahreszeit.
- Ein Gast bleibt 1 bis 3 Nächte, im Schnitt 2. Also sind ≈ 8 Zimmer belegt, **egal wie groß das Haus ist**.
- Wachsen kann die Zahl nur über den **Parkplatz** (0,3 Gäste je freiem Stellplatz und Tag, bis 20 Plätze ≈ +6 am Tag)
  und die **Haltestelle Stufe 2** (+1 Bus, +10 %). Der Testspieler baut beides nie – darum der Deckel.

## Vorschlag (2 Stellschrauben)
1. **Der Turm wird gesehen:** je Stockwerk ab dem 2. kommt im Schnitt +0,5 Zufallsgast am Tag (höchstens +3).
   Passt zur Vision „Skyline“: Wer höher baut, wird bekannter.
2. **Testspieler und Tipps:** Der Balance-Spieler baut Parkplatz und Haltestelle Stufe 2 wie ein echter Spieler; der
   Hausmeister-Tipp sagt „Mehr Gäste: Parkplatz oder größere Haltestelle“, wenn viele Zimmer leer stehen.

Danach neu messen (3 Jahre, 6 Karten): Ziel ≥ 10 belegte Zimmer im 3. Jahr bei 14 Zimmern, keine Pleite.
