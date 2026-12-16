using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Auswahl = normaler Mauszeiger. Seit Normans Test 0.8 (16.12.2026, T-175) waehlt ein Linksklick nichts mehr aus:
/// Ueberfahren zeigt die Kurzinfo, Rechtsklick das Kontextmenue mit „Info“. Ein Linksklick schliesst nur das Infofenster.
/// </summary>
internal sealed class Auswahlwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;

    public Auswahlwerkzeug(Werkzeugkontext kontext) => _k = kontext;

    public Werkzeug Art => Werkzeug.Auswahl;

    public void Gedrueckt(Mauspunkt p)
    {
        _k.Ansicht.AuswahlId = null;
        _k.Ansicht.RaumAuswahlId = null;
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
