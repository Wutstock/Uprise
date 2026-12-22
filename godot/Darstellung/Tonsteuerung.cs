using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet Spielereignisse mit dem Ton-Grundpaket (Norman 22.12.2026): Bauen (während die Baufirma arbeitet und die Zeit
/// läuft), Fertig (Bauauftrag oder Forschung), Geld (Einnahme), Fund bzw. Warnung (Blindgänger), Einsturz, neue Warnung,
/// Fehlermeldung. Die Umgebung folgt Jahreszeit, Turmhöhe, Gästen und Uhrzeit.
/// </summary>
internal sealed class Tonsteuerung
{
    private const double Takt = 0.5;
    private readonly Spielwelt _welt;
    private readonly Tonanlage _ton;
    private readonly Func<bool> _zeitLaeuft;
    private int _auftraege;
    private int _offeneFunde;
    private double _bisNaechstes;

    public Tonsteuerung(Spielwelt welt, Oberflaeche ui, Tonanlage ton, Func<bool> zeitLaeuft)
    {
        _welt = welt;
        _ton = ton;
        _zeitLaeuft = zeitLaeuft;
        welt.Bauwerk.Eingestuerzt += () => _ton.Spielen("einsturz");
        welt.Forschung.Abgeschlossen += _ => _ton.Spielen("fertig");
        welt.Kasse.Gebucht += b => { if (b.Betrag > 0) _ton.Spielen("geld"); };
        welt.Funde.Geaendert += FundeGeaendert;
        ui.WarnzahlGestiegen += () => _ton.Spielen("warnung");
        ui.FehlerGemeldet += () => _ton.Spielen("fehler");
        _auftraege = welt.Baufirma.Auftraege.Count;
        _offeneFunde = welt.Funde.Offen.Count;
    }

    private void FundeGeaendert()
    {
        var offen = _welt.Funde.Offen;
        if (offen.Count > _offeneFunde)
            _ton.Spielen(_welt.Funde.Art(offen[^1]).Blindgaenger ? "warnung" : "fund");
        _offeneFunde = offen.Count;
    }

    /// <summary>Jedes Bild aus der Hauptszene.</summary>
    public void Weiter(double delta)
    {
        int auftraege = _welt.Baufirma.Auftraege.Count;
        if (auftraege < _auftraege) _ton.Spielen("fertig");
        _auftraege = auftraege;
        if (auftraege > 0 && _zeitLaeuft()) _ton.Spielen("bauen"); // Abstand aus toene.json
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        if (_welt.Art != Spielart.Motel)
        {
            _ton.Umgebungspegel("wind", 0);
            _ton.Umgebungspegel("stimmen", 0);
            _ton.Umgebungspegel("regen", 0);
            return;
        }
        int oben = _welt.Raumplan.Raeume.Select(r => r.Stockwerk).DefaultIfEmpty(0).Max();
        var kalender = _welt.Kalender;
        var lage = _welt.WetterJetzt;
        _ton.Umgebungspegel("wind", _regeln.Wind(kalender.Jahreszeit, oben, lage));
        _ton.Umgebungspegel("regen", _regeln.Regen(lage));
        if (_zeitLaeuft() && _regeln.Donner(lage, Takt, Random.Shared.NextDouble())) _ton.Spielen("donner");
        _ton.Umgebungspegel("stimmen", _regeln.Stimmen(_welt.Gaeste.Gaeste.Count, kalender.Stunde));
    }

    private readonly Uprise.Core.Ton.Tonregeln _regeln = Uprise.Core.Ton.Tonregeln.Standard();
}
