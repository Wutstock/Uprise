using static Uprise.Core.Texte.Sprache;
using Godot;

namespace Uprise.Darstellung;

/// <summary>
/// Eine Zeile, die sich an einen anderen Platz derselben Liste legen laesst (Norman 09.12.2026, T-46; 10.12.2026, T-86/T-87):
/// <list type="bullet">
/// <item>Ziehen mit der Maus: Die anderen Zeilen rutschen schon waehrend des Ziehens sichtbar zur Seite, so sieht man,
/// wo die Zeile einrastet.</item>
/// <item>Pfeile ▲▼ rechts: ein Platz; mit Umschalt an den Anfang bzw. ans Ende, mit Strg fuenf Plaetze.</item>
/// <item>Beim Ueberfahren eine sanfte Umrandung statt eines Zieh-Kreuzes.</item>
/// </list>
/// Beim Ablegen meldet <see cref="Abgelegt"/> (von Platz, auf Platz); ob das geht, entscheidet die Liste (Spielregeln im Kern).
/// </summary>
public partial class Ziehzeile : HBoxContainer
{
    private const double RutschSekunden = 0.12;
    private const int StrgSchritt = 5;

    /// <summary>Die Zeile, die gerade gezogen wird, und der Platz, ueber dem sie zuletzt war.</summary>
    private static Ziehzeile? _gezogen;
    private static int _ziel;
    private static ulong _letztesRutschenMs;

    /// <summary>Solange die Zeilen noch gleiten, nicht erneut umstellen – sonst springt die Zeile hin und her (T-121).</summary>
    private const ulong RuheMs = 160;

    private bool _ueber;

    /// <summary>Kennung der Liste; Ziehen geht nur innerhalb derselben Liste.</summary>
    public string Liste { get; set; } = "";
    public int Platz { get; set; }
    public string Vorschau { get; set; } = "";
    public event Action<int, int>? Abgelegt;

    public Ziehzeile()
    {
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeConstantOverride("separation", 3);
        TooltipText = T("Ziehen oder Pfeile ▲▼, um die Reihenfolge zu ändern (Umschalt = an den Anfang/ans Ende, Strg = 5 Plätze). Der Fortschritt bleibt erhalten.");
        AddChild(new Label { Text = "⠿", MouseFilter = MouseFilterEnum.Pass });
        MouseEntered += () => Hervorheben(true);
        MouseExited += () => Hervorheben(false);
    }

    private void Hervorheben(bool an)
    {
        _ueber = an;
        QueueRedraw();
    }

    /// <summary>Sanfte Umrandung beim Ueberfahren (T-86), wie bei allen klickbaren Zeilen (<see cref="UiBaukasten.Zeilenstil"/>).</summary>
    public override void _Draw()
    {
        if (!_ueber && _gezogen != this) return;
        var rand = new StyleBoxFlat { BgColor = UiBaukasten.ZeileHover, BorderColor = UiBaukasten.ZeileRand, DrawCenter = true };
        rand.SetBorderWidthAll(1);
        rand.SetCornerRadiusAll(4);
        DrawStyleBox(rand, new Rect2(Vector2.Zero, Size));
    }

    /// <summary>Pfeile ▲▼ rechts anhaengen (T-87); <paramref name="anzahl"/> = Zeilen in der Liste.</summary>
    public void PfeileAnhaengen(int anzahl)
    {
        foreach (var (text, richtung) in new[] { ("▲", -1), ("▼", +1) })
        {
            int r = richtung;
            var k = UiBaukasten.Knopf(text, r < 0 ? T("Einen Platz nach oben (Umschalt: an den Anfang, Strg: 5 Plätze)")
                : T("Einen Platz nach unten (Umschalt: ans Ende, Strg: 5 Plätze)"), () => Pfeil(r, anzahl));
            k.Flat = true;
            k.CustomMinimumSize = new Vector2(18, 0); // T-151: Pfeile eng, damit der Fortschritt Platz hat
            k.AddThemeConstantOverride("h_separation", 0);
            k.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
            k.AddThemeStyleboxOverride("hover", new StyleBoxEmpty());
            k.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
            k.AddThemeStyleboxOverride("disabled", new StyleBoxEmpty());
            k.Disabled = r < 0 ? Platz == 0 : Platz >= anzahl - 1;
            AddChild(k);
        }
    }

    private void Pfeil(int richtung, int anzahl) =>
        Pfeil(richtung, anzahl, Input.IsKeyPressed(Key.Shift), Input.IsKeyPressed(Key.Ctrl));

    /// <summary>Pfeil ▲ (−1) oder ▼ (+1); auch fuer die Eingabeprobe (ohne echte Tasten).</summary>
    internal void Pfeil(int richtung, int anzahl, bool umschalt, bool strg)
    {
        int schritt = umschalt ? anzahl : strg ? StrgSchritt : 1;
        Ablegen(Platz, Math.Clamp(Platz + richtung * schritt, 0, anzahl - 1));
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        SetDragPreview(new Label { Text = "⠿ " + Vorschau });
        _gezogen = this;
        _ziel = Platz;
        Modulate = new Color(1, 1, 1, 0.45f);
        QueueRedraw();
        return new Godot.Collections.Dictionary { { "liste", Liste }, { "platz", Platz } };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        bool passt = data.VariantType == Variant.Type.Dictionary && data.AsGodotDictionary() is var d && d.ContainsKey("liste")
            && d["liste"].AsString() == Liste;
        // Schon waehrend des Ziehens Platz machen: die gezogene Zeile rutscht an diese Stelle (T-87).
        if (passt && _gezogen is { } g && g != this && g.GetParent() == GetParent()
            && Time.GetTicksMsec() - _letztesRutschenMs >= RuheMs)
        {
            _ziel = Platz;
            _letztesRutschenMs = Time.GetTicksMsec();
            Rutschen(g, GetIndex());
        }
        return passt;
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        int von = data.AsGodotDictionary()["platz"].AsInt32();
        Ablegen(von, _gezogen is not null ? _ziel : Platz);
    }

    public override void _Notification(int what)
    {
        // Ziehen abgebrochen (neben der Liste losgelassen): alte Reihenfolge wiederherstellen.
        if (what != NotificationDragEnd || _gezogen != this) return;
        Modulate = Colors.White;
        _gezogen = null;
        QueueRedraw();
        if (!GetViewport().GuiIsDragSuccessful() && GetParent() is Node eltern)
            foreach (var z in eltern.GetChildren().OfType<Ziehzeile>().OrderBy(z => z.Platz).ToList())
                eltern.MoveChild(z, eltern.GetChildCount() - 1);
    }

    /// <summary>Gezogene Zeile an <paramref name="index"/> setzen; die anderen gleiten von ihrer alten an die neue Stelle.</summary>
    private static void Rutschen(Ziehzeile gezogen, int index)
    {
        if (gezogen.GetParent() is not Container liste || gezogen.GetIndex() == index) return;
        var vorher = liste.GetChildren().OfType<Control>().ToDictionary(c => c, c => c.Position);
        liste.MoveChild(gezogen, index);
        void Gleiten()
        {
            liste.SortChildren -= Gleiten;
            foreach (var (c, alt) in vorher)
            {
                if (!IsInstanceValid(c) || c.Position == alt) continue;
                var neu = c.Position;
                c.Position = alt;
                c.CreateTween().TweenProperty(c, "position", neu, RutschSekunden).SetEase(Tween.EaseType.Out);
            }
        }
        liste.SortChildren += Gleiten;
    }

    /// <summary>Ohne Maus (Eingabeprobe): die Zeile von Platz <paramref name="von"/> hierher legen.</summary>
    internal void Ablegen(int von) => Ablegen(von, Platz);

    private void Ablegen(int von, int nach)
    {
        if (von != nach) Abgelegt?.Invoke(von, nach);
    }
}
