using Uprise.Core.Geld;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Welt;

/// <summary>Zahlen für den Baukran (Daten/hochbau.json „kran“).</summary>
/// <param name="StahlZeitfaktor">Bauzeit für Stahlteile mit Kran (0,5 = halb so lang).</param>
/// <param name="Stahl">Materialien, die der Kran schneller hebt.</param>
public sealed record Kranregeln(string Forschung, double AufstellenEuro, double EuroJeTag, double StahlZeitfaktor, IReadOnlyList<string> Stahl)
{
    public static Kranregeln Standard() => Datenquelle.Json<Huelle>(Datenquelle.Text("hochbau.json")).Kran;

    private sealed record Huelle(Kranregeln Kran);
}

/// <summary>
/// Der Baukran neben dem Turm (Paket Hochbau mit Stahl, R45-1): einmal bezahlen, danach Miete je Tag, jederzeit abbaubar.
/// Solange er steht, dauert Bauen weit oben nicht länger als unten, und Stahlteile gehen doppelt so schnell.
/// </summary>
public sealed class Baukran
{
    private readonly Kasse _kasse;
    private readonly Func<string, bool> _erforscht;

    public Baukran(Kranregeln regeln, Kasse kasse, Func<string, bool> erforscht)
    {
        Regeln = regeln;
        _kasse = kasse;
        _erforscht = erforscht;
    }

    public Kranregeln Regeln { get; }

    public bool Steht { get; private set; }

    public bool Erforscht => _erforscht(Regeln.Forschung);

    public double EuroJeTag => Steht ? Regeln.EuroJeTag : 0;

    public event Action? Geaendert;

    public bool Aufstellen(out string? grund)
    {
        grund = Steht ? T("Der Baukran steht schon.") : !Erforscht ? T("Braucht zuerst die Forschung „{0}“.", T("Baukran")) : null;
        if (grund is not null || !_kasse.Bezahlen(Buchungsgruppe.Bau, T("Baukran aufstellen"), Regeln.AufstellenEuro, out grund)) return false;
        Setzen(true);
        return true;
    }

    public void Abbauen() => Setzen(false);

    /// <summary>Beim Laden und beim neuen Spiel.</summary>
    public void Setzen(bool steht)
    {
        if (Steht == steht) return;
        Steht = steht;
        Geaendert?.Invoke();
    }
}
