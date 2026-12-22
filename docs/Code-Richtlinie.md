# Code-Richtlinie Uprise

**Fassung:** 1.3 · **Datum:** 22.12.2026 · **Verantwortlich:** Felix (Technik) · **Gegengelesen:** Emre (Verständlichkeit) ✅
**Grundlage:** Norman, 09.12.2026: „Das ganze bitte objektorientiert und wartungsfreundlich aufbauen, wie es der Standard für solche Projekte ist (das bitte festschreiben für die Kollegen).“
**Festgehalten als:** Leitplanke **L12** in `Designreferenz_v0_24.md` (Drive). Diese Datei ist die ausführliche Fassung für das Team.
**Gilt für:** allen Code in diesem Repo, ab Stufe 0.4 verbindlich. Bestehender Code wird schrittweise angepasst (Bauplan 0.4, Abschnitt „Umbau“).

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

- Jede Klasse hat **eine Aufgabe**. Eine Klasse für „Geld“ kümmert sich nur um Geld, nicht auch noch um die Anzeige oder das Speichern.
- **Spiellogik und Anzeige sind getrennt.** Die Spiellogik (Kern) läuft ohne Godot und wird mit automatischen Tests geprüft. Die Anzeige (Godot) zeigt nur an und leitet Klicks weiter.
- **Zahlen und Texte stehen in Dateien**, nicht im Code. Leyla kann Preise ändern, ohne Code anzufassen. Englisch kommt später dazu, ohne den Code zu ändern.
- **Jede neue Regel bekommt einen Test.** `pruefen.cmd` muss vor jedem Commit „PRUEFUNG OK“ zeigen.
- Das ist der übliche Standard für C#-Spiele dieser Größe (Prinzipien „SOLID“, Microsoft-Schreibweise für C#, Godot-Empfehlungen).

---

## 2. Aufbau des Projekts (Schichten)

| Schicht | Ordner | Darf benutzen | Darf **nicht** benutzen |
|---|---|---|---|
| **Kern** (Spiellogik, Simulation, Regeln) | `src/Uprise.Core` | nur .NET | Godot, Dateisystem direkt, Zufall ohne Startzahl |
| **Daten** (Zahlen, Texte) | `src/Uprise.Core/Daten`, `godot/texte` | – | – |
| **Darstellung** (Godot) | `godot/` | Kern, Godot | Spielregeln selbst rechnen |
| **Tests** | `tests/` | Kern | Godot |

- Die Darstellung **fragt** den Kern und **ruft Befehle** auf. Sie entscheidet keine Spielregel (Leitplanke L2).
- Der Kern meldet Änderungen über **Ereignisse** (`event`), die Darstellung hört zu. Der Kern kennt die Darstellung nicht.
- Positionen im Kern sind **Meter** (L3), Pixel gibt es nur in der Darstellung.
- Ein Fehler in der Simulation wirft keine Ausnahme bis ins Spiel, sondern liefert ein Ergebnis mit Fehlertext (L8).

---

## 3. Objektorientierung

### 3.1 Grundsätze (SOLID)

| Regel | Was das bei uns heißt |
|---|---|
| **Eine Aufgabe je Klasse** (Single Responsibility) | Statik rechnen, Versagen fortschreiben, Geld buchen, Gäste verteilen: je eine eigene Klasse. Faustregel: Lässt sich die Aufgabe nicht in einem Satz ohne „und“ sagen, ist die Klasse zu groß. |
| **Erweitern statt ändern** (Open/Closed) | Neue Raumarten, Werkzeuge, Meldungen kommen als **neue Klasse oder neuer Datensatz** dazu, ohne bestehende `switch`-Ketten zu verlängern. |
| **Austauschbar** (Liskov) | Wer eine Schnittstelle erfüllt, verhält sich überall gleich (z. B. jedes `IWerkzeug`). |
| **Kleine Schnittstellen** (Interface Segregation) | Lieber `IHatKosten` und `IHatBelegung` als eine große `IRaum` mit zwanzig Methoden. |
| **Abhängigkeiten von außen** (Dependency Inversion) | Klassen bekommen, was sie brauchen, im **Konstruktor** (z. B. Regelwerk, Zufallsquelle, Uhr). Kein verstecktes `Standard()` tief im Code, damit Tests eigene Werte einsetzen können. |

### 3.2 Bausteine

- **Werte** (Punkt, Geldbetrag, Zeitpunkt) sind `readonly record struct` oder `record`: unveränderlich, mit Gleichheit nach Inhalt.
- **Dinge mit Zustand** (Bauwerk, Kasse, Gast, Mitarbeiter) sind `sealed class` mit privaten Feldern. Änderungen nur über Methoden mit sprechendem Namen (`Buchen`, `Einchecken`), nie über öffentliche Setter.
- **Regeln und Rechnungen ohne eigenen Zustand** dürfen `static` sein, wenn sie reine Funktionen sind (gleiche Eingabe → gleiches Ergebnis). Sobald sie Einstellungen brauchen, werden sie eine Klasse mit Konstruktor.
- **Vererbung sparsam:** Zusammensetzen (Komposition) und Schnittstellen vor tiefen Klassenbäumen. Höchstens eine Ebene abstrakte Basisklasse.
- **Ein öffentlicher Typ je Datei**, Dateiname = Typname. `partial` nur für Godot-Klassen oder zum Aufteilen sehr großer Zeichenroutinen.
- **Ereignisse statt Abfragen in Schleifen:** Der Kern meldet „Tag vorbei“, „Raum fertig“, „Gast angekommen“ als `event`.
- **Spielzeit-Systeme** (Bau, Gäste, Geld, Versagen, Einsinken) hängen sich an **einen Takt** (`ISpielsystem.Fortschreiten(Spielzeit)`), statt jedes für sich die Uhr zu lesen.

### 3.3 Grenzen (Faustwerte, kein Selbstzweck)

| | Richtwert | Was tun, wenn überschritten |
|---|---|---|
| Methode | bis etwa **40 Zeilen** | in benannte Schritte aufteilen |
| Klasse | bis etwa **300 Zeilen** | nach Aufgaben aufteilen |
| Parameter | bis **5** | Parameter-Objekt (`record`) bilden |
| Verschachtelung | bis **3** Ebenen | früh zurückkehren, Hilfsmethode |

Ausnahmen (z. B. die eigentliche Rechenschleife des Lösers) werden im Kopfkommentar begründet.

---

## 4. Wartungsfreundlich

### 4.1 Daten statt Code

- **Spielwerte** (Preise, Bauzeiten, Gästewerte, Gehälter, Schwellen) stehen in JSON-Dateien unter `src/Uprise.Core/Daten/` und werden beim Start eingelesen und geprüft. Fehlt ein Wert oder ist er unsinnig, gibt es eine klare Fehlermeldung beim Laden, nicht mitten im Spiel.
- **Keine „magischen Zahlen“** im Code. Erlaubt sind nur Naturkonstanten (9,81) und technische Werte mit Namen (`const double Toleranz = 1e-9`).
- **Texte** für Spieler laufen immer über `T("…")` (`Uprise.Core.Texte.Sprache`). Der deutsche Satz selbst ist der Schlüssel, Werte kommen als Platzhalter: `T("Überlappt mit {0} Nr. {1}.", art, id)`, nie `$"…"` oder `+` zusammengesetzt. Alle Texte stehen in der **Sprachdatei** `godot/texte/texte.csv` (Spalten deutsch;englisch). Ein Test meldet neue Texte, die dort fehlen; ergänzen mit `UPRISE_TEXTE_SCHREIBEN=1 dotnet test`. Zahlen schreibt `T` in der Schreibweise der Sprache (deutsch: Komma). So kommt Englisch später ohne Code-Änderung dazu (UI-Konzept F-UI-09).
- **Tasten** laufen über die Godot-Eingabetabelle (`InputMap`) mit benannten Aktionen (`tempo_pause`, `zur_meldung`), damit sie in den Optionen umbelegbar sind. Alle Aktionen und ihre Standardtasten stehen in `godot/Darstellung/Tastenbelegung.cs`; der übrige Code fragt nur Aktionen ab, nie `Key.…`.

### 4.2 Namen und Schreibweise

- **Fachbegriffe auf Deutsch**, wie in der Designreferenz (`Bauwerk`, `Gruendung`, `Gast`). Umlaute im Code als ae/oe/ue/ss, in Texten für Spieler echt.
- **Schreibweise nach Microsoft-Standard für C#:** Klassen, Methoden, Eigenschaften `PascalCase`; lokale Variablen und Parameter `camelCase`; private Felder `_camelCase`; Schnittstellen mit `I` (`IWerkzeug`).
- Methoden heißen nach dem, was sie **tun** (`Buchen`, `Berechne`), Eigenschaften nach dem, was sie **sind** (`Kontostand`).
- Einheiten im Namen, wo es nicht eindeutig ist: `LaengeMeter`, `LastKN`, `PreisEuro`, `DauerStunden`.

### 4.3 Kommentare und Doku

- Jede öffentliche Klasse und Methode hat einen kurzen `/// <summary>` **warum** und **wofür**, mit Verweis auf Designreferenz, Zahlenpaket oder Bauplan, z. B. „(Zahlenpaket 7.2)“.
- Kein auskommentierter alter Code. Was weg ist, findet man in Git.
- Entscheidungen, die nicht im Code stehen können, gehören in den Bauplan der Stufe.

### 4.4 Qualität und Prüfung

- **0 Warnungen** (`TreatWarningsAsErrors`, `Nullable` an – steht in `Directory.Build.props`).
- **Jede Spielregel hat mindestens einen Test** im Kern (`tests/`), benannt nach dem Prüffall des Bauplans (`Fall06_…`).
- **Eingabeprobe** im Spiel für jede neue Bedienung (`godot/Darstellung/Eingabeprobe.cs`).
- Vor jedem Commit: `pruefen.cmd` → „PRUEFUNG OK“. Danach committen und pushen (Projektregel).
- **Zufall nur mit Startzahl** (`Random(startzahl)`), damit ein Spielstand und ein Fehler wiederholbar sind.
- **Spielstände** bleiben rückwärtskompatibel: neue Felder sind optional, alte Spielstände laden weiter (mit Test).
- **Leistung** wird in Release gemessen; Ziel bleibt unter 100 ms je Statikrechnung bei 10.000 Teilen.

### 4.5 Godot-Teil

- **Eine Szene bzw. Klasse je UI-Baustein** (Statusleiste, Baumenü, Infofenster, Meldungskärtchen, Verwaltungsfenster …). Die Hauptszene setzt sie nur zusammen.
- **Werkzeuge** (Bauen, Auswahl, Abriss, Testlast, Bohrung, Raum ziehen …) sind je eine Klasse mit gemeinsamer Schnittstelle (`IWerkzeug`: gedrückt, bewegt, losgelassen, Vorschau zeichnen).
- UI-Bausteine reden über **Godot-Signale bzw. C#-Ereignisse** miteinander, nicht über direkte Zugriffe kreuz und quer.
- Prüfhilfen (Eingabeprobe, Probefoto) bleiben im Ordner `godot/Pruefung/` und laufen nur mit Startparametern.

---

## 5. Ablauf bei neuer Arbeit

1. Im Bauplan der Stufe steht, **was** gebaut wird und welche **Prüffälle** gelten.
2. Erst den Test schreiben (oder gleichzeitig), dann den Kern, dann die Anzeige.
3. Zweite Rolle prüft gegen (Vier-Augen-Prinzip): Code-Durchsicht gegen diese Richtlinie.
4. `pruefen.cmd` grün → Commit (kurze deutsche Nachricht, was und warum) → Push.
5. **Nach `main` bringt das Team selbst** (Norman, 09.12.2026): Jeder fertige, geprüfte Schritt kommt über einen Pull Request mit aussagekräftigem Titel und Text, den das Team selbst zusammenführt. Norman muss nur noch in GitHub Desktop „Pull origin“ drücken und das Spiel starten. Nie ungeprüft nach `main`.

---

## 6. Leistung, Sicherheit und Pflege (ergänzt 22.12.2026)

Abgleich mit den Godot- und Microsoft-Empfehlungen (Auftrag Norman 22.12.2026). Quellen und Befunde: `docs/Felix_Technik/Code-Pruefung_Stufe_0_9.md`.

| Thema | Regel |
|---|---|
| **Messen vor Optimieren** | Beschleunigt wird nur, was gemessen bremst: größter Spielstand, Release-Fassung, Godot-Profiler oder `Stopwatch`. Größte Bremse zuerst, danach neu messen. Zahlen vorher/nachher im PR. |
| **Zeichnen** | `QueueRedraw()` nur bei Änderung. Nur zeichnen, was im sichtbaren Bereich liegt. Ruhendes und Bewegtes auf getrennte Zeichenflächen (Nodes), damit eine laufende Figur nicht das ganze Haus neu zeichnet. |
| **Bildschirmtakt** (`_Process`, `_Draw`) | Keine unnötigen Listen, LINQ-Ketten und Texte je Bild. Werte von Godot-Objekten einmal in eine lokale Variable holen. Häufig benutzte Namen als `static readonly StringName`. |
| **Bildrate egal** | Die Simulation liefert bei 30, 60 und 144 Bildern je Sekunde dasselbe Ergebnis. Neue Systeme melden Termine über `StundenBisZumNaechstenTermin`, statt je Bild zu würfeln oder zu runden. |
| **Ereignisse abmelden** | Lebt der Sender länger als der Empfänger, im `_ExitTree` mit `-=` abmelden. Bei eigenen Signalen und Lambdas mit eingefangenen Variablen macht Godot das nicht von selbst. |
| **Spielstand schreiben** | Hilfsdatei schreiben, dann austauschen (`File.Replace`), voriger Stand bleibt als `.bak`. Nie direkt über die einzige gute Datei schreiben. |
| **Spielstand laden** | Passt eine Änderung nicht mehr als optionales Feld, `AktuellesFormat` erhöhen und eine Umwandlung je Schritt schreiben. Je Stufe liegt ein echter Spielstand in `tests/…/Spielstaende`. |
| **Fehler** | Jeder behobene Fehler bekommt einen Test, der ohne die Reparatur rot wäre. |
| **Aufräumen** | Am Ende jeder Stufe Überschreitungen von 3.3 auflisten und die schlimmsten teilen: eigener PR, kein neues Verhalten. |
| **Neue Godot-/.NET-Fassung** | Nur zwischen zwei Stufen, eigener PR, volle Prüfung. |

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 1.0 | 09.12.2026 | Erste Fassung nach Normans Vorgabe; Prüfung des bestehenden Codes in `docs/Code-Pruefung_Stufe_0_3.md` |
| 1.2 | 09.12.2026 | Ablauf Punkt 5: Das Team führt geprüfte Stände selbst nach `main` zusammen (Norman nach dem ersten 0.4-Test) |
| 1.1 | 09.12.2026 | Texte: deutscher Satz als Schlüssel statt Kunstnamen wie `MELDUNG_EINSTURZ` (Felix beim Umbau U5). Grund: lesbarer Code, keine zweite Namensliste, ein Test hält die Sprachdatei vollständig. Tasten: Ort der Tabelle genannt |
| 1.3 | 22.12.2026 | Abschnitt 6 „Leistung, Sicherheit und Pflege“ neu (Auftrag Norman 22.12.2026). Verfasst Felix, gegengelesen Emre (Verständlichkeit) und Leyla (passt zu den Abläufen) |
