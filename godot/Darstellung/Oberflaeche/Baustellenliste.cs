using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Liste der Bauauftraege der Baufirma unten links (Bauplan 0.4, Abschnitt 8): was gebaut wird, wie weit, wie lange noch,
/// mit „✕“ zum Abbrechen und Griff „⠿“ zum Umsortieren (T-46). Nur im Motel und nur, wenn etwas gebaut wird.
/// </summary>
public partial class Baustellenliste : PanelContainer
{
    private readonly VBoxContainer _zeilen = new();
    private readonly Dictionary<int, Label> _texte = new();
    private readonly Dictionary<int, ProgressBar> _balken = new();
    private readonly Dictionary<int, Button> _abbrechen = new();
    private readonly List<Ziehzeile> _ziehzeilen = new();
    private List<int> _ids = new();
    private string _kennung = "";
    private readonly Label _kopf;

    public event Action<int>? Abbrechen;
    /// <summary>Auftrag (Id) an einen neuen Platz ziehen.</summary>
    public event Action<int, int>? Verschieben;

    public Baustellenliste()
    {
        Gestalten(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        GrowVertical = GrowDirection.Begin;
        OffsetLeft = 12;
        OffsetBottom = -158;
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        _kopf = new Label { Text = T("Baufirma (1 Bautrupp)"), TooltipText = T("Die Baufirma baut einen Auftrag nach dem anderen.\nEin Teil trägt erst, wenn es fertig ist.") };
        var kopf = _kopf;
        kopf.MouseFilter = MouseFilterEnum.Stop;
        spalte.AddChild(kopf);
        spalte.AddChild(_zeilen);
    }

    /// <summary>
    /// In die Klapp-Übersicht rechts einsetzen (Norman 10.12.2026, T-68): ohne eigenen Kasten und ohne festen Platz unten
    /// links; dort steht die Liste unter „Wird gebaut“ mit ✕ und Ziehen wie bisher.
    /// </summary>
    public void Einbetten()
    {
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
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
            // T-121: Was gerade gebaut wird, steht vorn (▶), damit es nicht im „…“ verschwindet.
            text.Text = (inArbeit.Contains(a.Id) ? "▶ " : "⏸ ")
                + T("{0} · {1} · noch {2}", a.Titel, Mass.Prozent(a.Fortschritt), Mass.Bauzeit(a.RestStunden, 0));
            if (_balken.TryGetValue(a.Id, out var b)) b.Value = a.Fortschritt * 100;
            text.TooltipText = text.Text + (inArbeit.Contains(a.Id) ? T("\nWird gerade gebaut.") : T("\nWartet, bis die Aufträge darüber fertig sind."));
        }
    }

    private void Neu(Baufirma firma, string kennung)
    {
        _kennung = kennung;
        foreach (var k in _zeilen.GetChildren()) k.QueueFree();
        _texte.Clear();
        _balken.Clear();
        _abbrechen.Clear();
        _ziehzeilen.Clear();
        _ids = firma.Auftraege.Select(a => a.Id).ToList();
        foreach (var a in firma.Auftraege)
        {
            int id = a.Id;
            var zeile = new Ziehzeile { Liste = "baustellen", Platz = _ziehzeilen.Count, Vorschau = a.Titel };
            zeile.Abgelegt += (von, nach) =>
            {
                // T-121 (Norman 11.12.2026): Danach immer neu aufbauen. Lehnte die Baufirma ab, blieb die Zeile sonst
                // an der gezogenen Stelle stehen, obwohl in Wahrheit die alte Reihenfolge galt.
                _kennung = "";
                Verschieben?.Invoke(_ids[von], nach);
            };
            _ziehzeilen.Add(zeile);
            // Text kürzt sich mit „…“: Sonst wird die Zeile breiter, sobald sich Prozent oder Restzeit ändern, und das „✕“
            // rutscht unter der Maus weg (fiel in der Eingabeprobe auf, betrifft auch Spieler).
            var text = new Label
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, CustomMinimumSize = new Vector2(170, 0),
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Pass,
            };
            var knopf = Knopf("✕", T("Bau abbrechen: Nicht Gebautes gibt es voll zurück, schon Gebautes zur Hälfte. Was steht, bleibt stehen."),
                () => Abbrechen?.Invoke(id));
            zeile.AddChild(text);
            // T-151 (Normans Test 0.7b): Fortschritt als kleines Schauglas mit Zahl, immer sichtbar, auch wenn der Text gekürzt ist.
            var balken = new ProgressBar
            {
                CustomMinimumSize = new Vector2(44, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter, MaxValue = 100,
                ShowPercentage = true, MouseFilter = MouseFilterEnum.Pass,
            };
            balken.AddThemeFontSizeOverride("font_size", 10);
            zeile.AddChild(balken);
            _balken[id] = balken;
            zeile.PfeileAnhaengen(firma.Auftraege.Count); // T-87
            zeile.AddChild(knopf);
            _zeilen.AddChild(zeile);
            _texte[id] = text;
            _abbrechen[id] = knopf;
        }
    }

    /// <summary>Eingabeprobe: Zeile <paramref name="von"/> auf Platz <paramref name="nach"/> legen.</summary>
    internal void Ziehen(int von, int nach) => _ziehzeilen[nach].Ablegen(von);

    /// <summary>Eingabeprobe: Pfeil an Zeile <paramref name="zeile"/> (T-87).</summary>
    internal void Pfeil(int zeile, int richtung, bool umschalt = false) => _ziehzeilen[zeile].Pfeil(richtung, _ziehzeilen.Count, umschalt, false);

    /// <summary>Eingabeprobe: Mitte des Pfeils ▲ (−1) oder ▼ (+1) an Zeile <paramref name="zeile"/> (echter Klick, T-179).</summary>
    internal Vector2 PfeilMitte(int zeile, int richtung) => _ziehzeilen[zeile].GetChildren().OfType<Button>()
        .First(b => b.Text == (richtung < 0 ? "▲" : "▼")).GetGlobalRect().GetCenter();

    internal Vector2 AbbrechenMitte(int auftragId) => _abbrechen[auftragId].GetGlobalRect().GetCenter();
}
