using static Uprise.Core.Texte.Sprache;
using Godot;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Reiter „Grafiken“ der Verwaltung (Norman 10.12.2026, R13-1, T-92): Finanzen (Einnahmen und Ausgaben je Tag,
/// wofür das Geld weggeht), Gäste (Belegung und Zufriedenheit je Tag), Personal (Lohnkosten je Aufgabe).
/// Die Zahlen rechnet <see cref="Verlaufszahlen"/> im Kern; hier wird nur gezeichnet.
/// </summary>
public partial class Grafikseite : ScrollContainer
{
    private static readonly Color Einnahmen = UiBaukasten.Okgruen, Ausgaben = UiBaukasten.Fehlerrot;
    private readonly Label _finanzKopf = Kopf(), _ausgabenKopf = Kopf(), _gaesteKopf = Kopf(), _personalKopf = Kopf();

    internal Liniendiagramm Geld { get; } = new();
    internal Kuchendiagramm Wofuer { get; } = new();
    internal Liniendiagramm Gaeste { get; } = new();
    internal Kuchendiagramm Loehne { get; } = new();

    public Grafikseite()
    {
        Name = T("Grafiken");
        HorizontalScrollMode = ScrollMode.Disabled;
        var spalte = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        spalte.AddThemeConstantOverride("separation", 6);
        AddChild(spalte);
        foreach (var c in new Control[] { _finanzKopf, Geld, _ausgabenKopf, Wofuer, _gaesteKopf, Gaeste, _personalKopf, Loehne })
            spalte.AddChild(c);
    }

    private static Label Kopf()
    {
        var l = new Label();
        UiBaukasten.SchriftSetzen(l, 15);
        return l;
    }

    public void Fuellen(Spielwelt w)
    {
        var (von, bis) = Verlaufszahlen.Zeitraum(w.Kalender.Tag);
        string leer = T("Noch keine Daten. Die Grafik füllt sich ab Tag 2, jeden Tag um 0 Uhr.");
        string zeitraum = bis < von ? "" : T("Tag {0} bis {1}", von, bis);
        _finanzKopf.Text = T("Finanzen: Einnahmen und Ausgaben je Tag ({0})", zeitraum);
        var (rein, raus) = Verlaufszahlen.GeldJeTag(w.Kasse, von, bis);
        Geld.Setzen(von, bis, new[] { new Liniendiagramm.Linie(rein, Einnahmen), new Liniendiagramm.Linie(raus, Ausgaben) },
            Mass.Euro, leer);
        _ausgabenKopf.Text = T("Wofür das Geld weggeht ({0})", zeitraum);
        Wofuer.Setzen(Verlaufszahlen.Ausgabenanteile(w.Kasse, von, bis), Mass.Euro, T("Noch keine Ausgaben."));
        _gaesteKopf.Text = T("Gäste: Belegung in % und Zufriedenheit (0–100) je Tag ({0})", zeitraum);
        Gaeste.Setzen(von, bis, new[]
        {
            new Liniendiagramm.Linie(Verlaufszahlen.BelegungJeTag(w.Gaeste.Belegung, von, bis), Diagrammfarben.Reihen[0]),
            new Liniendiagramm.Linie(Verlaufszahlen.ZufriedenheitJeTag(w.Bewertung.Stimmen, von, bis), Diagrammfarben.Reihen[1]),
        }, v => v.ToString("0"), leer, 100);
        _personalKopf.Text = T("Personal: Lohnkosten je Tag, nach Aufgabe (Stand heute)");
        Loehne.Setzen(Verlaufszahlen.LohnJeAufgabe(w.Personal.Team, w.Personal.Regeln), Mass.Euro, T("Noch kein Personal."));
    }
}
