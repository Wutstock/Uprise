using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Texte;

namespace Uprise.Core.Geld;

/// <summary>
/// Bankkredit (Zahlenpaket 7.2): Rahmen nach Schwierigkeit, +1.000 € je ganzem Ruf-Stern ueber 2; Zinsen je Jahreszeit auf die
/// Restschuld; Tilgung jederzeit frei.
/// </summary>
public sealed class Kredit
{
    private readonly Kasse _kasse;
    private readonly Kostensaetze _saetze;
    private readonly Func<double> _ruf;

    /// <param name="ruf">Der Ruf des Motels (Teil E); bis dahin 2,0.</param>
    public Kredit(Kasse kasse, Kostensaetze saetze, Func<double> ruf)
    {
        _kasse = kasse;
        _saetze = saetze;
        _ruf = ruf;
    }

    public Schwierigkeit Grad { get; set; } = Schwierigkeit.Normal();

    public double Schuld { get; private set; }

    public double Rahmen => Grad.Kreditrahmen + _saetze.KreditMehrJeRufstern * Math.Max(0, Math.Floor(_ruf()) - _saetze.KreditAbRufsterne);

    public double Frei => Math.Max(0, Rahmen - Schuld);

    public event Action? Geaendert;

    public bool Aufnehmen(double betrag, out string? grund)
    {
        grund = betrag <= 0 ? T("Betrag fehlt.") : betrag > Frei + 0.005 ? T("Der Rahmen reicht nur noch für {0}.", Format.Euro(Frei)) : null;
        if (grund is not null) return false;
        Schuld += betrag;
        _kasse.Buchen(Buchungsgruppe.Finanzierung, T("Kredit aufgenommen"), betrag);
        Geaendert?.Invoke();
        return true;
    }

    public bool Tilgen(double betrag, out string? grund)
    {
        betrag = Math.Min(betrag, Schuld);
        grund = betrag <= 0 ? T("Es gibt nichts zu tilgen.") : _kasse.Kontostand < betrag ? T("Dafür reicht das Geld nicht.") : null;
        if (grund is not null) return false;
        Schuld -= betrag;
        _kasse.Buchen(Buchungsgruppe.Finanzierung, T("Kredit getilgt"), -betrag);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Zinsen am Ende der Jahreszeit, dem letzten Tag zugerechnet.</summary>
    public void ZinsenBuchen(int tag)
    {
        double zinsen = Math.Round(Schuld * Grad.ZinsenJeJahreszeit, 2);
        if (zinsen > 0) _kasse.Buchen(Buchungsgruppe.Kredit, T("Zinsen für die Jahreszeit"), -zinsen, tag: tag);
    }

    public void Setzen(double schuld)
    {
        Schuld = Math.Max(0, schuld);
        Geaendert?.Invoke();
    }
}
