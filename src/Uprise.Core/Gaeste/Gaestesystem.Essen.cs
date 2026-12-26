using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Geld;
using Uprise.Core.Versagen;
using Uprise.Core.Welt;

namespace Uprise.Core.Gaeste;

/// <summary>Gästesystem: Imbiss und Restaurant, Zwischenabrechnung (ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public sealed partial class Gaestesystem
{
    /// <summary>Gäste, deren Zimmer ein offener Imbiss erreicht (nur sie kaufen dort).</summary>
    public int GaesteMitImbiss()
    {
        var offene = Imbisse.Offene();
        if (offene.Count == 0) return 0;
        return _gaeste.Count(g => _plan.Finde(g.ZimmerId) is { } z && Imbisse.Fuer(z, offene) is not null);
    }

    /// <summary>Was die Gäste im Haus je Nacht bringen: Zimmerpreis plus erwarteter Imbiss-Gewinn (Hochrechnung, T-95).</summary>
    public double EinnahmenJeNachtJetzt()
    {
        var offene = Imbisse.Offene();
        double essen = offene.Count == 0 ? 0 : _gaeste.Sum(g => _plan.Finde(g.ZimmerId) is { } z && Imbisse.Fuer(z, offene) is { } ort
            ? Essensgewinn(ort.ArtId) : 0);
        return _gaeste.Sum(g => g.PreisJeNacht) + essen;
    }

    /// <summary>Erwarteter Gewinn je Gast und Tag an diesem Ort zum Essen (Anteil × Arbeit × (Umsatz − Ware)).</summary>
    private double Essensgewinn(string art)
    {
        var r = Essensregeln(art);
        string rolle = art == Imbissreichweite.Restaurant ? "koch" : "imbiss";
        return r.Anteil * Arbeitsfaktor(rolle) * (r.Umsatz * Forschungsfaktor("imbiss") - r.Wareneinsatz);
    }

    private Gaesteregeln.ImbissDto Essensregeln(string art) => art == Imbissreichweite.Restaurant ? _regeln.Restaurant : _regeln.Imbiss;

    /// <summary>
    /// Stufe 0.7, Teil C: Andrang an Bad und Imbiss des vergangenen Tages. Wer beim Imbiss bedient wurde, kauft dort; wer
    /// lange warten musste oder aufgab, verliert etwas Zufriedenheit (bei der Abreise im Schnitt je Nacht).
    /// </summary>
    private void AndrangRechnen(int tag)
    {
        if (_geplantTag != tag) GaengePlanen(tag); // z. B. gleich nach dem Laden
        var ergebnis = _andrang.Ergebnis();
        Gestern = ergebnis;
        for (int i = 0; i < _gaeste.Count; i++)
            if (ergebnis.Abzug.TryGetValue(_gaeste[i].Id, out double minus))
                _gaeste[i] = _gaeste[i] with { Warteabzug = _gaeste[i].Warteabzug + minus };
        EssenBuchen(tag, double.PositiveInfinity);
    }

    /// <summary>R28-1: Was heute schon an Essen gebucht ist (Tag, Gäste im Imbiss, Gäste im Restaurant); für den Spielstand.</summary>
    public (int Tag, int Imbiss, int Restaurant) EssenGebucht { get; set; } = (-1, 0, 0);

    /// <summary>
    /// R28-1 (Norman 21.12.2026): Zwischenabrechnung alle paar Stunden. Jeder Gast zahlt seinen Anteil am Nachtpreis (höchstens
    /// den ganzen Aufenthalt, der Rest kommt bei der Abreise), Imbiss und Restaurant buchen, wer bis <paramref name="bisMinute"/>
    /// fertig gegessen hat.
    /// </summary>
    public void Zwischenabrechnung(int tag, double bisMinute, double anteil)
    {
        if (!Aktiv) return;
        for (int i = 0; i < _gaeste.Count; i++)
        {
            var g = _gaeste[i];
            double teil = Math.Round(Math.Min(g.PreisJeNacht * anteil, g.Gesamtpreis - g.Bezahlt), 2);
            if (teil < 0.005 || _plan.Finde(g.ZimmerId) is null) continue;
            _kasse.Buchen(Buchungsgruppe.Zimmer, ZimmerText(_regeln.Klasse(g.KlasseId)), teil, g.ZimmerId, tag);
            _gaeste[i] = g with { Bezahlt = g.Bezahlt + teil };
        }
        if (_geplantTag == tag) EssenBuchen(tag, bisMinute);
    }

    private static string ZimmerText(Gaesteklasse klasse) => T("Zimmer {0}", klasse.Name);

    /// <summary>Bucht die Essen bis zur Minute, die noch nicht gebucht sind.</summary>
    private void EssenBuchen(int tag, double bisMinute)
    {
        var ergebnis = _andrang.Ergebnis();
        var fertig = ergebnis.Gaenge.Where(g => !g.Aufgegeben && g.Fertig <= bisMinute && ergebnis.Gegessen.Contains(g.GastId)
                && _plan.Finde(g.DienstId) is { } r && Imbissreichweite.IstEssen(r.ArtId))
            .Select(g => g.GastId).Distinct().ToList();
        int restaurant = fertig.Count(ergebnis.ImRestaurant.Contains), imbiss = fertig.Count - restaurant;
        var schon = EssenGebucht.Tag == tag ? EssenGebucht : (Tag: tag, Imbiss: 0, Restaurant: 0);
        // Wird ein Imbiss mitten am Tag abgerissen, fallen seine Gäste aus der Rechnung. Schon Bezahltes bleibt bezahlt.
        imbiss = Math.Max(imbiss, schon.Imbiss);
        restaurant = Math.Max(restaurant, schon.Restaurant);
        EssenGebucht = (tag, imbiss, restaurant);
        int neuImbiss = imbiss - schon.Imbiss, neuRestaurant = restaurant - schon.Restaurant;
        double faktor = Forschungsfaktor("imbiss");
        if (neuImbiss != 0)
        {
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Imbiss: {0} Gäste", neuImbiss), neuImbiss * _regeln.Imbiss.Umsatz * faktor, tag: tag);
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Imbiss: Wareneinsatz"), -neuImbiss * _regeln.Imbiss.Wareneinsatz, tag: tag);
        }
        if (neuRestaurant != 0)
        {
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Restaurant: {0} Gäste", neuRestaurant), neuRestaurant * _regeln.Restaurant.Umsatz * faktor, tag: tag);
            _kasse.Buchen(Buchungsgruppe.Imbiss, T("Restaurant: Wareneinsatz"), -neuRestaurant * _regeln.Restaurant.Wareneinsatz, tag: tag);
        }
    }
}
