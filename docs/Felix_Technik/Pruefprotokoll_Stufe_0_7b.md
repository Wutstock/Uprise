# Prüfprotokoll Stufe 0.7b – Versorgung selbst bauen, Keller, Imbiss, Tech-Baum

**13.12.2026** · Umgesetzt: Felix (Technik, Teile A/B/E), Emre (Bilder, Teil C; Baum-Ansicht Teil E), Leyla (Zahlen, Teil D) · Gegengeprüft: Leyla prüft Felix' Regeln, Felix prüft Emres Bilder im Probefoto ✅

| Nr. | Fall | Ergebnis |
|---|---|---|
| 86 | Hausanschluss + 1 Generator | ✅ Netz +10 kW, +3 €/Tag Diesel (Test Fall86) |
| 87 | Technikraum ohne Leitung | ✅ bringt nichts, Raum-Info „nicht angeschlossen“ (Fall87) |
| 88 | Kellerraum 2 m auf Fels | ✅ Aushub 600 €, Bauzeit ×1,5, kein Tragwerk nötig (Fall88) |
| 89 | Keller ohne Treppe | ✅ „nicht erreichbar“; mit Treppe im Keller erreichbar (Fall89) |
| 90 | Gästezimmer im Keller | ✅ abgelehnt mit Grund; Stockwerk −2 „Außerhalb“ (Fall90) |
| 91 | Imbiss-Gewinn | ✅ 14 € − 6 € = 8 € je Gast (Fall91); Balance-Jahrestests 0.4–0.7 weiter grün |
| – | Tech-Baum | ✅ Spalte = Tiefe der Voraussetzungen (ForschungsbaumTests), Probefoto `--forschung --baum` |

Gesamtprüfung: `pruefen` → **PRUEFUNG OK**, 420 Kerntests, Eingabeprobe ohne Fehler.

Probefotos (neu: `--geld=`, `--zeige=`, `--raumbau=VON,BIS,STOCK,ART`, `--baum`):
`--laden=kranich.json --geld=5000 --raumbau=2,4,-1,technik_strom --raumbau=4,6,-1,treppe --raumbau=6,8,-1,technik_wasser` zeigt drei Kellerbaustellen unter dem Erdgeschoss.
