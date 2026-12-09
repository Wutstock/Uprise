"""Gaeste als Pixelfiguren (Bauplan 0.4, Abschnitt 11; Gaesteklassen aus gaeste.json).

Jede Figur steht in einer Zelle 30 x 60 px, Fuesse auf der unteren Kante, Blick nach rechts.
Die Darstellung spiegelt sie bei Bedarf. Etwa 1,7 m = 54 px (Massstab 32 px je Meter).
"""
import random

from pixel import P, hexc, dunkler, heller, Leinwand, figur_kontur

ZELLE_B, ZELLE_H = 30, 60
FUSS_X = 14  # Mitte zwischen den Fuessen, von links in der Zelle

HAARE = [hexc('2a1a10'), hexc('6a4020'), hexc('c09040'), hexc('1a1a1a'), hexc('8a8a86'), hexc('a04a2a')]


def figur(rng, klasse):
    cv = Leinwand(ZELLE_B, ZELLE_H)
    x, fy = 8, ZELLE_H
    haut = P['skin'][rng.choice((0, 1, 1, 2))]
    haar = rng.choice(HAARE)
    if klasse == 'rucksack':
        hemd = rng.choice([hexc('c84a3a'), hexc('d8b040'), hexc('5a8a4a'), hexc('3a9a8a'), hexc('d87a3a')])
        hose = rng.choice([hexc('4a5a3a'), hexc('3a4a6a'), hexc('6a5a3a')])
        schuh = hexc('5a3a22')
    else:
        hemd = rng.choice([hexc('3a7a9a'), hexc('2a3a5a'), hexc('6a2a3a'), hexc('d8d0c0'), hexc('4a4a52')])
        hose = rng.choice([hexc('2a2a34'), hexc('3a3a3a'), hexc('4a3a2a')])
        schuh = P['iron'][0]
    h = 52
    top = fy - h
    cv.rect(x + 1, fy - 2, 4, 2, schuh); cv.rect(x + 7, fy - 2, 5, 2, schuh)
    if klasse == 'rucksack' and rng.random() < 0.6:  # kurze Hose
        cv.rect(x + 2, fy - 12, 3, 10, haut); cv.rect(x + 7, fy - 12, 3, 10, dunkler(haut, .85))
        cv.rect(x + 2, fy - 24, 8, 12, hose); cv.vline(x + 7, fy - 22, 10, dunkler(hose))
    else:
        cv.rect(x + 2, fy - 22, 3, 20, hose); cv.rect(x + 7, fy - 22, 3, 20, dunkler(hose)); cv.rect(x + 2, fy - 24, 8, 3, hose)
    cv.hline(x + 2, fy - 25, 8, P['wood_dark'][1])
    cv.rect(x + 1, top + 12, 10, 16, hemd); cv.vline(x + 10, top + 12, 16, dunkler(hemd))
    if klasse == 'standard' and rng.random() < 0.5:  # Hemdkragen und Krawatte
        cv.p(x + 4, top + 12, P['white'][3]); cv.p(x + 7, top + 12, P['white'][3])
        cv.vline(x + 6, top + 13, 8, rng.choice([hexc('b43c34'), hexc('3e5c94')]))
    cv.rect(x - 1, top + 13, 2, 13, dunkler(hemd)); cv.rect(x - 1, top + 26, 2, 3, haut)
    cv.rect(x + 11, top + 13, 2, 9, hemd); cv.rect(x + 11, top + 22, 2, 3, haut)
    cv.rect(x + 5, top + 10, 2, 2, dunkler(haut, .85))
    cv.rect(x + 2, top + 2, 8, 7, haut); cv.hline(x + 3, top + 1, 6, haut); cv.hline(x + 3, top + 9, 6, haut)
    frisur = rng.choice(['kurz', 'lang', 'glatze', 'muetze'] if klasse == 'rucksack' else ['kurz', 'lang', 'kurz', 'glatze'])
    if frisur == 'kurz':
        cv.hline(x + 3, top, 6, haar); cv.rect(x + 2, top + 1, 8, 2, haar); cv.vline(x + 2, top + 1, 5, haar)
    elif frisur == 'lang':
        cv.hline(x + 3, top, 6, haar); cv.rect(x + 2, top + 1, 8, 2, haar); cv.rect(x + 1, top + 1, 2, 11, haar)
    elif frisur == 'muetze':
        c = rng.choice([hexc('b43c34'), hexc('3e5c94'), hexc('d8b040')])
        cv.rect(x + 2, top - 1, 8, 4, c); cv.hline(x + 2, top + 2, 8, P['white'][3]); cv.p(x + 6, top - 2, P['white'][3])
    else:
        cv.vline(x + 2, top + 3, 3, haar)
    cv.p(x + 1, top + 5, dunkler(haut, .85))
    cv.p(x + 7, top + 5, P['iron'][0]); cv.p(x + 8, top + 8, dunkler(haut, .8))
    if rng.random() < 0.25:  # Brille
        cv.hline(x + 6, top + 5, 4, P['iron'][1])
    if klasse == 'rucksack':
        rc = rng.choice([hexc('3a6a3a'), hexc('8a3a2a'), hexc('3a5a8a'), hexc('d87a3a')])
        cv.rect(x - 4, top + 12, 6, 17, rc); cv.vline(x - 4, top + 12, 17, dunkler(rc)); cv.hline(x - 4, top + 12, 6, heller(rc))
        cv.rect(x - 3, top + 22, 4, 4, dunkler(rc, .85))
        if rng.random() < 0.6:  # Isomatte
            cv.rect(x - 5, top + 9, 8, 3, rng.choice([hexc('5a9a6a'), hexc('c8a040')]))
    else:
        kc = rng.choice([hexc('8a3a2a'), hexc('3a5a7a'), hexc('2a2a2a'), hexc('6a5a3a')])
        kx = x + 11
        cv.rect(kx, top + 25, 10, 14, kc); cv.outline(kx, top + 25, 10, 14, dunkler(kc, .6))
        cv.hline(kx + 3, top + 24, 4, P['iron'][2]); cv.hline(kx + 1, top + 31, 8, dunkler(kc, .8))
    figur_kontur(cv)
    return cv


def figurenbogen(klassen, je_klasse, startzahl):
    """Alle Figuren in einem Bild: eine Zeile je Klasse, je_klasse Spalten."""
    from PIL import Image
    bogen = Image.new('RGBA', (ZELLE_B * je_klasse, ZELLE_H * len(klassen)), (0, 0, 0, 0))
    for z, k in enumerate(klassen):
        rng = random.Random(startzahl + z)
        for s in range(je_klasse):
            bogen.alpha_composite(figur(rng, k).img, (s * ZELLE_B, z * ZELLE_H))
    return bogen
