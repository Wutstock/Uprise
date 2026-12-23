using System.Text.Json;
using System.Text.Json.Serialization;
using Uprise.Core.Belegschaft;
using Uprise.Core.Boden;
using Uprise.Core.Gaeste;
using Uprise.Core.Geld;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core;

/// <summary>Spielstand: Setzungen, Schäden, Trümmer, Testlasten, Bauteile (aus Spielstand.cs ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public static partial class Spielstand
{
    private sealed class SetzungenDto
    {
        public List<FundamentSetzungDto>? Fundamente { get; set; }
        public List<FussSetzungDto>? Fuesse { get; set; }

        public static SetzungenDto? Von(Bauwerk bw)
        {
            var fundamente = bw.Setzungen.Fundamente
                .Where(kv => bw.Finde(kv.Key) is { IstFundament: true })
                .OrderBy(kv => kv.Key)
                .Select(kv => new FundamentSetzungDto { Id = kv.Key, Links = kv.Value.Links, Rechts = kv.Value.Rechts })
                .ToList();
            var fuesse = bw.Setzungen.Fuesse.Select(kv => new FussSetzungDto { X = kv.Key, Meter = kv.Value }).ToList();
            return fundamente.Count == 0 && fuesse.Count == 0 ? null : new SetzungenDto { Fundamente = fundamente, Fuesse = fuesse };
        }
    }

    private sealed class FundamentSetzungDto
    {
        public int Id { get; set; }
        public double Links { get; set; }
        public double Rechts { get; set; }
    }

    private sealed class FussSetzungDto
    {
        public int X { get; set; }
        public double Meter { get; set; }
    }

    private sealed class SchadenDto
    {
        public int Id { get; set; }
        public double Anteil { get; set; }
    }

    private sealed class TruemmerDto
    {
        public int Id { get; set; }
        public double Von { get; set; }
        public double Bis { get; set; }
        public string? Material { get; set; }
        public double Tonnen { get; set; }
    }

    private sealed class TestlastDto
    {
        public int Id { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public double Tonnen { get; set; }
    }

    private sealed class BauteilDto
    {
        public int Id { get; set; }
        public BauteilArt Art { get; set; }
        public string? Material { get; set; }
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }

        /// <summary>Nur beim Fundament (seit Stufe 0.3).</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int Tiefe { get; set; }

        public static BauteilDto Von(Bauteil b) => new()
        {
            Id = b.Id,
            Art = b.Art,
            Material = b.MaterialId,
            X1 = b.Start.X,
            Y1 = b.Start.Y,
            X2 = b.Ende.X,
            Y2 = b.Ende.Y,
            Tiefe = b.TiefeMeter,
        };

        public Bauteil Teil()
        {
            var (start, ende) = Bauwerk.Ordnen(new Punkt(X1, Y1), new Punkt(X2, Y2));
            return new Bauteil(Id, Art, Material ?? "", start, ende, Tiefe);
        }
    }
}
