using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Upgrade-Werkzeug (Normans Test 0.9, T-195): ein stehendes Bauteil anklicken, es wird im gewählten Material neu gebaut.
/// Am Mauszeiger stehen vorher Preis und Auslastung; was die Statik danach nicht hält, lehnt der Kern mit Grund ab.
/// Norman 30.12.2026 (T-221): In der Versorgungsansicht wirkt es auf Kabel und Rohre; ein Klick zeigt die stärkeren Sorten.
/// </summary>
internal sealed class Aufwertwerkzeug : IWerkzeug
{
    private const double AuswahlAbstandMeter = 0.4;
    private readonly Werkzeugkontext _k;
    // Die Vorschau rechnet die Statik neu; beim Bewegen über demselben Teil nur einmal.
    private (int Id, string Material, object Statik, Aufwertungsangebot Angebot)? _letzte;

    public Aufwertwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Aufwerten;

    public void Gedrueckt(Mauspunkt p)
    {
        if (_k.Ansicht.VersorgungAnsicht)
        {
            if (_k.LeitungAufwerten?.Invoke(p) != true) _k.Ui.Meldung(T("Hier liegt keine Leitung."), fehler: true);
            return;
        }
        if (Getroffen(p) is not { } id) return;
        if (_k.Welt.Aufwerten(id, _k.Material, out var grund))
        {
            _k.Ui.Meldung(T("Auftrag erteilt: {0}.", Beschreibung(_k.Welt.Aufwertung(id, _k.Material))));
            _k.Aktualisieren();
        }
        else _k.Ui.Meldung(grund ?? T("Geht nicht."), fehler: true);
    }

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        if (_k.Ansicht.VersorgungAnsicht)
        {
            _k.Ui.CursorHinweis(Leitungshinweis(p), p.Bildschirm, true);
            return;
        }
        if (Getroffen(p) is { } id)
        {
            var a = Angebot(id);
            string text = a.Erlaubt
                ? T("{0}\n{1} · Auslastung {2:0} % → {3:0} %", Beschreibung(a), Mass.Euro(a.PreisEuro), a.AuslastungVorher * 100, a.AuslastungNachher * 100)
                : a.Grund!;
            _k.Ui.CursorHinweis(text, p.Bildschirm, a.Erlaubt);
        }
        else _k.Ui.CursorHinweis(T("Bauteil anklicken: wird aus {0} neu gebaut\nKabel und Rohre: „Aufwerten“ in der Gruppe Versorgung wählen",
            _k.Katalog[_k.Material].Name), p.Bildschirm, true);
        _k.Ansicht.QueueRedraw();
    }

    private string Leitungshinweis(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var hier = _k.Welt.Leitungen.AlleAm(x, y, Kontextaktionen.Leitungsabstand).Where(l => l.Fertig).ToList();
        return hier.Count == 0 ? T("Kabel oder Rohr anklicken: zeigt stärkere Sorten")
            : string.Join("\n", hier.Select(l => _k.Welt.Auskunft.Kurz(l.Id, l.Medium))) + "\n" + T("Klick: stärkere Sorten zeigen");
    }

    private Aufwertungsangebot Angebot(int id)
    {
        var statik = _k.Bauwerk.Statik;
        if (_letzte is { } l && l.Id == id && l.Material == _k.Material && ReferenceEquals(l.Statik, statik)) return l.Angebot;
        var a = _k.Welt.Aufwertung(id, _k.Material);
        _letzte = (id, _k.Material, statik, a);
        return a;
    }

    private int? Getroffen(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        return (_k.TeilImBild(p) ?? _k.Bauwerk.AmPunkt(x, y, AuswahlAbstandMeter)) is { Id: > 0 } t ? t.Id : null;
    }

    private string Beschreibung(Aufwertungsangebot a) => a.Teil is { } t
        ? T("{0} Nr. {1}: {2} → {3}", Uprise.Core.Bauteil.ArtName(t.Art), t.Id, _k.Katalog[t.MaterialId].Name, _k.Katalog[a.MaterialId].Name)
        : "";
}
