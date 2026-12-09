using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>Auswahl: Bauteil anklicken, das Infofenster zeigt es (Bauplan 0.1/0.2).</summary>
internal sealed class Auswahlwerkzeug : IWerkzeug
{
    private const double AuswahlAbstandMeter = 0.4;
    private readonly Werkzeugkontext _k;

    public Auswahlwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Auswahl;

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        var getroffen = _k.TeilImBild(p) ?? _k.Bauwerk.AmPunkt(x, y, AuswahlAbstandMeter);
        _k.Ansicht.AuswahlId = getroffen?.Id;
        _k.Ansicht.RaumAuswahlId = getroffen is null ? _k.Raeume.RaumAm(x, y)?.Id : null;
        _k.Aktualisieren();
    }

    public void Bewegt(Mauspunkt p) => OhneHinweis(_k, p);

    /// <summary>Kein Einrasten, kein Hinweis am Mauszeiger.</summary>
    internal static void OhneHinweis(Werkzeugkontext k, Mauspunkt p)
    {
        k.OhneFang();
        k.Ui.CursorHinweis(null, p.Bildschirm, true);
        k.Ansicht.QueueRedraw();
    }
}
