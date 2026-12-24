# Konzept „Spezialisierung“ (OFFEN OF-090)

Fassung 1.0 · 24.12.2026 (Norman R34 ✅) · Fassung 0.1 vom 22.12.2026 geschrieben von **Leyla** (Inhalt), gegengeprüft von **Felix** (Technik: alle nötigen Zahlen gibt es im Spiel schon)
Auftrag: Norman 22.12.2026 („Wetter, dann Konzept“). Quelle: Normans Test 0.8 (T-172).

## 1. Worum geht es?

Wer sein Haus auf **eine Gästegruppe** ausrichtet, soll dafür belohnt werden, solange er das durchhält. Beispiel: ein Motel voller einfacher Zimmer für Rucksacktouristen wird bekannt als „Herberge“. Dann kommen mehr Busse, und das Haus wird billiger im Unterhalt. Wer das Profil verliert, verliert auch den Bonus.

Das macht aus „einfach immer mehr bauen“ eine echte **Entscheidung**: Breit aufstellen (sicher, aber ohne Bonus) oder spezialisieren (stärker, aber abhängig von einer Gruppe).

## 2. Was es heute schon gibt

- Zwei Gästeklassen: **Rucksacktourist** und **Standardgast** (später Geschäftsreisende, Premium, VIP, DR 7.3).
- Drei Zimmerarten (einfach, standard, komfort). Jede Klasse mag andere Zimmer.
- Wohnungen und Büros gibt es noch nicht. Das Konzept ist so gebaut, dass sie später einfach dazukommen.

## 3. Wie wird gemessen? (Vorschlag)

- Gezählt werden die **Gästenächte der letzten 7 Tage** je Gästeklasse. Das ist fair, weil ein einzelner schlechter Tag nichts kaputt macht.
- **Profil erreicht:** Eine Klasse hat mindestens **70 %** der Nächte und das Haus mindestens **6 belegte Zimmer** im Schnitt.
- **Profil gehalten:** Es bleibt, solange der Anteil über **60 %** liegt. Fällt er darunter, gibt es **3 Tage Schonfrist** mit Warnung, dann ist das Profil weg.

| Stufe | Anteil der Nächte | Ø belegte Zimmer |
|---|---|---|
| Bronze | ab 70 % | ab 6 |
| Silber | ab 80 % | ab 12 |
| Gold | ab 90 % | ab 20 |

## 4. Was bringt es? (Startwerte zum Ausprobieren)

| Profil | Bronze | Silber | Gold |
|---|---|---|---|
| **Herberge** (Rucksacktouristen) | Busse bringen +15 % Gäste, Unterhalt einfacher Zimmer −10 % | +25 %, −15 % | +35 %, −20 % |
| **Gasthaus** (Standardgäste) | Zahlungsbereitschaft +5 %, Ruf +0,1 | +8 %, +0,2 | +12 %, +0,3 |
| später **Geschäftshotel**, **Wohnturm**, **Bürohaus** | z. B. schnellere Forschung (Büros), feste Mieteinnahmen und mehr Kreditrahmen (Wohnungen) | | |

Dazu passend: **Forschung im passenden Thema** läuft +10/15/20 % schneller (Herberge: „Betrieb und Gäste“, Gasthaus: „Wohnkomfort“).

**Nachteil (Vorschlag):** Die andere Gruppe kommt **5 % seltener**, weil das Haus „nicht für sie“ wirkt. Ohne Nachteil wäre Spezialisieren immer richtig und keine Entscheidung mehr.

**Ohne Profil („gemischt“):** kein Bonus, aber das Haus hängt nicht von einer Gruppe ab (z. B. Schlechtwetter oder Saison trifft es weniger hart).

## 5. Wo sieht man es? (Emre prüft die Form)

- Neuer Bereich **„Firmendaten“** im Verwaltungsfenster (Reiter Turm): Balken je Gästeklasse mit Anteil der Nächte, das Profil-Abzeichen (Bronze/Silber/Gold) und „Noch 4 % bis Silber“.
- Meldung beim Erreichen, bei Gefahr (Schonfrist) und beim Verlust.
- Kleines Abzeichen neben dem Ruf in der Kopfleiste (L15: wenig Platz, viel Info).

## 6. Technik in Kürze (Felix)

- Neuer Kernbaustein `Profilwaechter` (ohne Godot), Werte in `spezialisierung.json`, je Regel ein Prüffall.
- Liest die Gästenächte je Klasse aus dem Gästesystem, rechnet täglich um Mitternacht, speichert nur Profil, Stufe und Schonfrist.
- Boni wirken über vorhandene Stellen: Anreise (Busse), Betriebskosten (Unterhalt), Zahlungsbereitschaft, Ruf, Forschungstempo.
- Aufwand: etwa so groß wie die Skylobby (ein Teil Kern, ein Teil Anzeige, ein Balance-Lauf).

## 7. Entscheidungen (Runde R34)

- **R34-1 Messen und Stufen:** 70/80/90 % der Gästenächte der letzten 7 Tage, 3 Tage Schonfrist. **Norman 24.12.2026: „Ja, so“ ✅**
- **R34-2 Nachteil:** Die andere Gästegruppe kommt 5 % seltener. **Norman 24.12.2026: „Ja, kleiner Nachteil“ ✅**

Nächster Schritt: Bauplan durch Felix (docs/Felix_Technik/Bauplan_Spezialisierung.md).
