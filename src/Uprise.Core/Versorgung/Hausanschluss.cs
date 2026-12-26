using Uprise.Core.Geld;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Versorgung;

/// <summary>
/// Der Hausanschluss (Bauplan 0.5, 5.1): einziger Erzeuger in 0.5, je Medium eine Ausbaustufe. Er sitzt an der Aussenwand
/// im Erdgeschoss auf Hoehe der ersten Decke (Annahme A15), im Sandkasten am linken Rand. Leitungen, die dort beginnen
/// oder vorbeilaufen, haengen am Netz.
/// </summary>
public sealed class Hausanschluss
{
    private readonly Versorgungsregeln _regeln;

    public Hausanschluss(Versorgungsregeln regeln) => _regeln = regeln;

    /// <summary>Wo er sitzt (Viertelmeter).</summary>
    public Punkt Ort { get; private set; } = new(0, Raster.StockwerkMeter * Punkt.ViertelJeMeter);

    public int StufeStrom { get; private set; }

    public int StufeWasser { get; private set; }

    public int Stufe(Medium m) => m == Medium.Strom ? StufeStrom : StufeWasser;

    /// <summary>Was der Anschluss liefert; Wärme kommt nie aus der Straße, sondern vom Kessel im Haus.</summary>
    public double Kapazitaet(Medium m) => m == Medium.Waerme ? 0 : _regeln.Stufen(m)[Stufe(m)].Kapazitaet * Faktor(m);

    /// <summary>Mehr Leistung durch Mini-Techs (R17-1: Mehrfachstecker, Spararmatur); setzt die Spielwelt.</summary>
    public Func<Medium, double> Faktor { get; set; } = _ => 1;

    /// <summary>Name einer Forschung für den Grund; setzt die Spielwelt.</summary>
    public Func<string, string> ForschungName { get; set; } = id => id;

    /// <summary>Nach einer neuen Mini-Tech neu rechnen lassen.</summary>
    public void Auffrischen() => Geaendert?.Invoke();

    /// <summary>Grundgebuehr am Tag fuer beide Medien.</summary>
    public double GrundgebuehrJeTag => _regeln.GrundgebuehrStrom + _regeln.GrundgebuehrWasser;

    /// <summary>Die naechste Stufe, falls es eine gibt.</summary>
    public Anschlussstufe? NaechsteStufe(Medium m) => Stufe(m) + 1 < _regeln.Stufen(m).Count ? _regeln.Stufen(m)[Stufe(m) + 1] : null;

    public event Action? Geaendert;

    /// <summary>Neues Spiel oder Laden: Ort und Stufen setzen.</summary>
    public void Setzen(Punkt ort, int stufeStrom = 0, int stufeWasser = 0)
    {
        Ort = ort;
        StufeStrom = Math.Clamp(stufeStrom, 0, _regeln.StufenStrom.Count - 1);
        StufeWasser = Math.Clamp(stufeWasser, 0, _regeln.StufenWasser.Count - 1);
        Geaendert?.Invoke();
    }

    /// <summary>Anschluss vergroessern: braucht die Forschung und Geld. false mit Grund, wenn es nicht geht.</summary>
    public bool Vergroessern(Medium m, Kasse kasse, Func<string, bool> erforscht, out string? grund)
    {
        grund = null;
        if (NaechsteStufe(m) is not { } neu)
        {
            grund = T("Der Anschluss ist schon am größten.");
            return false;
        }
        if (neu.Forschung is { } f && !erforscht(f))
        {
            grund = T("Braucht zuerst die Forschung „{0}“.", ForschungName(f));
            return false;
        }
        if (!kasse.Bezahlen(Buchungsgruppe.Bau, m == Medium.Strom ? T("Stromanschluss vergrößert") : T("Wasseranschluss vergrößert"), neu.Preis, out grund))
            return false;
        if (m == Medium.Strom) StufeStrom++;
        else StufeWasser++;
        Geaendert?.Invoke();
        return true;
    }
}
