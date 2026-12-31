using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Uprise.Core;

/// <summary>Ein Material mit seinen Anzeige-Werten (Zahlenpaket v0.2, 3.1 und 3.2). Leitplanke L9: Bauteile kennen nur die Material-ID.</summary>
public sealed class Material
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Farbe { get; init; }
    public required IReadOnlyDictionary<BauteilArt, double?> Preis { get; init; }
    public required IReadOnlyDictionary<BauteilArt, double?> Gewicht { get; init; }
    public double BauzeitStundenJeMeter { get; init; }
    public double AushaertenTage { get; init; }

    /// <summary>Verlust an Zustand je Spieljahr (Bauplan 0.4, Abschnitt 9: Holz 8 %, Mauerwerk 2 %, Stahl 3 %, Stahlbeton 1 %).</summary>
    public double AlterungJeJahr { get; init; }

    /// <summary>Materialunterhalt je Tag als Anteil vom Baupreis (Zahlenpaket 3.3: Holz 0,25 % … Stahlbeton 0,05 %).</summary>
    public double UnterhaltJeTag { get; init; }

    public string? Hinweis { get; init; }

    /// <summary>Elastizitaetsmodul in GPa (Designreferenz 5.8).</summary>
    public double EModulGPa { get; init; }

    /// <summary>Statische Werte je Bauteilart; null, wenn es die Kombination nicht gibt (Bauplan 0.2, Schritt 2).</summary>
    public IReadOnlyDictionary<BauteilArt, Querschnitt?> Querschnitte { get; init; } = new Dictionary<BauteilArt, Querschnitt?>();

    public Querschnitt? QuerschnittFuer(BauteilArt art) => Querschnitte.GetValueOrDefault(art);

    /// <summary>Werte als Fundament; null, wenn es aus diesem Material kein Fundament gibt (Bauplan 0.3, 4.5).</summary>
    public Fundamentwerte? Fundament { get; init; }

    /// <summary>Werte als Windverband; null, wenn es ihn aus diesem Material nicht gibt (Paket Hochbau).</summary>
    public Windverbandwerte? Windverband { get; init; }

    /// <summary>Material der Decken, wenn ein Raum mit Stützen aus diesem Material gebaut wird (starker Stahl: Decken aus Stahl).</summary>
    public string? Deckenmaterial { get; init; }

    public bool Erlaubt(BauteilArt art) => art switch
    {
        BauteilArt.Fundament => Fundament is not null,
        BauteilArt.Windverband => Windverband is not null,
        _ => Preis.TryGetValue(art, out var p) && p is not null,
    };
}

/// <summary>Preis und Bauzeit eines Fundaments je Meter Breite: Grundwert fuer 1 m Tiefe, dazu je weiterem Meter Tiefe.</summary>
public sealed record Fundamentwerte(
    double PreisJeMeter,
    double PreisJeWeitererMeterTiefe,
    double BauzeitStundenJeMeter,
    double BauzeitJeWeitererMeterTiefe);

/// <summary>Fester Preis und feste Bauzeit je Feld, Gewicht je Meter Strebe (zwei Streben je Feld).</summary>
public sealed record Windverbandwerte(double PreisJeFeld, double BauzeitStunden, double KgJeMeterStrebe);

/// <summary>
/// Statische Werte eines Bauteils aus einem Material. Flaeche und Traegheit gelten fuer die ganze Gebaeudetiefe (Decke, Wand)
/// bzw. fuer ein Teil (Stuetze, Traeger). Tragkraefte in kN bzw. kNm. Biegung 0 heisst: nur Druck (Mauerwerk, Kernregel).
/// </summary>
public sealed record Querschnitt(
    double FlaecheM2,
    double TraegheitM4,
    double DickeM,
    double DruckKN,
    double ZugKN,
    double BiegungKNm,
    double KnicklaengeM);

/// <summary>Kennzahlen eines Bauteils oder einer Summe, nur zur Anzeige.</summary>
public readonly record struct Kennzahlen(double PreisEuro, double GewichtKg, double BauzeitStunden, double AushaertenTage)
{
    public static Kennzahlen operator +(Kennzahlen a, Kennzahlen b) => new(
        a.PreisEuro + b.PreisEuro,
        a.GewichtKg + b.GewichtKg,
        a.BauzeitStunden + b.BauzeitStunden,
        Math.Max(a.AushaertenTage, b.AushaertenTage));
}

/// <summary>Liest die Materialdatei und rechnet Preis, Gewicht und Bauzeit aus.</summary>
public sealed class Materialkatalog
{
    /// <summary>Feste, unsichtbare Gebaeudetiefe (Designreferenz 3.2, OF-044).</summary>
    public const double GebaeudetiefeMeter = 6.0;

    private readonly Dictionary<string, Material> _materialien;

    public IReadOnlyList<Material> Alle { get; }

    private Materialkatalog(List<Material> liste)
    {
        Alle = liste;
        _materialien = liste.ToDictionary(m => m.Id);
    }

    public Material this[string id] => _materialien[id];

    public bool Gibt(string id) => _materialien.ContainsKey(id);

    public bool Erlaubt(BauteilArt art, string materialId) =>
        _materialien.TryGetValue(materialId, out var m) && m.Erlaubt(art);

    /// <summary>Kennzahlen eines Bauteils der Art und Laenge.</summary>
    public Kennzahlen Berechne(BauteilArt art, string materialId, double laengeMeter)
    {
        var m = this[materialId];
        double preis = (m.Preis.GetValueOrDefault(art) ?? 0) * laengeMeter;
        double gewichtWert = m.Gewicht.GetValueOrDefault(art) ?? 0;
        // Stuetze/Traeger: kg je Meter. Decke/Wand: kg je m2, ueber die ganze Tiefe.
        double gewicht = art is BauteilArt.Decke || Bauteil.IstWandArt(art)
            ? gewichtWert * laengeMeter * GebaeudetiefeMeter
            : gewichtWert * laengeMeter;
        return new Kennzahlen(preis, gewicht, m.BauzeitStundenJeMeter * laengeMeter, m.AushaertenTage);
    }

    public Kennzahlen Berechne(Bauteil b) => b.IstFundament
        ? BerechneFundament(b.MaterialId, b.LaengeMeter, b.TiefeMeter)
        : b.IstWindverband ? BerechneWindverband(b)
        : Berechne(b.Art, b.MaterialId, b.LaengeMeter);

    private Kennzahlen BerechneWindverband(Bauteil b) => this[b.MaterialId].Windverband is { } w
        ? new Kennzahlen(w.PreisJeFeld, 2 * w.KgJeMeterStrebe * b.StrebeMeter, w.BauzeitStunden, 0)
        : default;

    /// <summary>Material der Decken zu Stützen aus <paramref name="materialId"/>.</summary>
    public string DeckenmaterialZu(string materialId) =>
        _materialien.TryGetValue(materialId, out var m) && m.Deckenmaterial is { } d ? d : materialId;

    /// <summary>Fundament: Preis und Bauzeit nach Breite und Tiefe; das Gewicht zaehlt nicht extra (ersetzt Boden).</summary>
    public Kennzahlen BerechneFundament(string materialId, double breiteMeter, int tiefeMeter)
    {
        var f = this[materialId].Fundament;
        if (f is null) return default;
        int weitere = Math.Max(0, tiefeMeter - 1);
        return new Kennzahlen(
            (f.PreisJeMeter + weitere * f.PreisJeWeitererMeterTiefe) * breiteMeter,
            0,
            (f.BauzeitStundenJeMeter + weitere * f.BauzeitJeWeitererMeterTiefe) * breiteMeter,
            this[materialId].AushaertenTage);
    }

    /// <summary>Der eingebaute Katalog aus Daten/materials.json.</summary>
    public static Materialkatalog Standard() => AusJson(StandardJson());

    /// <summary>Der Inhalt der eingebauten Materialdatei.</summary>
    public static string StandardJson()
    {
        using var strom = Assembly.GetExecutingAssembly().GetManifestResourceStream("Daten/materials.json")
            ?? throw new InvalidOperationException("materials.json fehlt im Kern.");
        using var leser = new StreamReader(strom);
        return leser.ReadToEnd();
    }

    public static Materialkatalog AusJson(string json)
    {
        var datei = JsonSerializer.Deserialize<DateiDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new FormatException("Materialdatei ist leer.");
        var iw = datei.Installationswand ?? new InstallationswandDto();
        var liste = datei.Materialien.Select(d => new Material
        {
            Id = d.Id,
            Name = d.Name,
            Farbe = d.Farbe,
            Preis = d.Preis.Zuordnung(iw.PreisFaktor),
            Gewicht = d.Gewicht.Zuordnung(iw.GewichtFaktor),
            BauzeitStundenJeMeter = d.BauzeitStundenJeMeter,
            AushaertenTage = d.AushaertenTage,
            AlterungJeJahr = d.AlterungJeJahr,
            UnterhaltJeTag = d.UnterhaltJeTag,
            Hinweis = d.Hinweis,
            EModulGPa = d.Statik?.EModulGPa ?? 0,
            Querschnitte = d.Statik?.Zuordnung(iw.GewichtFaktor) ?? new Dictionary<BauteilArt, Querschnitt?>(),
            Fundament = d.Fundament,
            Windverband = d.Windverband,
            Deckenmaterial = d.Deckenmaterial,
        }).ToList();
        return new Materialkatalog(liste);
    }

    private sealed class DateiDto
    {
        public List<MaterialDto> Materialien { get; set; } = new();
        public InstallationswandDto? Installationswand { get; set; }
    }

    /// <summary>Installationswand je Material aus der Wand abgeleitet (Bauplan 0.5, 4.2).</summary>
    private sealed class InstallationswandDto
    {
        public double PreisFaktor { get; set; } = 1.6;
        public double GewichtFaktor { get; set; } = 1.5;
    }

    private sealed class MaterialDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Farbe { get; set; } = "#808080";
        public WerteDto Preis { get; set; } = new();
        public WerteDto Gewicht { get; set; } = new();
        public double BauzeitStundenJeMeter { get; set; }
        public double AushaertenTage { get; set; }
        public double AlterungJeJahr { get; set; }
        public double UnterhaltJeTag { get; set; }
        public string? Hinweis { get; set; }
        public StatikDto? Statik { get; set; }
        public Fundamentwerte? Fundament { get; set; }
        public Windverbandwerte? Windverband { get; set; }
        public string? Deckenmaterial { get; set; }
    }

    private sealed class StatikDto
    {
        public double EModulGPa { get; set; }
        public double DichteKgM3 { get; set; }
        [JsonPropertyName("stuetze")] public Querschnitt? Stuetze { get; set; }
        [JsonPropertyName("traeger")] public Querschnitt? Traeger { get; set; }
        [JsonPropertyName("decke")] public Querschnitt? Decke { get; set; }
        [JsonPropertyName("wand")] public Querschnitt? Wand { get; set; }
        [JsonPropertyName("windverband")] public Querschnitt? Windverband { get; set; }

        /// <summary>Eigene Werte (Schacht aus Stahlrahmen, Paket Hochbau); fehlen sie, zählt die Wand mit mehr Material.</summary>
        [JsonPropertyName("installationswand")] public Querschnitt? Installationswand { get; set; }

        /// <summary>Die Installationswand rechnet wie die Wand mit mehr Material (Faktor wie beim Gewicht), doppelt so dick.</summary>
        public IReadOnlyDictionary<BauteilArt, Querschnitt?> Zuordnung(double faktor) => new Dictionary<BauteilArt, Querschnitt?>
        {
            [BauteilArt.Stuetze] = Stuetze,
            [BauteilArt.Traeger] = Traeger,
            [BauteilArt.Decke] = Decke,
            [BauteilArt.Wand] = Wand,
            [BauteilArt.Windverband] = Windverband,
            [BauteilArt.Installationswand] = Installationswand ?? (Wand is null ? null : Wand with
            {
                FlaecheM2 = Wand.FlaecheM2 * faktor, TraegheitM4 = Wand.TraegheitM4 * faktor, DickeM = Wand.DickeM * 2,
                DruckKN = Wand.DruckKN * faktor, ZugKN = Wand.ZugKN * faktor, BiegungKNm = Wand.BiegungKNm * faktor,
            }),
        };
    }

    private sealed class WerteDto
    {
        [JsonPropertyName("stuetze")] public double? Stuetze { get; set; }
        [JsonPropertyName("traeger")] public double? Traeger { get; set; }
        [JsonPropertyName("decke")] public double? Decke { get; set; }
        [JsonPropertyName("wand")] public double? Wand { get; set; }
        [JsonPropertyName("installationswand")] public double? Installationswand { get; set; }

        public IReadOnlyDictionary<BauteilArt, double?> Zuordnung(double installationswandFaktor) => new Dictionary<BauteilArt, double?>
        {
            [BauteilArt.Stuetze] = Stuetze,
            [BauteilArt.Traeger] = Traeger,
            [BauteilArt.Decke] = Decke,
            [BauteilArt.Wand] = Wand,
            [BauteilArt.Installationswand] = Installationswand ?? Wand * installationswandFaktor,
        };
    }
}
