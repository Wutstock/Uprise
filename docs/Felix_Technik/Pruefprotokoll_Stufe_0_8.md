# Prüfprotokoll Stufe 0.8 – Technik und Aufrüsten

**16.12.2026** · Umgesetzt: Felix (Technik, Teile A/B/C/F), Emre (Bilder Teil G, Baumenü Teil E, Installationswand Teil D), Leyla (Zahlen, Balance Teil G) · Gegengeprüft: Leyla prüft Felix' Regeln, Felix prüft Emres Bilder im Probefoto ✅

| Nr. | Fall | Ergebnis |
|---|---|---|
| 92 | Technikraum 2 m: Generator + Tank | ✅ gesperrt „braucht 3 Plätze, der Raum hat 2“; nur Generator geht (+400 €) (Fall92) |
| 93 | Technikraum 3 m: Generator + Tank | ✅ +10 kW, +30 l/min; Pumpe passt nicht mehr; Effizienz-Generator 2 €/Tag statt 3 € (Fall93) |
| 94 | Alter Spielstand (Kranich 0.7b) | ✅ 3 Technikräume mit Generator, 2× Wassertank; Speichern/Laden behält Stufen (Fall94) |
| 95 | Bett Stufe 2 ohne Forschung | ✅ gesperrt „Wohnkomfort 1“; danach möglich, Komfort +3, Preis +3 €; Stufe 3 braucht „Wohnkomfort 2“ (Fall95) |
| 96 | Installationswand | ✅ 6 Leitungen je 0,5 m, zwei nebeneinander = 12, neue Wand leer (Fall96) |
| 97 | Hoher Bau ohne Fundament auf Lehm | ✅ Stütze sinkt dreimal so schnell, Warnung „Fundament fehlt“ (Fall97) |
| 98 | Lohnt sich Aufrüsten? | ✅ jede Stufe ist nach knapp 2 Jahreszeiten bezahlt (Fall98, Balance P6) |

Gesamtprüfung: `pruefen` → **PRUEFUNG OK**, 429 Kerntests, Eingabeprobe ohne Fehler (neu: Zimmer-Rechtsklick „Aufrüsten…“ mit 5 Teilen).

Bilder: `python3 werkzeuge/grafik/grafik_zeichnen.py --nur-einbauten` zeichnet Technikraum (leer, Schaltkasten) und die Einbauten je Stufe (`kacheln/einbau_<id>_<stufe>.png`). Aufgerüstete Zimmerteile zeigen erst einen Punkt links oben (gold = Stufe 2, hell = Stufe 3, Annahme P1).
