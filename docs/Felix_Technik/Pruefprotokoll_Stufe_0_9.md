# Prüfprotokoll Stufe 0.9 – Vom Motel zum kleinen Tower

**17.12.2026** · Umgesetzt: Felix (Aufzug, Wegenetz, Restaurant-Technik), Leyla (Zahlen Restaurant, Aussicht, Balance Teil G), Emre (Bilder Aufzug und Restaurant) · Gegengeprüft: Leyla prüft Felix' Regeln, Felix prüft Leylas Zahlen und Testspieler, Felix prüft Emres Bilder im Probefoto ✅

| Nr. | Fall | Ergebnis |
|---|---|---|
| 99 | Aufzug über 3 Stockwerke | ✅ Weg 9 Wegmeter (warten 4 + 3 × 1 + 2) statt 39 über die Treppe (AufzugTests.Fall99) |
| 100 | Aufzug zu klein | ✅ 2 Gäste ohne Warten; 80 Gäste → Schlange und Wartezeit, Bericht am Schachtfuß (Fall100) |
| 101 | Aufzug ohne Strom | ✅ kein Schacht, Weg über die Treppe; Raumkarte „kein Strom“ (Fall101, Infotexte.Aufzug) |
| 102 | Restaurant | ✅ Gewinnschwelle ≈ 8 Zimmer (Imbiss ≈ 6), Soziales 90 statt 75; öffnet erst mit 2 Küchenkräften, Gäste essen lieber dort (RestaurantTests) |
| 103 | Aussicht | ✅ 3. Stock 2 € mehr als 1. Stock (AussichtTests) |
| 103b | Aussicht lohnt (Auflage Norman) | ✅ Bereitschaft steigt wie der Preis, Komfort +3 je Stockwerk; bei Gleichstand wählt der Gast das obere Zimmer (Annahme Q7) |
| 104 | Setzung | ✅ vorgezogen in PR 79 (SetzungGrenzeTests, BodenTests Fall 23) |
| 105 | Drei Spieljahre (Norman R25) | ✅ alle 6 Karten: Aufzug fährt, Bauten bis mindestens zum 3. Stock, keine Pleite, kein Einsturz (Balance09Tests) |

Alte Prüffälle 46, 60, 69 und 85 laufen jetzt mit der Bauliste mit Treppe im Erdgeschoss ✅. Fall 60 erlaubt Leitungen bis 15 % (R17).

Gesamtprüfung: `pruefen` → **PRUEFUNG OK**, 466 Kerntests.

Offen 🟡: Nähe-Ansicht zeigt nur den Imbiss, nicht das Restaurant. Nachfrage bleibt bei etwa 7 belegten Zimmern (Balance-Bericht Abschnitt 7).
