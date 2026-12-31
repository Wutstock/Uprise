using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Statik;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Legende der Statik-Ansicht links oben, in Alltagssprache (Bauplan 0.2; UI-Konzept 6).</summary>
public partial class Legende : PanelContainer
{
    private readonly Label _text = new();
    private readonly VBoxContainer _farben = new();
    private readonly Button _verformung;
    private readonly Button _beiSturm;

    /// <summary>Knopf „Verformung“ in der Legende (im Motel, 26.12.2026: aus der vollen Kopfleiste hierher).</summary>
    public event Action<bool>? VerformungUmgeschaltet;

    /// <summary>Knopf „Bei Sturm“: zeigt, wie stark der nächste Sturm das Haus belastet (Paket Hochbau, R45-1).</summary>
    public event Action<bool>? BeiSturmUmgeschaltet;

    public Legende()
    {
        Gestalten(this);
        // Steht oben links im Stapel der Oberflaeche (unter Tipp und Raumfenster), behaelt die eigene Breite.
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        // Der Knopf steht neben den Farben statt darunter: höher würde die Legende das obere Stockwerk verdecken.
        var oben = Zeile(6);
        spalte.AddChild(oben);
        oben.AddChild(_farben);
        // Kompakt (OF-093): Die Pixelschrift ist größer gesetzt; die Legende soll trotzdem wenig vom Bau verdecken.
        _farben.AddThemeConstantOverride("separation", 0);
        var kopf = new Label { Text = T("Statik: Wie viel Kraft braucht jedes Teil?") };
        SchriftSetzen(kopf, 14);
        _farben.AddChild(kopf);
        foreach (var (farbe, text) in new[]
        {
            (BauAnsicht.Gruen, T("unter 70 % – entspannt")),
            (BauAnsicht.Gelb, T("70 bis 85 % – gut beschäftigt (dünner Rand)")),
            (BauAnsicht.Orange, T("85 bis 100 % – am Limit (dicker Rand)")),
            (BauAnsicht.Rot, T("über 100 % – überlastet (⚠, knarzt, bricht nach einer Weile)")),
        })
        {
            var zeile = new HBoxContainer();
            zeile.AddChild(new ColorRect { Color = farbe, CustomMinimumSize = new Vector2(22, 14) });
            var l = new Label { Text = text };
            SchriftSetzen(l, 13);
            zeile.AddChild(l);
            _farben.AddChild(zeile);
        }
        SchriftSetzen(_text, 12);
        _text.AddThemeColorOverride("font_color", Stilthema.Text);
        spalte.AddChild(_text);
        _verformung = Knopf(T("Verformung (V)"),
            T("Zeichnet den Bau verbogen, so wie er unter der Last nachgibt – stark übertrieben, damit man es sieht."),
            () => VerformungUmgeschaltet?.Invoke(_verformung!.ButtonPressed));
        _verformung.ToggleMode = true;
        SchriftSetzen(_verformung, 13);
        _beiSturm = Knopf(T("Bei Sturm"),
            T("Zeigt, wie stark jedes Teil bei Sturm belastet wäre. Wind drückt nur auf den Teil des Hauses über dem 8. Stockwerk."),
            () => BeiSturmUmgeschaltet?.Invoke(_beiSturm!.ButtonPressed));
        _beiSturm.ToggleMode = true;
        SchriftSetzen(_beiSturm, 13);
        var knoepfe = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin, SizeFlagsHorizontal = SizeFlags.ShrinkEnd | SizeFlags.Expand };
        knoepfe.AddChild(_verformung);
        knoepfe.AddChild(_beiSturm);
        oben.AddChild(knoepfe);
    }

    internal bool BeiSturmSichtbar => Visible && _beiSturm.Visible;
    internal Vector2 BeiSturmMitte => _beiSturm.GetGlobalRect().GetCenter();
    internal string Text => _text.Text;

    /// <summary>Nur sichtbar, wenn Statik oder Verformung an ist.</summary>
    public void Zeigen(bool statik, bool verformung, double ueberhoehung, Statikergebnis ergebnis, bool imWind = false, bool beiSturm = false)
    {
        _beiSturm.Visible = imWind;
        _beiSturm.SetPressedNoSignal(beiSturm);
        Visible = statik || verformung;
        _verformung.SetPressedNoSignal(verformung);
        // T-125 (Norman 11.12.2026): Nur mit Verformung (ohne Statik-Ansicht) keine Farbtabelle der Belastung – die gilt
        // dann nicht und sah aus wie stehengebliebene Statik-Info.
        _farben.Visible = statik;
        var zeilen = new List<string>();
        if (statik)
        {
            zeilen.Add(T("Grau = liegt auf dem Boden oder im Boden (Fundament) · Zickzack = Riss im Mauerwerk"));
            zeilen.Add(T("Pfeile unten = Gewicht, das in den Boden geht"));
            zeilen.Add(T("Jede Decke trägt die Last von Gästen und Möbeln ({0:0} kg je m²).", Statikrechnung.NutzlastDeckeKgJeM2));
        }
        if (imWind) zeilen.Add(beiSturm ? T("Gezeigt wird die Belastung bei Sturm (Wind von links).") : T("Gezeigt wird die Belastung jetzt; „Bei Sturm“ zeigt den stärksten Wind."));
        if (verformung)
            zeilen.Add(T("Lila Linie = Verformung, {0}-fach übertrieben", ueberhoehung.ToString("#,##0", Mass.Deutsch)));
        if (!ergebnis.Berechnet) zeilen.Add("⚠ " + ergebnis.Fehler);
        else if (ergebnis.Staebe > 0)
            zeilen.Add(T("Gerechnet in {0} ms ({1} Stäbe)", ergebnis.RechenzeitMs.ToString("0.0", Mass.Deutsch), ergebnis.Staebe));
        _text.Text = string.Join("\n", zeilen);
    }
}
