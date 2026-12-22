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


def main():
    os.makedirs(ZIEL, exist_ok=True)
    for name, f in [("klick", klick), ("bauen", bauen), ("fertig", fertig), ("geld", geld), ("meldung", meldung),
                    ("fehler", fehler), ("warnung", warnung), ("einsturz", einsturz), ("fund", fund)]:
        schreiben(name, f())
    schreiben("wind", wind(), 0.5)
    schreiben("stimmen", stimmen(), 0.5)
    schreiben("regen", regen(), 0.5)  # Paket Wetter: erst nach den alten Tönen, damit diese gleich bleiben
    schreiben("donner", donner())
    print("Töne geschrieben nach", os.path.abspath(ZIEL))


if __name__ == "__main__":
    main()
