using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Fund beim Graben (Paket Welt und Untergrund, Teil D; Norman R29-2): zeigt den Fund und fragt „Behalten“ (ins Inventar, Norman
/// 22.12.2026) oder „Verkaufen“.
/// Schließen ohne Antwort lässt den Fund offen; das Fenster kommt beim nächsten Fund wieder.
/// </summary>
public partial class Fundfenster : AcceptDialog
{
    private Fundbuero? _buero;
    private Fund? _fund;
    private readonly Button _verkaufen;
    private readonly TextureRect _bild = new() { CustomMinimumSize = new Vector2(96, 96), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
    private readonly Label _text = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(520, 0) };

    /// <summary>Bild zu einer Fundart (Teil H); null = ohne Bild.</summary>
    public Func<string, Bildausschnitt?> Bild { get; set; } = _ => null;

    public Fundfenster()
    {
        Title = T("Fund beim Graben");
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 16);
        zeile.AddChild(_bild);
        zeile.AddChild(_text);
        AddChild(zeile);
        OkButtonText = T("Behalten");
        _verkaufen = AddButton(T("Verkaufen"), true, "verkaufen");
        Confirmed += () => Antworten(true);
        CustomAction += aktion => { if (aktion == "verkaufen") { Antworten(false); Hide(); } };
    }

    /// <summary>Zeigt den ältesten offenen Fund, falls es einen gibt und das Fenster nicht schon offen ist.</summary>
    public void Zeigen(Fundbuero buero)
    {
        _buero = buero;
        if (Visible || buero.Offen.Count == 0) return;
        _fund = buero.Offen[0];
        var art = buero.Art(_fund);
        _verkaufen.Text = T("Verkaufen ({0} €)", art.WertEuro);
        _bild.Texture = Bild(art.Id) is { } b ? new AtlasTexture { Atlas = b.Bild, Region = b.Bereich } : null;
        _bild.Visible = _bild.Texture is not null;
        _text.Text = T("{0}\n\n{1}\n\nGefunden bei {2} m, {3}.", art.Name, art.Text, _fund.XM, Infotexte.Stockwerk(_fund.Stockwerk))
            + (art.Ausstellbar
                ? T("\n\nBehalten: Der Fund kommt ins Inventar (Verwaltung). Von dort legst du ihn in eine Vitrine oder einen Ausstellungsraum – das hebt den Ruf, Gäste in der Nähe freuen sich.")
                : T("\n\nAusstellen lässt sich das nicht. Behalten legt es ins Inventar, verkaufen kannst du es auch später."));
        ResetSize();
        PopupCentered();
    }

    private void Antworten(bool behalten)
    {
        if (_buero is null || _fund is null) return;
        _buero.Entscheiden(_fund.Nr, behalten, out _);
        _fund = null;
        // Nächsten offenen Fund gleich danach zeigen.
        Callable.From(() => Zeigen(_buero)).CallDeferred();
    }

    /// <summary>Für die Eingabeprobe.</summary>
    internal void Beantworten(bool behalten)
    {
        if (behalten) GetOkButton().EmitSignal(BaseButton.SignalName.Pressed);
        else _verkaufen.EmitSignal(BaseButton.SignalName.Pressed);
    }
}
