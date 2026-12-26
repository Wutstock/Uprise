# Bauplan: Turmübersicht (Paket Minikarte, Teil A)

Fassung 1.0 · 26.12.2026 · gebaut von Emre (Form) und Felix (Technik), gegengeprüft von Leyla (Inhalt)
Grundlage: `docs/Emre_Form/Konzept_Minikarte_und_Karte.md`, Norman R42-2 „Beide, erst die kleine“ (26.12.2026) ✅

## 1. Was sich ändert

| Teil | Umsetzung |
|---|---|
| Aussehen | Holzrahmen wie der Rest der Oberfläche, Überschrift nennt die gewählte Ansicht |
| Größe | klein, groß (+ und −) oder zugeklappt (▴ und ▾). Das Spiel merkt sich die Wahl auf dem PC |
| Keller | Das Bild reicht bis zum tiefsten Keller, nicht nur bis zum Boden |
| Bewegen | Klick springt an die Stelle, Ziehen nimmt die Kamera mit |
| Farben | folgen der gewählten Ansicht (Versorgung, Statik, Geld und so weiter) |
| Zeichen | Warnungen und Neuigkeiten aus der Infoleiste stehen an ihrer Stelle im Turm |

## 2. Dabei mit behoben

Die Fotos haben gezeigt, dass sich oben im Bild mehreres überdeckte.

- Die obere Leiste war bei 1600 × 900 zu breit. Der Knopf „Ansicht“ ragte aus dem Bild. Sie passt jetzt ganz hinein.
- Der Knopf „Verformung“ steht im Motel jetzt in der Legende der Statik-Ansicht. Die Taste V bleibt.
- Der Warnhinweis verdeckte „PAUSE“ und die Übersicht. Er steht jetzt neben der kleinen und unter der großen Übersicht.

## 3. Bausteine

- Kern: `Oberflaeche/Turmmassstab.cs` rechnet zwischen Metern und Bildpunkten um.
- Darstellung: `Turmuebersicht.cs` (Fenster und Knöpfe), `Turmbild.cs` (Zeichnung und Maus), `Turmfarben.cs` (Farben je Ansicht), `Turmgroesse.cs` (Größe merken).
- Probefoto: `--turmgross` zeigt die große Fassung.

## 4. Prüffälle

`tests/Uprise.Core.Tests/TurmuebersichtTests.cs`: 176 Keller und Dach sind mit drauf · 177 Klick und Anzeige passen zusammen · 178 ein hoher Turm wird kleiner, statt aus dem Bild zu ragen. Dazu prüft die Eingabeprobe Größe, Ziehen, Zuklappen und die Breite der oberen Leiste.

## 5. Annahmen des Teams

- U-1 ✅ (Norman 26.12.2026 „Ja, beide so lassen“) „Verformung“ steht im Motel in der Statik-Legende statt in der oberen Leiste.
- U-2 ✅ (Norman 26.12.2026 „Ja, beide so lassen“) Die Größe der Übersicht gilt für den PC und nicht für den einzelnen Spielstand.

## 6. Noch offen

Teil B, die Karte der Umgebung (OF-078). Zuerst kommt Leylas Inhaltskonzept.
