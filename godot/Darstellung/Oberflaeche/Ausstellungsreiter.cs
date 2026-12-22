using Godot;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Ausstellung“ im Infofenster einer Vitrine oder eines Ausstellungsraums (Norman 22.12.2026): je Platz ein Feld wie beim
/// Personal. Ein leerer Platz ist ein gestricheltes Rechteck mit Plus; Klick zeigt die Funde aus dem Inventar zum Hineinlegen.
/// Klick auf einen belegten Platz nimmt den Fund zurück ins Inventar.
/// </summary>
public partial class Ausstellungsreiter : VBoxContainer
{
    private readonly Label _kopf = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly HFlowContainer _plaetze = new();
    private readonly PopupMenu _auswahl = new();
    private readonly List<int> _auswahlNr = new();
    private Fundbuero? _buero;
    private Raum? _raum;
    private int _platz;

    /// <summary>Bild zu einer Fundart.</summary>
    public Func<string, Bildausschnitt?> Bild { get; set; } = _ => null;

    public Ausstellungsreiter(float breite)
    {
        Name = T("Ausstellung");
        CustomMinimumSize = new Vector2(breite, 0);
        AddChild(_kopf);
        AddChild(_plaetze);
        AddChild(_auswahl);
        _auswahl.IdPressed += id => { if (_buero is not null && _raum is not null) _buero.Einlegen(_raum, _platz, _auswahlNr[(int)id], out _); };
    }

    /// <summary>Zeigt die Plätze des Raums; ohne Plätze (oder ohne Raum) leer.</summary>
    public void Setzen(Fundbuero? buero, Raum? raum)
    {
        _buero = buero;
        _raum = raum;
        foreach (var c in _plaetze.GetChildren())
        {
            _plaetze.RemoveChild(c);
            c.QueueFree();
        }
        if (buero is null || raum is null) return;
        var plaetze = buero.PlaetzeVon(raum);
        int frei = plaetze.Count(p => p is null);
        int ausstellbar = buero.Inventar.Count(f => buero.Art(f).Ausstellbar);
        _kopf.Text = frei == 0 ? T("Alle {0} Plätze belegt. Klick auf einen Fund legt ihn zurück ins Inventar.", plaetze.Count)
            : ausstellbar == 0 ? T("{0} von {1} Plätzen frei. Im Inventar liegt nichts zum Ausstellen – erst etwas ausgraben.", frei, plaetze.Count)
            : T("{0} von {1} Plätzen frei. Plus drücken und einen Fund aus dem Inventar hineinlegen.", frei, plaetze.Count);
        for (int i = 0; i < plaetze.Count; i++)
        {
            int platz = i;
            if (plaetze[i] is { } fund)
            {
                var art = buero.Art(fund);
                var knopf = new TextureButton
                {
                    CustomMinimumSize = new Vector2(60, 60), IgnoreTextureSize = true, StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered,
                    TextureFilter = TextureFilterEnum.Nearest, MouseDefaultCursorShape = CursorShape.PointingHand,
                    TooltipText = T("{0} (Wert {1} €) – Klick: zurück ins Inventar", art.Name, art.WertEuro),
                    TextureNormal = Bild(art.Id) is { } b ? new AtlasTexture { Atlas = b.Bild, Region = b.Bereich } : null,
                };
                knopf.Pressed += () => buero.Herausnehmen(raum, platz);
                _plaetze.AddChild(knopf);
            }
            else
            {
                var plus = new Personalreiter.LeererPlatz { Text = "+", CustomMinimumSize = new Vector2(60, 60), TooltipText = T("Einen Fund aus dem Inventar hineinlegen") };
                plus.Pressed += () => AuswahlZeigen(platz, plus);
                _plaetze.AddChild(plus);
            }
        }
    }

    private void AuswahlZeigen(int platz, Control knopf)
    {
        if (_buero is null) return;
        _platz = platz;
        _auswahl.Clear();
        _auswahlNr.Clear();
        foreach (var f in _buero.Inventar.Where(f => _buero.Art(f).Ausstellbar))
        {
            var art = _buero.Art(f);
            if (Bild(art.Id) is { } b) _auswahl.AddIconItem(new AtlasTexture { Atlas = b.Bild, Region = b.Bereich }, T("{0} ({1} €)", art.Name, art.WertEuro), _auswahlNr.Count);
            else _auswahl.AddItem(T("{0} ({1} €)", art.Name, art.WertEuro), _auswahlNr.Count);
            _auswahlNr.Add(f.Nr);
        }
        if (_auswahlNr.Count == 0) _auswahl.AddItem(T("Im Inventar liegt nichts zum Ausstellen."), -1);
        _auswahl.Position = (Vector2I)(knopf.GetGlobalRect().Position + new Vector2(0, knopf.Size.Y));
        _auswahl.Popup();
    }

    /// <summary>Für die Eingabeprobe: Mitte des ersten Platzes.</summary>
    internal Vector2? ErsterPlatzMitte => _plaetze.GetChildCount() > 0 && _plaetze.GetChild<Control>(0).IsInsideTree()
        ? _plaetze.GetChild<Control>(0).GetGlobalRect().GetCenter() : null;
}
