using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Uhr und Tempo oben rechts, dazu „Boden zeigen“ und „Trümmer räumen“ (Bauplan 0.3, Abschnitt 2).</summary>
public partial class Uhranzeige : PanelContainer
{
    private readonly Label _uhr = new() { CustomMinimumSize = new Vector2(120, 0) };
    private readonly Dictionary<int, Button> _tempoKnoepfe = new();
    private readonly Button _bodenKnopf;

    public event Action<int>? TempoGewaehlt;
    public event Action<bool>? BodenUmgeschaltet;
    public event Action? TruemmerRaeumenGedrueckt;

    public Uhranzeige()
    {
        Gestalten(this);
        ObenRechts(this, 50);
        var zeile = Zeile(6);
        AddChild(zeile);
        zeile.AddChild(_uhr);
        var gruppe = new ButtonGroup();
        foreach (var (tempo, name, tipp) in new[]
        {
            (0, "⏸", T("Pause an/aus (Taste Q). Das Spiel startet in Pause. Bauen geht auch in der Pause.")),
            (1, "1×", T("Normale Geschwindigkeit (Taste 1): 2 Spielminuten je Sekunde")),
            (2, "2×", T("Doppelt so schnell (Taste 2)")),
            (4, "4×", T("Viermal so schnell (Taste 3). Bei einer Warnung geht es auf 1× zurück.")),
        })
        {
            int t = tempo;
            _tempoKnoepfe[t] = Gruppenknopf(name, tipp, gruppe, () => TempoGewaehlt?.Invoke(t));
            zeile.AddChild(_tempoKnoepfe[t]);
        }
        zeile.AddChild(new VSeparator());
        _bodenKnopf = Knopf(T("Boden zeigen"), T("Nur im Sandkasten: deckt alle Bodenschichten auf.\nIm Spiel sieht man den Boden nur dort, wo man eine Probebohrung gemacht hat."),
            () => BodenUmgeschaltet?.Invoke(_bodenKnopf!.ButtonPressed));
        _bodenKnopf.ToggleMode = true;
        zeile.AddChild(_bodenKnopf);
        zeile.AddChild(Knopf(T("Trümmer räumen"), T("Alle Trümmer wegräumen (in Stufe 0.3 kostenlos)"), () => TruemmerRaeumenGedrueckt?.Invoke()));
    }

    public void ZeigeSpielart(Uprise.Core.Welt.Spielart art) => _bodenKnopf.Visible = art == Uprise.Core.Welt.Spielart.Sandkasten;

    internal Vector2 TempoKnopfMitte(int tempo) => _tempoKnoepfe[tempo].GetGlobalRect().GetCenter();

    public void ZeigeUhr(string uhrzeit, int tempo)
    {
        _uhr.Text = uhrzeit;
        if (_tempoKnoepfe.TryGetValue(tempo, out var k) && !k.ButtonPressed) k.SetPressedNoSignal(true);
    }

    public void SetzeBoden(bool an) => _bodenKnopf.SetPressedNoSignal(an);
}
