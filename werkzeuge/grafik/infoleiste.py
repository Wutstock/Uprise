"""Icons der zentralen Infoleiste oben (Emre, Norman 25.12.2026: „eigene Icons, weil andere Kategorie“):
drei Bilder 20 x 20 in einer Reihe, Reihenfolge wie godot/Darstellung/Oberflaeche/Infoleiste.cs:
0 Probleme (Warndreieck), 1 Neuigkeiten (Brief), 2 Erfolge (Pokal). Aufruf: python3 infoleiste.py"""
import os

from pixel import Leinwand, hexc

G = 20
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
KONTUR = hexc('2a1a10')


def probleme(cv, x):                 # gelbes Warndreieck mit Ausrufezeichen
    gelb = hexc('ffd24a'); hell = hexc('fff0a0')
    for i in range(14):
        b = 2 + i * 15 // 13
        cv.hline(x + 10 - b // 2, 3 + i, b, gelb)
        cv.p(x + 10 - b // 2 - 1, 3 + i, KONTUR); cv.p(x + 10 - b // 2 + b, 3 + i, KONTUR)
    cv.hline(x + 1, 17, 18, KONTUR)
    cv.hline(x + 9, 4, 2, hell)
    cv.rect(x + 9, 7, 2, 6, KONTUR); cv.rect(x + 9, 14, 2, 2, KONTUR)


def neuigkeiten(cv, x):              # heller Brief mit Klappe und blauem Siegel
    papier = hexc('f4ecd8'); schatten = hexc('c8b890'); blau = hexc('4a90d8')
    cv.rect(x + 2, 5, 16, 11, papier); cv.outline(x + 1, 4, 18, 13, KONTUR)
    for i in range(7):
        cv.p(x + 2 + i, 5 + i, schatten); cv.p(x + 17 - i, 5 + i, schatten)
    cv.hline(x + 2, 15, 16, schatten)
    cv.rect(x + 8, 10, 4, 3, blau); cv.p(x + 9, 10, hexc('a8d0ff'))


def erfolge(cv, x):                  # goldener Pokal auf Holzsockel
    gold = hexc('f0c040'); hell = hexc('fff0a0'); dunkel = hexc('a07818'); holz = hexc('7b4f2b')
    cv.rect(x + 5, 2, 10, 7, gold)
    cv.rect(x + 6, 9, 8, 2, gold); cv.rect(x + 8, 11, 4, 2, dunkel); cv.rect(x + 9, 13, 2, 1, dunkel)
    cv.vline(x + 6, 3, 5, hell)
    cv.rect(x + 2, 3, 3, 1, gold); cv.vline(x + 2, 3, 4, gold); cv.hline(x + 2, 6, 3, gold)
    cv.rect(x + 15, 3, 3, 1, gold); cv.vline(x + 17, 3, 4, gold); cv.hline(x + 15, 6, 3, gold)
    cv.rect(x + 5, 14, 10, 4, holz); cv.hline(x + 5, 14, 10, hexc('a8743e')); cv.rect(x + 8, 15, 4, 2, gold)
    cv.outline(x + 4, 1, 12, 10, KONTUR)


def main():
    bild = Leinwand(G * 3, G).img
    for i, f in enumerate([probleme, neuigkeiten, erfolge]):
        cv = Leinwand(G, G)
        f(cv, 0)
        bild.paste(cv.img, (i * G, 0))
    bild.save(os.path.join(REPO, 'godot', 'grafik', 'infoleiste.png'))
    print('infoleiste.png: 3 Icons')


if __name__ == '__main__':
    main()
