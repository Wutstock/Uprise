# Kurzkonzept: Meilensteine mit Belohnung und zentrale Infoleiste

Fassung 0.1 · 25.12.2026 · Leyla (Inhalt), geprüft von Felix (Technik) · OFFEN OF-089

## 1 Worum es geht
Norman 25.12.2026: Meilensteine bekommen Belohnungen. Sie erscheinen oben im Bild wie die bisherigen Hinweise, mit eigenen Icons, weil sie eine andere Art von Nachricht sind. Diese Leiste oben wird **die zentrale Infoleiste für den Spieler**.

Heute gibt es schon 15 Meilensteine (`meilensteine.json`, Turm-Übersicht seit 10.12.). Sie geben nur eine kurze Meldung und stehen in Verwaltung → Turm. Oben gibt es nur das rote Warnsymbol ⚠ mit der Liste der dringenden Probleme.

## 2 Die Infoleiste oben (Grundsatz, Normans Vorgabe)
Neben dem roten Warnsymbol stehen künftig mehrere runde Abzeichen, jedes mit Zahl. Ein Klick öffnet die Liste darunter, wie heute beim Warnsymbol. Ein Abzeichen ohne Einträge wird ausgeblendet, damit die Leiste ruhig bleibt.

| Abzeichen | Farbe und Icon | Was darin steht | Verschwindet |
|---|---|---|---|
| ⚠ Probleme | rot, Warndreieck (wie heute) | Einsturzgefahr, kein Strom, Gäste warten, Pleite droht | wenn das Problem gelöst ist |
| ★ Erfolge | gold, Pokal | erreichte Meilensteine mit **Belohnung zum Abholen** | nach dem Abholen |
| ✉ Neuigkeiten | blau, Brief | Freischaltungen (neue Gästeklasse, Forschung fertig, neuer Raum), Wetterwarnung, Fund entdeckt | nach dem Lesen oder nach 2 Spieltagen |

Vorrang: Probleme stehen immer ganz links. Ein neuer Eintrag lässt sein Abzeichen kurz aufleuchten und spielt den passenden Ton (Erfolg: neuer heller Klang; Neuigkeit: der bisherige Meldungston). Die kurze Meldungszeile unten links bleibt für schnelle Rückmeldungen beim Bauen („Träger gebaut“).

Icons zeichnet Emre im Pixel-Holz-Stil (16 × 16, verdoppelt), passend zum Warnsymbol.

## 3 Meilensteine: mehr und in Stufen
Aus 15 werden etwa 32 Meilensteine in 8 Gruppen, je mit Bronze, Silber und Gold:

| Gruppe | Bronze | Silber | Gold |
|---|---|---|---|
| Gäste gleichzeitig | 5 | 25 | 100 |
| Gästezimmer | 5 | 20 | 50 |
| Bewertung | 3 Sterne | 4 Sterne | 5 Sterne |
| Höhe | 2 Stockwerke | 5 Stockwerke | 10 Stockwerke |
| Tagesgewinn | 100 € | 500 € | 2.000 € |
| Forschung | 5 Projekte | 15 Projekte | alle eines Themas |
| Sicher gebaut | 30 Tage ohne Einsturz | 1 Jahr | 3 Jahre |
| Besondere Gäste | erster Geschäftsreisender | erster Premiumgast | erster VIP |

Dazu bleiben Einzelstücke wie „Der erste Gast“ und „Erste Skylobby“. Alles steht in der Datei, nicht im Code. Alte Spielstände behalten ihre erreichten Meilensteine; was schon erreicht war, gibt **keine** Belohnung nachträglich.

## 4 Belohnungen (Vorschlag, Frage R41-1)
Jeder Meilenstein bringt eine kleine Belohnung, passend zur Gruppe:

- **Geld** für Gäste, Zimmer und Gewinn: Bronze 300 €, Silber 1.000 €, Gold 3.000 €.
- **Forschungspunkte** für Forschung und Höhe: Bronze 5 FP, Silber 15 FP, Gold 30 FP.
- **Boost auf Zeit** für Bewertung, Sicher gebaut und Besondere Gäste: z. B. 3 Tage +25 % Forschungstempo oder 3 Tage +10 % Gäste.

Leitplanken: Zusammen bringen alle Belohnungen im ersten Jahr höchstens etwa 10 % dessen, was das Haus selbst verdient. Sie sollen sich gut anfühlen, aber kein Spiel entscheiden. Keine Belohnung lässt sich kaufen (kein Pay-to-Win, DR 17).

**Abholen:** Die Belohnung wartet im Abzeichen ★, bis man klickt (Ton „Kasse“, kleine schwebende Zahl). Wer nicht klickt, bekommt sie nach 3 Spieltagen automatisch. So geht nichts verloren, und das Abholen macht Freude.

## 5 Was sich sonst ändert
- Verwaltung → Turm zeigt alle Meilensteine mit Stufe (Bronze/Silber/Gold), Fortschritt und Belohnung.
- Spielstand: abgeholte und wartende Belohnungen, laufende Boosts.
- Prüffälle (Vorschlag 155–160): Stufen, Belohnung einmalig, Abholen und Automatik nach 3 Tagen, Boost läuft ab, Infoleiste sortiert und blendet leere Abzeichen aus, alter Spielstand ohne Nachzahlung.

## 6 Annahmen des Teams (gelten, bis Norman etwas anderes sagt)
- M-1: Neuigkeiten verschwinden nach 2 Spieltagen von selbst.
- M-2: Boosts derselben Art verlängern sich, statt sich zu stapeln.
- M-3: Im Sandkasten gibt es keine Belohnungen, nur die Liste.
