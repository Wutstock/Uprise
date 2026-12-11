using Uprise.Core.Welt;

namespace Uprise.Core.Betrieb;

/// <summary>Stufe der Sauberkeit für Anzeige und Gästebewertung.</summary>
public enum Sauberkeitsstufe { Sauber, Maessig, Schmutzig }

/// <summary>
/// Sauberkeit je Raum (Bauplan 0.6, Teil A): 0–1, Start 1. Räume verschmutzen im Tagesabschluss; Putzen macht sie wieder 1.
/// Die externe Reinigungsfirma putzt jeden Morgen alles (Abschnitt 4), solange sie gebucht ist. Kein Godot, keine Kasse:
/// die Kosten bucht <see cref="Geld.Betriebskosten"/>.
/// </summary>
public sealed class Sauberkeit
{
    private readonly Raumplan _plan;
    private readonly Dictionary<int, double> _werte = new();

    public Sauberkeit(Sauberkeitsregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
    }

    public Sauberkeitsregeln Regeln { get; }

    /// <summary>Reinigungsfirma gebucht (Start: ja, damit sich bis 0.5 nichts ändert; F-T3).</summary>
    public bool FirmaGebucht { get; set; } = true;

    /// <summary>Gespeicherte Werte (nur Räume unter 100 %).</summary>
    public IReadOnlyDictionary<int, double> Werte => _werte;

    public double Wert(int raumId) => _werte.GetValueOrDefault(raumId, 1);

    public Sauberkeitsstufe Stufe(int raumId)
    {
        double w = Wert(raumId);
        return w < Regeln.SchmutzigUnter ? Sauberkeitsstufe.Schmutzig : w < Regeln.MaessigUnter ? Sauberkeitsstufe.Maessig : Sauberkeitsstufe.Sauber;
    }

    /// <summary>Komfortabzug eines Raums: unter 60 % −15, unter 30 % −30 Punkte.</summary>
    public double Abzug(int raumId) => Stufe(raumId) switch
    {
        Sauberkeitsstufe.Schmutzig => Regeln.SchmutzigAbzug,
        Sauberkeitsstufe.Maessig => Regeln.MaessigAbzug,
        _ => 0,
    };

    /// <summary>Was ein Gast im Zimmer spürt (Annahme B11): das Schlimmste aus Zimmer, seinem Bad und dem offenen Imbiss.</summary>
    public double AbzugFuerGast(int zimmerId, int? badId, IEnumerable<int> imbisse) =>
        new[] { Abzug(zimmerId), badId is int b ? Abzug(b) : 0 }.Concat(imbisse.Select(Abzug)).Max();

    /// <summary>Wird dieser Raum überhaupt schmutzig? (Zimmer, Gemeinschaftsräume, Rezeption, Flur, Treppe.)</summary>
    public bool Betroffen(Raum r) =>
        _plan.Katalog.Gibt(r.ArtId) && _plan.Katalog[r.ArtId].IstZimmer
        || Regeln.Gemeinschaftsraeume.Contains(r.ArtId) || Regeln.Sonstige.Contains(r.ArtId);

    /// <summary>Ein Tag vergeht: belegte Zimmer −20 %, Gemeinschaftsräume −10 % und −2 % je Nutzer, Rezeption/Flur/Treppe −5 %.</summary>
    /// <param name="belegt">Zimmer, in denen letzte Nacht ein Gast schlief.</param>
    /// <param name="nutzer">Wie viele Gäste einen Gemeinschaftsraum nutzten (Bad: zugeteilte belegte Zimmer, Imbiss: alle Gäste).</param>
    /// <returns>Räume, die dabei neu unter „schmutzig“ fielen.</returns>
    public IReadOnlyList<Raum> Verschmutzen(IReadOnlySet<int> belegt, Func<Raum, int> nutzer)
    {
        var neuSchmutzig = new List<Raum>();
        foreach (var r in _plan.Raeume.Where(r => r.Benutzbar).ToList())
        {
            double minus = 0;
            if (_plan.Katalog.Gibt(r.ArtId) && _plan.Katalog[r.ArtId].IstZimmer) minus = belegt.Contains(r.Id) ? Regeln.ZimmerJeNacht : 0;
            else if (Regeln.Gemeinschaftsraeume.Contains(r.ArtId)) minus = Regeln.GemeinschaftJeTag + Regeln.GemeinschaftJeGast * nutzer(r);
            else if (Regeln.Sonstige.Contains(r.ArtId)) minus = Regeln.SonstigeJeTag;
            if (minus <= 0) continue;
            bool vorher = Stufe(r.Id) == Sauberkeitsstufe.Schmutzig;
            Setzen(r.Id, Wert(r.Id) - minus);
            if (!vorher && Stufe(r.Id) == Sauberkeitsstufe.Schmutzig) neuSchmutzig.Add(r);
        }
        return neuSchmutzig;
    }

    public void Putzen(int raumId) => _werte.Remove(raumId);

    /// <summary>Die Reinigungsfirma kommt: alles wieder 100 %, wenn sie gebucht ist. Liefert die geputzten Räume.</summary>
    public IReadOnlyList<int> FirmaPutzt()
    {
        if (!FirmaGebucht) return Array.Empty<int>();
        var ids = _werte.Keys.OrderBy(id => id).ToList();
        _werte.Clear();
        return ids;
    }

    public void Setzen(int raumId, double wert)
    {
        wert = Math.Round(Math.Clamp(wert, 0, 1), 4);
        if (wert >= 1) _werte.Remove(raumId);
        else _werte[raumId] = wert;
    }

    /// <summary>Abgerissene Räume vergessen.</summary>
    public void Aufraeumen()
    {
        foreach (var id in _werte.Keys.Where(id => _plan.Finde(id) is null).ToList()) _werte.Remove(id);
    }

    public void Leeren()
    {
        _werte.Clear();
        FirmaGebucht = true;
    }
}
