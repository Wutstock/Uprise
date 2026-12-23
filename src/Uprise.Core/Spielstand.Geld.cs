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

/// <summary>Spielstand: Geld, Buchungen, Berichte (aus Spielstand.cs ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public static partial class Spielstand
{
    /// <summary>Geld im Motelspiel (seit Teil D der Stufe 0.4).</summary>
    private sealed class GeldDto
    {
        public string Grad { get; set; } = "normal";
        /// <summary>Name des Hauses (T-40); fehlt in aelteren Staenden.</summary>
        public string? Hotelname { get; set; }
        /// <summary>Fundament-Modus (T-118); fehlt in aelteren Staenden.</summary>
        public bool Fundament { get; set; }
        public double Kontostand { get; set; }
        public double Schuld { get; set; }
        public int TageImMinus { get; set; }
        public bool Pleite { get; set; }
        public bool OhnePleite { get; set; }
        public List<BuchungDto>? Buchungen { get; set; }
        public int Bautrupps { get; set; } = 1;
        public List<BerichtDto>? Berichte { get; set; }

        public static GeldDto Von(Spielwelt w) => new()
        {
            Grad = w.Schwierigkeit.Id,
            Hotelname = w.Hotelname,
            Fundament = w.FundamentModus,
            Bautrupps = w.Baufirma.Trupps,
            Kontostand = w.Kasse.Kontostand,
            Schuld = w.Kredit.Schuld,
            TageImMinus = w.Pleite.TageImMinus,
            Pleite = w.Pleite.Pleite,
            OhnePleite = w.Pleite.OhnePleite,
            Buchungen = w.Kasse.Buchungen.Select(b => new BuchungDto { Tag = b.Tag, Gruppe = b.Gruppe, Text = b.Text, Betrag = b.Betrag, Raum = b.RaumId }).ToList(),
            Berichte = w.Berichte.Archiv.Count > 0
                ? w.Berichte.Archiv.Select(b => new BerichtDto
                {
                    Jahr = b.Jahr, Jahreszeit = b.Jahreszeit, Von = b.VonTag, Bis = b.BisTag,
                    Summen = b.Summen.ToDictionary(s => s.Key, s => s.Value), Kontostand = b.Kontostand, Schuld = b.Schuld,
                    Belegung = b.Belegung, Bewertung = b.Bewertung,
                }).ToList()
                : null,
        };
    }

    private sealed class BuchungDto
    {
        public int Tag { get; set; }
        public Buchungsgruppe Gruppe { get; set; }
        public string? Text { get; set; }
        public double Betrag { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Raum { get; set; }
    }

    private sealed class BerichtDto
    {
        public int Jahr { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Jahreszeit? Jahreszeit { get; set; }

        public int Von { get; set; }
        public int Bis { get; set; }
        public Dictionary<Buchungsgruppe, double>? Summen { get; set; }
        public double Kontostand { get; set; }
        public double Schuld { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Belegung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Bewertung { get; set; }
    }
}
