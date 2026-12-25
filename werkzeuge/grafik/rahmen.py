"""Rahmen und Knöpfe des Oberflächenstils „Pixel-Holz“ (Emre, Norman 25.12.2026, OF-093; Entwurf
docs/Emre_Form/UI_Stilvorschlaege.md, Stil 3). Ein Blatt mit Feldern zu je 16 x 16 Bildpunkten, zum Schluss
verdoppelt (ein Bildpunkt = 2 Pixel). Reihenfolge und Ränder stehen in godot/Darstellung/Oberflaeche/Stilthema.cs.
Aufruf: python3 rahmen.py"""
import os

from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
F = 16
FELDER = ['seite', 'planke', 'knopf', 'knopf_drueber', 'knopf_gedrueckt', 'knopf_gesperrt', 'knopf_wichtig',
          'knopf_gefahr', 'reiter_aktiv', 'reiter', 'balken', 'griff', 'zeile_drueber', 'zu']


def h(c): return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


DUNKEL = h('3e2412'); HOLZ = [h('8a5a32'), h('7b4f2b'), h('93633a'), h('6e4626')]
PERG = h('f1e1b8'); PERG_RAND = h('d9c08d')


def rechteck(px, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            px[x, y] = c


def rahmen(px, ox, schichten, innen):
    """Schichten von außen nach innen als Farben, je ein Bildpunkt breit."""
    for i, c in enumerate(schichten):
        rechteck(px, ox + i, i, ox + F - i, F - i, c)
    n = len(schichten)
    rechteck(px, ox + n, n, ox + F - n, F - n, innen)


def holzstreifen(px, ox, y0, y1, x0=0, x1=F):
    folge = [0, 0, 0, 1, 2, 2, 2, 3]
    for y in range(y0, y1):
        rechteck(px, ox + x0, y, ox + x1, y + 1, HOLZ[folge[(y - y0) % 8]])


def knopf(px, ox, grund, hell, dunkel, gedrueckt=False):
    rechteck(px, ox, 0, ox + F, F, DUNKEL)
    rechteck(px, ox + 1, 1, ox + F - 1, F - 1, grund)
    oben, unten = (dunkel, hell) if gedrueckt else (hell, dunkel)
    rechteck(px, ox + 1, 1, ox + F - 1, 2, oben); rechteck(px, ox + 1, 1, ox + 2, F - 1, oben)
    rechteck(px, ox + 1, F - 2, ox + F - 1, F - 1, unten); rechteck(px, ox + F - 2, 1, ox + F - 1, F - 1, unten)


def zeichne():
    img = Image.new('RGBA', (F * len(FELDER), F), (0, 0, 0, 0))
    px = img.load()
    for i, name in enumerate(FELDER):
        ox = i * F
        if name == 'seite':
            rahmen(px, ox, [DUNKEL, HOLZ[2], HOLZ[2], HOLZ[3], PERG_RAND], PERG)
        elif name == 'planke':
            holzstreifen(px, ox, 0, F)
            rechteck(px, ox, F - 1, ox + F, F, DUNKEL)
        elif name == 'knopf':
            knopf(px, ox, h('e3c992'), h('fff3d2'), h('a9834f'))
        elif name == 'knopf_drueber':
            knopf(px, ox, h('f2dca8'), h('fffbe8'), h('b8935e'))
        elif name == 'knopf_gedrueckt':
            knopf(px, ox, h('cfae70'), h('f1dcaa'), h('a9834f'), gedrueckt=True)
        elif name == 'knopf_gesperrt':
            rechteck(px, ox, 0, ox + F, F, h('8f7c5e')); rechteck(px, ox + 1, 1, ox + F - 1, F - 1, h('cdbb96'))
        elif name == 'knopf_wichtig':
            knopf(px, ox, h('67a83f'), h('9ad46b'), h('3c7520'))
        elif name == 'knopf_gefahr':
            knopf(px, ox, h('c0442e'), h('e67a5f'), h('852a1b'))
        elif name == 'reiter_aktiv':
            rechteck(px, ox, 0, ox + F, F, DUNKEL); rechteck(px, ox + 1, 1, ox + F - 1, F, PERG)
        elif name == 'reiter':
            rechteck(px, ox, 0, ox + F, F, DUNKEL); rechteck(px, ox + 1, 1, ox + F - 1, F - 1, h('d9bf88'))
        elif name == 'balken':
            rechteck(px, ox, 0, ox + F, F, DUNKEL); rechteck(px, ox + 1, 1, ox + F - 1, F - 1, h('cdb88a'))
        elif name == 'griff':
            knopf(px, ox, h('e3c992'), h('fff3d2'), h('a9834f'))
        elif name == 'zeile_drueber':
            rechteck(px, ox, 0, ox + F, F, h('a9834f')); rechteck(px, ox + 1, 1, ox + F - 1, F - 1, h('e8d4a4'))
        elif name == 'zu':
            knopf(px, ox, h('c0442e'), h('e67a5f'), h('852a1b'))
            for d in range(5):
                for x, y in ((5 + d, 5 + d), (10 - d, 5 + d)):
                    rechteck(px, ox + x, y, ox + x + 1, y + 1, h('ffffff'))
    return img.resize((img.width * 2, img.height * 2), Image.NEAREST)


if __name__ == '__main__':
    ziel = os.path.join(REPO, 'godot', 'grafik', 'oberflaeche_pixelholz.png')
    zeichne().save(ziel)
    print(ziel)
