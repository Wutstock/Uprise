using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet Spielereignisse mit dem Ton-Grundpaket (Norman 22.12.2026): Bauen (während die Baufirma arbeitet und die Zeit
/// läuft), Fertig (Bauauftrag oder Forschung), Geld (Einnahme), Fund bzw. Warnung (Blindgänger), Einsturz, neue Warnung,
/// Fehlermeldung. Die Umgebung folgt Jahreszeit, Turmhöhe, Gästen und Uhrzeit.
/// Paket „Lebendige Baustelle und Klangwelt“ (Norman 25.12.2026): Sägen und Schweißen je Material, Knarzen bei Überlast,
/// Bus bei Ankunft, Aufzug-„Pling“, Küche, Ofen, Technik, Vögel und Grillen; was wie laut ist, rechnet <see cref="Uprise.Core.Ton.Klangwelt"/>.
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
        if (auftraege > 0 && _zeitLaeuft()) Bauschlag(delta);
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        if (_zeitLaeuft() && Ueberlastet()) _ton.Spielen("knarzen"); // man hört die Gefahr, bevor man sie sieht
        // Musik (R37): im Motel nach der Spielstunde, im Sandkasten immer das Tagstück.
        _ton.MusikStunde = _welt.Art == Spielart.Motel ? _welt.Kalender.Stunde : 12;
        if (_welt.Art != Spielart.Motel)
        {
            foreach (var s in _klang.Schleifen) _ton.Umgebungspegel(s, 0);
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
        var raeume = _welt.Raumplan.Raeume;
        _ton.Umgebungspegel("kueche", _klang.Raum("kueche", _klang.Zaehle("kueche", raeume), kalender.Stunde));
        _ton.Umgebungspegel("technik", _klang.Raum("technik", _klang.Zaehle("technik", raeume), kalender.Stunde));
        _ton.Umgebungspegel("ofen", _klang.Raum("ofen", _welt.BrennendeOefen.Count(), kalender.Stunde));
        _ton.Umgebungspegel("voegel", _klang.Draussen("voegel", kalender.Jahreszeit, kalender.Stunde, lage));
        _ton.Umgebungspegel("grillen", _klang.Draussen("grillen", kalender.Jahreszeit, kalender.Stunde, lage));
        if (!_zeitLaeuft()) return;
        if (_klang.Pling(_welt.Raumplan.Wege.Aufzuege.Count > 0, _welt.Gaeste.Gaeste.Count, Takt, Random.Shared.NextDouble())) _ton.Spielen("pling");
        BusPruefen();
    }

    private readonly Uprise.Core.Ton.Klangwelt _klang = new(Uprise.Core.Ton.Klangweltregeln.Standard());
    private double _bauTakt;
    private int _bauSchlag;
    private double? _letzteMinute;
    private double? _naechsterBus;

    /// <summary>Hämmern, Sägen (Holz) oder Schweißen (Stahl) im Abstand des Bau-Geräuschs.</summary>
    private void Bauschlag(double delta)
    {
        _bauTakt -= delta;
        if (_bauTakt > 0) return;
        _bauTakt = _regeln.Effekte["bauen"].AbstandSek;
        string? material = _welt.Baufirma.InArbeit.Select(a => a.Aktuell?.Teil?.MaterialId).FirstOrDefault(m => m is not null);
        _ton.Spielen(_klang.Baugeraeusch(material, _bauSchlag++));
    }

    /// <summary>Ist ein Bauteil so belastet, dass es bald bricht (dieselbe Grenze wie das rote Blinken)?</summary>
    private bool Ueberlastet()
    {
        var bw = _welt.Bauwerk;
        if (bw.Anzahl == 0) return false;
        var statik = bw.Statik;
        return bw.Bauteile.Any(b => statik.Fuer(b.Id) is { AufDemBoden: false } e
            && Uprise.Core.Versagen.Versagensrechnung.Wirksam(e, bw.Regeln) >= bw.Regeln.WarnungAb);
    }

    /// <summary>Ein Bus ist gerade angekommen: die nächste geplante Busankunft ist inzwischen vorbei (das Spiel nimmt
    /// angekommene Gäste aus dem Plan, deshalb merken wir uns die Uhrzeit vorher).</summary>
    private void BusPruefen()
    {
        double jetzt = _welt.Bauwerk.Spielminuten % Uprise.Core.Welt.Kalender.MinutenJeTag;
        if (_naechsterBus is double bus && jetzt >= bus && (_letzteMinute is not double vorher || jetzt >= vorher)) _ton.Spielen("bus");
        _naechsterBus = _welt.Gaeste.Ankuenfte.Where(a => a.Art == Uprise.Core.Gaeste.Anreiseart.Bus && a.Minute > jetzt)
            .Select(a => (double?)a.Minute).Min();
        _letzteMinute = jetzt;
    }

    private readonly Uprise.Core.Ton.Tonregeln _regeln = Uprise.Core.Ton.Tonregeln.Standard();
}
