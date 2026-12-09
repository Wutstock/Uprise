using static Uprise.Core.Texte.Sprache;
using Godot;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>Tipp-Kaertchen oben links (UI-Konzept 12): wer spricht, der Tipp, „Verstanden“ und „Tipps aus“. Entscheidet nichts.</summary>
public partial class Tippkarte : PanelContainer
{
    private readonly Label _sprecher = new();
    private readonly Label _text = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(420, 0) };
    private readonly Button _verstanden;
    private readonly Button _aus;

    public event Action? Verstanden;
    public event Action? Abschalten;

    public Tippkarte()
    {
        Gestalten(this);
        // Ganz oben im Stapel links oben (ueber Raumfenster und Legende), behaelt die eigene Breite.
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Visible = false;
        var spalte = new VBoxContainer();
        AddChild(spalte);
        _sprecher.AddThemeColorOverride("font_color", Warngelb);
        spalte.AddChild(_sprecher);
        spalte.AddChild(_text);
        var zeile = Zeile(8);
        _verstanden = Knopf(T("Verstanden"), T("Tipp schließen"), () => Verstanden?.Invoke());
        _aus = Knopf(T("Tipps aus"), T("Keine Tipps mehr. Im Pause-Menü (Esc) wieder einschaltbar."), () => Abschalten?.Invoke());
        zeile.AddChild(_verstanden);
        zeile.AddChild(_aus);
        spalte.AddChild(zeile);
    }

    public void Zeigen(string sprecher, string text)
    {
        _sprecher.Text = T("💡 {0}", sprecher);
        _text.Text = text;
        Size = Vector2.Zero;
        Visible = true;
    }

    internal string Text => _text.Text;
    internal Vector2 VerstandenMitte => _verstanden.GetGlobalRect().GetCenter();
    internal Vector2 AusMitte => _aus.GetGlobalRect().GetCenter();
}
