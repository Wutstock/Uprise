"""Grundwerkzeug fuer die Pixelgrafik von Uprise: Leinwand, Farbrampen, Licht.

Stil und Farben stammen aus der freigegebenen Probegrafik OF-028 (Drive: Art_konzept/Probegrafik_OF-028).
Massstab wie im Spiel: 1 m = 32 px (godot/Darstellung/Mass.cs).
"""
import math
from PIL import Image

PPM = 32            # Pixel je Meter
RAUM_H = 80         # Raumhoehe im Bild: 3 m Stockwerk minus 0,5 m Decke = 2,5 m


def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def dunkler(c, f=.72):
    return tuple(int(v * f) for v in c)


def heller(c, d=30):
    return tuple(min(255, v + d) for v in c)


# ---------- Farbrampen (dunkel -> hell), wie Probe OF-028 ----------
P = {
    'wood_dark':  [hexc(x) for x in ('2a1a12', '3d2618', '553522', '6e4630')],
    'wood':       [hexc(x) for x in ('4a2e1c', '6b4329', '8a5a36', 'a87448', 'c49262')],
    'wood_light': [hexc(x) for x in ('7a5634', '9c7147', 'b88d5c', 'd4ab78')],
    'iron':       [hexc(x) for x in ('16161a', '26262c', '3a3a42', '55555f', '7a7a86')],
    'fire':       [hexc(x) for x in ('7a1e0c', 'c4401a', 'f07a22', 'ffb43c', 'ffe08a')],
    'metal':      [hexc(x) for x in ('5a6068', '808890', 'a8b0b8')],
    'sky':        [hexc(x) for x in ('2c5a6a', '3d7484', '5a92a0', '7eb0b8', 'a8ccd0')],
    'white':      [hexc(x) for x in ('8c8a84', 'b4b0a6', 'd6d2c6', 'eeeae0')],
    'skin':       [hexc(x) for x in ('8a5a3c', 'c08860', 'e0b088')],
    'tile':       [hexc(x) for x in ('6a7a7c', '8ea0a2', 'b4c4c4', 'd6e2e0')],
    'concrete':   [hexc(x) for x in ('4a4a48', '6a6a66', '8a8a84', 'a8a8a0')],
    'brick':      [hexc(x) for x in ('5a3024', '7a4030', '8a4a34', '9c5a40')],
    'steel':      [hexc(x) for x in ('2a3a4a', '3e5468', '5a7288', '7a92a8')],
}

TAPETEN = {
    'mint':    ['4f6b5c', '678a76', '83a690', 'a2c2ac'],
    'senf':    ['7a6230', '9c8040', 'bca055', 'd6bc74'],
    'taube':   ['44566e', '5a6f8a', '7690a8', '9ab0c4'],
    'lachs':   ['7a4a44', '9c6258', 'b87e70', 'd29e8c'],
    'beige':   ['6e604c', '8c7c62', 'a89a7e', 'c4b89c'],
    'flieder': ['5c4c6a', '766488', '9480a6', 'b2a0c0'],
}
TAPETEN = {k: [hexc(c) for c in v] for k, v in TAPETEN.items()}

DECKEN = {
    'rot':    ['5c1a1a', '8a2a26', 'b43c34', 'd2604c'],
    'gruen':  ['24402c', '345c3c', '4a7a50', '6a9a68'],
    'blau':   ['1e2c4c', '2c4270', '3e5c94', '5e80b4'],
    'ocker':  ['5c4018', '86601e', 'b0842c', 'd0a648'],
    'karo':   ['4a1c1c', '8a2a26', 'c8c0b0', 'e8e0d0'],
    'braun':  ['3c2a20', '5a4030', '7a5a44', '9c7a60'],
}
DECKEN = {k: [hexc(c) for c in v] for k, v in DECKEN.items()}


class Leinwand:
    """Pixelbild mit Lichtmaske. Hintergrund durchsichtig, wenn bg None ist (fuer Figuren und Kacheln)."""

    def __init__(self, w, h, bg=None):
        self.w, self.h = w, h
        self.img = Image.new('RGBA', (w, h), (0, 0, 0, 0) if bg is None else bg + (255,))
        self.px = self.img.load()
        self.leuchtet = [[False] * h for _ in range(w)]

    def p(self, x, y, c, leuchtet=False):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = (c[0], c[1], c[2], c[3] if len(c) > 3 else 255)
            if leuchtet:
                self.leuchtet[x][y] = True

    def get(self, x, y):
        return self.px[x, y][:3]

    def alpha(self, x, y):
        return self.px[x, y][3] if 0 <= x < self.w and 0 <= y < self.h else 0

    def rect(self, x, y, w, h, c, leuchtet=False):
        for i in range(x, x + w):
            for j in range(y, y + h):
                self.p(i, j, c, leuchtet)

    def hline(self, x, y, w, c):
        for i in range(x, x + w):
            self.p(i, y, c)

    def vline(self, x, y, h, c):
        for j in range(y, y + h):
            self.p(x, j, c)

    def outline(self, x, y, w, h, c):
        self.hline(x, y, w, c); self.hline(x, y + h - 1, w, c)
        self.vline(x, y, h, c); self.vline(x + w - 1, y, h, c)

    def shade(self, x, y, f):
        if 0 <= x < self.w and 0 <= y < self.h:
            r, g, b, a = self.px[x, y]
            self.px[x, y] = (int(r * f), int(g * f), int(b * f), a)

    def tint(self, x, y, c, k):
        """Mischt Farbe c mit Anteil k in den Pixel (fuer Moos, Wasserflecken)."""
        if 0 <= x < self.w and 0 <= y < self.h:
            r, g, b, a = self.px[x, y]
            self.px[x, y] = (int(r + (c[0] - r) * k), int(g + (c[1] - g) * k), int(b + (c[2] - b) * k), a)

    def schnappschuss(self):
        return self.img.copy().load()


# ---------- Licht (Probe OF-028: gestufte Baender, warm getoent, Schatten leicht tuerkis) ----------

def licht_anwenden(cv, x0, y0, w, h, lichter, grundhelligkeit):
    for i in range(x0, x0 + w):
        for j in range(y0, y0 + h):
            if not (0 <= i < cv.w and 0 <= j < cv.h) or cv.leuchtet[i][j]:
                continue
            L = grundhelligkeit
            tint = [0.0, 0.0, 0.0]
            for (lx, ly, rad, col) in lichter:
                d = math.hypot(i - lx, (j - ly) * 1.15)
                if d < rad * 2.2:
                    k = max(0.0, 1 - d / (rad * 2.2)) ** 1.6
                    L += k * 0.85
                    for c in range(3):
                        tint[c] += k * (col[c] / 255.0 - 0.75) * 0.5
            L = min(1.15, L)
            stufen = 6
            Lq = max(0, min(stufen * 1.15, round(L * stufen))) / stufen
            r, g, b, a = cv.px[i, j]
            kuehl = max(0.0, 0.6 - Lq) * 0.35
            r = r * (Lq + tint[0] - kuehl * 0.6)
            g = g * (Lq + tint[1] * 0.9 - kuehl * 0.1)
            b = b * (Lq + tint[2] * 0.7 + kuehl * 0.5)
            cv.px[i, j] = (max(0, min(255, int(r))), max(0, min(255, int(g))), max(0, min(255, int(b))), a)


def konturen_schaerfen(cv, vorher, x0, y0, x1, y1):
    """Wandpixel direkt neben Moebeln werden dunkel (schaerfere Kanten, Probe OF-028)."""
    obj = set()
    for i in range(x0, x1):
        for j in range(y0, y1):
            if cv.px[i, j] != vorher[i, j]:
                obj.add((i, j))
    for i in range(x0, x1):
        for j in range(y0, y1):
            if (i, j) in obj:
                continue
            if any((i + a, j + b) in obj for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                r, g, b_, a_ = cv.px[i, j]
                cv.px[i, j] = (int(r * .38), int(g * .36), int(b_ * .42), a_)


def figur_kontur(cv):
    """Dunkle 1-px-Kontur um alle undurchsichtigen Pixel einer Figur (liest sich vor jeder Tapete)."""
    rand = []
    for i in range(cv.w):
        for j in range(cv.h):
            if cv.alpha(i, j) == 0 and any(cv.alpha(i + a, j + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                rand.append((i, j))
    for i, j in rand:
        cv.p(i, j, (24, 18, 16, 200))
