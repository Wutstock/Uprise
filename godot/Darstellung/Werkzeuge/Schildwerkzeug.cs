using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Welt;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Schild ans Haus klicken (Paket Fassade, Norman 25.12.2026, R38): Holzschild und Leuchtkasten an die nähere Außenwand des
/// Raums unter der Maus, die Neon-Dachschrift aufs Dach. Ob es geht, sagt der Kern (<see cref="Reklame.Grund"/>); die Vorschau
/// zeigt grün oder rot, wo das Schild hinge.
/// </summary>
internal sealed class Schildwerkzeug : IWerkzeug
{
    private readonly Werkzeugkontext _k;
    private readonly string _artId;

    public Schildwerkzeug(Werkzeugkontext kontext, Werkzeug art, string artId)
    {
        _k = kontext;
        Art = art;
        _artId = artId;
    }

    public Werkzeug Art { get; }

    private Reklame Reklame => _k.Welt.Reklame;

    /// <summary>Raum, an den das Schild käme: unter der Maus, beim Dach auch der Raum direkt darunter.</summary>
    private (Raum Raum, Schildseite Seite)? Ziel(double x, double y)
    {
        var art = Reklame.Regeln.Art(_artId)!;
        var raum = _k.Raeume.RaumAm(x, y);
        if (art.AufsDach && raum is null)
            raum = _k.Raeume.RaumAm(x, y - _k.Raeume.Katalog.RaumhoeheM * 0.75) ?? _k.Raeume.RaumAm(x, y - 1);
        if (!art.AufsDach && raum is null) // neben der Wand geklickt: nächsten Raum auf der Höhe nehmen
            raum = _k.Raeume.RaumAm(x + 1.5, y) ?? _k.Raeume.RaumAm(x - 1.5, y) ?? _k.Raeume.RaumAm(x + 3, y) ?? _k.Raeume.RaumAm(x - 3, y);
        return raum is null ? null : (raum, Reklame.SeiteFuer(art, raum, x));
    }

    public void Gedrueckt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        if (Ziel(x, y) is not { } z)
        {
            _k.Ui.Meldung(T("An einen Raum klicken."), fehler: true);
            return;
        }
        if (Reklame.Bauen(_artId, z.Raum.Id, z.Seite, _k.Schildfarbe, out var grund) is null)
            _k.Ui.Meldung(grund ?? T("Geht hier nicht."), fehler: true);
        else _k.Ui.Meldung(T("{0} hängt.", Reklame.Regeln.Art(_artId)!.Name));
        _k.Ansicht.SchildVorschau = null;
        _k.Aktualisieren();
    }

    public void Bewegt(Mauspunkt p)
    {
        var (x, y) = p.Meter;
        _k.OhneFang();
        var art = Reklame.Regeln.Art(_artId)!;
        if (Ziel(x, y) is not { } z)
        {
            _k.Ansicht.SchildVorschau = null;
            _k.Ui.CursorHinweis(art.AufsDach ? T("Auf ein Dach klicken") : T("An eine Außenwand klicken"), p.Bildschirm, false);
        }
        else
        {
            string? grund = Reklame.Grund(_artId, z.Raum, z.Seite);
            _k.Ansicht.SchildVorschau = Reklame.Lage(_artId, z.Raum, z.Seite) is { } l ? (l, grund is null) : null;
            _k.Ui.CursorHinweis(grund ?? T("{0}: {1}", art.Name, Mass.Euro(art.Preis)), p.Bildschirm, grund is null);
        }
        _k.Ansicht.QueueRedraw();
    }

    public void Abbrechen()
    {
        _k.Ansicht.SchildVorschau = null;
        _k.Ansicht.QueueRedraw();
    }
}
