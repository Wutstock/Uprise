using Godot;
using Uprise.Core.Hilfe;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Verbindet den <see cref="Tippgeber"/> mit dem Tipp-Kaertchen (UI-Konzept 12): schaut jede Sekunde, ob ein neuer Tipp passt,
/// merkt sich Gesehenes und „Tipps aus“ fuer den Spieler in einer eigenen Datei (nicht im Spielstand, Annahme H-A7).
/// </summary>
internal sealed class Tippsteuerung
{
    private const double Takt = 1.0;
    private readonly Tippgeber _tipps = Tippgeber.Standard();
    private readonly Spielwelt _welt;
    private readonly Oberflaeche _ui;
    private double _bisZumNaechsten;
    private string? _offen;

    public Tippsteuerung(Spielwelt welt, Oberflaeche ui)
    {
        _welt = welt;
        _ui = ui;
        ui.Tipp.Verstanden += Schliessen;
        ui.Tipp.Abschalten += () =>
        {
            Schliessen();
            SetzeAn(false);
        };
        ui.Pausemenue.TippsGedrueckt += () => SetzeAn(_tipps.Aus);
        Laden();
    }

    /// <summary>Wo Gesehenes und „aus“ stehen; die Pruefhilfen nehmen eine eigene Datei.</summary>
    public string Pfad
    {
        get => _pfad;
        set
        {
            _pfad = value;
            Laden();
        }
    }

    private string _pfad = "user://tipps.cfg";

    public bool An => !_tipps.Aus;

    public void SetzeAn(bool an)
    {
        _tipps.Aus = !an;
        if (!an) _ui.Tipp.Visible = false;
        _ui.Pausemenue.TippsAnzeigen(an);
        Speichern();
    }

    /// <summary>Alles wieder ungesehen (fuer die Pruefhilfen).</summary>
    public void Vergessen()
    {
        _tipps.Vergessen();
        Speichern();
    }

    public void Weiter(double delta, bool gesperrt)
    {
        _bisZumNaechsten -= delta;
        if (_bisZumNaechsten > 0) return;
        _bisZumNaechsten = Takt;
        if (gesperrt || _ui.Tipp.Visible) return;
        if (_tipps.Naechster(_welt) is not { } tipp) return;
        _offen = tipp.Id;
        _ui.Tipp.Zeigen(_tipps.Sprecher, tipp.Text);
    }

    /// <summary>Gleich beim naechsten Bild pruefen (fuer die Pruefhilfen).</summary>
    internal void Jetzt() => _bisZumNaechsten = 0;

    private void Schliessen()
    {
        _ui.Tipp.Visible = false;
        if (_offen is { } id) _tipps.Merken(id);
        _offen = null;
        Speichern();
    }

    private void Laden()
    {
        _tipps.Vergessen();
        var datei = new ConfigFile();
        if (datei.Load(_pfad) == Error.Ok)
        {
            _tipps.Aus = (bool)datei.GetValue("tipps", "aus", false);
            foreach (var id in (string[])datei.GetValue("tipps", "gesehen", System.Array.Empty<string>())) _tipps.Merken(id);
        }
        else _tipps.Aus = false;
        _ui.Pausemenue.TippsAnzeigen(!_tipps.Aus);
    }

    private void Speichern()
    {
        var datei = new ConfigFile();
        datei.SetValue("tipps", "aus", _tipps.Aus);
        datei.SetValue("tipps", "gesehen", _tipps.Gesehen.ToArray());
        datei.Save(_pfad);
    }
}
