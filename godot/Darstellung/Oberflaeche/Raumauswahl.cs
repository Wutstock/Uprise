using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Raumarten im Baumenü, nach Gruppen (Wohnen, Betrieb, Technik; T-161). Norman 30.12.2026 (T-222): Die Räume einer Gruppe stehen
/// nicht rechts daneben, sondern eingerückt in einem dunkleren Feld direkt unter ihr, damit man sieht, wozu sie gehören.
/// Es ist immer höchstens eine Gruppe offen, zuerst die zuletzt benutzte.
/// </summary>
public partial class Raumauswahl : VBoxContainer
{
    private const int Einrueckung = 20;
    private readonly Dictionary<string, Button> _koepfe = new();
    private readonly Dictionary<string, MarginContainer> _felder = new();
    private readonly Dictionary<string, Button> _knoepfe = new();
    private readonly Dictionary<string, string> _gruppeVon = new();
    private readonly HBoxContainer _kopfzeile = Zeile(6);
    private string? _offen;

    /// <summary>Raumart angeklickt (Id aus dem Raumkatalog).</summary>
    public event Action<string>? Gewaehlt;

    public Raumauswahl()
    {
        AddThemeConstantOverride("separation", 4);
        AddChild(_kopfzeile);
    }

    public bool Leer => _knoepfe.Count == 0;
    public string Erste => _knoepfe.Keys.First();

    public void Aufbauen(Raumkatalog katalog)
    {
        var gruppe = new ButtonGroup();
        foreach (var (name, ids) in katalog.BauleisteGruppen())
        {
            var kopf = Knopf(name, T("{0}: {1}", name, string.Join(", ", ids.Select(katalog.AuswahlName))), () =>
            {
                _offen = _offen == name ? null : name;
                Auffrischen();
            });
            kopf.ToggleMode = true;
            kopf.Alignment = HorizontalAlignment.Left;
            _koepfe[name] = kopf;
            AddChild(kopf);
            var fluss = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            fluss.AddThemeConstantOverride("h_separation", 6);
            fluss.AddThemeConstantOverride("v_separation", 4);
            _felder[name] = Feld(fluss);
            AddChild(_felder[name]);
            foreach (string id in ids)
            {
                _gruppeVon[id] = name;
                fluss.AddChild(_knoepfe[id] = Raumknopf(katalog, gruppe, id));
            }
        }
        Anordnen(true);
    }

    /// <summary>Untereinander (Klappe rechts) oder Gruppen in einer Zeile mit dem Feld darunter (Leiste unten, spart Höhe).</summary>
    public void Anordnen(bool untereinander)
    {
        int platz = 1; // 0 = Kopfzeile
        foreach (var (name, kopf) in _koepfe)
        {
            kopf.GetParent()?.RemoveChild(kopf);
            if (untereinander)
            {
                AddChild(kopf);
                MoveChild(kopf, platz++);
            }
            else _kopfzeile.AddChild(kopf);
            MoveChild(_felder[name], platz++);
        }
        _kopfzeile.Visible = !untereinander;
        Auffrischen();
    }

    /// <summary>Diese Raumart ist gewählt: ihre Gruppe klappt auf.</summary>
    public void Waehlen(string id)
    {
        _offen = _gruppeVon.GetValueOrDefault(id, _offen ?? "");
        NurDiesen(_knoepfe, id);
        Auffrischen();
    }

    private void Auffrischen()
    {
        foreach (var (name, kopf) in _koepfe)
        {
            bool offen = name == _offen;
            kopf.SetPressedNoSignal(offen);
            kopf.Text = (offen ? "▾ " : "▸ ") + name;
            _felder[name].Visible = offen;
        }
    }

    /// <summary>Dunkleres, eingerücktes Feld mit kräftigem Strich links: gehört sichtbar zur Gruppe darüber.</summary>
    private static MarginContainer Feld(Control inhalt)
    {
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_left", Einrueckung);
        var stil = new StyleBoxFlat { BgColor = new Color(0.42f, 0.27f, 0.12f, 0.28f), BorderColor = new Color("8a5a2a"), BorderWidthLeft = 5 };
        stil.SetContentMarginAll(6);
        stil.ContentMarginLeft = 12;
        var feld = new PanelContainer();
        feld.AddThemeStyleboxOverride("panel", stil);
        feld.AddChild(inhalt);
        rand.AddChild(feld);
        return rand;
    }

    private Button Raumknopf(Raumkatalog katalog, ButtonGroup gruppe, string id)
    {
        var arten = katalog.Auswahl(id);
        string name = katalog.AuswahlName(id);
        double abEuro = arten.Min(a => a.AusbauEuro + a.FensterEuro);
        string tipp = id == Raumkatalog.Gaestezimmer
            ? T("{0}: erst den Rahmen ziehen, dann {1} wählen. Ausbau ab {2}.", name,
                string.Join(", ", arten.Select(a => a.Name)), Mass.Euro(abEuro))
            : T("{0}: ab {1} m breit, Ausbau {2}. Danach den Rahmen ziehen.", name, arten[0].MinBreiteM, Mass.Euro(abEuro));
        return Gruppenknopf(name, tipp, gruppe, () => Gewaehlt?.Invoke(id));
    }

    // Für die Eingabeprobe.
    internal bool Hat(string id) => _knoepfe.ContainsKey(id);
    internal bool Sichtbar(string id) => _knoepfe[id].IsVisibleInTree();
    internal Vector2 Mitte(string id) => _knoepfe[id].GetGlobalRect().GetCenter();
    internal Rect2 Kopf(string id) => _koepfe[_gruppeVon[id]].GetGlobalRect();
}
