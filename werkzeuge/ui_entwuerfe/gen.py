#!/usr/bin/env python3
"""Erzeugt je Stilrichtung zwei Entwurfsseiten (Spielbildschirm, Bausteine) als HTML."""
import os

ICON = {
    'geld': '<svg viewBox="0 0 16 16"><circle cx="8" cy="8" r="6.5" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M10.5 5.5a3 3 0 1 0 0 5M4.5 7h5M4.5 9h5" fill="none" stroke="currentColor" stroke-width="1.3"/></svg>',
    'blitz': '<svg viewBox="0 0 16 16"><path d="M9 1 3 9h4l-1 6 6-8H8z" fill="currentColor"/></svg>',
    'tropfen': '<svg viewBox="0 0 16 16"><path d="M8 1.5C5.5 5 4 7.3 4 9.6a4 4 0 0 0 8 0C12 7.3 10.5 5 8 1.5z" fill="currentColor"/></svg>',
    'gast': '<svg viewBox="0 0 16 16"><circle cx="8" cy="5" r="3" fill="currentColor"/><path d="M2.5 15c0-3.3 2.5-5.5 5.5-5.5s5.5 2.2 5.5 5.5z" fill="currentColor"/></svg>',
    'sonne': '<svg viewBox="0 0 16 16"><circle cx="8" cy="8" r="3.2" fill="currentColor"/><g stroke="currentColor" stroke-width="1.4"><path d="M8 .8v2.4M8 12.8v2.4M.8 8h2.4M12.8 8h2.4M2.9 2.9l1.7 1.7M11.4 11.4l1.7 1.7M2.9 13.1l1.7-1.7M11.4 4.6l1.7-1.7"/></g></svg>',
    'uhr': '<svg viewBox="0 0 16 16"><circle cx="8" cy="8" r="6.3" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M8 4v4.3l2.8 1.8" fill="none" stroke="currentColor" stroke-width="1.6"/></svg>',
    'warn': '<svg viewBox="0 0 16 16"><path d="M8 1.5 15 14H1z" fill="currentColor"/><path d="M8 6v4M8 11.4v1.2" stroke="#000" stroke-opacity=".75" stroke-width="1.6"/></svg>',
    'info': '<svg viewBox="0 0 16 16"><circle cx="8" cy="8" r="7" fill="currentColor"/><path d="M8 7v5M8 4.2v1.4" stroke="#000" stroke-opacity=".7" stroke-width="1.8"/></svg>',
    'x': '<svg viewBox="0 0 16 16"><path d="M4 4l8 8M12 4l-8 8" stroke="currentColor" stroke-width="2"/></svg>',
    'stern': '<svg viewBox="0 0 16 16"><path d="M8 1.2l2 4.3 4.7.5-3.5 3.2 1 4.6L8 11.5l-4.2 2.3 1-4.6L1.3 6l4.7-.5z" fill="currentColor"/></svg>',
    'pause': '<svg viewBox="0 0 16 16"><path d="M4 3h3v10H4zM9 3h3v10H9z" fill="currentColor"/></svg>',
}

def ic(n): return f'<i class="ic ic-{n}">{ICON[n]}</i>'

def sterne(n, max_=5):
    return '<span class="sterne">' + ''.join(
        f'<i class="ic stern{"" if i < n else " leer"}">{ICON["stern"]}</i>' for i in range(max_)) + '</span>'

LEISTE = [(0, 'Firma'), (1, 'Forschung'), (2, 'Personal'), None, (3, 'Räume'), (4, 'Tragwerk'),
          (5, 'Wege'), (6, 'Versorgung'), (7, 'Werkzeuge'), (8, 'Außen')]

def leiste(aktiv=3):
    h = []
    for e in LEISTE:
        if e is None:
            h.append('<div class="trenn"></div>'); continue
        i, name = e
        h.append(f'<button class="ikon{" aktiv" if i == aktiv else ""}" title="{name}">'
                 f'<span class="spr" style="background-position:-{i*40}px 0"></span></button>')
    return '<nav class="seitenleiste">' + ''.join(h) + '</nav>'

def balken(name, wert, art):
    return (f'<div class="wert"><span>{name}</span><div class="balken {art}"><b style="width:{wert}%"></b></div>'
            f'<em>{wert} %</em></div>')

def spiel(stil):
    return f'''
<div class="screen spiel">
  <div class="welt"></div>
  <header class="oben">
    <div class="hausname">Pension Morgentau</div>
    <div class="chip geld">{ic('geld')}<b>2.989 €</b><small class="minus">−66 €/Tag</small></div>
    <div class="chip">{sterne(3)}<small>3,4</small></div>
    <div class="chip">{ic('gast')}<b>12 Gäste</b><small>9/10 belegt</small></div>
    <div class="chip strom">{ic('blitz')}<b>8/12 kW</b></div>
    <div class="chip wasser">{ic('tropfen')}<b>45/60 l</b></div>
    <div class="chip zeit">{ic('uhr')}<b>Frühling · Tag 14 · 11:59</b>{ic('sonne')}<small>17 °C</small></div>
    <div class="tempo"><button class="btn klein aktiv">{ic('pause')}</button><button class="btn klein">1×</button><button class="btn klein">2×</button><button class="btn klein">4×</button></div>
    <button class="btn klein ansicht">Ansicht ▾</button>
  </header>
  {leiste()}
  <div class="toast warnung">{ic('warn')}<span><b>Zimmer 2 ist kaputt.</b> Gäste können dort nicht schlafen.</span><button class="btn klein primaer">Hausmeister schicken</button></div>
  <section class="fenster verwaltung">
    <div class="titel"><h2>Verwaltung</h2><span class="untertitel">Pension Morgentau</span><button class="zu">{ic('x')}</button></div>
    <div class="reiter"><button class="aktiv">Finanzen</button><button>Berichte</button><button>Personal</button><button>Preise</button><button>Dienstleister</button><button>Turm</button><button>Grafiken</button><button>Inventar</button></div>
    <div class="unterreiter"><button class="aktiv">Überblick</button><button>Konten</button></div>
    <div class="inhalt">
      <h3>Gewinn- und Verlustrechnung <small>diese Jahreszeit, Tag 1 bis heute</small></h3>
      <div class="guv">
        <table><tr><th colspan="2">Erträge</th></tr>
          <tr><td>Zimmer</td><td class="zahl plus">1.840 €</td></tr>
          <tr><td>Imbiss</td><td class="zahl plus">310 €</td></tr>
          <tr class="summe"><td>Summe</td><td class="zahl plus">2.150 €</td></tr></table>
        <table><tr><th colspan="2">Aufwendungen</th></tr>
          <tr><td>Löhne</td><td class="zahl minus">980 €</td></tr>
          <tr><td>Dienstleister</td><td class="zahl minus">140 €</td></tr>
          <tr><td>Betrieb</td><td class="zahl minus">265 €</td></tr>
          <tr class="summe"><td>Summe</td><td class="zahl minus">1.385 €</td></tr></table>
      </div>
      <div class="ergebnis"><span>Ergebnis</span><b class="plus">+765 €</b></div>
      <h3>Kredit</h3>
      <p>Schuld 2.000 € · frei 3.000 € · Zinsen 2 % je Jahreszeit</p>
      <div class="knoepfe"><button class="btn primaer">+1.000 € Kredit</button><button class="btn">1.000 € tilgen</button><button class="btn" disabled>Alles tilgen</button></div>
    </div>
  </section>
  <section class="fenster infokarte">
    <div class="titel"><h2>Zimmer Standard</h2><span class="untertitel">Nr. 3 · 1. Stock</span><button class="zu">{ic('x')}</button></div>
    <div class="bild"></div>
    <div class="inhalt">
      <div class="zeile"><span>Gast</span><b>Rucksacktourist · noch 2 Nächte</b></div>
      <div class="zeile"><span>Preis</span><b>55 € je Nacht</b></div>
      {balken('Zustand', 62, 'mittel')}
      {balken('Sauberkeit', 85, 'gut')}
      {balken('Zufriedenheit', 71, 'gut')}
      {balken('Lärm', 34, 'schlecht')}
      <div class="knoepfe"><button class="btn primaer">Reparieren · 120 €</button><button class="btn gefahr">Abreißen</button></div>
    </div>
  </section>
  <footer class="unten">
    <span class="hilfe">Linksklick ziehen = bauen · Mausrad = Zoom · F1 Firma · F2 Baumenü · F3 Karte</span>
    <div class="knoepfe"><button class="btn">Karte</button><button class="btn aktiv">Verwaltung</button><button class="btn">Forschung</button></div>
  </footer>
  <div class="stilname"><b>{stil["nr"]}</b> {stil["name"]}</div>
</div>'''

def bausteine(stil):
    return f'''
<div class="screen bausteine">
  <div class="welt weich"></div>
  <div class="hauptmenue">
    <div class="logo"><span class="l1">UPRISE</span><span class="l2">Check-In to Skyline</span></div>
    <button class="btn gross primaer">Weiterspielen</button>
    <button class="btn gross">Neues Spiel</button>
    <button class="btn gross">Laden</button>
    <button class="btn gross">Optionen</button>
    <button class="btn gross">Beenden</button>
    <div class="version">Version 0.9 · Build 312</div>
  </div>
  <section class="fenster kit">
    <div class="titel"><h2>Bausteine</h2><span class="untertitel">so sehen Knöpfe, Reiter und Meldungen aus</span></div>
    <div class="inhalt">
      <div class="reihe"><label>Knöpfe</label>
        <button class="btn">Normal</button><button class="btn hover">Maus drüber</button><button class="btn aktiv">Gewählt</button><button class="btn primaer">Wichtig</button><button class="btn" disabled>Gesperrt</button><button class="btn gefahr">Abreißen</button></div>
      <div class="reihe"><label>Reiter</label>
        <div class="reiter"><button class="aktiv">Finanzen</button><button>Personal</button><button>Preise</button><button>Turm</button></div></div>
      <div class="reihe"><label>Regler</label>
        <div class="regler"><span>Musik</span><div class="spur"><b style="width:60%"></b><i style="left:60%"></i></div><em>60 %</em></div>
        <div class="schalter an"><i></i></div><span class="txt">Wetter an</span>
        <div class="haken an"></div><span class="txt">Tipps zeigen</span></div>
      <div class="reihe"><label>Balken</label>
        <div class="kurzbalken">{balken('Gut', 85, 'gut')}{balken('Mittel', 55, 'mittel')}{balken('Schlecht', 20, 'schlecht')}</div></div>
      <div class="reihe meldungen"><label>Meldungen</label>
        <div class="toast info klein">{ic('info')}<span>Neue Forschung möglich: <b>Aufzug 2</b></span></div>
        <div class="toast warnung klein">{ic('warn')}<span>Strom fast am Limit (11/12 kW)</span></div>
        <div class="toast gefahr klein">{ic('warn')}<span>Träger 14 überlastet!</span></div></div>
      <div class="reihe"><label>Bauleiste</label>{leiste(4).replace('seitenleiste', 'seitenleiste quer')}
        <div class="tooltip"><b>Tragwerk</b><span>Stützen, Träger, Decken · F2</span></div></div>
    </div>
  </section>
  <div class="stilname"><b>{stil["nr"]}</b> {stil["name"]}</div>
</div>'''

def seite(stil, inhalt):
    return f'''<!DOCTYPE html><html lang="de"><head><meta charset="utf-8">
<link rel="stylesheet" href="fonts.css"><link rel="stylesheet" href="basis.css"><link rel="stylesheet" href="stil{stil["nr"]}.css">
</head><body class="stil{stil["nr"]}">{inhalt}</body></html>'''

STILE = [
    {'nr': 1, 'name': 'Blaupause'},
    {'nr': 2, 'name': 'Grand Hotel'},
    {'nr': 3, 'name': 'Pixel-Holz'},
    {'nr': 4, 'name': 'Baustelle'},
    {'nr': 5, 'name': 'Glas modern'},
]

if __name__ == '__main__':
    os.chdir(os.path.dirname(os.path.abspath(__file__)))
    for s in STILE:
        open(f'stil{s["nr"]}_spiel.html', 'w').write(seite(s, spiel(s)))
        open(f'stil{s["nr"]}_bausteine.html', 'w').write(seite(s, bausteine(s)))
    print('ok')
