using Uprise.Core.Welt;

namespace Uprise.Core.Komfort;

/// <summary>Werte für Tageslicht und Raumklima aus <c>komfort.json</c> (Bauplan 0.6, Abschnitte 8c und 8d).</summary>
public sealed class Raumklimaregeln
{
    public double FensterKomfort { get; set; } = 10;
    public double StickigGesundheit { get; set; } = 20;
    public double GesundheitStart { get; set; } = 80;
    public double GestankGesundheit { get; set; } = 10;

    public static Raumklimaregeln Standard() => AusJson(Datenquelle.Text("komfort.json"));

    public static Raumklimaregeln AusJson(string json) => Datenquelle.Json<DateiDto>(json).Raumklima ?? new Raumklimaregeln();

    private sealed class DateiDto
    {
        public Raumklimaregeln? Raumklima { get; set; }
    }
}

/// <summary>
/// Tageslicht und Raumklima (Bauplan 0.6, Teil I): Ein Zimmer an einer Außenwand hat ein Fenster (Annahme B8) und bekommt
/// Komfort +10; ohne Fenster ist es stickig (Gesundheit −20). Gesundheit startet bei 80 und verliert durch Schmutz,
/// Gestank (B4) und stickige Luft.
/// </summary>
public sealed class Raumklima
{
    private readonly Raumplan _plan;

    public Raumklima(Raumklimaregeln regeln, Raumplan plan)
    {
        Regeln = regeln;
        _plan = plan;
    }

    public Raumklimaregeln Regeln { get; }

    public bool Fenster(Raum r) => _plan.HatFenster(r);

    public bool Stickig(Raum r) => !Fenster(r);

    /// <summary>Komfort-Bonus fürs Fenster (positiv).</summary>
    public double Fensterbonus(Raum r) => Fenster(r) ? Regeln.FensterKomfort : 0;

    /// <param name="schmutz">Abzug aus der Sauberkeit (0, 15 oder 30).</param>
    /// <param name="gestank">Stinkt es von der vollen Sammelstelle?</param>
    public double Gesundheit(Raum r, double schmutz, bool gestank) => Math.Clamp(Regeln.GesundheitStart
        - (Stickig(r) ? Regeln.StickigGesundheit : 0) - schmutz - (gestank ? Regeln.GestankGesundheit : 0), 0, 100);
}
