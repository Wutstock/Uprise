using Godot;
using Uprise.Core;
using Uprise.Core.Hilfe;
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

    /// <summary>So viele Räume bekommen je Bild ihre Anzeigen. Nach der Abrechnung eines großen Turms sind es über 60 auf
    /// einmal; verteilt auf eine Viertelsekunde ruckelt es nicht (E-01).</summary>
    private const int RaeumeJeBild = 4;

    private readonly Queue<IReadOnlyList<Raumanzeige>> _wartend = new();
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
        if (!An) return;
        foreach (var gruppe in neu.GroupBy(a => a.RaumId)) _wartend.Enqueue(gruppe.Take(3).ToList());
        for (int n = 0; n < RaeumeJeBild && _wartend.TryDequeue(out var anzeigen); n++)
        {
            if (_welt.Raumplan.Finde(anzeigen[0].RaumId) is not { } raum) continue;
            var stelle = _zuBildschirm((raum.VonM + raum.BisM) / 2.0, raum.BodenM(Raster.StockwerkMeter) + Raster.StockwerkMeter - 0.6);
            int i = 0;
            foreach (var a in anzeigen) _ui.Schwebetexte.Zeigen(a.Text, a.Gut, stelle, i++);
        }
    }

    private void Setzen(bool an)
    {
        An = an;
        if (!an) _wartend.Clear();
        var datei = new ConfigFile();
        datei.Load(Pfad); // andere Einstellungen behalten
        datei.SetValue("anzeige", "schwebend", an);
        datei.Save(Pfad);
    }
}
