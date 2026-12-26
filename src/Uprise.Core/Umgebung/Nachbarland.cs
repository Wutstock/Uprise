using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Umgebung;

/// <summary>Was auf einem Nachbargrundstück steht (Konzept Umgebungskarte, Abschnitt 7).</summary>
public enum Nachbarart { Wiese, AltesHaus, WeicherBoden }

/// <summary>Das nächste Grundstück zum Kaufen; <paramref name="Preis"/> ohne <paramref name="Abriss"/>.</summary>
public sealed record Nachbarangebot(int Nummer, Nachbarart Art, int BreiteM, double Preis, double Abriss, int Wartetage)
{
    public double Gesamt => Preis + Abriss;
}

/// <summary>Was vom Nachbarland im Spielstand steht; die Breite selbst steckt im Boden.</summary>
public sealed record Nachbarstand(int Gekauft, int? FreiAbTag, bool Gemeldet);

/// <summary>
/// Nachbargrundstücke rechts vom Haus (Designreferenz 2.3, R10): ab 3 Sternen, jeder Kauf 50 % teurer. Auf einem alten Haus kann
/// man erst nach dem Abriss bauen. Welche Art als Nächstes kommt, folgt aus der Startzahl.
/// </summary>
public sealed class Nachbarland
{
    private readonly Nachbarregeln _regeln;
    private readonly Bodenerzeuger _boden;
    private readonly Kasse _kasse;
    private readonly Grundstueck _grundstueck;
    private readonly Func<double> _sterne;

    public Nachbarland(Nachbarregeln regeln, Bodenerzeuger boden, Kasse kasse, Grundstueck grundstueck, Func<double> sterne)
    {
        _regeln = regeln;
        _boden = boden;
        _kasse = kasse;
        _grundstueck = grundstueck;
        _sterne = sterne;
    }

    public event Action? Geaendert;

    public int Gekauft { get; private set; }

    /// <summary>Ab diesem Tag ist das alte Haus abgerissen; null = es läuft kein Abriss.</summary>
    public int? FreiAbTag { get; private set; }

    private bool _gemeldet;

    public Nachbarregeln Regeln => _regeln;

    public bool GenugSterne => _sterne() >= _regeln.AbSternen;

    /// <summary>Das nächste Grundstück; null, wenn alle gekauft sind.</summary>
    public Nachbarangebot? Angebot => Gekauft >= _regeln.Anzahl ? null : Fuer(Gekauft + 1);

    /// <summary>Das Grundstück, auf dem gerade abgerissen wird.</summary>
    public Nachbarangebot? ImAbriss => FreiAbTag is null ? null : Fuer(Gekauft);

    /// <summary>Jede Art kommt vor; die Reihenfolge ist je Karte verschieden.</summary>
    public Nachbarart Art(int nummer)
    {
        var alle = Enum.GetValues<Nachbarart>();
        int runde = (nummer - 1) / alle.Length;
        return alle.OrderBy(a => Zufall.Fuer(_grundstueck.Boden.Startzahl, runde, -900 - (int)a).Next()).ElementAt((nummer - 1) % alle.Length);
    }

    private Nachbarangebot Fuer(int nummer)
    {
        var art = Art(nummer);
        var r = _regeln.Fuer(art);
        return new(nummer, art, _regeln.BreiteM, Math.Round(_regeln.Preis * Math.Pow(_regeln.Steigerung, nummer - 1) * r.Preisfaktor), r.Abriss, r.Wartetage);
    }

    public bool Kaufen(int heute, out string? grund)
    {
        var a = Angebot;
        grund = a is null ? T("Es gibt kein weiteres Nachbargrundstück.")
            : FreiAbTag is not null ? T("Erst muss das alte Haus nebenan abgerissen sein.")
            : !GenugSterne ? T("Der Nachbar verkauft erst ab {0} Sternen.", _regeln.AbSternen) : null;
        if (grund is not null || !_kasse.Bezahlen(Buchungsgruppe.Bau, T("Nachbargrundstück {0}", a!.Nummer), a.Gesamt, out grund)) return false;
        Gekauft++;
        if (a.Wartetage > 0) FreiAbTag = heute + a.Wartetage;
        else Freigeben();
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Um Mitternacht: Abriss fertig, und einmal Bescheid geben, wenn der Nachbar verkauft.</summary>
    public void NeuerTag(int heute, List<Meldung> meldungen)
    {
        if (FreiAbTag is { } tag && heute >= tag)
        {
            FreiAbTag = null;
            Freigeben();
            meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Das alte Haus nebenan ist abgerissen. Dein Grundstück ist jetzt {0} m breit.", _grundstueck.BreiteMeter)));
            Geaendert?.Invoke();
        }
        if (_gemeldet || !GenugSterne || Angebot is null) return;
        _gemeldet = true;
        meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Der Nachbar verkauft Land. Auf der Karte (F3) kannst du dein Grundstück vergrößern.")));
    }

    private void Freigeben() => _grundstueck.Erweitern(_boden.Nachbar(_grundstueck.BreiteMeter, _regeln.BreiteM,
        _grundstueck.Boden.Startzahl, Gekauft, Art(Gekauft) == Nachbarart.WeicherBoden));

    /// <summary>
    /// Ein breites Haus fällt an der Straße auf, wie ein hoher Turm (R27): zusätzliche Zufallsgäste am Tag je Nachbargrundstück,
    /// auf dem ein benutzbares Gästezimmer steht. Ohne das lohnte sich Land im Langzeitlauf nicht (Balance 26.12.2026).
    /// </summary>
    public double Gaeste(IEnumerable<Raum> gaestezimmer)
    {
        int rechts = _grundstueck.BreiteMeter, eigen = rechts - (FreiAbTag is null ? Gekauft : Gekauft - 1) * _regeln.BreiteM;
        return _regeln.GaesteJeGrundstueck * gaestezimmer.Where(r => r.Benutzbar && r.VonM >= eigen).Select(r => (r.VonM - eigen) / _regeln.BreiteM).Distinct().Count();
    }

    public Nachbarstand Stand => new(Gekauft, FreiAbTag, _gemeldet);

    /// <summary>Spielstand übernehmen; null = neues Spiel oder ein Stand von vor den Nachbargrundstücken.</summary>
    public void Laden(Nachbarstand? stand)
    {
        Gekauft = Math.Clamp(stand?.Gekauft ?? 0, 0, _regeln.Anzahl);
        FreiAbTag = Gekauft > 0 ? stand?.FreiAbTag : null;
        _gemeldet = stand?.Gemeldet ?? false;
        Geaendert?.Invoke();
    }
}
