namespace Uprise.Core.Versagen;

/// <summary>
/// Haltezeit ueberlasteter Teile mit Vorwarnung (Designreferenz 5.5, Bauplan 0.3 Abschnitt 3):
/// zaehlt den Schaden hoch, meldet neues Knarzen und laesst Teile brechen.
/// </summary>
public sealed class Versagenssystem : ISpielsystem
{
    private readonly Bauwerk _bw;
    private HashSet<int> _gewarnt = new();

    public Versagenssystem(Bauwerk bauwerk) => _bw = bauwerk;

    /// <summary>Teile ueber der Warnschwelle (Knarzen), nach dem letzten Schritt.</summary>
    public IReadOnlySet<int> Gewarnt => _gewarnt;

    public void Fortschreiten(double stunden, List<Meldung> meldungen) => Rechnen(stunden, meldungen);

    public void NachAenderung(List<Meldung> meldungen) => Rechnen(0, meldungen);

    private void Rechnen(double stunden, List<Meldung> meldungen)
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
            if (_gewarnt.Contains(t.Id)) continue;
            neu++;
            double restH = (1 - schaden) * h;
            if (dringendstes is null || restH < dringendstes.Value.Stunden) dringendstes = (teil, restH);
        }
        _gewarnt = warnend;
        if (dringendstes is { } d) meldungen.Add(Knarzen(d.Teil, d.Stunden, neu));
        if (brechen.Count > 0) Brechen(brechen, meldungen);
    }

    private static Meldung Knarzen(Bauteil teil, double stunden, int neu)
    {
        var (x, y) = Mitte(teil);
        string wann = stunden < 1 ? "in weniger als einer Stunde" : $"in etwa {Math.Round(stunden):0} Stunde{(Math.Round(stunden) == 1 ? "" : "n")}";
        return new Meldung(Meldungsart.Warnung, neu == 1
            ? $"⚠ *knarz* – {Bauteil.ArtName(teil.Art)} Nr. {teil.Id} ist überlastet und gibt {wann} nach."
            : $"⚠ *knarz* – {neu} Teile sind überlastet. {Bauteil.ArtName(teil.Art)} Nr. {teil.Id} gibt {wann} nach.", x, y);
    }

    private void Brechen(List<int> brechen, List<Meldung> meldungen)
    {
        var ersteStelle = Mitte(_bw.Finde(brechen[0])!);
        var einsturz = Versagensrechnung.Kette(_bw, brechen);
        if (einsturz.Teile.Count == 0) return;
        _gewarnt.ExceptWith(einsturz.Teile.Select(b => b.Id));
        int n = einsturz.Teile.Count;
        meldungen.Add(new Meldung(Meldungsart.Einsturz,
            n == 1 ? $"Krach! {Bauteil.ArtName(einsturz.Teile[0].Art)} Nr. {einsturz.Teile[0].Id} ist eingestürzt."
                   : $"Krach! {n} Teile sind eingestürzt.", ersteStelle.X, ersteStelle.Y));
    }

    private static (double X, double Y) Mitte(Bauteil b) =>
        ((b.Start.XMeter + b.Ende.XMeter) / 2, (b.Start.YMeter + b.Ende.YMeter) / 2);
}
