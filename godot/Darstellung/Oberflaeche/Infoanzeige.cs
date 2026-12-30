using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Kurze Meldungen hinter dem runden ℹ-Knopf oben (Norman 10.12.2026, T-94): Gäste kommen und gehen, Gäste ziehen weiter,
/// Meilensteine. Der Knopf zeigt die Zahl und blendet sich aus, wenn nichts ansteht; Klick klappt die Liste darunter auf,
/// Rechtsklick löscht alle. Jede Meldung verschwindet nach zwei Spielstunden von selbst (steht in der Pause still).
/// Ersetzt die Laufschrift links unten (T-78).
/// </summary>
public partial class Infoanzeige : PanelContainer
{
    /// <summary>So lange bleibt eine Meldung (Spielminuten).</summary>
    public const double DauerMinuten = 120;
    private const int Hoechstens = 30;

    private readonly VBoxContainer _liste = new();
    private readonly List<(Button Knopf, double Bleibt, (double X, double Y)? Ort)> _eintraege = new();
    private readonly Button _knopf;

    /// <summary>Klick auf eine Meldung mit Ort: dorthin springen (Meter).</summary>
    public event Action<double, double>? ZurStelle;

    /// <summary>Die Liste geht auf: andere Listen (⚠) schließen.</summary>
    public event Action? Geoeffnet;

    public Infoanzeige()
    {
        Gestalten(this);
        Unter(this);
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        var kopf = new Label { Text = T("Neuigkeiten · Klick = hinspringen · Rechtsklick auf den Brief = alle löschen") };
        SchriftSetzen(kopf, 13);
        kopf.AddThemeColorOverride("font_color", Stilthema.Text);
        spalte.AddChild(kopf);
        spalte.AddChild(_liste);

        _knopf = Knopf("0", T("Meldungen: Gäste, Meilensteine. Klick öffnet die Liste, Rechtsklick löscht alle."), Umschalten);
        Rund(_knopf, new Color(0.10f, 0.25f, 0.45f), Infoblau);
        Infoleiste.Schmuecken(_knopf, Infoleiste.Neuigkeiten); // eigenes Icon (Norman 25.12.2026)
        _knopf.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _knopf.GrowHorizontal = GrowDirection.End;
        _knopf.OffsetLeft = Erfolgsanzeige.AbstandMitte; // rechts neben dem ⚠ (mit Icon breiter)
        _knopf.OffsetTop = KnopfOben;
        _knopf.Visible = false;
        _knopf.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
            {
                AlleLoeschen();
                _knopf.AcceptEvent();
            }
        };
    }

    /// <summary>Dunkles Blau für gewöhnliche Neuigkeiten: Die Liste steht auf heller Seite, helle Farben wären dort nicht lesbar
    /// (Norman 30.12.2026, T-223).</summary>
    public static readonly Color Nachricht = new("1f4a7a");

    /// <summary>Helles Blau für den runden Knopf (dunkler Grund).</summary>
    public static readonly Color Infoblau = new("8cc8ff");

    /// <summary>Höhe der runden Knöpfe ⚠ und ℹ unter der Kopfleiste.</summary>
    public const float KnopfOben = 54;

    /// <summary>Der runde ℹ-Knopf; die Oberfläche hängt ihn neben das ⚠ (T-94).</summary>
    internal Button Knopf => _knopf;

    /// <summary>Darf der Knopf erscheinen (nur im Motel)?</summary>
    public bool Erlaubt { get; set; }

    /// <summary>Liste mittig unter den runden Knöpfen (T-83).</summary>
    public static void Unter(Control c)
    {
        c.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        c.GrowHorizontal = GrowDirection.Both;
        c.OffsetTop = KnopfOben + 64;
        c.CustomMinimumSize = new Vector2(420, 0);
    }

    /// <summary>Runder Knopf wie das ⚠ (T-67).</summary>
    public static void Rund(Button k, Color grund, Color rand)
    {
        var rund = new StyleBoxFlat { BgColor = grund, BorderColor = rand };
        rund.SetBorderWidthAll(3);
        rund.SetCornerRadiusAll(28);
        rund.SetContentMarginAll(10);
        foreach (var zustand in new[] { "normal", "hover", "pressed", "focus" }) k.AddThemeStyleboxOverride(zustand, rund);
        SchriftSetzen(k, 22);
        k.CustomMinimumSize = new Vector2(56, 56);
        k.AddThemeColorOverride("font_color", rand);
    }

    /// <summary>Neue Meldung oben in die Liste (dunkle Farbe, die Liste ist hell); mit Ort springt ein Klick dorthin.</summary>
    public void Melden(string text, Color farbe, double? xM = null, double? yM = null)
    {
        var k = Knopf(text, xM is null ? "" : T("Klick: hinspringen"), () =>
        {
            if (xM is { } x && yM is { } y) ZurStelle?.Invoke(x, y);
        });
        Zeilenstil(k); // T-86
        SchriftSetzen(k, 14);
        k.AddThemeColorOverride("font_color", farbe);
        _liste.AddChild(k);
        _liste.MoveChild(k, 0);
        _eintraege.Insert(0, (k, DauerMinuten, xM is { } ox && yM is { } oy ? (ox, oy) : null));
        while (_eintraege.Count > Hoechstens)
        {
            _eintraege[^1].Knopf.QueueFree();
            _eintraege.RemoveAt(_eintraege.Count - 1);
        }
        KnopfZeigen(neu: true);
    }

    /// <summary>Spielzeit läuft: alte Meldungen fallen weg (in der Pause nicht).</summary>
    public void Weiter(double spielminuten)
    {
        if (spielminuten <= 0 || _eintraege.Count == 0) return;
        bool weg = false;
        for (int i = _eintraege.Count - 1; i >= 0; i--)
        {
            var (k, rest, ort) = _eintraege[i];
            rest -= spielminuten;
            if (rest <= 0)
            {
                k.QueueFree();
                _eintraege.RemoveAt(i);
                weg = true;
            }
            else _eintraege[i] = (k, rest, ort);
        }
        if (weg) KnopfZeigen(neu: false);
    }

    public void AlleLoeschen()
    {
        foreach (var (k, _, _) in _eintraege) k.QueueFree();
        _eintraege.Clear();
        Visible = false;
        KnopfZeigen(neu: false);
    }

    public void Umschalten()
    {
        Visible = !Visible && _eintraege.Count > 0;
        if (Visible) Geoeffnet?.Invoke();
    }

    private int _gezeigt;

    private void KnopfZeigen(bool neu)
    {
        int n = _eintraege.Count;
        _knopf.Text = n.ToString();
        _knopf.Visible = Erlaubt && n > 0;
        if (n == 0) Visible = false;
        if (neu && n > _gezeigt && _knopf.IsInsideTree() && _knopf.Visible)
        {
            _knopf.PivotOffset = _knopf.Size / 2;
            var t = _knopf.CreateTween();
            t.TweenProperty(_knopf, "scale", new Vector2(1.25f, 1.25f), 0.12);
            t.TweenProperty(_knopf, "scale", Vector2.One, 0.2);
        }
        _gezeigt = n;
    }

    /// <summary>Orte der wartenden Meldungen in Metern (für die Turmübersicht).</summary>
    public IEnumerable<(double X, double Y)> Orte => _eintraege.Where(e => e.Ort is not null).Select(e => e.Ort!.Value).Distinct();

    /// <summary>Für die Eingabeprobe.</summary>
    internal int Anzahl => _eintraege.Count;
    internal Vector2 KnopfMitte => _knopf.GetGlobalRect().GetCenter();
    internal IReadOnlyList<string> Texte => _eintraege.Select(e => e.Knopf.Text).ToList();
}
