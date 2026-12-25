# Bauplan „Oberflächenstil Pixel-Holz“ · Fassung 0.1

Stand 25.12.2026 · Auftrag Norman 25.12. 23:03 („3 Pixel Holz bitte als Standard, alle anderen als Option, später als DLC“) · Entwurf Felix (Technik), geprüft Emre (Form) · DR 1 „Oberflächenstil ✅“, OF-093, Entwurf `docs/Emre_Form/UI_Stilvorschlaege.md` Stil 3

## Ziel
Alle Fenster, Leisten und Knöpfe sehen aus wie im Entwurf „Pixel-Holz“. Die Spielwelt bleibt unverändert. Die anderen vier Stile kommen später als DLC. Deshalb muss der Stil austauschbar sein: ein Stil ist **eine Datendatei plus ein Grafikblatt**.

## Teile
- **A Kern:** `Daten/oberflaeche.json` und die Klasse `Oberflaeche/Oberflaechenstil.cs` enthalten Farben je Bedeutung, Schriftfaktor und Titel-Schwelle. Regeln mit Tests:
  - Prüffall 152: Kontrast Text/Seite und Text/Planke mindestens 4,5:1. Gut/Warnung/Gefahr auf der Seite mindestens 3:1.
  - Prüffall 153: Schriftfaktor 1,0–1,5. Titel-Schwelle sinnvoll.
  - Prüffall 154: Jeder Stil der Liste hat alle Pflichtfarben. Nur „pixelholz“ ist frei, die anderen sind für das DLC gesperrt.
- **B Grafik (Emre):** `werkzeuge/grafik/rahmen.py` erzeugt `godot/grafik/oberflaeche_pixelholz.png`. Darauf liegen 9-teilige Pixelrahmen: Seite (Pergament mit Holzrahmen), Planke (Holzleiste), Titelplanke, Knopf normal/drüber/gedrückt/gesperrt/wichtig/gefahr, Reiter aktiv/inaktiv, Balken, Regler.
- **C Godot-Thema:** `Darstellung/Oberflaeche/Stilthema.cs` baut zwei Themen aus A und B. „Seite“ hat dunkle Schrift auf Pergament (Fenster). „Planke“ hat helle Schrift auf Holz (Leisten). `UiBaukasten.Gestalten(panel, Art)` setzt Rahmen und Thema.
  - Schriften: Jersey 15 für Text, Silkscreen für Titel ab der Titel-Schwelle. Beide stehen unter SIL OFL und kommen nach `godot/schrift/`. Godots Grundschrift ist Ersatz für fehlende Zeichen.
  - Der Schriftregler gilt weiter.
- **D Fenster umstellen:** Helle Textfarben in Fenstern (Warngelb, Weiß mit Deckkraft) werden Bedeutungsfarben aus A (`UiBaukasten.Warnung`, `Textblass` …). Leisten und Schrift über der Spielwelt (Meldungszeile, Schwebetexte) bleiben hell mit Umriss.
- **E Prüfen:** Probefotos (Spiel, Verwaltung, Infokarte, Hauptmenü, Baumenü, Forschung), Eingabeprobe, Exe. Foto-Checkliste ab Nr. 85.

## Annahmen (Team, Norman kann sie ändern)
- O-1: Titel in Pixel-Großschrift ab 20 Punkt, darunter die gut lesbare Pixelschrift.
- O-2: Die Weltbeschriftung (Raumnamen, Statikzahlen) bleibt in der heutigen Schrift, weil sie klein und dicht ist.
- O-3: Die DLC-Stile sind bis zum DLC nicht wählbar und auch nicht sichtbar.

## 8. Umsetzungsstand (25.12.2026)
- A–E gebaut. Kern: `src/Uprise.Core/Oberflaeche/Oberflaechenstil.cs` und `Daten/oberflaeche.json` (Titelfaktor 0,9), Prüffälle 152–154 in `OberflaechenstilTests.cs`. Grafik: `werkzeuge/grafik/rahmen.py` erzeugt `godot/grafik/oberflaeche_pixelholz.png`. Godot: `Stilthema.cs`; `UiBaukasten.Gestalten(panel, Rahmenart)`. Planke sind Kopfleiste, Uhr, Pause, Seitenleiste und Bauleiste, alles andere ist Seite. Schriften liegen in `godot/schrift/` (OFL-Lizenzen dabei).
- BBCode-Farben in Verwaltung, Konten, Dienstleister, Turm und Personalakte setzt `Stilthema.Farben()` um. Die Texte selbst bleiben gleich.
- Statik-Legende kompakter, weil sie mit der größeren Schrift den Bau verdeckte. In der Eingabeprobe schließt Esc jetzt das Infofenster der Stütze, bevor der Träger angeklickt wird.
- R40 (Norman 25.12.): Der anteilige Wechsel zu Stahl und Glas kommt später als Extra.
- Noch nicht umgestellt: die Minikarte und die Kurzinfo-Ringfarbe behalten ihr altes Aussehen. Das ist klein, später.
