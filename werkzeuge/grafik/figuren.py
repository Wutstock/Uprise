"""Gaeste und Personal als Pixelfiguren (Bauplan 0.4, Abschnitt 11; Gaesteklassen aus gaeste.json).

Jede Figur steht in einer Zelle 30 x 60 px, Fuesse auf der unteren Kante, Blick nach rechts.
Die Darstellung spiegelt sie bei Bedarf. Etwa 1,7 m = 54 px (Massstab 32 px je Meter).

Seit 11.12.2026 (Emre, Animations-Grundsatz DR 1.5, Norman 10.12.2026): je Figur ein Stehbild und
LAUFBILDER Laufbilder als Daumenkino ohne Ueberblendung. Wohin eine Figur laeuft, rechnet das Spiel.
Erst werden die Merkmale gezogen (immer in derselben Reihenfolge wie frueher, damit die Stehbilder gleich
bleiben), dann wird jedes Bild aus denselben Merkmalen gemalt. Personal (Rezeption, Imbiss, Forschung,
Hausmeister) traegt Dienstkleidung und kein Gepaeck.
"""
import random

from pixel import P, hexc, dunkler, heller, Leinwand, figur_kontur

ZELLE_B, ZELLE_H = 30, 60
FUSS_X = 14  # Mitte zwischen den Fuessen, von links in der Zelle
LAUFBILDER = 6

HAARE = [hexc('2a1a10'), hexc('6a4020'), hexc('c09040'), hexc('1a1a1a'), hexc('8a8a86'), hexc('a04a2a')]

# Dienstkleidung: Oberteil, Hose, Schuhe, Besonderheit
DIENST = {
    'rezeption': (hexc('a8382a'), hexc('2a2a34'), 'iron', 'blazer'),
    'imbiss': (hexc('ecebe4'), hexc('3a3a3a'), 'iron', 'koch'),
    'forscher': (hexc('e6e6e2'), hexc('3a4a3a'), 'iron', 'kittel'),
    'hausmeister': (hexc('3a5a8a'), hexc('3a5a8a'), 'leder', 'latz'),
    'reinigung': (hexc('3f8f8a'), hexc('2e5e5a'), 'iron', 'putz'),  # Stufe 0.6: tuerkiser Kasack, Putzwagen
}

# Laufzyklus: (Versatz nahes Bein, Versatz fernes Bein, Koerper tiefer, gehobenes Bein) je Bild
SCHRITTE = [(3, -3, 0, None), (1, -1, 1, None), (0, 0, 0, 'fern'), (-3, 3, 0, None), (-1, 1, 1, None), (0, 0, 0, 'nah')]
# Armschwung: Versatz der Hand am nahen Arm (gegengleich zum nahen Bein)
ARME = [-2, -1, 0, 2, 1, 0]
# Haltungen nach den Laufbildern (Paket Figuren und Zimmer, R41-2, Emre 26.12.2026): Spalte = 1 + LAUFBILDER + Index.
HALTUNGEN = ['sitzen', 'arbeit0', 'arbeit1', 'freuen', 'aergern']


def merkmale(rng, klasse):
    """Alle Zufallsentscheidungen einer Figur, in der Reihenfolge des alten Zeichners (Stehbilder bleiben gleich)."""
    m = {'klasse': klasse}
    m['haut'] = P['skin'][rng.choice((0, 1, 1, 2))]
    m['haar'] = rng.choice(HAARE)
    if klasse in DIENST:
        m['hemd'], m['hose'], schuh, m['dienst'] = DIENST[klasse]
        m['schuh'] = P['iron'][0] if schuh == 'iron' else hexc('5a3a22')
        m['kurz'] = False
        m['krawatte'] = None
        m['frisur'] = rng.choice(['kurz', 'lang', 'kurz', 'glatze'])
        m['brille'] = rng.random() < 0.25
        return m
    if klasse in NEUE_KLASSEN:  # Neue Gaesteklassen (R39-1, Leyla 25.12.2026): eigene Zufallsfolge, alte Figuren bleiben gleich
        return _neue_klasse(rng, m, klasse)
    if klasse == 'rucksack':
        m['hemd'] = rng.choice([hexc('c84a3a'), hexc('d8b040'), hexc('5a8a4a'), hexc('3a9a8a'), hexc('d87a3a')])
        m['hose'] = rng.choice([hexc('4a5a3a'), hexc('3a4a6a'), hexc('6a5a3a')])
        m['schuh'] = hexc('5a3a22')
    else:
        m['hemd'] = rng.choice([hexc('3a7a9a'), hexc('2a3a5a'), hexc('6a2a3a'), hexc('d8d0c0'), hexc('4a4a52')])
        m['hose'] = rng.choice([hexc('2a2a34'), hexc('3a3a3a'), hexc('4a3a2a')])
        m['schuh'] = P['iron'][0]
    m['kurz'] = klasse == 'rucksack' and rng.random() < 0.6
    m['krawatte'] = rng.choice([hexc('b43c34'), hexc('3e5c94')]) if klasse == 'standard' and rng.random() < 0.5 else None
    m['frisur'] = rng.choice(['kurz', 'lang', 'glatze', 'muetze'] if klasse == 'rucksack' else ['kurz', 'lang', 'kurz', 'glatze'])
    if m['frisur'] == 'muetze':
        m['muetze'] = rng.choice([hexc('b43c34'), hexc('3e5c94'), hexc('d8b040')])
    m['brille'] = rng.random() < 0.25
    if klasse == 'rucksack':
        m['rucksack'] = rng.choice([hexc('3a6a3a'), hexc('8a3a2a'), hexc('3a5a8a'), hexc('d87a3a')])
        m['isomatte'] = rng.choice([hexc('5a9a6a'), hexc('c8a040')]) if rng.random() < 0.6 else None
    else:
        m['koffer'] = rng.choice([hexc('8a3a2a'), hexc('3a5a7a'), hexc('2a2a2a'), hexc('6a5a3a')])
    return m


NEUE_KLASSEN = ('geschaeft', 'premium', 'vip')


def _neue_klasse(rng, m, klasse):
    """Geschaeftsreisende: dunkler Anzug, Krawatte, Aktentasche. Premium: helle, edle Kleidung, Lederkoffer.
    VIP: schwarzer Anzug, goldene Krawatte, Sonnenbrille, schwarzer Koffer mit Goldkante."""
    m['kurz'] = False
    m['frisur'] = rng.choice(['kurz', 'lang', 'kurz', 'glatze'])
    m['schuh'] = P['iron'][0]
    if klasse == 'geschaeft':
        m['hemd'] = rng.choice([hexc('2a3448'), hexc('3a3a42'), hexc('2c3a56')])
        m['hose'] = dunkler(m['hemd'], .85)
        m['krawatte'] = rng.choice([hexc('b43c34'), hexc('3e5c94'), hexc('5a7a3a')])
        m['brille'] = rng.random() < 0.35
        m['tasche'] = rng.choice([hexc('4a2e1c'), hexc('1e1e22')])
    elif klasse == 'premium':
        m['hemd'] = rng.choice([hexc('e8dcc0'), hexc('7a2436'), hexc('c8b48a'), hexc('3a5a6a')])
        m['hose'] = rng.choice([hexc('d8ccb0'), hexc('2a2a34'), hexc('5a4a3a')])
        m['krawatte'] = None
        m['brille'] = rng.random() < 0.3
        m['koffer'] = rng.choice([hexc('a8703a'), hexc('c8a070'), hexc('6a3a24')])
    else:
        m['hemd'] = hexc('18181c')
        m['hose'] = hexc('141416')
        m['krawatte'] = hexc('d8b040')
        m['brille'] = False
        m['sonnenbrille'] = True
        m['koffer'] = hexc('1a1a1e')
        m['goldkante'] = True
    return m


def _bein(cv, hx, oben, unten, versatz, farbe, breite=3):
    """Bein von der Huefte (hx, oben) bis zum Fuss (hx + versatz, unten), schraeg Zeile fuer Zeile."""
    hoehe = unten - oben
    for r in range(hoehe):
        x = hx + round(versatz * r / max(1, hoehe - 1))
        cv.hline(x, oben + r, breite, farbe)


def zeichne(m, bild=None, hammer=None, haltung=None, kontur=True):
    """Eine Figur aus ihren Merkmalen. bild=None: Stehbild (wie frueher), sonst Laufbild 0..LAUFBILDER-1.
    hammer=0..3: Bauarbeiter beim Haemmern (Arm oben, halb, unten, halb; Paket Lebendige Baustelle, 25.12.2026).
    haltung: eine aus HALTUNGEN (Sitzen am Tisch, Arbeiten mit zwei Bildern, Freuen, Aergern; 26.12.2026)."""
    if haltung is not None:
        return _haltung(m, haltung)
    cv = Leinwand(ZELLE_B, ZELLE_H)
    klasse = m['klasse']
    x, fy = 8, ZELLE_H
    haut, haar, hemd, hose, schuh = m['haut'], m['haar'], m['hemd'], m['hose'], m['schuh']
    nah, fern, tief, gehoben = SCHRITTE[bild] if bild is not None else (0, 0, 0, None)
    arm = ARME[bild] if bild is not None else 0
    h = 52
    top = fy - h + tief
    # Beine und Schuhe (gehobenes Bein endet 2 px hoeher)
    fuss_nah = fy - (2 if gehoben == 'nah' else 0)
    fuss_fern = fy - (2 if gehoben == 'fern' else 0)
    if bild is None:
        cv.rect(x + 1, fy - 2, 4, 2, schuh); cv.rect(x + 7, fy - 2, 5, 2, schuh)
        if m['kurz']:
            cv.rect(x + 2, fy - 12, 3, 10, haut); cv.rect(x + 7, fy - 12, 3, 10, dunkler(haut, .85))
            cv.rect(x + 2, fy - 24, 8, 12, hose); cv.vline(x + 7, fy - 22, 10, dunkler(hose))
        else:
            cv.rect(x + 2, fy - 22, 3, 20, hose); cv.rect(x + 7, fy - 22, 3, 20, dunkler(hose)); cv.rect(x + 2, fy - 24, 8, 3, hose)
    else:
        # fernes Bein zuerst (liegt hinten), dann das nahe
        for hx, v, fuss, farbe in ((x + 7, fern, fuss_fern, dunkler(hose)), (x + 2, nah, fuss_nah, hose)):
            if m['kurz']:
                _bein(cv, hx, fy - 22 + tief, fuss - 12, v * 0.45, farbe)
                _bein(cv, hx + round(v * 0.45), fuss - 12, fuss - 2, v * 0.55, haut if farbe == hose else dunkler(haut, .85))
            else:
                _bein(cv, hx, fy - 22 + tief, fuss - 2, v, farbe)
            sx = hx + v - 1
            cv.rect(sx, fuss - 2, 5 if hx == x + 7 else 4, 2, schuh)
        cv.rect(x + 2, fy - 24 + tief, 8, 3 if not m['kurz'] else 4, hose)
    cv.hline(x + 2, fy - 25 + tief, 8, P['wood_dark'][1])
    # Oberkoerper
    cv.rect(x + 1, top + 12, 10, 16, hemd); cv.vline(x + 10, top + 12, 16, dunkler(hemd))
    dienst = m.get('dienst')
    if dienst == 'blazer':  # helles Hemd im Ausschnitt, Namensschild
        cv.p(x + 5, top + 12, P['white'][3]); cv.p(x + 6, top + 12, P['white'][3]); cv.p(x + 6, top + 13, P['white'][3])
        cv.p(x + 8, top + 15, hexc('e0b040'))
    elif dienst == 'koch':  # Halstuch, Knoepfe, Muetze
        cv.hline(x + 3, top + 12, 6, hexc('c83a2e'))
        cv.p(x + 4, top + 16, P['white'][0]); cv.p(x + 4, top + 20, P['white'][0])
    elif dienst == 'kittel':  # gruenes Hemd unter dem Kittel, Stift
        cv.rect(x + 4, top + 12, 3, 6, hexc('4a7a4a')); cv.p(x + 8, top + 14, hexc('3a5a9a'))
        cv.rect(x + 1, top + 26, 10, 4, hemd); cv.vline(x + 10, top + 26, 4, dunkler(hemd))
    elif dienst == 'latz':  # graues Hemd, Latz mit Traegern
        cv.rect(x + 1, top + 12, 10, 6, hexc('8a8e92')); cv.vline(x + 3, top + 12, 6, hemd); cv.vline(x + 8, top + 12, 6, hemd)
        cv.p(x + 3, top + 18, hexc('e0b040')); cv.p(x + 8, top + 18, hexc('e0b040'))
    elif dienst == 'weste':  # Bauarbeiter: orange Warnweste mit zwei Reflexstreifen ueber dem Hemd
        cv.rect(x + 1, top + 14, 10, 13, hexc('f07a1a')); cv.vline(x + 10, top + 14, 13, hexc('c05a10'))
        cv.hline(x + 1, top + 19, 10, hexc('e8e8d8')); cv.hline(x + 1, top + 24, 10, hexc('e8e8d8'))
    elif dienst == 'putz':  # Kasack mit weissem V-Ausschnitt und Brusttasche
        cv.p(x + 5, top + 12, P['white'][2]); cv.p(x + 6, top + 13, P['white'][2]); cv.p(x + 7, top + 12, P['white'][2])
        cv.rect(x + 7, top + 16, 2, 2, dunkler(hemd, .8))
        cv.rect(x + 1, top + 26, 10, 3, hemd); cv.vline(x + 10, top + 26, 3, dunkler(hemd))
    elif m['krawatte'] is not None:  # Hemdkragen und Krawatte
        cv.p(x + 4, top + 12, P['white'][3]); cv.p(x + 7, top + 12, P['white'][3])
        cv.vline(x + 6, top + 13, 8, m['krawatte'])
    # Arme: der ferne haengt hinten, der nahe schwingt beim Laufen
    cv.rect(x - 1 - arm // 2, top + 13, 2, 13, dunkler(hemd)); cv.rect(x - 1 - arm // 2, top + 26, 2, 3, haut)
    if hammer is None:
        cv.rect(x + 11, top + 13, 2, 9, hemd); cv.rect(x + 11 + arm, top + 22, 2, 3, haut)
    else:  # naher Arm schwingt den Hammer: Hand oben, halb, unten (Schlag), halb
        hx, hy = [(13, 5), (16, 11), (17, 19), (16, 11)][hammer]
        for i in range(6):
            cv.rect(x + 11 + round((hx - 11) * i / 5), top + 14 + round((hy - 14) * i / 5), 2, 2, hemd)
        cv.rect(x + hx, top + hy, 2, 2, haut)
        stiel = [(0, -4), (3, -2), (4, 1), (3, -2)][hammer]
        for i in range(1, 5):
            cv.p(x + hx + round(stiel[0] * i / 4), top + hy + round(stiel[1] * i / 4), hexc('a07a4a'))
        kx, ky = x + hx + stiel[0], top + hy + stiel[1]
        cv.rect(kx - 1, ky - 1, 3, 2, P['iron'][1]); cv.hline(kx - 1, ky - 1, 3, P['iron'][2])
    # Kopf
    cv.rect(x + 5, top + 10, 2, 2, dunkler(haut, .85))
    cv.rect(x + 2, top + 2, 8, 7, haut); cv.hline(x + 3, top + 1, 6, haut); cv.hline(x + 3, top + 9, 6, haut)
    frisur = m['frisur']
    if frisur == 'kurz':
        cv.hline(x + 3, top, 6, haar); cv.rect(x + 2, top + 1, 8, 2, haar); cv.vline(x + 2, top + 1, 5, haar)
    elif frisur == 'lang':
        cv.hline(x + 3, top, 6, haar); cv.rect(x + 2, top + 1, 8, 2, haar); cv.rect(x + 1, top + 1, 2, 11, haar)
    elif frisur == 'muetze':
        c = m['muetze']
        cv.rect(x + 2, top - 1, 8, 4, c); cv.hline(x + 2, top + 2, 8, P['white'][3]); cv.p(x + 6, top - 2, P['white'][3])
    else:
        cv.vline(x + 2, top + 3, 3, haar)
    if dienst == 'koch':
        cv.rect(x + 2, top - 3, 8, 4, P['white'][3]); cv.hline(x + 2, top + 1, 8, P['white'][2])
    if dienst == 'weste':  # gelber Schutzhelm mit Schirm
        cv.rect(x + 2, top - 2, 8, 4, hexc('f0c020')); cv.hline(x + 3, top - 3, 6, hexc('f0c020'))
        cv.hline(x + 2, top + 1, 10, hexc('c89a10')); cv.p(x + 4, top - 2, hexc('fff080'))
        if m.get('traegt') and bild is not None:  # Brett ueber der Schulter beim Laufen
            cv.rect(x - 7, top + 11, 24, 2, P['wood_light'][2]); cv.hline(x - 7, top + 12, 24, hexc('8a5a30'))
    cv.p(x + 1, top + 5, dunkler(haut, .85))
    cv.p(x + 7, top + 5, P['iron'][0]); cv.p(x + 8, top + 8, dunkler(haut, .8))
    if m.get('sonnenbrille'):
        cv.rect(x + 5, top + 5, 5, 2, hexc('101012'))
    elif m['brille']:
        cv.hline(x + 6, top + 5, 4, P['iron'][1])
    # Gepaeck
    if klasse == 'rucksack':
        rc = m['rucksack']
        cv.rect(x - 4, top + 12, 6, 17, rc); cv.vline(x - 4, top + 12, 17, dunkler(rc)); cv.hline(x - 4, top + 12, 6, heller(rc))
        cv.rect(x - 3, top + 22, 4, 4, dunkler(rc, .85))
        if m['isomatte'] is not None:
            cv.rect(x - 5, top + 9, 8, 3, m['isomatte'])
    elif 'tasche' in m:  # Aktentasche, kleiner als ein Koffer
        tc = m['tasche']
        tx = x + 11 + arm
        cv.rect(tx, top + 27, 9, 7, tc); cv.outline(tx, top + 27, 9, 7, dunkler(tc, .6))
        cv.hline(tx + 3, top + 26, 3, P['iron'][2]); cv.p(tx + 4, top + 29, P['iron'][2])
    elif 'koffer' in m:
        kc = m['koffer']
        kx = x + 11 + arm
        cv.rect(kx, top + 25, 10, 14, kc); cv.outline(kx, top + 25, 10, 14, hexc('d8b040') if m.get('goldkante') else dunkler(kc, .6))
        cv.hline(kx + 3, top + 24, 4, P['iron'][2]); cv.hline(kx + 1, top + 31, 8, dunkler(kc, .8))
    if dienst == 'putz':  # Putzwagen vor der Figur: Griff, grauer Wagen, blauer Eimer, Wischmopp, zwei Raeder
        wx = x + 13
        cv.hline(x + 12 + arm, top + 23, wx + 1 - (x + 12 + arm), P['iron'][1]); cv.vline(wx, top + 23, 3, P['iron'][1])
        cv.rect(wx, fy - 13, 8, 10, P['iron'][2]); cv.vline(wx + 7, fy - 13, 10, P['iron'][1]); cv.hline(wx, fy - 9, 8, P['iron'][1])
        cv.rect(wx + 1, fy - 18, 5, 5, hexc('3a6ac0')); cv.hline(wx + 1, fy - 18, 5, hexc('7aa0e0'))
        cv.vline(wx + 6, top + 14, fy - 18 - (top + 14), hexc('a07a4a')); cv.rect(wx + 5, top + 12, 3, 2, P['white'][2])
        cv.rect(wx + 1, fy - 3, 2, 2, P['iron'][0]); cv.rect(wx + 5, fy - 3, 2, 2, P['iron'][0])
    if kontur:
        figur_kontur(cv)
    return cv


def _haltung(m, haltung):
    """Haltungen aus dem Stehbild: Beine, Arme und Gepaeck werden passend uebermalt bzw. weggelassen."""
    ohne_gepaeck = dict(m)
    for k in ('rucksack', 'koffer', 'tasche', 'isomatte'):
        ohne_gepaeck.pop(k, None)
    ohne_gepaeck['isomatte'] = None
    if 'rucksack' in m:
        ohne_gepaeck['klasse'] = 'standard' if m['klasse'] == 'rucksack' else m['klasse']
    basis = ohne_gepaeck if haltung in ('sitzen', 'arbeit0', 'arbeit1', 'freuen') else m
    if m.get('dienst') == 'putz' and haltung in ('arbeit0', 'arbeit1'):
        basis = m  # Reinigung behaelt den Putzwagen
    steh = zeichne(basis, kontur=False)
    x, fy = 8, ZELLE_H
    haut, hemd, hose, schuh = m['haut'], m['hemd'], m['hose'], m['schuh']
    top = fy - 52
    cv = Leinwand(ZELLE_B, ZELLE_H)
    if haltung == 'sitzen':
        # Oberkoerper 10 px tiefer, Oberschenkel waagrecht nach vorn, Unterschenkel senkrecht
        oben = steh.img.crop((0, 0, ZELLE_B, fy - 24))
        cv.img.paste(oben, (0, 10), oben)
        cv.rect(x + 2, fy - 14, 11, 4, hose); cv.hline(x + 2, fy - 11, 11, dunkler(hose))
        cv.rect(x + 10, fy - 11, 3, 9, dunkler(hose)); cv.rect(x + 10, fy - 2, 5, 2, schuh)
        cv.rect(x + 11, top + 23, 3, 2, haut)  # Hand auf dem Knie
    else:
        cv.img.paste(steh.img, (0, 0), steh.img)
    if haltung in ('arbeit0', 'arbeit1'):
        a = 1 if haltung == 'arbeit1' else 0
        cv.rect(x + 11, top + 12, 4, 15, (0, 0, 0, 0))  # naher Arm weg
        cv.rect(x + 11, top + 13, 2, 5, hemd)
        cv.rect(x + 11, top + 17 - a, 5, 2, hemd)            # Unterarm nach vorn, wippt
        cv.rect(x + 16, top + 16 - a, 2, 2, haut)
        werkzeug = {'koch': hexc('3a3a3a'), 'kittel': hexc('3a5a9a'), 'latz': P['iron'][2]}.get(m.get('dienst'))
        if werkzeug is not None:
            if m.get('dienst') == 'koch':  # Pfanne
                cv.rect(x + 17, top + 15 - a, 5, 2, werkzeug); cv.hline(x + 18, top + 14 - a, 3, hexc('e0a040'))
            elif m.get('dienst') == 'latz':  # Schraubenschluessel
                cv.rect(x + 17, top + 13 - a, 2, 4, werkzeug); cv.p(x + 18, top + 12 - a, werkzeug)
            else:  # Stift
                cv.vline(x + 17, top + 13 - a, 3, werkzeug)
    elif haltung == 'freuen':
        # beide Arme hoch, Herz ueber dem Kopf; das ganze Bild hopst 2 px
        cv.rect(x + 11, top + 12, 4, 15, (0, 0, 0, 0))
        cv.rect(x - 2, top + 12, 3, 18, (0, 0, 0, 0))
        cv.rect(x + 11, top + 4, 2, 10, hemd); cv.rect(x + 11, top + 2, 2, 2, haut)
        cv.rect(x - 1, top + 4, 2, 10, dunkler(hemd)); cv.rect(x - 1, top + 2, 2, 2, haut)
        rot = hexc('e04050')
        for dx, dy in [(0, 0), (2, 0), (-1, 1), (0, 1), (1, 1), (2, 1), (3, 1), (0, 2), (1, 2), (2, 2), (1, 3)]:
            cv.p(x + 15 + dx, top - 1 + dy, rot)
        gehopst = Leinwand(ZELLE_B, ZELLE_H)
        gehopst.img.paste(cv.img.crop((0, 2, ZELLE_B, ZELLE_H)), (0, 0))
        cv = gehopst
    elif haltung == 'aergern':
        # graue Grummelwolke mit Zeichen, rote Wangen
        grau = hexc('6a6a72')
        cv.rect(x + 1, top - 6, 10, 4, grau); cv.hline(x + 2, top - 7, 8, grau); cv.hline(x + 2, top - 2, 8, grau)
        for dx in (3, 6, 9):
            cv.p(x + dx, top - 4, hexc('ffd24a'))
        cv.p(x + 8, top + 6, hexc('d05040'))
    figur_kontur(cv)
    return cv


def figur(rng, klasse):
    """Stehbild wie frueher (fuer alte Aufrufer)."""
    return zeichne(merkmale(rng, klasse))


def figurenbogen(klassen, je_klasse, startzahl):
    """Alle Figuren in einem Bild: je Klasse je_klasse Zeilen (eine je Person), Spalte 0 = Stehbild,
    Spalten 1..LAUFBILDER = Laufbilder. Gleiche Startzahl je Klasse wie frueher: gleiche Personen."""
    from PIL import Image
    bogen = Image.new('RGBA', (ZELLE_B * (1 + LAUFBILDER + len(HALTUNGEN)), ZELLE_H * je_klasse * len(klassen)), (0, 0, 0, 0))
    for z, k in enumerate(klassen):
        rng = random.Random(startzahl + z)
        for s in range(je_klasse):
            m = merkmale(rng, k)
            y = (z * je_klasse + s) * ZELLE_H
            bogen.alpha_composite(zeichne(m).img, (0, y))
            for b in range(LAUFBILDER):
                bogen.alpha_composite(zeichne(m, b).img, ((1 + b) * ZELLE_B, y))
            for i, haltung in enumerate(HALTUNGEN):
                bogen.alpha_composite(zeichne(m, haltung=haltung).img, ((1 + LAUFBILDER + i) * ZELLE_B, y))
    return bogen
