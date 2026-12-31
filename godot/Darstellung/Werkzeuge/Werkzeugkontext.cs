using Uprise.Core;

namespace Uprise.Darstellung.Werkzeuge;

/// <summary>
/// Was alle Werkzeuge gemeinsam brauchen: Bauwerk, Verlauf, Ansicht, Leisten und die aktuelle Wahl (Material, Tiefe, Last).
/// Wird einmal von der Hauptszene erzeugt und jedem Werkzeug im Konstruktor gegeben (Code-Richtlinie 3.1).
/// </summary>
internal sealed class Werkzeugkontext
{
    public required Bauwerk Bauwerk { get; init; }

    /// <summary>Das ganze Spiel (Kasse, Abriss mit Erstattung, Probebohrung mit Kosten).</summary>
    public required Uprise.Core.Welt.Spielwelt Welt { get; init; }
    public required Uprise.Core.Welt.Raumplan Raeume { get; init; }
    public required Uprise.Core.Welt.Raumbau Raumbau { get; init; }
    public required Uprise.Core.Welt.Baufirma Baufirma { get; init; }
    public required Verlauf Verlauf { get; init; }
    public required Materialkatalog Katalog { get; init; }
    public required BauAnsicht Ansicht { get; init; }
    public required Oberflaeche Ui { get; init; }
    public required Kamera Kamera { get; init; }
    public required Meldungszentrale Meldungen { get; init; }

    /// <summary>Leisten und Ansicht nach einer Aenderung neu fuellen.</summary>
    public required Action Aktualisieren { get; init; }

    /// <summary>Statik-Ansicht ein- oder ausschalten (Testlast schaltet sie ein).</summary>
    public required Action<bool> StatikZeigen { get; init; }

    /// <summary>Versorgungsansicht einschalten (Kontextmenue eines Bauteils mit Leitungen).</summary>
    public Action? VersorgungZeigen { get; set; }

    /// <summary>Menü mit den stärkeren Kabeln und Rohren an dieser Stelle öffnen (Werkzeug „Aufwerten“); false = hier liegt keine Leitung.</summary>
    public Func<Mauspunkt, bool>? LeitungAufwerten { get; set; }

    /// <summary>Gewaehltes Material (Id aus dem Katalog).</summary>
    public string Material { get; set; } = "holz";

    /// <summary>Gewählte Neonfarbe (Paket Fassade, R38).</summary>
    public string Schildfarbe { get; set; } = "rot";

    /// <summary>Gewaehltes Leitungsmaterial je Medium (Stufe 0.5).</summary>
    public Dictionary<Uprise.Core.Versorgung.Medium, string> Leitungsmaterial { get; } = new()
    {
        [Uprise.Core.Versorgung.Medium.Strom] = "kupfer_duenn",
        [Uprise.Core.Versorgung.Medium.Wasser] = "verzinkt",
        [Uprise.Core.Versorgung.Medium.Waerme] = "heizrohr_eisen",
    };

    /// <summary>Gewaehlte Fundamenttiefe in Metern (1 bis 3).</summary>
    public int Tiefe { get; set; } = 1;

    /// <summary>Gewaehlte Testlast in Tonnen.</summary>
    public double LastTonnen { get; set; } = 1;

    /// <summary>Fangbereich: 12 Bildschirmpixel, unabhaengig vom Zoom.</summary>
    public double FangRadius => 12.0 / (Mass.PixelJeMeter * Kamera.Faktor);

    /// <summary>Bauteil, dessen gezeichnete Flaeche unter der Maus liegt (z. B. die untere Haelfte einer dicken Decke).</summary>
    public Bauteil? TeilImBild(Mauspunkt p)
    {
        float rand = 3 / Kamera.Faktor;
        var getroffen = Bauwerk.Bauteile.LastOrDefault(b => !b.IstWindverband && BauAnsicht.Flaeche(b).Grow(rand).HasPoint(p.Welt));
        if (getroffen is not null) return getroffen;
        // Windverband: nur auf den Streben selbst, nicht im ganzen Feld (dort liegen Räume).
        var (x, y) = p.Meter;
        double nah = BauAnsicht.StrebeDickeMeter / 2 + rand / Mass.PixelJeMeter;
        return Bauwerk.Bauteile.LastOrDefault(b => b.IstWindverband && b.AbstandZuStreben(x, y) <= nah);
    }

    /// <summary>Fang und Auflager ausblenden und neu zeichnen (Werkzeuge ohne Einrasten).</summary>
    public void OhneFang()
    {
        Ansicht.Fang = null;
        Ansicht.Auflager = null;
    }
}
