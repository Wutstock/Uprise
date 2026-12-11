# Testrückmeldung Stufe 0.6 – geordnete Liste

**Fassung:** 1.0 · **Datum:** 11.12.2026 · **Quelle:** Normans Test von Stufe 0.6 am PC (11.12.2026, 12 Bildschirmfotos, Kopie unter `/mnt/project-files/stufe-0-6-test/fotos/01.png` … `12.png`) und sein Spielstand `sandkasten.json` vom selben Nachmittag
**Zusammengestellt:** Emre (Form) · **Gegengeprüft:** Felix (Technik) ✅, Leyla (Inhalt, Regeln) ✅
**Statuszeichen:** ✅ erledigt · 🟡 halboffen · 🔴 offen · ⏸ zurückgestellt · ⚪ nicht mehr benötigt

Die Nummern schließen an die Liste 0.5 an (bis T-100). Gruppen wie dort: **A** Fehler, **B** Fragen, **C** größere Wünsche (Entscheidung Norman), **D** klare Wünsche (werden umgesetzt).

---

## A Fehler

| Nr. | Was Norman gesehen hat (Foto) | Ursache (Felix) | Behebung | Status |
|---|---|---|---|---|
| T-104 | Untere Decke wird bis ganz links rot und bricht, obwohl links nichts darauf steht; nach jedem Neubau wieder (Fotos 10–12) | Normans Spielstand nachgerechnet: Unter „Zimmer Standard“ (19–23 m) liegt eine **Moorlinse**. Die Stütze bei 19 m ist 1,5 cm eingesunken. Die Rechnung hielt den Fuß fest auf −1,5 cm, als würde der Boden die Stütze **nach unten ziehen**. Das ging über die steifen Decken bis zur Wand bei 13 m („zieht 1,5 t“). Ohne diesen Zug: 11 % statt 103 % | Der Boden kann nur drücken, nicht ziehen: Ein eingesunkener Fuß sinkt nur so weit mit, wie der Bau ihn trägt. In Normans Stand jetzt 68–70 % statt 103–106 % | ✅ 11.12. |
| T-105 | „Wirken die Räume oben noch, obwohl sie kaputt sind?“ (Fotos 10–12) | Ja: eingestürzte Räume drückten mit ihrer vollen Last (Imbiss 300 kg/m²) auf die Reste der Decke | Eingestürzte Räume tragen keine Last mehr bei (ihre Trümmer liegen am Boden). Wird darunter neu gebaut und repariert, kommt die Last zurück | ✅ 11.12. |
| T-103 | Kopfleiste „≈ +89 €/Tag“, aber in der Geld-Ansicht stehen alle Räume im Minus (Foto 9) | Die Ansicht zeigte den Schnitt der letzten 7 Tage; die ersten Tage ohne Gäste ziehen ihn runter. Die Kopfleiste rechnet mit „jetzt“ | Geld-Ansicht rechnet wie die Kopfleiste: „Heute hochgerechnet“ je Raum. Der 7-Tage-Schnitt steht weiter im Infofenster. Rezeption, Bad und Abstellraum bleiben im Minus (sie bringen selbst kein Geld) | ✅ 11.12. |
| T-106 | Dienstleister: „0 € je Sack“, „-0 Säcke warten“ (Foto 8) | 0,50 € wurde auf ganze Euro gerundet; „−0“ durch Rundung | Kleine Beträge mit Cent („0,50 €“), keine negative Null | ✅ 11.12. |
| T-107 | Die ganze lange Decke ist rot, obwohl nur ein Stück überlastet ist (Fotos 11, 12) | Farbe und Bruch gelten je Bauteil; die Motel-Decke ist ein Stück von 1 bis 15 m | Norman R14-2 (11.12.): „Ja, je Feld zwischen Stützen“. Umgesetzt: Statik-Ansicht und rotes Blinken je Feld zwischen zwei Stützen von unten; bei Bruch wird die Decke an den Stützen zerlegt und nur das überlastete Feld fällt (Rückgängig stellt die ganze Decke wieder her). Was direkt über einer Stütze wirkt, zählt zum stärker belasteten Nachbarfeld | ✅ 11.12. |

## B Fragen von Norman

| Nr. | Frage | Antwort | Status |
|---|---|---|---|
| T-101 | Wo liegt die Liste, welche Fotos gebraucht werden? | Im Drive direkt im Ordner `Designreferenz\Foto-Checkliste.md` (nicht im Unterordner Emre_Form; Emre pflegt sie). Teil 1 = was gebraucht wird. Testlisten wie diese im Repo unter `docs\Tests_Norman\`. Neu: Abschnitt 1.6 für Stufe 0.6 | ✅ 11.12. |
| T-102 | Lärm-Ansicht: „laut“ beim Zimmer, „macht Lärm“ beim Bad – ist das Zimmer laut oder macht es Lärm? (Foto 5) | Das Zimmer **bekommt** Lärm ab (vom Bad nebenan). Text jetzt eindeutig: Zimmer „hier laut / hier etwas laut / hier ruhig“, Quellen „Lärmquelle“ | ✅ 11.12. |
| T-113 | Wie erhöht man die Reichweite des Gemeinschaftsbads? Hängt sie an der Größe? | Heute: jedes Bad versorgt 4 Zimmer im eigenen Stockwerk und eins darüber/darunter, egal wie breit. Mehr geht nur mit einem zweiten Bad. Norman R14-1 (11.12.): „Ja, nach Größe bis 8“. Umgesetzt: 3 m = 4 Zimmer, je Meter mehr +1, höchstens 8 (Werte in gaeste.json); die Wirkbereich-Anzeige sagt es dazu | ✅ 11.12. |

## C Größere Wünsche (Entscheidung Norman)

| Nr. | Wunsch | Stand | Status |
|---|---|---|---|
| T-109 | Tastenbelegung in den Optionen änderbar | Optionen → Reiter „Tasten“: auf die Taste klicken, neue drücken (Esc bricht ab); ist sie vergeben, tauschen beide. „Alle zurücksetzen“. Esc bleibt fest. Gespeichert in tasten.cfg | ✅ 11.12. |
| T-115 | Kredit kostet Zinsen: je mehr Kredit, desto höher; schwankt etwas. Besser: Angebote verschiedener Banken; mit mehr Sternen/Ruf bessere Konditionen, über Forschung weiter verbessern | Festgehalten in Ideensammlung und Designreferenz (Wirtschaft). Zahlen macht Leyla, wenn die Stufe dran ist | 🟡 festgehalten |
| T-116 | Speichern und Laden ins Optionsmenü; neuer Spielstand mit Namen; Auswahl beim Laden | Esc-Menü: „Speichern …“ (Name eingeben, vorhandene anklicken = überschreiben) und „Laden …“ (Liste, neueste oben). Hauptmenü: „Weiterspielen“ (neuester Stand) und „Laden …“. Die Knöpfe oben in der Leiste sind weg. Strg+S speichert unter dem letzten Namen (beim ersten Mal unter dem Namen des Hauses) | ✅ 11.12. |
| T-117 | F5 = Schnellspeichern; automatisch alle 12 Spielstunden, in den Optionen einstellbar | F5 = Schnellspeicher (⚡ in der Liste). Automatisch alle 12 Spielstunden (⟳), in Optionen → Spiel: aus / 6 / 12 / 24 Stunden | ✅ 11.12. |
| T-118 | Spielmodus beim Start: kein eigenes Speichern/Laden, das Spiel speichert selbst (nicht „Ironman“ nennen) | Norman 11.12.: **„Fundament-Modus“** (nach je 3 weiteren Vorschlägen im selben Stil). Umgesetzt: Schalter „Fundament-Modus“ im Hauptmenü vor „Neues Spiel“. Dann eine eigene Datei je Haus (🧱), Speichern/Laden/F5 gesperrt, automatisch alle 12 Spielstunden (nie aus) und beim Verlassen; nach einer Pleite kein „Weiter mit letztem Stand“. Weiterspielen geht nur aus dem Hauptmenü | ✅ 11.12. |

### Namensvorschläge für T-118

| Leyla (Inhalt) | Emre (Form) | Felix (Technik) |
|---|---|---|
| Ehrenwort-Modus | Ein Schlüssel | Ohne Netz |
| Kein Zurück | Tintenmodus | Festgemauert |
| Hausordnung streng | Stempel drauf | Tragende Wand |
| Bauherrenehre | Unterschrift | Fundament-Modus |

Zweite Runde im Stil von „Fundament-Modus“: Leyla Grundstein-, Richtfest-, Eckstein-Modus · Emre Beton-, Granit-, Stahlträger-Modus · Felix Tragwerk-, Bodenplatte-, Pfeiler-Modus. **Entscheidung Norman 11.12.: Fundament-Modus.**

## D Klare Wünsche (werden umgesetzt)

| Nr. | Wunsch | Umsetzung | Status |
|---|---|---|---|
| T-108 | Tasten: 1–3 Tempo bleiben, **^** = Pause, **Q** = Ansichten (statt T), **E** = Baumenü | Umgestellt; alle Hilfetexte nennen die Taste aus der Belegung (folgt später einer Umbelegung) | ✅ 11.12. |
| T-110 | Ohne Werkzeug: linke Maustaste halten und ziehen = Karte bewegen | Ab 6 Pixel Bewegung wird gezogen statt angeklickt; ein kurzer Klick wählt wie bisher aus | ✅ 11.12. |
| T-111 | Rechtsklick auf das ⚠ oben: alle Warnungen verschwinden | Rechtsklick auf ⚠ blendet alle für einen Spieltag aus (wie einzeln in der Liste) | ✅ 11.12. |
| T-112 | Zu wenig Geld für den Raum: geplanter Raum und Fenster links bleiben offen, Rahmen blinkt rot | Fenster bleibt offen, Knopf und Rahmen blinken rot, Meldung „Zu wenig Geld: Es fehlen …“ | ✅ 11.12. |
| T-114 | Meldung „Rucksacktourist zieht weiter: zu teuer“ anklicken: welches Zimmer wollte er? | Meldung nennt Zimmerart, Preis und was er höchstens zahlt; Klick springt zum Zimmer | ✅ 11.12. |
| – | Animation beim Verschieben der Bauliste | Norman: passt so | ✅ |

## Abgleich mit der Foto-Checkliste (Emre)

- Neu Abschnitt 1.6 „Stufe 0.6“. Aus diesem Test ausgewertet: Lärm-Ansicht (Foto 5), Müllwagen (Foto 6), Zufriedenheit mit Ruhe/Gesundheit (Foto 6), Personal mit Porträts (Foto 7), Dienstleister mit Reinigungsfirma und Müllabfuhr (Foto 8, daraus T-106), Statik-Einsturz (Fotos 10–12, daraus T-104/105/107).
- Ältere offene Zeilen 11–20 sind in diesem Test nicht berührt.

## Fragerunde R14 (an Norman) – beantwortet 11.12.: 1 „Ja, nach Größe bis 8“, 2 „Ja, je Feld zwischen Stützen“

1. **Gemeinschaftsbad nach Größe (T-113):** Vorschlag: 3 m = 4 Zimmer, jeder Meter mehr +1 Zimmer, höchstens 8 Zimmer (bei 7 m).
2. **Decke je Feld (T-107):** Vorschlag: Farbe je Feld zwischen zwei Stützen, und bei Überlast bricht nur dieses Feld, nicht die ganze lange Decke.

---

# Zweiter Test 0.6 (11.12.2026 abends, 6 Fotos)

Fotos: `/mnt/project-files/stufe-0-6-test/fotos3/01–06.png`. Spielstand „Hotel zur wilden Heidi“ von Normans PC nachgerechnet (Felix), gegengeprüft von Leyla.

## A Fehler

| Nr. | Was Norman gesehen hat | Ursache / Lösung | Status |
|---|---|---|---|
| T-119 | Stütze zwischen „Komfort“ und „Einfach“ hilft nicht gegen die Durchbiegung | Die Stütze endete an der **sichtbaren Unterkante** der Decke, die Rechnung erwartet sie an der Deckenlinie (0,5 m höher). Jetzt rastet eine Stütze an der Unterkante ein und trägt ab dort. Alte Spielstände werden beim Laden repariert (auch Normans: 3 Stützen) | ✅ 11.12. |
| T-120 | Bauzeit zu lang, um eine Decke noch abzustützen („gamebreaking“) | R15-1: **viermal so lange Haltezeit** vor dem Bruch: knapp überlastet (100 %) 24 Spielstunden, bei 115 % 4 Std., bei 150 % 1 Std. (vorher 6 / 1 / ¼ Std.); Stahl hält etwas länger, Mauerwerk kürzer | ✅ 11.12. |
| T-121 | Reihenfolge der Bauliste geändert, trotzdem wurde Platz 3 weitergebaut; Ziehen rastet unschön und springt zurück | Die Liste zeigte die neue Reihenfolge auch, wenn das Spiel sie abgelehnt hatte. Jetzt baut sie sich immer neu auf; ▶ = wird gebaut, ⏸ = wartet. Ziehen beruhigt (kein Hin- und Herspringen) | ✅ 11.12. |
| T-122 | Geplante Leitungen stehen nicht sauber nebeneinander, je nach Bau-Reihenfolge | Jede Leitung bekommt eine feste Spur (Strom oben, Wasser darunter), egal in welcher Reihenfolge gebaut | ✅ 11.12. |
| T-123 | Wasser fehlte, obwohl eine Leitung oben im Raum lag | Kein Fehler: Die 15-m-Wasserleitung war noch im Bau (83 %). Kurz darauf fertig, daher „auf einmal da“ | ⚪ |
| T-124 | Deckenlast nach dem Einsturz trotz weniger Räume oben erhöht | Gleiche Ursache wie T-119 (Stützen trugen nicht). Nach der Reparatur 2–23 % | ✅ 11.12. |
| T-125 | Nach Rechtsklick aus dem Baumenü steht oben links noch die Belastungs-Legende | Legende nur noch in der Statik-Ansicht | ✅ 11.12. |
| T-126 | Beim Tippen des Namens bewegt sich das Spielfeld | Solange ein Textfeld aktiv ist, steht die Karte | ✅ 11.12. |

## D Klare Wünsche (werden umgesetzt)

| Nr. | Wunsch | Umsetzung | Status |
|---|---|---|---|
| T-128 | Einstellungen erst beim neuen Spiel: Schwierigkeit, Fundament-Modus (danach fest), Name | Hauptmenü „Neues Spiel …“ öffnet ein eigenes Fenster mit Schwierigkeit, Name + 🎲 und Fundament-Modus; „Los geht's“ startet | ✅ 11.12. |
| T-129 | Spielstände überschreiben, mit Hinweis | Gleicher Name → Rückfrage „… gibt es schon. Überschreiben?“ | ✅ 11.12. |
| T-130 | 3 Autosaves, als Autosave gekennzeichnet, ältester wird überschrieben, mit Datum, Uhrzeit, Hotelname | ⟳ Autosave 1–3 je Spiel, reihum; Datum/Uhrzeit in der Zeile, Hotelname als Gruppenüberschrift | ✅ 11.12. |
| T-131 | Je Spiel eine aufklappbare Gruppe beim Speichern und Laden | Je Spiel ein Ordner und eine Gruppe ▼/▶ mit Anzahl; laufendes Spiel und neuestes offen. Ältere Stände ohne Ordner unter „Ältere Spielstände“ | ✅ 11.12. |
| T-132 | Mit Leertaste zu Einsturz/drohendem Einsturz springen → Spiel pausiert, in den Optionen abschaltbar | Optionen → Spiel: „Pause beim Sprung zur Gefahr“ (an) | ✅ 11.12. |
| T-133 | Versorgung in weiter Zoomstufe schwer erkennbar → senkrechtes Oval | In der Versorgungsansicht je Raum ein Oval je Medium über die Raumhöhe, Füllstand + % darunter | ✅ 11.12. |

## C Größere Wünsche → Stufe 0.7 „Leben im Haus“ (R15-2: erst Konzept, Leyla)

| Nr. | Wunsch | Status |
|---|---|---|
| T-134 | Gäste laufen im Haus (Bad, Imbiss, später Balkon …), kommen vom Bildschirmrand, warten an der Rezeption | 🔴 Konzept |
| T-135 | Symbol für „Zimmer belegt“ (kein Text) | 🔴 Konzept |
| T-136 | Wartezeiten an Imbiss, Restaurant usw. | 🔴 Konzept |
| T-137 | Reichweite von Diensten waagerecht/senkrecht, Treppe in der Nähe verkürzt; Nähe-Wert, Ansicht „Nähe“, beim Klick auf den Dienst | 🔴 Konzept |

## Fragerunde R15 (an Norman) – beantwortet 11.12.

1. **Zu wenig Zeit zum Abstützen:** „Mehr Zeit vor dem Bruch“ → Haltezeit ×4 (T-120).
2. **Leben im Haus:** „Ja, Stufe 0.7 mit Konzept“ → Leyla schreibt das Konzept, Norman gibt frei.

## Abgleich mit der Foto-Checkliste (Emre)

- Fotos 1–5: Statik-Ansicht mit Decke je Feld (Zeile 1.6, R14-2) wirkt wie geplant; die rote Decke kam von den nicht tragenden Stützen (T-119).
- Foto 6: Versorgungsansicht – daraus T-122 und T-133; neue Fotobitte für das Oval beim nächsten Test.
