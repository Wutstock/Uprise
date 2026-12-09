using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Fenster „Raum einrichten“ (Bauplan 0.4, Abschnitt 7.3; UI-Konzept 3.3): je Raumart ein Knopf mit Preis und Ausbauzeit.
/// Was hier nicht passt, ist gesperrt und sagt im Tipp, warum. Standard-Tragwerk und Baufirma folgen in den naechsten Schritten.
/// </summary>
public partial class Raumfenster : PanelContainer
{
    private readonly VBoxContainer _liste = new();
    private readonly Label _kopf = new();
    private readonly Dictionary<string, Button> _knoepfe = new();
    private Action<string>? _gewaehlt;
    private Action? _abgebrochen;

    public Raumfenster()
    {
        Gestalten(this);
        // Oben links, damit der gezogene Rahmen sichtbar bleibt (der steht meist mittig am Gebaeude).
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        OffsetLeft = 12;
        OffsetTop = 56;
        Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 6);
        AddChild(spalte);
        _kopf.AddThemeFontSizeOverride("font_size", 18);
        spalte.AddChild(_kopf);
        spalte.AddChild(_liste);
        spalte.AddChild(Knopf(T("Abbrechen"), T("Keinen Raum bauen (Esc)"), Schliessen));
    }

    public void Anbieten(Raumplan plan, int von, int bis, int stockwerk, Action<string> gewaehlt, Action abgebrochen)
    {
        _gewaehlt = gewaehlt;
        _abgebrochen = abgebrochen;
        _kopf.Text = T("Raum einrichten: {0} m breit, Stockwerk {1}", bis - von, stockwerk);
        foreach (var k in _liste.GetChildren()) k.QueueFree();
        _knoepfe.Clear();
        foreach (var art in plan.Katalog.Alle)
        {
            var pruefung = plan.Pruefe(art.Id, von, bis, stockwerk);
            string text = T("{0} · {1} · {2} Std. Ausbau", art.Name, Mass.Euro(plan.Kosten(art.Id)), art.AusbauStunden);
            var k = Knopf(text, pruefung.Grund ?? T("Ab {0} m breit, trägt {1:0} kg je m²", art.MinBreiteM, art.NutzlastKgM2),
                () => Waehlen(art.Id));
            k.Disabled = !pruefung.Erlaubt;
            k.Alignment = HorizontalAlignment.Left;
            _knoepfe[art.Id] = k;
            _liste.AddChild(k);
        }
        Visible = true;
    }

    public void Schliessen()
    {
        if (!Visible) return;
        Visible = false;
        _abgebrochen?.Invoke();
    }

    private void Waehlen(string artId)
    {
        Visible = false;
        _gewaehlt?.Invoke(artId);
    }

    /// <summary>Fuer die Eingabeprobe.</summary>
    internal Vector2 KnopfMitte(string artId) => _knoepfe[artId].GetGlobalRect().GetCenter();

    internal bool Gesperrt(string artId) => _knoepfe[artId].Disabled;
}
