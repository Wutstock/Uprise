"""Zeichnet die ganze Spielgrafik von Uprise neu und legt sie unter godot/grafik/ ab.

Aufruf (aus dem Repo-Ordner):   python werkzeuge/grafik/grafik_zeichnen.py [--vorschau=PFAD]

- Liest Raumarten und Gaesteklassen aus src/Uprise.Core/Daten (eine Quelle fuer alle).
- Schreibt Bildbogen (PNG) und das Verzeichnis godot/grafik/grafik.json, aus dem das Spiel die Ausschnitte liest.
- Gleiche Eingabe ergibt immer die gleichen Bilder (feste Startzahlen).
Danach einmal Godot importieren lassen: siehe werkzeuge/grafik/LIESMICH.md.
"""
import json
import os
import sys

from PIL import Image

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)

import bauteile  # noqa: E402
import figuren  # noqa: E402
import funde  # noqa: E402
import forschung_icons  # noqa: E402
import leiste  # noqa: E402
from pixel import PPM, RAUM_H  # noqa: E402
import raeume  # noqa: E402
from raeume import STUFEN, einbau_bild, raum_zeichnen, wandstueck_zeichnen  # noqa: E402

REPO = os.path.normpath(os.path.join(HIER, '..', '..'))
DATEN = os.path.join(REPO, 'src', 'Uprise.Core', 'Daten')
ZIEL = os.path.join(REPO, 'godot', 'grafik')

MAX_BREITE_M = 10      # breitere Raeume: Bild fuer 10 m plus Wandstuecke
VARIANTEN = 2          # je Raumart zwei Einrichtungen; das Spiel waehlt nach Raum-Nummer
FIGUREN_JE_KLASSE = 8
# Ab welchem Zustand welche Stufe gezeigt wird (Darstellung, nicht Spielregel; OF-041: Verfall sichtbar machen).
STUFEN_AB_ZUSTAND = {'neu': 0.75, 'gebraucht': 0.4, 'verwittert': 0.0}


def lade(name):
    with open(os.path.join(DATEN, name), encoding='utf-8-sig') as f:
        return json.load(f)


def varianten_von(art):
    """Gaestezimmer haben 4 Einrichtungen (R41-2 „Zufall, ohne Wahl“, 26.12.2026), alle anderen Raeume VARIANTEN."""
    return 4 if art.startswith('zimmer_') else VARIANTEN


def raumbogen(art, min_breite, max_breite=MAX_BREITE_M):
    breiten = list(range(min_breite, max_breite + 1))
    varianten = varianten_von(art)
    betten = {}
    spalten, x = {}, 0
    for b in breiten:
        spalten[str(b)] = x
        x += b * PPM
    stueck_x = x
    bogen = Image.new('RGBA', (x + PPM, RAUM_H * varianten * len(STUFEN)), (0, 0, 0, 0))
    for v in range(varianten):
        for s, stufe in enumerate(STUFEN):
            y = (v * len(STUFEN) + s) * RAUM_H
            for b in breiten:
                raeume.LETZTES_BETT = None
                bogen.alpha_composite(raum_zeichnen(art, b, v, stufe).img, (spalten[str(b)], y))
                if stufe == STUFEN[0] and raeume.LETZTES_BETT is not None:  # Bett: Schlaf-Zzz, Koffer, zerwuehlte Decke
                    betten.setdefault(str(v), {})[str(b)] = list(raeume.LETZTES_BETT)
            bogen.alpha_composite(wandstueck_zeichnen(art, v, stufe).img, (stueck_x, y))
    datei = f'raeume/{art}.png'
    bogen.save(os.path.join(ZIEL, datei))
    eintrag = {'datei': datei, 'spaltenX': spalten, 'wandstueckX': stueck_x}
    if varianten != VARIANTEN:
        eintrag['varianten'] = varianten
    if betten:
        eintrag['betten'] = betten
    return eintrag


def raumbilder(art):
    """Bilder je Raumart: Gaestezimmer auch mit Heizkoerper statt Holzofen (Paket Heizarten, 26.12.2026)."""
    return [art, art + '_heizkoerper'] if art + '_heizkoerper' in raeume.EINRICHTUNG else [art]


def nur_zimmer():
    """Nur die Gaestezimmer neu (4 Einrichtungen, Bettlage); alle anderen Bilder bleiben gleich (26.12.2026)."""
    pfad = os.path.join(ZIEL, 'grafik.json')
    with open(pfad, encoding='utf-8') as f:
        verzeichnis = json.load(f)
    for ra in lade('raumarten.json')['raumarten']:
        if ra['id'].startswith('zimmer_'):
            for art in raumbilder(ra['id']):
                verzeichnis['raeume'][art] = raumbogen(art, ra['minBreiteM'])
    with open(pfad, 'w', encoding='utf-8') as f:
        json.dump(verzeichnis, f, ensure_ascii=False, indent=1)


def kachel(name, bild):
    img = bild.img if hasattr(bild, 'img') else bild
    datei = f'kacheln/{name}.png'
    img.save(os.path.join(ZIEL, datei))
    return datei


def figurenbogen_schreiben(klassen):
    """Gaeste und Personal mit Steh- und Laufbildern (Emre 11.12.2026, Animations-Grundsatz DR 1.5)."""
    # Neue Gaesteklassen (R39-1) hinter dem Personal: Zeilen-Startzahlen der alten Figuren bleiben gleich.
    alt = [k for k in klassen if k not in figuren.NEUE_KLASSEN]
    alle = alt + list(figuren.DIENST) + [k for k in klassen if k in figuren.NEUE_KLASSEN]
    bogen = figuren.figurenbogen(alle, FIGUREN_JE_KLASSE, 2026)
    bogen.save(os.path.join(ZIEL, 'figuren.png'))
    return {'datei': 'figuren.png', 'zelleB': figuren.ZELLE_B, 'zelleH': figuren.ZELLE_H, 'fussX': figuren.FUSS_X,
            'jeKlasse': FIGUREN_JE_KLASSE, 'laufbilder': figuren.LAUFBILDER, 'zeilen': {k: i for i, k in enumerate(alle)},
            'haltungen': {h: 1 + figuren.LAUFBILDER + i for i, h in enumerate(figuren.HALTUNGEN)}}


def nur_figuren():
    """Nur den Figurenbogen neu zeichnen und im Verzeichnis eintragen (andere Bilder bleiben Byte fuer Byte gleich)."""
    pfad = os.path.join(ZIEL, 'grafik.json')
    with open(pfad, encoding='utf-8') as f:
        verzeichnis = json.load(f)
    verzeichnis['gaeste'] = figurenbogen_schreiben([k['id'] for k in lade('gaeste.json')['klassen']])
    with open(pfad, 'w', encoding='utf-8') as f:
        json.dump(verzeichnis, f, ensure_ascii=False, indent=1)


def main():
    os.makedirs(os.path.join(ZIEL, 'raeume'), exist_ok=True)
    os.makedirs(os.path.join(ZIEL, 'kacheln'), exist_ok=True)
    raumarten = lade('raumarten.json')['raumarten']
    klassen = [k['id'] for k in lade('gaeste.json')['klassen']]

    verzeichnis = {
        'quelle': 'Erzeugt von werkzeuge/grafik/grafik_zeichnen.py (Emre, Stufe 0.4). Nicht von Hand aendern.',
        'pixelJeMeter': PPM,
        'raumHoehePx': RAUM_H,
        'varianten': VARIANTEN,
        'stufen': STUFEN,
        'stufenAbZustand': STUFEN_AB_ZUSTAND,
        'raeume': {},
        'gaeste': {},
        'bauteile': {},
    }
    for ra in raumarten:
        print('Raum', ra['id'])
        for art in raumbilder(ra['id']):
            verzeichnis['raeume'][art] = raumbogen(art, ra['minBreiteM'], ra.get('maxBreiteM', MAX_BREITE_M))

    verzeichnis['gaeste'] = figurenbogen_schreiben(klassen)

    for mat in bauteile.MATERIAL_RAMPEN:
        verzeichnis['bauteile'][mat] = material_schreiben(mat)
    verzeichnis['geruest'] = kachel('geruest', bauteile.geruest())
    verzeichnis['erde'] = kachel('erde', bauteile.erde())
    verzeichnis['gras'] = kachel('gras', bauteile.gras())
    verzeichnis['landschaft'] = kachel('landschaft', bauteile.landschaft())
    # Stufe 0.5 (Versorgung)
    verzeichnis['versorgung'] = {
        'zwischendecke': kachel('zwischendecke', bauteile.zwischendecke()),
        'hausanschluss': kachel('hausanschluss', bauteile.hausanschluss()),
        'russ': kachel('russ', bauteile.russ()),
    }

    verzeichnis['einbauten'] = einbauten_schreiben()

    with open(os.path.join(ZIEL, 'grafik.json'), 'w', encoding='utf-8') as f:
        json.dump(verzeichnis, f, ensure_ascii=False, indent=1)
    print('fertig:', ZIEL)


def material_schreiben(mat):
    return {
        'senkrecht': kachel(f'{mat}_senkrecht', bauteile.senkrecht(mat)),
        'waagrecht': kachel(f'{mat}_waagrecht', bauteile.waagrecht(mat)),
        'decke': kachel(f'{mat}_decke', bauteile.decke(mat)),
        'fundament': kachel(f'{mat}_fundament', bauteile.fundament(mat)),
        'installationswand': kachel(f'{mat}_installationswand', bauteile.installationswand(mat)),
    }


def nur_neue_materialien():
    """Nur Materialien zeichnen, die noch keine Kacheln haben (Paket Hochbau); alle anderen Bilder bleiben gleich."""
    pfad = os.path.join(ZIEL, 'grafik.json')
    with open(pfad, encoding='utf-8') as f:
        verzeichnis = json.load(f)
    for mat in bauteile.MATERIAL_RAMPEN:
        if mat not in verzeichnis['bauteile']:
            verzeichnis['bauteile'][mat] = material_schreiben(mat)
    with open(pfad, 'w', encoding='utf-8') as f:
        json.dump(verzeichnis, f, ensure_ascii=False, indent=1)


def einbauten_schreiben():
    """Technik-Einbauten je Stufe (Bauplan 0.8 Teil G): kacheln/einbau_<id>_<stufe>.png."""
    liste = {}
    for t in lade('einbauten.json')['technik']:
        for stufe in range(1, len(t.get('stufen', [])) + 2):
            liste[f"{t['id']}_{stufe}"] = kachel(f"einbau_{t['id']}_{stufe}", einbau_bild(t['id'], stufe, t.get('plaetze', 1)))
    return liste


def nur_einbauten():
    """Nur Technikraum und Einbauten neu zeichnen (andere Bilder bleiben gleich)."""
    pfad = os.path.join(ZIEL, 'grafik.json')
    with open(pfad, encoding='utf-8') as f:
        verzeichnis = json.load(f)
    for ra in lade('raumarten.json')['raumarten']:
        if ra['id'] not in verzeichnis['raeume'] or ra['id'] == 'technikraum':
            verzeichnis['raeume'][ra['id']] = raumbogen(ra['id'], ra['minBreiteM'])
    for alt in [k for k in verzeichnis['raeume'] if k.removesuffix('_heizkoerper') not in {ra['id'] for ra in lade('raumarten.json')['raumarten']}]:
        del verzeichnis['raeume'][alt]
    verzeichnis['einbauten'] = einbauten_schreiben()
    with open(pfad, 'w', encoding='utf-8') as f:
        json.dump(verzeichnis, f, ensure_ascii=False, indent=1)


def nur_neue_raeume():
    """Nur Raumarten zeichnen, die noch kein Bild haben (Stufe 0.9: Aufzug, Restaurant); alle anderen Bilder bleiben gleich."""
    pfad = os.path.join(ZIEL, 'grafik.json')
    with open(pfad, encoding='utf-8') as f:
        verzeichnis = json.load(f)
    for ra in lade('raumarten.json')['raumarten']:
        for art in raumbilder(ra['id']):
            if art not in verzeichnis['raeume']:
                verzeichnis['raeume'][art] = raumbogen(art, ra['minBreiteM'], ra.get('maxBreiteM', MAX_BREITE_M))
    with open(pfad, 'w', encoding='utf-8') as f:
        json.dump(verzeichnis, f, ensure_ascii=False, indent=1)


if __name__ == '__main__':
    # --nur-figuren: nur figuren.png neu (Emre 11.12.2026)
    # --nur-einbauten: nur Technikraum + Einbauten (Stufe 0.8)
    # --nur-neue-materialien: nur Baumaterialien ohne Kacheln (Paket Hochbau)
    # --nur-neue-raeume: nur Raumarten ohne Bild (Stufe 0.9)
    if '--nur-figuren' in sys.argv:
        nur_figuren()
    elif '--nur-einbauten' in sys.argv:
        nur_einbauten()
    elif '--nur-neue-raeume' in sys.argv:
        nur_neue_raeume()
    elif '--nur-neue-materialien' in sys.argv:
        nur_neue_materialien()
    elif '--nur-zimmer' in sys.argv:
        nur_zimmer()
    elif '--nur-funde' in sys.argv:
        funde.main()
    elif '--nur-icons' in sys.argv:
        leiste.main()
        forschung_icons.main()
    else:
        main()
        funde.main()
        leiste.main()
        forschung_icons.main()
