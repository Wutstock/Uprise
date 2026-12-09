using Godot;
using Uprise.Core.Statik;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Legende der Statik-Ansicht links oben, in Alltagssprache (Bauplan 0.2; UI-Konzept 6).</summary>
public partial class Legende : PanelContainer
{
    private readonly Label _text = new();

    public Legende()
    {
        Gestalten(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        OffsetTop = 56;
        OffsetLeft = 12;
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        spalte.AddChild(new Label { Text = "Statik: Wie viel Kraft braucht jedes Teil?" });
        foreach (var (farbe, text) in new[]
        {
            (BauAnsicht.Gruen, "unter 70 % – entspannt"),
            (BauAnsicht.Gelb, "70 bis 85 % – gut beschäftigt (dünner Rand)"),
            (BauAnsicht.Orange, "85 bis 100 % – am Limit (dicker Rand)"),
            (BauAnsicht.Rot, "über 100 % – überlastet (⚠, knarzt, bricht nach einer Weile)"),
        })
        {
            var zeile = new HBoxContainer();
            zeile.AddChild(new ColorRect { Color = farbe, CustomMinimumSize = new Vector2(22, 14) });
            zeile.AddChild(new Label { Text = text });
            spalte.AddChild(zeile);
        }
        _text.AddThemeFontSizeOverride("font_size", 13);
        _text.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.8f));
        spalte.AddChild(_text);
    }

    /// <summary>Nur sichtbar, wenn Statik oder Verformung an ist.</summary>
    public void Zeigen(bool statik, bool verformung, double ueberhoehung, Statikergebnis ergebnis)
    {
        Visible = statik || verformung;
        var zeilen = new List<string>();
        if (statik)
        {
            zeilen.Add("Grau = liegt auf dem Boden oder im Boden (Fundament) · Zickzack = Riss im Mauerwerk");
            zeilen.Add("Pfeile unten = Gewicht, das in den Boden geht");
            zeilen.Add($"Jede Decke trägt die Last von Gästen und Möbeln ({Statikrechnung.NutzlastDeckeKgJeM2:0} kg je m²).");
        }
        if (verformung)
            zeilen.Add($"Lila Linie = Verformung, {ueberhoehung.ToString("#,##0", Mass.Deutsch)}-fach übertrieben");
        if (!ergebnis.Berechnet) zeilen.Add("⚠ " + ergebnis.Fehler);
        else if (ergebnis.Staebe > 0)
            zeilen.Add($"Gerechnet in {ergebnis.RechenzeitMs.ToString("0.0", Mass.Deutsch)} ms ({ergebnis.Staebe} Stäbe)");
        _text.Text = string.Join("\n", zeilen);
    }
}
