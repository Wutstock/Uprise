using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Texte zur Versorgung (Bauplan 0.5, Abschnitt 9): Reiter „Versorgung“ im Infofenster eines Raums, Info zu einer Leitung
/// und zum Hausanschluss. Nur Lesen, keine Regeln; die Darstellung zeigt die Texte unveraendert an.
/// </summary>
public sealed class Versorgungsauskunft
{
    private readonly Versorgungssystem _versorgung;
    private readonly Heizung _heizung;
    private readonly Leitungsplan _leitungen;
    private readonly Raumplan _plan;

    public Versorgungsauskunft(Versorgungssystem versorgung, Heizung heizung, Leitungsplan leitungen, Raumplan plan)
    {
        _versorgung = versorgung;
        _heizung = heizung;
        _leitungen = leitungen;
        _plan = plan;
    }

    /// <summary>Was dem Raum gerade fehlt („Strom“, „Wasser“, „Wärme“), leer = alles da (T-60).</summary>
    public IReadOnlyList<string> Fehlt(Raum r, Jahreszeit jetzt)
    {
        var fehlt = new List<string>();
        if (_versorgung.Bedarf(r, Medium.Strom) > 0 && !_versorgung.HatStrom(r)) fehlt.Add(T("Strom"));
        if (_versorgung.Bedarf(r, Medium.Wasser) > 0 && !_versorgung.HatWasser(r)) fehlt.Add(T("Wasser"));
        if (_heizung.BrauchtWaerme(r.ArtId) && !_heizung.Warm(r, jetzt)) fehlt.Add(T("Wärme"));
        return fehlt;
    }

    /// <summary>Strom ja/nein, Wasser ja/nein, Waerme ja/nein/„nicht nötig“ und die Leitungen, an denen der Raum haengt.</summary>
    public string Raum(Raum r, Jahreszeit jetzt)
    {
        var zeilen = new List<string> { Zeile(r, Medium.Strom), Zeile(r, Medium.Wasser), _versorgung.Erzeugt(r, Medium.Waerme) ? Zeile(r, Medium.Waerme) : Waerme(r, jetzt) };
        var weg = new[] { Medium.Strom, Medium.Wasser, Medium.Waerme }
            .SelectMany(m => _versorgung.Ergebnis(m).Weg(r.Id).Where(id => id != Lastergebnis.HausanschlussId)
                .Select(id => (m, id)))
            .ToList();
        if (weg.Count > 0)
        {
            zeilen.Add("");
            zeilen.Add(T("Hängt an:"));
            zeilen.AddRange(weg.Select(w => "  " + Kurz(w.id, w.m)));
        }
        return string.Join("\n", zeilen);
    }

    private string Zeile(Raum r, Medium m)
    {
        if (_versorgung.Erzeugt(r, m))
        {
            double leistung = _versorgung.Erzeugung(r, m);
            string mehr = m.Menge(leistung);
            return _versorgung.Angeschlossen(r, m)
                ? T("Liefert ✔ {0} ins Netz ({1:0.#} € am Tag)", mehr, _versorgung.Erzeugerkosten(r, m)) + Engpasshinweis(m)
                : T("Liefert ✘ nichts: nicht angeschlossen. Eine Leitung bis an den Raum ziehen.");
        }
        double bedarf = _versorgung.Bedarf(r, m);
        string name = m == Medium.Strom ? T("Strom") : T("Wasser");
        if (bedarf <= 0) return T("{0}: nicht nötig", name);
        string menge = m.Menge(bedarf);
        if (!r.Benutzbar) return T("{0}: braucht {1}, sobald der Raum benutzt wird", name, menge);
        if (_versorgung.LeitungOhneNetz(r, m))
            return T("{0}: ✘ Leitung liegt, hat aber keine Verbindung zum Netz (braucht {1}). Die Lücke zeigt die Versorgungsansicht mit roten Punkten.", name, menge);
        if (!_versorgung.Angeschlossen(r, m)) return T("{0}: ✘ kein Anschluss (braucht {1})", name, menge);
        double anteil = _versorgung.Anteil(r, m);
        if (anteil <= 0) return T("{0}: ✘ kommt nicht an (braucht {1}) – {2}", name, menge, _versorgung.ZuWenigWeil(r, m));
        if (anteil < 1 - 1e-9)
            return m == Medium.Wasser && _versorgung.HatWasser(r)
                ? T("{0}: ~ tröpfelt ({1:0} % von {2}) – {3}", name, anteil * 100, menge, _versorgung.ZuWenigWeil(r, m))
                : T("{0}: ✘ zu wenig ({1:0} % von {2}) – {3}", name, anteil * 100, menge, _versorgung.ZuWenigWeil(r, m));
        return T("{0}: ✔ {1}", name, menge);
    }

    /// <summary>Der Raum liefert genug, aber unterwegs klemmt es: eigene Zeile, damit „voll“ und „oben zu wenig“ zusammenpassen (T-219).</summary>
    private string Engpasshinweis(Medium m) => Engpass.ImNetz(_versorgung.Ergebnis(m)) is { } eng && _leitungen.Finde(eng.LeitungId) is { } l
        ? "\n  " + T("Aber: {0} unterwegs ist zu dünn ({1} % voll), dahinter kommt zu wenig an.", _leitungen.Regeln[l.MaterialId].Name, eng.Prozent)
        : "";

    private string Waerme(Raum r, Jahreszeit jetzt)
    {
        if (!_heizung.BrauchtWaerme(r.ArtId)) return T("Wärme: nicht nötig");
        if (r.Heizkoerper != Heizkoerper.Keiner) return Heizkoerperzeile(r, jetzt);
        if (!r.Ofen) return _heizung.IstHeizzeit(jetzt) ? T("Wärme: ✘ kein Ofen") : T("Wärme: kein Ofen (ab Herbst nötig)");
        if (!_heizung.IstHeizzeit(jetzt)) return T("Wärme: Ofen aus (erst ab Herbst nötig)");
        return _heizung.Kalt.Contains(r.Id) ? T("Wärme: ✘ Ofen kalt – der Hausmeister schafft es nicht") : T("Wärme: ✔ Ofen brennt");
    }

    private string Heizkoerperzeile(Raum r, Jahreszeit jetzt)
    {
        string name = T(_heizung.Regeln.Koerper(r.Heizkoerper).Name);
        if (_heizung.HeizkoerperWarm(r))
            return _heizung.IstHeizzeit(jetzt) ? T("Wärme: ✔ {0} an", name) : T("Wärme: {0} bereit (erst ab Herbst nötig)", name);
        return r.Heizkoerper == Heizkoerper.Strom ? T("Wärme: ✘ {0} ohne Strom", name)
            : T("Wärme: ✘ {0} kalt – {1}", name, _versorgung.FehltWeil(r, Medium.Waerme) ?? T("kein Kessel"));
    }

    /// <summary>Eine Zeile zu einer Leitung: Material, Nummer, Auslastung.</summary>
    public string Kurz(int id, Medium m)
    {
        var l = _leitungen.Finde(id);
        if (l is null) return T("Leitung Nr. {0}", id);
        var e = _versorgung.Ergebnis(m);
        string last = e.Auslastung.TryGetValue(id, out double a) ? T("{0:0} %", a * 100) : T("ohne Last");
        string raus = _versorgung.SicherungRaus.Contains(id) ? T(", Sicherung raus") : "";
        return T("{0} Nr. {1}: {2}{3}", _leitungen.Regeln[l.MaterialId].Name, id, last, raus);
    }

    /// <summary>Info zu einer Leitung (Kontextmenue „Info“).</summary>
    public string Leitung(Leitung l)
    {
        var mat = _leitungen.Regeln[l.MaterialId];
        if (!l.Fertig) return T("{0}, {1:0.##} m – wird noch verlegt.", mat.Name, l.LaengeMeter);
        var e = _versorgung.Ergebnis(l.Medium);
        string einheit = l.Medium.Einheit();
        double last = e.Last.GetValueOrDefault(l.Id);
        var zeilen = new List<string>
        {
            T("{0}, {1:0.##} m", mat.Name, l.LaengeMeter),
            T("Last {0:0.#} von {1:0.#} {2} ({3:0} %)", last, mat.Kapazitaet, einheit, e.Auslastung.GetValueOrDefault(l.Id) * 100),
            T("Zustand {0:0} %", l.Zustand * 100),
        };
        if (_versorgung.SicherungRaus.Contains(l.Id)) zeilen.Add(T("Sicherung raus: dahinter kein Strom."));
        int raeume = _plan.Raeume.Count(r => e.Weg(r.Id).Contains(l.Id));
        zeilen.Add(T("Versorgt {0} Räume.", raeume));
        return string.Join("\n", zeilen);
    }

    /// <summary>
    /// Hinweis im Fenster „Raum einrichten“ (Bauplan 0.5, Abschnitt 9): Liegt der geplante Raum an keiner fertigen Leitung,
    /// steht dort „Noch ohne Anschluss“ mit den Meterpreisen der guenstigsten Leitung (A19). null = alles angeschlossen.
    /// </summary>
    public string? Vorschau(string artId, int vonM, int bisM, int stockwerk)
    {
        var r = new Raum(-1, artId, vonM, bisM, stockwerk);
        var fehlt = new[] { Medium.Strom, Medium.Wasser }
            .Where(m => (_versorgung.Regeln.Bedarf(artId, m) > 0 || artId == Einbauplan.Technikraum)
                && Anschlusspruefung.Anschlusspunkte(r, _plan.Katalog.RaumhoeheM, _leitungen.Fertige(m)).Count == 0)
            .ToList();
        if (fehlt.Count == 0) return null;
        string Name(Medium m) => m == Medium.Strom ? T("Strom") : T("Wasser");
        double Preis(Medium m) => _leitungen.Regeln.Materialien.Where(x => x.Medium == m && x.Kaufbar).Min(x => x.PreisJeMeter);
        return T("Noch ohne Anschluss: {0}. Eine Leitung bis an den Raum ziehen ({1}).", string.Join(", ", fehlt.Select(Name)),
            string.Join(", ", fehlt.Select(m => T("{0} ab {1:0} € je Meter", Name(m), Preis(m)))));
    }

    /// <summary>Info zum Hausanschluss (Kontextmenue „Info“).</summary>
    public string Hausanschluss()
    {
        var h = _versorgung.Haus;
        var s = _versorgung.Ergebnis(Medium.Strom);
        var w = _versorgung.Ergebnis(Medium.Wasser);
        var zeilen = new List<string>
        {
            T("Hausanschluss"),
            T("Strom: {0:0.#} von {1:0.#} kW ({2:0} %), Stufe {3}", s.HausanschlussLast, _versorgung.Gesamtleistung(Medium.Strom),
                s.HausanschlussAuslastung * 100, h.StufeStrom + 1),
            T("Wasser: {0:0.#} von {1:0.#} l/min ({2:0} %), Stufe {3}", w.HausanschlussLast, _versorgung.Gesamtleistung(Medium.Wasser),
                w.HausanschlussAuslastung * 100, h.StufeWasser + 1),
        };
        if (_versorgung.SicherungRaus.Contains(Lastergebnis.HausanschlussId)) zeilen.Add(T("Hauptsicherung raus: im ganzen Haus kein Strom."));
        return string.Join("\n", zeilen);
    }
}
