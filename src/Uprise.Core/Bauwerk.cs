namespace Uprise.Core;

/// <summary>Ergebnis einer Pruefung: erlaubt, oder mit Grund in Alltagssprache.</summary>
public readonly record struct Pruefergebnis(bool Erlaubt, string? Grund)
{
    public static readonly Pruefergebnis Ja = new(true, null);
    public static Pruefergebnis Nein(string grund) => new(false, grund);
}

/// <summary>Alle gesetzten Bauteile. Prueft Regeln des Sandkastens (Bauplan 0.1, Abschnitt 3).</summary>
public sealed class Bauwerk
{
    private readonly SortedDictionary<int, Bauteil> _bauteile = new();

    public Bauwerk(Materialkatalog katalog) => Katalog = katalog;

    public Materialkatalog Katalog { get; }

    public IEnumerable<Bauteil> Bauteile => _bauteile.Values;

    public int Anzahl => _bauteile.Count;

    /// <summary>Naechste freie ID; IDs werden nie wiederverwendet (Leitplanke L2).</summary>
    public int NaechsteId { get; private set; } = 1;

    /// <summary>Wird nach jeder Aenderung ausgeloest.</summary>
    public event Action? Geaendert;

    public Bauteil? Finde(int id) => _bauteile.GetValueOrDefault(id);

    /// <summary>Bringt Start und Ende in die feste Reihenfolge (links/unten zuerst).</summary>
    public static (Punkt Start, Punkt Ende) Ordnen(Punkt a, Punkt b) =>
        (a.X < b.X || (a.X == b.X && a.Y <= b.Y)) ? (a, b) : (b, a);

    /// <summary>Darf ein Bauteil so gesetzt werden?</summary>
    /// <param name="auflagerPruefen">Auch pruefen, ob das Teil aufliegt (beim Bauen ja; beim Laden und Rueckgaengig nein).</param>
    public Pruefergebnis Pruefe(BauteilArt art, string materialId, Punkt a, Punkt b, bool auflagerPruefen = true)
    {
        if (!Katalog.Gibt(materialId))
            return Pruefergebnis.Nein($"Unbekanntes Material „{materialId}“.");
        if (!Katalog.Erlaubt(art, materialId))
            return Pruefergebnis.Nein(Katalog[materialId].Hinweis ?? $"{Bauteil.ArtName(art)} aus {Katalog[materialId].Name} gibt es nicht.");
        if (!Raster.ImBaugelaende(a) || !Raster.ImBaugelaende(b))
            return Pruefergebnis.Nein("Außerhalb des Baugeländes.");
        bool senkrecht = Bauteil.IstSenkrechteArt(art);
        if (senkrecht && a.X != b.X)
            return Pruefergebnis.Nein($"Eine {Bauteil.ArtName(art)} steht senkrecht.");
        if (!senkrecht && a.Y != b.Y)
            return Pruefergebnis.Nein($"Ein {Bauteil.ArtName(art)} liegt waagerecht.");
        if (a == b)
            return Pruefergebnis.Nein("Zu kurz.");
        int schritt = Raster.Schritt(art);
        if (a.X % schritt != 0 || a.Y % schritt != 0 || b.X % schritt != 0 || b.Y % schritt != 0)
            return Pruefergebnis.Nein("Liegt nicht auf dem Raster.");

        var (start, ende) = Ordnen(a, b);
        var neu = new Bauteil(0, art, materialId, start, ende);
        foreach (var vorhanden in _bauteile.Values)
        {
            if (Ueberlappt(neu, vorhanden))
                return Pruefergebnis.Nein($"Überlappt mit {Bauteil.ArtName(vorhanden.Art)} Nr. {vorhanden.Id}.");
        }
        if (auflagerPruefen)
        {
            var liste = _bauteile.Values.ToList();
            var stehend = Tragpruefung.StehendeBauteile(liste);
            if (!Tragpruefung.Steht(neu, liste, stehend, out var grund))
                return Pruefergebnis.Nein("Hängt in der Luft: " + grund);
        }
        return Pruefergebnis.Ja;
    }

    /// <summary>Setzt ein neues Bauteil. Gibt null zurueck, wenn es nicht erlaubt ist.</summary>
    public Bauteil? Hinzufuegen(BauteilArt art, string materialId, Punkt a, Punkt b, out string? grund)
    {
        var pruefung = Pruefe(art, materialId, a, b);
        grund = pruefung.Grund;
        if (!pruefung.Erlaubt) return null;
        var (start, ende) = Ordnen(a, b);
        var bauteil = new Bauteil(NaechsteId++, art, materialId, start, ende);
        _bauteile.Add(bauteil.Id, bauteil);
        Geaendert?.Invoke();
        return bauteil;
    }

    /// <summary>Setzt ein Bauteil mit seiner bisherigen ID wieder ein (Rueckgaengig, Laden).</summary>
    public void Einsetzen(Bauteil bauteil)
    {
        var pruefung = Pruefe(bauteil.Art, bauteil.MaterialId, bauteil.Start, bauteil.Ende, auflagerPruefen: false);
        if (!pruefung.Erlaubt)
            throw new InvalidOperationException($"Bauteil Nr. {bauteil.Id} passt nicht: {pruefung.Grund}");
        if (_bauteile.ContainsKey(bauteil.Id))
            throw new InvalidOperationException($"Bauteil Nr. {bauteil.Id} gibt es schon.");
        _bauteile.Add(bauteil.Id, bauteil);
        NaechsteId = Math.Max(NaechsteId, bauteil.Id + 1);
        Geaendert?.Invoke();
    }

    /// <summary>Darf das Teil abgerissen werden? Nein, solange andere Teile nur darauf aufliegen (Frage F3, Vorschlag).</summary>
    public Pruefergebnis PruefeAbriss(int id)
    {
        if (!_bauteile.ContainsKey(id)) return Pruefergebnis.Nein("Dieses Bauteil gibt es nicht.");
        var getragen = Tragpruefung.GetragenVon(id, _bauteile.Values.ToList());
        if (getragen.Count == 0) return Pruefergebnis.Ja;
        string liste = string.Join(", ", getragen.Take(4).Select(b => $"{Bauteil.ArtName(b.Art)} Nr. {b.Id}"))
            + (getragen.Count > 4 ? $" und {getragen.Count - 4} weitere" : "");
        return Pruefergebnis.Nein($"Trägt noch {liste}. Erst diese abreißen.");
    }

    public bool Entfernen(int id)
    {
        if (!_bauteile.Remove(id)) return false;
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Leert das Bauwerk; die ID-Zaehlung beginnt neu (nur beim Laden).</summary>
    public void Leeren(int naechsteId = 1)
    {
        _bauteile.Clear();
        NaechsteId = naechsteId;
        Geaendert?.Invoke();
    }

    /// <summary>Summe aus Preis, Gewicht und Bauzeit aller Bauteile (nur Anzeige).</summary>
    public Kennzahlen Summe() =>
        _bauteile.Values.Aggregate(new Kennzahlen(), (s, b) => s + Katalog.Berechne(b));

    /// <summary>Das Bauteil, das dem Punkt (in Metern) am naechsten liegt, hoechstens im Abstand.</summary>
    public Bauteil? AmPunkt(double xMeter, double yMeter, double maxAbstandMeter)
    {
        Bauteil? bestes = null;
        double besterAbstand = maxAbstandMeter;
        foreach (var b in _bauteile.Values)
        {
            double abstand = Abstand(b, xMeter, yMeter);
            if (abstand <= besterAbstand)
            {
                besterAbstand = abstand;
                bestes = b;
            }
        }
        return bestes;
    }

    private static double Abstand(Bauteil b, double x, double y)
    {
        double cx = Math.Clamp(x, b.Start.XMeter, b.Ende.XMeter);
        double cy = Math.Clamp(y, b.Start.YMeter, b.Ende.YMeter);
        return Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
    }

    /// <summary>Zwei Bauteile auf derselben Linie, die sich ueber eine Strecke decken (Beruehren am Ende ist erlaubt).</summary>
    public static bool Ueberlappt(Bauteil a, Bauteil b)
    {
        if (a.IstSenkrecht != b.IstSenkrecht) return false;
        if (a.IstSenkrecht)
            return a.Start.X == b.Start.X && Math.Min(a.Ende.Y, b.Ende.Y) > Math.Max(a.Start.Y, b.Start.Y);
        return a.Start.Y == b.Start.Y && Math.Min(a.Ende.X, b.Ende.X) > Math.Max(a.Start.X, b.Start.X);
    }
}
