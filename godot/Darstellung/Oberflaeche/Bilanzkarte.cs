using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Inhalt einer Bilanzkarte: was gut ist (links, grün), was fehlt oder kostet (rechts, rot), unten das Ergebnis.</summary>
public sealed record Bilanz(string? Kopf, IReadOnlyList<string> Plus, IReadOnlyList<string> Minus, string Ergebnis, bool ErgebnisGut,
    string? Fuss = null)
{
    /// <summary>Als Text (für Anheften, Eingabeprobe): ✔ links, ✘ rechts.</summary>
    public string Text => string.Join("\n", new[] { Kopf }.Concat(Plus.Select(p => "✔ " + p)).Concat(Minus.Select(m => "✘ " + m))
        .Append(Ergebnis).Append(Fuss).Where(t => !string.IsNullOrEmpty(t)));
}

/// <summary>
/// Bilanzkarte (T-169, Normans Test 0.8; Leitplanke L15): links grün, was der Raum bringt oder gut macht, rechts rot, was er
/// kostet oder was fehlt, dazwischen ein Strich, unten das Ergebnis. Für die Reiter „Geld“ und „Zufriedenheit“.
/// </summary>
public partial class Bilanzkarte : VBoxContainer
{
    private static Color Gut => Stilthema.Gut;
    private static Color Schlecht => Stilthema.Gefahr;
    private static Color Grau => Stilthema.TextBlass;
    private readonly float _breite;

    public Bilanzkarte(string name, float breite)
    {
        Name = name;
        _breite = breite;
        CustomMinimumSize = new Vector2(breite, 0);
        AddThemeConstantOverride("separation", 4);
    }

    public Bilanz? Inhalt { get; private set; }

    public string Text => Inhalt?.Text ?? "";

    public void Setzen(Bilanz? b)
    {
        Inhalt = b;
        foreach (var c in GetChildren())
        {
            RemoveChild(c);
            c.QueueFree();
        }
        if (b is null) return;
        if (b.Kopf is { Length: > 0 }) AddChild(Zeile(b.Kopf, null, _breite));
        var spalten = new HBoxContainer();
        spalten.AddThemeConstantOverride("separation", 8);
        spalten.AddChild(Spalte(b.Plus, Gut));
        spalten.AddChild(new VSeparator());
        spalten.AddChild(Spalte(b.Minus, Schlecht));
        AddChild(spalten);
        AddChild(new HSeparator());
        var ergebnis = Zeile(b.Ergebnis, b.ErgebnisGut ? Gut : Schlecht, _breite);
        SchriftSetzen(ergebnis, 16);
        AddChild(ergebnis);
        if (b.Fuss is { Length: > 0 }) AddChild(Zeile(b.Fuss, Grau, _breite));
    }

    private VBoxContainer Spalte(IReadOnlyList<string> zeilen, Color farbe)
    {
        var spalte = new VBoxContainer { CustomMinimumSize = new Vector2(_breite / 2 - 10, 0) };
        foreach (var z in zeilen) spalte.AddChild(Zeile(z, farbe, _breite / 2 - 10));
        if (zeilen.Count == 0) spalte.AddChild(Zeile("–", Grau, _breite / 2 - 10));
        return spalte;
    }

    private static Label Zeile(string text, Color? farbe, float breite)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(breite, 0) };
        if (farbe is { } f) l.AddThemeColorOverride("font_color", f);
        return l;
    }
}
