"""Erzeugt das Ton-Grundpaket (Norman 22.12.2026) als WAV-Dateien nach godot/ton/.

Alle Töne entstehen hier per Programm (Sinus, Rauschen, Hüllkurven), daher keine Lizenzfragen. Sie sind bewusst schlicht
und lassen sich später einzeln durch bessere Aufnahmen ersetzen (gleicher Dateiname).
Aufruf: python3 werkzeuge/ton/toene.py
"""
import os
import wave

import numpy as np

RATE = 22050
ZIEL = os.path.join(os.path.dirname(__file__), "..", "..", "godot", "ton")
rng = np.random.default_rng(22122026)  # fester Startwert: gleiche Dateien bei jedem Lauf


def t(sek):
    return np.arange(int(RATE * sek)) / RATE


def huelle(n, an=0.005, ab=0.1):
    """Kurzer Anstieg, exponentielles Abklingen."""
    x = np.arange(n) / RATE
    h = np.minimum(1, x / max(an, 1e-4)) * np.exp(-x / ab)
    return h


def ton(freq, sek, ab=0.1, an=0.005, oberton=0.3):
    x = t(sek)
    s = np.sin(2 * np.pi * freq * x) + oberton * np.sin(2 * np.pi * 2 * freq * x)
    return s * huelle(len(x), an, ab)


def rauschen(sek):
    return rng.uniform(-1, 1, int(RATE * sek))


def tiefpass(s, staerke):
    """Einfacher Tiefpass (gleitender Mittelwert über staerke Proben, zweimal)."""
    k = np.ones(staerke) / staerke
    return np.convolve(np.convolve(s, k, "same"), k, "same")


def bandpass(s, tief, hoch):
    return tiefpass(s, tief) - tiefpass(s, hoch)


def folge(*teile, pause=0.0):
    luecke = np.zeros(int(RATE * pause))
    out = []
    for p in teile:
        out += [p, luecke]
    return np.concatenate(out)


def mischen(*teile):
    n = max(len(p) for p in teile)
    out = np.zeros(n)
    for p in teile:
        out[:len(p)] += p
    return out


def schleife(s, ueberblend=0.5):
    """Nahtlose Schleife: Ende in den Anfang überblenden."""
    n = int(RATE * ueberblend)
    rampe = np.linspace(0, 1, n)
    kopf = s[:n] * rampe + s[-n:] * (1 - rampe)
    return np.concatenate([kopf, s[n:-n]])


def schreiben(name, s, pegel=0.8):
    s = s / (np.max(np.abs(s)) + 1e-9) * pegel
    daten = (s * 32767).astype(np.int16)
    with wave.open(os.path.join(ZIEL, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(daten.tobytes())


def klick():
    return ton(1800, 0.04, ab=0.008, oberton=0.1) + 0.3 * rauschen(0.04) * huelle(int(RATE * 0.04), 0.001, 0.004)


def bauen():
    """Zwei Hammerschläge auf Holz."""
    def schlag():
        n = int(RATE * 0.18)
        return tiefpass(rauschen(0.18), 6) * huelle(n, 0.001, 0.02) + 0.6 * ton(180, 0.18, ab=0.04, oberton=0.5)
    return folge(schlag(), 0.8 * schlag(), pause=0.17)


def fertig():
    """Aufsteigender Dreiklang (Bau oder Forschung fertig)."""
    return folge(ton(523, 0.16, 0.12), ton(659, 0.16, 0.12), ton(784, 0.5, 0.25))


def geld():
    """Münzklang: zwei hohe Töne."""
    return folge(ton(1975, 0.07, 0.05, oberton=0.5), ton(2637, 0.35, 0.12, oberton=0.5))


def meldung():
    return ton(880, 0.35, 0.15, oberton=0.2)


def fehler():
    x = t(0.22)
    s = np.sign(np.sin(2 * np.pi * 150 * x)) * 0.5 + np.sin(2 * np.pi * 155 * x)
    return tiefpass(s, 4) * huelle(len(x), 0.005, 0.12)


def warnung():
    return folge(ton(988, 0.18, 0.3, oberton=0.4), ton(740, 0.3, 0.3, oberton=0.4), pause=0.02)


def einsturz():
    """Tiefes Grollen mit Krachen."""
    n = int(RATE * 2.2)
    grollen = tiefpass(rauschen(2.2), 60) * huelle(n, 0.02, 0.7)
    krach = sum(tiefpass(rauschen(2.2), 3) * np.roll(huelle(n, 0.001, 0.05), int(RATE * d)) for d in (0, 0.25, 0.45, 0.8))
    return grollen * 3 + krach * 0.6


def fund():
    """Funkeln: schnelle Tonleiter nach oben."""
    return folge(*[ton(f, 0.09, 0.06, oberton=0.1) for f in (784, 988, 1175, 1568)], ton(2093, 0.5, 0.2, oberton=0.1))


def wind(sek=8.0):
    """Leiser Wind: tiefes Rauschen, langsam an- und abschwellend."""
    x = t(sek)
    s = bandpass(rauschen(sek), 40, 400) * (0.6 + 0.4 * np.sin(2 * np.pi * x / sek * 2) ** 2)
    return schleife(s, 1.0)


def stimmen(sek=8.0):
    """Gemurmel: viele kurze, gefilterte Silben in Sprachhöhe."""
    s = np.zeros(int(RATE * sek))
    for _ in range(int(sek * 9)):
        start = rng.integers(0, len(s) - RATE // 4)
        dauer = rng.uniform(0.08, 0.22)
        f = rng.uniform(140, 260)
        x = t(dauer)
        silbe = (np.sin(2 * np.pi * f * x) + 0.5 * np.sin(2 * np.pi * 2.1 * f * x) + 0.3 * np.sin(2 * np.pi * 3.2 * f * x))
        silbe *= np.sin(np.pi * x / dauer) * rng.uniform(0.2, 1)
        s[start:start + len(silbe)] += silbe
    return schleife(tiefpass(s, 5), 0.5)


def regen(sek=8.0):
    """Regen (Paket Wetter): helles Rauschen und viele kleine Tropfen-Klicks."""
    s = bandpass(rauschen(sek), 2, 30) * 0.5
    for _ in range(int(sek * 60)):
        start = rng.integers(0, len(s) - RATE // 50)
        tropfen = tiefpass(rauschen(0.02), 2) * huelle(int(RATE * 0.02), 0.0005, 0.004) * rng.uniform(0.2, 1)
        s[start:start + len(tropfen)] += tropfen
    return schleife(s, 0.5)


def donner():
    """Donner (Paket Wetter, bei Sturm): kurzes Krachen, dann langes, tiefes Grollen."""
    n = int(RATE * 4.0)
    krach = tiefpass(rauschen(4.0), 4) * huelle(n, 0.002, 0.15)
    grollen = tiefpass(rauschen(4.0), 120) * huelle(n, 0.3, 1.4) * 6
    return krach * 0.7 + grollen


# ---- Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026) ----

def knarzen():
    """Holz knarzt unter Last: tiefer, ruckelnder Reibeton mit schwankender Höhe (Statik-Warnung)."""
    sek = 0.9
    x = t(sek)
    f = 95 + 40 * np.sin(2 * np.pi * 1.3 * x) + 15 * np.sin(2 * np.pi * 7 * x)
    phase = 2 * np.pi * np.cumsum(f) / RATE
    ruck = (np.sin(2 * np.pi * 23 * x) > 0.2).astype(float) * 0.7 + 0.3  # Haftgleiten: stotternd
    s = (np.sign(np.sin(phase)) * 0.4 + np.sin(phase) + 0.5 * np.sin(2.7 * phase)) * ruck
    s = bandpass(s + 0.3 * rauschen(sek), 2, 25)
    return s * np.sin(np.pi * x / sek) ** 0.7


def pling():
    """Aufzug ist da: zweitöniges, weiches Glöckchen."""
    def glocke(f, sek):
        x = t(sek)
        return (np.sin(2 * np.pi * f * x) + 0.4 * np.sin(2 * np.pi * 2.76 * f * x) + 0.2 * np.sin(2 * np.pi * 5.4 * f * x)) * huelle(len(x), 0.002, 0.35)
    return folge(glocke(1319, 0.4), glocke(1047, 0.9), pause=0.0)


def saegen():
    """Handsäge: vier Züge, Rauschen mit Zahnrattern, hin etwas heller als zurück."""
    teile = []
    for i in range(4):
        sek = 0.32
        x = t(sek)
        zaehne = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * (180 if i % 2 == 0 else 150) * x))
        zug = bandpass(rauschen(sek), 2, 12) * zaehne * np.sin(np.pi * x / sek)
        teile.append(zug * (1.0 if i % 2 == 0 else 0.7))
    return folge(*teile, pause=0.04)


def schweissen():
    """Schweißen (Stahlbau): knisterndes, zischendes Brutzeln mit Funken-Knacksern."""
    sek = 1.6
    s = bandpass(rauschen(sek), 1, 6) * 0.6
    for _ in range(int(sek * 120)):
        start = rng.integers(0, len(s) - RATE // 100)
        k = rauschen(0.006) * huelle(int(RATE * 0.006), 0.0002, 0.0015) * rng.uniform(0.3, 1.2)
        s[start:start + len(k)] += k
    x = t(sek)
    return s * (0.7 + 0.3 * np.sin(2 * np.pi * 3 * x)) * np.minimum(1, x / 0.05) * np.minimum(1, (sek - x) / 0.15)


def bus():
    """Bus kommt an: Motor fällt ab, Druckluftbremse zischt, Tür faltet auf."""
    sek = 3.2
    x = t(sek)
    f = 55 - 20 * np.clip(x / 1.6, 0, 1)
    phase = 2 * np.pi * np.cumsum(f) / RATE
    motor = (np.sin(phase) + 0.5 * np.sin(2 * phase) + 0.3 * np.sign(np.sin(3 * phase))) * np.clip(1.4 - x / 2.2, 0, 1)
    motor = tiefpass(motor + 0.3 * rauschen(sek), 8)
    zisch = bandpass(rauschen(sek), 1, 4) * np.roll(huelle(len(x), 0.01, 0.35), int(RATE * 1.7)) * 0.8
    tuer = ton(220, 0.3, 0.08, oberton=0.8)
    s = motor * 0.9 + zisch
    s[int(RATE * 2.4):int(RATE * 2.4) + len(tuer)] += tuer * 0.5
    return s


def kueche(sek=8.0):
    """Küche (Imbiss, Restaurant): Geschirr klappert, Pfanne brutzelt leise."""
    s = bandpass(rauschen(sek), 1, 5) * 0.12  # Brutzeln
    for _ in range(int(sek * 3)):
        start = rng.integers(0, len(s) - RATE // 4)
        f = rng.uniform(1800, 3800)
        klirr = ton(f, 0.18, ab=0.04, oberton=0.6) + 0.5 * ton(f * 1.48, 0.18, ab=0.03, oberton=0.2)
        s[start:start + len(klirr)] += klirr * rng.uniform(0.15, 0.5)
    return schleife(s, 0.5)


def ofen(sek=8.0):
    """Holzofen: leises Feuerrauschen und Knistern."""
    s = tiefpass(rauschen(sek), 30) * 0.8
    for _ in range(int(sek * 14)):
        start = rng.integers(0, len(s) - RATE // 50)
        knack = rauschen(0.01) * huelle(int(RATE * 0.01), 0.0003, 0.002) * rng.uniform(0.2, 1)
        s[start:start + len(knack)] += knack
    return schleife(s, 0.5)


def technik(sek=8.0):
    """Technikraum: Brummen (50 Hz und Obertöne) mit leisem Lüfterrauschen."""
    x = t(sek)
    brumm = sum(a * np.sin(2 * np.pi * f * x) for f, a in ((100, 1), (150, 0.4), (200, 0.5), (300, 0.2)))
    return schleife(brumm * 0.6 + bandpass(rauschen(sek), 3, 40) * 0.5, 0.5)


def voegel(sek=10.0):
    """Vögel am Tag: verschiedene kurze Zwitscher-Rufe mit Pausen."""
    s = np.zeros(int(RATE * sek))
    for _ in range(int(sek * 1.4)):
        start = rng.integers(0, len(s) - RATE)
        basis = rng.uniform(2600, 4800)
        ruf = []
        for _ in range(rng.integers(2, 6)):
            d = rng.uniform(0.04, 0.11)
            x = t(d)
            f = basis * (1 + rng.uniform(-0.15, 0.25) * x / d)
            ruf.append(np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.sin(np.pi * x / d))
        r = folge(*ruf, pause=rng.uniform(0.02, 0.06)) * rng.uniform(0.2, 0.8)
        s[start:start + len(r)] += r[: len(s) - start]
    return schleife(s, 0.5)


def grillen(sek=8.0):
    """Grillen in Sommernächten: gleichmäßiges, pulsierendes Zirpen, zwei Tiere leicht versetzt."""
    x = t(sek)
    s = np.zeros(len(x))
    for f, takt, versatz in ((4300, 2.1, 0.0), (4700, 1.7, 0.3)):
        puls = (np.sin(2 * np.pi * 30 * x) > 0).astype(float)          # schnelle Flügelschläge
        gruppe = (np.sin(2 * np.pi * takt * (x + versatz)) > 0.3).astype(float)  # Zirp-Gruppen
        s += np.sin(2 * np.pi * f * x) * puls * gruppe
    return schleife(tiefpass(s, 2), 0.5)


def main():
    os.makedirs(ZIEL, exist_ok=True)
    for name, f in [("klick", klick), ("bauen", bauen), ("fertig", fertig), ("geld", geld), ("meldung", meldung),
                    ("fehler", fehler), ("warnung", warnung), ("einsturz", einsturz), ("fund", fund)]:
        schreiben(name, f())
    schreiben("wind", wind(), 0.5)
    schreiben("stimmen", stimmen(), 0.5)
    schreiben("regen", regen(), 0.5)  # Paket Wetter: erst nach den alten Tönen, damit diese gleich bleiben
    schreiben("donner", donner())
    # Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026): erst nach den alten Tönen, damit diese gleich bleiben
    for name, f in [("knarzen", knarzen), ("pling", pling), ("saegen", saegen), ("schweissen", schweissen), ("bus", bus)]:
        schreiben(name, f())
    for name, f in [("kueche", kueche), ("ofen", ofen), ("technik", technik), ("voegel", voegel), ("grillen", grillen)]:
        schreiben(name, f(), 0.5)
    print("Töne geschrieben nach", os.path.abspath(ZIEL))


if __name__ == "__main__":
    main()
