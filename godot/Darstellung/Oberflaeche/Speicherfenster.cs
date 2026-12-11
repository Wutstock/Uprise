using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Einstellungen;

namespace Uprise.Darstellung;

/// <summary>
/// Speichern und Laden mit Namen (Norman 11.12.2026, T-116; zweiter Test T-129–T-131): Die Stände stehen je Spiel in
/// einer eigenen Gruppe zum Auf- und Zuklappen (Name des Hauses, Anzahl), darin eigene Stände, Schnellspeicher und die
/// drei Autosaves mit Datum und Uhrzeit. Gibt es den Namen beim Speichern schon, fragt das Fenster vor dem Überschreiben.
/// Merkt sich nichts selbst: Dateien liefert und schreibt die <see cref="Spielstandablage"/>, das Fenster meldet nur die Wahl.
/// </summary>
public partial class Speicherfenster : Menue
{
    private readonly LineEdit _name = new() { MaxLength = Spielstandname.MaxZeichen, PlaceholderText = T("Name des Spielstands") };
    private readonly HBoxContainer _namenszeile = new();
    private readonly HBoxContainer _rueckfrage = new() { Visible = false };
    private readonly Label _frage = new();
    private readonly VBoxContainer _liste = new();
    private readonly Label _titel = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly List<Button> _eintraege = new();
    private readonly HashSet<string> _offen = new();
    private IReadOnlyList<Spielstandeintrag> _staende = Array.Empty<Spielstandeintrag>();
    private string _aktuelleGruppe = "";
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
        _name.TextChanged += _ => _rueckfrage.Visible = false;
        _namenszeile.AddChild(_name);
        SpeichernKnopf = UiBaukasten.Knopf(T("Speichern"), T("Unter diesem Namen speichern"), Bestaetigen);
        _namenszeile.AddChild(SpeichernKnopf);
        Hinzufuegen(_namenszeile);

        // T-129: Rückfrage vor dem Überschreiben, direkt unter dem Namensfeld.
        _rueckfrage.AddThemeConstantOverride("separation", 8);
        _frage.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _frage.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _frage.AddThemeColorOverride("font_color", new Color(1f, 0.8f, 0.4f));
        _rueckfrage.AddChild(_frage);
        UeberschreibenKnopf = UiBaukasten.Knopf(T("Überschreiben"), T("Der alte Stand mit diesem Namen geht verloren"), Ueberschreiben);
        _rueckfrage.AddChild(UeberschreibenKnopf);
        _rueckfrage.AddChild(UiBaukasten.Knopf(T("Abbrechen"), T("Nicht speichern, anderen Namen wählen"), () =>
        {
            _rueckfrage.Visible = false;
            _name.GrabFocus();
        }));
        Hinzufuegen(_rueckfrage);

        var rollen = new ScrollContainer { CustomMinimumSize = new Vector2(560, 340), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _liste.AddThemeConstantOverride("separation", 4);
        rollen.AddChild(_liste);
        Hinzufuegen(rollen);
        Zurueck = Eintrag(T("Zurück"), T("Schließen (Esc)"), () => Visible = false);
    }

    internal Button SpeichernKnopf { get; }
    internal Button UeberschreibenKnopf { get; }
    internal Button Zurueck { get; }
    internal LineEdit Namensfeld => _name;

    /// <summary>Steht die Rückfrage „Überschreiben?“ gerade da (T-129)?</summary>
    internal bool RueckfrageOffen => _rueckfrage.Visible;

    /// <summary>Knöpfe der aufgeklappten Stände (für die Eingabeprobe), je Gruppe der neueste zuerst.</summary>
    internal IReadOnlyList<Button> Eintraege => _eintraege.Where(GodotObject.IsInstanceValid).ToList();

    /// <summary>Zum Speichern öffnen; <paramref name="vorschlag"/> steht schon im Namensfeld.</summary>
    internal void ZumSpeichern(IReadOnlyList<Spielstandeintrag> staende, string vorschlag, string aktuelleGruppe)
    {
        _speichern = true;
        _titel.Text = T("Speichern");
        _namenszeile.Visible = true;
        _rueckfrage.Visible = false;
        _name.Text = vorschlag;
        Oeffnen(staende, aktuelleGruppe);
        _name.GrabFocus();
        _name.SelectAll();
    }

    internal void ZumLaden(IReadOnlyList<Spielstandeintrag> staende, string aktuelleGruppe)
    {
        _speichern = false;
        _titel.Text = T("Laden");
        _namenszeile.Visible = false;
        _rueckfrage.Visible = false;
        Oeffnen(staende, aktuelleGruppe);
    }

    /// <summary>Aufgeklappt sind das laufende Spiel und das mit dem neuesten Stand; der Rest ist zu (T-131).</summary>
    private void Oeffnen(IReadOnlyList<Spielstandeintrag> staende, string aktuelleGruppe)
    {
        _staende = staende;
        _aktuelleGruppe = aktuelleGruppe;
        _offen.Clear();
        _offen.Add(aktuelleGruppe);
        if (staende.Count > 0) _offen.Add(staende[0].Gruppe);
        Fuellen();
        Visible = true;
    }

    private void Fuellen()
    {
        foreach (var c in _liste.GetChildren())
        {
            _liste.RemoveChild(c);
            c.QueueFree();
        }
        _eintraege.Clear();
        if (_staende.Count == 0)
        {
            _liste.AddChild(new Label { Text = T("Noch keine Spielstände."), HorizontalAlignment = HorizontalAlignment.Center });
            return;
        }
        // Gruppen nach ihrem neuesten Stand; das laufende Spiel zuerst.
        var gruppen = _staende.GroupBy(s => s.Gruppe)
            .OrderByDescending(g => g.Key == _aktuelleGruppe)
            .ThenByDescending(g => g.Max(s => s.Zeit));
        foreach (var g in gruppen) Gruppe(g.Key, g.ToList());
    }

    private void Gruppe(string gruppe, List<Spielstandeintrag> staende)
    {
        bool offen = _offen.Contains(gruppe);
        string spiel = staende[0].Spiel + (gruppe == _aktuelleGruppe ? "  " + T("(laufendes Spiel)") : "");
        var kopf = UiBaukasten.Knopf($"{(offen ? "▼" : "▶")}  {spiel}   ({staende.Count})",
            offen ? T("Zuklappen") : T("Aufklappen"), () =>
            {
                if (!_offen.Remove(gruppe)) _offen.Add(gruppe);
                Fuellen();
            });
        kopf.Alignment = HorizontalAlignment.Left;
        UiBaukasten.SchriftSetzen(kopf, 17);
        _liste.AddChild(kopf);
        if (!offen) return;
        foreach (var s in staende.OrderBy(s => s.Art == Spielstandart.Eigener ? 1 : 0).ThenByDescending(s => s.Zeit))
            _liste.AddChild(Zeile(s, gruppe));
    }

    private Button Zeile(Spielstandeintrag s, string gruppe)
    {
        string symbol = s.Art switch
        {
            Spielstandart.Schnell => "⚡ ",
            Spielstandart.Automatisch => "⟳ ",
            Spielstandart.Fundament => "🧱 ",
            _ => "",
        };
        bool waehlbar = !_speichern || s.Art == Spielstandart.Eigener && gruppe == _aktuelleGruppe;
        string tipp = !_speichern
            ? s.Art == Spielstandart.Fundament ? T("Spiel im Fundament-Modus weiterspielen") : T("Diesen Stand laden")
            : waehlbar ? T("Namen übernehmen – Speichern fragt dann, ob er überschrieben wird")
                : T("Gespeichert wird immer im laufenden Spiel");
        var knopf = UiBaukasten.Knopf($"{symbol}{s.Name}   ·   {s.Zeit:dd.MM.yyyy HH:mm}", tipp, () => Gewaehlt(s));
        knopf.Alignment = HorizontalAlignment.Left;
        knopf.Disabled = !waehlbar;
        UiBaukasten.Zeilenstil(knopf);
        var rand = knopf.GetThemeStylebox("normal").Duplicate() as StyleBox;
        if (rand is not null)
        {
            rand.ContentMarginLeft += 24; // eingerückt unter der Gruppe
            knopf.AddThemeStyleboxOverride("normal", rand);
        }
        _eintraege.Add(knopf);
        return knopf;
    }

    private void Gewaehlt(Spielstandeintrag s)
    {
        if (!_speichern)
        {
            LadenGewaehlt?.Invoke(s);
            return;
        }
        _name.Text = s.Name;
        _rueckfrage.Visible = false;
        _name.GrabFocus();
    }

    private void Bestaetigen()
    {
        string name = _name.Text.Trim();
        if (!_speichern || name.Length == 0) return;
        string datei = Spielstandname.Dateiname(name);
        bool gibt = _staende.Any(s => s.Gruppe == _aktuelleGruppe && s.Art == Spielstandart.Eigener
            && Spielstandname.Dateiname(s.Name) == datei);
        if (gibt && !_rueckfrage.Visible)
        {
            _frage.Text = T("„{0}“ gibt es schon. Überschreiben?", Spielstandname.Lesen(datei).Name);
            _rueckfrage.Visible = true;
            UeberschreibenKnopf.GrabFocus();
            return;
        }
        Ueberschreiben();
    }

    private void Ueberschreiben()
    {
        _rueckfrage.Visible = false;
        string name = _name.Text.Trim();
        if (name.Length > 0) SpeichernGewaehlt?.Invoke(name);
    }
}
