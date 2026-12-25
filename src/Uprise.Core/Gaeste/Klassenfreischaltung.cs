using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Gaeste;

/// <summary>Eine Bedingung der Freischaltung mit Haken, für die Firmendaten (Bauplan Gästeklassen, Teil G).</summary>
public sealed record Bedingung(string Text, bool Erfuellt);

/// <summary>
/// Freischaltung der anspruchsvollen Gästeklassen (Norman 25.12.2026, R39-1 „Ja, Ruf und Angebot“): Geschäftsreisende,
/// Premiumgäste und VIPs kommen erst, wenn der Ruf reicht und das passende Angebot fertig steht.
/// </summary>
public sealed class Klassenfreischaltung
{
    private readonly Gaesteregeln _regeln;
    private readonly Raumplan _plan;

    public Klassenfreischaltung(Gaesteregeln regeln, Raumplan plan)
    {
        _regeln = regeln;
        _plan = plan;
    }

    /// <summary>Die Klassen, die eine Freischaltung brauchen, in der Reihenfolge der Datendatei.</summary>
    public IEnumerable<Gaesteklasse> Anspruchsvolle => _regeln.Klassen.Where(k => k.Anspruchsvoll);

    private IEnumerable<Raum> Fertige => _plan.Raeume.Where(r => r.Benutzbar && !_plan.Eingestuerzt(r));

    /// <summary>Alle Bedingungen einer Klasse; der Ruf zählt auf eine Stelle gerundet (wie bei allen Schwellen).</summary>
    public IReadOnlyList<Bedingung> Bedingungen(Gaesteklasse k, double ruf)
    {
        if (k.Freischaltung is not { } f) return Array.Empty<Bedingung>();
        var liste = new List<Bedingung> { new(T("Ruf {0:0.0} von {1:0.0}", Math.Round(ruf, 1), f.Ruf), Math.Round(ruf, 1) >= f.Ruf - 1e-9) };
        if (f.Zimmer.Count > 0)
        {
            string arten = string.Join(T(" oder "), f.Zimmer.Select(a => _plan.Katalog[a].Name));
            string text = f.ZimmerAbStockwerk > 0 ? T("{0} ab dem {1}. Stock", arten, f.ZimmerAbStockwerk) : arten;
            liste.Add(new Bedingung(text, Fertige.Any(r => f.Zimmer.Contains(r.ArtId) && r.Stockwerk >= f.ZimmerAbStockwerk)));
        }
        foreach (var raum in f.Raeume)
            liste.Add(new Bedingung(_plan.Katalog[raum].Name, Fertige.Any(r => r.ArtId == raum)));
        return liste;
    }

    public bool Frei(Gaesteklasse k, double ruf) => !k.Anspruchsvoll || Bedingungen(k, ruf).All(b => b.Erfuellt);

    /// <summary>Die heute freien anspruchsvollen Klassen.</summary>
    public IReadOnlyList<Gaesteklasse> FreieKlassen(double ruf) => Anspruchsvolle.Where(k => Frei(k, ruf)).ToList();
}
