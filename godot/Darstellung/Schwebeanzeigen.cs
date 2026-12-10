using Godot;
using Uprise.Core;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Holt die Anzeigen über Räumen aus dem Kern (<see cref="Uprise.Core.Hilfe.Raumanzeigen"/>) und lässt sie aufsteigen
/// (T-74). Der Schalter „Schwebende Anzeigen“ in den Optionen schaltet sie ab; er steht in der Einstellungsdatei des
/// Spielers, nicht im Spielstand.
/// </summary>
internal sealed class Schwebeanzeigen
{
    private const string Pfad = "user://einstellungen.cfg";
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private readonly Func<double, double, Vector2> _zuBildschirm;

    public Schwebeanzeigen(Spielwelt welt, Oberflaeche ui, Func<double, double, Vector2> zuBildschirm)
    {
        _welt = welt;
        _ui = ui;
        _zuBildschirm = zuBildschirm;
        var datei = new ConfigFile();
        An = datei.Load(Pfad) != Error.Ok || (bool)datei.GetValue("anzeige", "schwebend", true);
        _ui.Optionen.SchwebendAnzeigen(An);
        _ui.Optionen.SchwebendGeaendert += Setzen;
    }

    public bool An { get; private set; }

    /// <summary>Jedes Bild: neue Anzeigen abholen (auch wenn aus, damit sich nichts staut).</summary>
    public void Auffrischen()
    {
        var neu = _welt.Raumanzeigen.Abholen();
        if (!An || neu.Count == 0) return;
        foreach (var gruppe in neu.GroupBy(a => a.RaumId))
        {
            if (_welt.Raumplan.Finde(gruppe.Key) is not { } raum) continue;
            var stelle = _zuBildschirm((raum.VonM + raum.BisM) / 2.0, raum.BodenM(Raster.StockwerkMeter) + Raster.StockwerkMeter - 0.6);
            int i = 0;
            foreach (var a in gruppe.Take(3)) _ui.Schwebetexte.Zeigen(a.Text, a.Gut, stelle, i++);
        }
    }

    private void Setzen(bool an)
    {
        An = an;
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("anzeige", "schwebend", an);
        datei.Save(Pfad);
    }
}
