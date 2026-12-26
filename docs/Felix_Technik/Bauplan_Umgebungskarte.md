# Bauplan: Karte der Umgebung (Paket Minikarte, Teil B)

Fassung 1.0 · 26.12.2026 · gebaut von Felix (Kern) und Emre (Bilder, Karte), gegengeprüft von Leyla (Inhalt)
Grundlage: `docs/Leyla_Inhalt/Konzept_Umgebungskarte.md`, Norman R43 (26.12.2026)

## 1. Schritte

| Schritt | Inhalt | Stand |
|---|---|---|
| 1 | Landschaft, Nebel, Entdecken, Zoom, Speichern | ✅ gebaut |
| 2 | Orte einmal gegen Geld anbinden, sie schicken Gäste, Balance-Lauf | 🔴 |
| 3 | Nachbargrundstücke: Kauf, Abriss, weicher Boden | 🔴 |

## 2. Schritt 1 im Spiel

- Die Karte (F3) hat drei Stufen: Grundstück, Nachbarschaft, Region. Umschalten mit den Knöpfen oder dem Mausrad.
- Jedes Spiel hat seine eigene Landschaft mit Bergen, Wäldern, Seen und Straßen. Dazu 7 Orte: 2 Dörfer, 2 Ausflugsziele, 2 Städte, 1 Flughafen.
- Am Anfang sind 4 km rund ums Haus bekannt. Darin liegt immer ein Dorf.
- **Von allein:** Je 15 Gästenächte weicht der Nebel einen Kilometer.
- **Ausflug:** Klick in den Nebel, dann losschicken. Er kostet 200 € und dauert 3 Tage. Er zeigt den Weg dorthin und 3 km links und rechts davon. Es ist immer nur einer unterwegs, höchstens 10 km über den bekannten Umkreis hinaus.
- Neue Orte melden sich in der Infoleiste.

## 3. Bausteine

- Kern `src/Uprise.Core/Umgebung/`: `Landschaftserzeuger` (Gelände, Orte, Straßen aus der Startzahl), `Landschaft` (Ergebnis), `Erkundung` (Nebel, Ausflug, entdeckte Orte), Werte in `Daten/umgebung.json`.
- Spielstand: Gästenächte, erkundete Ziele, laufender Ausflug, entdeckte Orte. Die Landschaft selbst wird nicht gespeichert.
- Darstellung: `Kartenansicht` (Stufen), `Umgebungsbild` (Kartenblatt), `Umgebungstafel` (Text und Knopf), `Kartenbilder` mit `grafik/karte.png` aus `werkzeuge/grafik/karte.py`.
- Probefoto: `--umgebung=region|nachbarschaft[,Gästenächte]`.

## 4. Prüffälle (`UmgebungTests.cs`)

179 gleiche Startzahl, gleiche Landschaft · 180 vierzig Karten: alle Orte da, mit Straße ans Haus, ein nahes Dorf · 181 Nebel weicht, jeder Ort meldet sich einmal · 182 Ausflug kostet, dauert und deckt auf · 183 kein Ausflug ins Bekannte, zu weit oder ohne Geld · 184 Spielstand.

## 5. Annahmen des Teams

- K-1 🟡 Das Grundstück wächst in Schritt 3 zuerst nur nach rechts.
- K-2 🟡 Ältere Spielstände beginnen mit dem Umkreis von 4 km. Frühere Gästenächte zählen nicht nach.
- K-3 🟡 Es ist immer nur ein Ausflug unterwegs.
