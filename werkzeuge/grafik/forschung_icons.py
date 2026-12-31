"""Icons der Forschungen (T-206, Normans Test 0.9: „Forschungen sollen neben dem Text auch Icons haben“; Emre 22.12.2026):
je Forschung ein Bild 20 x 20 im gewohnten Pixelstil, in einer Reihe in der Reihenfolge von src/Uprise.Core/Daten/forschung.json.
Eine Forschung ohne eigenes Bild bekommt das Bild ihres Themas (neue Forschungen fallen so nicht auf).
Aufruf: python3 forschung_icons.py"""
import json
import os

from pixel import P, Leinwand, hexc

G = 20
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
GELB = hexc('f0c040'); WEISS = hexc('f4f0e6'); BLAU = hexc('5aa0e0'); GRUEN = hexc('6ad06a'); ROT = hexc('d05040')
DUNKEL = hexc('2a2a30'); HAUT = hexc('e0b090'); BETON = P['concrete'][2]; ERDE = hexc('7a5a3a'); FELS = hexc('8a8a90')


def linie(cv, x0, y0, x1, y1, c, dicke=1):
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    for i in range(n + 1):
        x = round(x0 + (x1 - x0) * i / n); y = round(y0 + (y1 - y0) * i / n)
        cv.rect(x, y, dicke, dicke, c)


def kreis(cv, cx, cy, r, c):
    for y in range(-r, r + 1):
        for x in range(-r, r + 1):
            if x * x + y * y <= r * r + r:
                cv.p(cx + x, cy + y, c)


def statik(cv, x):                   # Fachwerk-Dreieck
    m = P['metal'][2]
    linie(cv, x + 2, 16, x + 10, 3, m, 2); linie(cv, x + 10, 3, x + 17, 16, m, 2); cv.rect(x + 2, 16, 16, 2, m)
    linie(cv, x + 6, 16, x + 10, 9, m); linie(cv, x + 14, 16, x + 10, 9, m); cv.rect(x + 9, 2, 3, 3, ROT)


def haltestelle2(cv, x):             # Haltestellenschild H
    cv.rect(x + 9, 9, 2, 10, P['iron'][3]); kreis(cv, x + 10, 6, 5, GELB); kreis(cv, x + 10, 6, 4, hexc('2f8a4a'))
    cv.rect(x + 8, 3, 1, 6, GELB); cv.rect(x + 12, 3, 1, 6, GELB); cv.rect(x + 8, 6, 5, 1, GELB)


def mauerwerk(cv, x):                # Ziegelmauer
    b = P['brick']
    for r in range(5):
        y = 3 + r * 3; v = 0 if r % 2 == 0 else 3
        cv.rect(x + 1, y, 18, 3, hexc('c8c0b0'))
        for s in range(-1, 4):
            cv.rect(x + 2 + s * 6 + v, y, 5, 2, b[2 if (r + s) % 2 else 1])


def aufzug1(cv, x):                  # Kabine mit Pfeilen
    cv.rect(x + 3, 2, 14, 16, P['metal'][1]); cv.rect(x + 5, 4, 10, 12, hexc('d8c890')); cv.vline(x + 10, 4, 12, P['metal'][0])
    for i in range(3):
        cv.hline(x + 9 - i, 6 + i, 2 + 2 * i, GRUEN); cv.hline(x + 9 - i, 14 - i, 2 + 2 * i, ROT)


def elektrik1(cv, x):                # Stecker mit Kabel
    cv.rect(x + 5, 6, 10, 8, WEISS); cv.outline(x + 5, 6, 10, 8, hexc('a0a0a0'))
    cv.rect(x + 7, 2, 2, 4, P['metal'][2]); cv.rect(x + 11, 2, 2, 4, P['metal'][2])
    cv.rect(x + 9, 14, 2, 3, DUNKEL); linie(cv, x + 10, 17, x + 16, 18, DUNKEL)


def sanitaer1(cv, x):                # Wasserhahn mit Tropfen
    m = P['metal'][2]
    cv.rect(x + 2, 5, 10, 3, m); cv.rect(x + 10, 5, 3, 7, m); cv.rect(x + 5, 2, 4, 2, ROT); cv.vline(x + 7, 3, 2, m)
    cv.rect(x + 11, 14, 2, 3, BLAU); cv.p(x + 11, 13, BLAU); cv.rect(x + 3, 17, 14, 2, hexc('c8d8e8'))


def hauswirtschaft1(cv, x):          # Besen und Eimer
    linie(cv, x + 3, 2, x + 9, 12, P['wood'][3], 2)
    for i in range(5):
        linie(cv, x + 8 + i // 2, 12, x + 6 + i * 2, 18, GELB)
    cv.rect(x + 12, 11, 6, 7, BLAU); cv.hline(x + 11, 11, 8, P['metal'][2]); cv.hline(x + 13, 12, 4, hexc('9cd0f0'))


def messtechnik1(cv, x):             # Messuhr
    kreis(cv, x + 10, 10, 8, P['metal'][1]); kreis(cv, x + 10, 10, 7, WEISS)
    for a, b in [(5, 10), (6, 6), (10, 4), (14, 6), (15, 10)]:
        cv.p(x + a, b, DUNKEL)
    linie(cv, x + 10, 11, x + 14, 6, ROT); cv.rect(x + 9, 10, 2, 2, DUNKEL)


def buchhaltung1(cv, x):             # Buch mit Euro
    cv.rect(x + 3, 3, 14, 15, hexc('3e5c94')); cv.rect(x + 5, 4, 11, 13, hexc('f0e8d0')); cv.vline(x + 4, 3, 15, hexc('2a3e66'))
    g = hexc('2f8a4a')
    cv.rect(x + 9, 7, 4, 1, g); cv.rect(x + 8, 8, 1, 5, g); cv.rect(x + 9, 13, 4, 1, g); cv.rect(x + 7, 9, 4, 1, g); cv.rect(x + 7, 11, 4, 1, g)


def ordnung(cv, x):                  # Klemmbrett mit Haken
    cv.rect(x + 3, 3, 14, 16, P['wood'][3]); cv.rect(x + 5, 5, 10, 12, WEISS); cv.rect(x + 7, 2, 6, 3, P['metal'][1])
    for i in range(3):
        y = 7 + i * 3
        cv.p(x + 6, y, GRUEN); cv.p(x + 7, y + 1, GRUEN); cv.p(x + 8, y, GRUEN); cv.hline(x + 10, y, 4, hexc('8a8a8a'))


def notizbuch(cv, x):                # Heft mit Stift
    cv.rect(x + 3, 3, 11, 15, hexc('c86a3a')); cv.rect(x + 5, 3, 9, 15, hexc('f0e8d0'))
    for i in range(4):
        cv.hline(x + 6, 6 + i * 3, 7, hexc('9ab0d0'))
    linie(cv, x + 17, 4, x + 10, 15, GELB, 2); cv.p(x + 10, 16, DUNKEL)


def werkzeugkiste(cv, x):            # rote Werkzeugkiste
    cv.rect(x + 2, 8, 16, 10, ROT); cv.rect(x + 2, 8, 16, 2, hexc('e07060')); cv.outline(x + 7, 4, 6, 5, DUNKEL)
    cv.rect(x + 9, 12, 2, 2, P['metal'][2]); cv.hline(x + 2, 17, 16, hexc('902a20'))


def bauleiter(cv, x):                # Bauhelm
    for i in range(7):
        cv.hline(x + 10 - i - 2, 4 + i, 2 * i + 4, GELB)
    cv.rect(x + 2, 11, 16, 2, hexc('c89820')); cv.vline(x + 10, 3, 8, hexc('ffe080'))
    cv.rect(x + 6, 13, 8, 5, HAUT); cv.p(x + 8, 15, DUNKEL); cv.p(x + 11, 15, DUNKEL)


def mehrfachstecker(cv, x):          # Steckerleiste
    cv.rect(x + 1, 8, 18, 6, WEISS); cv.outline(x + 1, 8, 18, 6, hexc('a0a0a0'))
    for i in range(3):
        cv.p(x + 4 + i * 5, 10, DUNKEL); cv.p(x + 6 + i * 5, 10, DUNKEL); cv.p(x + 5 + i * 5, 12, DUNKEL)
    cv.rect(x + 16, 9, 2, 2, ROT); linie(cv, x + 1, 14, x + 4, 18, DUNKEL)


def spararmatur(cv, x):              # Hahn mit grünem Blatt
    m = P['metal'][2]
    cv.rect(x + 2, 5, 8, 3, m); cv.rect(x + 8, 5, 3, 6, m); cv.rect(x + 9, 12, 1, 2, BLAU)
    for i in range(5):
        cv.hline(x + 12 + i // 2, 10 + i, 6 - i, GRUEN)
    linie(cv, x + 12, 16, x + 17, 10, hexc('3a8a3a'))


def laecheln(cv, x):                 # Lächeln
    kreis(cv, x + 10, 10, 8, GELB); cv.rect(x + 7, 7, 2, 2, DUNKEL); cv.rect(x + 11, 7, 2, 2, DUNKEL)
    cv.p(x + 6, 12, DUNKEL); cv.p(x + 14, 12, DUNKEL); cv.hline(x + 7, 13, 6, DUNKEL)


def gastronomie1(cv, x):             # Teller, Gabel, Messer
    kreis(cv, x + 10, 11, 6, WEISS); kreis(cv, x + 10, 11, 3, hexc('e0dcd0')); cv.rect(x + 9, 10, 3, 2, hexc('c86a3a'))
    m = P['metal'][2]
    cv.vline(x + 2, 4, 14, m); cv.hline(x + 1, 4, 3, m); cv.vline(x + 18, 4, 14, m); cv.rect(x + 17, 4, 2, 6, m)


def speisekarte(cv, x):              # Speisekarte
    cv.rect(x + 4, 2, 12, 17, hexc('7a2a2a')); cv.rect(x + 6, 4, 8, 13, hexc('f0e8d0')); cv.hline(x + 7, 6, 6, GELB)
    for i in range(3):
        cv.hline(x + 7, 9 + i * 3, 4, hexc('8a8a8a')); cv.p(x + 12, 9 + i * 3, DUNKEL)


def wohnkomfort1(cv, x):             # Sessel
    s = hexc('b04a4a'); d = hexc('803030')
    cv.rect(x + 4, 4, 12, 8, s); cv.rect(x + 2, 9, 4, 7, d); cv.rect(x + 14, 9, 4, 7, d); cv.rect(x + 5, 11, 10, 4, s)
    cv.rect(x + 3, 16, 2, 2, P['wood'][2]); cv.rect(x + 15, 16, 2, 2, P['wood'][2])


def sanitaer2(cv, x):                # Badewanne
    cv.rect(x + 2, 9, 16, 6, WEISS); cv.outline(x + 2, 9, 16, 6, hexc('a0a0a0')); cv.hline(x + 3, 10, 14, BLAU)
    cv.rect(x + 4, 15, 2, 2, P['metal'][2]); cv.rect(x + 14, 15, 2, 2, P['metal'][2]); cv.rect(x + 15, 4, 2, 5, P['metal'][2])
    for i in range(3):
        cv.p(x + 6 + i * 3, 6 - i % 2, hexc('c8e0f8'))


def wohnkomfort2(cv, x):             # Stehlampe mit Licht
    for i in range(5):
        cv.hline(x + 8 - i, 3 + i, 4 + 2 * i, hexc('f0d890'))
    cv.vline(x + 10, 8, 9, P['iron'][3]); cv.rect(x + 7, 17, 7, 2, P['iron'][3])
    for a, b in [(3, 10), (17, 10), (4, 13), (16, 13)]:
        cv.p(x + a, b, GELB)


def stahl(cv, x):                    # Stahlbarren-Stapel
    s = P['steel'] if 'steel' in P else P['metal']
    for i, (a, b) in enumerate([(2, 13), (10, 13), (6, 8)]):
        cv.rect(x + a, b, 8, 5, s[1]); cv.hline(x + a, b, 8, s[2]); cv.hline(x + a, b + 4, 8, s[0])


def hochbau1(cv, x):                 # Turm mit gekreuzten Streben
    s = P['steel'][2]
    for y in (1, 7, 13):
        linie(cv, x + 5, y, x + 14, y + 5, GELB); linie(cv, x + 14, y, x + 5, y + 5, GELB)
        cv.rect(x + 3, y + 5, 14, 1, P['metal'][2])
    cv.rect(x + 3, 0, 2, 20, s); cv.rect(x + 15, 0, 2, 20, s)


def baukran(cv, x):                  # Turmdrehkran mit Haken
    cv.rect(x + 5, 4, 3, 15, GELB); cv.rect(x + 1, 5, 18, 2, GELB); cv.rect(x + 3, 18, 7, 2, P['metal'][1])
    for y in range(8, 18, 3):
        cv.p(x + 6, y, DUNKEL)
    linie(cv, x + 6, 1, x + 16, 5, P['metal'][2]); linie(cv, x + 6, 1, x + 2, 5, P['metal'][2]); cv.rect(x + 1, 7, 3, 3, FELS)
    cv.vline(x + 15, 7, 5, P['metal'][2]); cv.rect(x + 13, 12, 5, 4, P['steel'][2])


def bagger1(cv, x):                  # Bagger
    cv.rect(x + 2, 15, 12, 3, DUNKEL); cv.rect(x + 3, 9, 9, 6, GELB); cv.rect(x + 4, 10, 3, 3, hexc('9cd0f0'))
    linie(cv, x + 11, 10, x + 15, 4, GELB, 2); linie(cv, x + 15, 4, x + 17, 11, GELB, 2); cv.rect(x + 15, 11, 4, 3, P['iron'][2])


def verbau(cv, x):                   # Spundwand im Erdreich
    cv.rect(x + 1, 6, 18, 13, ERDE)
    for i in range(4):
        cv.rect(x + 3 + i * 4, 3, 3, 15, P['metal'][1 + i % 2])
    cv.rect(x + 1, 9, 18, 2, P['wood'][3])


def bodengutachten(cv, x):           # Lupe über Schichten
    for i, c in enumerate([hexc('6a8a3a'), ERDE, hexc('c8b070'), FELS]):
        cv.rect(x + 1, 4 + i * 4, 18, 4, c)
    kreis(cv, x + 8, 8, 5, P['metal'][2]); kreis(cv, x + 8, 8, 4, hexc('cfe6ee')); linie(cv, x + 12, 12, x + 17, 17, P['wood'][2], 2)


def wasserhaltung(cv, x):            # Pumpe mit Rohr
    cv.rect(x + 1, 14, 18, 5, BLAU); cv.rect(x + 3, 6, 8, 7, P['metal'][1]); kreis(cv, x + 7, 9, 2, P['metal'][2])
    cv.rect(x + 11, 7, 6, 2, P['metal'][2]); cv.rect(x + 15, 7, 2, 8, P['metal'][2]); cv.rect(x + 5, 13, 2, 3, P['metal'][2])


def felsbohrer(cv, x):               # Bohrer im Fels
    cv.rect(x + 1, 11, 18, 8, FELS); cv.p(x + 4, 14, hexc('6a6a70')); cv.p(x + 15, 16, hexc('6a6a70'))
    cv.rect(x + 7, 1, 6, 5, ROT); cv.rect(x + 9, 6, 2, 8, P['metal'][2])
    for i in range(4):
        cv.p(x + 8 + i % 2 * 3, 7 + i * 2, P['metal'][2])
    cv.rect(x + 9, 14, 2, 2, P['metal'][2]); cv.p(x + 10, 16, P['metal'][2])


def parkservice(cv, x):              # Auto mit P
    cv.rect(x + 1, 10, 18, 5, BLAU); cv.rect(x + 5, 6, 10, 5, BLAU); cv.rect(x + 6, 7, 3, 3, hexc('cfe6ee')); cv.rect(x + 11, 7, 3, 3, hexc('cfe6ee'))
    kreis(cv, x + 5, 16, 2, DUNKEL); kreis(cv, x + 15, 16, 2, DUNKEL)
    cv.rect(x + 15, 1, 5, 5, hexc('3e5c94')); cv.vline(x + 16, 2, 3, WEISS); cv.hline(x + 16, 2, 2, WEISS); cv.hline(x + 16, 3, 2, WEISS)


def stahlbeton(cv, x):               # Betonblock mit Bewehrung
    cv.rect(x + 2, 4, 16, 14, BETON); cv.outline(x + 2, 4, 16, 14, P['concrete'][1])
    for i in range(3):
        cv.hline(x + 1, 7 + i * 4, 18, hexc('a05a30'))
    cv.p(x + 6, 6, P['concrete'][3]); cv.p(x + 13, 14, P['concrete'][3])


def werbung1(cv, x):                 # Leuchtkasten mit Schrift
    cv.rect(x + 2, 6, 16, 8, hexc('fff4c8')); cv.outline(x + 2, 6, 16, 8, hexc('6a5a40'))
    for i in range(4):
        cv.rect(x + 4 + i * 3, 9, 2, 3, hexc('3a3020'))
    cv.vline(x + 5, 14, 4, P['iron'][2]); cv.vline(x + 14, 14, 4, P['iron'][2])


def werbung2(cv, x):                 # Neonbuchstaben mit Schein
    rosa = hexc('ff5ab4'); schein = hexc('6a2a50')
    cv.rect(x + 1, 4, 18, 12, schein)
    for a, b, w, h in [(3, 6, 2, 8), (5, 6, 3, 2), (5, 9, 3, 2), (10, 6, 2, 8), (12, 6, 2, 2), (14, 6, 2, 8)]:
        cv.rect(x + a, b, w, h, rosa)
    cv.p(x + 4, 7, hexc('ffd0ec')); cv.p(x + 11, 7, hexc('ffd0ec'))


def internet1(cv, x):                # Router mit Antennen und WLAN-Boegen (R39-2)
    blau = hexc('5ab4ff'); hell = hexc('d0ecff'); gehaeuse = hexc('3a3a42')
    for r, y in [(7, 2), (5, 4), (3, 6)]:  # Boegen von aussen nach innen
        cv.hline(x + 10 - r, y, 2 * r, blau)
        cv.p(x + 9 - r, y + 1, blau); cv.p(x + 10 + r, y + 1, blau)
    cv.rect(x + 9, 8, 2, 2, hell)
    cv.vline(x + 5, 10, 4, gehaeuse); cv.vline(x + 14, 10, 4, gehaeuse)
    cv.rect(x + 3, 13, 14, 5, gehaeuse); cv.hline(x + 3, 13, 14, hexc('6a6a74'))
    for i in range(3):
        cv.p(x + 6 + 3 * i, 15, hexc('6ad86a'))


def heizung_oel(cv, x):              # Oeltropfen mit Flamme
    kreis(cv, x + 7, 12, 5, hexc('3a3026'))
    for i in range(6):
        cv.hline(x + 7 - i // 2, 3 + i, 1 + i // 2 * 2, hexc('3a3026'))
    cv.vline(x + 5, 10, 4, hexc('8a7a60'))
    kreis(cv, x + 15, 14, 3, hexc('f07a22')); cv.rect(x + 14, 8, 2, 4, hexc('f07a22')); cv.rect(x + 14, 13, 2, 3, hexc('ffe08a'))


def heizung_gas(cv, x):              # blaue Gasflamme auf dem Brenner
    b = hexc('4a9af0'); h = hexc('a8dcff')
    for i, y in enumerate((9, 6, 2, 5, 8)):
        cv.rect(x + 3 + i * 3, y, 2, 15 - y, b); cv.rect(x + 3 + i * 3, 11, 2, 4, h)
    cv.rect(x + 2, 15, 16, 3, P['iron'][3]); cv.hline(x + 2, 15, 16, P['iron'][4])


def heizung_strom(cv, x):            # Heizkoerper mit Blitz
    for i in range(4):
        cv.rect(x + 2 + i * 4, 4, 3, 13, WEISS); cv.vline(x + 4 + i * 4, 4, 13, hexc('a0a0a0'))
    cv.hline(x + 2, 6, 15, hexc('a0a0a0')); cv.hline(x + 2, 14, 15, hexc('a0a0a0'))
    for dy, dx, n in ((0, 11, 4), (1, 10, 4), (2, 9, 4), (3, 8, 7), (4, 10, 4), (5, 9, 4), (6, 9, 3), (7, 8, 2)):
        cv.hline(x + dx, 6 + dy, n, GELB)


def blitz(cv, x, y):
    for dy, dx, n in ((0, 3, 3), (1, 2, 3), (2, 1, 3), (3, 0, 6), (4, 2, 3), (5, 1, 3), (6, 1, 2), (7, 0, 2)):
        cv.hline(x + dx, y + dy, n, GELB)


def elektrik2(cv, x):                # dickes Starkstromkabel mit drei Adern und Blitz
    cv.rect(x + 1, 12, 10, 6, hexc('303840')); cv.hline(x + 1, 13, 10, hexc('5a6670'))
    for y, c in ((12, ROT), (14, hexc('c87840')), (16, BLAU)):
        cv.rect(x + 11, y, 6, 2, c); cv.hline(x + 16, y, 3, hexc('f0c080'))
    blitz(cv, x + 7, 2)


def elektrik3(cv, x):                # Trafostation: Kessel mit Rippen, Isolatoren, Blitz
    cv.rect(x + 2, 9, 16, 9, P['metal'][1]); cv.outline(x + 2, 9, 16, 9, DUNKEL)
    for dx in (4, 7, 10, 13):
        cv.rect(x + dx, 11, 2, 5, hexc('d8e0e4'))
    for dx in (4, 9, 14):
        cv.rect(x + dx, 5, 2, 4, hexc('b06a3c')); cv.p(x + dx, 4, WEISS); cv.p(x + dx + 1, 4, WEISS)
    blitz(cv, x + 7, 9)


def sanitaer3(cv, x):                # dickes Hauptrohr mit Flanschen und Tropfen
    cv.rect(x + 1, 5, 18, 8, P['metal'][2]); cv.hline(x + 1, 6, 18, hexc('d8e0e4')); cv.hline(x + 1, 11, 18, P['metal'][1])
    for dx in (5, 12):
        cv.rect(x + dx, 3, 3, 12, P['metal'][1]); cv.p(x + dx + 1, 4, WEISS); cv.p(x + dx + 1, 13, WEISS)
    cv.rect(x + 9, 16, 2, 3, BLAU); cv.p(x + 9, 15, BLAU)


THEMEN = {'bau': statik, 'versorgung': elektrik1, 'komfort': wohnkomfort1, 'betrieb': laecheln, 'wissen': notizbuch,
          'untergrund': bagger1}


def main():
    daten = json.load(open(os.path.join(REPO, 'src', 'Uprise.Core', 'Daten', 'forschung.json'), encoding='utf-8-sig'))
    projekte = daten['projekte']
    bild = Leinwand(G * len(projekte), G).img
    eigene = 0
    for i, p in enumerate(projekte):
        f = globals().get(p['id'])
        if callable(f):
            eigene += 1
        else:
            f = THEMEN.get(p.get('thema'), notizbuch)
        einzeln = Leinwand(G, G)  # eigenes Feld: nichts ragt ins Nachbar-Icon
        f(einzeln, 0)
        bild.paste(einzeln.img, (i * G, 0))
    bild.save(os.path.join(REPO, 'godot', 'grafik', 'forschung.png'))
    print('forschung.png:', len(projekte), 'Icons,', eigene, 'eigene')


if __name__ == '__main__':
    main()
