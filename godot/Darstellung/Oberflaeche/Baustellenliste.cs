using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Liste der Bauauftraege der Baufirma unten links (Bauplan 0.4, Abschnitt 8): was gebaut wird, wie weit, wie lange noch,
/// mit „✕“ zum Abbrechen. Nur im Motel und nur, wenn etwas gebaut wird.
/// </summary>
public partial class Baustellenliste : PanelContainer
{
    private readonly VBoxContainer _zeilen = new();
    private readonly Dictionary<int, Label> _texte = new();
    private readonly Dictionary<int, Button> _abbrechen = new();
    private string _kennung = "";
    private readonly Label _kopf;

    public event Action<int>? Abbrechen;

    public Baustellenliste()
    {
        Gestalten(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        GrowVertical = GrowDirection.Begin;
        OffsetLeft = 12;
        OffsetBottom = -120;
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        _kopf = new Label { Text = T("Baufirma (1 Bautrupp)"), TooltipText = T("Die Baufirma baut einen Auftrag nach dem anderen.\nEin Teil trägt erst, wenn es fertig ist.") };
        var kopf = _kopf;
        kopf.MouseFilter = MouseFilterEnum.Stop;
        spalte.AddChild(kopf);
        spalte.AddChild(_zeilen);
    }

    public void Zeigen(Baufirma firma, Spielart art)
    {
        Visible = art == Spielart.Motel && firma.Auftraege.Count > 0;
        string kennung = string.Join(",", firma.Auftraege.Select(a => a.Id));
        if (kennung != _kennung) Neu(firma, kennung);
        _kopf.Text = firma.Trupps > 1 ? T("Baufirma ({0} Bautrupps)", firma.Trupps) : T("Baufirma (1 Bautrupp)");
        var inArbeit = firma.InArbeit.Select(a => a.Id).ToHashSet();
        foreach (var a in firma.Auftraege)
        {
            if (!_texte.TryGetValue(a.Id, out var text)) continue;
            text.Text = T("{0} · {1} · noch {2}", a.Titel, Mass.Prozent(a.Fortschritt), Mass.Bauzeit(a.RestStunden, 0))
                + (inArbeit.Contains(a.Id) ? "" : T(" (wartet)"));
        }
    }

    private void Neu(Baufirma firma, string kennung)
    {
        _kennung = kennung;
        foreach (var k in _zeilen.GetChildren()) k.QueueFree();
        _texte.Clear();
        _abbrechen.Clear();
        foreach (var a in firma.Auftraege)
        {
            int id = a.Id;
            var zeile = Zeile(6);
            var text = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var knopf = Knopf("✕", T("Bau abbrechen: Nicht Gebautes gibt es voll zurück, schon Gebautes zur Hälfte. Was steht, bleibt stehen."),
                () => Abbrechen?.Invoke(id));
            zeile.AddChild(text);
            zeile.AddChild(knopf);
            _zeilen.AddChild(zeile);
            _texte[id] = text;
            _abbrechen[id] = knopf;
        }
    }

    internal Vector2 AbbrechenMitte(int auftragId) => _abbrechen[auftragId].GetGlobalRect().GetCenter();
}
