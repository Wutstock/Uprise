using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core;
using Uprise.Core.Oberflaeche;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Turmübersicht oben rechts (UI-Konzept 2 F, F-UI-07; Paket Minikarte Teil A, Norman R42-2 26.12.2026): Rahmen im
/// Pixel-Holz-Stil mit Kopfzeile, darin das Bild des ganzen Turms (<see cref="Turmbild"/>). Drei Größen: zugeklappt, klein, groß.
/// Wo die Leisten daneben stehen, richtet die Oberfläche nach <see cref="PlatzGeaendert"/>.
/// </summary>
public partial class Turmuebersicht : PanelContainer
{
    /// <summary>Oberkante direkt unter der Kopfleiste; <see cref="Abstand"/> zum rechten Rand und zu Nachbarn.</summary>
    public const float Oben = 58, Abstand = 8;
    private const float KleinPx = 126, GrossPx = 300, MindestHoehePx = 60, FreiUntenKlein = 600, FreiUntenGross = 170;

    private readonly Turmbild _bild = new();
    private readonly Label _titel = new() { Text = T("Turm") };
    private readonly Button _zoom, _klappen;
    private Uebersichtsgroesse _vorher = Uebersichtsgroesse.Klein;

    /// <summary>Gewünschte Stelle in Metern (Klick oder gezogener Rahmen).</summary>
    public event Action<double, double>? Springen { add => _bild.Springen += value; remove => _bild.Springen -= value; }

    /// <summary>Größe oder Sichtbarkeit hat sich geändert: Nachbarn neu stellen.</summary>
    public event Action? PlatzGeaendert;

    /// <summary>Der Spieler hat eine Größe gewählt (zum Merken).</summary>
    public event Action<Uebersichtsgroesse>? GroesseGewaehlt;

    public Turmuebersicht()
    {
        Gestalten(this, Rahmenart.Planke);
        ObenRechts(this, Oben);
        OffsetRight = -Abstand;
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 3);
        AddChild(spalte);
        var kopf = Zeile(2);
        spalte.AddChild(kopf);
        SchriftSetzen(_titel, 13);
        _titel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kopf.AddChild(_titel);
        _zoom = Kopfknopf(() => Waehlen(Groesse == Uebersichtsgroesse.Gross ? Uebersichtsgroesse.Klein : Uebersichtsgroesse.Gross));
        _klappen = Kopfknopf(() => Waehlen(Groesse == Uebersichtsgroesse.Zu ? _vorher : Uebersichtsgroesse.Zu));
        kopf.AddChild(_zoom);
        kopf.AddChild(_klappen);
        spalte.AddChild(_bild);
        Resized += () => PlatzGeaendert?.Invoke();
        VisibilityChanged += () => PlatzGeaendert?.Invoke();
        GroesseSetzen(Uebersichtsgroesse.Klein);
    }

    public Uebersichtsgroesse Groesse { get; private set; }

    internal Turmbild Bild => _bild;

    private static Button Kopfknopf(Action gedrueckt)
    {
        var k = Knopf("", "", gedrueckt);
        SchriftSetzen(k, 12);
        k.CustomMinimumSize = new Vector2(24, 20);
        return k;
    }

    private void Waehlen(Uebersichtsgroesse g)
    {
        GroesseSetzen(g);
        GroesseGewaehlt?.Invoke(g);
    }

    public void GroesseSetzen(Uebersichtsgroesse g)
    {
        if (Groesse != Uebersichtsgroesse.Zu) _vorher = Groesse;
        Groesse = g;
        bool zu = g == Uebersichtsgroesse.Zu, gross = g == Uebersichtsgroesse.Gross;
        _bild.Visible = !zu;
        _zoom.Visible = !zu;
        _zoom.Text = gross ? "−" : "+";
        _zoom.TooltipText = gross ? T("Turmübersicht kleiner") : T("Turmübersicht größer");
        _klappen.Text = zu ? "▾" : "▴";
        _klappen.TooltipText = zu ? T("Turmübersicht aufklappen") : T("Turmübersicht zuklappen");
        Anpassen();
    }

    /// <summary>Neu aufbauen nach einer Änderung am Turm.</summary>
    public void Zeigen(Bauwerk bw, Raumplan plan, IReadOnlySet<int> gewarnt)
    {
        _bild.Zeigen(bw, plan, gewarnt);
        Anpassen();
    }

    /// <summary>So hoch, wie der Turm es braucht (Breite fest), höchstens so, dass die Leisten darunter Platz haben.</summary>
    private void Anpassen()
    {
        bool gross = Groesse == Uebersichtsgroesse.Gross;
        float breite = gross ? GrossPx : KleinPx;
        float frei = IsInsideTree() ? GetViewportRect().Size.Y - Oben - (gross ? FreiUntenGross : FreiUntenKlein) : 200;
        var soll = new Vector2(breite, (float)_bild.Massstab.Bildhoehe(breite, Math.Max(MindestHoehePx, frei)));
        if (_bild.CustomMinimumSize != soll) _bild.CustomMinimumSize = soll;
        // Am rechten Rand festhalten und auf die kleinste Größe ziehen; groß steht sie links neben der Seitenleiste.
        OffsetLeft = OffsetRight = gross ? -(Seitenleiste.Breite + 2 * Abstand) : -Abstand;
        OffsetTop = OffsetBottom = Oben;
    }

    /// <summary>Name der gewählten Ansicht im Kopf, z. B. „Zustand“; bei Normal steht dort „Turm“.</summary>
    public void AnsichtSetzen(string? name) => _titel.Text = name ?? T("Turm");

    internal Vector2 ZoomMitte => _zoom.GetGlobalRect().GetCenter();
    internal Vector2 KlappenMitte => _klappen.GetGlobalRect().GetCenter();
}
