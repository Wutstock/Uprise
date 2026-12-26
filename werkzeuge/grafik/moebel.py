"""Moebel und Kleinkram fuer die Raeume. Alle Funktionen zeichnen in eine Leinwand.

x = linke Kante, fy = Fussboden-Zeile (erste Zeile unter dem Moebel). Rueckgabe, wo sinnvoll: Lichtquellen
als Liste (x, y, radius, farbe). Die Formen der Zimmer-Moebel stammen aus der Probe OF-028.
"""
import math
from pixel import P, hexc, dunkler, heller

WEISS = P['white']


# ---------- Wand ----------

def bretterwand(cv, x, y, w, h, ramp, rng, brett=7, aeste=True):
    off = rng.randint(0, brett - 1)
    for i in range(w):
        col = (i + off) % brett
        base = ramp[2] if col not in (0, brett - 1) else ramp[1]
        if col == 0:
            base = ramp[0]
        for j in range(h):
            c = base
            if col != 0 and ((i * 7 + j // 9 + (i + off) // brett * 3) % 11 == 0):
                c = ramp[1]
            cv.p(x + i, y + j, c)
    if aeste:
        for _ in range(max(1, w * h // 900)):
            kx, ky = x + rng.randint(2, w - 3), y + rng.randint(2, h - 3)
            cv.p(kx, ky, ramp[0]); cv.p(kx + 1, ky, ramp[1]); cv.p(kx, ky + 1, ramp[1])


def tapete(cv, x, y, w, h, ramp, muster):
    for i in range(w):
        for j in range(h):
            c = ramp[2]
            if muster == 'streifen':
                if i % 8 in (0, 1): c = ramp[1]
                elif i % 8 == 4: c = ramp[3]
            elif muster == 'punkte':
                if (i % 8 == 2 and j % 8 == 2) or (i % 8 == 6 and j % 8 == 6): c = ramp[3]
                elif (i % 8 == 3 and j % 8 == 2) or (i % 8 == 7 and j % 8 == 6): c = ramp[1]
            elif muster == 'rauten':
                if (i + j) % 10 == 0 or (i - j) % 10 == 0: c = ramp[1]
                if i % 10 == 5 and j % 10 == 0: c = ramp[3]
            elif muster == 'blumen':
                cx, cy = i % 12, (j + (i // 12) * 6) % 12
                if (cx, cy) in ((5, 5), (6, 6), (5, 7), (4, 6)): c = ramp[3]
                elif (cx, cy) == (5, 6): c = ramp[0]
            cv.p(x + i, y + j, c)


def fliesen(cv, x, y, w, h, ramp, groesse=6, akzent=None):
    for i in range(w):
        for j in range(h):
            fuge = (i % groesse == 0) or (j % groesse == 0)
            c = ramp[1] if fuge else ramp[2]
            if not fuge and (i % groesse == 1 or j % groesse == 1): c = ramp[3]
            if akzent and not fuge and ((i // groesse) + (j // groesse)) % 5 == 0: c = akzent
            cv.p(x + i, y + j, c)


def flecken(cv, x, y, w, h, rng, n):
    for _ in range(n):
        sx, sy = x + rng.randint(4, max(5, w - 10)), y + rng.randint(2, max(3, h // 2))
        r = rng.randint(3, 6)
        for i in range(-r, r + 1):
            for j in range(-r, r * 2):
                d = (i * i) / (r * r) + (j * j) / ((r * 1.6) ** 2)
                if d < 1:
                    cv.shade(sx + i, sy + j, 0.85 if d > 0.6 else 0.78)


def moos(cv, x, fy, w, rng, n):
    """Gruenlicher Schimmel und Moos von unten in den Ecken (Verfall, OF-041)."""
    gruen = hexc('4a6a3a')
    for _ in range(n):
        sx = x + rng.randint(0, max(1, w - 8))
        hoehe = rng.randint(6, 16)
        for i in range(rng.randint(5, 12)):
            top = hoehe - abs(i - 4) * 2 - rng.randint(0, 2)
            for j in range(max(0, top)):
                if rng.random() < 0.7:
                    cv.tint(sx + i, fy - 4 - j, gruen, 0.35 if j > top // 2 else 0.5)


def abgeloest(cv, x, y, ramp_drunter, rng, spiegel=False):
    s = rng.randint(5, 8)
    for i in range(s):
        for j in range(s - i):
            xx = x + (i if not spiegel else -i)
            cv.p(xx, y + j, ramp_drunter[2] if (i + j) % 7 else ramp_drunter[1])
    for i in range(s):
        xx = x + (i if not spiegel else -i)
        cv.p(xx, y + s - i, WEISS[2]); cv.p(xx, y + s - i + 1, WEISS[1])


def spinnennetz(cv, x, y, spiegel=False):
    c = (170, 170, 165)
    dx = -1 if spiegel else 1
    for k in range(0, 9, 2):
        cv.p(x + dx * k, y + k // 2, c)
        cv.p(x + dx * (k // 2), y + k, c)
    for k in range(6):
        cv.p(x + dx * k, y + k, c)


def loch_in_wand(cv, x, y, rng):
    """Kaputte Wand: Loch mit Latten dahinter."""
    w, h = rng.randint(9, 13), rng.randint(8, 11)
    for i in range(w):
        for j in range(h):
            d = ((i - w / 2) / (w / 2)) ** 2 + ((j - h / 2) / (h / 2)) ** 2
            if d < 1 - rng.random() * 0.25:
                c = hexc('1c1410')
                if j % 4 == 1: c = P['wood'][1]
                cv.p(x + i, y + j, c)
            elif d < 1.25:
                cv.p(x + i, y + j, WEISS[1])


def brett_vernagelt(cv, x, y, w, schraeg=2):
    for i in range(w):
        dy = (i * schraeg) // w
        cv.p(x + i, y + dy, P['wood'][3]); cv.p(x + i, y + dy + 1, P['wood'][2])
        cv.p(x + i, y + dy + 2, P['wood'][2]); cv.p(x + i, y + dy + 3, P['wood_dark'][1])
    for nx in (x + 1, x + w - 2):
        cv.p(nx, y + 1 + ((nx - x) * schraeg) // w, P['metal'][2])


def fussleiste(cv, x, fy, w):
    cv.rect(x, fy - 3, w, 3, P['wood_dark'][2]); cv.hline(x, fy - 3, w, P['wood'][3])


# ---------- Zimmer-Moebel (Probe OF-028) ----------

def bett(cv, x, fy, laenge, kopf_links, decke, rng, guete=1, kaputt=False):
    W = P['wood']; D = P['wood_dark']
    karo = decke is not None and decke[2] == hexc('c8c0b0')
    hx = x if kopf_links else x + laenge - 4
    fx = x + laenge - 4 if kopf_links else x
    hh = 30 if guete < 2 else 34
    cv.rect(hx, fy - hh, 4, hh, W[2]); cv.vline(hx + (0 if kopf_links else 3), fy - hh, hh, W[1])
    cv.hline(hx - 1, fy - hh - 1, 6, D[2]); cv.hline(hx - 1, fy - hh, 6, W[3])
    if guete >= 1:
        for k in range(fy - hh + 4, fy - 6, 6):
            cv.p(hx + 1 + (0 if kopf_links else 1), k, W[3])
    if guete >= 2:  # Polster im Kopfteil
        cv.rect(hx + (1 if kopf_links else 0), fy - hh + 3, 3, hh - 14, hexc('7a4a3a'))
    fr0 = x + 4; frw = laenge - 8
    fussel = rng.choice((9, 11, 13))
    if kaputt:
        # Fussteil abgebrochen, Rahmen eingesackt, Matratze schief
        cv.rect(fx, fy - 8, 4, 8, W[2])
        cv.rect(fx + (2 if kopf_links else -3), fy - 3, 5, 2, W[1])
        for i in range(frw):
            sack = int(5 * math.sin(math.pi * i / frw))
            cv.rect(fr0 + i, fy - 13 + sack, 1, 5, W[1])
            cv.rect(fr0 + i, fy - 18 + sack, 1, 5, WEISS[1] if i % 9 else WEISS[0])
            cv.p(fr0 + i, fy - 19 + sack, WEISS[2])
        cv.rect(fr0, fy - 8, frw, 8, D[0])
        for (dx, dy) in ((frw // 3, -14), (frw // 3 + 1, -14), (frw // 2, -12)):  # Sprungfeder
            cv.p(fr0 + dx, fy + dy, P['metal'][2])
        return (fr0, fr0 + frw)
    cv.rect(fx, fy - 20, 4, 20, W[2]); cv.vline(fx + (3 if kopf_links else 0), fy - 20, 20, W[1])
    cv.hline(fx - 1, fy - 21, 6, D[2]); cv.hline(fx - 1, fy - 20, 6, W[3])
    cv.rect(fr0, fy - 13, frw, 5, W[1]); cv.hline(fr0, fy - 13, frw, W[3]); cv.hline(fr0, fy - 9, frw, D[2])
    cv.rect(fr0, fy - 8, frw, 8, D[0])
    for i in range(fr0 + 1, fr0 + frw - 1, fussel):
        cv.p(i, fy - 1, (60, 55, 50))
    cv.rect(fr0, fy - 18, frw, 5, WEISS[2]); cv.hline(fr0, fy - 18, frw, WEISS[3]); cv.hline(fr0, fy - 14, frw, WEISS[1])
    bstart = fr0 + (12 if kopf_links else 0)
    bend = fr0 + frw - (0 if kopf_links else 12)
    for i in range(bstart, bend):
        rel = i - bstart
        top = fy - 21 + (1 if (rel // 9) % 2 else 0)
        bottom = fy - 11 + (1 if (rel % 7 == 3) else 0)
        for j in range(top, bottom):
            if karo:
                c = decke[2] if ((i // 3 + j // 3) % 2) else decke[1]
                if (i % 6 == 0) or (j % 6 == 0): c = decke[0]
            else:
                c = decke[2]
                if j == top: c = decke[3]
                elif j >= bottom - 2: c = decke[1]
                if rel % 9 == 0 and j > top + 1: c = decke[1]
            cv.p(i, j, c)
    ux = bstart if kopf_links else bend - 4
    cv.rect(ux, fy - 21, 4, 9, WEISS[3]); cv.vline(ux + (3 if kopf_links else 0), fy - 21, 9, WEISS[1])
    kissen = 1 if guete < 2 else 2
    for k in range(kissen):
        kx = (fr0 + 1 + k * 3) if kopf_links else (fr0 + frw - 12 - k * 3)
        cv.rect(kx, fy - 24 - k, 11, 6, WEISS[3])
        cv.hline(kx + 1, fy - 25 - k, 9, WEISS[3]); cv.hline(kx, fy - 19 - k, 11, WEISS[1])
        cv.p(kx, fy - 24 - k, WEISS[1]); cv.p(kx + 10, fy - 24 - k, WEISS[1])
    return (fr0, fr0 + frw)


def nachttisch(cv, x, fy, rng, lampe=True, lampe_an=True):
    W = P['wood']; D = P['wood_dark']
    cv.rect(x, fy - 16, 12, 16, W[2])
    cv.hline(x - 1, fy - 17, 14, W[4]); cv.hline(x - 1, fy - 16, 14, W[1])
    cv.outline(x + 1, fy - 13, 10, 6, D[2]); cv.p(x + 5, fy - 10, P['metal'][2]); cv.p(x + 6, fy - 10, P['metal'][2])
    cv.rect(x, fy - 6, 12, 6, W[1]); cv.rect(x + 1, fy - 5, 10, 5, D[1])
    if not lampe:
        cv.rect(x + 2, fy - 21, 5, 4, P['iron'][2]); cv.p(x + 3, fy - 20, (200, 60, 40)); cv.p(x + 4, fy - 20, (200, 60, 40))
        cv.rect(x + 8, fy - 19, 3, 2, (120, 40, 40))
        return []
    return tischlampe(cv, x + 6, fy - 17, rng, lampe_an)


def tischlampe(cv, bx, unten, rng, an=True):
    schirm = rng.choice([hexc('d8c090'), hexc('c8a070'), hexc('b86848'), hexc('88a888')])
    cv.rect(bx - 2, unten - 2, 4, 2, P['iron'][3])
    cv.vline(bx, unten - 8, 6, P['metal'][1])
    for k in range(7):
        cv.hline(bx - (4 + k) // 2, unten - 15 + k, 4 + k, schirm)
        cv.p(bx - (4 + k) // 2, unten - 15 + k, dunkler(schirm, .8))
    if not an:
        return []
    for i in range(bx - 4, bx + 5):
        cv.p(i, unten - 9, P['fire'][4], leuchtet=True)
    return [(bx, unten - 9, 34, (255, 200, 120))]


def ofenrueckwand(cv, x, fy, w, h, art):
    if art == 'ziegel':
        for j in range(h):
            for i in range(w):
                row = j // 4
                c = hexc('8a4a34') if ((i + (row % 2) * 4) % 8 and j % 4) else hexc('5a3024')
                if (i * 3 + j * 5) % 13 == 0 and j % 4: c = hexc('9c5a40')
                cv.p(x + i, fy - h + j, c)
    elif art == 'fliesen':
        for j in range(h):
            for i in range(w):
                c = hexc('b8b4a0') if (i % 6 and j % 6) else hexc('7a7868')
                if (i // 6 + j // 6) % 3 == 0 and i % 6 and j % 6: c = hexc('6a8a9a')
                cv.p(x + i, fy - h + j, c)
    else:
        cv.rect(x, fy - h, w, h, P['metal'][0]); cv.outline(x, fy - h, w, h, P['iron'][2])
        for i in range(x + 2, x + w - 1, 5):
            cv.p(i, fy - h + 2, P['metal'][1]); cv.p(i, fy - 3, P['metal'][1])


def ofen(cv, x, fy, rng, wand_oben, brennt=True):
    """Holzofen mit Ofenrohr, 16 px breit (Probe OF-028)."""
    I = P['iron']; F = P['fire']
    form = rng.choice(['bauch', 'kasten'])
    ofenrueckwand(cv, x - 3, fy - 1, 22, rng.choice((30, 34, 38)), rng.choice(['ziegel', 'fliesen', 'blech', 'ziegel']))
    cv.rect(x - 3, fy - 2, 22, 2, I[3]); cv.hline(x - 3, fy - 2, 22, I[4])
    cv.rect(x + 1, fy - 5, 2, 3, I[1]); cv.rect(x + 13, fy - 5, 2, 3, I[1])
    prof = [10, 12, 14, 14] + [16] * 12 + [14, 14, 12, 12] if form == 'bauch' else [16] * 15
    top = fy - 5 - len(prof)
    body = I[2] if rng.random() < .7 else hexc('3a4a3e')
    hi = heller(body)
    for k, ww in enumerate(prof):
        xx = x + (16 - ww) // 2
        cv.hline(xx, top + k, ww, body)
        cv.p(xx, top + k, I[0]); cv.p(xx + ww - 1, top + k, I[1]); cv.p(xx + 2, top + k, hi)
    if form == 'kasten':
        cv.hline(x - 1, top - 1, 18, I[3]); cv.hline(x - 1, top, 18, I[1]); cv.hline(x, top + 13, 16, I[1])
    else:
        cv.hline(x + 2, top - 1, 12, I[3]); cv.hline(x + 3, top - 2, 10, I[1])
    dx, dy = x + 4, top + (7 if form == 'bauch' else 3)
    cv.rect(dx, dy, 8, 8, I[0])
    for i in range(6):
        for j in range(6):
            c = F[rng.choice((1, 2, 2, 3))] if j > 2 else F[rng.choice((1, 2, 3, 4))]
            if (i + j) % 3 == 0 and j < 3: c = F[0]
            if not brennt:  # kalter Ofen: Asche statt Glut (Zufallszahlen trotzdem verbrauchen, Anordnung bleibt gleich)
                c = (30, 26, 24) if (i + j) % 3 else (60, 56, 52)
            cv.p(dx + 1 + i, dy + 1 + j, c, leuchtet=brennt)
    cv.vline(dx + 4, dy + 1, 6, I[1]); cv.p(dx + 8, dy + 4, I[4])
    px_ = x + 6
    if rng.random() < 0.5:
        cv.rect(px_, wand_oben, 4, top - 2 - wand_oben, I[2])
        cv.vline(px_, wand_oben, top - 2 - wand_oben, I[1]); cv.vline(px_ + 2, wand_oben, top - 2 - wand_oben, I[3])
        for j in range(wand_oben + 8, top - 2, 14):
            cv.hline(px_ - 1, j, 6, I[3]); cv.hline(px_ - 1, j + 1, 6, I[1])
    else:
        knick = top - 2 - rng.randint(14, 22)
        cv.rect(px_, knick, 4, top - 2 - knick, I[2]); cv.vline(px_ + 2, knick, top - 2 - knick, I[3])
        cy = knick - 3
        for i in range(-4, 5):
            for j in range(-4, 5):
                d = i * i + j * j
                if d <= 18:
                    cv.p(px_ + 2 + i, cy + j, P['metal'][1] if d > 8 else (I[0] if d <= 4 else I[1]))
    if rng.random() < 0.5:
        cv.rect(x + 9, top - 7, 6, 5, P['metal'][1]); cv.hline(x + 10, top - 8, 4, P['metal'][2])
        cv.p(x + 15, top - 6, P['metal'][0]); cv.p(x + 16, top - 7, P['metal'][0])
    return [(x + 8, dy + 4, 26, (255, 140, 60))] if brennt else []


def brennholz(cv, x, fy, rng, n=None):
    n = n or rng.randint(3, 6)
    W = P['wood']
    row, col, cap = 0, 0, 3
    for _ in range(n):
        lx = x + col * 5 + (2 if row % 2 else 0)
        ly = fy - 5 - row * 4
        cv.rect(lx, ly, 5, 4, W[3]); cv.outline(lx, ly, 5, 4, W[1]); cv.p(lx + 2, ly + 1, W[4]); cv.p(lx + 2, ly + 2, W[2])
        col += 1
        if col >= cap:
            col = 0; row += 1; cap -= 1


def kleinkram(cv, x, fy, rng, art):
    if art == 'pflanze':
        topf(cv, x, fy, rng)
    elif art == 'schuhe':
        c = rng.choice([hexc('3a2418'), hexc('202020'), hexc('7a3a2a')])
        cv.rect(x, fy - 2, 4, 2, c); cv.p(x, fy - 3, c); cv.rect(x + 5, fy - 2, 4, 2, c); cv.p(x + 5, fy - 3, c)
    elif art == 'flaschen':
        for k, c in enumerate((hexc('3a6a3a'), hexc('6a4a1a'), hexc('3a6a3a'))):
            cv.rect(x + k * 3, fy - 6, 2, 6, c); cv.p(x + k * 3, fy - 8, c); cv.p(x + k * 3, fy - 7, c)
            cv.p(x + k * 3 + 1, fy - 5, heller(c, 60))
    elif art == 'waesche':
        cs = [hexc('c8c0b0'), hexc('8a3a2a'), hexc('3a5a7a')]
        for k in range(rng.randint(2, 3)):
            cv.hline(x + k, fy - 1 - k, 9 - 2 * k, cs[k % 3]); cv.hline(x + k + 1, fy - 2 - k, 6 - 2 * k, cs[(k + 1) % 3])
    elif art == 'mausloch':
        cv.rect(x + 1, fy - 3, 3, 3, (18, 12, 10)); cv.p(x + 2, fy - 4, (18, 12, 10))
    elif art == 'koffer':
        cc = rng.choice([hexc('8a3a2a'), hexc('3a5a7a'), hexc('6a6a3a')])
        cv.rect(x, fy - 9, 12, 9, cc); cv.hline(x, fy - 9, 12, heller(cc, 40)); cv.outline(x, fy - 9, 12, 9, dunkler(cc, .6))
        cv.hline(x + 4, fy - 10, 4, P['iron'][2])


def topf(cv, x, fy, rng, gross=False, vertrocknet=None):
    pc = rng.choice([hexc('a0522d'), hexc('7a7a7a'), hexc('3a5a7a')])
    s = 2 if gross else 1
    cv.rect(x, fy - 6 * s, 6 * s, 6 * s, pc); cv.hline(x - 1, fy - 6 * s - 1, 6 * s + 2, heller(pc))
    blaetter = ((2, -8), (3, -9), (1, -10), (4, -11), (2, -12), (5, -9), (0, -9), (3, -13), (1, -14))
    if gross:
        blaetter = tuple((dx * 2 + (k % 2), dy * 2 + 6) for k, (dx, dy) in enumerate(blaetter)) + \
            ((6, -20), (8, -18), (9, -14), (-1, -16), (3, -24), (5, -22))
    trocken = rng.random() < .4 if vertrocknet is None else vertrocknet
    for k, (dx, dy) in enumerate(blaetter):
        c1, c2 = (hexc('8a7a3a'), hexc('9a8a4a')) if trocken and k % 3 == 0 else (hexc('4a7a3a'), hexc('5e9a48'))
        cv.p(x + dx, fy + dy, c1); cv.p(x + dx + 1, fy + dy, c2)
        if gross:
            cv.p(x + dx, fy + dy - 1, c2)


def garderobe(cv, x, y, rng):
    cv.hline(x, y, 12, P['wood'][3]); cv.hline(x, y + 1, 12, P['wood_dark'][1])
    for k in (2, 6, 10):
        cv.p(x + k, y + 2, P['metal'][2])
    if rng.random() < .6:
        hc = rng.choice([hexc('5a4030'), hexc('2a2a2a'), hexc('8a6a3a')])
        cv.rect(x + 3, y + 3, 6, 2, hc); cv.rect(x + 4, y + 1, 4, 2, hc)
    if rng.random() < .6:
        jc = rng.choice([hexc('3a4a6a'), hexc('6a3a2a'), hexc('5a6a3a')])
        cv.rect(x + 9, y + 3, 4, 13, jc); cv.vline(x + 12, y + 3, 13, dunkler(jc, .7))


def schrank(cv, x, fy, rng, h=44, offen=None):
    W = P['wood']; D = P['wood_dark']
    cv.rect(x, fy - h, 18, h, W[2]); cv.outline(x, fy - h, 18, h, D[2]); cv.hline(x - 1, fy - h - 1, 20, W[4])
    cv.vline(x + 9, fy - h + 2, h - 8, D[2])
    cv.outline(x + 2, fy - h + 3, 6, h - 12, W[1]); cv.outline(x + 11, fy - h + 3, 6, h - 12, W[1])
    cv.p(x + 7, fy - h // 2, P['metal'][2]); cv.p(x + 11, fy - h // 2, P['metal'][2])
    cv.rect(x + 1, fy - 4, 16, 4, D[1])
    koffer, spalt = rng.random() < 0.6, rng.random() < 0.35
    if koffer:
        cc = rng.choice([hexc('8a3a2a'), hexc('3a5a7a'), hexc('6a6a3a')])
        cv.rect(x + 3, fy - h - 8, 12, 7, cc); cv.hline(x + 3, fy - h - 8, 12, heller(cc, 40)); cv.hline(x + 7, fy - h - 9, 4, P['iron'][2])
    if offen if offen is not None else spalt:
        cv.vline(x + 10, fy - h + 2, h - 8, P['iron'][0])


def stuhl(cv, x, fy, rng, spiegel=False, umgekippt=False):
    W = P['wood']
    jacke = rng.random() < 0.5
    jc = rng.choice([hexc('3a4a6a'), hexc('6a3a2a'), hexc('4a5a3a')])
    if umgekippt:
        cv.rect(x - 4, fy - 3, 26, 2, W[2]); cv.rect(x + 6, fy - 11, 2, 10, W[3]); cv.rect(x + 14, fy - 9, 2, 8, W[1])
        return
    cv.rect(x, fy - 12, 10, 2, W[3])
    bx = x if not spiegel else x + 8
    cv.rect(bx, fy - 26, 2, 26, W[2]); cv.hline(bx, fy - 26, 2, W[4])
    cv.rect(x + (8 if not spiegel else 0), fy - 10, 2, 10, W[1]); cv.rect(bx, fy - 10, 2, 10, W[2])
    for k in range(fy - 24, fy - 13, 4):
        cv.p(bx + (1 if not spiegel else 0), k, W[1])
    if jacke:
        cv.rect(bx - 1, fy - 25, 4, 14, jc); cv.vline(bx + 2, fy - 25, 14, dunkler(jc, .7))


def sessel(cv, x, fy, rng, spiegel=False):
    c = rng.choice([hexc('6a3a2a'), hexc('3a5a4a'), hexc('5a4a6a'), hexc('7a6a3a')])
    d, h = dunkler(c), heller(c, 25)
    lehne_x = x if not spiegel else x + 16
    cv.rect(lehne_x, fy - 24, 6, 20, c); cv.vline(lehne_x + (5 if not spiegel else 0), fy - 24, 20, d); cv.hline(lehne_x, fy - 24, 6, h)
    cv.rect(x + 2, fy - 12, 18, 7, c); cv.hline(x + 2, fy - 12, 18, h)
    arm_x = x + 18 if not spiegel else x
    cv.rect(arm_x, fy - 15, 4, 10, d); cv.hline(arm_x, fy - 15, 4, h)
    cv.rect(x + 2, fy - 5, 2, 5, P['wood_dark'][1]); cv.rect(x + 18, fy - 5, 2, 5, P['wood_dark'][1])


def bild(cv, x, y, rng, schief=None):
    art = rng.choice(['berg', 'hirsch', 'meer', 'blume', 'portrait'])
    w, h = (16, 12) if art != 'portrait' else (10, 13)
    fr = rng.choice([P['wood_dark'][2], hexc('b08a3a'), P['iron'][2]])
    cv.rect(x, y, w, h, fr)
    ix, iy, iw, ih = x + 1, y + 1, w - 2, h - 2
    if art in ('berg', 'hirsch'):
        cv.rect(ix, iy, iw, ih, hexc('8ab0c0'))
        for i in range(iw):
            peak = abs(i - iw // 2)
            for j in range(ih):
                if j > 3 + peak * 0.8:
                    cv.p(ix + i, iy + j, hexc('5a7a6a') if j > ih - 3 else hexc('6a7a8a'))
        if art == 'hirsch':
            for (dx, dy) in ((4, 6), (5, 6), (6, 6), (7, 6), (4, 7), (5, 7), (6, 7), (7, 7), (8, 5), (4, 8), (7, 8), (8, 4), (9, 3)):
                cv.p(ix + dx, iy + dy, hexc('6a4a2a'))
    elif art == 'meer':
        cv.rect(ix, iy, iw, ih // 2, hexc('e0b080')); cv.rect(ix, iy + ih // 2, iw, ih - ih // 2, hexc('3a6a9a'))
        cv.rect(ix + 9, iy + 2, 3, 3, hexc('f0d060')); cv.vline(ix + 5, iy + 1, 5, hexc('3a2a1a')); cv.rect(ix + 3, iy + 2, 2, 3, WEISS[3])
    elif art == 'blume':
        cv.rect(ix, iy, iw, ih, hexc('d8ccb0')); cv.vline(ix + 7, iy + 4, 6, hexc('4a7a3a'))
        for dx_, dy_ in ((0, -1), (1, 0), (-1, 0), (0, 1)):
            cv.p(ix + 7 + dx_, iy + 3 + dy_, hexc('c84a4a'))
        cv.p(ix + 7, iy + 3, hexc('f0d060'))
    else:
        cv.rect(ix, iy, iw, ih, hexc('4a5a4a')); cv.rect(ix + 3, iy + 2, 3, 4, P['skin'][1]); cv.rect(ix + 2, iy + 6, 5, 5, hexc('2a2a3a'))
        cv.hline(ix + 3, iy + 2, 3, hexc('3a2a1a'))
    if schief if schief is not None else rng.random() < 0.3:
        cv.p(x - 1, y + h, fr); cv.p(x + w, y - 1, fr)
    cv.p(x + w // 2, y - 2, P['iron'][3])


def fenster(cv, x, y, w, h, rng, vorhang, vernagelt=False):
    I = P['wood_dark']
    cv.rect(x - 2, y - 2, w + 4, h + 4, I[2])
    S = P['sky']
    for j in range(h):
        cv.hline(x, y + j, w, S[min(4, 1 + j * 4 // h)])
    for i in range(w):
        hy = int(h * 0.65 + 2 * math.sin((i + x) / 5))
        for j in range(hy, h):
            cv.p(x + i, y + j, hexc('3a5a4a') if j > hy + 1 else hexc('4a6e58'))
    cv.vline(x + w // 2, y, h, I[1]); cv.hline(x, y + h // 2, w, I[1])
    cv.hline(x - 3, y + h + 2, w + 6, P['wood'][3])
    cv.p(x + 2, y + 2, S[4]); cv.p(x + 3, y + 3, S[4]); cv.p(x + w // 2 + 2, y + h // 2 + 2, S[4])
    if vernagelt:
        brett_vernagelt(cv, x - 3, y + 3, w + 6, 3); brett_vernagelt(cv, x - 3, y + h - 8, w + 6, -2)
    C = vorhang
    cv.hline(x - 4, y - 4, w + 8, P['iron'][3])
    for seite in (0, 1):
        cw = 5
        cx = x - 4 if seite == 0 else x + w - 1
        for i in range(cw):
            for j in range(-3, h + 3):
                if j > h - 6 and ((i if seite == 0 else cw - 1 - i) > 2 + (j - h + 6) // 2):
                    continue
                cv.p(cx + i, y + j, C[2] if i % 2 == 0 else C[1])
    return [] if vernagelt else [(x + w // 2, y + h // 2, 11, (170, 210, 220))]


def deckenlampe(cv, x, oben, rng, an=True):
    art = rng.choice(['birne', 'schirm', 'schirm'])
    farbe = rng.choice([hexc('3a6a5a'), hexc('8a3a2a'), hexc('c0a060')])
    cv.vline(x, oben, 6, P['iron'][1])
    gluehen = P['fire'][4] if an else (70, 66, 60)
    if art == 'birne':
        cv.rect(x - 1, oben + 6, 3, 2, P['iron'][3])
        cv.rect(x - 1, oben + 8, 3, 3, gluehen, leuchtet=an); cv.p(x, oben + 11, P['fire'][3] if an else (50, 48, 44), leuchtet=an)
        return [(x, oben + 9, 40, (255, 210, 140))] if an else []
    for k in range(4):
        cv.hline(x - 2 - k, oben + 6 + k, 5 + 2 * k, farbe)
    for i in range(x - 4, x + 5):
        cv.p(i, oben + 10, gluehen, leuchtet=an)
    return [(x, oben + 11, 40, (255, 205, 130))] if an else []


def eimer_tropfen(cv, x, fy, oben):
    M = P['metal']
    cv.rect(x, fy - 7, 8, 7, M[1]); cv.vline(x, fy - 7, 7, M[0]); cv.hline(x - 1, fy - 8, 10, M[2])
    cv.hline(x + 1, fy - 7, 6, hexc('5a8aa8'))
    cv.p(x + 4, fy - 14, hexc('8ac0d8')); cv.p(x + 4, fy - 13, hexc('5a8aa8')); cv.p(x + 4, oben + 1, hexc('8ac0d8'))
    for i in range(-4, 5):
        cv.shade(x + 4 + i, oben, 0.7); cv.shade(x + 4 + i // 2, oben + 1, 0.8)


def kakerlake(cv, x, y):
    c = hexc('3a2010')
    cv.hline(x, y, 3, c); cv.p(x + 3, y, hexc('5a3018')); cv.p(x - 1, y + 1, c); cv.p(x + 1, y + 1, c); cv.p(x + 3, y + 1, c)


def teppich(cv, x, fy, w, ramp):
    cv.hline(x, fy - 1, w, ramp[2])
    for i in range(x, x + w, 3):
        cv.p(i, fy - 1, ramp[1])
    cv.p(x - 1, fy - 1, ramp[3]); cv.p(x + w, fy - 1, ramp[3])


# ---------- Rezeption ----------

def tresen(cv, x, fy, w, rng):
    W = P['wood']; D = P['wood_dark']
    h = 26
    cv.rect(x, fy - h, w, h, W[2])
    for i in range(x + 3, x + w - 2, 7):
        cv.outline(i, fy - h + 5, 5, h - 9, W[1]); cv.vline(i + 1, fy - h + 6, h - 11, W[3])
    cv.rect(x - 2, fy - h - 3, w + 4, 3, W[4]); cv.hline(x - 2, fy - h - 1, w + 4, D[2]); cv.hline(x - 2, fy - h - 3, w + 4, heller(W[4], 20))
    cv.rect(x, fy - 3, w, 3, D[1])
    return fy - h - 3


def klingel(cv, x, y):
    cv.hline(x, y - 1, 6, P['iron'][2]); cv.rect(x + 1, y - 4, 4, 3, hexc('c8a040')); cv.p(x + 2, y - 4, hexc('f0d070')); cv.p(x + 2, y - 5, P['iron'][3])


def gaestebuch(cv, x, y):
    cv.rect(x, y - 2, 9, 2, hexc('6a2a22')); cv.hline(x + 1, y - 3, 7, WEISS[3]); cv.p(x + 4, y - 3, WEISS[1])


def kasse(cv, x, y):
    cv.rect(x, y - 7, 10, 7, P['iron'][2]); cv.rect(x + 1, y - 10, 6, 3, P['iron'][3]); cv.rect(x + 2, y - 9, 4, 1, hexc('7ad07a'), leuchtet=True)
    for i in range(3):
        cv.p(x + 2 + i * 2, y - 5, P['metal'][2]); cv.p(x + 2 + i * 2, y - 3, P['metal'][2])


def schluesselbrett(cv, x, y, rng, haken=6):
    w = haken * 4 + 3
    cv.rect(x, y, w, 12, P['wood'][3]); cv.outline(x, y, w, 12, P['wood_dark'][2])
    for k in range(haken):
        hx = x + 2 + k * 4
        cv.p(hx + 1, y + 2, P['metal'][2])
        if rng.random() < 0.6:
            cv.vline(hx + 1, y + 3, 3, P['metal'][1]); cv.rect(hx, y + 6, 3, 3, rng.choice([hexc('b43c34'), hexc('3e5c94'), hexc('c8a040')]))


def schild(cv, x, y, w, h, grund, schrift, rng):
    cv.rect(x, y, w, h, grund); cv.outline(x, y, w, h, dunkler(grund, .6))
    for k in range(1, h - 2, 3):
        laenge = rng.randint(w // 3, w - 5)
        cv.hline(x + 2, y + 1 + k, laenge, schrift)


def sitzbank(cv, x, fy, w, rng):
    polster = rng.choice([hexc('7a3a2a'), hexc('3a5a6a'), hexc('5a6a3a')])
    cv.rect(x, fy - 10, w, 4, polster); cv.hline(x, fy - 10, w, heller(polster)); cv.rect(x, fy - 22, w, 10, dunkler(polster, .85))
    cv.hline(x, fy - 22, w, heller(polster)); cv.rect(x + 1, fy - 6, 2, 6, P['wood_dark'][1]); cv.rect(x + w - 3, fy - 6, 2, 6, P['wood_dark'][1])
    if rng.random() < 0.6:
        cv.rect(x + w // 2, fy - 13, 7, 3, rng.choice([hexc('d8c890'), hexc('a8c0c8')]))  # Zeitschrift


def prospektstaender(cv, x, fy, rng):
    cv.rect(x, fy - 34, 12, 34, P['wood_dark'][2]); cv.outline(x, fy - 34, 12, 34, P['wood_dark'][0])
    for k in range(4):
        cv.rect(x + 2, fy - 31 + k * 8, 8, 5, rng.choice([hexc('d8b040'), hexc('5a92a0'), hexc('c84a3a'), hexc('6a9a68')]))
        cv.hline(x + 2, fy - 31 + k * 8, 8, WEISS[3])


def uhr(cv, x, y):
    for i in range(-4, 5):
        for j in range(-4, 5):
            d = i * i + j * j
            if d <= 20:
                cv.p(x + i, y + j, P['iron'][1] if d > 12 else WEISS[3])
    cv.vline(x, y - 3, 3, P['iron'][0]); cv.hline(x, y, 3, P['iron'][0])


# ---------- Bad ----------

def toilette(cv, x, fy, spiegel=False):
    W = WEISS
    sx = x if not spiegel else x + 4
    cv.rect(sx, fy - 26, 8, 10, W[2]); cv.hline(sx, fy - 26, 8, W[3]); cv.p(sx + 3, fy - 24, P['metal'][2])  # Spuelkasten
    bx = x + (2 if not spiegel else 0)
    cv.rect(bx, fy - 14, 12, 4, W[3]); cv.rect(bx + 2, fy - 10, 8, 10, W[2]); cv.vline(bx + 9, fy - 10, 10, W[1])
    cv.hline(bx, fy - 15, 12, W[1])


def kabine(cv, x, fy, w, h, rng, offen=False):
    farbe = P['wood'][3]
    cv.vline(x, fy - h, h - 2, P['wood_dark'][2]); cv.rect(x + 1, fy - h, 2, h - 2, farbe)
    besetzt = rng.random() < .5
    if not offen:
        cv.rect(x + 3, fy - h + 2, w - 3, h - 6, farbe); cv.outline(x + 3, fy - h + 2, w - 3, h - 6, P['wood'][1])
        cv.p(x + 5, fy - h // 2, P['metal'][2]); cv.rect(x + w - 5, fy - h + 5, 2, 2, hexc('c43c34') if besetzt else hexc('4a9a4a'))
    cv.hline(x, fy - h - 1, w + 2, P['metal'][1])


def waschbecken(cv, x, fy, mit_spiegel=True, kaputt=False):
    W = WEISS
    cv.rect(x + 5, fy - 18, 4, 18, W[1])
    cv.rect(x, fy - 24, 14, 6, W[3]); cv.hline(x, fy - 19, 14, W[1]); cv.rect(x + 2, fy - 23, 10, 2, W[1])
    cv.vline(x + 7, fy - 28, 4, P['metal'][2]); cv.hline(x + 5, fy - 28, 4, P['metal'][2])
    if mit_spiegel:
        y = fy - 46
        cv.rect(x, y, 14, 14, P['metal'][1]); cv.rect(x + 1, y + 1, 12, 12, hexc('a8c8d0'))
        cv.p(x + 3, y + 3, W[3]); cv.p(x + 4, y + 4, W[3]); cv.p(x + 8, y + 2, W[3])
        if kaputt:
            for k in range(8):
                cv.p(x + 4 + k, y + 2 + k + (k % 2), P['iron'][2])


def dusche(cv, x, fy, w, rng, vorhang):
    cv.rect(x, fy - 4, w, 4, WEISS[2]); cv.hline(x, fy - 4, w, WEISS[3])
    cv.vline(x + w - 4, fy - 62, 58, P['metal'][1]); cv.rect(x + w - 9, fy - 62, 6, 3, P['metal'][2])
    for k in range(3):
        cv.p(x + w - 8 + k * 2, fy - 58, hexc('8ac0d8'))
    cv.hline(x, fy - 66, w, P['metal'][2])
    for i in range(w // 2 + 2):
        for j in range(fy - 65, fy - 8):
            cv.p(x + i, j, vorhang[2] if i % 3 else vorhang[1])
    for j in range(fy - 65, fy - 8, 9):
        cv.p(x + w // 2 + 2, j, vorhang[3])


def handtuchhalter(cv, x, y, rng):
    cv.hline(x, y, 14, P['metal'][2])
    for k in range(2):
        c = rng.choice([hexc('d8c890'), hexc('a8c0c8'), hexc('c87060'), WEISS[3]])
        cv.rect(x + 1 + k * 7, y + 1, 5, 11, c); cv.vline(x + 5 + k * 7, y + 1, 11, dunkler(c, .8))


# ---------- Abstellraum ----------

def regal(cv, x, fy, w, h, rng, voll=1.0):
    D = P['wood_dark']; W = P['wood']
    cv.rect(x, fy - h, 2, h, D[2]); cv.rect(x + w - 2, fy - h, 2, h, D[2])
    for b in range(fy - h + 2, fy, 14):
        cv.hline(x, b + 10, w, W[3]); cv.hline(x, b + 11, w, D[1])
        i = x + 3
        while i < x + w - 6:
            if rng.random() < voll:
                art = rng.choice(['dose', 'karton', 'flasche', 'rolle'])
                if art == 'dose':
                    c = rng.choice([hexc('8a3a2a'), hexc('3a5a7a'), hexc('c8a040'), P['metal'][1]])
                    cv.rect(i, b + 4, 4, 6, c); cv.hline(i, b + 4, 4, heller(c, 40)); i += 5
                elif art == 'karton':
                    cw = rng.randint(6, 9)
                    cv.rect(i, b + 3, cw, 7, hexc('a8845a')); cv.hline(i, b + 3, cw, hexc('c8a470')); cv.vline(i + cw // 2, b + 3, 2, hexc('d8c8a0')); i += cw + 1
                elif art == 'flasche':
                    c = rng.choice([hexc('3a6a3a'), WEISS[2], hexc('4a8ab0')])
                    cv.rect(i, b + 3, 3, 7, c); cv.p(i + 1, b + 2, c); i += 4
                else:
                    cv.rect(i, b + 5, 6, 5, WEISS[3]); cv.vline(i + 3, b + 5, 5, WEISS[1]); i += 7
            else:
                i += 6


def kisten(cv, x, fy, rng, n=3):
    for k in range(n):
        kw, kh = rng.randint(10, 14), rng.randint(8, 11)
        kx = x + (k % 2) * 6 + (k // 2) * 14
        ky = fy - kh - (k % 2) * 10
        cv.rect(kx, ky, kw, kh, hexc('a8845a')); cv.outline(kx, ky, kw, kh, hexc('6a4a2a'))
        cv.hline(kx, ky, kw, hexc('c8a470')); cv.hline(kx + 2, ky + kh // 2, kw - 4, hexc('d8c8a0'))


def mopp_eimer(cv, x, fy):
    cv.rect(x, fy - 8, 9, 8, hexc('c8a040')); cv.hline(x - 1, fy - 9, 11, hexc('e0c060')); cv.hline(x + 1, fy - 8, 7, hexc('5a7a8a'))
    for k in range(34):
        cv.p(x + 6 + k // 6, fy - 10 - k, P['wood'][3])
    for i in range(5):
        cv.vline(x + 3 + i, fy - 12, 4 + i % 2, WEISS[1])


def farbeimer(cv, x, fy, rng):
    for k in range(rng.randint(2, 3)):
        c = rng.choice([hexc('c84a3a'), hexc('3a7a9a'), hexc('d8c890'), WEISS[2]])
        cv.rect(x + k * 7, fy - 7, 6, 7, P['metal'][1]); cv.rect(x + k * 7, fy - 5, 6, 3, c); cv.hline(x + k * 7, fy - 7, 6, P['metal'][2])
        cv.p(x + k * 7 + 2, fy - 8, c)


def leiter(cv, x, fy, h=46):
    W = P['wood_light']
    for j in range(h):
        cv.p(x + j // 8, fy - 1 - j, W[2]); cv.p(x + 9 + j // 8, fy - 1 - j, W[1])
    for j in range(5, h, 8):
        cv.hline(x + j // 8 + 1, fy - 1 - j, 8, W[3])


# ---------- Imbiss ----------

def imbisstheke(cv, x, fy, w, rng):
    oben = tresen(cv, x, fy, w, rng)
    cv.rect(x, fy - 22, w, 4, hexc('b43c34'))
    for i in range(x, x + w, 6):
        cv.rect(i, fy - 22, 3, 4, WEISS[3])
    return oben


def fritteuse(cv, x, y, an=True):
    cv.rect(x, y - 10, 14, 10, P['metal'][1]); cv.outline(x, y - 10, 14, 10, P['metal'][0])
    cv.rect(x + 2, y - 9, 10, 3, hexc('c8a040') if an else hexc('5a4a2a'))
    cv.vline(x + 12, y - 16, 6, P['iron'][2]); cv.hline(x + 6, y - 16, 7, P['iron'][2])
    if an:
        for k in range(3):
            cv.p(x + 4 + k * 3, y - 13 - k, WEISS[2]); cv.p(x + 5 + k * 3, y - 15 - k, WEISS[1])


def kuehlschrank(cv, x, fy):
    cv.rect(x, fy - 52, 18, 52, WEISS[2]); cv.outline(x, fy - 52, 18, 52, WEISS[0]); cv.hline(x + 1, fy - 34, 16, WEISS[0])
    cv.vline(x + 15, fy - 48, 10, P['metal'][1]); cv.vline(x + 15, fy - 30, 14, P['metal'][1]); cv.vline(x + 1, fy - 51, 50, WEISS[3])
    cv.rect(x + 4, fy - 46, 4, 4, hexc('c84a3a')); cv.rect(x + 8, fy - 25, 3, 4, hexc('d8b040'))


def menuetafel(cv, x, y, w, rng):
    cv.rect(x, y, w, 20, hexc('2a3a30')); cv.outline(x, y, w, 20, P['wood'][2])
    for k in range(4):
        cv.hline(x + 3, y + 3 + k * 4, rng.randint(w // 3, w - 10), WEISS[2])
        cv.hline(x + w - 7, y + 3 + k * 4, 4, hexc('f0d060'))


def hocker(cv, x, fy, rng):
    c = rng.choice([hexc('b43c34'), hexc('3a5a7a')])
    cv.rect(x, fy - 18, 10, 3, c); cv.hline(x, fy - 18, 10, heller(c, 40))
    cv.vline(x + 4, fy - 15, 15, P['metal'][1]); cv.vline(x + 5, fy - 15, 15, P['metal'][0]); cv.hline(x + 1, fy - 1, 8, P['metal'][1])


def tischchen(cv, x, fy, w, rng):
    cv.rect(x, fy - 16, w, 2, P['wood'][3]); cv.hline(x, fy - 14, w, P['wood_dark'][2])
    cv.vline(x + w // 2, fy - 14, 14, P['wood_dark'][2]); cv.hline(x + w // 2 - 3, fy - 1, 7, P['wood_dark'][1])
    if rng.random() < 0.7:
        cv.rect(x + 2, fy - 19, 4, 3, WEISS[3]); cv.p(x + 6, fy - 18, WEISS[2])  # Tasse
    if rng.random() < 0.5:
        cv.rect(x + w - 8, fy - 17, 7, 1, WEISS[2]); cv.rect(x + w - 7, fy - 18, 4, 1, hexc('c8a040'))  # Teller mit Pommes


# ---------- Planungsbuero ----------

def zeichentisch(cv, x, fy, rng, spiegel=False):
    D = P['wood_dark']
    cv.vline(x + 4, fy - 22, 22, D[2]); cv.vline(x + 22, fy - 22, 22, D[2]); cv.hline(x + 2, fy - 1, 23, D[1])
    for k in range(26):
        dy = k * 8 // 26
        yy = fy - 24 - (dy if not spiegel else 8 - dy)
        cv.p(x + k, yy, P['wood_light'][3]); cv.p(x + k, yy + 1, P['wood_light'][2]); cv.p(x + k, yy + 2, D[1])
        if 3 < k < 22:
            cv.p(x + k, yy - 1, hexc('dce8f0') if k % 5 else hexc('4a7ab0'))
    tischlampe(cv, x + (24 if not spiegel else 2), fy - 30, rng, an=True)


def aktenschrank(cv, x, fy, rng, h=40):
    c = rng.choice([hexc('6a7a6a'), hexc('7a7a84'), hexc('8a7a5a')])
    cv.rect(x, fy - h, 16, h, c); cv.outline(x, fy - h, 16, h, dunkler(c, .6))
    for k in range(4):
        y = fy - h + 2 + k * (h // 4)
        cv.outline(x + 2, y, 12, h // 4 - 2, dunkler(c, .8)); cv.hline(x + 6, y + 3, 4, P['metal'][2])
    if rng.random() < .7:
        cv.rect(x + 2, fy - h - 6, 12, 6, hexc('d8c8a0')); cv.hline(x + 2, fy - h - 4, 12, hexc('b8a880'))


def bauplan_wand(cv, x, y, rng, w=26, h=18):
    cv.rect(x, y, w, h, hexc('3a5a8a'))
    for i in range(2, w - 2, 4):
        cv.vline(x + i, y + 2, h - 4, hexc('5a7aaa'))
    for k in range(3):
        bx, by = x + 3 + k * 7, y + h - 5 - k * 3
        cv.outline(bx, by, 6, 4 + k * 3 - k, hexc('dce8f0'))
    cv.hline(x + 3, y + 3, w - 6, hexc('dce8f0'))
    for (dx, dy) in ((0, 0), (w - 1, 0)):
        cv.p(x + dx, y + dy, hexc('c84a3a'))


def schreibtisch(cv, x, fy, w, rng):
    W = P['wood']
    cv.rect(x, fy - 20, w, 3, W[3]); cv.hline(x, fy - 20, w, W[4])
    cv.rect(x + 1, fy - 17, 12, 17, W[2]); cv.outline(x + 2, fy - 15, 10, 6, W[1]); cv.outline(x + 2, fy - 8, 10, 6, W[1])
    cv.rect(x + w - 3, fy - 17, 2, 17, W[1])
    cv.rect(x + 16, fy - 23, 9, 3, WEISS[2]); cv.rect(x + 17, fy - 25, 7, 2, WEISS[3])  # Papierstapel
    if rng.random() < .6:
        cv.rect(x + w - 10, fy - 25, 4, 5, hexc('3a3a3a')); cv.p(x + w - 7, fy - 23, hexc('3a3a3a'))  # Kaffeebecher


# ---------- Technikraum (Stufe 0.7b, Emre 13.12.2026) ----------

def generator(cv, x, fy, rng, an=True, effizient=False):
    """Diesel-Generator 34 px: Gehaeuse mit Schlitzen, Auspuff, gelber Blitz, Kontrolllampe.
    Effizienz-Stufe (0.8): gruenes Gehaeuse statt grauem."""
    g = [hexc(c) for c in ('1f4a2e', '2f6e45', '3f8f5a', '62b07c')] if effizient else P['steel']
    cv.rect(x, fy - 26, 34, 26, g[1]); cv.outline(x, fy - 26, 34, 26, g[0])
    cv.hline(x + 1, fy - 25, 32, g[3]); cv.rect(x + 2, fy - 3, 30, 2, P['iron'][1])
    for i in range(4):
        cv.hline(x + 4, fy - 21 + i * 4, 14, g[0])
    cv.rect(x + 28, fy - 36, 3, 10, P['iron'][2]); cv.p(x + 28, fy - 37, P['iron'][3])
    gelb = hexc('f4d03f')
    for dy, dx0, n in ((0, 24, 3), (1, 23, 3), (2, 22, 3), (3, 21, 5), (4, 23, 3), (5, 23, 2), (6, 22, 2), (7, 22, 1)):
        cv.hline(x + dx0, fy - 22 + dy, n, gelb)
    cv.p(x + 30, fy - 8, hexc('5ad05a') if an else hexc('3a3a3a'), leuchtet=an)


def heizkoerper(cv, x, fy, kaputt=False):
    """Rippenheizkoerper 26 px an der Wand mit Ventil und zwei Rohren in den Boden (Paket Heizarten)."""
    w = P['white']
    for rx in (x + 2, x + 23):
        cv.vline(rx, fy - 5, 5, P['metal'][1])
    cv.rect(x, fy - 25, 26, 20, w[0])
    for i in range(5):
        cv.rect(x + 1 + i * 5, fy - 24, 4, 18, w[2]); cv.vline(x + 1 + i * 5, fy - 24, 18, w[3])
        cv.hline(x + 1 + i * 5, fy - 24, 4, w[3])
    cv.hline(x, fy - 21, 26, w[1]); cv.hline(x, fy - 9, 26, w[1])
    cv.rect(x + 26, fy - 24, 3, 4, hexc('b43c34') if not kaputt else P['iron'][3])
    if kaputt:  # Rost und Tropfen
        for dx, dy in ((4, 12), (9, 15), (17, 11), (20, 17)):
            cv.p(x + dx, fy - dy, hexc('8a4a24'))
        cv.p(x + 12, fy - 3, hexc('5a92c0')); cv.hline(x + 9, fy - 1, 7, hexc('5a92c0'))


def oeltank(cv, x, fy, breite, stufe='neu'):
    """Liegender Stahltank mit Fuellrohr, Fuellstand und Auffangwanne."""
    t = [hexc(c) for c in ('2e2a24', '4c4438', '6b5f4c', '8d7f66', 'aa9c82')]
    hoehe, oben = 38, fy - 48
    for j in range(hoehe):  # runde Enden, Licht von oben
        rund = min(j, hoehe - 1 - j)
        ein = max(0, 5 - rund) if rund < 5 else 0
        cv.hline(x + ein, oben + j, breite - 2 * ein, t[4 if 3 < j < 7 else 3 if j < 14 else 2 if j < 28 else 1])
        cv.p(x + ein, oben + j, t[0]); cv.p(x + breite - 1 - ein, oben + j, t[0])
    cv.hline(x + 5, oben, breite - 10, t[0]); cv.hline(x + 5, oben + hoehe - 1, breite - 10, t[0])
    for bx in range(x + 14, x + breite - 6, 18):  # Schweissnaehte
        cv.vline(bx, oben + 1, hoehe - 2, t[1])
    cv.rect(x + 8, oben - 7, 5, 7, P['iron'][2]); cv.rect(x + 7, oben - 9, 7, 3, hexc('b43c34'))  # Fuellstutzen
    cv.rect(x + breite - 12, oben + 8, 4, 20, P['iron'][0]); cv.rect(x + breite - 11, oben + 14, 2, 13, hexc('e0a030'))
    for fx in (x + 7, x + breite - 13):  # Fuesse
        cv.rect(fx, fy - 10, 6, 6, P['iron'][2])
    cv.rect(x, fy - 5, breite, 5, P['concrete'][2]); cv.hline(x, fy - 5, breite, P['concrete'][3]); cv.outline(x, fy - 5, breite, 5, P['concrete'][0])
    if stufe in ('verwittert', 'kaputt'):
        for dx, dy, n in ((10, 20, 4), (24, 26, 6), (32, 15, 3)):
            if dx + n < breite - 13:
                cv.hline(x + dx, oben + dy, n, hexc('8a4a24')); cv.hline(x + dx + 1, oben + dy + 1, n - 1, hexc('6a3418'))
    if stufe == 'kaputt':
        cv.vline(x + 26, oben + 28, 15, hexc('1a1410')); cv.hline(x + 18, fy - 6, 18, hexc('1a1410'))


def trafo(cv, x, fy, breite, stufe='neu'):
    """Transformator: grauer Kessel mit Kuehlrippen auf Schienen, oben drei Isolatoren mit Kabeln zur Decke."""
    t = [hexc(c) for c in ('26302f', '3c4c4c', '56696a', '74898a', '96aaaa')]
    hoehe, oben = 40, fy - 46
    cv.rect(x + 4, oben, breite - 8, hoehe, t[2]); cv.hline(x + 4, oben, breite - 8, t[4]); cv.hline(x + 4, oben + 1, breite - 8, t[3])
    for rx in range(x + 7, x + breite - 9, 5):  # Kuehlrippen
        cv.rect(rx, oben + 7, 3, hoehe - 12, t[3]); cv.vline(rx + 2, oben + 7, hoehe - 12, t[1]); cv.p(rx, oben + 7, t[4])
    cv.outline(x + 4, oben, breite - 8, hoehe, t[0])
    keramik = [hexc(c) for c in ('6a3a22', '9a5a34', 'c88654')]
    for i in range(3):  # Isolatoren, Kabel nach oben
        ix = x + breite // 4 + i * breite // 4
        for j in range(4):
            cv.hline(ix - (3 if j % 2 == 0 else 2), oben - 2 - j * 2, 7 if j % 2 == 0 else 5, keramik[1])
            cv.hline(ix - 2, oben - 3 - j * 2, 4, keramik[2 if j % 2 else 0])
        if stufe != 'kaputt' or i != 1:
            cv.vline(ix, 0, oben - 9, hexc('e0b040')); cv.vline(ix + 1, 0, oben - 9, hexc('8a6420'))
    cv.rect(x + 8, fy - 6, 8, 4, t[0]); cv.rect(x + breite - 16, fy - 6, 8, 4, t[0])  # Rollen auf Schienen
    cv.hline(x, fy - 2, breite, P['iron'][2]); cv.hline(x, fy - 1, breite, P['iron'][0])
    if stufe in ('verwittert', 'kaputt'):
        for dx, dy, n in ((9, 30, 5), (28, 34, 7), (44, 12, 4)):
            cv.hline(x + dx, oben + dy, n, hexc('8a4a24')); cv.hline(x + dx + 1, oben + dy + 1, n - 1, hexc('6a3418'))
    if stufe == 'kaputt':  # Oel laeuft aus, Russ
        cv.vline(x + 30, oben + 33, 11, hexc('1a1410')); cv.hline(x + 22, fy - 3, 20, hexc('1a1410'))
        cv.rect(x + breite // 2 - 4, oben + 1, 9, 5, hexc('1e1c1a'))


def schaltschrank(cv, x, fy, breite, stufe='neu', an=True):
    """Hoher Schaltschrank mit Messuhr, Leuchten und Lueftungsschlitzen."""
    t = [hexc(c) for c in ('2c3236', '5c676e', '7d8a92', '9eabb2')]
    oben = fy - 50
    cv.rect(x, oben, breite, 48, t[2]); cv.vline(x + 1, oben + 1, 46, t[3]); cv.vline(x + breite - 2, oben + 1, 46, t[1])
    cv.rect(x + 5, oben + 5, 10, 8, hexc('f0ead8')); cv.outline(x + 5, oben + 5, 10, 8, t[0])
    for i in range(3):
        cv.p(x + 8 + i, oben + 10 - i, hexc('c03028'))
    for i, farbe in enumerate(('58c060', '58c060', 'e0b040')):
        cv.rect(x + 5 + i * 4, oben + 17, 2, 2, hexc(farbe) if an else t[0])
    cv.rect(x + breite - 6, oben + 24, 2, 6, t[0])
    for y in range(oben + 34, oben + 44, 3):
        cv.hline(x + 4, y, breite - 8, t[0])
    cv.outline(x, oben, breite, 48, t[0]); cv.rect(x + 1, fy - 2, breite - 2, 2, P['iron'][0])
    if stufe in ('verwittert', 'kaputt'):
        cv.hline(x + 3, oben + 30, 5, hexc('8a4a24')); cv.hline(x + 11, oben + 45, 6, hexc('8a4a24'))


def blitzschild(cv, x, y):
    """Warndreieck 15 px mit Blitz: Hochspannung."""
    gelb, rand = hexc('f0c040'), hexc('2a2418')
    for j in range(13):
        b = 1 + j
        cv.hline(x + 7 - b // 2, y + j, b, gelb)
        cv.p(x + 7 - b // 2, y + j, rand); cv.p(x + 7 - b // 2 + b - 1, y + j, rand)
    cv.hline(x + 1, y + 12, 13, rand)
    for dx, dy in ((8, 4), (7, 5), (7, 6), (6, 7), (7, 7), (8, 7), (7, 8), (7, 9), (6, 10)):
        cv.p(x + dx, y + dy, rand)


def gefahrschild(cv, x, y):
    """Warndreieck 15 px mit Flamme: hier lagert Heizoel."""
    gelb, rand = hexc('f0c040'), hexc('2a2418')
    for j in range(13):
        b = 1 + j
        cv.hline(x + 7 - b // 2, y + j, b + (1 - b % 2), rand if j in (0, 12) else gelb)
        cv.p(x + 7 - b // 2, y + j, rand); cv.p(x + 7 + b // 2, y + j, rand)
    cv.rect(x + 6, y + 6, 3, 4, rand); cv.p(x + 7, y + 5, rand); cv.p(x + 7, y + 4, rand)


def router(cv, x, fy):
    """Netzwerkschrank 20 px mit Router, Antennen und Lämpchen (Internet 1)."""
    s = P['steel']
    cv.rect(x, fy - 34, 20, 34, s[1]); cv.outline(x, fy - 34, 20, 34, s[0]); cv.hline(x + 1, fy - 33, 18, s[3])
    for i in range(3):
        y = fy - 28 + i * 9
        cv.rect(x + 3, y, 14, 5, P['iron'][1])
        for k, farbe in enumerate(('5ad05a', '5ad05a', 'f0c040')):
            cv.p(x + 5 + k * 3, y + 2, hexc(farbe), leuchtet=True)
    cv.vline(x + 4, fy - 44, 10, P['iron'][3]); cv.vline(x + 15, fy - 44, 10, P['iron'][3])
    cv.vline(x + 10, 0, fy - 34, hexc('4a7ab0'))


def oelkessel(cv, x, fy):
    """Oelkessel 52 px: roter Kessel mit Brenner, Sichtfenster, Thermometer und Abgasrohr."""
    r = [hexc(c) for c in ('4a1812', '7a2a20', 'a03c2c', 'c65a44')]
    cv.rect(x + 8, 0, 6, fy - 42, P['iron'][2]); cv.vline(x + 9, 0, fy - 42, P['iron'][4])
    cv.rect(x, fy - 42, 32, 39, r[2]); cv.outline(x, fy - 42, 32, 39, r[0]); cv.hline(x + 1, fy - 41, 30, r[3]); cv.vline(x + 1, fy - 40, 36, r[3])
    cv.rect(x + 2, fy - 3, 28, 3, P['iron'][1])
    cv.rect(x + 7, fy - 27, 16, 13, P['iron'][1]); cv.outline(x + 7, fy - 27, 16, 13, P['iron'][3])
    for i, h in enumerate((3, 6, 8, 5, 7, 4)):  # Flamme im Sichtfenster
        cv.rect(x + 9 + i * 2, fy - 16 - h, 2, h, P['fire'][3 if i % 2 else 2], leuchtet=True)
    cv.rect(x + 20, fy - 38, 7, 7, P['white'][3]); cv.outline(x + 20, fy - 38, 7, 7, P['iron'][2]); cv.vline(x + 23, fy - 36, 3, hexc('c03020'))
    cv.rect(x + 32, fy - 20, 12, 10, P['steel'][2]); cv.outline(x + 32, fy - 20, 12, 10, P['steel'][0]); cv.p(x + 41, fy - 17, hexc('5ad05a'), leuchtet=True)
    cv.hline(x + 44, fy - 14, 8, hexc('c08848')); cv.vline(x + 51, fy - 14, 14, hexc('c08848'))
    cv.rect(x + 32, fy - 37, 14, 3, hexc('c4603c')); cv.rect(x + 32, fy - 31, 14, 3, hexc('4a7ab0'))  # Vorlauf rot, Ruecklauf blau


def gaskessel(cv, x, fy):
    """Gaskessel 22 px: weisses Wandgeraet mit blauer Flamme, gelbes Gasrohr mit Hahn."""
    w = P['white']
    cv.rect(x + 8, 0, 5, fy - 50, P['metal'][1]); cv.vline(x + 8, 0, fy - 50, P['metal'][2])
    cv.rect(x, fy - 50, 22, 34, w[2]); cv.outline(x, fy - 50, 22, 34, w[0]); cv.hline(x + 1, fy - 49, 20, w[3]); cv.vline(x + 1, fy - 48, 30, w[3])
    cv.rect(x + 6, fy - 42, 10, 7, P['iron'][0])
    for i in range(4):
        cv.rect(x + 7 + i * 2, fy - 38 - (i % 2), 1, 2 + (i % 2), hexc('6ab8ff'), leuchtet=True)
    cv.rect(x + 4, fy - 29, 8, 5, hexc('203a28')); cv.hline(x + 5, fy - 27, 5, hexc('6ae08a'))
    cv.p(x + 16, fy - 27, hexc('5ad05a'), leuchtet=True)
    g = hexc('e8c030')
    cv.rect(x + 4, fy - 16, 2, 16, g); cv.rect(x + 2, fy - 10, 6, 2, hexc('b43c34'))
    cv.rect(x + 11, fy - 16, 2, 16, hexc('c4603c')); cv.rect(x + 16, fy - 16, 2, 16, hexc('4a7ab0'))


def kanister(cv, x, fy):
    cv.rect(x, fy - 12, 9, 12, hexc('b43c34')); cv.outline(x, fy - 12, 9, 12, hexc('6e1a12'))
    cv.rect(x + 6, fy - 14, 2, 2, hexc('6e1a12'))


def wassertank(cv, x, fy, rng, pumpe_dabei=True):
    """Wassertank 26 px mit Fuellstrich, daneben (bis 0.7b) Pumpe und Rohr."""
    b = [hexc(c) for c in ('1d3d52', '2f5f7e', '3f7fa6', '6aa8cc')]
    cv.rect(x, fy - 52, 26, 52, b[2]); cv.outline(x, fy - 52, 26, 52, b[0])
    cv.rect(x + 2, fy - 50, 3, 48, b[3]); cv.hline(x + 1, fy - 40, 24, b[0]); cv.hline(x + 1, fy - 12, 24, b[0])
    cv.vline(x + 20, fy - 36, 22, hexc('bfe3f5'))  # Schauglas
    for t in range(0, 22, 5):
        cv.p(x + 21, fy - 36 + t, b[0])
    cv.rect(x + 26, fy - 8, 4, 3, P['metal'][0])
    if pumpe_dabei:
        pumpe(cv, x + 30, fy)


def pumpe(cv, x, fy, stark=False):
    """Pumpe 14 px (0.8): Motorblock mit Rohrstutzen; die starke Stufe bekommt ein blaues Typschild."""
    cv.rect(x, fy - 8, 3, 3, P['metal'][0])
    cv.rect(x + 2, fy - 14, 12, 14, P['metal'][1]); cv.outline(x + 2, fy - 14, 12, 14, P['metal'][0])
    cv.rect(x + 5, fy - 11, 6, 6, P['metal'][0])
    if stark:
        cv.rect(x + 5, fy - 4, 6, 2, hexc('3f7fa6'))


def schaltkasten(cv, x, y):
    cv.rect(x, y, 12, 16, P['concrete'][3]); cv.outline(x, y, 12, 16, P['concrete'][0])
    cv.rect(x + 3, y + 4, 6, 2, P['iron'][1]); cv.rect(x + 3, y + 9, 6, 2, P['iron'][1])
