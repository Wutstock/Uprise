"""Icons der Seitenleiste rechts (Emre, Norman 22.12.2026, Vorbild: Symbolleiste am rechten Rand wie in Strategiespielen):
acht Bilder 20 x 20 in einer Reihe. Reihenfolge wie in godot/Darstellung/Oberflaeche/Seitenleiste.cs:
oben die Rubriken der Übersicht (Bau, Forschung, Personal), darunter das Baumenü (Räume, Tragwerk, Wege, Versorgung, Werkzeuge, Außen).
Aufruf: python3 leiste.py"""
import os

from pixel import P, Leinwand, hexc

G = 20
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
GELB = hexc('f0c040'); WEISS = hexc('f4f0e6')


def bau(cv, x):                      # Baukran
    s = GELB; d = hexc('a07818')
    cv.rect(x + 5, 3, 2, 15, s); cv.rect(x + 2, 17, 8, 2, d)
    cv.rect(x + 3, 3, 15, 2, s); cv.rect(x + 1, 3, 3, 4, P['concrete'][2])
    cv.vline(x + 15, 5, 6, P['iron'][3]); cv.rect(x + 13, 11, 5, 3, P['brick'][2])


def forschung(cv, x):                # Kolben
    g = hexc('cfe6ee'); f = hexc('6ad06a')
    cv.rect(x + 8, 2, 4, 6, g); cv.rect(x + 7, 2, 6, 1, WEISS)
    for i in range(8):
        cv.rect(x + 7 - i // 2, 8 + i, 6 + i, 1, g if i < 3 else f)
    cv.hline(x + 3, 16, 14, hexc('3a8a3a')); cv.p(x + 9, 12, WEISS); cv.p(x + 11, 14, WEISS)


def personal(cv, x):                 # Person
    h = hexc('e0b090'); k = hexc('3e5c94')
    cv.rect(x + 7, 2, 6, 6, h); cv.rect(x + 7, 2, 6, 2, hexc('5a3a20'))
    cv.rect(x + 4, 9, 12, 9, k); cv.rect(x + 9, 9, 2, 4, WEISS)


def raeume(cv, x):                   # Bett unter Dach
    cv.rect(x + 2, 9, 16, 9, P['wood'][2]); cv.outline(x + 2, 9, 16, 9, P['wood_dark'][1])
    for i in range(8):
        cv.hline(x + 10 - i - 1, 2 + i, 2 * i + 2, P['brick'][2])
    cv.rect(x + 4, 13, 12, 3, WEISS); cv.rect(x + 4, 12, 4, 2, hexc('c8d8f0'))


def tragwerk(cv, x):                 # Stahlträger I
    m = P['metal'][1]; d = P['metal'][0]
    cv.rect(x + 2, 3, 16, 3, m); cv.rect(x + 2, 14, 16, 3, m); cv.rect(x + 8, 6, 4, 8, d)
    cv.hline(x + 2, 3, 16, P['metal'][2])


def wege(cv, x):                     # Treppe
    w = P['wood'][3]
    for i in range(5):
        cv.rect(x + 2 + i * 3, 15 - i * 3, 16 - i * 3, 3, w)
        cv.hline(x + 2 + i * 3, 15 - i * 3, 3, P['wood'][4])


def versorgung(cv, x):               # Blitz und Tropfen
    for i, (a, b) in enumerate([(8, 2), (7, 4), (6, 6), (5, 8), (6, 9), (7, 9), (6, 11), (5, 13), (4, 15)]):
        cv.rect(x + a, b, 3, 2, GELB)
    blau = hexc('5aa0e0')
    cv.rect(x + 13, 8, 4, 6, blau); cv.rect(x + 14, 6, 2, 2, blau); cv.rect(x + 12, 10, 6, 3, blau); cv.p(x + 13, 9, WEISS)


def werkzeuge(cv, x):                # Hammer
    for i in range(11):
        cv.rect(x + 4 + i, 16 - i, 2, 2, P['wood'][3])
    cv.rect(x + 11, 2, 7, 4, P['iron'][3]); cv.rect(x + 13, 6, 3, 3, P['iron'][2]); cv.hline(x + 11, 2, 7, P['iron'][4])


def aussen(cv, x):                   # Schild am Haus (Paket Fassade, Norman R38)
    cv.rect(x + 2, 8, 9, 10, P['brick'][2]); cv.outline(x + 2, 8, 9, 10, P['brick'][0])
    cv.hline(x + 10, 9, 3, P['iron'][2])
    cv.rect(x + 11, 3, 8, 6, hexc('ff5ab4')); cv.outline(x + 11, 3, 8, 6, hexc('ffd0ec'))
    cv.rect(x + 4, 12, 2, 3, hexc('f0d070')); cv.rect(x + 7, 12, 2, 3, hexc('f0d070'))


ICONS = [bau, forschung, personal, raeume, tragwerk, wege, versorgung, werkzeuge, aussen]


def main():
    cv = Leinwand(G * len(ICONS), G)
    for i, f in enumerate(ICONS):
        f(cv, i * G)
    cv.img.save(os.path.join(REPO, 'godot', 'grafik', 'leiste.png'))
    print('leiste.png:', len(ICONS), 'Icons')


if __name__ == '__main__':
    main()
