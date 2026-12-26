# Code-Durchsicht auf Fehler und Tempo

**Datum:** 26.12.2026 · **Prüfer:** Felix (Technik) · **Gegengelesen:** Leyla (Spielregeln), Emre (Anzeige)
**Auftrag:** Norman 26.12.2026: „Code Durchsicht auf Bugs und Performance“
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

## 1. Kurz für Norman

Große Türme liefen zäh, vor allem bei Schnee, beim Laden und bei offener Verwaltung. Das ist behoben. Dazu sieben Fehler. An den Spielregeln und Zahlen hat sich nichts geändert.

## 2. Tempo

Gemessen im echten Spiel mit einem Probeturm: 10 Stockwerke, 98 Räume, 63 Gäste, Rechner in der Cloud ohne Grafikkarte. Auf Normans PC sind die Zeiten andere, das Verhältnis zählt. Im Probeturm ist eine Wand überlastet; das betrifft beide Messungen gleich.

| Was | Vorher | Nachher | Ursache |
|---|---|---|---|
| ✅ Spielstand laden | 8,7 s | 0,2–0,4 s | Jedes geladene Bauteil zeichnete die ganze Anzeige neu |
| ✅ Abrechnung um 12 Uhr bei offener Verwaltung | 13,8 s Stillstand | 0,1–0,2 s | Jede Buchung schrieb alle neun Reiter neu |
| ✅ Ein Bild bei Schnee (Pause) | 36 ms | 7 ms | Schnee und Statik stießen sich endlos gegenseitig an, auch bei Regen |
| ✅ Ein Bild sonst (Pause) | 13 ms | 7 ms | Die Info-Karte am Mauszeiger rechnete in jedem Bild neu |
| ✅ Ruckler um Mitternacht (längstes Bild) | 0,2–0,6 s | 0,1–0,3 s | zweiter Durchgang, siehe E-01; vor der Durchsicht waren es bis 1,5 s |

Lösung: Die Anzeige sammelt Änderungen und zeichnet einmal je Bild (`Bildbuendel`). Die Verwaltung füllt nur den sichtbaren Reiter. Die Info-Karte rechnet höchstens alle halbe Sekunde (`Textspeicher`).

## 3. Behobene Fehler

| Status | Fehler | Jetzt |
|---|---|---|
| ✅ | Wer einen Imbiss oder ein Restaurant am Tag abriss, musste schon verdientes Essensgeld zurückgeben („Imbiss: −5 Gäste“) | Verdientes bleibt |
| ✅ | Ein Stockwerk zählte schon als Bauauftrag für den Meilenstein samt Belohnung | Nur fertige, stehende Räume zählen |
| ✅ | Ein Schild an einem abgerissenen Raum war unsichtbar, blockierte aber den Platz für ein neues | Es zählt nicht mehr mit |
| ✅ | Kalte Öfen fehlten im Spielstand; nach dem Laden galten die aus dem vorigen Spiel | Sie werden gespeichert; alte Stände laden weiter |
| ✅ | Nach dem Schließen der Karte rutschte die Bauleiste bis zu eine halbe Sekunde später: Klick auf „Wege“ traf „Personal“ | Sie steht sofort richtig |
| ✅ | Berichte: Nach dem Laden eines anderen Spielstands mit gleich vielen Berichten standen die alten da | Es sind die richtigen |
| ✅ | Reiter „Berichte“ war am Anfang leer | Er sagt, wann der erste kommt |

Für das Team: Die Bedienprobe blieb manchmal hängen, weil gewürfelter Regen die Baufirma bremste. Sie nutzt jetzt ein festes Grundstück und meldet Abbrüche.

Die Regelfehler haben Prüffälle in `CodePruefungTests.cs`; mit dem alten Stand schlagen sie fehl.

## 4. Offene Vorschläge

| # | Status | Befund | Vorschlag |
|---|---|---|---|
| E-01 | ✅ | Um Mitternacht ruckelte es bei großen Türmen | Behoben am 26.12.2026. Der Lärm je Zimmer wurde für jede der 24 Stunden komplett neu gesucht, jetzt wird die Dämpfung je Nachbarraum einmal gerechnet (gleiches Ergebnis, mit Test). Erfolge, Personal und Forschung frischen nur noch einmal je Bild auf, schwebende Texte verteilen sich auf eine Viertelsekunde. Der Rest (0,1–0,3 s bei 10 Stockwerken und 63 Zimmern) verteilt sich auf viele kleine Schritte |
| E-02 | ✅ | Die Belohnung „mehr Gäste“ verliert einen Tag: Am Abholtag sind die Gäste schon geplant | Zählt ab dem nächsten Tag (Norman 26.12.2026) |
| E-03 | 🔴 | Ein von Hand verfälschter Spielstand (doppelte Raumnummer) bricht mitten im Laden ab | Räume vor dem Laden prüfen, wie heute schon die Bauteile |
| E-04 | 🔴 | Baut man neben ein Wandschild oder über eine Dachschrift, bleibt das Schild; es prüft den Platz nur beim Aufhängen (im Code gelesen, nicht im Spiel gesehen) | Schild beim Bauen abnehmen und Abrisswert gutschreiben |
