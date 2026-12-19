# Vorschlag Stufe 0.9b „Mehr Gäste für den Turm“ (Fassung 0.1, Leyla, geprüft Felix)

Stand 19.12.2026. **R27 Norman 19.12.2026: „Erst 0.9b: mehr Gäste“ ✅** – umgesetzt wie unten.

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

## Ergebnis (Leyla misst, Felix prüft gegen; Prüffall 105, 6 Karten, 3 Jahre)
| | vorher (0.9) | jetzt (0.9b) |
|---|---|---|
| belegte Zimmer Ø im 3. Jahr | 6,5–7,5 | **8,8–10,0** |
| belegte Zimmer in der letzten Woche | ≈ 7 | 8,3–11,1 |
| Parkplatz gebaut | nie | 20 Stellplätze (ab dem 2. Jahr, sobald 1.000 € da sind) |

- Den größten Teil bringt der **Parkplatz** (+0,3 Gäste je Stellplatz und Tag, 4 Stellplätze = 300 €). Der Turm-Bonus wirkt erst
  ab dem Aufzug (≈ Tag 65–75), also nur im letzten Viertel des 3. Jahres. Mit 1 statt 0,5 Gästen je Stockwerk ändert sich im
  Lauf fast nichts (gemessen), darum bleibt es bei 0,5.
- Die Haltestelle Stufe 2 baut der Testspieler nicht, weil sie im Lauf noch nicht freigeschaltet ist.
- Ziel „≥ 10 bei 14 Zimmern“ ist nur knapp erreicht (Karte 4). Der Ruf bleibt bei ≈ 3 Sternen; mehr Gäste kämen erst mit
  besserem Ruf. 🟡 Das ist ein Thema für das Paket „Gäste und Bewohner“.
- Prüffall 105 prüft jetzt zusätzlich: Ø belegt im 3. Jahr ≥ 8,5 Zimmer.
