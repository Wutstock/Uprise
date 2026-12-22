# Konzept Skylobby – Fassung 1.0

Stand 22.12.2026 · geschrieben von Leyla (Inhalt), gegengeprüft von Felix (Technik, machbar mit dem heutigen Code) und Emre (Form) · **Norman 22.12.2026: „Freigeben wie vorgeschlagen“ ✅** (R32-1 ab 4. Stock, eine je Turm; R32-2 Terrasse später als eigenes Paket). Umsetzung: docs/Felix_Technik/Bauplan_Skylobby.md

Grundlage: Designreferenz 3.7 („Terrassen … als Skylobby für alle“), Normans Wunsch vom 21.12.2026 (ausgestellte Funde in einer Lobby auf einer Zwischenstufe im Turm), Runde R31 (erst Ausstellungsraum, Skylobby als eigenes Paket) und Normans Karte vom 22.12.2026 („Alles, Skylobby danach“).

## 1. Was ist die Skylobby?

Eine offene Etage hoch oben im Turm, für alle Gäste. Dort sitzen Gäste mit Aussicht, warten auf den Aufzug und schauen sich Fundstücke an. Die Skylobby ist der erste Raum, der den Turm von außen besonders macht: große Fenster, Sitzgruppen, Pflanzen und Glasvitrinen.

## 2. Vorschlag in Zahlen (Startwerte, Leyla)

| Punkt | Vorschlag |
|---|---|
| Freischalten | Forschung „Skylobby“ (Thema Betrieb), braucht Aufzug 1; 120 Punkte, 1.200 € |
| Wo | ab dem **4. Stockwerk**, **eine je Turm** (mehr erst mit Expressaufzügen, späteres Paket) |
| Größe und Preis | mindestens 8 m breit, ein Stockwerk hoch; Ausbau 1.800 € + 150 € je Meter über 8 m |
| Anbindung | braucht einen Aufzughalt auf dieser Etage (sonst „nicht erreichbar“) |
| Strom | 1 kW (Licht, Kaffeemaschine) |
| Wirkung Freizeit | +20 Freizeit für Gäste in 40 Wegmetern (Ausstellungsraum: +15 in 25) |
| Wirkung Komfort | Zimmer auf den 2 Etagen darüber und darunter: Komfort +5 (ruhiger Treffpunkt in der Nähe) |
| Funde | 6 Plätze für Funde; ein Fund wirkt hier **×1,5** auf den Ruf (sieht jeder, der vorbeifährt) |
| Ruf | einmalig +0,2 Ruf, solange die Skylobby geöffnet ist („Wahrzeichen“) |
| Personal | keins nötig; Reinigung wie Flure |
| Nacht | leuchtet abends wie die Rezeption (Tag und Nacht, OF-079) |

## 3. Was noch nicht dabei ist (später)

- **Terrasse außen** mit Geländer und Pflanzen: braucht eine Statik-Neuheit (Kragarm, das Bauteil ragt aus dem Turm heraus). Vorschlag: eigenes kleines Paket nach der Skylobby.
- **Umsteigen** zwischen Express- und Nahverkehrsaufzug: erst wenn es Expressaufzüge gibt.
- **Pools** (DR 3.7): eigenes Paket.

## 4. Umsetzung (Felix, grob)

1. Raumart „skylobby“ in raumarten.json (abStockwerk 4, einmalig, braucht Aufzughalt), Forschung in forschung.json.
2. Wirkungen über die vorhandenen Bausteine: Freizeit wie Ausstellungsraum, Komfort je Nähe, Fundplätze wie Vitrine (Faktor ×1,5).
3. Bild (Emre): breite Fensterfront, Sofas, Pflanzen, 6 Glasvitrinen; nachts warmes Licht.
4. Prüffälle 118–120: nur ab 4. Stock und nur einmal; Wirkung auf Freizeit/Komfort; Funde zählen ×1,5.
5. Balance (Leyla): Lohnt sich die Skylobby im 3. Spieljahr? Ziel: zahlt sich über Ruf und Freizeit in etwa 1 Jahr aus.

## 5. Fragen an Norman (Runde R32)

- **R32-1 Ab welcher Höhe und wie viele?** Vorschlag: ab dem 4. Stockwerk, eine je Turm.
- **R32-2 Terrasse gleich mit?** Vorschlag: erst die Skylobby innen, die Terrasse als eigenes kleines Paket danach.
