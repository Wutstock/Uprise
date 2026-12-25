"""Bauarbeiter als Pixelfiguren (Paket „Lebendige Baustelle und Klangwelt“, Norman 25.12.2026; OF-041).

Bogen godot/grafik/arbeiter.png: ARBEITER Zeilen (verschiedene Leute), je Zeile Spalte 0 Stehbild, 1–6 Laufbilder mit
Brett auf der Schulter, 7–10 Haemmern (Arm oben, halb, unten, halb). Zelle 30 x 60 px wie bei den Gaesten
(figuren.py), Fuesse unten, Blick nach rechts.
Aufruf: python3 werkzeuge/grafik/arbeiter.py   (danach im godot-Ordner: godot --headless --import)
"""
import os
import random

from PIL import Image

import figuren
from pixel import P, hexc

ARBEITER = 4
SPALTEN = 1 + figuren.LAUFBILDER + 4
ZIEL = os.path.join(os.path.dirname(__file__), "..", "..", "godot", "grafik", "arbeiter.png")


def merkmale(rng):
    m = {'klasse': 'bauarbeiter', 'haut': P['skin'][rng.choice((0, 1, 1, 2))], 'haar': rng.choice(figuren.HAARE)}
    m['hemd'] = rng.choice([hexc('3a5a8a'), hexc('5a5a5a'), hexc('7a3a2a'), hexc('3a6a4a')])
    m['hose'] = rng.choice([hexc('3a4a6a'), hexc('4a4a3a'), hexc('2a2a34')])
    m['schuh'] = hexc('5a3a22')
    m['dienst'] = 'weste'
    m['kurz'] = False
    m['krawatte'] = None
    m['frisur'] = rng.choice(['kurz', 'glatze', 'kurz'])
    m['brille'] = rng.random() < 0.15
    m['traegt'] = True
    return m


def bogen():
    bild = Image.new('RGBA', (figuren.ZELLE_B * SPALTEN, figuren.ZELLE_H * ARBEITER), (0, 0, 0, 0))
    rng = random.Random(25122026)
    for z in range(ARBEITER):
        m = merkmale(rng)
        y = z * figuren.ZELLE_H
        bild.alpha_composite(figuren.zeichne(m).img, (0, y))
        for b in range(figuren.LAUFBILDER):
            bild.alpha_composite(figuren.zeichne(m, b).img, ((1 + b) * figuren.ZELLE_B, y))
        for h in range(4):
            bild.alpha_composite(figuren.zeichne(m, None, h).img, ((1 + figuren.LAUFBILDER + h) * figuren.ZELLE_B, y))
    return bild


if __name__ == '__main__':
    bogen().save(ZIEL)
    print('Bauarbeiter geschrieben nach', os.path.abspath(ZIEL))
