using Godot;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Inventar“ in der Verwaltung (Norman 22.12.2026): alle behaltenen Funde mit Bild, Wert und Ort (im Lager oder in
/// welchem Raum). Jeder lässt sich hier verkaufen. Ausstellen geht über den Reiter „Ausstellung“ der Vitrine bzw. des Raums.
/// </summary>
public partial class Inventarseite : ScrollContainer
{
    private readonly VBoxContainer _liste = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>Bild zu einer Fundart.</summary>
    public Func<string, Bildausschnitt?> Bild { get; set; } = _ => null;

    public Inventarseite()
    {
        Name = T("Inventar");
        HorizontalScrollMode = ScrollMode.Disabled;
        AddChild(_liste);
    }

    public void Fuellen(Spielwelt w)
    {
        foreach (var c in _liste.GetChildren())
        {
            _liste.RemoveChild(c);
            c.QueueFree();
        }
        var buero = w.Funde;
        var ort = new Dictionary<int, string>();
        foreach (var r in w.Raumplan.Raeume)
            foreach (var f in buero.PlaetzeVon(r))
                if (f is not null) ort[f.Nr] = T("ausgestellt: {0}", Infotexte.Raumname(w.Raumplan, r));
        _liste.AddChild(new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Text = buero.Sammlung.Count == 0
                ? T("Noch keine Funde. Beim Graben im Keller kommt ab und zu etwas zum Vorschein – behaltene Funde liegen hier.")
                : T("{0} Funde, davon {1} im Lager. Ausstellen: Vitrine oder Ausstellungsraum bauen, dort im Reiter „Ausstellung“ auf Plus drücken.",
                    buero.Sammlung.Count, buero.Inventar.Count),
        });
        foreach (var f in buero.Sammlung)
        {
            var art = buero.Art(f);
            var zeile = Zeile(10);
            zeile.AddChild(new TextureRect
            {
                CustomMinimumSize = new Vector2(48, 48), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Nearest,
                Texture = Bild(art.Id) is { } b ? new AtlasTexture { Atlas = b.Bild, Region = b.Bereich } : null,
            });
            zeile.AddChild(new Label
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center,
                Text = T("{0} · {1} € · {2}", art.Name, art.WertEuro, ort.TryGetValue(f.Nr, out var wo) ? wo : art.Ausstellbar ? T("im Lager") : T("im Lager (nur verkaufen)")),
                TooltipText = art.Text,
            });
            int nr = f.Nr;
            zeile.AddChild(Knopf(T("Verkaufen"), T("Für {0} € verkaufen", art.WertEuro), () => buero.Verkaufen(nr, out _)));
            _liste.AddChild(zeile);
        }
    }
}
