# Bauplan Stufe 0.5 – Versorgung

**Fassung:** 1.0 · **Datum:** 09.12.2026 · **Rolle:** Felix (Entwicklung) · **Prüfung:** Emre (Verständlichkeit, Bedienung) ✅ und Leyla (Spielregeln, Zahlen) ✅, siehe Abschnitte 17 und 18
**Status:** ✅ freigegeben (Norman 09.12.2026: „Beides freigegeben“, F1 ja, F2 ja mit kleinem Ofenfeuer). **Programmiert wird erst, wenn Norman Stufe 0.4 selbst getestet hat.** Teil 0 (Balance V1–V4) ist schon erledigt. Früher: 🟡 Entwurf zur Freigabe.
**Grundlage:** Designreferenz v0.24 (Abschnitte 4.1–4.4, 4.8, 3.2, 3.4, 7.4; Fahrplan-Zeile „0.5 Versorgung“), `OFFEN.md` (OF-001, OF-008, OF-023), `Zahlenpaket_v0_3.md` (3.3 Brand, 7.3 Strom und Wasser pauschal, 9.1 Pflicht-Bedürfnisse), `UI-Konzept_v0_4.md` (Baumenü-Gruppe „Versorgung“, Ansicht „Versorgung“, Reiter „Versorgung“ im Infofenster, Kontextmenü „Leitung“), `docs/Bauplan_Stufe_0_4.md`, `docs/Balance_Stufe_0_4.md`, `docs/Code-Richtlinie.md`.

**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

---

## 1. Kurz für Norman

Bis 0.4 kamen Strom und Wasser „einfach so“ aus der Wand; das Spiel hat dafür nur eine Pauschale abgebucht. **Ab 0.5 musst du Leitungen selbst verlegen.** Ein Raum ohne Anschluss funktioniert nicht richtig: Ein Zimmer ohne Strom oder Wasser lässt sich nur noch zum Tiefstpreis vermieten, ein Bad ohne Wasser ist zu.

- **Leitungen ziehen:** Im Baumenü gibt es die Gruppe **Versorgung**. Du ziehst Stromkabel und Wasserrohre wie Bauteile. Sie laufen im Zwischenboden der Decken und in den Wänden. Jeder Meter kostet Geld, Umwege werden also teuer.
- **Versorgungsansicht:** Sobald du Leitungen baust, wird der Rest des Motels grau und die Leitungen leuchten (Strom gelb, Wasser blau). Wie bei der Statik zeigt eine Farbe, wie voll eine Leitung ist.
- **Kapazität:** Ein dünnes Kabel schafft nur ein paar Zimmer. Hängen zu viele dran, fliegt die Sicherung raus (Strom) oder es kommt nur noch ein Tröpfeln (Wasser). Dann brauchst du ein zweites Kabel oder ein dickeres, das du erforschen musst.
- **Anschluss ans Netz:** Strom und Wasser kommen von der Straße über den **Hausanschluss**. Der schafft am Anfang nur eine bestimmte Menge und lässt sich gegen Geld vergrößern.
- **Platz für Leitungen:** Die normale Decke hat Platz für ein paar Leitungen, eine normale Wand nur für eine dünne. Wer viele Leitungen braucht, baut eine dickere **Installationswand** oder eine abgehängte **Zwischendecke**. Die kosten Geld, Gewicht und Platz.
- **Heizen mit Holzöfen:** Im Herbst und Winter brauchen Räume Wärme. Jeder Raum bekommt einen eigenen **Holzofen**. Holz kostet Geld, der Hausmeister muss nachlegen, und ein alter Ofen kann ein kleines Feuer auslösen.
- **Das Startmotel** hat schon alte Leitungen: dünne Kupferkabel und **Bleirohre**. Die halten, aber das Blei sorgt regelmäßig für humorvolle Beschwerden.

**Noch nicht dabei:** Abwasser, Regenwasser, Sickergrube, Müll, Internet, Lüftung (Designreferenz 4.5–4.7), Zentralheizung und andere Heizarten (kommt mit der Forschung später), Photovoltaik, eigene Erzeuger wie Generator oder Brunnen, großer Brand mit Ausbreitung.

---

## 2. Was du in Stufe 0.5 tun kannst

| # | Du kannst … | Wie |
|---|---|---|
| 1 | Stromkabel und Wasserrohre verlegen | Baumenü → Gruppe **Versorgung** → Leitung wählen → Material wählen → mit Linksklick ziehen. Die Versorgungsansicht springt automatisch an |
| 2 | sehen, ob ein Raum angeschlossen ist | Ansicht **Versorgung** (T halten) oder Infofenster → Reiter **Versorgung** |
| 3 | sehen, wie voll eine Leitung ist | In der Versorgungsansicht färbt sich jede Leitung grün, gelb, orange oder rot; Rechtsklick → **Info** zeigt die Zahl |
| 4 | eine Leitung verstärken | Rechtsklick → **Dicker verlegen** (sobald erforscht) oder eine zweite Leitung daneben ziehen |
| 5 | den Hausanschluss vergrößern | Rechtsklick auf den Hausanschluss → **Anschluss vergrößern** (Kosten stehen dabei) |
| 6 | Installationswand und Zwischendecke bauen | Gruppe **Versorgung** → Installationswand (wie eine Wand ziehen) oder Zwischendecke (in einen Raum ziehen) |
| 7 | Öfen einbauen | Rechtsklick auf einen Raum → **Holzofen einbauen** oder Gruppe **Versorgung** → Holzofen → Raum anklicken |
| 8 | eine Sicherung wieder einschalten | Meldung „Sicherung raus“ anklicken → **Sicherung einschalten**; klappt nur, wenn die Last wieder passt |
| 9 | Leitungen abreißen | Rechtsklick → **Entfernen …** mit Rückfrage und Angabe, was zurückkommt |
| 10 | zwei neue Forschungen | Verwaltung → Forschung: **Elektrik 1** (dickes Kupferkabel, größerer Hausanschluss) und **Sanitär 1** (verzinkte Eisenrohre) |

---

## 3. Reihenfolge der Arbeit

| Teil | Inhalt | Spielbar danach |
|---|---|---|
| **0 Vorarbeit** | Balance-Vorschläge V1–V4: Werte in `kosten.json`, `gaeste.json`, `anreise` ändern, Prüffall 46 anpassen | Stufe 0.4 mit besserer Balance · ✅ 09.12.2026 (Norman freigegeben) |
| **A Netz im Kern** | Leitungsstücke, Netz je Medium, Anschluss je Raum, Lastrechnung, Überlast. Nur Kern und Tests, nichts zu sehen | alle Prüfungen grün, Spiel wie 0.4 |
| **B Leitungen bauen** | Baumenü-Gruppe, Ziehen mit Einrasten, Platz in Decke und Wand, Installationswand, Zwischendecke, Kosten je Meter, Baufirma, Abriss | Leitungen verlegen, aber noch ohne Folgen |
| **C Anschluss und Folgen** | Hausanschluss, Verbrauch je Raumart, Pflicht-Bedürfnisse Strom und Wasser, Kosten nach Verbrauch statt Pauschale, Sicherung und Tröpfeln, Startmotel mit Altleitungen | **Räume ohne Anschluss funktionieren nicht** – Zwischenprüfung durch Norman |
| **D Wärme** | Holzofen je Raum, Holzkosten, Hausmeister legt nach, Wärme als Pflicht im Herbst und Winter, kleines Ofenfeuer | Winter wird spürbar |
| **E Ansicht und Bedienung** | Versorgungsansicht, Reiter „Versorgung“, Kontextmenü Leitung und Hausanschluss, Meldungen, Tipp-Kärtchen, Forschung Elektrik 1 und Sanitär 1 | Stufe 0.5 vollständig |
| **Grafik** (Emre) | Leitungen in der normalen und in der Versorgungsansicht, Hausanschluss, Holzofen, Installationswand, Zwischendecke, Feuer und Rauch | Stufe 0.5 in Pixelgrafik |
| **F Spielstand und Balance** | 0.4-Spielstand laden, Messung „ordentlicher Spieler“ über ein Jahr mit Leitungen und Öfen (Leyla) | Abnahme |

Jeder Teil endet mit grünem `pruefen.cmd`, Commit, Push und einem Eintrag im Prüfprotokoll 0.5.

---

## 4. Leitungen (DR 4.3; OF-008)

### 4.1 Was es in 0.5 gibt

Zwei Medien: **Strom** und **Wasser**. Abwasser läuft in 0.5 noch unsichtbar mit dem Wasser mit (siehe Annahme A2).

| Leitung | Material | Ab | Preis je Meter | Kapazität | Verlust | Besonderheit |
|---|---|---|---|---|---|---|
| Strom | Kupferkabel dünn | Start | 3 € | 3,5 kW | – | passt auch in eine normale Wand |
| Strom | Kupferkabel dick | Forschung Elektrik 1 | 7 € | 11 kW | – | braucht Decke oder Installationswand |
| Wasser | Bleirohr | Start (nur im Startmotel, nicht neu kaufbar) | – | 25 l/min | 3 % | „Gesundheitsabzug“: gelegentlich humorvolle Beschwerde, kleiner Abzug bei der Zufriedenheit |
| Wasser | verzinktes Eisenrohr | Start | 6 € | 40 l/min | 1 % | Standard für Neubau |
| Wasser | Kupferrohr, Kunststoffrohr | ⏸ später (Forschung) | | | | |

Alle Zahlen sind **Vorschlagswerte von Leyla** und kommen als Nachtrag in das Zahlenpaket v0.4 (OF-008). Sie stehen im Spiel in `leitungen.json`, nicht im Code.

**Warum das verzinkte Rohr von Anfang an?** Wenn Neubau nur mit Blei ginge, würde jeder Spieler sofort Blei verlegen müssen. Blei bleibt das Erbe des Startmotels: Man kann es behalten oder Stück für Stück austauschen. Die Forschung **Sanitär 1** bringt stattdessen ein Rohr mit mehr Durchfluss (siehe 4.4, Annahme A3).

### 4.2 Wo Leitungen liegen dürfen (DR 4.4)

Leitungen liegen immer **in einem Bauteil**, nie frei in der Luft:

| Bauteil | Platz | Richtung |
|---|---|---|
| Decke (0,5 m, Zwischenboden, OF-062) | 4 Leitungen, beliebig dünn oder dick | waagrecht |
| normale Wand | 1 dünne Leitung (Kupferkabel dünn oder ein Rohr) | senkrecht |
| Stütze, Träger | keine | – |
| **Installationswand** (neu) | 6 Leitungen | senkrecht |
| **Zwischendecke** (neu) | 6 Leitungen | waagrecht |

- **Installationswand:** wird gezogen wie eine Wand, ist 0,5 m statt 0,25 m dick, kostet das 1,6-Fache der Wand im gleichen Material, wiegt das 1,5-Fache und nimmt 0,25 m Raumbreite weg. Sie ist ein echtes Bauteil und wird von der Statik gerechnet.
- **Zwischendecke:** wird in einen fertigen Raum gezogen und hängt 0,25 m unter der Decke. Sie trägt nichts, wiegt 25 kg/m², kostet 25 € je Meter und senkt die lichte Höhe des Raums von 2,5 m auf 2,25 m. In 0.5 hat das noch keine Folge, ab 0.6 einen kleinen Komfortabzug (⏸).
- Ist ein Bauteil voll, lässt sich dort keine weitere Leitung ziehen; die Vorschau zeigt die Stelle rot mit dem Hinweis „Kein Platz mehr – Installationswand oder Zwischendecke bauen“.
- Leitungen haben **kein eigenes Gewicht** in der Statik (zu klein, siehe Annahme A4).

### 4.3 Bauen, Kosten, Abriss

- Ziehen wie im Sandkasten: Startpunkt, Endpunkt, Einrasten an Bauteilkanten und an andere Leitungen (OF-060). Abzweige entstehen, wo eine neue Leitung an einer bestehenden einrastet.
- **Kosten je Meter** aus 4.1, abgerechnet über die **Baufirma** wie bei Räumen: Auftrag in der Warteschlange, 1 Spielstunde je 4 m, Höhenaufschlag wie bei Bauteilen. Eine Leitung zählt erst, wenn sie fertig ist.
- **Abriss:** gibt 30 % zurück (wie Raumabriss, Annahme A4 aus 0.4). Ein Bauabbruch gibt Ungebautes ganz zurück.
- Wird ein Bauteil abgerissen, durch das Leitungen laufen, fragt die Rückfrage mit: „In dieser Wand liegen 1 Stromkabel. Die Leitung wird mit abgerissen.“
- Stürzt ein Bauteil ein, sind die Leitungen darin zerstört (Meldung, keine eigenen Kosten außer dem Neubau).

### 4.4 Forschung

| Forschung | Kosten | Bringt | Voraussetzung |
|---|---|---|---|
| Elektrik 1 | 15 FP, 150 € | Kupferkabel dick; Hausanschluss Strom Stufe 2 | – |
| Sanitär 1 | 20 FP, 200 € | Hausanschluss Wasser Stufe 2; Wasserrohr „verzinkt dick“ mit 70 l/min für 9 € je Meter | – |

Beide kommen in `forschung.json` zur einfachen Forschungsliste aus 0.4 dazu.

---

## 5. Netz, Anschluss und Last (DR 4.3)

### 5.1 Hausanschluss

Strom und Wasser kommen über den **Hausanschluss** an der Grundstücksgrenze zur Straße. Im Startmotel steht er an der Außenwand im Erdgeschoss, ein neues Spiel ohne Motel (Sandkasten) bekommt ihn am linken Rand.

| Anschluss | Stufe 1 (Start) | Stufe 2 | Grundgebühr |
|---|---|---|---|
| Strom | 10 kW (seit 10.12.2026: 12 kW, Abschnitt 7a) | 25 kW für 400 € (nach Elektrik 1) | 1,50 € am Tag |
| Wasser | 60 l/min | 150 l/min für 300 € (nach Sanitär 1) | 1,00 € am Tag |

Der Hausanschluss ist der einzige **Erzeuger** in 0.5. Eigene Erzeuger (Generator, Brunnen, Photovoltaik) kommen später (⏸, Annahme A5).

### 5.2 Wann ein Raum angeschlossen ist

Ein Raum ist an ein Medium angeschlossen, wenn eine **fertige** Leitung dieses Mediums durch die Decke über ihm, die Decke unter ihm oder eine seiner Seitenwände läuft **und** diese Leitung mit dem Hausanschluss verbunden ist. Kein extra Steckdosen-Teil, kein extra Klick.

### 5.3 Verbrauch je Raumart

> **Nachtrag 10.12.2026:** Einige Werte wurden für den Jahrestest gesenkt (Wertesatz V5, siehe Abschnitt 7a). Die Tabelle zeigt die ursprünglichen Planwerte.

Die Werte sind die **Spitzenlast**, also was gleichzeitig gebraucht wird. Sie stehen in `versorgung.json`.

| Raumart | Strom | Wasser |
|---|---|---|
| Zimmer Einfach | 1,0 kW | 5 l/min (Waschbecken) |
| Zimmer Standard | 1,5 kW | 5 l/min |
| Zimmer Komfort | 2,0 kW | 5 l/min |
| Rezeption | 1,0 kW | – |
| Gemeinschaftsbad | 2,0 kW (Boiler) | 20 l/min |
| Kleiner Imbiss | 4,0 kW | 10 l/min |
| Planungsbüro | 1,5 kW | – |
| Treppe, Abstellraum | 0,2 kW (Licht) | – |

Ein Raum braucht nur die Medien, für die er einen Wert hat. Eine Treppe ohne Strom ist dunkel, aber benutzbar (Annahme A6).

### 5.4 Lastrechnung

- Je Medium ist das Netz ein **Baum vom Hausanschluss aus**: Jeder Raum wird über den kürzesten Leitungsweg versorgt. Ringleitungen sind erlaubt, bringen aber in 0.5 nichts (Annahme A7).
- Die **Last eines Leitungsstücks** ist die Summe aller Räume dahinter. **Auslastung** = Last ÷ Kapazität. Dazu kommt der Hausanschluss selbst mit seiner Kapazität.
- Farben wie in der Statik-Ansicht (OF-065): grün bis 60 %, gelb bis 85 %, orange bis 100 %, rot darüber.
- Gerechnet wird nur, wenn sich das Netz oder die Räume ändern, nicht jedes Bild. Ziel: unter 5 ms bei 1.000 Leitungsstücken.

### 5.5 Überlast

| Medium | Über 100 % | Folge | Wieder gut |
|---|---|---|---|
| Strom | **Sicherung fliegt raus** am überlasteten Stück | alle Räume dahinter ohne Strom, Warnung „Sicherung raus im 1. OG“ | Last senken (Raum stilllegen, zweites Kabel, dickeres Kabel) und **Sicherung einschalten**; der Hausmeister schaltet sie bei passender Last automatisch wieder ein (Annahme A8) |
| Wasser | **Tröpfeln** | Räume dahinter bekommen nur Kapazität ÷ Last; unter 50 % gilt Wasser als nicht erfüllt, darüber Zufriedenheitsabzug „Wasserdruck schwach“ | Last senken oder Rohr verstärken |

---

## 6. Folgen für das Spiel (Zahlenpaket 9.1)

### 6.1 Pflicht-Bedürfnisse

Ab 0.5 werden **Strom und Wasser echt geprüft**, Wärme im Herbst und Winter (Abschnitt 7). Es gilt die Regel aus dem Zahlenpaket 9.1, die in 0.4 schon im Code steckt, aber nie auslöste:

- **Zimmer:** Fehlt Strom, Wasser oder (Herbst/Winter) Wärme, lässt es sich nur noch zum **Tiefstpreis (40 % des Grundpreises)** vermieten, die Zufriedenheit ist höchstens 30.
- **Gemeinschaftsbad ohne Wasser:** geschlossen. Die Zimmer daran gelten als „Bad mangelhaft“ (wie das 5. Zimmer am Bad in 0.4).
- **Rezeption ohne Strom:** halbe Check-ins (6 statt 12 je Kraft und Tag).
- **Imbiss ohne Strom oder Wasser:** geschlossen, keine Einnahmen.
- **Planungsbüro ohne Strom:** halbe Forschungspunkte.

### 6.2 Kosten statt Pauschale (Zahlenpaket 7.3)

Die Pauschale „Strom und Wasser 1 € je Raum und Tag + 2 € je belegter Nacht“ entfällt. Stattdessen:

| Posten | Satz |
|---|---|
| Grundgebühr Hausanschluss | 1,50 € Strom + 1,00 € Wasser am Tag |
| Bereitschaft je angeschlossenem Raum | 0,30 € am Tag |
| Verbrauch je belegter Nacht | 1,00 € Strom + 1,00 € Wasser (Zimmer), Bad und Imbiss je Betriebstag 1,50 € |
| Verlust | Bleirohr 3 %, verzinkt 1 % des Wasserverbrauchs dahinter |
| Unterhalt Leitungen | 0,05 % des Baupreises am Tag (wie Materialunterhalt) |

Leyla hat nachgerechnet: Beim Startmotel liegt das **weniger als 1 € am Tag** über der alten Pauschale (siehe L-02), Ziel Z2 bleibt also unverändert. Teurer wird es erst durch Umwege, Leerlauf-Räume und Öfen. In der Verwaltung → Finanzen erscheinen die Posten als „Strom“, „Wasser“ und „Heizung“ statt „Strom und Wasser“.

---

## 7. Wärme: Holzöfen (DR 4.8; OF-023)

- **Jeder Raum heizt mit einem eigenen Holzofen** (Entscheidung Norman Runde 14). Kein Netz, keine Leitung.
- **Wärme ist Pflicht im Herbst und Winter** (OF-001, Prüfung L-06) für Zimmer, Rezeption, Bad, Imbiss und Planungsbüro. Treppe und Abstellraum brauchen keine.
- **Einbau:** 80 € und 1 Spielstunde über die Baufirma. Der Ofen gehört zum Raum und altert mit ihm.
- **Holz:** 1,50 € je Ofen und Tag, an dem er brennt. Ein Zimmerofen brennt nur, wenn das Zimmer belegt ist; Rezeption, Bad, Imbiss und Büro brennen jeden Tag. Im Frühling und Sommer brennt kein Ofen.
- **Nachlegen:** Der Hausmeister braucht 15 Spielminuten je Ofen und Tag. Ist er voll ausgelastet, gehen die Öfen mit dem schlechtesten Zustand zuerst aus (Meldung „Ofen in Zimmer 3 kalt – Hausmeister schafft es nicht“).
- **Holzlager:** In 0.5 reicht der vorhandene Abstellraum als Holzlager. Ohne Abstellraum kostet das Holz 50 % mehr (Lieferung in kleinen Mengen). Das Holzlager darf neben Zimmern liegen, mit leicht erhöhtem Brandrisiko (OF-002, Prüfung L-07).
- **Kleines Ofenfeuer** (✅ Norman 09.12.2026, F2): Je Ofen und Brenntag 0,3 % Chance, bei Ofenzustand unter 40 % 1 %, neben dem Holzlager +0,2 %. Folge: Der Raum ist **1 Tag gesperrt**, der Gast zieht kostenlos um oder reist ab, Raumzustand −20 %, Bewertungsabzug für diesen Gast, Meldung mit Augenzwinkern („Der Ofen in Zimmer 2 hat beschlossen, das Zimmer selbst zu heizen“). **Kein Übergreifen** auf Nachbarräume und keine Folge für die Statik in 0.5; der große Brand kommt später.

Die Zahlen sind Vorschläge von Leyla und gehen als Nachtrag zu OF-023 in das Zahlenpaket v0.4.

### 7a Wertesatz V5 nach dem Jahrestest (Fall 60, 10.12.2026)

Mit den Planwerten schaffte der Testspieler im ersten Jahr nur 4–7 Zimmer, die Kasse stand bei etwa 0 €. Norman hat entschieden: **Ziel bleibt 8–12 Zimmer** (10.12.2026). Außerdem: **Neue Räume bekommen den Holzofen gleich mit** (Norman 10.12.2026, Annahme A21). Leyla hat dafür diese Werte geändert (Felix gegengeprüft); die alten Werte oben bleiben zum Nachlesen stehen:

| Wert | Plan | V5 |
|---|---|---|
| Strom Zimmer Einfach / Standard / Komfort | 1,0 / 1,5 / 2,0 kW | 0,5 / 0,75 / 1,0 kW |
| Gemeinschaftsbad | 2,0 kW, 20 l/min | 1,5 kW, 10 l/min |
| Hausanschluss Strom (Start) | 10 kW | 12 kW |
| Strom- und Wasserkosten je belegter Nacht | je 1,00 € | je 0,50 € |
| Kupferkabel dünn trägt | 3,5 kW | 5 kW |
| Holzofen Einbau | 80 € | 40 € (steckt im Raumpreis) |
| Holz je Brenntag | 1,50 € | 1,00 € |
| Hausmeister je Ofen | 15 min (8 Öfen am Tag) | 10 min (12 Öfen am Tag) |
| Übung: Meter Holz je 5 Forschungspunkte auf Mauerwerk | 100 m | 80 m |

**Ergebnis Jahrestest (6 Startzahlen):** 8–9 Zimmer, Kasse am Jahresende +300 bis +640 €, Mauerwerk erforscht, kein Raum unversorgt, ein Hausmeister reicht, Leitungen etwa 8 % der Baukosten (Ziel höchstens 10 %).

---

## 8. Das Startmotel mit Altleitungen

- Das Startmotel bekommt fertig verlegte **alte Leitungen** mit Zustand 60 %: ein dünnes Kupferkabel und ein **Bleirohr** durch die Decke über dem Erdgeschoss, senkrecht durch die Außenwand zum Hausanschluss.
- Alle fünf Räume sind angeschlossen. Zusammen brauchen sie 5,2 kW, mehr als ein dünnes Kabel schafft (siehe L-03). Darum liegen **zwei dünne Kabel**: eines für Bad und Abstellraum (2,2 kW, gelb), eines für Rezeption und die beiden Zimmer (3,0 kW, orange). Das Netz **trägt die fünf Räume, aber kein weiteres Zimmer** am zweiten Kabel. Der erste Ausbau verlangt also eine eigene, neue Leitung.
- Rezeption, beide Zimmer und das Bad haben **alte Holzöfen** (Zustand 60 %). Das kaputte Zimmer hat einen kaputten Ofen, der bei der Reparatur (90 €) mit repariert wird.

---

## 9. Ansicht und Bedienung (UI-Konzept v0.4)

| Teil | In 0.5 | Teil der Arbeit |
|---|---|---|
| Baumenü | Gruppe **Versorgung**: Stromkabel, Wasserrohr, Installationswand, Zwischendecke, Holzofen; Materialreihe mit Preis je Meter und Kapazität; Schloss bei unerforschten Materialien | B, E |
| Versorgungsansicht | Leitungen hervorgehoben, Rest grau (DR 4.2); Auslastungsfarben; Räume ohne Anschluss mit rotem Stecker-/Tropfen-Zeichen; springt beim Öffnen der Gruppe an | E |
| Normale Ansicht | Leitungen nur dünn angedeutet; Öfen sichtbar mit Rauch aus einem Rohr | Grafik |
| Infofenster | neuer Reiter **Versorgung**: Strom ja/nein, Wasser ja/nein, Wärme ja/nein/„nicht nötig“, welche Leitungen hängen dran, reicht die Kapazität | E |
| Kontextmenü Leitung | Info (Auslastung) · Dicker verlegen · ––– · Entfernen … (UI-Konzept 4) | E |
| Kontextmenü Hausanschluss | Info · Anschluss vergrößern | E |
| Kontextmenü Raum | neu: Holzofen einbauen / Holzofen ausbauen | D, E |
| Meldungen | Sicherung raus (Warnung), Tröpfeln (Hinweis), Raum ohne Anschluss fertig gebaut (Hinweis), Ofen kalt (Hinweis), Ofenfeuer (Warnung), Bleirohr-Beschwerde (Info) | C, D, E |
| Tipp-Kärtchen | „Ein neuer Raum braucht Strom und Wasser. Halte T gedrückt und wähle Versorgung.“ beim ersten Raum ohne Anschluss | E |
| Raum-bauen-Popup | Hinweis, wenn der Raum an keiner Leitung liegt: „Noch ohne Anschluss“ mit geschätzten Leitungskosten | E |

---

## 10. Spielstand

- Ein **0.4-Spielstand lädt** weiter. Beim Laden bekommt das Motel einmalig die Altleitungen aus Abschnitt 8 und dazu für jeden selbst gebauten Raum eine einfache Leitung zum nächsten Netzpunkt, damit kein Spielstand plötzlich ohne Strom dasteht. Meldung: „Der Elektriker war da und hat alles irgendwie angeschlossen.“
- Leitungen, Hausanschluss-Stufe, Öfen, Sicherungszustand und gesperrte Räume werden gespeichert.

---

## 11. Datendateien und Programmteile

Neue Daten (im Kern eingebettet, wie in 0.4):

| Datei | Inhalt |
|---|---|
| `leitungen.json` | Medien, Materialien mit Preis je Meter, Kapazität, Verlust, Forschung; Platz je Bauteil |
| `versorgung.json` | Verbrauch je Raumart, Hausanschluss-Stufen, Gebühren, Pflicht-Folgen je Raumart |
| `heizung.json` | Holzofen: Einbau, Holz je Tag, Nachlegezeit, Feuerwahrscheinlichkeiten und Folgen |
| `kosten.json` | `stromWasser…` entfällt (alter Wert bleibt für den Sandkasten-Vergleich im Änderungsverlauf vermerkt) |
| `forschung.json` | Elektrik 1, Sanitär 1 |
| `materials.json` | Installationswand je Material (Faktor Preis 1,6, Gewicht 1,5), Zwischendecke |

Neue Programmteile im Kern (Code-Richtlinie: eine Aufgabe je Klasse, Kern ohne Godot):

| Klasse | Aufgabe |
|---|---|
| `Versorgung/Leitung` | ein Leitungsstück: Medium, Material, Anfang, Ende, Zustand, fertig ja/nein |
| `Versorgung/Leitungsnetz` | alle Leitungen eines Mediums, Verbindungen, Platzprüfung in Bauteilen |
| `Versorgung/Lastrechnung` | Baum vom Hausanschluss, Last und Auslastung je Stück, Überlast |
| `Versorgung/Hausanschluss` | Stufe, Kapazität, Gebühren |
| `Versorgung/Anschlusspruefung` | welcher Raum an welchem Medium hängt und wie gut |
| `Versorgung/Versorgungssystem` | Tagesablauf: Sicherungen, Tröpfeln, Kosten, Meldungen (ein `ISpielsystem` wie die anderen) |
| `Versorgung/Heizung` | Öfen, Holz, Nachlegen, Ofenfeuer |
| `Versorgung/Versorgungsregeln` | liest die drei neuen JSON-Dateien |

Darstellung (Godot): `BauAnsicht.Versorgung.cs` (Leitungen zeichnen, Ansicht), Erweiterung von Baumenü, Infofenster, Kontextmenü. Grafik über den bestehenden Generator in `werkzeuge/grafik` (neue Kacheln `leitung_*`, `ofen_*`, `hausanschluss`).

---

## 12. Prüffälle (automatische Tests im Kern)

| Fall | Prüft | Erwartung |
|---|---|---|
| 47 | Platz in Bauteilen | Decke nimmt 4 Leitungen, Wand 1 dünne, dickes Kabel nicht in normaler Wand, Installationswand 6 |
| 48 | Kosten je Meter | Preis = Meter × Satz, über die Baufirma, zählt erst fertig |
| 49 | Anschluss | Raum an Leitung über, unter oder neben ihm ist angeschlossen; ohne Verbindung zum Hausanschluss nicht |
| 50 | Lastrechnung | Last je Stück = Summe dahinter; kürzester Weg bei Ringleitung; Hausanschluss zählt mit |
| 51 | Sicherung | über 100 % fliegt sie, Räume dahinter ohne Strom; Einschalten nur bei passender Last |
| 52 | Tröpfeln | 150 % Last → 67 % Wasser; unter 50 % gilt als nicht erfüllt |
| 53 | Pflicht | Zimmer ohne Strom: 40 % Preis, Zufriedenheit höchstens 30; Bad ohne Wasser geschlossen |
| 54 | Kosten | Startmotel: Strom, Wasser, Grundgebühr zusammen höchstens 1 € über der alten Pauschale |
| 55 | Holzofen | Wärme Pflicht nur Herbst/Winter; Holz nur an Brenntagen; Hausmeister-Zeit reicht oder Ofen geht aus |
| 56 | Ofenfeuer | Häufigkeit über 10.000 Ofentage mit fester Startzahl im erwarteten Bereich; Raum 1 Tag gesperrt, kein Übergreifen |
| 57 | Startmotel | alle 5 Räume angeschlossen, keine Überlast, Bleirohr vorhanden |
| 58 | Spielstand | 0.5 speichern und laden ergibt denselben Zustand; 0.4-Spielstand lädt mit Übergangsleitungen |
| 59 | Leistung | Lastrechnung mit 1.000 Leitungsstücken unter 5 ms |
| 60 | Ziel 0.5 | Spielsimulation „ordentlicher Spieler“ mit Leitungen und Öfen über 28 Tage: Ziele Z1/Z4 aus 0.4 weiter erreicht, Leitungen ≤ 10 % der Baukosten, Winter ohne Pleite |

Dazu wird die **Eingabeprobe** um die neuen Bedienschritte erweitert (Leitung ziehen, Versorgungsansicht, Reiter Versorgung, Sicherung einschalten, Ofen einbauen).

---

## 13. Abnahme

Stufe 0.5 gilt als fertig, wenn:

1. alle Prüffälle 47–60 und alle älteren grün sind (`pruefen.cmd` endet mit „PRUEFUNG OK“),
2. die Eingabeprobe die neuen Schritte fehlerfrei durchläuft,
3. Probefotos zeigen: Startmotel in normaler und in Versorgungsansicht, eine überlastete Leitung, ein Winter mit Öfen,
4. das Prüfprotokoll 0.5 mit Handprüf-Liste für Norman vorliegt,
5. Norman bei der Handprüfung bestätigt, dass „Räume ohne Anschluss nicht funktionieren und sich Leitungsplanung lohnt“ (Ziel aus dem Fahrplan).

---

## 14. Was ausdrücklich später kommt

| Thema | Wann | Grund |
|---|---|---|
| Abwasser als eigene Leitung, Regenwasser, Sickergrube (DR 4.5) | ⏸ nach 0.7 | Fahrplan nennt für 0.5 nur Strom und Wasser |
| Müll (DR 4.6), Internet (DR 4.7), Lüftung | ⏸ nach 0.7 | nicht im Fahrplan bis 0.7 |
| Zentralheizung, Öl, Gas, Strom-Heizung (DR 4.8) | ⏸ mit dem Forschungsbaum (0.7 oder später) | Forschungsweg Holz → Öl → Gas → Strom |
| Wärmeausbreitung zwischen Räumen | 0.6 | Fahrplan 0.6 „Lärm und Wärme mit einfacher Ausbreitung“ |
| Großer Brand mit Ausbreitung und Statik-Folge | ⏸ | erst mit Feuerwehr, Brandschutz-Forschung und Versicherung |
| Generator, Brunnen, Photovoltaik (DR 4.9) | ⏸ | Erzeuger in 0.5 nur der Hausanschluss |
| Komfortabzug für Zwischendecke | 0.6 | gehört zu den Wohlfühl-Bedürfnissen |

---

## 15. Annahmen des Teams (Norman kann widersprechen)

| Nr. | Annahme |
|---|---|
| A1 | Leitungen werden auf dem 1-m-Raster gezogen und rasten an Bauteilkanten ein; keine feinere Lage innerhalb der Decke |
| A2 | Abwasser läuft in 0.5 unsichtbar mit dem Wasser mit, keine eigene Leitung |
| A3 | Neubau-Wasserrohr von Anfang an verzinkt; Blei nur im Startmotel; Sanitär 1 bringt ein dickeres verzinktes Rohr statt Kupfer, Kupfer und Kunststoff kommen später |
| A4 | Leitungen ohne eigenes Gewicht in der Statik; Installationswand und Zwischendecke dagegen mit Gewicht |
| A5 | Einziger Erzeuger in 0.5 ist der Hausanschluss mit zwei Stufen |
| A6 | Treppe ohne Strom ist dunkel, aber benutzbar (Folge für Gäste ab 0.6) |
| A7 | Netz als Baum über den kürzesten Weg; Ringleitungen erlaubt, aber ohne Vorteil |
| A8 | Der Hausmeister schaltet eine Sicherung selbst wieder ein, sobald die Last passt; der Spieler kann es sofort per Klick |
| A9 | Leitungen kosten nur Geld, kein Lagermaterial (DR 4.3 nennt „Geld und Material“; ein Materiallager gibt es noch nicht) |
| A10 | Abriss einer Leitung gibt 30 % zurück, wie beim Raum |
| A11 | (10.12.2026, Teil B) Die Zwischendecke reicht immer über die ganze Raumbreite; Bauzeit 0,5 Stunden je Meter mit Höhenaufschlag |
| A12 | (10.12.2026, Teil B) Die Installationswand rechnet in der Statik wie die Wand mit dem 1,5-Fachen an Material (so viel, wie sie mehr wiegt) |
| A13 | (10.12.2026, Teil B) Strg+Z holt beim Sandkasten-Abriss nur das Bauteil zurück, nicht die Leitungen darin |
| A14 | (10.12.2026, Teil B) Eine einzelne Leitung entfernt man über das Rechtsklick-Menü (kommt mit Teil E); das Abriss-Werkzeug trifft weiter das Bauteil |
| A15 | (10.12.2026, Teil C) Der Hausanschluss sitzt an der linken Außenwand auf Höhe der ersten Decke (3 m); jede Leitung, die dort beginnt oder vorbeiläuft, hängt am Netz |
| A16 | (10.12.2026, Teil C) Zwei Kabel nebeneinander in derselben Decke sind nicht verbunden; verbunden ist nur, wo eines quer auf ein anderes trifft oder es verlängert. Liegen mehrere Kabel über einem Raum, hängt er am kürzesten |
| A17 | (10.12.2026, Teil C) Nur fertige, heile Räume ziehen Strom und Wasser; ein kaputtes Zimmer braucht erst nach der Reparatur etwas. Darum tröpfelt im Startmotel nach der Reparatur das Bleirohr leicht (30 von 25 l/min) – ein sanfter Anstoß, es zu ersetzen |
| A18 | (10.12.2026, Teil D) Ein Hausmeister schafft 120 Minuten Nachlegen am Tag (8 Öfen). Eingeteilt wird um 0:00: zuerst Rezeption, Bad, Imbiss, Büro und belegte Zimmer (schlechtester Zustand bleibt zuerst kalt), danach freie Zimmer, falls sie im Lauf des Tages belegt werden. Ein kalter Raum gilt als unversorgt (kalte Rezeption halbiert die Check-ins wie ohne Strom). Welche Öfen kalt sind, wird nicht gespeichert, sondern am nächsten Morgen neu eingeteilt |
| A19 | (10.12.2026, Teil E) Der Hinweis „Noch ohne Anschluss“ im Fenster „Raum einrichten“ prüft nur, ob der geplante Raum an einer fertigen Leitung liegt, und nennt statt einer genauen Schätzung die Meterpreise der günstigsten Leitung (Kabel ab 3 €, Rohr ab 6 €). „Dicker verlegen“ im Kontextmenü der Leitung kommt später; bis dahin: Leitung entfernen und mit dickerem Material neu ziehen |
| A20 | (10.12.2026, Teil E) Die Versorgungsansicht springt beim Öffnen der Gruppe Versorgung an und geht beim Schließen der Gruppe wieder aus (sonst bleibt alles grau). Das Kontextmenü einer Leitung gibt es nur in der Versorgungsansicht (sonst trifft der Rechtsklick die Decke); die Decke bietet dafür den Eintrag „Versorgungsansicht“ an. Holzofen ausbauen geht sofort und ohne Erstattung |
| A21 | (10.12.2026, Norman) Neue Räume, die Wärme brauchen, werden **mit Holzofen** gebaut; der Ofenpreis (40 €) steckt im Ausbaupreis des Angebots. Ausbauen per Rechtsklick bleibt möglich. Reparatur und Abriss rechnen ohne Ofen |

---

## 16. Fragen an Norman (Runde 1, höchstens zwei Punkte)

Beantwortet am 09.12.2026: „Beides freigegeben“, beide Vorschläge gelten.

| Nr. | Frage | Vorschlag |
|---|---|---|
| F1 ✅ | **Diesen Plan freigeben?** Programmiert wird ohnehin erst nach deinem Test von 0.4. | **Ja**, mit den Annahmen A1–A10; Änderungen nach deinem 0.4-Test fließen noch ein |
| F2 ✅ | **Ofenfeuer schon in 0.5?** Das Zahlenpaket hat Brandwahrscheinlichkeiten für 0.5 vorgemerkt. Möglich ist ein kleines Feuer, das nur den einen Raum für einen Tag sperrt, oder gar kein Feuer bis zum großen Brand später. | **Ja, klein**: ein Raum, ein Tag, kein Übergreifen, mit Augenzwinkern. Macht Holzöfen zu einer echten Abwägung |

---

## 17. Prüfung Emre (Verständlichkeit, Bedienung) ✅ 09.12.2026

| # | Befund | Erledigt |
|---|---|---|
| E-01 | Ohne Hinweis merkt ein neuer Spieler nicht, warum sein frisch gebautes Zimmer nur 40 % bringt. Tipp-Kärtchen beim ersten Raum ohne Anschluss und Hinweis schon im Raum-bauen-Popup. | ✅ 9 |
| E-02 | „Kapazität in kW und l/min“ ist für Laien abstrakt. In der Ansicht zuerst die Farbe, die Zahl erst bei Info; zusätzlich „reicht für etwa 3 Zimmer“ als Klartext. | ✅ 9 (Info zeigt beides) |
| E-03 | Rote Leitung und rote Statik-Überlast dürfen nicht verwechselt werden. Versorgungs- und Statikansicht nie gleichzeitig; die Ansicht steht oben groß als Titel. | ✅ 9 |
| E-04 | Leitungen in der normalen Ansicht nur andeuten, sonst wird das Pixelbild unruhig. Strom als feine gelbe, Wasser als feine blaue Linie im Zwischenboden, nur bei Zoom ≥ 1 sichtbar. | ✅ Grafik |
| E-05 | Sicherung raus darf nicht in Meldungen untergehen: Warnung (rot), Leertaste springt hin, Kärtchen hat den Knopf „Sicherung einschalten“ direkt drauf. | ✅ 9 |
| E-06 | Wo der Hausanschluss ist, muss man sehen: eigenes Pixelteil am Motel, in der Versorgungsansicht mit Rahmen. | ✅ 5.1, Grafik |

## 18. Prüfung Leyla (Spielregeln, Zahlen) ✅ 09.12.2026

| # | Befund | Erledigt |
|---|---|---|
| L-01 | Wenn Neubau nur mit Blei ginge, wäre der Gesundheitsabzug Pflicht für alle. Verzinkt ab Start, Blei nur als Erbe. | ✅ 4.1, A3 |
| L-02 | Pauschale gegen neue Kosten für das Startmotel (5 Räume, ~60 % belegt): alt 5 × 1 + 2 × 0,6 ≈ 6,2 € · mit Bereitschaft 0,50 € wären es 2,50 + 2,50 + 1,20 + 1,50 = 7,70 €, also +1,50 €. Bereitschaft auf **0,30 €** gesenkt → 2,50 + 1,50 + 1,20 + 1,50 = **6,70 €, +0,50 €**. Ziel Z2 bleibt; Prüffall 54. | ✅ 6.2 |
| L-03 | Mit nur einem dünnen Kabel wäre das Startmotel schon überlastet (1+1+1+2+0,2 = 5,2 kW > 3,5 kW). Zwei Kabel im Altbestand, das zweite Stockwerk braucht dann eine eigene Steigleitung. | ✅ 8 |
| L-04 | Öfen machen den Winter teurer: Startmotel 3 Öfen dauernd (Rezeption, Bad) bzw. bei Belegung (Zimmer) ≈ 3,9 € am Tag mehr. Zusammen mit dem schwachen Winter aus dem Balance-Bericht (Vorschlag V3) wichtig: Prüffall 60 misst den Winter eigens. Wird V3 abgelehnt, bitte vor 0.5 neu messen. | 🟡 Prüffall 60 |
| L-05 | Ofenfeuer 0,3 % je Brenntag: Startmotel mit 4 Öfen hat in 14 Brenntagen etwa 16 % Chance auf ein Feuer im ersten Jahr. Selten genug, um nicht zu nerven, oft genug, dass man es kennt. | ✅ 7 |
| L-06 | Leitungswerte, Heizwerte und neue Kostensätze stehen nicht im Zahlenpaket. Nachtrag im Zahlenpaket v0.4 (OF-008, OF-023), bis dahin gilt dieser Plan. | 🟡 Nachtrag Zahlenpaket |

---

## Änderungsverlauf

| Fassung | Datum | Änderung |
|---|---|---|
| 0.1 | 09.12.2026 | Erste Fassung (Felix) nach Fahrplan DR v0.24 und OFFEN.md; Prüfung Emre und Leyla eingearbeitet; Fragen F1–F2 an Norman |
| 1.0 | 09.12.2026 | Norman: F1 ja (Plan freigegeben), F2 ja (kleines Ofenfeuer). Teil 0 (Balance V1–V4) umgesetzt. Programmierung startet nach Normans Test von 0.4 |
| 1.1 | 10.12.2026 | Teil A (Netz, Prüffälle 49–52, 59) und Teil B (Leitungen bauen, Prüffälle 47–48) umgesetzt (Felix); Annahmen A11–A14 ergänzt, geprüft von Leyla (Regeln/Zahlen) und Emre (Bedienung) |
| 1.2 | 10.12.2026 | Teil C umgesetzt (Hausanschluss, Verbrauch, Pflicht, Kosten statt Pauschale, Altleitungen; Prüffälle 53, 54, 57, 58); Annahmen A15–A17 |
| 1.3 | 10.12.2026 | Teil D umgesetzt (Holzöfen, Holzkosten an Brenntagen, Hausmeister-Zeit, kleines Ofenfeuer mit 1 Tag Sperre; Prüffälle 55, 56); Annahme A18 |
| 1.4 | 10.12.2026 | Teil E umgesetzt (Versorgungsansicht, Reiter Versorgung, Kontextmenüs Leitung/Hausanschluss/Ofen, Werkzeug Holzofen, Hinweis im Raumfenster, Meldungen sofort, Tipps „versorgung“/„winter“, Forschung Elektrik 1 und Sanitär 1, Eingabeprobe 19c); Annahmen A19, A20 |
| 1.5 | 10.12.2026 | Grafik (Emre), erster Teil: Installationswand mit Schacht, Zwischendecke, Hausanschlusskasten, Ruß nach Ofenfeuer, Leitungen in der normalen Ansicht nur angedeutet. Öfen zeigt schon die Raumgrafik aus 0.4 (Frage an Norman: Ofen gleich mitbauen) |
| 1.6 | 10.12.2026 | Teil F Balance (Leyla, gegengeprüft Felix): Jahrestest Fall 60 mit Versorgung, Wertesatz V5 (Abschnitt 7a), Ofen kommt mit dem Raum (A21) |
