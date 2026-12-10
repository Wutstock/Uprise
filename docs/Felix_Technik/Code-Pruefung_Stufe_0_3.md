# Code-Prüfung nach Stufe 0.3 gegen die Code-Richtlinie

**Datum:** 09.12.2026 · **Prüfer:** Felix (Technik) · **Gegengelesen:** Emre ✅
**Geprüft:** Stand nach Commit `f2d28a8`, gegen `docs/Code-Richtlinie.md` (Leitplanke L12)
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Das Fundament ist gut: Die Spiellogik ist sauber von der Anzeige getrennt, läuft ohne Godot und ist mit 123 automatischen Tests abgesichert. Die Zahlen stehen schon in Dateien. Vier Stellen sind aber mit jeder Stufe gewachsen und machen inzwischen zu viel auf einmal. Bevor das Motel dazukommt (Geld, Gäste, Personal, viele neue Fenster), bauen wir diese vier Stellen um. Das Spiel sieht danach genauso aus wie vorher, nur der Code ist ordentlicher. Die Tests zeigen, dass nichts kaputtgeht.

---

## 2. Was schon passt ✅

| Punkt | Befund |
|---|---|
| Schichten | Kern (`src/Uprise.Core`) ohne Godot; Darstellung liest nur und ruft Befehle auf (L2, L4) |
| Meter statt Pixel | Umrechnung nur in `godot/Darstellung/Mass.cs` (L3) |
| Daten statt Code | Materialien (`materials.json`) und Statikregeln (`statikregeln.json`) als Dateien, beim Laden geprüft |
| Werte | `Punkt`, `Bauteil`, `Testlast`, `Truemmer`, `Gruendung` sind unveränderliche `record`s |
| Fehler | Statik liefert Ergebnis mit Fehlertext statt Absturz (L8) |
| Tests | 123 Kern-Tests nach Prüffällen benannt, Eingabeprobe 40 Schritte |
| Qualität | 0 Warnungen, `Nullable` an, Spielstände rückwärtskompatibel, Zufall mit Startzahl |

---

## 3. Befunde

| # | Stelle | Befund | Richtlinie | Wann |
|---|---|---|---|---|
| C-01 | `godot/Darstellung/Hauptszene.cs` (708 Zeilen, 41 Methoden) | Macht alles auf einmal: Eingabe, alle Werkzeuge, Zeit, Meldungen, Speichern, Laden, Beispiele. Werkzeuge hängen an `switch`-Ketten. | 3.1 eine Aufgabe, erweitern statt ändern; 4.5 Werkzeuge als Klassen | ✅ U1 (09.12.2026) |
| C-02 | `godot/Darstellung/Oberflaeche.cs` (550 Zeilen) | Eine Klasse für alle Leisten, Infofenster, Legende, Warnmeldung, Rückfrage. 0.4 bringt Statusleiste, Baumenü, Kontextmenü, Verwaltung – das passt hier nicht mehr hinein. | 4.5 ein Baustein je UI-Teil | ✅ U2 (09.12.2026) |
| C-03 | `src/Uprise.Core/Statik/Statikrechnung.cs` (682 Zeilen), Methode `Rechne` (≈ 330 Zeilen) | Modellaufbau, Lasten, Lösen und Auswerten in einer Methode einer statischen Klasse. Rechnet richtig und schnell, ist aber schwer zu ändern. | 3.3 Methodenlänge; 3.1 eine Aufgabe | ✅ U3 (09.12.2026): 8 Klassen, längste Methode ≈ 40 Zeilen, Leistung gleich (10.000 Teile 54–115 ms) |
| C-04 | `src/Uprise.Core/Bauwerk.cs` (387 Zeilen, 34 Methoden) | Bauteile **und** Testlasten, Trümmer, Boden, Setzungen, Schäden, Spielzeit. Das Motel bräuchte noch Räume und Baustellen dazu. | 3.1 eine Aufgabe | ✅ U4 (09.12.2026): `Grundstueck` (Boden, Setzungen, Trümmer) getrennt; `Bauwerk` 387 → 310 Zeilen. 🟡 `Spielwelt` folgt mit Teil B, sobald sie mehr als Bauwerk und Uhr hält |
| C-05 | `src/Uprise.Core/Versagen/Zeitlauf.cs` | Uhr, Versagen, Einsinken und Meldungstexte in einer Klasse. Mit Geld, Gästen und Bau kämen drei weitere Systeme dazu. | 3.2 ein Takt für alle Spielzeit-Systeme | ✅ U4 (09.12.2026): `ISpielsystem` mit `Versagenssystem` und `Setzungssystem`; `Zeitlauf` ist nur noch die Uhr und treibt alle Systeme an; eine Datei je Typ |
| C-06 | Texte (≈ 210 Zeilen mit deutschen Sätzen in Kern und Darstellung) | Meldungen und Beschriftungen stehen fest im Code. | 4.1 Sprachdatei | ✅ U5 (09.12.2026): 271 Texte über `T(…)`, Sprachdatei `godot/texte/texte.csv`, Test hält sie vollständig |
| C-07 | Tasten in `Hauptszene.Taste` | fest verdrahtet (`Key.Q`, `Key.Space` …) | 4.1 Eingabetabelle (`InputMap`) | ✅ U5 (09.12.2026): 16 Aktionen in `Tastenbelegung`, Kamera eingeschlossen |
| C-08 | `Bauwerk`-Konstruktor | holt sich `Regelwerk.Standard()` selbst, wenn keins übergeben wird | 3.1 Abhängigkeiten von außen | ✅ U4: Regelwerk ist Pflicht im Konstruktor |
| C-09 | `Versagensrechnung`, `Gruendungsrechnung`, `Tragpruefung` (statisch) | reine Rechnungen ohne Zustand – nach Richtlinie 3.2 erlaubt | 3.2 | ✅ bleibt so |
| C-10 | `Eingabeprobe.cs`, `Probefoto.cs` liegen zwischen den Spielklassen | Prüfhilfen | 4.5 eigener Ordner `godot/Pruefung/` | ✅ U1 |
| C-11 | `Beispielbauten.cs` im Kern | Prüfbauten im Spielkern; im Motel gibt es den Sandkasten weiter | – | ⏸ bleibt, solange der Sandkasten bleibt |

---

## 4. Vorgehen

- Umbau **vor** den neuen Motel-Teilen, jeweils in eigenem Schritt mit eigenem Commit; nach jedem Schritt `pruefen.cmd` grün und Leistung gemessen.
- **Kein neues Verhalten im Umbau.** Was sich für den Spieler ändert, steht im Bauplan 0.4 und kommt erst danach.
- Die Eingabeprobe bleibt die Absicherung für die Bedienung, die Kern-Tests für die Rechnung.
- Gegenprüfung jedes Umbauschritts durch Emre (Durchsicht gegen die Richtlinie).
