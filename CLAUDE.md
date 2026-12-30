# Hinweise für alle, die in diesem Repo Code schreiben

- **Verbindlich:** `docs/Code-Richtlinie.md` (objektorientiert und wartungsfreundlich, Norman 09.12.2026). Kurz: eine Aufgabe je Klasse, Kern ohne Godot, Werte und Texte in Dateien, Abhängigkeiten über den Konstruktor, jede Regel mit Test.
- **Sparsam arbeiten (Tokens):** `docs/Sparsam_arbeiten.md` (Norman 09.12.2026). Kurz: nur Ausschnitte lesen, nichts doppelt lesen, Testausgaben gefiltert, nur Fehlgeschlagenes wiederholen, kurz berichten, bündeln.
- **Vor jedem Commit:** `pruefen.cmd` muss mit „PRUEFUNG OK“ enden. Nach jedem fertigen Schritt committen und pushen.
- **Versionsnummer (Norman 30.12.2026):** Regel in `docs/Versionen.md`. Neues Paket = Nebennummer, Korrektur = Korrekturnummer, einzige Stelle `src/Uprise.Core/Daten/version.json`.
- **Nach `main`:** Geprüfte Stände führt das Team selbst per Pull Request nach `main` zusammen (Norman, 09.12.2026); Norman holt sie nur mit „Pull origin“.
- **Was gebaut wird,** steht im Bauplan der aktuellen Stufe (`docs/Felix_Technik/Bauplan_Stufe_*.md`). Quelle für Spielregeln sind Designreferenz und Zahlenpaket im Drive (`Tower_Architect\Designreferenz`), nicht dieses Repo.
- **Doku-Ordnung (Norman 10.12.2026, R13-2):** Einstieg `docs/START_HIER.md`. Je Rolle ein Ordner (`docs/Leyla_Inhalt/`, `docs/Emre_Form/`, `docs/Felix_Technik/`), Normans Testlisten in `docs/Tests_Norman/`, Altes in `docs/Archiv/`. Wer was wann liest und dokumentiert, steht in den Stellenakten-Ergänzungen im Drive.
- **Sprache:** Fachbegriffe, Kommentare, Commit-Nachrichten und Doku auf Deutsch. Doku für Norman laienverständlich.
- **Godot:** 4.7.2 .NET unter `F:\Godot\Godot_v4.7.2-stable_mono_win64\` (die `_console.exe` für Prüfläufe).
