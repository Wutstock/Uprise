# Bauplan Stufe 0.9 – Vom Motel zum kleinen Tower

Fassung 1.0 · 17.12.2026 · geschrieben von Felix, gegengeprüft von Leyla · **von Norman freigegeben 17.12.2026 ✅** (mit Auflage zu Teil D, siehe Abschnitt 5)

## 1. Worum es geht (für Norman)

Mit 0.9 soll die **erste spielbare Version** fertig werden, so wie sie die Roadmap (Designreferenz Abschnitt 13) beschreibt: „Vom Holzmotel zum kleinen Tower“. Heute kommt ein ordentlicher Spieler im ersten Jahr auf etwa 7 Zimmer in 2 Stockwerken. Höher zu bauen bringt noch wenig: Die Treppe kostet Wege, oben gibt es nichts Neues, und das Geld reicht kaum.

0.9 gibt deshalb einen Grund und einen Weg, in die Höhe zu gehen:

1. **Aufzug** – macht obere Stockwerke für Gäste gut erreichbar (Wartezeit statt langer Treppenwege).
2. **Restaurant** – der große Bruder des Imbisses, braucht mehr Platz und Personal, bringt mehr je Gast und mehr Ruf.
3. **Höhere Zimmer sind mehr wert** – Aussicht: ab dem 2. Stock zahlen Gäste etwas mehr.
4. **Fairness aus dem Jahreslauf** – Setzung mit Vorwarnung und Imbiss 11 € je Gast sind schon umgesetzt (R23, repo PR 79); bleibt: zweites Spieljahr messen.

Ohne neue Grafik-Stile und ohne Ton; neue Räume bekommen Pixelbilder im bisherigen Stil (Emre, klein).

## 2. Teile

| Teil | Inhalt | Rolle |
|---|---|---|
| A | Aufzug: Schacht über mehrere Stockwerke (1 m breit), Forschung „Aufzug 1“, Kapazität je Stunde, Wartezeit wie bei Bad/Imbiss (Schlange), Strom 2 kW | Felix |
| B | Wegenetz: Aufzug verbindet alle Stockwerke, die er durchläuft; Weg = kürzer von Treppe oder Aufzug (Wegmeter + Wartezeit) | Felix |
| C | Restaurant: Raumart ab 6 m, Forschung „Gastronomie 1“, 2 Kräfte, Gewinn je Gast höher als Imbiss, Reichweite größer, Ruf-Bonus | Leyla (Zahlen), Felix |
| D | Aussicht: Zimmer ab Stockwerk 2 +1 € je Stockwerk (höchstens +5 €). **Auflage Norman:** höher muss auch attraktiver sein, nicht nur teurer – die Aussicht hebt Preis **und** Zahlungsbereitschaft der Gäste gleich stark (wie die Zimmerteile in 0.8) und gibt zusätzlich Komfort je Stockwerk; so wählen Gäste ein oberes Zimmer eher lieber als ein unteres. In der Raumkarte sichtbar („Aussicht: +3 €, Komfort +…“) | Leyla |
| E | ✅ Vorgezogen (R23-2, PR 79): Setzung höchstens 1 mm je Spielstunde, Decke knarzt vor dem Bruch | Felix |
| F | Bilder: Aufzug (Schacht, Kabine fährt), Restaurant | Emre |
| G | Balance: Prüffälle 46/60/69/85 auf die neue Bauliste (Treppe im Erdgeschoss), zweites Spieljahr messen | Leyla, Felix |

## 3. Prüffälle (neu ab 99)

| Nr. | Fall | Fertig, wenn … |
|---|---|---|
| 99 | Aufzug über 3 Stockwerke | Gäste im 3. Stock brauchen mit Aufzug weniger Wegzeit als über die Treppe |
| 100 | Aufzug zu klein | Bei vielen Gästen entsteht eine Schlange, Wartezeit sichtbar, Zufriedenheit sinkt |
| 101 | Aufzug ohne Strom | fährt nicht, Gäste nehmen die Treppe, Raumkarte sagt warum |
| 102 | Restaurant | trägt sich ab etwa 10 belegten Zimmern, bringt mehr Ruf als der Imbiss |
| 103 | Aussicht | gleiches Zimmer im 3. Stock bringt 2 € mehr je Nacht als im 1. Stock |
| 103b | Aussicht lohnt (Auflage Norman) | bei sonst gleichen Zimmern wählt der Gast das obere zuerst; über einen Monat sind obere Zimmer nicht seltener belegt als untere, ihre Zufriedenheit ist nicht niedriger |
| 104 | Setzung | ✅ vorgezogen: SetzungGrenzeTests + Prüffall 23 (mindestens 4 Std. zwischen Überlast-Warnung und Bruch), Jahreslauf ohne Einsturz |
| 105 | Drei Spieljahre (R25) | ~~nach 2 Jahren mindestens 4 Stockwerke~~ → **Norman R25 17.12.: Turm im 3. Spieljahr.** Nach 3 Jahren fahrender Aufzug, Bauten bis mindestens zum 3. Stock, nicht pleite, kein Einsturz |

## 4. Annahmen (Team, bis Norman anders entscheidet)

- Q1 Aufzug: 1 m breit, 1.200 € + 300 € je Stockwerk, 4 Personen je Fahrt, 1 Fahrt je 2 Minuten; Forschung 10 FP / 150 €.
- Q2 Restaurant: 6 m, Umsatz 25 €, Ware 9 € je Gast, 2 Kräfte à 24 €, Ruf +0,2 Sterne.
- Q3 Aussicht: +1 € je Stockwerk ab dem 2., höchstens +5 € – **von Norman entschieden (R24-2) ✅**. Dazu (Auflage 17.12.): Zahlungsbereitschaft steigt um denselben Betrag, Komfort +3 je Stockwerk ab dem 2. (höchstens +15).
- Q4 Materialtransport (Seilwinde/Kran, DR 3.9) bleibt für später ⏸ – sonst wird 0.9 zu groß.
- Q5 Größe fertiger Räume ändern (OF-080) bleibt ⏸.
- Q6 (Umsetzung 17.12., Felix, geprüft Leyla): Der Ruf-Bonus des Restaurants läuft über die Zufriedenheit – Soziales 90 statt 75 beim Imbiss – statt als feste „+0,2 Sterne“. So steigt der Ruf nur, wenn Gäste das Restaurant auch erreichen. Gäste, die ein offenes Restaurant erreichen, essen dort statt im Imbiss.
- Q7 (Umsetzung 17.12., Leyla, geprüft Felix): Zur Auflage aus Teil D – bei gleichem Preis-Leistungs-Verhältnis nimmt der Gast das höhere Zimmer. Die Aussicht steht im Zimmerfenster („Aussicht: +2 €, Komfort +6“).

## 5. Entscheidungen Norman (Runde R24, 17.12.2026)

1. Aufzug und Restaurant in 0.9 – oder lieber erst eins davon? Vorschlag: beide. **Norman: „Ja, beide in 0.9“ ✅**
2. Aussicht-Bonus für höhere Zimmer? Vorschlag: +1 € je Stockwerk ab dem 2., höchstens +5 €. **Norman: „Ja, +1 € je Stockwerk“ ✅**

**R25 Norman 17.12.2026 ✅:** „Turm im 3. Spieljahr“. Die Preise bleiben, der kleine Turm (Aufzug + 4 Stockwerke) ist ein Ziel fürs 3. Jahr (Messung: Überschuss ≈ 3.600 € im 2. Jahr, Turm ≈ 7.300 €; Bericht docs/Leyla_Inhalt/Balance_Stufe_0_9.md).

**Freigabe Norman 17.12.2026:** „Ja der Bauplan ist eigentlich so frei gegeben aber wir müssen darauf achten dass die Zimmer die höher liegen auch mehr Attraktivität bekommen wenn sie teurer werden sonst werden sie nicht besucht weil zu teuer.“ → Teil D, Prüffall 103b, Q3.
