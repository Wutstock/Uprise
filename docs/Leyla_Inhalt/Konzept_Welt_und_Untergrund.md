# Konzept „Welt und Untergrund“ (Paket nach Stufe 0.9b)

**Fassung 1.0 · 21.12.2026** · Geschrieben: Leyla (Inhalt) · Gegengeprüft: Felix (Technik, machbar) ✅ · Bilder: Emre (später) · Freigabe: Norman ✅ Umfang und Funde (R29, 21.12.2026), ✅ Grundwasser (R30, 21.12.2026)

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

**Grundlage:** Designreferenz Abschnitt 6 (Untergrund und Baugrund), 2.2 (Fog of War), 9 (Forschung „Untergrund“), Ideensammlung U-03, U-04, U-07, T-14, T-18, R-20; Normans Test 0.9 Teil 2 (T-203: „der Boden ist immer gleich“).

## 1. Kurz für Norman

Bisher ist der Boden fast immer gleich: unter dem Motel Lehm, rechts daneben eine Moorstelle. Darunter gibt es nur einen Keller (−1). Das Paket macht den Boden zu einem eigenen Spielteil:

1. **Jedes Spiel ein anderer Boden.** Mehrere Schichten übereinander (Sand, Lehm, Kies, Fels, Moor), zufällig verteilt. Manchmal liegt guter Fels schon flach, manchmal erst tief.
2. **Der Untergrund ist verdeckt.** Man sieht nur, was man erbohrt oder ausgegraben hat.
3. **Tiefer graben.** Statt nur −1 geht es Stockwerk für Stockwerk nach unten. Jede Tiefe braucht eine Forschung, und harter Boden kostet mehr.
4. **Funde.** Beim Graben stößt man ab und zu auf etwas, zum Beispiel ein Artefakt, das man ausstellt oder verkauft.
5. **Nutzen unten.** Die Tiefgarage bringt mehr Gäste, der Facility-Bereich ist eine große Technikfläche.

U-Bahn, Serverraum und Ölförderung kommen später (andere Pakete).

## 2. Boden: jedes Spiel anders (T-203)

- **Bodenarten** (Designreferenz 6.1): Fels, Kies, Lehm, Sand, Moor. Im Spiel gibt es heute nur Fels, Lehm und Moor. Kies und Sand kommen dazu.

  | Boden | Trägt | Graben | Besonderheit |
  |---|---|---|---|
  | Fels | sehr gut | sehr teuer, langsam | setzt sich nie |
  | Kies | gut | normal | – |
  | Lehm | mittel | normal | heute der Standard |
  | Sand | mittel | billig | rutscht: Grube braucht Verbau |
  | Moor | schlecht | billig | setzt sich, Fundament Pflicht ab 3. Stock |

- **Schichten:** Je Abschnitt (6–14 m breit) 3 bis 5 Schichten bis etwa 15 m Tiefe, darunter überall Fels.
- **Zufall mit Regeln:** Unter dem Motel nie Moor in der obersten Schicht, sonst wäre der Start unfair. Je Karte höchstens 1–2 Moorlinsen. Fels liegt je Karte mal bei 4 m, mal bei 12 m Tiefe.
- **Startkarten:** Beim neuen Spiel wird der Boden aus der Startzahl erzeugt. Wer dieselbe Startzahl eingibt, bekommt denselben Boden.

## 3. Verdeckter Untergrund (Fog of War)

- Unter der Bodenlinie ist alles dunkel. Sichtbar wird eine Stelle durch eine **Probebohrung** (gibt es schon: eine Säule, alle Schichten), durch **Graben** (der ausgehobene Bereich und 1 m drumherum) und durch einen **Bodengutachter**, eine spätere Forschung, die einen Streifen aufdeckt.
- Die Bodenansicht zeigt nur Aufgedecktes. Unaufgedecktes ist schraffiert mit „?“.

## 4. Tiefer graben

- **Kellergeschosse −1 bis −5** (je 3 m wie oben). Ein Geschoss darunter geht nur, wenn darüber schon eines ist.
- **Forschung je Tiefe** (Feld „Untergrund“):

  | Forschung | Erlaubt |
  |---|---|
  | (Start) | −1 (wie heute) |
  | Bagger 1 | −2 |
  | Verbau | −3, und Sand ohne Einsturz der Grube |
  | Wasserhaltung | −4 (Grundwasser) |
  | Felsbohrer | −5, Fels zum normalen Preis statt ×2 |

- **Kosten:** Aushub je Meter × Faktor der Schicht, die man durchgräbt (heute schon für −1). Je tiefer, desto mehr: je Geschoss +50 %.
- **Statik:** Ein Kellerraum zählt weiter als Fundament (R26-1). Tiefe Keller tragen besser: Ein Fuß über −2 oder tiefer steht praktisch auf der Schicht dort unten.
- **Grundwasser** ✅ Norman 21.12.2026 (R30 „je Karte verschieden“): Der Spiegel liegt je Karte zufällig zwischen −2 und −5 und muss erbohrt werden. Darunter geht ein Keller nur mit „Wasserhaltung“ und Pumpe (Strom); ohne Strom läuft er voll.

## 5. Funde beim Graben – ✅ Norman 21.12.2026 (R29-2 „Ausstellen oder verkaufen“)

- Jeder neu gegrabene Meter hat eine kleine Chance auf einen Fund, je nach Schicht und Tiefe (tiefer = seltener, aber wertvoller).
- **Arten (Start):** Tonscherben (wenig wert), Münzschatz, Fossil, Artefakt (selten), Ölader (sehr selten).
- **Verwerten** (Designreferenz 6.3):
  - **Ausstellen** in einer Vitrine im Haus. Das bringt Ruf, solange sie steht, und Gäste mögen es in der Nähe („Freizeit“).
  - **Verkaufen:** einmalig Geld.
  - Die **Ölader** wird im Paket nur verkauft (Bohrrecht). Eigene Förderung kommt später mit „Industrie“.
- Funde erscheinen als Meldung mit Bild und den zwei Knöpfen.

## 6. Nutzen unten

- **Tiefgarage** (ab −1, mindestens 8 m breit): Jeder Meter bringt Stellplätze wie der Parkplatz auf der Karte, zählt aber bei „Anbindung“ mehr (geschützt, nah). **Parkservice** (Forschung, T-14) kostet Personal und bringt Komfort.
- **Facility-Bereich** (Designreferenz 6.5): Technikraum ohne die Grenze von 1 Platz je Meter, dafür nur unten. Für viele Generatoren und Tanks, wenn der Turm wächst.
- **Lager** (später Paket Personal/Logistik).

## 7. Was Felix geprüft hat (machbar)

- Bodenkarte, Schichten, Bohrungen und Keller −1 gibt es schon; neu sind die Erzeugung mit Regeln, mehrere Kellergeschosse (Wegenetz: Treppe/Aufzug nach unten), Aufdecken-Speicher im Spielstand und die Funde (eigene Datei funde.json).
- Statik: Keller unter −1 rechnet wie heute als Fundament; nichts Neues an der Rechnung.
- Aufwand grob wie Stufe 0.8 (6–7 Teile, eigene Prüffälle).

## 8. Fragen an Norman (Runde R29)

- **R29-1 Umfang:** Paket wie oben (Boden-Zufall, verdeckt, −1 bis −5 mit Forschung, Funde, Tiefgarage und Facility). U-Bahn, Serverraum und Ölförderung später. **✅ Norman 21.12.2026: „Ja, so“.**
- **R29-2 Funde:** ausstellen (Ruf und Freizeit) oder verkaufen, Öl nur verkaufen. **✅ Norman 21.12.2026: „Ausstellen oder verkaufen“.**
- **R30 Grundwasser:** **✅ Norman 21.12.2026: „Grundwasser je Karte verschieden“.**
