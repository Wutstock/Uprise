# UI-Stilvorschläge (5 Richtungen) · Fassung 0.1

Stand 25.12.2026 · Auftrag Norman 25.12. 22:36 („5 Vorschläge wie Hauptbildschirm, Buttons, Hintergründe von Seiten“) · Entwurf Emre (Form), geprüft Leyla (Lesbarkeit L13)

Jeder Vorschlag zeigt zwei Bilder: den **Spielbildschirm** mit offener Verwaltung, einer Infokarte, einer Meldung, den Leisten oben und unten und der Bauleiste, und die **Bausteine** mit Hauptmenü, Knopfzuständen, Reitern, Reglern, Balken, Meldungsarten und Tooltip. Die Spielwelt ist unverändert, nur die Bedienoberfläche wechselt. Die Bilder liegen im Projektordner `ui-design/`, die Übersicht in `UI_Entwuerfe/Uebersicht.png`.

| Nr. | Name | Idee | Stärke | Schwäche (Prüfung Leyla) |
|---|---|---|---|---|
| 1 | Blaupause | Bauplan: Raster, weiße Linien, Bleistiftgelb | passt zu Statik und Bauen, sehr eigenständig | Maschinenschrift ist breit, lange deutsche Wörter werden eng |
| 2 | Grand Hotel | Art déco: Schwarz, Gold, Messing | edel, passt zum Hotelthema und zu VIPs | goldene kleine Schrift ist schwerer lesbar, wirkt etwas steif |
| 3 | Pixel-Holz | Holzrahmen, Pergament, Pixelschrift | passt am besten zur Pixel-Spielwelt, gemütlich | Pixelschrift bei kleinen Größen anstrengend, Titel nur in Großbuchstaben |
| 4 | Baustelle | Anthrazit, Signalgelb, Warnstreifen | sehr klar und gut lesbar, Warnungen fallen auf | wirkt eher nach Baustelle als nach Hotel |
| 5 | Glas modern | hell, rund, halbtransparent | modern, ruhig, sehr gut lesbar | wenig eigener Charakter, passt am wenigsten zum Pixelstil |

**Mischen geht:** z. B. Rahmen und Holz aus 3 mit Schrift und Warnfarben aus 4.

**Umsetzung später (Felix):** Ein gewählter Stil wird ein Godot-Theme (eine Datei) und eine Schriftdatei. Die Fenster müssen dafür nicht neu gebaut werden.

Erzeugen: `python3 werkzeuge/ui_entwuerfe/gen.py`, dann `node render.js 2 stil1_spiel …`. Dafür braucht es `welt.png`, `leiste.png`, `zimmer1.png` und die Schriften (Google Fonts, OFL) im selben Ordner.
