"""Raumbilder fuer alle Raumarten (Bauplan 0.4, Abschnitt 7.1), je Breite, Variante und Zustandsstufe.

Ein Raumbild ist so gross wie die Raumflaeche im Spiel: Breite x 32 px, 80 px hoch (Fussboden bis unter die Decke).
Die Moebel-Anordnung haengt nur von Raumart, Breite und Variante ab, nicht vom Zustand: Ein Zimmer altert also,
ohne dass die Moebel springen. Die Wand haengt nur von Raumart und Variante ab, damit ein Raum seine Tapete behaelt,
wenn er breiter gebaut wird.
"""
import random
import zlib

from PIL import ImageOps

import moebel as m
from pixel import P, PPM, RAUM_H, TAPETEN, DECKEN, Leinwand, licht_anwenden, konturen_schaerfen, hexc, heller, dunkler

STUFEN = ['neu', 'gebraucht', 'verwittert', 'kaputt']
GRUNDHELLIGKEIT = {'neu': 0.46, 'gebraucht': 0.42, 'verwittert': 0.35, 'kaputt': 0.27}
LETZTES_BETT = None  # (x, Breite, Kopf links) des zuletzt gezeichneten Betts, fuer grafik.json
RAND = 4  # Stuetzen am Raumrand verdecken etwa 3 px; Moebel bleiben davon weg


def startzahl(*teile):
    return zlib.crc32('|'.join(str(t) for t in teile).encode('utf-8'))


# ---------- Wand je Raumart ----------

def wand_waehlen(art, variante):
    rng = random.Random(startzahl('wand', art, variante))
    tap = rng.choice(list(TAPETEN))
    muster = rng.choice(['streifen', 'punkte', 'rauten', 'blumen', 'glatt'])
    if art.startswith('technik') or art == 'aufzug':
        return {'art': 'beton'}
    if art in ('tiefgarage', 'oeltank', 'trafostation'):
        return {'art': 'beton'}
    if art == 'ausstellungsraum':
        return {'art': 'tapete+holz', 'tapete': TAPETEN['beige' if variante % 2 == 0 else 'taube'], 'muster': 'glatt', 'hoehe': 20}
    if art == 'skylobby':
        return {'art': 'tapete+holz', 'tapete': TAPETEN['taube' if variante % 2 == 0 else 'mint'], 'muster': 'glatt', 'hoehe': 12}
    if art == 'vitrine':
        return {'art': 'tapete+holz', 'tapete': TAPETEN['taube' if variante % 2 == 0 else 'beige'], 'muster': 'streifen', 'hoehe': 16}
    if art in ('abstellraum', 'treppe'):
        return {'art': 'holz', 'ramp': P['wood_light'] if variante % 2 == 0 else P['wood'][1:], 'brett': 7}
    if art == 'gemeinschaftsbad':
        return {'art': 'fliesen', 'tapete': TAPETEN[rng.choice(['mint', 'taube'])], 'muster': 'glatt', 'hoehe': 44,
                'fliesen': P['tile'], 'akzent': hexc('6a8a9a') if variante == 0 else hexc('8a6a7a')}
    if art == 'imbiss':
        return {'art': 'fliesen', 'tapete': TAPETEN['senf' if variante == 0 else 'lachs'], 'muster': muster, 'hoehe': 30,
                'fliesen': P['white'], 'akzent': hexc('b43c34')}
    if art == 'restaurant':
        return {'art': 'tapete+holz', 'tapete': TAPETEN['lachs' if variante % 2 == 0 else 'taube'], 'muster': 'streifen', 'hoehe': 16}
    if art == 'planungsbuero':
        return {'art': 'tapete+holz', 'tapete': TAPETEN[rng.choice(['taube', 'beige', 'mint'])], 'muster': 'streifen', 'hoehe': 20}
    if art == 'rezeption':
        return {'art': 'tapete+holz', 'tapete': TAPETEN[rng.choice(['senf', 'beige', 'lachs'])], 'muster': muster, 'hoehe': 26}
    wahl = rng.choices(['tapete', 'holz', 'tapete+holz'], [4, 2, 4])[0]
    if wahl == 'holz':
        return {'art': 'holz', 'ramp': P['wood_light'] if rng.random() < .5 else P['wood'][1:], 'brett': 7}
    return {'art': wahl, 'tapete': TAPETEN[tap], 'muster': muster, 'hoehe': 26}


def wand_zeichnen(cv, wand, x, w, rng):
    fy = RAUM_H
    if wand['art'] == 'beton':
        m.fliesen(cv, x, 0, w, fy, P['concrete'], groesse=12)
        return
    if wand['art'] == 'holz':
        m.bretterwand(cv, x, 0, w, fy, wand['ramp'], rng, wand['brett'])
    else:
        m.tapete(cv, x, 0, w, fy, wand['tapete'], wand['muster'])
        if wand['art'] == 'tapete+holz':
            wh = wand['hoehe']
            m.bretterwand(cv, x, fy - wh, w, wh, P['wood'][1:], rng, brett=6, aeste=False)
            cv.hline(x, fy - wh - 1, w, P['wood_dark'][2]); cv.hline(x, fy - wh - 2, w, P['wood'][4])
        elif wand['art'] == 'fliesen':
            wh = wand['hoehe']
            m.fliesen(cv, x, fy - wh, w, wh, wand['fliesen'], akzent=wand['akzent'])
            cv.hline(x, fy - wh - 1, w, P['metal'][0])
    m.fussleiste(cv, x, fy, w)


def abnutzung_wand(cv, wand, x0, x1, stufe, rng):
    """Flecken, abgeloeste Tapete, Spinnweben, Moos, Loch: vor den Moebeln (sie stehen davor)."""
    if stufe == 'neu':
        return
    iw = x1 - x0
    tapete = wand['art'] != 'holz'
    n = {'gebraucht': rng.randint(1, 2), 'verwittert': rng.randint(3, 5), 'kaputt': rng.randint(4, 6)}[stufe]
    if tapete:
        m.flecken(cv, x0, 0, iw, RAUM_H - 10, rng, n)
    if tapete and (stufe != 'gebraucht' or rng.random() < 0.4):
        sp = rng.random() < .5
        m.abgeloest(cv, x0 + 1 if not sp else x1 - 2, 0, P['wood_light'], rng, sp)
    if stufe != 'gebraucht' or rng.random() < 0.5:
        sp = rng.random() < .5
        m.spinnennetz(cv, x0 if not sp else x1 - 1, 0, sp)
    if stufe in ('verwittert', 'kaputt'):
        m.moos(cv, x0, RAUM_H, iw, rng, 2 if stufe == 'verwittert' else 3)
        sp = rng.random() < .5
        m.spinnennetz(cv, x1 - 1 if not sp else x0, 0, not sp)
    if stufe == 'kaputt':
        m.loch_in_wand(cv, x0 + rng.randint(6, max(7, iw - 20)), rng.randint(14, 30), rng)


# ---------- Anordnung in einer Reihe ----------

class Raum:
    """Arbeitsstand beim Zeichnen eines Raums: Leinwand, Zufall, Spiegelung, gesammelte Lichter."""

    def __init__(self, art, breite_m, variante, stufe):
        self.art, self.breite_m, self.variante, self.stufe = art, breite_m, variante, stufe
        self.w = breite_m * PPM
        self.cv = Leinwand(self.w, RAUM_H, bg=(0, 0, 0))
        self.rng = random.Random(startzahl('raum', art, breite_m, variante))
        self.rng_zustand = random.Random(startzahl('zustand', art, breite_m, variante, stufe))
        self.spiegel = self.rng.random() < 0.5
        self.x0, self.x1 = RAND, self.w - RAND
        self.fy = RAUM_H
        self.lichter = []
        self.pos = {}

    @property
    def kaputt(self):
        return self.stufe == 'kaputt'

    def mx(self, x, w):
        return (self.x0 + self.x1) - x - w if self.spiegel else x

    def reihe(self, teile, anordnungen):
        """Teile = [(name, breite)], in einer der Anordnungen von links nach rechts, Luecken zufaellig verteilt."""
        breiten = dict(teile)
        reihenfolge = [n for n in self.rng.choice(anordnungen) if n in breiten]
        reihenfolge += [n for n, _ in teile if n not in reihenfolge]
        frei = (self.x1 - self.x0) - 4 - sum(breiten[n] for n in reihenfolge)
        luecken = [0] * (len(reihenfolge) + 1)
        for _ in range(max(0, frei)):
            luecken[self.rng.randrange(len(luecken))] += 1
        x = self.x0 + 2 + luecken[0]
        for k, n in enumerate(reihenfolge):
            self.pos[n] = x
            x += breiten[n] + luecken[k + 1]
        return reihenfolge

    def platz(self, teile):
        return (self.x1 - self.x0) - 4 - sum(w for _, w in teile)


def mit_optionen(r, pflicht, optionen):
    """Nimmt Pflichtteile und so viele Wahlteile (in Reihenfolge), wie Platz ist."""
    teile = list(pflicht)
    for name, w, chance in optionen:
        if r.platz(teile) >= w and r.rng.random() < chance:
            teile.append((name, w))
    return teile


# ---------- Raumarten ----------

def zimmer(r, guete, heizkoerper=False):
    """heizkoerper=True: dasselbe Zimmer (gleiche Zufallszahlen), aber mit Heizkoerper statt Holzofen (Paket Heizarten)."""
    rng = r.rng
    bett_l = {0: 54, 1: 62, 2: 66}[guete]
    pflicht = [('ofen', 34), ('bett', bett_l)]
    optionen = [('nacht', 14, 1.0)]
    if guete == 2:
        optionen += [('nacht2', 14, 1.0), ('sessel', 24, 1.0), ('pflanze', 14, 0.9), ('schrank', 21, 1.0)]
    else:
        optionen += [('schrank', 21, 1.0 if guete >= 1 else 0.5), ('stuhl', 12, 0.7)]
    optionen += [('stuhl2', 12, 0.4), ('koffer', 14, 0.5)]
    teile = mit_optionen(r, pflicht, optionen)
    reihe = r.reihe(teile, [
        ['ofen', 'nacht2', 'bett', 'nacht', 'stuhl', 'schrank', 'sessel', 'pflanze', 'koffer', 'stuhl2'],
        ['schrank', 'nacht', 'bett', 'nacht2', 'stuhl', 'sessel', 'ofen', 'pflanze', 'koffer', 'stuhl2'],
        ['stuhl', 'ofen', 'pflanze', 'nacht2', 'bett', 'nacht', 'schrank', 'sessel', 'koffer', 'stuhl2'],
        ['nacht', 'bett', 'nacht2', 'ofen', 'sessel', 'pflanze', 'stuhl', 'schrank', 'koffer', 'stuhl2'],
    ])
    nb = r.pos.get('nacht')
    kopf_links = (nb < r.pos['bett']) if nb is not None else rng.random() < .5
    kopf_links = kopf_links if not r.spiegel else not kopf_links
    if rng.random() < .5:
        m.garderobe(r.cv, r.mx(r.x0 + 6 + rng.randint(0, max(1, r.x1 - r.x0 - 30)), 14), 26, rng)
    decke = DECKEN[rng.choice(list(DECKEN))]
    for name in reihe:
        x = r.pos[name]
        if name == 'ofen':
            holz_links = rng.random() < .5
            cv = Leinwand(r.w, RAUM_H) if heizkoerper else r.cv  # Ofen ins Leere zeichnen: alles andere bleibt gleich
            licht = m.ofen(cv, r.mx(x + (14 if holz_links else 0) + 3, 16), r.fy, rng, 0, brennt=not r.kaputt)
            m.brennholz(cv, r.mx(x if holz_links else x + 22, 13), r.fy, rng)
            if heizkoerper:
                m.heizkoerper(r.cv, r.mx(x + 4, 26), r.fy, kaputt=r.kaputt)
            else:
                r.lichter += licht
        elif name == 'bett':
            global LETZTES_BETT
            LETZTES_BETT = (r.mx(x, bett_l), bett_l, 1 if kopf_links else 0)  # Lage fuer die Darstellung (x, Breite, Kopf links)
            m.bett(r.cv, r.mx(x, bett_l), r.fy, bett_l, kopf_links, decke, rng, guete=guete, kaputt=r.kaputt)
        elif name in ('nacht', 'nacht2'):
            r.lichter += m.nachttisch(r.cv, r.mx(x, 12), r.fy, rng, lampe=rng.random() < 0.75 or guete == 2, lampe_an=not r.kaputt)
        elif name in ('stuhl', 'stuhl2'):
            m.stuhl(r.cv, r.mx(x + 1, 10), r.fy, rng, spiegel=r.spiegel, umgekippt=r.kaputt and name == 'stuhl')
        elif name == 'schrank':
            m.schrank(r.cv, r.mx(x + 1, 18), r.fy, rng, offen=True if r.kaputt else None)
        elif name == 'sessel':
            m.sessel(r.cv, r.mx(x + 1, 22), r.fy, rng, spiegel=r.spiegel)
        elif name == 'pflanze':
            m.topf(r.cv, r.mx(x + 1, 12), r.fy, rng, gross=True, vertrocknet=r.stufe in ('verwittert', 'kaputt'))
        elif name == 'koffer':
            m.kleinkram(r.cv, r.mx(x + 1, 12), r.fy, rng, 'koffer')
    for _ in range(rng.randint(1, 3) if guete < 2 else 1):
        art = rng.choice(['pflanze', 'schuhe', 'flaschen', 'waesche', 'schuhe'])
        if guete == 2 and art in ('flaschen', 'waesche'):
            art = 'schuhe'
        m.kleinkram(r.cv, r.mx(r.x0 + 4 + rng.randint(0, max(1, r.x1 - r.x0 - 16)), 10), r.fy, rng, art)
    bett_mitte = r.mx(r.pos['bett'], bett_l) + bett_l // 2
    if guete == 2:
        r.lichter += m.fenster(r.cv, bett_mitte - 12, 14, 24, 22, rng, DECKEN[rng.choice(list(DECKEN))], vernagelt=r.kaputt)
    else:
        m.bild(r.cv, bett_mitte - 8 + rng.randint(-10, 10), 16 + rng.randint(-3, 4), rng)
    if 'stuhl' in r.pos and r.breite_m >= 4 and rng.random() < 0.45:
        m.bild(r.cv, r.mx(r.pos['stuhl'] - 2, 16), 24 + rng.randint(-2, 3), rng)
    if guete >= 1 and rng.random() < 0.8:
        m.teppich(r.cv, r.mx(r.pos['bett'], bett_l) + 6, r.fy, bett_l - 12, DECKEN[rng.choice(list(DECKEN))])
    r.lichter += m.deckenlampe(r.cv, r.w // 2 + rng.randint(-10, 10), 0, rng, an=not r.kaputt)


def rezeption(r):
    rng = r.rng
    tresen_w = min(70, max(40, r.w - 50))
    teile = mit_optionen(r, [('tresen', tresen_w)], [('prospekte', 14, 0.9), ('bank', 30, 1.0), ('pflanze', 14, 0.8), ('bank2', 30, 0.6)])
    reihe = r.reihe(teile, [['tresen', 'prospekte', 'bank', 'pflanze', 'bank2'], ['pflanze', 'bank', 'prospekte', 'tresen', 'bank2']])
    for name in reihe:
        x = r.pos[name]
        if name == 'tresen':
            tx = r.mx(x, tresen_w)
            m.schluesselbrett(r.cv, tx + tresen_w // 2 - 12, 18, rng, haken=6)
            m.uhr(r.cv, tx + 6, 14)
            m.schild(r.cv, tx + tresen_w - 26, 10, 22, 8, hexc('2a1a12'), hexc('ff8a5a'), rng)
            oben = m.tresen(r.cv, tx, r.fy, tresen_w, rng)
            m.klingel(r.cv, tx + 6, oben)
            m.gaestebuch(r.cv, tx + 16, oben)
            m.kasse(r.cv, tx + tresen_w - 14, oben)
            r.lichter += m.tischlampe(r.cv, tx + tresen_w // 2 + 4, oben, rng, an=not r.kaputt)
        elif name == 'prospekte':
            m.prospektstaender(r.cv, r.mx(x + 1, 12), r.fy, rng)
        elif name in ('bank', 'bank2'):
            m.sitzbank(r.cv, r.mx(x + 1, 28), r.fy, 28, rng)
            if rng.random() < .6:
                m.bild(r.cv, r.mx(x + 7, 16), 22, rng)
        elif name == 'pflanze':
            m.topf(r.cv, r.mx(x + 1, 12), r.fy, rng, gross=True, vertrocknet=r.stufe in ('verwittert', 'kaputt'))
    r.lichter += m.deckenlampe(r.cv, r.w // 2 + rng.randint(-8, 8), 0, rng, an=not r.kaputt)


def treppe_zeichnen(cv, x, fy, w, rng):
    """Holztreppe von links unten nach rechts oben, laeuft durch die Decke ins naechste Stockwerk weiter."""
    W, D = P['wood'], P['wood_dark']
    stufen = 10
    for k in range(stufen):
        sx = x + (k * w) // stufen
        sy = fy - 8 * (k + 1)
        sw = w // stufen + 3
        cv.rect(sx, sy, sw, 2, W[3]); cv.hline(sx, sy + 2, sw, D[1]); cv.rect(sx, sy + 3, 2, 5, W[1])
    for i in range(w):  # Wange und Schatten darunter
        y = fy - (i * 80) // w
        for j in range(y, min(fy, y + 6)):
            cv.p(x + i, j, W[1] if j < y + 4 else D[1])
        for j in range(y + 6, fy):
            cv.shade(x + i, j, 0.55)
    for i in range(0, w, 2):  # Handlauf
        y = fy - 26 - (i * 80) // w
        cv.p(x + i, y, W[4]); cv.p(x + i + 1, y, W[4]); cv.p(x + i, y + 1, D[2]); cv.p(x + i + 1, y + 1, D[2])
    for i in range(4, w, 14):
        y = fy - (i * 80) // w
        cv.vline(x + i, y - 25, 22, W[2])


def treppe(r):
    rng = r.rng
    tw = 2 * PPM - 2 * RAND
    tx = r.x0 if not r.spiegel else r.x1 - tw
    if not r.spiegel:
        treppe_zeichnen(r.cv, tx, r.fy, tw, rng)
    else:  # gespiegelt: eigene Leinwand zeichnen und umdrehen
        tmp = Leinwand(tw, RAUM_H)
        treppe_zeichnen(tmp, 0, r.fy, tw, rng)
        r.cv.img.alpha_composite(ImageOps.mirror(tmp.img), (tx, 0))
        r.cv.px = r.cv.img.load()
    frei_x0 = r.x0 + tw + 4 if not r.spiegel else r.x0
    frei_x1 = r.x1 if not r.spiegel else r.x1 - tw - 4
    if frei_x1 - frei_x0 >= 16:
        m.topf(r.cv, frei_x0 + rng.randint(0, frei_x1 - frei_x0 - 14), r.fy, rng, gross=True, vertrocknet=r.stufe in ('verwittert', 'kaputt'))
    if frei_x1 - frei_x0 >= 30:
        m.bild(r.cv, frei_x0 + (frei_x1 - frei_x0) // 2 - 8, 20, rng)
    m.schild(r.cv, (tx + 4) if not r.spiegel else (tx + tw - 22), 6, 18, 6, hexc('2a5a3a'), hexc('d6e8c0'), rng)
    r.lichter += m.deckenlampe(r.cv, (tx + tw // 2) if r.breite_m == 2 else (frei_x0 + frei_x1) // 2, 0, rng, an=not r.kaputt)


def gemeinschaftsbad(r):
    rng = r.rng
    vorhang = DECKEN[rng.choice(['blau', 'gruen', 'ocker', 'rot'])]
    teile = [('kabine', 24), ('becken', 18)]
    teile = mit_optionen(r, teile, [('dusche', 28, 1.0), ('kabine2', 24, 1.0), ('becken2', 18, 1.0), ('dusche2', 28, 1.0),
                                    ('kabine3', 24, 1.0), ('becken3', 18, 1.0)])
    reihe = r.reihe(teile, [['kabine', 'kabine2', 'kabine3', 'becken', 'becken2', 'becken3', 'dusche', 'dusche2'],
                            ['dusche', 'becken', 'becken2', 'becken3', 'kabine', 'kabine2', 'kabine3', 'dusche2']])
    for name in reihe:
        x = r.pos[name]
        if name.startswith('kabine'):
            kx = r.mx(x, 24)
            m.toilette(r.cv, kx + 6, r.fy, spiegel=r.spiegel)
            m.kabine(r.cv, kx, r.fy, 22, 52, rng, offen=(name == 'kabine2') or r.kaputt)
        elif name.startswith('becken'):
            bx = r.mx(x + 2, 14)
            m.waschbecken(r.cv, bx, r.fy, kaputt=r.kaputt)
            if rng.random() < .6:
                m.handtuchhalter(r.cv, bx, 22, rng)
        elif name.startswith('dusche'):
            m.dusche(r.cv, r.mx(x + 1, 26), r.fy, 26, rng, vorhang)
    r.lichter += m.deckenlampe(r.cv, r.w // 2, 0, rng, an=not r.kaputt)


def abstellraum(r):
    rng = r.rng
    voll = {'neu': 0.5, 'gebraucht': 0.75, 'verwittert': 0.85, 'kaputt': 0.6}[r.stufe]
    teile = mit_optionen(r, [('regal', 28)], [('mopp', 14, 1.0), ('kisten', 30, 1.0), ('farbe', 22, 1.0), ('leiter', 20, 1.0), ('regal2', 28, 1.0)])
    reihe = r.reihe(teile, [['regal', 'mopp', 'kisten', 'farbe', 'leiter', 'regal2'], ['kisten', 'regal', 'leiter', 'mopp', 'regal2', 'farbe']])
    for name in reihe:
        x = r.pos[name]
        if name.startswith('regal'):
            # Reihenfolge der Zufallszahlen haengt nicht vom Zustand ab: eigene Startzahl fuer den Inhalt
            m.regal(r.cv, r.mx(x, 28), r.fy, 28, 58, random.Random(startzahl('regal', r.art, r.breite_m, r.variante, name)), voll)
        elif name == 'mopp':
            m.mopp_eimer(r.cv, r.mx(x + 1, 12), r.fy)
        elif name == 'kisten':
            m.kisten(r.cv, r.mx(x, 28), r.fy, rng, n=3)
        elif name == 'farbe':
            m.farbeimer(r.cv, r.mx(x, 20), r.fy, rng)
        elif name == 'leiter':
            m.leiter(r.cv, r.mx(x + 1, 16), r.fy)
    r.lichter += m.deckenlampe(r.cv, r.w // 2, 0, rng, an=not r.kaputt)


def oeltank(r):
    """Oeltank fuer die Zentralheizung (Paket Heizarten, Norman 26.12.2026): liegende Stahltanks in einer Auffangwanne."""
    cv, fy = r.cv, r.fy
    anzahl = max(1, (r.x1 - r.x0) // 52)
    breite = min(76, (r.x1 - r.x0 - 4) // anzahl - 4)
    for i in range(anzahl):
        m.oeltank(cv, r.x0 + 3 + i * (breite + 4), fy, breite, r.stufe)
    m.gefahrschild(cv, r.w // 2 - 7, 5)
    r.lichter += m.deckenlampe(cv, r.w // 2 + (18 if r.w > 80 else 14), 0, r.rng, an=not r.kaputt)


def trafostation(r):
    """Trafostation (Paket Stromnetz, Norman 26.12.2026): Transformator mit Kuehlrippen, dazu Schaltschraenke bis zur Wand."""
    cv, fy = r.cv, r.fy
    m.trafo(cv, r.x0 + 4, fy, 66, r.stufe)
    x = r.x0 + 78
    while x + 20 <= r.x1 - 2:
        m.schaltschrank(cv, x, fy, 20, r.stufe, an=not r.kaputt)
        x += 22
    lampe = max(r.x0 + 66, r.w // 2)  # rechts neben den Kabeln zur Decke
    m.blitzschild(cv, lampe + 12, 6)
    r.lichter += m.deckenlampe(cv, lampe, 0, r.rng, an=not r.kaputt)


def ausstellungsraum(r):
    """Ausstellungsraum (Norman R31, 22.12.2026): vier leere Glaskaesten auf Sockeln, je Meter einer; das Spiel setzt die
    Funde hinein. Dazu eine Bank fuer die Besucher, wenn der Raum breiter ist."""
    rng = r.rng
    cv, fy = r.cv, r.fy
    for i in range(min(4, max(1, r.breite_m))):
        x = r.mx(i * PPM + 4, 24)
        W = P['wood_dark']
        cv.rect(x, fy - 22, 24, 22, W[2]); cv.outline(x + 2, fy - 19, 20, 15, W[1]); cv.hline(x, fy - 22, 24, W[3])
        gx, gy, gw, gh = x + 1, fy - 46, 22, 24
        for yy in range(gy + 1, gy + gh):
            for xx in range(gx + 1, gx + gw - 1):
                cv.tint(xx, yy, hexc('cfe6ee'), 0.25)
        messing = hexc('b8963c')
        cv.outline(gx, gy, gw, gh, messing); cv.hline(gx, gy, gw, heller(messing, 30))
        cv.vline(gx + 3, gy + 3, 8, hexc('f4fbff'))
        r.lichter += m.deckenlampe(cv, x + 12, 0, rng, an=not r.kaputt)
    if r.breite_m >= 6:
        bx = r.mx(4 * PPM + 8, 40)
        W = P['wood']
        cv.rect(bx, fy - 12, 40, 4, W[2]); cv.hline(bx, fy - 12, 40, W[3])
        cv.rect(bx + 2, fy - 8, 3, 8, W[1]); cv.rect(bx + 35, fy - 8, 3, 8, W[1])


def skylobby(r):
    """Skylobby (Norman R32, 22.12.2026): breite Fensterfront mit Blick über die Landschaft, links sechs leere Glaskästen
    (je Meter einer, das Spiel setzt die Funde hinein), rechts Sessel und Pflanzen, Hängelampen."""
    # Nicht gespiegelt: das Spiel setzt die Funde von links in die Kästen (BauAnsicht.ZeichneFund).
    rng = r.rng
    cv, fy = r.cv, r.fy
    # Fensterfront über die ganze Breite: Himmel mit Verlauf, ferne Hügel, Sprossen.
    oben, unten = 8, fy - 50
    himmel_o, himmel_u = hexc('7ab0d8'), hexc('cfe6ee')
    for yy in range(oben, unten):
        t = (yy - oben) / max(1, unten - oben - 1)
        c = tuple(int(himmel_o[i] + (himmel_u[i] - himmel_o[i]) * t) for i in range(3))
        cv.hline(r.x0, yy, r.x1 - r.x0, c)
    for xx in range(r.x0, r.x1):
        h = int(6 + 4 * abs(((xx * 7919) % 97) / 97 - 0.5) + 3 * ((xx // 23) % 2))
        cv.vline(xx, unten - h, h, hexc('6a8a7a'))
    rahmen = P['metal'][1]
    cv.hline(r.x0, oben, r.x1 - r.x0, rahmen); cv.hline(r.x0, unten, r.x1 - r.x0, rahmen)
    for xx in range(r.x0, r.x1, PPM):
        cv.vline(xx, oben, unten - oben, rahmen)
    for i in range(min(6, r.breite_m)):
        x = i * PPM + 4
        W = P['wood_dark']
        cv.rect(x, fy - 22, 24, 22, W[2]); cv.outline(x + 2, fy - 19, 20, 15, W[1]); cv.hline(x, fy - 22, 24, W[3])
        gx, gy, gw, gh = x + 1, fy - 46, 22, 24
        for yy in range(gy + 1, gy + gh):
            for xx in range(gx + 1, gx + gw - 1):
                cv.tint(xx, yy, hexc('cfe6ee'), 0.25)
        messing = hexc('b8963c')
        cv.outline(gx, gy, gw, gh, messing); cv.hline(gx, gy, gw, heller(messing, 30))
        if i % 2 == 0:
            r.lichter += m.deckenlampe(cv, x + 12, 0, rng, an=not r.kaputt)
    rest = r.breite_m - 6
    for j in range(max(0, rest)):
        x = (6 + j) * PPM + 2
        if j % 3 == 2:
            m.topf(cv, x + 6, fy, rng, gross=True, vertrocknet=r.kaputt)
        else:
            m.sessel(cv, x, fy, rng, spiegel=j % 2 == 1)
            r.lichter += m.deckenlampe(cv, x + 12, 0, rng, an=not r.kaputt)


def vitrine(r):
    """Vitrine (Paket Welt und Untergrund, Teil D): Sockel aus Holz, leerer Glaskasten, Strahler von oben.
    Den Fund zeichnet das Spiel selbst hinein (Bild aus funde.png)."""
    rng = r.rng
    cv, fy = r.cv, r.fy
    for i in range(max(1, r.breite_m)):
        x = r.mx(i * PPM + 4, 24)
        W = P['wood_dark']
        cv.rect(x, fy - 22, 24, 22, W[2]); cv.outline(x + 2, fy - 19, 20, 15, W[1]); cv.hline(x, fy - 22, 24, W[3])
        # Glaskasten: Rahmen aus Messing, Glas leicht blaeulich
        gx, gy, gw, gh = x + 1, fy - 46, 22, 24
        for yy in range(gy + 1, gy + gh):
            for xx in range(gx + 1, gx + gw - 1):
                cv.tint(xx, yy, hexc('cfe6ee'), 0.25)
        messing = hexc('b8963c')
        cv.outline(gx, gy, gw, gh, messing); cv.hline(gx, gy, gw, heller(messing, 30))
        # Leer (Norman 22.12.2026): den Fund setzt das Spiel hinein, wenn der Spieler einen hineinlegt.
        # Lichtreflex auf dem Glas
        cv.vline(gx + 3, gy + 3, 8, hexc('f4fbff')); cv.vline(gx + 4, gy + 5, 4, hexc('f4fbff'))
        r.lichter += m.deckenlampe(cv, x + 12, 0, rng, an=not r.kaputt)


AUTOFARBEN = ['8a2a26', '3e5c94', '4a7a50', 'b0842c', 'b4b0a6', '3a3a42']


def auto(cv, x, fy, farbe, rng):
    """Kleines Auto von der Seite, 56 px lang (1,75 m im Bild, gestaucht wie die Moebel)."""
    k = hexc(farbe)
    d = tuple(max(0, int(c * 0.7)) for c in k)
    h = tuple(min(255, int(c * 1.25) + 10) for c in k)
    cv.rect(x, fy - 16, 56, 9, k)                         # Unterteil
    cv.rect(x + 12, fy - 26, 30, 10, k)                   # Kabine
    cv.hline(x + 12, fy - 26, 30, h); cv.hline(x, fy - 16, 56, h)
    cv.rect(x + 15, fy - 24, 11, 7, hexc('9ab0c4')); cv.rect(x + 28, fy - 24, 11, 7, hexc('9ab0c4'))  # Scheiben
    cv.vline(x + 27, fy - 24, 7, d)
    cv.rect(x + 1, fy - 14, 3, 3, hexc('ffe08a')); cv.rect(x + 52, fy - 14, 3, 3, hexc('c43c34'))      # Lichter
    for rx in (x + 8, x + 40):                            # Raeder
        cv.rect(rx, fy - 8, 9, 8, P['iron'][0]); cv.rect(rx + 3, fy - 5, 3, 3, P['metal'][1])
    cv.hline(x, fy - 8, 56, d)


def tiefgarage(r):
    """Tiefgarage (Paket Welt und Untergrund, Teil E): Betonhalle, je 2 m ein Stellplatz mit gelber Linie, Autos darauf."""
    rng = r.rng
    cv, fy = r.cv, r.fy
    gelb = hexc('d0a648')
    for i in range(r.breite_m // 2):
        x = r.mx(i * 2 * PPM, 2 * PPM)
        cv.vline(x, fy - 4, 4, gelb); cv.hline(x, fy - 1, 2 * PPM, P['concrete'][1])
        if not r.kaputt and rng.random() < 0.75:
            auto(cv, x + 4, fy - 1, rng.choice(AUTOFARBEN), rng)
        # Stellplatznummer an der Wand
        cv.rect(x + 26, 18, 10, 8, P['concrete'][3]); cv.rect(x + 29, 20, 4, 4, P['iron'][2])
    for i in range(0, r.w, 3 * PPM):
        r.lichter += m.deckenlampe(cv, i + PPM, 0, rng, an=not r.kaputt)


def technik(r):
    """Technikraum (Stufe 0.8, Norman R19): leerer Betonraum mit Schaltkasten; die Einbauten (Generator, Tank, Pumpe)
    zeichnet das Spiel als eigene Bilder darueber, je nach Einbau und Stufe (siehe einbau_bild)."""
    rng = r.rng
    m.schaltkasten(r.cv, r.x0 + 3, 18)
    r.lichter += m.deckenlampe(r.cv, r.w // 2, 0, rng, an=not r.kaputt)


def aufzug(r):
    """Aufzug (Stufe 0.9 Teil F, Emre): Stahltür mit zwei Schiebeflügeln, darüber die Stockwerksanzeige, daneben der Rufknopf.
    Ab 1 m breit; die Tür steht in der Mitte."""
    cv, fy = r.cv, r.fy
    tw, th = 22, 58
    tx = (r.w - tw) // 2
    ty = fy - th
    cv.rect(tx - 2, ty - 2, tw + 4, th + 2, P['steel'][0])           # Rahmen
    for k, x in enumerate((tx, tx + tw // 2)):                        # zwei Flügel
        cv.rect(x, ty, tw // 2, th, P['metal'][1])
        cv.vline(x + 1, ty, th, P['metal'][2])
        cv.vline(x + tw // 2 - 1, ty, th, P['metal'][0])
    cv.vline(tx + tw // 2, ty, th, P['iron'][1])                      # Spalt
    if r.kaputt:
        cv.rect(tx + 3, ty + 20, tw - 6, 4, hexc('c8a028'))             # Absperrband
        cv.rect(tx + 3, ty + 34, tw - 6, 4, hexc('c8a028'))
    an = not r.kaputt
    cv.rect(tx + tw // 2 - 5, ty - 9, 10, 5, P['iron'][0])            # Anzeige
    cv.rect(tx + tw // 2 - 1, ty - 8, 2, 3, hexc('f07a22') if an else P['iron'][2], leuchtet=an)
    bx = min(r.w - 4, tx + tw + 3)
    if bx + 3 <= r.w:
        cv.rect(bx, ty + 24, 3, 7, P['steel'][1])                     # Rufknopf
        cv.p(bx + 1, ty + 27, hexc('ffe08a') if an else P['iron'][3], leuchtet=an)
    if an:
        r.lichter.append((r.w // 2, 4, 34, (235, 235, 245)))  # Deckenleuchte im Schacht-Vorraum


def imbiss(r):
    rng = r.rng
    theke_w = min(64, max(48, r.w // 3))
    teile = mit_optionen(r, [('kuehl', 20), ('theke', theke_w)], [('hocker', 12, 1.0), ('hocker2', 12, 1.0), ('tisch', 24, 1.0),
                                                                    ('stuhl', 12, 1.0), ('tisch2', 24, 1.0), ('stuhl2', 12, 1.0)])
    reihe = r.reihe(teile, [['kuehl', 'theke', 'hocker', 'hocker2', 'tisch', 'stuhl', 'tisch2', 'stuhl2']])
    for name in reihe:
        x = r.pos[name]
        if name == 'kuehl':
            m.kuehlschrank(r.cv, r.mx(x + 1, 18), r.fy)
        elif name == 'theke':
            tx = r.mx(x, theke_w)
            m.menuetafel(r.cv, tx + 4, 8, theke_w - 8, rng)
            oben = m.imbisstheke(r.cv, tx, r.fy, theke_w, rng)
            m.fritteuse(r.cv, tx + 4, oben, an=not r.kaputt)
            m.kasse(r.cv, tx + theke_w - 14, oben)
        elif name.startswith('hocker'):
            m.hocker(r.cv, r.mx(x + 1, 10), r.fy, rng)
        elif name.startswith('tisch'):
            m.tischchen(r.cv, r.mx(x + 1, 22), r.fy, 22, rng)
        elif name.startswith('stuhl'):
            m.stuhl(r.cv, r.mx(x + 1, 10), r.fy, rng, spiegel=not r.spiegel, umgekippt=r.kaputt and name == 'stuhl')
    r.lichter += m.deckenlampe(r.cv, r.w // 2 + rng.randint(-8, 8), 0, rng, an=not r.kaputt)


def restaurant(r):
    """Restaurant (Bauplan 0.9 Teil C/F): Kuechentresen mit Tafel, Tischgruppen mit je zwei Stuehlen, Bilder, warmes Licht."""
    rng = r.rng
    tresen_w = min(60, max(44, r.w // 4))
    teile = mit_optionen(r, [('kueche', tresen_w), ('tisch', 40)],
                         [('tisch2', 40, 1.0), ('tisch3', 40, 1.0), ('pflanze', 14, 0.9), ('tisch4', 40, 1.0)])
    reihe = r.reihe(teile, [['kueche', 'tisch', 'tisch2', 'pflanze', 'tisch3', 'tisch4'],
                            ['tisch', 'tisch2', 'pflanze', 'tisch3', 'tisch4', 'kueche']])
    for name in reihe:
        x = r.pos[name]
        if name == 'kueche':
            kx = r.mx(x, tresen_w)
            m.menuetafel(r.cv, kx + 4, 8, tresen_w - 8, rng)
            m.tresen(r.cv, kx, r.fy, tresen_w, rng)
            r.lichter += m.deckenlampe(r.cv, kx + tresen_w // 2, 0, rng, an=not r.kaputt)
        elif name.startswith('tisch'):
            m.stuhl(r.cv, r.mx(x + 1, 10), r.fy, rng, spiegel=r.spiegel, umgekippt=r.kaputt and name == 'tisch2')
            m.tischchen(r.cv, r.mx(x + 11, 18), r.fy, 18, rng)
            m.stuhl(r.cv, r.mx(x + 29, 10), r.fy, rng, spiegel=not r.spiegel)
            m.bild(r.cv, r.mx(x + 26, 14), 14, rng)
            r.lichter += m.deckenlampe(r.cv, r.mx(x + 15, 1), 0, rng, an=not r.kaputt)
        elif name == 'pflanze':
            m.topf(r.cv, r.mx(x + 2, 10), r.fy, rng, gross=True, vertrocknet=r.kaputt)


def planungsbuero(r):
    rng = r.rng
    teile = mit_optionen(r, [('zeichentisch', 32), ('akten', 18)], [('schreibtisch', 40, 1.0), ('stuhl', 12, 1.0), ('regal', 28, 1.0), ('pflanze', 14, 0.8)])
    reihe = r.reihe(teile, [['akten', 'zeichentisch', 'stuhl', 'schreibtisch', 'regal', 'pflanze'],
                            ['zeichentisch', 'schreibtisch', 'stuhl', 'akten', 'pflanze', 'regal']])
    for name in reihe:
        x = r.pos[name]
        if name == 'zeichentisch':
            zx = r.mx(x, 30)
            m.bauplan_wand(r.cv, zx + 2, 10, rng)
            m.zeichentisch(r.cv, zx, r.fy, rng, spiegel=r.spiegel)
        elif name == 'akten':
            m.aktenschrank(r.cv, r.mx(x + 1, 16), r.fy, rng)
        elif name == 'schreibtisch':
            m.schreibtisch(r.cv, r.mx(x + 1, 38), r.fy, 38, rng)
            m.bild(r.cv, r.mx(x + 12, 16), 18, rng)
        elif name == 'stuhl':
            m.stuhl(r.cv, r.mx(x + 1, 10), r.fy, rng, spiegel=r.spiegel)
        elif name == 'regal':
            m.regal(r.cv, r.mx(x, 28), r.fy, 28, 58, random.Random(startzahl('regal', r.art, r.breite_m, r.variante)), 0.8)
        elif name == 'pflanze':
            m.topf(r.cv, r.mx(x + 1, 12), r.fy, rng, gross=True, vertrocknet=r.stufe in ('verwittert', 'kaputt'))
    r.lichter += m.deckenlampe(r.cv, r.w // 2, 0, rng, an=not r.kaputt)


def flur(r):
    """Flur (Stufe 0.4b): schlichter Durchgang, schon ab 1 m. Bilder an der Wand, mal eine Pflanze, Deckenlampe."""
    rng = r.rng
    teile = mit_optionen(r, [], [('bild', 18, 0.9), ('pflanze', 14, 0.7), ('bild2', 18, 0.6), ('garderobe', 16, 0.5)])
    reihe = r.reihe(teile, [['bild', 'pflanze', 'bild2', 'garderobe'], ['garderobe', 'bild', 'pflanze', 'bild2']])
    for name in reihe:
        x = r.pos[name]
        if name.startswith('bild'):
            m.bild(r.cv, r.mx(x + 1, 16), 24, rng, schief=r.stufe in ('verwittert', 'kaputt') or None)
        elif name == 'pflanze':
            m.topf(r.cv, r.mx(x + 1, 12), r.fy, rng, gross=True, vertrocknet=r.stufe in ('verwittert', 'kaputt'))
        elif name == 'garderobe':
            m.garderobe(r.cv, r.mx(x + 1, 14), 20, rng)
    r.lichter += m.deckenlampe(r.cv, r.w // 2, 0, rng, an=not r.kaputt)


def lichterkette_punkte(breite_px):
    """Gluehbirnen der Lichterkette (x, y). Dieselbe Formel steht in BauAnsicht.Terrasse.cs: Dort leuchten sie nachts."""
    punkte = []
    for x in range(8, breite_px - 4, 12):
        t = x / breite_px
        punkte.append((x, 14 + round(40 * t * (1 - t))))
    return punkte


def terrasse(r):
    """Terrasse (Paket Bauformen, 01.01.2027): Dielen, Gelaender, Sonnenschirm, Stuehle, Pflanzen, Lichterkette; dahinter Himmel."""
    cv, rng, w, fy = r.cv, r.rng, r.w, r.fy
    H = P['wood']
    # Lichterkette zwischen zwei Pfosten
    for x in (1, w - 3):
        cv.rect(x, 10, 2, fy - 13, H[1]); cv.vline(x, 10, fy - 13, H[3])
    punkte = lichterkette_punkte(w)
    for x in range(2, w - 2):
        t = x / w
        cv.p(x, 12 + round(40 * t * (1 - t)), P['iron'][1])
    for x, y in punkte:
        cv.rect(x, y, 2, 3, hexc('ffe08a') if not r.kaputt else P['iron'][3])
    # Gelaender hinten: Handlauf und Staebe
    for x in range(5, w - 4, 5):
        if not (r.kaputt and rng.random() < .3):
            cv.vline(x, fy - 25, 22, H[1])
    cv.rect(2, fy - 27, w - 4, 2, H[3]); cv.hline(2, fy - 25, w - 4, H[0])
    # Moebel: Schirm mit Tisch und Stuehlen, dazu Pflanzen, wenn Platz ist
    teile = mit_optionen(r, [('schirm', 44)], [('pflanze', 14, 1.0), ('liege', 34, .9), ('pflanze2', 14, .9)])
    for name in r.reihe(teile, [['pflanze', 'schirm', 'liege', 'pflanze2'], ['liege', 'pflanze', 'schirm', 'pflanze2']]):
        x = r.pos[name]
        if name == 'schirm':
            farbe = [hexc('c8553d'), hexc('3a7a8a'), hexc('d9a441'), hexc('5f8a4a')][(r.variante * 2 + r.breite_m) % 4]
            mitte = x + 22
            cv.rect(mitte - 1, fy - 50, 2, 47, P['white'][1])
            for k in range(9):
                halb = 4 + 2 * k
                for i in range(-halb, halb + 1):
                    c = farbe if ((i + 30) // 7) % 2 == 0 else P['white'][3]
                    cv.p(mitte + i, fy - 58 + k, heller(c, 18) if k < 2 else dunkler(c, .85) if k == 8 else c)
            m.stuhl(cv, x + 1, fy - 3, rng, umgekippt=r.kaputt)
            m.tischchen(cv, x + 13, fy - 3, 18, rng)
            m.stuhl(cv, x + 33, fy - 3, rng, spiegel=True)
        elif name.startswith('pflanze'):
            m.topf(cv, x + 1, fy - 3, rng, gross=True, vertrocknet=r.stufe in ('verwittert', 'kaputt'))
        elif name == 'liege':
            stoff = rng.choice([hexc('e8d9b0'), hexc('9cc0c8'), hexc('d8a090')])
            cv.rect(x + 2, fy - 12, 22, 3, stoff); cv.hline(x + 2, fy - 9, 22, H[1])
            for k in range(8):
                cv.rect(x + 23 + k // 2, fy - 13 - k, 3, 2, stoff)
            for bein in (4, 20, 26):
                cv.vline(x + bein, fy - 9, 6, H[1])
    # Dielen zuletzt, damit alles darauf steht
    cv.rect(0, fy - 3, w, 3, H[2] if r.stufe != 'verwittert' else H[1]); cv.hline(0, fy - 3, w, H[4])
    for x in range(7, w, 8):
        cv.vline(x, fy - 2, 2, H[0])


EINRICHTUNG = {
    'terrasse': terrasse,
    'zimmer_einfach': lambda r: zimmer(r, 0),
    'zimmer_standard': lambda r: zimmer(r, 1),
    'zimmer_komfort': lambda r: zimmer(r, 2),
    'rezeption': rezeption,
    'treppe': treppe,
    'flur': flur,
    'gemeinschaftsbad': gemeinschaftsbad,
    'abstellraum': abstellraum,
    'imbiss': imbiss,
    'planungsbuero': planungsbuero,
    'restaurant': restaurant,
    'technikraum': technik,
    'aufzug': aufzug,
    'vitrine': vitrine,
    'ausstellungsraum': ausstellungsraum,
    'skylobby': skylobby,
    'tiefgarage': tiefgarage,
    'oeltank': oeltank,
    'trafostation': trafostation,
    'zimmer_einfach_heizkoerper': lambda r: zimmer(r, 0, True),
    'zimmer_standard_heizkoerper': lambda r: zimmer(r, 1, True),
    'zimmer_komfort_heizkoerper': lambda r: zimmer(r, 2, True),
}


# Einbauten im Technikraum (Bauplan 0.8 Teil B/G): ein Bild je Einbau und Stufe, Breite = Plaetze x 1 m.
EINBAU_H = 60


def einbau_bild(art, stufe, plaetze):
    """Ein Einbau steht unten auf dem Boden des Bildes (Hoehe EINBAU_H); das Spiel setzt ihn auf seinen Platz."""
    cv = Leinwand(plaetze * PPM, EINBAU_H)
    rng = random.Random(startzahl('einbau', art, stufe))
    fy = EINBAU_H
    if art == 'generator':
        m.generator(cv, 4, fy, rng, effizient=stufe >= 2)
        m.kanister(cv, 44, fy)
        if stufe < 2:
            m.kanister(cv, 54, fy)
    elif art == 'wassertank':
        m.wassertank(cv, 3, fy, rng, pumpe_dabei=False)
    elif art == 'pumpe':
        m.pumpe(cv, 8, fy, stark=stufe >= 2)
    elif art == 'router':
        m.router(cv, 6, fy)
    elif art == 'oelkessel':
        m.oelkessel(cv, 6, fy)
    elif art == 'gaskessel':
        m.gaskessel(cv, 5, fy)
    return cv


def raum_zeichnen(art, breite_m, variante, stufe):
    einrichtung = EINRICHTUNG[art]
    art = art.removesuffix('_heizkoerper')  # gleiche Startzahlen, gleiche Tapete
    r = Raum(art, breite_m, variante, stufe)
    if art == 'terrasse':  # draussen: keine Wand, hinten ist Himmel; das Tageslicht macht das Spiel
        r.cv = Leinwand(r.w, RAUM_H)
        einrichtung(r)
        return r.cv
    wand = wand_waehlen(art, variante)
    wand_zeichnen(r.cv, wand, 0, r.w, random.Random(startzahl('wandbild', art, variante)))
    abnutzung_wand(r.cv, wand, r.x0, r.x1, stufe, r.rng_zustand)
    vorher = r.cv.schnappschuss()
    einrichtung(r)
    rz = r.rng_zustand
    if stufe in ('verwittert', 'kaputt'):
        m.kakerlake(r.cv, r.x0 + rz.randint(10, max(11, r.x1 - r.x0 - 10)), rz.randint(30, 50))
    if stufe == 'kaputt':
        m.eimer_tropfen(r.cv, r.x0 + rz.randint(4, max(5, r.x1 - r.x0 - 14)), r.fy, 0)
    konturen_schaerfen(r.cv, vorher, r.x0, 0, r.x1, r.fy)
    licht_anwenden(r.cv, 0, 0, r.w, RAUM_H, r.lichter, GRUNDHELLIGKEIT[stufe])
    return r.cv


def wandstueck_zeichnen(art, variante, stufe):
    """1 m Wand ohne Moebel: verlaengert Raeume, die breiter sind als die vorgezeichneten Bilder."""
    art = art.removesuffix('_heizkoerper')
    if art == 'terrasse':
        return Leinwand(PPM, RAUM_H)
    cv = Leinwand(PPM, RAUM_H, bg=(0, 0, 0))
    wand = wand_waehlen(art, variante)
    wand_zeichnen(cv, wand, 0, PPM, random.Random(startzahl('wandbild', art, variante)))
    if stufe in ('verwittert', 'kaputt'):
        m.moos(cv, 0, RAUM_H, PPM, random.Random(startzahl('stueck', art, variante, stufe)), 1)
    licht_anwenden(cv, 0, 0, PPM, RAUM_H, [], GRUNDHELLIGKEIT[stufe] + 0.1)
    return cv
