# Sparsam arbeiten (Tokens) – Regeln für alle Rollen

**Fassung:** 1.1 · **Datum:** 09.12.2026 · **Auftrag:** Norman 09.12.2026: „beim ganzen Projekt und seinen Abläufen darauf achten, möglichst Tokens zu sparen“
**Ausgearbeitet:** Felix (Technik) · **Gegengeprüft:** Emre (Doku), Leyla (Abläufe) ✅ · gilt zusammen mit `CLAUDE.md` und `docs/Code-Richtlinie.md`

**Kurz für Laien:** Ein „Token“ ist ein Stück Text, den die KI liest oder schreibt. Jedes Lesen einer großen Datei, jeder lange Bericht und jeder erneute Testlauf mit langer Ausgabe kostet Tokens. Weniger Tokens heißt: günstiger, schneller, und die Arbeitssitzung reicht länger.

## 1. Lesen

| Nr. | Regel |
|---|---|
| S-01 | **Nur Ausschnitte lesen.** Erst mit Suchen (`grep`) die Stelle finden, dann nur diese Zeilen lesen. Ganze Dateien nur, wenn sie klein sind oder komplett gebraucht werden. |
| S-02 | **Nichts doppelt lesen.** Was in dieser Sitzung schon gelesen wurde und sich nicht geändert hat, wird nicht erneut gelesen. Nach eigener Änderung nicht zur Kontrolle neu lesen. |
| S-03 | **Designreferenz nie ganz lesen** (über 60 KB). Abschnitt suchen und gezielt lesen; Änderungen per Skript an der richtigen Stelle einsetzen. |
| S-04 | **Drive-Dateien nur holen, wenn sie gebraucht werden** und sich geändert haben (Änderungsdatum prüfen). |
| S-05 | **Bildschirmfotos sparsam:** nur ansehen, wenn sich die Darstellung geändert hat; in normaler Auflösung (nicht 4K), ein Foto statt mehrerer. Von Normans Fotos nur die ansehen, die zur Frage gehören. |

## 2. Prüfen und Testen

| Nr. | Regel |
|---|---|
| S-06 | **Testausgaben kurz halten:** nur Ergebnis und Fehler anzeigen (z. B. `grep "Passed!\|Failed\|FEHLER"`), nie die volle Ausgabe. |
| S-07 | **Nur Fehlgeschlagenes wiederholen:** Nach einem Fehler nur die betroffenen Tests neu laufen lassen; die ganze Prüfung erst wieder vor dem Zusammenführen. |
| S-08 | **Ohne Änderung kein neuer Lauf:** Ist seit dem letzten grünen Lauf nichts geändert, gilt dieses Ergebnis. |
| S-09 | **Vier-Augen-Prüfung als kurze Checkliste** im selben Arbeitsgang (wer prüft, was, Ergebnis in einer Zeile). Eigene Prüfdokumente nur bei großen Konzepten (z. B. neue Stufe, Zahlenpaket). |

## 3. Schreiben und Berichten

| Nr. | Regel |
|---|---|
| S-10 | **Antworten an Norman kurz:** Ergebnis zuerst, dann höchstens eine Liste, dann die Fragerunde (max. 2 Punkte mit Vorschlag). Keine Wiederholung dessen, was schon in der Liste oder Datei steht – stattdessen Verweis. |
| S-11 | **Listen statt Fließtext**, eine Zeile je Punkt. Begründungen nur, wenn Norman entscheiden muss. |
| S-12 | **Eine lebende Datei** (Norman 09.12.2026): Die Designreferenz ist ab jetzt nur noch `Designreferenz.md`; nur die geänderte Stelle bearbeiten und eine Zeile mit Datum ins Änderungsprotokoll. Keine neuen Fassungsdateien; v0.1–v0.29 bleiben als Archiv. Gilt sinngemäß für UI-Konzept und Zahlenpaket. |
| S-13 | **Commit- und PR-Texte knapp:** was und warum in wenigen Zeilen; Details stehen in der Testrückmeldungs-Liste. |
| S-14 | **Notizen fürs Projektgedächtnis:** nur Entscheidungen und Fundorte, keine Abschriften. |

## 4. Abläufe

| Nr. | Regel |
|---|---|
| S-15 | **Bündeln:** Kleine Änderungen einer Fragerunde in einem Arbeitsgang, einem Prüflauf und einem PR. |
| S-16 | **Keine Hilfs-Agenten** (Unteraufträge an weitere KI-Sitzungen) ohne ausdrücklichen Wunsch – jeder startet bei null und liest alles neu. |
| S-17 | **Modellwahl** (Norman 09.12.2026): Reine Textpflege (Listen, Protokolle, Umformatieren, Zusammenfassungen) darf ein kleineres, günstigeres Modell übernehmen. Konzept, Balance und Code bleiben beim großen Modell; Code-Routine mit kleinem Modell vorerst nein. |
| S-18 | **Neue Sitzung statt endloser Sitzung:** Ist eine Stufe fertig, die nächste in einer frischen Sitzung beginnen; der Stand steht in Projektgedächtnis, Liste und DR. |

## 5. Was bleibt, auch wenn es Tokens kostet

- Vier-Augen-Prinzip, Tests für jede Regel, laienverständliche Erklärungen und die Eintragung von Entscheidungen bleiben Pflicht. Sparen heißt: kürzer und gezielter, nicht weglassen.
