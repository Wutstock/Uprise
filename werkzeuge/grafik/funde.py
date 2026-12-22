"""Funde beim Graben (Paket Welt und Untergrund, Teil H, Emre; Fundliste Norman 22.12.2026): kleine Bilder 24 x 24 in einer Reihe,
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


def dinoknochen(cv, x):
    k = hexc('e4d8b8'); d = hexc('a8987a'); h = hexc('f8f0dc')
    cv.rect(x + 7, 10, 10, 4, k)                                                 # Schaft
    for (a, b) in [(3, 7), (3, 13), (17, 7), (17, 13)]:                          # Gelenkkoepfe
        cv.rect(x + a, b, 4, 4, k); cv.p(x + a, b, h)
    cv.hline(x + 7, 13, 10, d); cv.hline(x + 7, 10, 10, h)
    cv.hline(x + 3, 20, 18, P['concrete'][1])


def bronzeschwert(cv, x):
    b = hexc('b07a3a'); h = hexc('e0b070'); d = hexc('6a4418')
    for i in range(12):                                                          # Klinge schraeg
        cv.rect(x + 6 + i, 15 - i, 2, 2, b); cv.p(x + 6 + i, 15 - i, h)
    cv.rect(x + 3, 15, 6, 2, d); cv.rect(x + 5, 13, 2, 6, d)                     # Parierstange
    cv.rect(x + 2, 18, 3, 3, hexc('4a8a7a'))                                     # Patina am Knauf


def einbaum(cv, x):
    w = P['wood_dark']
    cv.rect(x + 2, 13, 20, 5, w[2]); cv.rect(x + 4, 18, 16, 2, w[1])
    cv.hline(x + 3, 13, 18, w[3]); cv.rect(x + 5, 14, 14, 2, w[0])               # ausgehoehlt
    cv.hline(x + 2, 21, 20, hexc('4a5a3a'))                                      # Moorwasser


def mammutzahn(cv, x):
    e = hexc('ece2c6'); d = hexc('b8a888')
    pts = [(3, 19), (5, 17), (7, 15), (9, 13), (11, 11), (13, 9), (15, 8), (17, 7), (19, 7), (20, 8)]
    for i, (a, b) in enumerate(pts):
        dicke = 4 - i // 3
        cv.rect(x + a, b, 2, dicke, e); cv.p(x + a, b + dicke - 1, d)
    cv.hline(x + 2, 22, 20, P['concrete'][1])


def goldnugget(cv, x):
    g = hexc('d8b040'); h = hexc('fff0a0'); d = hexc('8a6a18')
    cv.rect(x + 7, 10, 10, 8, g); cv.rect(x + 9, 8, 6, 2, g); cv.rect(x + 6, 12, 2, 4, g); cv.rect(x + 17, 13, 1, 3, g)
    cv.p(x + 9, 10, h); cv.p(x + 10, 9, h); cv.p(x + 13, 12, h); cv.hline(x + 8, 17, 8, d)
    for (a, b) in [(4, 19), (18, 20), (11, 20)]:
        cv.p(x + a, b, P['concrete'][1])                                         # Kies


def kristalldruse(cv, x):
    s = P['concrete'][1]
    cv.rect(x + 3, 9, 18, 12, s); cv.outline(x + 3, 9, 18, 12, P['concrete'][0])
    cv.rect(x + 6, 12, 12, 7, hexc('3a2a4a'))
    for (a, b, c) in [(7, 13, 'b08ad8'), (10, 12, 'd8c0f0'), (13, 14, '9a72c8'), (15, 12, 'c8a8e8'), (9, 16, 'e8dcf8')]:
        cv.rect(x + a, b, 2, 3, hexc(c)); cv.p(x + a, b, hexc('ffffff'))


def bernstein(cv, x):
    a = hexc('d8902a'); h = hexc('f8c060'); d = hexc('9a5a14')
    cv.rect(x + 6, 8, 12, 10, a); cv.rect(x + 8, 6, 8, 2, a); cv.rect(x + 8, 18, 8, 2, a)
    cv.p(x + 8, 9, h); cv.p(x + 9, 8, h); cv.hline(x + 8, 19, 8, d)
    cv.rect(x + 11, 12, 2, 3, hexc('2a1a0a')); cv.p(x + 10, 12, hexc('5a4a3a')); cv.p(x + 13, 12, hexc('5a4a3a'))  # Muecke


def blindgaenger(cv, x):
    m = hexc('5a6048'); d = hexc('3a3e2e'); h = hexc('7a8260')
    cv.rect(x + 5, 10, 12, 6, m); cv.rect(x + 3, 11, 2, 4, m); cv.rect(x + 17, 9, 3, 8, d)
    cv.rect(x + 20, 8, 2, 2, d); cv.rect(x + 20, 16, 2, 2, d)                    # Leitwerk
    cv.hline(x + 5, 10, 12, h); cv.rect(x + 9, 10, 1, 6, hexc('b0a040'))         # Ring
    cv.rect(x + 2, 3, 3, 5, hexc('c43c34')); cv.rect(x + 2, 9, 3, 2, hexc('c43c34'))  # Ausrufezeichen


def oellampe(cv, x):
    t = hexc('b8784a'); d = hexc('7a4a24'); h = hexc('d8a070')
    cv.rect(x + 5, 13, 12, 5, t); cv.rect(x + 17, 14, 4, 3, t); cv.rect(x + 3, 14, 2, 2, t)
    cv.hline(x + 5, 13, 12, h); cv.rect(x + 10, 12, 3, 1, d); cv.hline(x + 6, 17, 10, d)
    cv.rect(x + 20, 11, 2, 3, hexc('f8c040')); cv.p(x + 20, 10, hexc('fff0a0'))   # Flamme


def bierflasche(cv, x):
    g = hexc('3a7a3a'); h = hexc('6ab06a'); d = hexc('1e4a1e')
    cv.rect(x + 9, 10, 6, 11, g); cv.rect(x + 10, 6, 4, 4, g); cv.rect(x + 10, 4, 4, 2, P['metal'][1])
    cv.vline(x + 10, 11, 8, h); cv.rect(x + 9, 14, 6, 3, hexc('e8dcb8')); cv.hline(x + 9, 20, 6, d)


BILDER = {'oel': oel, 'artefakt': artefakt, 'fossil': fossil, 'muenzen': muenzen, 'scherben': scherben,
          'dinoknochen': dinoknochen, 'bronzeschwert': bronzeschwert, 'einbaum': einbaum, 'mammutzahn': mammutzahn,
          'goldnugget': goldnugget, 'kristalldruse': kristalldruse, 'bernstein': bernstein, 'blindgaenger': blindgaenger,
          'oellampe': oellampe, 'bierflasche': bierflasche}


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
