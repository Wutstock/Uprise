"""Icons der Seitenleiste rechts (Emre, Norman 22.12.2026, Vorbild: Symbolleiste am rechten Rand wie in Strategiespielen):
acht Bilder 20 x 20 in einer Reihe. Reihenfolge wie in godot/Darstellung/Oberflaeche/Seitenleiste.cs:
oben die Rubriken der Übersicht (Bau, Forschung, Personal), darunter das Baumenü (Räume, Tragwerk, Wege, Versorgung, Werkzeuge, Deko).
Norman 30.12.2026: dunkle Kontur um jedes Icon (Kontrast auf hellen Knöpfen), Werkzeuge = Hammer und Schraubenschlüssel,
Deko = Blume und Leuchtschild.
Aufruf: python3 leiste.py"""
import os

from pixel import P, Leinwand, hexc

G = 20
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
GELB = hexc('f0c040'); WEISS = hexc('f4f0e6'); KONTUR = hexc('2a1a10')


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


def werkzeuge(cv, x):                # Hammer und Schraubenschlüssel über Kreuz
    m = P['metal'][2]; d = P['metal'][1]
    for i in range(10):              # Schlüssel von rechts unten nach links oben
        cv.rect(x + 15 - i, 15 - i, 3, 2, m if i % 2 else d)
    cv.rect(x + 2, 4, 3, 5, m); cv.rect(x + 4, 2, 5, 3, m); cv.rect(x + 4, 6, 4, 3, m); cv.rect(x + 7, 4, 2, 4, m)
    for i in range(11):              # Hammerstiel
        cv.rect(x + 2 + i, 16 - i, 3, 2, P['wood'][4] if i % 2 else P['wood'][3])
    rot = hexc('c8402c')
    cv.rect(x + 11, 2, 4, 3, rot); cv.rect(x + 12, 4, 5, 3, rot); cv.rect(x + 15, 6, 3, 3, rot); cv.hline(x + 11, 2, 4, hexc('f08a70'))


def deko(cv, x):                     # Blume im Topf und Leuchtschild (Paket Fassade, Norman R38; Gruppe „Deko“ 30.12.2026)
    rot = hexc('ff5a4a'); blatt = hexc('4aa03c')
    cv.rect(x + 4, 6, 1, 7, blatt); cv.rect(x + 2, 9, 2, 2, blatt); cv.rect(x + 5, 8, 2, 2, blatt)
    cv.rect(x + 2, 2, 5, 3, rot); cv.rect(x + 3, 1, 3, 5, rot); cv.rect(x + 4, 3, 1, 1, GELB)
    cv.rect(x + 1, 13, 7, 2, hexc('d07a40')); cv.rect(x + 2, 15, 5, 3, hexc('b05c2c'))
    cv.vline(x + 13, 11, 7, P['metal'][1]); cv.vline(x + 14, 11, 7, P['metal'][0])
    cv.rect(x + 9, 4, 10, 7, hexc('ff5ab4')); cv.outline(x + 9, 4, 10, 7, hexc('ffe07a'))
    cv.hline(x + 11, 6, 6, WEISS); cv.hline(x + 11, 8, 4, WEISS)


ICONS = [bau, forschung, personal, raeume, tragwerk, wege, versorgung, werkzeuge, deko]


def kontur(bild):
    """Dunkler Rand von einem Pixel um jedes Icon, innerhalb seiner 20 x 20 Pixel."""
    alt = bild.copy(); q = alt.load(); z = bild.load()
    for y in range(bild.height):
        for x in range(bild.width):
            if q[x, y][3]:
                continue
            nachbarn = [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)]
            if any(0 <= a < bild.width and a // G == x // G and 0 <= b < bild.height and q[a, b][3] for a, b in nachbarn):
                z[x, y] = KONTUR + (255,)


def main():
    cv = Leinwand(G * len(ICONS), G)
    for i, f in enumerate(ICONS):
        f(cv, i * G)
    kontur(cv.img)
    cv.img.save(os.path.join(REPO, 'godot', 'grafik', 'leiste.png'))
    print('leiste.png:', len(ICONS), 'Icons')


if __name__ == '__main__':
    main()
