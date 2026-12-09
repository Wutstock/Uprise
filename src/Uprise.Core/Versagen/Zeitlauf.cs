using Uprise.Core.Boden;
using Uprise.Core.Statik;

namespace Uprise.Core.Versagen;

/// <summary>Was bei einem Einsturz herausgefallen ist (fuer Rueckgaengig und Meldungen).</summary>
public sealed record Einsturz(IReadOnlyList<Bauteil> Teile, IReadOnlyList<Testlast> Lasten, IReadOnlyList<Truemmer> Truemmer)
{
    public static readonly Einsturz Keiner = new(Array.Empty<Bauteil>(), Array.Empty<Testlast>(), Array.Empty<Truemmer>());
    public bool Leer => Teile.Count == 0 && Lasten.Count == 0;
}

public enum Meldungsart
{
    Hinweis,
    Warnung,
    Einsturz,
    Schraeglage,
}

/// <summary>Eine Meldung an den Spieler, mit Stelle zum Hinspringen (Meter).</summary>
public sealed record Meldung(Meldungsart Art, string Text, double? XM = null, double? YM = null);

/// <summary>
/// Versagen mit Vorwarnung (Designreferenz 5.5, Bauplan 0.3 Abschnitt 3): Haltezeit, sofortiger Bruch,
/// Einsturzkette mit Lastumlagerung.
/// </summary>
public static class Versagensrechnung
{
    /// <summary>Auslastung, mit der das Versagen rechnet: Ein Mauerwerksriss zaehlt wie 100 %.</summary>
    public static double Wirksam(TeilErgebnis t, Regelwerk r) =>
        t.AufDemBoden ? 0 : t.Riss ? Math.Max(t.Auslastung, r.RissZaehltAls) : t.Auslastung;

    /// <summary>Spielstunden, bis das Teil bricht, wenn es so belastet bleibt; unendlich, wenn es nicht ueberlastet ist.</summary>
    public static double RestStunden(Bauwerk bw, Bauteil teil, TeilErgebnis t)
    {
        double w = Wirksam(t, bw.Regeln);
        if (w > bw.Regeln.SofortAb) return 0;
        double h = bw.Regeln.HaltezeitStunden(w, teil.MaterialId);
        return double.IsInfinity(h) ? h : Math.Max(0, (1 - bw.SchadenVon(teil.Id)) * h);
    }

    /// <summary>Teile, die gerade so stark ueberlastet sind, dass sie sofort brechen (ueber 150 %).</summary>
    public static List<int> SofortBrueche(Bauwerk bw)
    {
        var statik = bw.Statik;
        if (statik.Fehler is not null) return new List<int>();
        return statik.Teile.Values.Where(t => Wirksam(t, bw.Regeln) > bw.Regeln.SofortAb).Select(t => t.Id).ToList();
    }

    /// <summary>
    /// Laesst die Teile brechen und rechnet die Folgen durch: Was nicht mehr aufliegt, faellt mit; was jetzt ueber 150 %
    /// kommt, bricht sofort; bis der Rest steht (OF-032: die Rechnung entscheidet). Gebrochene Teile werden zu Truemmern.
    /// </summary>
    /// <param name="abriss">Dieses Teil wird geplant abgerissen und hinterlaesst keine Truemmer.</param>
    public static Einsturz Kette(Bauwerk bw, IEnumerable<int> brechen, int? abriss = null)
    {
        var teile = new List<Bauteil>();
        var lasten = new List<Testlast>();
        var truemmer = new List<Truemmer>();
        var naechste = brechen.Distinct().ToList();
        if (abriss is { } a && bw.Finde(a) is { } geplant && bw.Entfernen(a)) teile.Add(geplant);

        for (int runde = 0; runde < 100; runde++)
        {
            foreach (int id in naechste)
            {
                if (bw.Finde(id) is not { } teil || !bw.Entfernen(id)) continue;
                teile.Add(teil);
                truemmer.Add(bw.TruemmerAblegen(teil));
            }

            var liste = bw.Bauteile.ToList();
            var stehend = Tragpruefung.StehendeBauteile(liste);
            foreach (var last in bw.Testlasten.ToList())
            {
                if (bw.TestlastGetragen(last, stehend)) continue;
                bw.TestlastEntfernen(last.Id);
                lasten.Add(last);
            }
            naechste = liste.Where(b => !stehend.Contains(b.Id)).Select(b => b.Id).ToList();
            if (naechste.Count == 0) naechste = SofortBrueche(bw);
            if (naechste.Count == 0) break;
        }
        return teile.Count == 0 && lasten.Count == 0 ? Einsturz.Keiner : new Einsturz(teile, lasten, truemmer);
    }

    /// <summary>Nach einer Aenderung: was jetzt sofort bricht oder nicht mehr aufliegt.</summary>
    public static Einsturz Sofort(Bauwerk bw)
    {
        var haengend = Tragpruefung.HaengendeBauteile(bw.Bauteile).ToList();
        var brechen = haengend.Count > 0 ? haengend : SofortBrueche(bw);
        return brechen.Count == 0 ? Einsturz.Keiner : Kette(bw, brechen);
    }
}

/// <summary>
/// Die Uhr des Spiels mit Tempo (Designreferenz 1.7) und alles, was mit der Zeit passiert: Haltezeit ueberlasteter
/// Teile, Einsinken, Schraeglage. Bremst bei Warnungen auf 1× (OF-050).
/// </summary>
public sealed class Zeitlauf
{
    public static readonly int[] Tempi = { 0, 1, 2, 4 };

    /// <summary>Laengster Rechenschritt fuer die Haltezeit (Spielstunden).</summary>
    private const double SchrittStunden = 0.1;

    private readonly Bauwerk _bw;
    private HashSet<int> _gewarnt = new();
    private int _schraegStufe;
    private double _bisEinsinken;
    private int _letztesTempo = 1;

    public Zeitlauf(Bauwerk bauwerk)
    {
        _bw = bauwerk;
        _schraegStufe = StufeVon(bauwerk.Statik.GroessteNeigungGrad);
    }

    /// <summary>0 = Pause, 1, 2 oder 4.</summary>
    public int Tempo { get; private set; } = 1;

    public bool Pausiert => Tempo == 0;

    public void SetzeTempo(int tempo)
    {
        if (!Tempi.Contains(tempo)) throw new ArgumentOutOfRangeException(nameof(tempo));
        if (tempo > 0) _letztesTempo = tempo;
        Tempo = tempo;
    }

    /// <summary>Leertaste: Pause an oder aus (danach das letzte Tempo).</summary>
    public void PauseUmschalten() => SetzeTempo(Pausiert ? _letztesTempo : 0);

    /// <summary>Ist das Tempo bei der letzten Meldung auf 1× gebremst worden?</summary>
    public bool Gebremst { get; private set; }

    /// <summary>Teile ueber der Warnschwelle (Knarzen), nach dem letzten Takt.</summary>
    public IReadOnlySet<int> Gewarnt => _gewarnt;

    public int Tag => (int)(_bw.Spielminuten / (24 * 60)) + 1;

    public string Uhrzeit
    {
        get
        {
            int minuten = (int)(_bw.Spielminuten % (24 * 60));
            return $"Tag {Tag} · {minuten / 60:00}:{minuten % 60:00}";
        }
    }

    /// <summary>Echte Zeit vergeht (ein Bildschirmtakt). Rechnet mit dem eingestellten Tempo.</summary>
    public IReadOnlyList<Meldung> Takt(double echteSekunden) =>
        Tempo == 0 || echteSekunden <= 0
            ? Array.Empty<Meldung>()
            : Voranschreiten(echteSekunden * Tempo * _bw.Regeln.SpielminutenJeSekunde / 60.0);

    /// <summary>Spielzeit vergeht, unabhaengig vom Tempo (fuer Tests und den Takt).</summary>
    public IReadOnlyList<Meldung> Voranschreiten(double spielstunden)
    {
        var meldungen = new List<Meldung>();
        Gebremst = false;
        double rest = spielstunden;
        while (rest > 1e-12)
        {
            double schritt = Math.Min(Math.Min(rest, SchrittStunden), 1 - _bisEinsinken);
            if (schritt <= 1e-12) schritt = Math.Min(rest, SchrittStunden);
            Versagen(schritt, meldungen);
            _bw.Spielminuten += schritt * 60;
            _bisEinsinken += schritt;
            if (_bisEinsinken >= 1 - 1e-9)
            {
                _bisEinsinken = 0;
                Einsinken(meldungen);
            }
            rest -= schritt;
        }
        if (meldungen.Any(m => m.Art is Meldungsart.Warnung or Meldungsart.Einsturz
                || (m.Art == Meldungsart.Schraeglage && _schraegStufe >= 2)) && Tempo > 1)
        {
            Tempo = 1;
            Gebremst = true;
        }
        return meldungen;
    }

    /// <summary>Nach einer Aenderung durch den Spieler: Warnliste auffrischen, ohne Meldung fuer schon bekannte Teile.</summary>
    public IReadOnlyList<Meldung> NachAenderung()
    {
        var meldungen = new List<Meldung>();
        Versagen(0, meldungen);
        return meldungen;
    }

    private void Versagen(double stunden, List<Meldung> meldungen)
    {
        var statik = _bw.Statik;
        if (statik.Fehler is not null) return;
        var r = _bw.Regeln;
        var brechen = new List<int>();
        var warnend = new HashSet<int>();
        (Bauteil Teil, double Stunden)? dringendstes = null;
        int neu = 0;
        foreach (var t in statik.Teile.Values)
        {
            double w = Versagensrechnung.Wirksam(t, r);
            if (w < r.WarnungAb) continue;
            if (_bw.Finde(t.Id) is not { } teil) continue;
            if (w > r.SofortAb)
            {
                brechen.Add(t.Id);
                continue;
            }
            double h = r.HaltezeitStunden(w, teil.MaterialId);
            double schaden = _bw.SchadenVon(t.Id) + stunden / h;
            if (schaden >= 1)
            {
                brechen.Add(t.Id);
                continue;
            }
            _bw.SetzeSchaden(t.Id, schaden);
            warnend.Add(t.Id);
            if (!_gewarnt.Contains(t.Id))
            {
                neu++;
                double restH = (1 - schaden) * h;
                if (dringendstes is null || restH < dringendstes.Value.Stunden) dringendstes = (teil, restH);
            }
        }
        _gewarnt = warnend;

        if (dringendstes is { } d)
        {
            var (x, y) = Mitte(d.Teil);
            string wann = d.Stunden < 1 ? "in weniger als einer Stunde" : $"in etwa {Math.Round(d.Stunden):0} Stunde{(Math.Round(d.Stunden) == 1 ? "" : "n")}";
            meldungen.Add(new Meldung(Meldungsart.Warnung, neu == 1
                ? $"⚠ *knarz* – {Bauteil.ArtName(d.Teil.Art)} Nr. {d.Teil.Id} ist überlastet und gibt {wann} nach."
                : $"⚠ *knarz* – {neu} Teile sind überlastet. {Bauteil.ArtName(d.Teil.Art)} Nr. {d.Teil.Id} gibt {wann} nach.", x, y));
        }

        if (brechen.Count == 0) return;
        var ersteStelle = Mitte(_bw.Finde(brechen[0])!);
        var einsturz = Versagensrechnung.Kette(_bw, brechen);
        if (einsturz.Teile.Count == 0) return;
        _gewarnt.ExceptWith(einsturz.Teile.Select(b => b.Id));
        int n = einsturz.Teile.Count;
        meldungen.Add(new Meldung(Meldungsart.Einsturz,
            n == 1 ? $"Krach! {Bauteil.ArtName(einsturz.Teile[0].Art)} Nr. {einsturz.Teile[0].Id} ist eingestürzt."
                   : $"Krach! {n} Teile sind eingestürzt.", ersteStelle.X, ersteStelle.Y));
    }

    private void Einsinken(List<Meldung> meldungen)
    {
        var statik = _bw.Statik;
        if (statik.Fehler is not null) return;
        var gruendungen = _bw.Gruendungen();
        if (!Gruendungsrechnung.Einsinken(gruendungen, _bw.Setzungen, 1.0)) return;
        _bw.SetzungGeaendert();

        var neu = _bw.Statik;
        int stufe = StufeVon(neu.GroessteNeigungGrad);
        if (stufe > _schraegStufe)
        {
            var schief = neu.Neigungen.OrderByDescending(n => n.Grad).First();
            double x = (schief.XVonM + schief.XBisM) / 2;
            string grad = $"{schief.Grad:0.0}°".Replace('.', ',');
            meldungen.Add(new Meldung(Meldungsart.Schraeglage, stufe switch
            {
                1 => $"Im Bau klemmen die Türen. Er steht {grad} schief.",
                2 => $"⚠ Der Bau steht gefährlich schief ({grad}). Das Gewicht drückt zur tiefen Seite.",
                _ => $"⚠ Der Bau kippt! ({grad})",
            }, x, schief.HoeheM / 2));
        }
        _schraegStufe = stufe;
    }

    /// <summary>0 = gerade, 1 = sichtbar (Tueren klemmen), 2 = gefaehrlich, 3 = kippt.</summary>
    public int StufeVon(double grad) =>
        grad >= _bw.Regeln.KippenAbGrad ? 3
        : grad >= _bw.Regeln.SchraegWarnungAbGrad ? 2
        : grad >= _bw.Regeln.SchraegSichtbarAbGrad ? 1 : 0;

    private static (double X, double Y) Mitte(Bauteil b) =>
        ((b.Start.XMeter + b.Ende.XMeter) / 2, (b.Start.YMeter + b.Ende.YMeter) / 2);
}
