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

/// <summary>Spielstand: Funde und Boden (aus Spielstand.cs ausgelagert, Code-Prüfung 0.9 D-04).</summary>
public static partial class Spielstand
{
    /// <summary>Paket Fassade (Norman R38): Schilder am Haus. Fehlt in älteren Ständen und ohne Schilder.</summary>
    private sealed class SchildDto
    {
        public int Id { get; set; }
        public string? Art { get; set; }
        public int Raum { get; set; }
        public string? Seite { get; set; }
        public string? Farbe { get; set; }
        public double Zustand { get; set; } = 1;

        public static List<SchildDto>? Von(Reklame r) => r.Schilder.Count == 0 ? null : r.Schilder.Select(s => new SchildDto
        {
            Id = s.Id, Art = s.ArtId, Raum = s.RaumId, Seite = s.Seite.ToString(), Farbe = s.Farbe, Zustand = Math.Round(s.Zustand, 4),
        }).ToList();

        public static void Laden(List<SchildDto>? liste, Reklame r) => r.Setzen((liste ?? new()).Where(d => d.Art is not null)
            .Select(d => new Schild(d.Id, d.Art!, d.Raum, Enum.TryParse<Schildseite>(d.Seite, out var s) ? s : Schildseite.Links,
                d.Farbe ?? r.Regeln.Farben[0], d.Zustand)));
    }

    /// <summary>Karte der Umgebung (Norman R43): nur, was entdeckt ist; die Landschaft selbst folgt aus der Startzahl.</summary>
    private sealed class UmgebungDto
    {
        public int Gaestenaechte { get; set; }
        public List<double[]> Ziele { get; set; } = new();
        /// <summary>Laufender Ausflug: x, y (Kilometer) und Tag der Rückkehr.</summary>
        public double[]? Ausflug { get; set; }
        public List<int> Entdeckt { get; set; } = new();
        public List<int> Angebunden { get; set; } = new();
        public Umgebung.Nachbarstand? Nachbarland { get; set; }

        public static UmgebungDto Von(Spielwelt w)
        {
            var s = w.Umgebung.Stand;
            return new()
            {
                Gaestenaechte = s.Gaestenaechte, Entdeckt = s.Entdeckt.ToList(), Angebunden = w.Ortsanbindung.Nummern.ToList(),
                Nachbarland = w.Nachbarland.Stand,
                Ziele = s.Ziele.Select(z => new[] { z.XKm, z.YKm }).ToList(),
                Ausflug = s.Ausflug is { } a ? new[] { a.XKm, a.YKm, a.RueckkehrTag } : null,
            };
        }

        public static void Laden(UmgebungDto? dto, Spielwelt w)
        {
            w.Umgebung.Laden(dto is null ? null : new Umgebung.Erkundungsstand(
                dto.Gaestenaechte, dto.Ziele.Where(z => z.Length == 2).Select(z => (z[0], z[1])).ToList(),
                dto.Ausflug is { Length: 3 } a ? new Umgebung.Ausflug(a[0], a[1], (int)a[2]) : null, dto.Entdeckt));
            w.Ortsanbindung.Setzen(dto?.Angebunden ?? new());
            w.Nachbarland.Laden(dto?.Nachbarland);
        }
    }

    /// <summary>Spezialisierung (Norman R35): Profil, Stufe, Tage unter der Haltegrenze und die Nächte der letzten Tage. Fehlt in älteren Ständen.</summary>
    private sealed class ProfilDto
    {
        public string? Profil { get; set; }
        public int Stufe { get; set; }
        public int TageUnter { get; set; }
        public List<ProfiltagDto> Tage { get; set; } = new();

        public static ProfilDto? Von(Spezialisierung.Profilwaechter p) => p.Tage.Count == 0 && p.Profil is null ? null : new()
        {
            Profil = p.Profil?.Id,
            Stufe = p.Stufe,
            TageUnter = p.TageUnter,
            Tage = p.Tage.Select(t => new ProfiltagDto { Tag = t.Tag, Naechte = new Dictionary<string, int>(t.Naechte) }).ToList(),
        };

        public static void Laden(ProfilDto? dto, Spezialisierung.Profilwaechter p) => p.Laden(dto is null ? null
            : new Spezialisierung.Profilstand(dto.Profil, dto.Stufe, dto.TageUnter,
                dto.Tage.Select(t => new Spezialisierung.Profiltag(t.Tag, t.Naechte ?? new())).ToList()));
    }

    private sealed class ProfiltagDto
    {
        public int Tag { get; set; }
        public Dictionary<string, int>? Naechte { get; set; }
    }

    /// <summary>Funde beim Graben (Paket Welt und Untergrund, Teil D): gegrabene Stellen „x:geschoss“, offene und ausgestellte Funde.</summary>
    private sealed class FundeDto
    {
        public List<string>? Gegraben { get; set; }
        public List<FundDto>? Offen { get; set; }
        public List<FundDto>? Sammlung { get; set; }
        public int NaechsteNr { get; set; } = 1;

        /// <summary>Ausgestellt (Norman 22.12.2026): „raum:platz:fund“.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Plaetze { get; set; }

        /// <summary>Blindgänger: Stunden, die die Baustelle noch ruht.</summary>
        public double Ruht { get; set; }

        /// <summary>Schwarzmarkt aufgeflogen: Stunden mit Ruf-Abzug.</summary>
        public double RufMalus { get; set; }

        public static FundeDto? Von(Fundbuero f) => f.Gegraben.Count == 0 && f.Offen.Count == 0 && f.Sammlung.Count == 0 && f.RuhtNochStunden == 0 && f.RufMalusNochStunden == 0 ? null : new()
        {
            Gegraben = f.Gegraben.Select(g => $"{g.X}:{g.Stockwerk}").ToList(),
            Offen = f.Offen.Select(FundDto.Von).ToList(),
            Sammlung = f.Sammlung.Select(FundDto.Von).ToList(),
            NaechsteNr = f.NaechsteNr,
            Plaetze = f.Plaetze.Count == 0 ? null : f.Plaetze.Select(p => $"{p.RaumId}:{p.Platz}:{p.FundNr}").ToList(),
            Ruht = f.RuhtNochStunden,
            RufMalus = f.RufMalusNochStunden,
        };

        public static void Laden(FundeDto? dto, Fundbuero f)
        {
            var gegraben = (dto?.Gegraben ?? new()).Select(s => s.Split(':'))
                .Where(t => t.Length == 2 && int.TryParse(t[0], out _) && int.TryParse(t[1], out _))
                .Select(t => (int.Parse(t[0]), int.Parse(t[1])));
            var plaetze = (dto?.Plaetze ?? new()).Select(s => s.Split(':'))
                .Where(t => t.Length == 3 && t.All(z => int.TryParse(z, out _)))
                .Select(t => new Ausstellplatz(int.Parse(t[0]), int.Parse(t[1]), int.Parse(t[2])));
            f.Setzen(gegraben, (dto?.Offen ?? new()).Select(x => x.Fund()), (dto?.Sammlung ?? new()).Select(x => x.Fund()), dto?.NaechsteNr ?? 1,
                plaetze, dto?.Ruht ?? 0, dto?.RufMalus ?? 0);
        }
    }

    private sealed class FundDto
    {
        public int Nr { get; set; }
        public string Art { get; set; } = "";
        public int X { get; set; }
        public int Stockwerk { get; set; }

        public static FundDto Von(Fund f) => new() { Nr = f.Nr, Art = f.ArtId, X = f.XM, Stockwerk = f.Stockwerk };

        public Fund Fund() => new(Nr, Art, X, Stockwerk);
    }

    private sealed class BodenDto
    {
        public int Startzahl { get; set; }
        public List<AbschnittDto>? Abschnitte { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<int>? Gebohrt { get; set; }

        /// <summary>Aufgedeckte Felder je Meter als Bitfeld (Teil B); fehlt in alten Staenden = alles bekannt.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<int, ulong>? Aufgedeckt { get; set; }

        /// <summary>Grundwasserspiegel in Metern unter der Bodenlinie (Teil G); fehlt = kein Grundwasser.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Grundwasser { get; set; }
    }

    private sealed class AbschnittDto
    {
        public int Von { get; set; }
        public int Bis { get; set; }
        public List<SchichtDto>? Schichten { get; set; }
    }

    private sealed class SchichtDto
    {
        public string? Art { get; set; }
        public double Bis { get; set; }
    }
}
