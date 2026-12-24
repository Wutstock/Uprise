# Vorschlag Bauhöhe (OF-070) – Fassung 1.0

Stand 24.12.2026 · geschrieben von Leyla (Inhalt) · technisch gegengeprüft von Felix · Auftrag Norman 24.12.2026 („passt alles so, bitte umsetzen“: nur prüfen und vorschlagen, noch nicht umbauen)

## 1. Ist das Problem noch da?

Ja. Der Bauraum ist weiterhin **60 m hoch** (`Raster.BaugelaendeHoeheMeter`). Bei 3 m je Stockwerk sind das **20 Stockwerke**, Räume darüber lehnt das Spiel ab. Stahl und Stahlbeton würden rechnerisch deutlich mehr tragen (über 40 Stockwerke).

## 2. Stört es heute?

Noch nicht. Im 3-Jahres-Lauf (Prüffall 105) baut der Testspieler bis zum 4. oder 5. Stockwerk. Die Grenze wird erst wichtig, wenn Stahl und Stahlbeton im Spiel normal erreichbar sind und Türme gezielt hoch gebaut werden.

## 3. Was eine höhere Grenze kostet

- Technik (Felix): Die Höhe steht an einer Stelle. Dazu kommen Kamera-Grenzen, Himmel und Minikarte. Das Zeichnen wurde bei 20 Stockwerken gemessen (4,6 ms je Bild, D-03). Für 50 Stockwerke müsste die Messung wiederholt werden.
- Spiel (Leyla): Höhere Türme brauchen später Wind, Aufzugszonen und Skylobbys je Abschnitt. Ohne diese Regeln wäre ein 50-Stockwerk-Turm nur „mehr vom Gleichen“.

## 4. Vorschlag

**Bauraum auf 150 m anheben (50 Stockwerke), sobald das nächste Paket mit Stahl-Hochbau kommt.** Vorher die Zeichenmessung mit 50 Stockwerken (`--zeichenmessung=50`). Bis dahin bleibt es bei 60 m, weil heute niemand an die Grenze stößt.

Alternative: sofort anheben. Das geht schnell, bringt aber im jetzigen Spiel keinen sichtbaren Nutzen.

## 5. Frage an Norman (Runde R36)

- **R36:** Bauraum auf 150 m anheben, zusammen mit dem nächsten Stahl-Hochbau-Paket? **Vorschlag: ja.** → **Norman 24.12.2026: „Ja, mit dem Stahl-Paket“ ✅**
