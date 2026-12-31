using static Uprise.Core.Texte.Sprache;
using Uprise.Core;
using Uprise.Core.Statik;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Windverband (Paket Hochbau, R45-1): ein Klick auf ein Feld zwischen zwei Stützen setzt gekreuzte Stahlstreben. Am
/// Mauszeiger steht vorher, wie sehr das Kreuz im Sturm hilft.
/// </summary>
internal sealed class Windverbandwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;
    // Die Vorschau rechnet die Statik neu; beim Bewegen über demselben Feld nur einmal.
    private (Windfeld Feld, Statikergebnis Vorher, string Text)? _letzte;

    public Windverbandwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Windverband;

    public BauteilArt? Bauteilart => BauteilArt.Windverband;

    private string Material => _k.Katalog.Alle.First(m => m.Erlaubt(BauteilArt.Windverband)).Id;

    public void Gedrueckt(Mauspunkt p)
    {
        var (feld, grund) = Feld(p);
        if (feld is null || grund is not null)
        {
            _k.Ui.Meldung(grund ?? KeinFeld, fehler: true);
            return;
        }
        var teil = _k.Baufirma.Teil(BauteilArt.Windverband, Material, feld.LinksUnten, feld.RechtsOben, out grund);
        if (teil is null) _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else if (teil.Id < 0)
            _k.Ui.Meldung(T("Baufirma beauftragt: {0} ({1}, fertig in etwa {2}).", Bauteil.ArtName(teil.Art),
                Mass.Euro(_k.Katalog.Berechne(teil).PreisEuro), Mass.Bauzeit(_k.Baufirma.Auftraege.Sum(a => a.RestStunden), 0)));
        _k.Aktualisieren();
        Bewegt(p);
    }

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        var (feld, grund) = Feld(p);
        _k.Ansicht.Vorschau = feld is null ? null : Teil(feld);
        _k.Ansicht.VorschauErlaubt = grund is null;
        _k.Ui.CursorHinweis(feld is null ? grund ?? KeinFeld : grund ?? Hinweis(feld), p.Bildschirm, feld is not null && grund is null);
        _k.Ansicht.QueueRedraw();
    }

    public void Abbrechen() => _k.Ansicht.Vorschau = null;

    private static string KeinFeld => T("Auf ein Feld zwischen zwei Stützen zeigen");

    private Bauteil Teil(Windfeld f) => new(0, BauteilArt.Windverband, Material, f.LinksUnten, f.RechtsOben);

    private (Windfeld? Feld, string? Grund) Feld(Mauspunkt p)
    {
        if (_k.Welt.FehlendeForschung(Material, BauteilArt.Windverband) is { } fehlt) return (null, T("Braucht die Forschung „{0}“ (Taste R).", fehlt));
        var (x, y) = p.Meter;
        if (Windfeld.Suche(_k.Bauwerk.Bauteile, x, y) is not { } feld) return (null, null);
        var pruefung = _k.Bauwerk.Pruefe(BauteilArt.Windverband, Material, feld.LinksUnten, feld.RechtsOben);
        return (feld, pruefung.Erlaubt ? _k.Baufirma.Kollision(Teil(feld)) : pruefung.Grund);
    }

    private string Hinweis(Windfeld feld)
    {
        string preis = $"{Bauteil.ArtName(BauteilArt.Windverband)} · {Mass.Kurz(_k.Katalog.Berechne(Teil(feld)))}";
        if (!_k.Bauwerk.ImWind) return preis + "\n" + T("Wirkt erst, wenn das Haus höher als {0:0} m ist", _k.Bauwerk.Windregeln.AbHoeheM);
        if (!_k.Welt.StatikWarnzeichen) return preis; // Zahlen erst nach „Statik-Grundlagen“
        var vorher = _k.Bauwerk.StatikBeiSturm;
        if (_letzte is { } l && l.Feld == feld && ReferenceEquals(l.Vorher, vorher)) return preis + "\n" + l.Text;
        var nachher = _k.Bauwerk.StatikBeiSturmMit(_k.Bauwerk.Bauteile.Append(Teil(feld) with { Id = _k.Bauwerk.NaechsteId }).ToList());
        string text = T("Stärkste Belastung bei Sturm: {0} → {1}", Mass.Prozent(Hoechste(vorher)), Mass.Prozent(Hoechste(nachher)));
        _letzte = (feld, vorher, text);
        return preis + "\n" + text;
    }

    private static double Hoechste(Statikergebnis s) => s.Teile.Values.Select(t => t.Auslastung).DefaultIfEmpty(0).Max();
}
