# Prüfprotokoll Stufe 0.1 – Bau-Sandkasten

**Datum:** 08.12.2026 · **Rolle:** Emre (Qualität & Doku) · **Gegengesehen:** Felix (Technik)
**Geprüfter Stand:** Commit `2fdab12` („Stufe 0.1 Bau-Sandkasten: Kern, Godot-Ansicht, Tests“), Bauplan v0.3
**Status:** 🟡 Maschinenprüfung bestanden; offen ist Normans Prüfung von Hand (Fotobitten, OF-012)

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Der Sandkasten läuft. Alles, was ein Programm prüfen kann, ist geprüft und stimmt mit der Vorhersage überein: 37 Prüfungen im Spielkern und 11 nachgespielte Bedienschritte im laufenden Spiel. **Was nur du beurteilen kannst**, steht in Abschnitt 4: ob sich das Raster richtig anfühlt.

**Starten:** Doppelklick auf `F:\GitHub\Uprise\Sandkasten_starten.cmd`.

---

## 2. Automatische Prüfungen

| Was | Wie | Ergebnis |
|---|---|---|
| Spielkern (Raster, Materialwerte, Regeln, „hängt in der Luft“, Rückgängig, Speichern/Laden, kaputter Spielstand) | `dotnet test`, 37 Prüfungen | ✅ alle bestanden |
| Bedienung im laufenden Spiel | `pruefen.cmd`: spielt Klicks und Tasten über die echten Knöpfe ab | ✅ 11 von 11 |
| Build | ohne Warnungen und Fehler (Warnungen zählen als Fehler) | ✅ |

**Die 11 Bedienschritte (Vorhersage = Ergebnis):**

| # | Handgriff | Vorhersage | Ergebnis |
|---|---|---|---|
| 1 | Stütze von 0 m bis knapp über 3 m ziehen | rastet genau auf 3 m ein | ✅ |
| 2 | Knopf „Träger“, Träger an die Stütze ziehen | Träger gesetzt, nichts hängt | ✅ |
| 3 | Träger frei in die Luft ziehen | dieser Träger hängt (rot) | ✅ |
| 4 | Strg+Z | letzter Träger weg | ✅ |
| 5 | Strg+Y | Träger wieder da | ✅ |
| 6 | Werkzeug Träger aktiv | Knopf „Mauerwerk“ ausgegraut, „Holz“ nicht | ✅ |
| 7 | Strg+S, „Auswahl“, Stütze anklicken | Stütze ausgewählt | ✅ |
| 8 | Entf | Stütze weg, der Träger darauf hängt jetzt | ✅ |
| 9 | Knopf „Laden“ | Bau wie beim Speichern | ✅ |
| 10 | „Wand“ + „Mauerwerk“, bei 20,3 m bis 3,4 m ziehen | Wand rastet auf 20 m und 3 m (1-m-Raster) | ✅ |
| 11 | „Abriss“, Träger anklicken | Träger weg | ✅ |

Die Eingabeprobe speichert in eine eigene Datei; dein gespeicherter Bau wird dabei nicht überschrieben.

---

## 3. Bilder

| Bild | Was man sieht |
|---|---|
| ![](Pruefprotokoll_Stufe_0_1/01_Beispiel_Zoom100.png) | Beispielbau bei 100 %: Holzgerüst mit 2 Stockwerken, Holz- und Mauerwerkswand, Stahl- und Stahlbetonrahmen (Stahlbetonstütze ausgewählt, Infofenster rechts), ein rot schraffierter Träger, der in der Luft hängt |
| ![](Pruefprotokoll_Stufe_0_1/02_Beispiel_Zoom200.png) | Derselbe Bau bei 200 %: feine 25-cm-Linien werden sichtbar, Stockwerkslinien dunkelblau |
| ![](Pruefprotokoll_Stufe_0_1/03_nach_Eingabeprobe.png) | Zustand nach den 11 Bedienschritten |

---

## 4. Was das Programm nicht prüfen kann – Norman bitte von Hand

Stehen als Fotobitten in der Foto-Checkliste (OF-012). Kurzfassung:

1. Raster bei 100 %: Sind Kästchen und Stockwerke gut lesbar?
2. Hineinzoomen auf 400 %: Reichen 25-cm-Schritte, sind die Pixel scharf?
3. Ein Holzgerüst mit 2 Stockwerken bauen: Fühlt sich das Ziehen gut an?
4. Einen Träger in die Luft ziehen: Ist „hängt in der Luft“ sofort erkennbar?
5. Speichern, Spiel schließen, neu starten, Laden: Ist der Bau gleich?

---

## 5. Befunde

| # | Befund | Erledigt |
|---|---|---|
| ⚠️ P-01 | Plan sagte „verbunden, wenn der **Endpunkt** des einen auf dem anderen liegt“. Dann würde ein Träger, der quer **durch** eine Stütze läuft, als hängend gelten, obwohl er aufliegt. Umgesetzt ist „berühren oder kreuzen“; Bauplan Abschnitt 9 nachgezogen. | ✅ |
| ⚠️ P-02 | Mauerwerk ist rotbraun, die Warnung „hängt in der Luft“ war zuerst auch rot. Jetzt: Warnung kräftig rot **mit heller Schraffur und dickem Rand**, klar anders als eine Ziegelwand. | ✅ |
| ⚠️ P-03 | Stockwerkslinien waren in Weiß kaum von den Meterlinien zu unterscheiden. Jetzt dunkelblau und doppelt so dick. | ✅ |
| ⚠️ P-04 | Holzwand und Holzstütze sehen sich ähnlich (Wand hat nur Querstriche alle 50 cm). Für 0.1 ausreichend, Info für die spätere Grafik (OF-041). | ⏸ |
| ⚠️ P-05 | Nur **ein** Speicherplatz (`sandkasten.json` im Benutzerordner). Für den Sandkasten genug; mehrere Spielstände kommen mit Stufe 0.4. | ⏸ |
| ⚠️ P-06 | Der Bau rechnet die Werte aus dem Zahlenpaket nur zur **Anzeige** (Preis, Gewicht, Bauzeit). Es gibt kein Geld und keine ablaufende Bauzeit – wie im Plan. | ✅ wie geplant |
| ⚠️ P-07 | Maschinenweite NuGet-Einstellung zeigte auf ein altes Laufwerk R: und brach jeden Build ab. Wie bei Mining INC. mit einer `NuGet.config` im Repo gelöst. | ✅ |

**Ergebnis Emre:** Stufe 0.1 erfüllt die Abnahmepunkte 1 bis 4 des Bauplans (Abschnitt 8). Punkt 5 (Normans Urteil zum Raster) steht aus.
**Gegengesehen Felix:** Prüfungen nachvollzogen, Befunde P-01 bis P-03 und P-07 im Code umgesetzt.
