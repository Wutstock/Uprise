"""Bilder der Umgebungskarte (Emre, Norman R43, 26.12.2026): alte Wanderkarte im Pixelstil.
Zeile 0: Felder 8 x 8 (je zwei Fassungen): Wiese, Wald, Berg, Wasser, Nebel. Darunter Zeichen 20 x 20:
haus, dorf, stadt, flughafen, see, berg, ruine, fahne. Reihenfolge wie godot/Darstellung/Oberflaeche/Kartenbilder.cs.
Aufruf: python3 karte.py"""
import os

from pixel import Leinwand, hexc

FELD, G = 8, 20
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
K = hexc('2a1a10')


def felder(cv):
    wiese = hexc('b9c27a'); halm = hexc('a3ae66'); wald = hexc('8fa35c'); baum = hexc('4f7040'); licht = hexc('6d8f52')
    stein = hexc('b8a684'); grat = hexc('8a7658'); schnee = hexc('f2ecdc'); see = hexc('6fa3b8'); welle = hexc('93c0cf')
    papier = hexc('e6d6ae'); faser = hexc('dcca9e')
    for v in range(2):
        x = v * FELD
        cv.rect(x, 0, 8, 8, wiese)
        for a, b in (((1, 2), (5, 6)), ((6, 1), (2, 5)))[v]:
            cv.p(x + a, b, halm); cv.p(x + a + 1, b, halm)
        x = (2 + v) * FELD
        cv.rect(x, 0, 8, 8, wald)
        for a, b in (((2, 1), (6, 4)), ((5, 1), (1, 4)))[v]:
            cv.p(x + a, b, licht); cv.hline(x + a - 1, b + 1, 3, baum); cv.hline(x + a - 1, b + 2, 3, baum)
            if b + 3 < 8: cv.p(x + a, b + 3, K)
        x = (4 + v) * FELD
        cv.rect(x, 0, 8, 8, stein)
        spitze = 3 + v
        for i in range(6):
            cv.p(x + max(0, spitze - i), 1 + i, grat); cv.p(x + min(7, spitze + i), 1 + i, grat)
            for r in range(spitze + 1, min(7, spitze + i)): cv.p(x + r, 1 + i, hexc('a08c6a'))
        cv.p(x + spitze, 1, schnee); cv.hline(x + spitze - 1, 2, 3, schnee)
        x = (6 + v) * FELD
        cv.rect(x, 0, 8, 8, see)
        cv.hline(x + 1 + 2 * v, 2 + v, 3, welle); cv.hline(x + 4 - 3 * v, 5 + v, 3, welle)
        x = (8 + v) * FELD
        cv.rect(x, 0, 8, 8, papier)
        cv.hline(x + 1 + 3 * v, 3 + 2 * v, 2, faser)


def haeuschen(cv, x, y, b, h, wand, dach):
    cv.rect(x, y, b, h, wand); cv.outline(x, y, b, h, K)
    for i in range(b // 2 + 1):
        cv.hline(x - 1 + i, y - i, b + 2 - 2 * i, dach)
        cv.p(x - 1 + i, y - i, K); cv.p(x + b - i, y - i, K)
    cv.rect(x + b // 2 - 1, y + h - 3, 2, 3, K)


def turm(cv, x, y, b, h, wand):
    cv.rect(x, y, b, h, wand); cv.outline(x, y, b, h, K)
    for j in range(y + 2, y + h - 1, 3):
        for i in range(x + 2, x + b - 1, 2): cv.p(i, j, hexc('ffe08a'))


def zeichen(cv):
    y = FELD
    rot = hexc('b8442c'); holz = hexc('c8894a'); creme = hexc('f0e4c4'); grau = hexc('8a96a4'); blau = hexc('4a8ab0')
    haeuschen(cv, 4, y + 9, 12, 9, holz, rot); cv.rect(12, y + 2, 2, 4, K)                              # haus
    x = G; haeuschen(cv, x + 2, y + 11, 7, 7, creme, rot); haeuschen(cv, x + 11, y + 9, 7, 9, creme, hexc('8a5a34'))
    x = 2 * G; turm(cv, x + 2, y + 9, 5, 10, creme); turm(cv, x + 6, y + 2, 7, 17, grau); turm(cv, x + 12, y + 7, 6, 12, holz)
    x = 3 * G                                                                                           # Flugzeug von oben
    for dx, dy, b, h in ((8, 1, 4, 17), (1, 8, 18, 3), (5, 15, 10, 2)): cv.rect(x + dx - 1, y + dy - 1, b + 2, h + 2, K)
    for dx, dy, b, h in ((8, 1, 4, 17), (1, 8, 18, 3), (5, 15, 10, 2)): cv.rect(x + dx, y + dy, b, h, creme)
    cv.rect(x + 9, y + 2, 2, 2, blau); cv.hline(x + 1, y + 10, 18, rot)
    x = 4 * G; cv.rect(x + 3, y + 8, 14, 9, blau); cv.rect(x + 1, y + 10, 18, 5, blau)                  # See mit Segel
    cv.hline(x + 3, y + 7, 14, K); cv.hline(x + 3, y + 17, 14, K); cv.vline(x + 1, y + 9, 7, K); cv.vline(x + 18, y + 9, 7, K)
    cv.vline(x + 10, y + 2, 10, K); cv.hline(x + 7, y + 12, 7, holz)
    for i in range(7): cv.hline(x + 11, y + 3 + i, i + 1, creme)
    x = 5 * G                                                                                           # Gipfel mit Kreuz
    for i in range(12):
        cv.hline(x + 10 - i * 8 // 11, y + 6 + i, 1 + 2 * (i * 8 // 11), hexc('f2ecdc') if i < 4 else grau)
        cv.p(x + 9 - i * 8 // 11, y + 6 + i, K); cv.p(x + 11 + i * 8 // 11, y + 6 + i, K)
    cv.hline(x + 1, y + 18, 19, K); cv.vline(x + 10, y + 1, 5, K); cv.hline(x + 8, y + 2, 5, K)
    x = 6 * G                                                                                           # Ruine
    for dx, h in ((2, 13), (7, 7), (12, 10)): cv.rect(x + dx, y + 18 - h, 6, h, hexc('a89c88')); cv.outline(x + dx, y + 18 - h, 6, h, K)
    cv.p(x + 4, y + 5, (0, 0, 0, 0)); cv.p(x + 5, y + 5, (0, 0, 0, 0)); cv.rect(x + 9, y + 14, 2, 4, K); cv.p(x + 5, y + 9, K)
    x = 7 * G; cv.rect(x + 5, y + 2, 2, 17, K)                                                          # Fähnchen für den Ausflug
    for i in range(9): cv.hline(x + 7, y + 2 + i, 11 - abs(4 - i) * 2, rot)
    cv.hline(x + 3, y + 18, 6, K)


if __name__ == '__main__':
    blatt = Leinwand(8 * G, FELD + G)
    felder(blatt)
    zeichen(blatt)
    pfad = os.path.join(REPO, 'godot', 'grafik', 'karte.png')
    blatt.img.save(pfad)
    print(pfad)
