using static Uprise.Core.Texte.Sprache;
using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Bodengutachten: deckt einen 5-m-Streifen bis 15 m Tiefe auf (Paket Welt und Untergrund, Teil C).</summary>
internal sealed class Gutachtenwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;

    public Gutachtenwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Gutachten;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        int meter = (int)Math.Floor(x);
        if (y > 1.5 || meter < 0 || meter >= _k.Bauwerk.Grundstueck.BreiteMeter)
        {
            _k.Ui.Meldung(T("Für ein Bodengutachten auf den Boden klicken."), fehler: true);
            return;
        }
        var (von, bis) = _k.Welt.GutachtenStreifen(meter);
        bool neu = _k.Welt.Gutachten(meter, out var grund);
        if (grund is not null)
        {
            _k.Ui.Meldung(grund, fehler: true);
            return;
        }
        _k.Ui.Meldung(neu ? T("Bodengutachten {0}–{1} m: Der Boden ist jetzt bis 15 m Tiefe bekannt.", von, bis)
            : T("Der Boden von {0} bis {1} m ist schon bekannt.", von, bis));
    }

    public void Bewegt(Mauspunkt p)
    {
        _k.OhneFang();
        var (von, bis) = _k.Welt.GutachtenStreifen((int)Math.Floor(p.Meter.X));
        _k.Ui.CursorHinweis(T("Bodengutachten {0}–{1} m", von, bis), p.Bildschirm, true);
        _k.Ansicht.QueueRedraw();
    }
}
