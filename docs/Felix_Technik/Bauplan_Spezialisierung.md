# Bauplan Paket „Spezialisierung“ – Fassung 1.0

Stand 24.12.2026 · geschrieben von Felix (Technik), Zahlen von Leyla (Inhalt), Anzeige von Emre (Form) · gegengeprüft von Leyla gegen das Konzept 1.0 · **Norman 24.12.2026, R35: „Freigeben wie vorgeschlagen“ ✅** · gebaut 24.12.2026 (Abschnitt 8)

Grundlage: docs/Leyla_Inhalt/Konzept_Spezialisierung.md Fassung 1.0 (Norman R34-1 „Ja, so“, R34-2 „Ja, kleiner Nachteil“, 24.12.2026), OFFEN OF-090, Normans Test 0.8 (T-172).

## 1. Was es heute im Spiel gibt (Felix hat nachgesehen)

- Jeder Gast hat eine Klasse (Rucksacktourist oder Standardgast). Die Belegung wird täglich gespeichert, aber nicht je Klasse.
- Busse bringen fast nur Rucksacktouristen (90 %), Zufallsgäste halb und halb (gaeste.json „anreise“).
- Zahlungsbereitschaft, Ruf-Zuschläge (Funde, Skylobby), Unterhalt je Raum und das Forschungstempo haben schon feste Stellen, an denen ein Bonus andocken kann.
- Es gibt noch keine „Firmendaten“-Seite.

## 2. Was gebaut wird

| Teil | Inhalt |
|---|---|
| A Messen | Neuer Kernbaustein `Profilwaechter` (ohne Godot): zählt um Mitternacht die Gästenächte je Klasse, rechnet den Anteil der letzten 7 Tage und den Schnitt belegter Zimmer. Werte in `Daten/spezialisierung.json`. |
| B Profil und Stufe | Profil erreicht ab 70 % und Ø 6 belegten Zimmern (Bronze), Silber ab 80 %/12, Gold ab 90 %/20. Unter 60 % startet die Schonfrist von 3 Tagen mit Warnung, danach ist das Profil weg. Meldungen bei Erreichen, Aufstieg, Gefahr und Verlust. Gespeichert werden nur Profil, Stufe und Schonfrist (+ die 7 Tageswerte). |
| C Boni | **Herberge** (Rucksack): Busse +15/25/35 %, Unterhalt einfacher Zimmer −10/15/20 %. **Gasthaus** (Standard): Zahlungsbereitschaft +5/8/12 %, Ruf +0,1/0,2/0,3. Forschung im passenden Thema +10/15/20 % (Herberge „Betrieb und Gäste“, Gasthaus „Wohnkomfort“). |
| D Nachteil | Die jeweils andere Klasse kommt 5 % seltener (Zufallsgäste und Busse). |
| E Anzeige | Verwaltung → Reiter Turm → Bereich „Firmendaten“: Balken je Gästeklasse, Abzeichen Bronze/Silber/Gold, „Noch 4 % bis Silber“, Schonfrist-Hinweis. Kleines Abzeichen neben dem Ruf in der Kopfleiste. Probefoto `--profil=herberge:2`. |
| F Balance | Prüffall-Lauf: Erreicht der Testspieler mit dem heutigen Bauplan ein Profil? Bleibt die Belegung im 3. Jahr ≥ 8,0 (Prüffall 105)? |

## 3. Startwerte (Annahmen 🟡 bis Norman sie bestätigt)

- Alle Zahlen aus dem Konzept 1.0, in `spezialisierung.json`.
- S-1: Gezählt werden **belegte Zimmernächte** (ein Gast mit 3 Nächten zählt 3-mal), nicht Ankünfte.
- S-2: Die ersten 7 Spieltage gibt es kein Profil (zu wenig Werte).
- S-3: Busse +x % heißt: jeder Bus bringt im Schnitt x % mehr Gäste, nicht mehr Busse.

## 4. Prüffälle

- 128: 70 % Rucksack-Nächte und Ø 6 Zimmer → Herberge Bronze; 69 % → kein Profil.
- 129: Anteil fällt unter 60 % → Warnung, nach 3 Tagen weg; steigt er vorher wieder, bleibt das Profil.
- 130: Boni wirken (Busgäste, Unterhalt, Zahlungsbereitschaft, Ruf, Forschung) und der Nachteil (−5 % andere Klasse).
- 131: Speichern und Laden behalten Profil, Stufe und Schonfrist.
- 132: Balance – Prüffall 105 bleibt grün.

## 5. Reihenfolge

A → B → C/D → E → F, je Teil grüne Tests, am Ende Exe und Foto-Checkliste.

## 6. Später (nicht in diesem Paket)

Geschäftshotel, Wohnturm, Bürohaus (kommen mit den neuen Gästeklassen bzw. Wohnungen und Büros).

## 7. Frage an Norman (Runde R35)

- **R35:** Bauplan so freigeben, mit den Annahmen S-1 bis S-3? **Vorschlag: ja.** → **Norman 24.12.2026: „Freigeben wie vorgeschlagen“ ✅**

## 8. Umsetzungsstand (24.12.2026)

Gebaut von Felix (Technik) und Emre (Anzeige), Zahlen Leyla; gegengeprüft von Leyla (Regeln gegen Konzept 1.0) und Emre (Probefotos).

| Teil | Stand | Wo |
|---|---|---|
| A Messen | ✅ | `src/Uprise.Core/Spezialisierung/Profilwaechter.cs`, Werte `Daten/spezialisierung.json`; Spielwelt zählt um Mitternacht die Gäste je Klasse |
| B Profil und Stufe | ✅ | Meldungen bei Erreichen, Aufstieg, Absinken, Gefahr, Rettung und Verlust; Speichern im Spielstand (`profil`) |
| C Boni | ✅ | Anreise (Gäste je Bus), Betriebskosten (Wartung + Verbrauch), Zahlungsbereitschaft, Ruf (Bewertung.Zusatz), Forschung (Themenfaktor) |
| D Nachteil | ✅ | Zufallsgäste und Busgäste der anderen Klasse kommen 5 % seltener |
| E Anzeige | ✅ | Verwaltung → Turm → „Firmendaten“ (Balken, Profil, Boni, nächste Stufe, Schonfrist); Abzeichen „◆ Herberge“ neben den Sternen (⚠ in der Schonfrist), Farbe Bronze/Silber/Gold; Probefoto `--profil=herberge:2[:1]` |
| F Balance | ✅ 🟡 | Prüffall 105 (= 132) grün, siehe unten |

Prüffälle 128–131 in `tests/Uprise.Core.Tests/SpezialisierungTests.cs`, 132 in `Balance09Tests` (Ausgabe „Profil:“).

**Kleine Festlegungen beim Bauen (Norman 24.12.2026: „passt alles so“ ✅):**

- S-4: Die Zahlungsbereitschaft des Gasthauses gilt für alle Gäste, nicht nur Standardgäste.
- S-5: „Unterhalt einfacher Zimmer“ = Wartung und Verbrauch je Nacht der einfachen Zimmer.
- S-6: Zwischen 60 und 70 % bleibt das Profil auf Bronze. Eine höhere Stufe sinkt sofort, wenn ihre Werte fehlen (Schonfrist nur unter 60 %).
- S-7: Wer das Profil verliert, kann am selben Tag das andere bekommen, wenn dessen Werte stimmen.

**Balance (Prüffall 105, 6 Karten, 3 Spieljahre):** Belegung im 3. Jahr Ø 11,0–12,3 Zimmer (Ziel ≥ 8,0), keine Pleite, kein Einsturz. Der Testspieler richtet sich nicht aus und baut gemischt; trotzdem stehen 2 von 6 Karten am Ende bei „Gasthaus Bronze“, weil Autogäste immer Standardgäste sind (Anteil Standard 60–75 %). 🟡 Beobachten: Das Gasthaus kommt leicht „von allein“, die Herberge nur mit Absicht (viele Busse, einfache Zimmer).

Nebenbefund: Auf Karte 3 kündigte mit mehr Gästen das ganze Personal wegen Überlastung, danach kam niemand mehr ins Haus. Der Testspieler stellt jetzt wie ein echter Spieler morgens Ersatz für gekündigte Kräfte ein (SpielsimulationTests).
