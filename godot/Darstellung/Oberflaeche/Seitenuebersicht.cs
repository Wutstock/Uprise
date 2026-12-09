using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Hilfe;
using Uprise.Core.Welt;
using static Uprise.Darstellung.UiBaukasten;

namespace Uprise.Darstellung;

/// <summary>
/// Klapp-Übersicht am rechten Rand neben der Turmübersicht (Norman 09.12.2026, R7-1, T-44): „Wird gebaut“, „Wird geforscht“,
/// „Personal“, jeder Bereich einzeln auf- und zuklappbar, zum Start zugeklappt. Inhalt aus <see cref="Laufendes"/>.
/// </summary>
public partial class Seitenuebersicht : PanelContainer
{
    private const double Takt = 0.5;
    private readonly List<Bereich> _bereiche = new();
    private double _bisNaechstes;

    /// <summary>Die laufende Spielwelt; ohne Welt oder im Sandkasten bleibt die Übersicht verborgen.</summary>
    public Spielwelt? Welt { get; set; }

    public Seitenuebersicht()
    {
        Gestalten(this);
        ObenRechts(this, Turmuebersicht.Oben);
        OffsetRight = -(Turmuebersicht.Breite + 24);
        Visible = false;
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 2);
        AddChild(spalte);
        foreach (var (titel, inhalt) in new (string, Func<Spielwelt, IReadOnlyList<Laufzeile>>)[]
        {
            (T("Wird gebaut"), Laufendes.Bau),
            (T("Wird geforscht"), Laufendes.Forschung),
            (T("Personal"), Laufendes.Personal),
        })
        {
            var b = new Bereich(titel, inhalt);
            _bereiche.Add(b);
            spalte.AddChild(b.Kopf);
            spalte.AddChild(b.Inhalt);
        }
    }

    public override void _Process(double delta)
    {
        _bisNaechstes -= delta;
        if (_bisNaechstes > 0) return;
        _bisNaechstes = Takt;
        Auffrischen();
    }

    public void Auffrischen()
    {
        Visible = Welt is { Art: Spielart.Motel };
        if (!Visible) return;
        foreach (var b in _bereiche) b.Zeigen(Welt!);
    }

    /// <summary>Fuer die Eingabeprobe.</summary>
    internal Vector2 KopfMitte(int i) => _bereiche[i].Kopf.GetGlobalRect().GetCenter();
    internal bool Offen(int i) => _bereiche[i].Inhalt.Visible;
    internal string KopfText(int i) => _bereiche[i].Kopf.Text;
    internal int Zeilen(int i) => _bereiche[i].Inhalt.GetChildCount();

    /// <summary>Ein aufklappbarer Bereich: Kopf „▸ Wird gebaut (2)“ und darunter die Zeilen mit Fortschrittsbalken.</summary>
    private sealed class Bereich
    {
        private readonly string _titel;
        private readonly Func<Spielwelt, IReadOnlyList<Laufzeile>> _inhalt;
        private IReadOnlyList<Laufzeile> _zuletzt = Array.Empty<Laufzeile>();

        public Bereich(string titel, Func<Spielwelt, IReadOnlyList<Laufzeile>> inhalt)
        {
            _titel = titel;
            _inhalt = inhalt;
            Kopf = UiBaukasten.Knopf("", T("Klick: auf- oder zuklappen"), Umschalten);
            Kopf.Flat = true;
            Kopf.Alignment = HorizontalAlignment.Left;
            Inhalt.Visible = false;
        }

        public Button Kopf { get; }
        public VBoxContainer Inhalt { get; } = new();

        private void Umschalten()
        {
            Inhalt.Visible = !Inhalt.Visible;
            KopfSetzen();
        }

        private void KopfSetzen() => Kopf.Text = $"{(Inhalt.Visible ? "▾" : "▸")} {_titel} ({_zuletzt.Count})";

        public void Zeigen(Spielwelt w)
        {
            var neu = _inhalt(w);
            bool gleich = neu.Select(z => z.Text).SequenceEqual(_zuletzt.Select(z => z.Text));
            _zuletzt = neu;
            KopfSetzen();
            if (gleich && Inhalt.GetChildCount() > 0) return;
            foreach (var k in Inhalt.GetChildren()) k.QueueFree();
            if (neu.Count == 0) Inhalt.AddChild(Zeile(T("– nichts –"), null));
            foreach (var z in neu) Inhalt.AddChild(Zeile(z.Text, z.Anteil));
        }

        private static Control Zeile(string text, double? anteil)
        {
            var spalte = new VBoxContainer();
            var l = new Label { Text = text };
            SchriftSetzen(l, 13);
            spalte.AddChild(l);
            if (anteil is { } a)
                spalte.AddChild(new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0.01, Value = a, ShowPercentage = false, CustomMinimumSize = new Vector2(180, 6) });
            return spalte;
        }
    }
}
