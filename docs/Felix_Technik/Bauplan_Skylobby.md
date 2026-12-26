# Bauplan Skylobby – Fassung 1.0

Stand 22.12.2026 · gebaut von Felix (Technik) und Emre (Bild), gegengeprüft von Leyla (Inhalt: Zahlen gegen das Konzept) · Grundlage: docs/Leyla_Inhalt/Konzept_Skylobby.md, **Norman 22.12.2026: „Freigeben wie vorgeschlagen“ ✅**

## Was gebaut ist

| Teil | Umsetzung | Status |
|---|---|---|
| Raumart | `skylobby` in raumarten.json: Gruppe Betrieb, ab 8 m, 1.800 € + 150 € je Meter über 8 m, 24 Std. Ausbau, **ab dem 4. Stockwerk**, **eine je Turm**, braucht einen Aufzug, der auf der Etage hält | ✅ |
| Forschung | `skylobby` (Thema Betrieb, 120 Punkte, 1.200 €, braucht Aufzug 1) | ✅ |
| Wirkung | src/Uprise.Core/Welt/Skylobby.cs, Zahlen in Daten/skylobby.json: Freizeit +20 in 40 Wegmetern, Komfort +5 für Zimmer bis 2 Etagen darüber oder darunter (nicht auf derselben Etage), Ruf +0,2 | ✅ |
| Funde | 6 Plätze wie im Ausstellungsraum, jeder Fund wirkt hier ×1,5 auf den Ruf | ✅ |
| Strom | 1 kW (versorgung.json) | ✅ |
| Nacht | leuchtet abends wie die Rezeption | ✅ |
| Bild | Fensterfront mit Landschaft, 6 Glaskästen links, Sessel und Pflanzen rechts (werkzeuge/grafik/raeume.py `skylobby`) | ✅ |
| Prüffälle | 118 Höhe, einmal, Aufzughalt · 119 Wirkung (Ruf, Komfort) · 120 Funde ×1,5 (tests/Uprise.Core.Tests/SkylobbyTests.cs) | ✅ |
| Terrasse | später eigenes Paket (Norman R32-2) | ⏸ |

## Annahmen (warten auf Normans Bestätigung)

- **S1 ⚪ entfällt (22.12.2026):** Der Aufschlag +150 € je Meter über 8 m ist jetzt wie freigegeben eingebaut (Raumart.EuroJeMeterMehr).
- **S2 ✅ „Geöffnet“ heißt (Norman 26.12.2026 „Ja, ohne Strom keine Wirkung“):** Die Skylobby wirkt nur, wenn ein fertiger Aufzug auf ihrer Etage hält und sie Strom hat. Sonst fallen Ruf, Komfort, Freizeit und die Wirkung der Funde dort weg (Prüffall 174).

## Probefoto

`--motel=3 --skylobby --funde=6 --ausstellen=6` baut einen Aufzug bis zum 4. Stock und die Skylobby darüber (ohne Tragwerk, nur für das Bild).
