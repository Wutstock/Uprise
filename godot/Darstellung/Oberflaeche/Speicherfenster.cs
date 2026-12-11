using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;

namespace Uprise.Darstellung;

/// <summary>
/// Speichern und Laden mit Namen (Norman 11.12.2026, T-116): Beim Speichern ein Namensfeld und die vorhandenen Stände
/// (anklicken = Namen übernehmen und überschreiben), beim Laden die Liste, der neueste oben. Merkt sich nichts selbst:
/// Dateien liefert und schreibt die <see cref="Spielstandablage"/>, das Fenster meldet nur die Wahl.
/// </summary>
public partial class Speicherfenster : Menue
{
    private readonly LineEdit _name = new() { MaxLength = Spielstandname.MaxZeichen, PlaceholderText = T("Name des Spielstands") };
    private readonly HBoxContainer _namenszeile = new();
    private readonly VBoxContainer _liste = new();
    private readonly Label _titel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private bool _speichern;

    /// <summary>Speichern unter diesem Namen (das Fenster bleibt zu, wenn es geklappt hat).</summary>
    public event Action<string>? SpeichernGewaehlt;

    /// <summary>Diesen Stand laden.</summary>
    internal event Action<Spielstandeintrag>? LadenGewaehlt;

    public Speicherfenster() : base(T("Spielstände"), 0.55f)
    {
        Hinzufuegen(_titel);
        _namenszeile.AddThemeConstantOverride("separation", 8);
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.CustomMinimumSize = new Vector2(320, 34);
        _name.TextSubmitted += _ => Bestaetigen();
        _namenszeile.AddChild(_name);
        SpeichernKnopf = UiBaukasten.Knopf(T("Speichern"), T("Unter diesem Namen speichern; gleicher Name überschreibt"), Bestaetigen);
        _namenszeile.AddChild(SpeichernKnopf);
        Hinzufuegen(_namenszeile);
        var rollen = new ScrollContainer { CustomMinimumSize = new Vector2(520, 300), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _liste.AddThemeConstantOverride("separation", 4);
        rollen.AddChild(_liste);
        Hinzufuegen(rollen);
        Zurueck = Eintrag(T("Zurück"), T("Schließen (Esc)"), () => Visible = false);
    }

    internal Button SpeichernKnopf { get; }
    internal Button Zurueck { get; }
    internal LineEdit Namensfeld => _name;

    /// <summary>Knöpfe der Liste (für die Eingabeprobe), der neueste zuerst.</summary>
    internal IReadOnlyList<Button> Eintraege => _liste.GetChildren().OfType<Button>().ToList();

    /// <summary>Zum Speichern öffnen; <paramref name="vorschlag"/> steht schon im Namensfeld.</summary>
    internal void ZumSpeichern(IReadOnlyList<Spielstandeintrag> staende, string vorschlag)
    {
        _speichern = true;
        _titel.Text = T("Speichern");
        _namenszeile.Visible = true;
        _name.Text = vorschlag;
        Fuellen(staende.Where(s => s.Art == Spielstandart.Eigener).ToList());
        Visible = true;
        _name.GrabFocus();
        _name.SelectAll();
    }

    internal void ZumLaden(IReadOnlyList<Spielstandeintrag> staende)
    {
        _speichern = false;
        _titel.Text = T("Laden");
        _namenszeile.Visible = false;
        Fuellen(staende);
        Visible = true;
    }

    private void Fuellen(IReadOnlyList<Spielstandeintrag> staende)
    {
        foreach (var c in _liste.GetChildren()) c.QueueFree();
        foreach (var c in _liste.GetChildren()) _liste.RemoveChild(c);
        if (staende.Count == 0) _liste.AddChild(new Label { Text = T("Noch keine Spielstände."), HorizontalAlignment = HorizontalAlignment.Center });
        foreach (var s in staende)
        {
            var eintrag = s;
            string symbol = s.Art switch
            {
                Spielstandart.Schnell => "⚡ ",
                Spielstandart.Automatisch => "⟳ ",
                Spielstandart.Fundament => "🧱 ",
                _ => "",
            };
            var knopf = UiBaukasten.Knopf($"{symbol}{s.Name}   ·   {s.Zeit:dd.MM.yyyy HH:mm}",
                _speichern ? T("Namen übernehmen – Speichern überschreibt diesen Stand")
                    : s.Art == Spielstandart.Fundament ? T("Spiel im Fundament-Modus weiterspielen") : T("Diesen Stand laden"),
                () => Gewaehlt(eintrag));
            knopf.Alignment = HorizontalAlignment.Left;
            UiBaukasten.Zeilenstil(knopf);
            _liste.AddChild(knopf);
        }
    }

    private void Gewaehlt(Spielstandeintrag s)
    {
        if (!_speichern)
        {
            LadenGewaehlt?.Invoke(s);
            return;
        }
        _name.Text = s.Name;
        _name.GrabFocus();
    }

    private void Bestaetigen()
    {
        if (_speichern && _name.Text.Trim().Length > 0) SpeichernGewaehlt?.Invoke(_name.Text.Trim());
    }
}
