"""Funde beim Graben (Paket Welt und Untergrund, Teil H, Emre): fuenf kleine Bilder 24 x 24 in einer Reihe,
Reihenfolge wie in src/Uprise.Core/Daten/funde.json. Aufruf: python3 funde.py"""
import json
import os

from pixel import P, Leinwand, hexc, heller

GROESSE = 24
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))


def oel(cv, x):
    s = hexc('1a1a1e'); g = hexc('3a3a48')
    for i, (y0, h) in enumerate([(14, 7), (11, 10), (9, 12), (11, 10), (14, 7)]):
        cv.rect(x + 7 + i * 2, y0, 2, h, s)
    cv.rect(x + 10, 6, 4, 4, s); cv.p(x + 11, 4, s); cv.p(x + 11, 5, s)          # Tropfen
    cv.p(x + 9, 12, g); cv.p(x + 10, 11, g); cv.p(x + 12, 7, hexc('6a6a80'))      # Glanz
    cv.hline(x + 4, 21, 16, P['concrete'][1])


def artefakt(cv, x):
    gold = hexc('c8a040'); d = hexc('86601e'); h = hexc('f0d070')
    cv.rect(x + 8, 6, 8, 3, gold); cv.rect(x + 6, 9, 12, 8, gold); cv.rect(x + 9, 17, 6, 3, gold); cv.rect(x + 7, 20, 10, 2, d)
    cv.hline(x + 6, 12, 12, d); cv.p(x + 9, 14, hexc('3e5c94')); cv.p(x + 14, 14, hexc('8a2a26'))  # Edelsteine
    cv.vline(x + 7, 10, 5, h); cv.p(x + 9, 7, h)


def fossil(cv, x):
    stein = P['concrete'][2]; dunkel = P['concrete'][0]
    cv.rect(x + 3, 5, 18, 15, stein); cv.outline(x + 3, 5, 18, 15, P['concrete'][1])
    # Ammonit: Spirale aus Punkten mit wachsendem Radius, dazu Rippen nach aussen
    import math
    cx, cy = x + 12, 12.5
    for i in range(0, 260):
        w = i / 260 * 4.2 * math.pi
        r = 0.6 + w * 0.42
        cv.p(int(round(cx + r * math.cos(w))), int(round(cy + r * math.sin(w))), dunkel)
    for k in range(0, 12):
        w = 2.7 * math.pi + k * 0.13 * math.pi
        r = 0.6 + w * 0.42
        cv.p(int(round(cx + (r - 1.5) * math.cos(w))), int(round(cy + (r - 1.5) * math.sin(w))), P['concrete'][1])


def muenzen(cv, x):
    krug = hexc('9c6a2c'); d = hexc('5c3a14')
    cv.rect(x + 3, 10, 9, 11, krug); cv.rect(x + 5, 7, 5, 3, krug); cv.vline(x + 4, 11, 8, hexc('c08a40')); cv.p(x + 10, 18, d)
    gold = hexc('d0a648'); h = hexc('f0d070')
    for (a, b) in [(13, 18), (16, 19), (19, 18), (14, 15), (17, 16), (11, 6)]:
        cv.rect(x + a, b, 3, 3, gold); cv.p(x + a, b, h)


def scherben(cv, x):
    ton = hexc('b0703c'); d = hexc('7a4a24')
    for (a, b, w, hh) in [(4, 13, 6, 5), (11, 10, 7, 6), (15, 17, 5, 4), (7, 19, 5, 3)]:
        cv.rect(x + a, b, w, hh, ton); cv.hline(x + a, b, w, heller(ton, 25)); cv.p(x + a + w - 1, b + hh - 1, d)
    cv.hline(x + 11, 13, 7, d)                                                   # Muster


BILDER = {'oel': oel, 'artefakt': artefakt, 'fossil': fossil, 'muenzen': muenzen, 'scherben': scherben}


def main():
    with open(os.path.join(REPO, 'src', 'Uprise.Core', 'Daten', 'funde.json'), encoding='utf-8') as f:
        ids = [a['id'] for a in json.load(f)['arten']]
    cv = Leinwand(GROESSE * len(ids), GROESSE)
    for i, fid in enumerate(ids):
        BILDER[fid](cv, i * GROESSE)
    cv.img.save(os.path.join(REPO, 'godot', 'grafik', 'funde.png'))
    print('funde.png:', ', '.join(ids))


if __name__ == '__main__':
    main()
