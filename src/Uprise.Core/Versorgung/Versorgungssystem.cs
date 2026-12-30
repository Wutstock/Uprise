using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Wer Strom und Wasser hat (Bauplan 0.5, Abschnitte 5 und 6): rechnet beide Netze neu, wenn sich Leitungen, Raeume oder der
/// Hausanschluss aendern (nicht jedes Bild), loest Sicherungen aus, sagt je Raum, ob seine Pflicht erfuellt ist, und liefert
/// die Kosten statt der alten Pauschale. Bedarf haben nur fertige, heile Raeume (ein kaputter Raum zieht nichts).
/// </summary>
public sealed class Versorgungssystem
{
    private readonly Raumplan _plan;
    private readonly Leitungsplan _leitungen;
    private readonly HashSet<int> _sicherungRaus = new();
    private readonly List<Meldung> _offeneMeldungen = new();
    private Lastergebnis? _strom, _wasser, _waerme;

    public Versorgungssystem(Versorgungsregeln regeln, Leitungsplan leitungen, Raumplan plan, Hausanschluss haus)
    {
        Regeln = regeln;
        _leitungen = leitungen;
        _plan = plan;
        Haus = haus;
        leitungen.Geaendert += Veraltet;
        plan.Geaendert += Veraltet;
        haus.Geaendert += Veraltet;
    }

    public Versorgungsregeln Regeln { get; }

    public Hausanschluss Haus { get; }

    /// <summary>Ausgeloeste Sicherungen (Leitungs-IDs; 0 = am Hausanschluss).</summary>
    public IReadOnlySet<int> SicherungRaus => _sicherungRaus;

    public event Action? Geaendert;

    private void Veraltet()
    {
        _strom = _wasser = _waerme = null;
        Geaendert?.Invoke();
    }

    public Lastergebnis Ergebnis(Medium m)
    {
        if (m == Medium.Strom) return _strom ??= StromRechnen();
        if (m == Medium.Waerme) return _waerme ??= WaermeRechnen();
        return _wasser ??= WasserRechnen();
    }

    /// <summary>Zentralheizung (Paket Heizarten): eigenes Netz ab jedem laufenden Kessel; meldet, wenn es neu nicht reicht.</summary>
    private Lastergebnis WaermeRechnen()
    {
        var (e, leistung) = Waermenetz.Rechne(
            Erzeugerraeume(Medium.Waerme).Select(r => (r, Erzeugung(r, Medium.Waerme))).ToList(),
            _plan.Raeume.Where(r => r.Benutzbar && Bedarf(r, Medium.Waerme) > 0).Select(r => (r, Bedarf(r, Medium.Waerme))).ToList(),
            _leitungen.Fertige(Medium.Waerme).ToList(), _leitungen.Regeln.Kapazitaet, _plan.Katalog.RaumhoeheM);
        _zusatzWaerme = leistung;
        foreach (int id in e.Ueberlastet.Where(id => !_zuKnappWaerme.Contains(id)))
        {
            var l = _leitungen.Finde(id);
            _offeneMeldungen.Add(new Meldung(Meldungsart.Warnung, id == Lastergebnis.HausanschlussId
                ? T("Der Heizkessel ist zu klein: Die hintersten Zimmer bleiben kalt. Abhilfe: einen zweiten Kessel einbauen.")
                : T("Heizungsrohr zu dünn: Die hintersten Zimmer dahinter bleiben kalt. Abhilfe: dickeres Rohr verlegen."),
                l?.Start.XMeter ?? Haus.Ort.XMeter, l?.Start.YMeter ?? Haus.Ort.YMeter));
        }
        _zuKnappWaerme = e.Ueberlastet.ToHashSet();
        return e;
    }

    private double _zusatzWaerme;

    private HashSet<int> _zuKnappWaerme = new();

    /// <summary>
    /// Erst mit dem Hausanschluss allein rechnen; hängen Technikräume am Netz (Bauplan 0.7b Teil A), zählt ihre Leistung
    /// dazu und es wird noch einmal gerechnet (ein Netz, Einspeisung am Hausanschluss). Strom: <see cref="Stromnetz"/>.
    /// </summary>
    private Lastergebnis Rechnen(Medium m, IReadOnlySet<int> raus)
    {
        var verbraucher = Verbraucher(m);
        if (m == Medium.Strom)
        {
            var erzeuger = Erzeugerraeume(m).ToList();
            var (strom, kw) = new Stromnetz(Haus.Ort, _leitungen.Fertige(m).ToList(), _leitungen.Regeln.Kapazitaet, verbraucher).Rechne(Haus.Kapazitaet(m),
                erzeuger.ToDictionary(r => r.Id, r => Erzeugung(r, m)), erzeuger.Where(r => Regeln.IstTrafostation(r.ArtId)).Select(r => r.Id).ToHashSet(), raus);
            _zusatzStrom = kw;
            return strom;
        }
        var e = Lastrechnung.Rechne(m, _leitungen.Fertige(m), Haus.Ort, Haus.Kapazitaet(m), _leitungen.Regeln.Kapazitaet, verbraucher, raus);
        double dazu = Erzeugerraeume(m).Where(r => e.Angeschlossen(r.Id)).Sum(r => Erzeugung(r, m));
        _zusatzWasser = dazu;
        return dazu <= 0 ? e
            : Lastrechnung.Rechne(m, _leitungen.Fertige(m), Haus.Ort, Haus.Kapazitaet(m) + dazu, _leitungen.Regeln.Kapazitaet, verbraucher, raus);
    }

    private double _zusatzStrom, _zusatzWasser;

    /// <summary>Was ein Raum in dieses Netz einspeist (Technikraum mit Einbauten, Bauplan 0.8); setzt die Spielwelt.</summary>
    public Func<Raum, Medium, double> Erzeugung { get; set; } = (_, _) => 0;

    /// <summary>Betriebskosten der Einbauten am Tag (Diesel, Pumpe); setzt die Spielwelt.</summary>
    public Func<Raum, Medium, double> Erzeugerkosten { get; set; } = (_, _) => 0;

    /// <summary>Zusätzlicher Strom eines Raums, z. B. die Pumpe im Grundwasser (Paket Welt und Untergrund, Teil G); setzt die Spielwelt.</summary>
    public Func<Raum, double> Zusatzstrom { get; set; } = _ => 0;

    /// <summary>Bedarf eines Raums: nach Raumart, beim Strom dazu der Zusatz (Pumpe).</summary>
    public double Bedarf(Raum r, Medium m) => m == Medium.Waerme ? Waermebedarf(r)
        : Regeln.Bedarf(r.ArtId, m) + (m == Medium.Strom ? Zusatzstrom(r) : 0);

    /// <summary>Wärme, die ein Heizkörper am Rohr braucht (Paket Heizarten); setzt die Spielwelt.</summary>
    public Func<Raum, double> Waermebedarf { get; set; } = _ => 0;

    /// <summary>Einbauten haben sich geändert: neu rechnen.</summary>
    public void Auffrischen() => Veraltet();

    /// <summary>Benutzbare Räume, die in dieses Netz einspeisen.</summary>
    public IEnumerable<Raum> Erzeugerraeume(Medium m) => _plan.Raeume.Where(r => r.Benutzbar && Erzeugung(r, m) > 0);

    public bool Erzeugt(Raum r, Medium m) => Erzeugung(r, m) > 0;

    /// <summary>Leistung der angeschlossenen Technikräume (Bauplan 0.7b Teil A).</summary>
    public double Zusatzleistung(Medium m)
    {
        Ergebnis(m);
        return m switch { Medium.Strom => _zusatzStrom, Medium.Wasser => _zusatzWasser, _ => _zusatzWaerme };
    }

    /// <summary>Was das Netz insgesamt liefern kann: Hausanschluss plus angeschlossene Technikräume.</summary>
    public double Gesamtleistung(Medium m) => Haus.Kapazitaet(m) + Zusatzleistung(m);

    /// <summary>
    /// Strom (R17-2, Norman 12.12.2026; ersetzt die Sicherungen aus Bauplan 0.5, 5.5): Reicht Hausanschluss oder Kabel nicht,
    /// bleiben nur die hintersten Räume dunkel (<see cref="Lastrechnung"/>). Eine Warnung kommt, wenn etwas neu zu knapp wird.
    /// Ältere Spielstände: ausgelöste Sicherungen gehen beim Rechnen wieder rein.
    /// </summary>
    private Lastergebnis StromRechnen()
    {
        _sicherungRaus.Clear();
        var e = Rechnen(Medium.Strom, _sicherungRaus);
        foreach (int id in e.Ueberlastet.Where(id => !_zuKnapp.Contains(id)))
        {
            var l = _leitungen.Finde(id);
            _offeneMeldungen.Add(new Meldung(Meldungsart.Warnung,
                id == Lastergebnis.HausanschlussId
                    ? T("Strom reicht nicht: Die Räume am Ende der Leitung bleiben dunkel. Abhilfe: {0}", Abhilfe(Medium.Strom))
                    : T("Stromkabel zu dünn: Die hintersten Räume dahinter bleiben dunkel. Abhilfe: in der Versorgungsansicht Rechtsklick auf das Kabel, dann aufwerten."),
                l?.Start.XMeter ?? Haus.Ort.XMeter, l?.Start.YMeter ?? Haus.Ort.YMeter));
        }
        _zuKnapp = e.Ueberlastet.ToHashSet();
        return e;
    }

    /// <summary>Name einer Forschung für Tipps; setzt die Spielwelt.</summary>
    public Func<string, string> ForschungName { get; set; } = id => id;

    /// <summary>Was als Nächstes hilft, wenn der Hausanschluss nicht reicht (Paket Stromnetz): nächste Stufe, sonst eigene Technik.</summary>
    public string Abhilfe(Medium m)
    {
        if (Haus.NaechsteStufe(m) is { } stufe)
            return stufe.Forschung is { } f && !_leitungen.Erforscht(f)
                ? T("„{0}“ erforschen und den Hausanschluss vergrößern.", ForschungName(f))
                : T("Rechtsklick auf den Hausanschluss und vergrößern ({0:0} €, dann {1}).", stufe.Preis, m.Menge(stufe.Kapazitaet));
        if (m == Medium.Wasser) return T("Wassertank oder Pumpe in einen Technikraum einbauen.");
        return Regeln.Trafo is { } t && _plan.Katalog[t.RaumId].Forschung is { } forschung && !_leitungen.Erforscht(forschung)
            ? T("„{0}“ erforschen und eine Trafostation bauen.", ForschungName(forschung))
            : T("eine Trafostation bauen oder einen Generator in den Technikraum einbauen.");
    }

    /// <summary>
    /// Diese Leitung und alle weiteren auf dem Weg zum Hausanschluss (oder zur Trafostation), für „ganzen Weg aufwerten“.
    /// Hängt kein Raum dahinter, nur sie selbst.
    /// </summary>
    public IReadOnlyList<int> WegZumAnschluss(Leitung l)
    {
        var e = Ergebnis(l.Medium);
        return _plan.Raeume.Select(r => e.Weg(r.Id)).Where(w => w.Contains(l.Id)).Select(w => w.SkipWhile(id => id != l.Id).ToList())
            .MinBy(w => w.Count) ?? new List<int> { l.Id };
    }

    /// <summary>Wasser: wie Strom eine Warnung, wenn ein Rohr oder der Anschluss neu zu knapp wird (Normans Test 0.7b, T-155).</summary>
    private Lastergebnis WasserRechnen()
    {
        var e = Rechnen(Medium.Wasser, _sicherungRaus);
        foreach (int id in e.Ueberlastet.Where(id => !_zuKnappWasser.Contains(id)))
        {
            var l = _leitungen.Finde(id);
            _offeneMeldungen.Add(new Meldung(Meldungsart.Warnung,
                id == Lastergebnis.HausanschlussId
                    ? T("Wasser reicht nicht: Hinten tröpfelt es nur. Abhilfe: {0}", Abhilfe(Medium.Wasser))
                    : T("Wasserrohr zu dünn ({0}): Dahinter tröpfelt es nur. Abhilfe: in der Versorgungsansicht Rechtsklick auf das Rohr, dann aufwerten.", l is null ? "" : _leitungen.Regeln[l.MaterialId].Name),
                l?.Start.XMeter ?? Haus.Ort.XMeter, l?.Start.YMeter ?? Haus.Ort.YMeter));
        }
        _zuKnappWasser = e.Ueberlastet.ToHashSet();
        return e;
    }

    private HashSet<int> _zuKnappWasser = new();

    /// <summary>Was bei der letzten Rechnung zu knapp war (Warnung nur, wenn es neu dazukommt).</summary>
    private HashSet<int> _zuKnapp = new();

    /// <summary>Meldungen seit dem letzten Abholen (Sicherung raus usw.).</summary>
    public IReadOnlyList<Meldung> MeldungenAbholen()
    {
        _ = Ergebnis(Medium.Strom);
        _ = Ergebnis(Medium.Waerme);
        var liste = _offeneMeldungen.ToList();
        _offeneMeldungen.Clear();
        return liste;
    }

    /// <summary>Sicherung wieder einschalten: nur, wenn die Last jetzt passt. false mit Grund.</summary>
    public bool SicherungEinschalten(int id, out string? grund)
    {
        grund = null;
        if (!_sicherungRaus.Contains(id)) return false;
        if (!Passt(id))
        {
            grund = T("Die Last ist noch zu hoch – erst Räume stilllegen oder ein stärkeres Kabel legen.");
            return false;
        }
        _sicherungRaus.Remove(id);
        Veraltet();
        return true;
    }

    /// <summary>Passt die Last an dieser Sicherung jetzt (gerechnet, als waere sie drin)?</summary>
    private bool Passt(int id)
    {
        var ohne = new HashSet<int>(_sicherungRaus);
        ohne.Remove(id);
        var e = Rechnen(Medium.Strom, ohne);
        return !e.Ueberlastet.Contains(id);
    }

    /// <summary>Der Hausmeister schaltet jede Sicherung wieder ein, bei der die Last passt (Annahme A8). Gibt die Anzahl.</summary>
    public int Hausmeistern()
    {
        int n = 0;
        foreach (int id in _sicherungRaus.ToList())
            if (Passt(id))
            {
                _sicherungRaus.Remove(id);
                n++;
            }
        if (n > 0) Veraltet();
        return n;
    }

    public void SicherungenSetzen(IEnumerable<int> raus)
    {
        _sicherungRaus.Clear();
        _sicherungRaus.UnionWith(raus);
        Veraltet();
    }

    private List<Verbraucher> Verbraucher(Medium m)
    {
        var fertig = _leitungen.Fertige(m).ToList();
        int hoehe = _plan.Katalog.RaumhoeheM;
        // Technikräume hängen mit Bedarf 0 im Netz, damit man sieht, ob sie angeschlossen sind.
        // Ein vollgelaufener Keller bleibt am Netz, damit seine Pumpe wieder anspringt, sobald Strom da ist (Teil G).
        return _plan.Raeume.Where(r => (r.Benutzbar || r.Ueberflutet) && (Bedarf(r, m) > 0 || Erzeugung(r, m) > 0))
            .Select(r => new Verbraucher(r.Id, Anschlusspruefung.Anschlusspunkte(r, hoehe, fertig), Bedarf(r, m)))
            .ToList();
    }

    /// <summary>
    /// Übersicht für die Kopfleiste (Normans Test 0.8, T-188): was alle benutzbaren Räume brauchen, was davon ankommt, was das
    /// Netz liefern kann (Hausanschluss + angeschlossene Technikräume) und wie viele Räume ohne Versorgung sind.
    /// </summary>
    public Netzbilanz Bilanz(Medium m)
    {
        var raeume = _plan.Raeume.Where(r => (r.Benutzbar || r.Ueberflutet) && Bedarf(r, m) > 0).ToList();
        double bedarf = raeume.Sum(r => Bedarf(r, m));
        double an = raeume.Sum(r => Bedarf(r, m) * Anteil(r, m));
        int ohneAnschluss = raeume.Count(r => !Angeschlossen(r, m));
        int zuWenig = raeume.Count(r => Angeschlossen(r, m) && Anteil(r, m) < 1 - 1e-9);
        return new Netzbilanz(bedarf, an, Gesamtleistung(m), Haus.Kapazitaet(m), ohneAnschluss, zuWenig);
    }

    // ---------- Fragen je Raum ----------

    /// <summary>Wie viel vom Bedarf ankommt, 0–1; 1, wenn der Raum das Medium nicht braucht.</summary>
    public double Anteil(Raum r, Medium m) =>
        Bedarf(r, m) <= 0 ? 1 : Ergebnis(m).Anteil.GetValueOrDefault(r.Id);

    public bool HatStrom(Raum r) => Anteil(r, Medium.Strom) >= 1 - 1e-9;

    /// <summary>Kommt am Heizkörper genug Wärme vom Kessel an?</summary>
    public bool HatWaerme(Raum r) => Anteil(r, Medium.Waerme) >= 1 - 1e-9;

    /// <summary>Wasser gilt ab 50 % als da (darunter nicht erfuellt, Bauplan 5.5).</summary>
    public bool HatWasser(Raum r) => Anteil(r, Medium.Wasser) >= Regeln.WasserMindestens - 1e-9;

    /// <summary>Wasser kommt an, aber schwach (Troepfeln).</summary>
    public bool WasserSchwach(Raum r) => HatWasser(r) && Anteil(r, Medium.Wasser) < 1 - 1e-9;

    /// <summary>Pflicht erfuellt (Strom und Wasser, soweit der Raum sie braucht); Waerme kommt mit Teil D.</summary>
    public bool Erfuellt(Raum r) => HatStrom(r) && HatWasser(r);

    /// <summary>Haengt der Raum an einer Leitung dieses Mediums, die zum Hausanschluss fuehrt?</summary>
    public bool Angeschlossen(Raum r, Medium m) => Ergebnis(m).Angeschlossen(r.Id);

    /// <summary>
    /// Ein Kabel/Rohr reicht bis an den Raum, ist aber nicht mit dem Hausanschluss verbunden (Lücke im Netz) – Normans Test 0.8,
    /// T-189: sonst sieht man nicht, warum der Raum leer ausgeht.
    /// </summary>
    public bool LeitungOhneNetz(Raum r, Medium m) =>
        !Angeschlossen(r, m) && Anschlusspruefung.Anschlusspunkte(r, _plan.Katalog.RaumhoeheM, _leitungen.Fertige(m).ToList()).Count > 0;

    /// <summary>Kurzer Grund, warum Strom/Wasser fehlt (für das rote Schild im Raum); null = kommt an.</summary>
    public string? FehltWeil(Raum r, Medium m)
    {
        if (Bedarf(r, m) <= 0 || m switch { Medium.Strom => HatStrom(r), Medium.Wasser => HatWasser(r), _ => HatWaerme(r) }) return null;
        if (LeitungOhneNetz(r, m)) return T("Leitung ohne Netz");
        if (!Angeschlossen(r, m)) return T("keine Leitung");
        return ZuWenigWeil(r, m);
    }

    /// <summary>
    /// Norman 30.12.2026 (T-219): „zu wenig“ sagt, woran es hängt – an einer zu dünnen Leitung auf dem Weg oder am Anschluss.
    /// Sonst widerspricht das Schild oben dem Technikraum unten, der genug liefert.
    /// </summary>
    public string ZuWenigWeil(Raum r, Medium m)
    {
        var e = Ergebnis(m);
        if (m == Medium.Strom && e.Weg(r.Id).Any(SicherungRaus.Contains)) return T("Sicherung raus");
        if (Engpass.AufDemWeg(e, r.Id) is { } eng) return m switch
        {
            Medium.Strom => T("Kabel zu dünn: {0} % voll", eng.Prozent),
            Medium.Wasser => T("Rohr zu dünn: {0} % voll", eng.Prozent),
            _ => T("Heizungsrohr zu dünn: {0} % voll", eng.Prozent),
        };
        if (!e.Ueberlastet.Contains(Lastergebnis.HausanschlussId)) return T("zu wenig");
        return m == Medium.Waerme ? T("Kessel zu klein") : T("Hausanschluss zu klein");
    }

    /// <summary>Anschlusspunkt des Raums an diesem Netz (null = nicht angeschlossen, T-81).</summary>
    public Punkt? Anschlusspunkt(Raum r, Medium m) => Ergebnis(m).Anschluss(r.Id);

    // ---------- Kosten (Bauplan 6.2, ersetzt die Pauschale) ----------

    /// <summary>Tageskosten: Grundgebuehr, Bereitschaft je angeschlossenem Raum, Betriebstage, Unterhalt der Leitungen.</summary>
    public IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)> Tagesposten(double faktor)
    {
        yield return (Buchungsgruppe.Betrieb, T("Strom"), Regeln.GrundgebuehrStrom * faktor, null);
        yield return (Buchungsgruppe.Betrieb, T("Wasser"), Regeln.GrundgebuehrWasser * faktor, null);
        foreach (var r in _plan.Raeume.Where(r => r.Benutzbar))
        {
            if (Angeschlossen(r, Medium.Strom) || Angeschlossen(r, Medium.Wasser))
                yield return (Buchungsgruppe.Betrieb, T("Strom"), Regeln.BereitschaftJeRaum * faktor, r.Id);
            if (Regeln.BetriebstagRaeume.Contains(r.ArtId) && Erfuellt(r))
                yield return (Buchungsgruppe.Betrieb, T("Wasser"), Regeln.Betriebstag * Verlustfaktor(r) * faktor, r.Id);
        }
        foreach (var m in new[] { Medium.Strom, Medium.Wasser })
            foreach (var r in Erzeugerraeume(m).Where(r => Angeschlossen(r, m)))
                yield return (Buchungsgruppe.Betrieb, Erzeugerposten(r, m), Erzeugerkosten(r, m) * faktor, r.Id);
        double unterhalt = _leitungen.Alle.Where(l => l.Fertig).Sum(_leitungen.Preis) * Regeln.UnterhaltLeitungenJeTag;
        if (unterhalt > 0) yield return (Buchungsgruppe.Betrieb, T("Unterhalt Leitungen"), unterhalt * faktor, null);
    }

    private string Erzeugerposten(Raum r, Medium m) => Regeln.IstTrafostation(r.ArtId) ? T("Trafostation")
        : m == Medium.Strom ? T("Diesel (Generator)") : T("Pumpe (Wassertank)");

    /// <summary>Verbrauch je belegter Nacht: Strom und Wasser je Zimmer, Wasser mit Verlust der Rohre auf dem Weg.</summary>
    public IEnumerable<(Buchungsgruppe Gruppe, string Text, double Betrag, int? RaumId)> Nachtposten(IEnumerable<Raum> belegt, double faktor)
    {
        foreach (var r in belegt)
        {
            if (HatStrom(r) && Bedarf(r, Medium.Strom) > 0)
                yield return (Buchungsgruppe.Betrieb, T("Strom"), Regeln.StromJeNacht * faktor, r.Id);
            if (HatWasser(r) && Bedarf(r, Medium.Wasser) > 0)
                yield return (Buchungsgruppe.Betrieb, T("Wasser"), Regeln.WasserJeNacht * Verlustfaktor(r) * faktor, r.Id);
        }
    }

    /// <summary>Wasser, das unterwegs verloren geht, zahlt man mit (Blei 3 %, verzinkt 1 % je Rohr auf dem Weg).</summary>
    public double Verlustfaktor(Raum r)
    {
        double bleibt = 1;
        foreach (int id in Ergebnis(Medium.Wasser).Weg(r.Id))
            if (_leitungen.Finde(id) is { } l) bleibt *= 1 - _leitungen.Regeln[l.MaterialId].Verlust;
        return bleibt <= 0 ? 1 : 1 / bleibt;
    }
}

/// <summary>Strom oder Wasser auf einen Blick (T-188). Einheiten wie im Netz: kW bzw. l/min.</summary>
public sealed record Netzbilanz(double Bedarf, double Ankommt, double Leistung, double Hausanschluss, int OhneAnschluss, int ZuWenig)
{
    /// <summary>Alle Räume bekommen, was sie brauchen.</summary>
    public bool AllesGut => OhneAnschluss == 0 && ZuWenig == 0;
}
