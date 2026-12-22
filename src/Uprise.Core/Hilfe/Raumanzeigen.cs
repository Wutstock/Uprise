using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Texte;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Hilfe;

/// <summary>Kurze Anzeige über einem Raum, die aufsteigt und verblasst (z. B. „+85 €“). Gut = grün, sonst rot.</summary>
public sealed record Raumanzeige(int RaumId, string Text, bool Gut);

/// <summary>
/// Sammelt, was sich in einem Raum gerade ändert, für die schwebenden Anzeigen (Norman 10.12.2026, Spieltest 0.5, T-74):
/// Geld, das einem Raum zugebucht wird, und spürbar steigende oder sinkende Zufriedenheit seiner Gäste. Die Darstellung
/// holt die Anzeigen ab und zeichnet sie; ob sie überhaupt erscheinen, stellt der Spieler in den Optionen ein.
/// </summary>
public sealed class Raumanzeigen : ISpielsystem
{
    /// <summary>Ab so vielen Punkten (von 100) Änderung gibt es einen Pfeil.</summary>
    public const double Spuerbar = 5;

    private readonly Gaestesystem _gaeste;
    private readonly Raumplan _raeume;
    private readonly Func<bool> _aktiv;
    private readonly Func<double> _spielminuten;
    private readonly List<Raumanzeige> _neu = new();
    private readonly Dictionary<int, double> _letzte = new();
    private int _letzteStunde = -1;

    public Raumanzeigen(Kasse kasse, Gaestesystem gaeste, Raumplan raeume, Func<bool> aktiv, Func<double> spielminuten)
    {
        _gaeste = gaeste;
        _raeume = raeume;
        _aktiv = aktiv;
        _spielminuten = spielminuten;
        kasse.Gebucht += Gebucht;
    }

    public double StundenBisZumNaechstenTermin => 1 - _spielminuten() / 60 % 1;

    /// <summary>Neue Anzeigen seit dem letzten Abholen; danach leer.</summary>
    public IReadOnlyList<Raumanzeige> Abholen()
    {
        var liste = _neu.ToList();
        _neu.Clear();
        return liste;
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        int stunde = (int)(_spielminuten() / 60);
        if (stunde == _letzteStunde) return;
        _letzteStunde = stunde;
        ZufriedenheitPruefen();
    }

    /// <summary>Je Gast die Zufriedenheit mit der letzten Messung vergleichen (einmal je Spielstunde).</summary>
    public void ZufriedenheitPruefen()
    {
        if (!_aktiv()) return;
        var da = new HashSet<int>();
        foreach (var g in _gaeste.Gaeste)
        {
            if (_raeume.Finde(g.ZimmerId) is not { } raum) continue;
            da.Add(g.Id);
            double jetzt = _gaeste.Zufriedenheit(g, raum);
            if (_letzte.TryGetValue(g.Id, out double vorher) && Math.Abs(jetzt - vorher) >= Spuerbar)
                _neu.Add(new Raumanzeige(raum.Id, jetzt > vorher ? T("Zufriedenheit ▲") : T("Zufriedenheit ▼"), jetzt > vorher));
            if (!_letzte.ContainsKey(g.Id) || Math.Abs(jetzt - _letzte[g.Id]) >= Spuerbar) _letzte[g.Id] = jetzt;
        }
        foreach (var weg in _letzte.Keys.Where(id => !da.Contains(id)).ToList()) _letzte.Remove(weg);
    }

    public void Zuruecksetzen()
    {
        _neu.Clear();
        _letzte.Clear();
        _letzteStunde = -1;
    }

    private void Gebucht(Buchung b)
    {
        if (!_aktiv() || b.RaumId is not { } raum) return;
        if (Math.Round(Math.Abs(b.Betrag)) == 0) return; // „−0 €“ sagt nichts (Anteile der 4-Stunden-Abrechnung, 22.12.2026)
        _neu.Add(new Raumanzeige(raum, (b.Betrag > 0 ? "+" : "−") + Format.Euro(Math.Abs(b.Betrag)), b.Betrag > 0));
    }
}
