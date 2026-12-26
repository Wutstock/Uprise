using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Alle verlegten und geplanten Leitungen (Bauplan 0.5, Abschnitt 4.3). Prueft neue Leitungen (Material, Forschung, Platz),
/// stellt sie fertig, reisst sie ab (30 % zurueck) und raeumt Leitungen weg, deren Bauteil abgerissen wurde oder eingestuerzt ist.
/// Bezahlt wird ueber die Baufirma (PruefFall 48).
/// </summary>
public sealed class Leitungsplan
{
    private readonly List<Leitung> _leitungen = new();

    public Leitungsplan(Leitungsregeln regeln, Leitungsplatz platz)
    {
        Regeln = regeln;
        Platz = platz;
    }

    public Leitungsregeln Regeln { get; }

    public Leitungsplatz Platz { get; }

    /// <summary>Ist die Forschung fuer dieses Material da? (Setzt die Spielwelt; ohne Angabe: ja.)</summary>
    public Func<string, bool> Erforscht { get; set; } = _ => true;

    public IReadOnlyList<Leitung> Alle => _leitungen;

    public int NaechsteId { get; private set; } = 1;

    public event Action? Geaendert;

    /// <summary>Leitungen, die mit ihrem Bauteil verschwunden sind (Abriss oder Einsturz), fuer eine Meldung.</summary>
    public event Action<IReadOnlyList<Leitung>>? Zerstoert;

    public IEnumerable<Leitung> Fertige(Medium medium) => _leitungen.Where(l => l.Fertig && l.Medium == medium);

    public Leitung? Finde(int id) => _leitungen.FirstOrDefault(l => l.Id == id);

    /// <summary>Die Leitung, die dem Punkt (Meter) am naechsten liegt, hoechstens <paramref name="abstand"/> entfernt.</summary>
    public Leitung? Am(double xM, double yM, double abstand) => Naechste(_leitungen, xM, yM, abstand);

    private static Leitung? Naechste(IEnumerable<Leitung> leitungen, double xM, double yM, double abstand)
    {
        Leitung? beste = null;
        double best = abstand;
        foreach (var l in leitungen)
        {
            double ax = l.Start.XMeter, ay = l.Start.YMeter, ex = l.Ende.XMeter, ey = l.Ende.YMeter;
            double px = Math.Clamp(xM, ax, ex), py = Math.Clamp(yM, ay, ey);
            double d = Math.Sqrt((xM - px) * (xM - px) + (yM - py) * (yM - py));
            if (d <= best)
            {
                best = d;
                beste = l;
            }
        }
        return beste;
    }

    /// <summary>Die nächste Leitung je Art an diesem Punkt: Strom, Wasser und Heizung liegen oft in derselben Decke.</summary>
    public IReadOnlyList<Leitung> AlleAm(double xM, double yM, double abstand) => _leitungen.GroupBy(l => l.Medium).OrderBy(g => g.Key)
        .Select(g => Naechste(g, xM, yM, abstand)).OfType<Leitung>().ToList();

    /// <summary>Preis einer Leitung: Meter × Satz (PruefFall 48).</summary>
    public double Preis(Leitung l) => l.LaengeMeter * Regeln[l.MaterialId].PreisJeMeter;

    /// <summary>
    /// Prueft eine neue Leitung von a nach b. Rueckgabe: die Leitung (noch ohne ID, nicht fertig) oder null mit Grund.
    /// </summary>
    public Leitung? Pruefen(string materialId, Punkt a, Punkt b, out string? grund)
    {
        if (MaterialPruefen(materialId, out grund) is not { } m) return null;
        if (a == b)
        {
            grund = T("Die Leitung ist zu kurz.");
            return null;
        }
        if (a.X != b.X && a.Y != b.Y)
        {
            grund = T("Leitungen laufen nur waagrecht oder senkrecht.");
            return null;
        }
        var neu = Leitung.Gerade(0, m.Medium, materialId, a, b, fertig: false);
        grund = Platz.Grund(neu, _leitungen);
        return grund is null ? neu : null;
    }

    /// <summary>
    /// Leitung von a nach b, notfalls um Ecken (T-177): erst gerade, sonst ein Weg entlang der Traeger
    /// (<see cref="Leitungsweg"/>). Rueckgabe: die Stuecke (noch ohne ID, nicht fertig) oder null mit Grund.
    /// </summary>
    public IReadOnlyList<Leitung>? Weg(string materialId, Punkt a, Punkt b, out string? grund)
    {
        bool gerade = a.X == b.X || a.Y == b.Y;
        string? geradeGrund = null;
        if (gerade && Pruefen(materialId, a, b, out geradeGrund) is { } eine)
        {
            grund = null;
            return new[] { eine };
        }
        if (MaterialPruefen(materialId, out grund) is not { } m) return null;
        if (a == b)
        {
            grund = T("Die Leitung ist zu kurz.");
            return null;
        }
        var stuecke = new Leitungsweg(Platz).Finden(m.Medium, materialId, a, b, _leitungen);
        grund = stuecke is null ? geradeGrund ?? T("Kein Weg durch Decken, Wände oder Installationswände bis hierher.") : null;
        return stuecke;
    }

    /// <summary>
    /// Kann diese fertige Leitung aus einem stärkeren Material neu gelegt werden (Paket Stromnetz)? Sie behält ihren Weg.
    /// null = ja, sonst der Grund.
    /// </summary>
    public string? AufwertenGrund(Leitung alt, string materialId)
    {
        if (!alt.Fertig) return T("Die Leitung ist noch Baustelle.");
        if (MaterialPruefen(materialId, out var grund) is not { } m) return grund;
        if (m.Medium != alt.Medium || m.Kapazitaet <= Regeln[alt.MaterialId].Kapazitaet) return T("{0} ist hier nicht stärker.", m.Name);
        return Platz.Grund(alt with { MaterialId = materialId }, _leitungen);
    }

    /// <summary>Stärkere Materialien für diese Leitung, schwächstes zuerst; auch noch nicht erforschte.</summary>
    public IEnumerable<Leitungsmaterial> Staerkere(Leitung l) => Regeln.Materialien
        .Where(m => m.Kaufbar && m.Medium == l.Medium && m.Kapazitaet > Regeln[l.MaterialId].Kapazitaet).OrderBy(m => m.Kapazitaet);

    /// <summary>Die Baufirma hat die Leitung neu gelegt: neues Material, wieder heil. false = gibt es nicht mehr.</summary>
    public bool MaterialTauschen(int id, string materialId)
    {
        int i = _leitungen.FindIndex(l => l.Id == id);
        if (i < 0) return false;
        _leitungen[i] = _leitungen[i] with { MaterialId = materialId, Zustand = 1 };
        Geaendert?.Invoke();
        return true;
    }

    private Leitungsmaterial? MaterialPruefen(string materialId, out string? grund)
    {
        grund = null;
        if (Regeln.Materialien.FirstOrDefault(m => m.Id == materialId) is not { } m)
            grund = T("Leitungsmaterial „{0}“ gibt es nicht.", materialId);
        else if (!m.Kaufbar)
            grund = T("{0} gibt es nicht mehr zu kaufen.", m.Name);
        else if (m.Forschung is { } f && !Erforscht(f))
            grund = T("{0} ist noch nicht erforscht.", m.Name);
        else
            return m;
        return null;
    }

    /// <summary>Nimmt eine gepruefte Leitung auf und gibt ihr eine ID.</summary>
    public Leitung Hinzufuegen(Leitung l)
    {
        var neu = l with { Id = NaechsteId++ };
        _leitungen.Add(neu);
        Geaendert?.Invoke();
        return neu;
    }

    /// <summary>Setzt eine Leitung mit ihrer ID wieder ein (Laden, Startmotel), ohne Pruefung.</summary>
    public void Einsetzen(Leitung l)
    {
        _leitungen.RemoveAll(x => x.Id == l.Id);
        _leitungen.Add(l);
        NaechsteId = Math.Max(NaechsteId, l.Id + 1);
        Geaendert?.Invoke();
    }

    /// <summary>Die Baufirma ist fertig: Die Leitung zaehlt ab jetzt. false = gibt es nicht mehr.</summary>
    public bool Fertigstellen(int id)
    {
        int i = _leitungen.FindIndex(l => l.Id == id);
        if (i < 0) return false;
        _leitungen[i] = _leitungen[i] with { Fertig = true };
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Entfernt eine Leitung ohne Erstattung (abgebrochene Baustelle).</summary>
    public bool Entfernen(int id)
    {
        if (_leitungen.RemoveAll(l => l.Id == id) == 0) return false;
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Reisst eine fertige Leitung ab. Gibt die Erstattung zurueck (30 %), -1 = gibt es nicht oder ist noch Baustelle.</summary>
    public double Abreissen(int id)
    {
        var l = Finde(id);
        if (l is null || !l.Fertig) return -1;
        _leitungen.Remove(l);
        Geaendert?.Invoke();
        return Preis(l) * Regeln.AbrissErstattung;
    }

    /// <summary>Die Leitungen, die durch dieses Bauteil laufen (fuer die Abriss-Rueckfrage, Bauplan 4.3).</summary>
    public IReadOnlyList<Leitung> Im(Bauteil teil)
    {
        var karte = Platz.Karte();
        return _leitungen.Where(l => Platz.TraegerVon(l, karte).Contains(teil.Id)).ToList();
    }

    /// <summary>
    /// Raeumt Leitungen auf, die nicht mehr ganz in einem Bauteil liegen (Abriss, Einsturz, Raum ohne Zwischendecke).
    /// Eine fertige Leitung geht nur dort kaputt, wo ihr Traeger fehlt; die Stuecke links und rechts davon bleiben als
    /// eigene Leitungen liegen (Normans Test 0.8, T-176). Baustellen-Leitungen fallen ganz weg (ihr Auftrag bricht ab).
    /// Meldet die weggefallenen Stuecke ueber <see cref="Zerstoert"/>.
    /// </summary>
    public IReadOnlyList<Leitung> Aufraeumen()
    {
        if (_leitungen.Count == 0) return Array.Empty<Leitung>();
        var karte = Platz.Karte();
        var kaputt = _leitungen.Where(l => !Platz.Liegt(l, karte)).ToList();
        if (kaputt.Count == 0) return kaputt;
        var weg = new List<Leitung>();
        foreach (var l in kaputt)
        {
            _leitungen.Remove(l);
            var bleiben = l.Fertig ? Platz.LiegendeStuecke(l, karte) : Array.Empty<(int Von, int Bis)>();
            if (bleiben.Count == 0)
            {
                weg.Add(l);
                continue;
            }
            int a = l.IstSenkrecht ? l.Start.Y : l.Start.X, b = l.IstSenkrecht ? l.Ende.Y : l.Ende.X;
            int stelle = a;
            foreach (var (von, bis) in bleiben)
            {
                if (von > stelle) weg.Add(Stueck(l, l.Id, stelle, von));
                _leitungen.Add(Stueck(l, NaechsteId++, von, bis));
                stelle = bis;
            }
            if (stelle < b) weg.Add(Stueck(l, l.Id, stelle, b));
        }
        Geaendert?.Invoke();
        Zerstoert?.Invoke(weg);
        return weg;
    }

    /// <summary>
    /// Fasst fertige Stuecke (aus einem Auftrag, T-185), die in gerader Linie aneinanderstossen, wieder zu einer Leitung zusammen.
    /// </summary>
    public void Zusammenfassen(IEnumerable<int> ids)
    {
        var offen = ids.Select(Finde).OfType<Leitung>().Where(l => l.Fertig).ToList();
        bool geaendert = false;
        for (bool weiter = true; weiter;)
        {
            weiter = false;
            foreach (var l in offen)
            {
                var n = offen.FirstOrDefault(o => o != l && o.IstSenkrecht == l.IstSenkrecht && o.Medium == l.Medium
                    && o.MaterialId == l.MaterialId && o.Start == l.Ende);
                if (n is null) continue;
                var ganz = l with { Ende = n.Ende, Zustand = Math.Min(l.Zustand, n.Zustand) };
                _leitungen[_leitungen.IndexOf(l)] = ganz;
                _leitungen.Remove(n);
                offen.Remove(l);
                offen.Remove(n);
                offen.Add(ganz);
                weiter = geaendert = true;
                break;
            }
        }
        if (geaendert) Geaendert?.Invoke();
    }

    /// <summary>Ein Teilstueck einer geraden Leitung von <paramref name="von"/> bis <paramref name="bis"/> (Viertelmeter).</summary>
    private static Leitung Stueck(Leitung l, int id, int von, int bis) => l.IstSenkrecht
        ? l with { Id = id, Start = new Punkt(l.Start.X, von), Ende = new Punkt(l.Start.X, bis) }
        : l with { Id = id, Start = new Punkt(von, l.Start.Y), Ende = new Punkt(bis, l.Start.Y) };

    public void Leeren(int naechsteId = 1)
    {
        _leitungen.Clear();
        NaechsteId = naechsteId;
        Geaendert?.Invoke();
    }
}
