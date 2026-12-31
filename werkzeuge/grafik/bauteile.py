"""Kacheln fuer Bauteile (je Material), Geruest, Erde, Gras und Landschaft.

Alle Kacheln sind nahtlos wiederholbar; Godot legt sie mit „tile“ ueber die Bauteil-Flaeche.
Groessen: senkrecht 8 x 32 (Stuetze 0,2 m, Wand 0,25 m), waagrecht 32 x 8 (Traeger), Decke 32 x 16 (0,5 m),
Fundament 32 x 32. Farben wie die Materialfarben in materials.json und Probe OF-028.
"""
import math
import random

from PIL import Image

from pixel import P, hexc, dunkler, heller, Leinwand

MATERIAL_RAMPEN = {
    'holz': P['wood'],
    'mauerwerk': P['brick'] + [hexc('b06a4c')],
    'stahl': P['steel'] + [hexc('9ab0c4')],
    # Paket Hochbau (R45-1): dunkler und mit doppelt so vielen Nieten, damit man starke Stützen sofort erkennt
    'stahl_stark': [hexc('1e2a36'), hexc('2c3c4c'), hexc('3e5266'), hexc('56708a'), hexc('7c98b0')],
    'stahlbeton': P['concrete'] + [hexc('c0c0b8')],
}


def senkrecht(material):
    R = MATERIAL_RAMPEN[material]
    cv = Leinwand(8, 32, bg=R[2])
    if material == 'holz':
        for j in range(32):
            cv.p(0, j, R[1]); cv.p(1, j, R[3]); cv.p(6, j, R[1]); cv.p(7, j, P['wood_dark'][1])
            if j % 11 == 3: cv.p(3, j, R[1]); cv.p(4, j + 1, R[1])
        cv.p(3, 20, P['wood_dark'][2]); cv.p(4, 20, R[1])
    elif material == 'mauerwerk':
        for j in range(32):
            for i in range(8):
                fuge = j % 8 == 7 or (i == (0 if (j // 8) % 2 else 4))
                c = hexc('5a5048') if fuge else (R[2] if (i + j) % 7 else R[3])
                cv.p(i, j, c)
    elif material in ('stahl', 'stahl_stark'):
        nieten = 8 if material == 'stahl_stark' else 16
        for j in range(32):
            cv.p(0, j, R[1]); cv.p(1, j, R[3]); cv.p(6, j, R[1]); cv.p(7, j, R[0])
            cv.p(3, j, R[1]); cv.p(4, j, R[1])
            if j % nieten == nieten // 2: cv.p(2, j, P['metal'][2]); cv.p(5, j, P['metal'][2])  # Nieten
    else:
        rng = random.Random(4)
        for j in range(32):
            for i in range(8):
                cv.p(i, j, R[2] if rng.random() > .15 else rng.choice((R[1], R[3])))
            cv.p(0, j, R[1]); cv.p(7, j, R[0])
        cv.hline(0, 31, 8, R[1])
    return cv


def waagrecht(material):
    s = senkrecht(material).img.transpose(Image.Transpose.ROTATE_90)
    return s


def decke(material):
    """Von oben: Belag (2 px Dielen), tragende Platte (5 px), Zwischenboden fuer Leitungen (7 px), Verkleidung (2 px)."""
    R = MATERIAL_RAMPEN[material]
    cv = Leinwand(32, 16, bg=R[2])
    W = P['wood']
    for i in range(32):
        cv.p(i, 0, W[4] if i % 16 else W[2]); cv.p(i, 1, W[3] if i % 16 else W[1])
    for i in range(32):
        for j in range(2, 7):
            c = R[2]
            if j == 2: c = R[3]
            if j == 6: c = R[0]
            if material == 'mauerwerk' and (j == 4 or (i % 8 == (0 if j < 4 else 4))): c = hexc('5a5048')
            if material in ('stahl', 'stahl_stark') and j == 4: c = R[1]
            if material == 'stahlbeton' and (i * 7 + j * 3) % 11 == 0: c = R[1]
            if material == 'holz' and (i * 5 + j) % 13 == 0: c = R[1]
            cv.p(i, j, c)
    for i in range(32):
        for j in range(7, 14):
            cv.p(i, j, hexc('2b2622') if (i + j) % 9 else hexc('35302a'))
    for bx in (14, 15, 16, 17):  # Balken im Zwischenboden alle 1 m (Platz fuer Leitungen, Stufe 0.5)
        for j in range(7, 14):
            cv.p(bx, j, dunkler(R[2], .8) if bx in (14, 17) else R[1])
    for i in range(32):
        cv.p(i, 14, P['white'][1]); cv.p(i, 15, P['white'][0])
    return cv


def fundament(material):
    R = P['concrete'] + [hexc('c0c0b8')]
    rng = random.Random(9)
    cv = Leinwand(32, 32, bg=R[1])
    for i in range(32):
        for j in range(32):
            cv.p(i, j, R[1] if rng.random() > .2 else rng.choice((R[0], R[2])))
    for i in range(32):
        cv.p(i, 0, R[3])
    return cv


def geruest():
    """Baugeruest vor einem Raum im Bau: Rohre, Bretter, Querstrebe, rot-weisses Absperrband. 32 x 80, durchsichtig."""
    cv = Leinwand(32, 80)
    M = P['metal']; W = P['wood_light']
    for x in (2, 29):
        cv.vline(x, 0, 80, M[1]); cv.vline(x + 1, 0, 80, M[0])
    for y in (26, 52, 77):
        cv.rect(0, y, 32, 3, W[2]); cv.hline(0, y, 32, W[3]); cv.hline(0, y + 2, 32, W[0])
        for i in range(0, 32, 11):
            cv.p(i, y + 1, W[1])
    for k in range(48):
        x = 3 + (k * 26) // 48
        cv.p(x, 26 + k // 2 + 2, M[2]); cv.p(x, 26 + k // 2 + 3, M[0])
    for i in range(32):
        cv.p(i, 44, (200, 40, 30) if (i // 4) % 2 else (235, 230, 220))
    for y in (8, 34, 60):
        cv.hline(1, y, 4, M[2]); cv.hline(28, y, 4, M[2])
    return cv


def erde():
    rng = random.Random(3)
    E = [hexc('3e2c1e'), hexc('4e3926'), hexc('5c4430'), hexc('6b4f35'), hexc('7a5c40')]
    cv = Leinwand(32, 32, bg=E[3])
    for i in range(32):
        for j in range(32):
            v = rng.random()
            cv.p(i, j, E[3] if v > .3 else (E[2] if v > .1 else E[4]))
    for _ in range(5):  # Steinchen
        x, y = rng.randint(0, 30), rng.randint(0, 30)
        c = rng.choice([hexc('8a8478'), hexc('6a665e')])
        cv.p(x, y, c); cv.p(x + 1, y, heller(c, 20)); cv.p(x, y + 1, dunkler(c))
    return cv


def gras():
    """Grasnarbe 32 x 8: unten Erde, oben Halme (durchsichtig dazwischen)."""
    rng = random.Random(5)
    G = [hexc('3e5a2a'), hexc('4e6e32'), hexc('5d7a3a'), hexc('74944a')]
    cv = Leinwand(32, 8)
    for i in range(32):
        hoehe = rng.choice((2, 3, 3, 4, 5))
        for j in range(hoehe):
            cv.p(i, 7 - j, G[min(3, j)] if i % 3 else G[max(0, j - 1)])
    return cv


def landschaft(breite=512, hoehe=72):
    """Huegel und Nadelbaeume hinter dem Motel (Probe OF-028), nahtlos wiederholbar in der Breite."""
    cv = Leinwand(breite, hoehe)
    rng = random.Random(11)
    tau = 2 * math.pi
    for i in range(breite):
        hgt = int(30 + 10 * math.sin(tau * i / breite * 2) + 6 * math.sin(tau * i / breite * 7 + 1))
        for j in range(hgt):
            cv.p(i, hoehe - 1 - j, hexc('3a6670') if j < hgt - 1 else hexc('4a7a82'))
    for i in range(breite):
        hgt = int(16 + 7 * math.sin(tau * i / breite * 3 + 2))
        for j in range(hgt):
            cv.p(i, hoehe - 1 - j, hexc('2e545c'))
    for _ in range(breite // 12):
        tx = rng.randint(0, breite - 1); th = rng.randint(16, 30)
        for k in range(th):
            half = (k * 5) // th + (1 if k % 4 == 3 else 0)
            for i in range(-half, half + 1):
                cv.p((tx + i) % breite, hoehe - th + k, hexc('24464c') if i < 0 else hexc('2a5058'))
        cv.vline(tx, hoehe - 3, 3, hexc('2a2420'))
    return cv


# ---------- Stufe 0.5: Versorgung (Emre, 10.12.2026) ----------

def installationswand(material):
    """Installationswand 16 x 32 (0,5 m): zwei Wandschalen, dazwischen der leere Schacht mit Haltern; Leitungen zeichnet
    das Spiel erst, wenn sie verlegt sind (Normans Test 0.7b, T-156: „standardmaessig leer“). Alle 1 m eine Revisionsklappe."""
    R = MATERIAL_RAMPEN[material]
    schale = senkrecht(material)
    cv = Leinwand(16, 32, bg=hexc('2b2622'))
    for j in range(32):
        for i in range(4):
            cv.p(i, j, schale.get(i, j)); cv.p(12 + i, j, schale.get(4 + i, j))
        if j % 2 == 0:
            cv.p(8, j, hexc('3a332d'))                                 # leere Montageschiene
    for j in (2, 18):                                              # Schellen
        cv.hline(5, j, 7, P['metal'][1])
    cv.outline(4, 10, 8, 10, R[0])                                 # Revisionsklappe
    cv.p(10, 15, P['metal'][2])
    return cv


def zwischendecke():
    """Abgehaengte Decke 32 x 8 (0,25 m): Platten mit Fugen, oben Abhaenger."""
    cv = Leinwand(32, 8)
    for i in range(32):
        if i % 16 in (3, 12):
            cv.vline(i, 0, 5, P['metal'][0])                       # Abhaenger
        cv.p(i, 5, P['white'][2] if i % 8 else P['white'][0])
        cv.p(i, 6, P['white'][1] if i % 8 else P['white'][0])
        cv.p(i, 7, P['white'][0])
    return cv


def hausanschluss():
    """Hausanschlusskasten 20 x 28 px: Stromzaehler mit Sicherungen oben, Wasseruhr mit Haupthahn unten."""
    I = P['iron']; M = P['metal']
    cv = Leinwand(20, 28)
    cv.rect(0, 0, 20, 28, M[0]); cv.outline(0, 0, 20, 28, I[1])
    cv.hline(1, 1, 18, M[2])
    cv.rect(3, 3, 14, 10, hexc('d6d2c6')); cv.outline(3, 3, 14, 10, I[2])  # Zaehler
    cv.rect(5, 5, 10, 3, hexc('2a2a2a'))
    for i in range(5):
        cv.p(6 + 2 * i, 6, hexc('e0e0a0'))
    cv.rect(5, 10, 2, 2, hexc('d8a838')); cv.rect(9, 10, 2, 2, hexc('d8a838')); cv.rect(13, 10, 2, 2, hexc('d8a838'))
    cv.p(2, 15, hexc('f0c030')); cv.p(3, 16, hexc('f0c030')); cv.p(2, 17, hexc('f0c030'))  # Blitzzeichen
    cv.rect(5, 16, 10, 6, hexc('5a8ad0')); cv.outline(5, 16, 10, 6, I[1])                # Wasseruhr
    cv.rect(8, 18, 4, 2, hexc('d6d2c6'))
    cv.hline(7, 24, 6, hexc('c4401a')); cv.vline(9, 22, 3, I[2])                           # Haupthahn
    cv.vline(4, 25, 3, I[2]); cv.vline(15, 25, 3, I[2])
    return cv


def russ():
    """Russ nach einem Ofenfeuer 32 x 80 (ein Meter Raumbreite), halb durchsichtig, nach oben dichter."""
    rng = random.Random(56)
    img = Image.new('RGBA', (32, 80), (0, 0, 0, 0))
    for j in range(80):
        dichte = 0.55 * (1 - j / 80) ** 1.5
        for i in range(32):
            if rng.random() < dichte:
                g = rng.choice((18, 26, 34))
                img.putpixel((i, j), (g, g - 2, g - 4, rng.choice((90, 140, 190))))
    return img
