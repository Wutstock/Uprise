"""Zwei kurze Musik-Probestücke (Norman 25.12.2026: „Ja bitte so umsetzen“): Tag und Nacht.

Alles per Programm erzeugt (Klavier aus Obertönen, weiche Flächen, sanfter Bass, Hall), daher keine Lizenzfragen.
Die Stücke sind Proben zum Reinhören. Ins Spiel kommen sie erst, wenn sie Norman gefallen.
Aufruf: python3 werkzeuge/ton/musik.py [ZIELORDNER]   (Standard: build/musik, ergibt WAV und, falls ffmpeg da ist, MP3)
"""
import os
import subprocess
import sys
import wave

import numpy as np

RATE = 44100
rng = np.random.default_rng(25122026)

# Notennamen → Halbtöne über C
HALB = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7, "G#": 8, "Ab": 8,
        "A": 9, "A#": 10, "Bb": 10, "H": 11, "B": 11}


def freq(note):
    """'A4' → 440 Hz."""
    name, oktave = note[:-1], int(note[-1])
    return 440.0 * 2 ** ((HALB[name] + 12 * (oktave + 1) - 69) / 12)


def klavier(f, sek, laut=1.0):
    """Klavierähnlich: Obertöne mit eigener Abklingzeit, leicht verstimmt, weicher Anschlag."""
    n = int(RATE * sek)
    x = np.arange(n) / RATE
    s = np.zeros(n)
    for k, (stark, ab) in enumerate([(1.0, 1.6), (0.45, 0.9), (0.25, 0.6), (0.12, 0.4), (0.06, 0.25)], start=1):
        verstimmt = f * k * (1 + 0.0006 * k * k)
        s += stark * np.sin(2 * np.pi * verstimmt * x) * np.exp(-x / (ab * (220 / max(f, 110)) ** 0.3))
    s *= np.minimum(1, x / 0.004)
    s *= np.minimum(1, (sek - x) / 0.05).clip(0, 1)  # Ende ohne Knacken
    return s * laut


def flaeche(f, sek, laut=1.0, hell=0.3):
    """Weiche Fläche (Pad): mehrere leicht verstimmte Töne, langsamer Anstieg und Ausklang."""
    n = int(RATE * sek)
    x = np.arange(n) / RATE
    s = np.zeros(n)
    for d in (-0.004, 0.0, 0.005):
        g = f * (1 + d)
        s += np.sin(2 * np.pi * g * x) + hell * np.sin(2 * np.pi * 2 * g * x) + hell * 0.4 * np.sin(2 * np.pi * 3 * g * x)
    an, ab = min(1.2, sek / 3), min(1.5, sek / 2)
    h = np.minimum(1, x / an) * np.minimum(1, (sek - x) / ab).clip(0, 1)
    return s * h * laut / 3


def bass(f, sek, laut=1.0):
    n = int(RATE * sek)
    x = np.arange(n) / RATE
    s = np.sin(2 * np.pi * f * x) + 0.25 * np.sin(2 * np.pi * 2 * f * x)
    return s * np.minimum(1, x / 0.02) * np.exp(-x / 1.2) * np.minimum(1, (sek - x) / 0.05).clip(0, 1) * laut


def hall(s, sek=2.2, anteil=0.28):
    """Hall per Faltung mit abklingendem Rauschen (FFT, schnell genug)."""
    n = int(RATE * sek)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / RATE / (sek / 5))
    ir[: int(RATE * 0.02)] = 0  # kleine Vorverzögerung
    ir /= np.sqrt(np.sum(ir ** 2))
    laenge = len(s) + n
    groesse = 1 << (laenge - 1).bit_length()
    nass = np.fft.irfft(np.fft.rfft(s, groesse) * np.fft.rfft(ir, groesse), groesse)[:laenge]
    trocken = np.concatenate([s, np.zeros(n)])
    return trocken * (1 - anteil) + nass * anteil


def setzen(spur, s, sek):
    i = int(RATE * sek)
    if i + len(s) > len(spur):
        s = s[: len(spur) - i]
    spur[i : i + len(s)] += s


def akkord(name, oktave):
    """'C' → C-Dur, 'Am' → a-Moll, 'Fmaj7', 'G7'; liefert Notennamen ab der Oktave."""
    grund = name[0] + ("#" if len(name) > 1 and name[1] == "#" else "")
    rest = name[len(grund):]
    moll = rest.startswith("m") and not rest.startswith("maj")
    stufen = [0, 3 if moll else 4, 7] + ([11] if "maj7" in rest else [10] if "7" in rest else [])
    namen = {v: k for k, v in reversed(list(HALB.items()))}  # je Halbton ein Name (C, C#, D …, H)
    return [f"{namen[(HALB[grund] + st) % 12]}{oktave + (HALB[grund] + st) // 12}" for st in stufen]


def tagstueck():
    """Tag: hell, ruhig fließend, Dur, 84 Schläge je Minute. Klavier-Arpeggien über weicher Fläche."""
    bpm = 84
    schlag = 60 / bpm
    folge = ["C", "Am", "F", "G", "C", "Em", "F", "G", "Am", "F", "C", "G", "F", "G", "C", "C"]
    takte = len(folge)
    sek = takte * 4 * schlag + 3
    spur = np.zeros(int(RATE * sek))
    melodie = {  # Takt → (Schlag, Note, Dauer in Schlägen)
        0: [(0, "E5", 1.5), (1.5, "G5", 0.5), (2, "C6", 2)],
        1: [(0, "H5", 1), (1, "A5", 1), (2, "E5", 2)],
        2: [(0, "F5", 1.5), (1.5, "A5", 0.5), (2, "C6", 1), (3, "A5", 1)],
        3: [(0, "G5", 3), (3, "D5", 1)],
        4: [(0, "E5", 1.5), (1.5, "G5", 0.5), (2, "C6", 1.5), (3.5, "D6", 0.5)],
        5: [(0, "E6", 2), (2, "H5", 2)],
        6: [(0, "A5", 1), (1, "C6", 1), (2, "F5", 2)],
        7: [(0, "G5", 2), (2, "H5", 1), (3, "D6", 1)],
        8: [(0, "C6", 2), (2, "E5", 1), (3, "A5", 1)],
        9: [(0, "A5", 1.5), (1.5, "G5", 0.5), (2, "F5", 2)],
        10: [(0, "E5", 1), (1, "G5", 1), (2, "C6", 2)],
        11: [(0, "D6", 2), (2, "H5", 2)],
        12: [(0, "C6", 1), (1, "A5", 1), (2, "F5", 1), (3, "A5", 1)],
        13: [(0, "H5", 2), (2, "D6", 2)],
        14: [(0, "C6", 4)],
    }
    for t, name in enumerate(folge):
        start = t * 4 * schlag
        tief = akkord(name, 3)
        setzen(spur, sum(flaeche(freq(n), 4 * schlag + 0.8, 0.10, 0.2) for n in tief), start)
        setzen(spur, bass(freq(tief[0].replace("3", "2")), 4 * schlag, 0.32), start)
        arp = akkord(name, 4) + [akkord(name, 5)[0]]
        for i, k in enumerate([0, 1, 2, 3, 2, 1, 2, 3]):
            setzen(spur, klavier(freq(arp[k]), 1.6, 0.11 if i % 2 else 0.14), start + i * schlag / 2)
        for b, note, dauer in melodie.get(t, []):
            setzen(spur, klavier(freq(note), dauer * schlag + 1.2, 0.30), start + b * schlag)
    return hall(spur, 2.4, 0.30)


def nachtstueck():
    """Nacht: langsam, Moll, viel Raum. Weiche Flächen, vereinzelte Klaviertöne, tiefer Bass."""
    bpm = 60
    schlag = 60 / bpm
    folge = ["Am", "F", "C", "G", "Am", "F", "Em", "Em", "Am", "F", "C", "G", "F", "G", "Am", "Am"]
    sek = len(folge) * 4 * schlag * 0.75 + 4
    takt = 3 * schlag  # Dreiertakt, wiegend
    spur = np.zeros(int(RATE * sek))
    toene = {0: ["E5", "C5"], 1: ["A5"], 2: ["G5", "E5"], 3: ["D5"], 4: ["C5", "E5"], 5: ["F5"], 6: ["G5", "H4"], 7: ["E5"],
             8: ["A5", "E5"], 9: ["C6"], 10: ["G5"], 11: ["H5", "D5"], 12: ["A5"], 13: ["H5"], 14: ["C6", "A5"], 15: ["E5"]}
    for t, name in enumerate(folge):
        start = t * takt
        tief = akkord(name, 3)
        setzen(spur, sum(flaeche(freq(n), takt + 1.6, 0.13, 0.12) for n in tief), start)
        setzen(spur, sum(flaeche(freq(n), takt + 1.6, 0.04, 0.05) for n in akkord(name, 4)), start)
        setzen(spur, bass(freq(tief[0].replace("3", "2")), takt + 0.5, 0.30), start)
        for i, note in enumerate(toene[t]):
            setzen(spur, klavier(freq(note), 3.0, 0.20), start + i * 1.5 * schlag)
    return hall(spur, 3.5, 0.42)


def schreiben(pfad, s, pegel=0.7):
    s = s / (np.max(np.abs(s)) + 1e-9) * pegel
    # sanft ein- und ausblenden
    n = len(s)
    s[: int(RATE * 0.5)] *= np.linspace(0, 1, int(RATE * 0.5))
    s[n - int(RATE * 2.5):] *= np.linspace(1, 0, int(RATE * 2.5))
    stereo = np.stack([s, np.roll(s, int(RATE * 0.012))], axis=1)  # leichte Breite
    with wave.open(pfad, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((stereo * 32767).astype(np.int16).tobytes())


def spiel():
    """Fürs Spiel (R37, Norman 25.12.2026): godot/musik/tag.ogg und nacht.ogg (braucht ffmpeg mit libvorbis)."""
    ziel = os.path.join(os.path.dirname(__file__), "..", "..", "godot", "musik")
    os.makedirs(ziel, exist_ok=True)
    for name, f in [("tag", tagstueck), ("nacht", nachtstueck)]:
        wav = os.path.join(ziel, name + ".wav")
        schreiben(wav, f())
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", wav[:-4] + ".ogg"], check=True)
        os.remove(wav)
    print("Spielmusik geschrieben nach", os.path.abspath(ziel))


def main():
    if "--spiel" in sys.argv:
        spiel()
        return
    ziel = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "..", "build", "musik")
    os.makedirs(ziel, exist_ok=True)
    for name, f in [("Probe_Tag", tagstueck), ("Probe_Nacht", nachtstueck)]:
        wav = os.path.join(ziel, name + ".wav")
        schreiben(wav, f())
        try:
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-b:a", "160k", wav[:-4] + ".mp3"], check=True)
        except (OSError, subprocess.CalledProcessError):
            pass
    print("Musik geschrieben nach", os.path.abspath(ziel))


if __name__ == "__main__":
    main()
