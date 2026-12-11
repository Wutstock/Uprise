using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Geld;

namespace Uprise.Darstellung;

/// <summary>
/// Einstellungen für ein neues Spiel (Norman 11.12.2026, zweiter Test T-128): erscheinen erst nach „Neues Spiel“ im
/// Hauptmenü. Schwierigkeit, Name des Hauses (🎲 würfelt neu) und Fundament-Modus; diese Wahl gilt danach für den ganzen
/// Spielstand und lässt sich nicht mehr ändern. Das Fenster meldet nur die Wahl, das Spiel startet die Hauptszene.
/// </summary>
public partial class Neuesspielfenster : Menue
{
    private readonly OptionButton _grad = new() { CustomMinimumSize = new Vector2(0, 32) };
    private readonly IReadOnlyList<Schwierigkeit> _grade;
    private readonly LineEdit _name = new();

    /// <summary>„Los geht's“ gedrückt.</summary>
    public event Action? StartenGedrueckt;

    /// <summary>„Zurück“ gedrückt (oder Esc): wieder ins Hauptmenü.</summary>
    public event Action? ZurueckGedrueckt;

    public Neuesspielfenster() : base(T("Neues Spiel"), 0.55f)
    {
        Untertitel = T("Diese Einstellungen gelten für den ganzen Spielstand.");
        (_grade, var standard) = Schwierigkeit.Katalog();
        foreach (var g in _grade) _grad.AddItem(T("Schwierigkeit: {0}", g.Name));
        _grad.Select(_grade.ToList().IndexOf(standard));
        _grad.TooltipText = T("Entspannt: 4.500 € Start, ohne Pleite. Normal: 3.000 €, Pleite nach 7 Tagen im Minus.\nAnspruchsvoll: 1.800 €, Pleite nach 4 Tagen.");
        Hinzufuegen(_grad);
        // Name des Hauses (Norman 09.12.2026, T-40): Vorschlag per Zufall, 🎲 würfelt neu.
        var namenszeile = new HBoxContainer();
        namenszeile.AddChild(new Label { Text = T("Name:") });
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.CustomMinimumSize = new Vector2(280, 0);
        _name.MaxLength = Uprise.Core.Welt.Hotelname.MaxZeichen;
        _name.PlaceholderText = T("Name deines Hauses");
        _name.TooltipText = T("So heißt dein Haus. Steht im Spiel oben links.");
        _name.TextSubmitted += _ => StartenGedrueckt?.Invoke();
        namenszeile.AddChild(_name);
        namenszeile.AddChild(UiBaukasten.Knopf("🎲", T("Neuer Namensvorschlag"), NeuerVorschlag));
        Hinzufuegen(namenszeile);
        // Fundament-Modus (Norman 11.12.2026, T-118): kein eigenes Speichern und Laden.
        Fundament = new CheckButton
        {
            Text = T("Fundament-Modus"), FocusMode = FocusModeEnum.None,
            TooltipText = T("Für Mutige: Das Spiel speichert nur selbst (alle 12 Spielstunden und beim Verlassen).\nKein eigenes Speichern, kein Laden eines alten Stands – jede Entscheidung bleibt stehen.\nGilt für diesen Spielstand und lässt sich später nicht mehr ändern."),
        };
        Hinzufuegen(Fundament);
        Starten = Eintrag(T("Los geht's"), T("Mit dem alten Holzmotel anfangen: Frühling, Tag 1"), () => StartenGedrueckt?.Invoke());
        Zurueck = Eintrag(T("Zurück"), T("Zum Hauptmenü (Esc)"), () => ZurueckGedrueckt?.Invoke());
    }

    internal Button Starten { get; }
    internal Button Zurueck { get; }

    /// <summary>Neues Spiel im Fundament-Modus starten?</summary>
    internal CheckButton Fundament { get; }

    public bool FundamentGewaehlt => Fundament.ButtonPressed;

    /// <summary>Liefert einen Namensvorschlag (aus der Spielwelt).</summary>
    public Func<string>? Vorschlag { get; set; }

    /// <summary>Eingegebener Name (leer = Vorschlag).</summary>
    public string Hotelname => _name.Text;

    internal LineEdit NamensFeld => _name;

    /// <summary>Gewählter Schwierigkeitsgrad (Zahlenpaket 12).</summary>
    public Schwierigkeit Schwierigkeit => _grade[Math.Max(0, _grad.Selected)];

    /// <summary>Öffnen: jedes Mal ein frischer Namensvorschlag, Fundament-Modus aus.</summary>
    public void Zeigen()
    {
        NeuerVorschlag();
        Fundament.ButtonPressed = false;
        Visible = true;
        _name.GrabFocus();
        _name.SelectAll();
    }

    private void NeuerVorschlag()
    {
        if (Vorschlag is not null) _name.Text = Vorschlag();
    }
}
