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

/// <summary>Ein Spielstand passt nicht (kaputt, falsche Version). Fuehrt zu einer Meldung, nie zum Absturz (L8).</summary>
public sealed class SpielstandFehler : Exception
{
    public SpielstandFehler(string meldung, Exception? ursache = null) : base(meldung, ursache) { }
}

/// <summary>
/// Speichern und Laden des Sandkastens als JSON mit Formatnummer (Vorgabe allgemeine Akte).
/// Koordinaten in Viertelmetern. Spaetere Stufen erhoehen die Formatnummer und ergaenzen eine Migration.
/// </summary>
public static class Spielstand
{
    public const int AktuellesFormat = 1;

    private static readonly JsonSerializerOptions Optionen = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Ein ganzes Spiel speichern (Stufe 0.4): Bau, Grundstueck, Uhr und Spielart.</summary>
    public static string Speichern(Spielwelt welt)
    {
        var dto = Dto(welt.Bauwerk, welt.Art, welt.Raumplan, welt.Baufirma);
        dto.Spiel = welt.SpielKennung;
        dto.Leitungen = LeitungenDto.Von(welt.Leitungen, welt.Versorgung);
        foreach (var r in dto.Raeume ?? new()) r.Einbauten = EinbautenDto(welt, r.Id);
        if (welt.Art == Spielart.Motel)
        {
            dto.Geld = GeldDto.Von(welt);
            dto.Gaeste = GaesteDto.Von(welt);
            dto.Personal = PersonalDto.Von(welt);
            dto.Forschung = ForschungDto.Von(welt);
            dto.Meilensteine = MeilensteineDto.Von(welt);
            dto.Betrieb = BetriebDto.Von(welt);
            dto.Funde = FundeDto.Von(welt.Funde);
            dto.SchneeCm = welt.Schnee.HoeheCm > 0.05 ? Math.Round(welt.Schnee.HoeheCm, 2) : null; // Paket Wetter; das Wetter selbst folgt aus der Startzahl
        }
        return JsonSerializer.Serialize(dto, Optionen);
    }

    /// <summary>Spiel laden; bei einem Fehler bleibt alles unveraendert. Staende ohne Spielart sind Sandkasten.</summary>
    public static void Laden(Spielwelt welt, string json)
    {
        // T-190: Ringleitungen erst, wenn alle gespeicherten Leitungen da sind (Geladen schaltet wieder ein).
        welt.Technik.Aktiv = false;
        DateiDto dto;
        try { dto = Uebernehmen(welt.Bauwerk, json, welt.Raumplan, welt.Baufirma); }
        catch
        {
            welt.Technik.Aktiv = true; // Stand unverändert, also wieder wie vorher
            throw;
        }
        var art = dto.Spielart ?? Spielart.Sandkasten;
        welt.SpielKennungSetzen(dto.Spiel);
        EinbautenLaden(dto, welt);
        LeitungenDto.Laden(dto.Leitungen, welt, art);
        var geld = dto.Geld;
        var grad = Schwierigkeit.Finde(geld?.Grad ?? "normal");
        if (art == Spielart.Motel) welt.HotelnameSetzen(geld?.Hotelname); // vor Geladen: Neubeginn zeigt den Namen oben (T-174)
        welt.Geladen(art, grad, geld?.Fundament ?? false);
        if (art != Spielart.Motel) return;
        welt.Kasse.Unbegrenzt = false;
        welt.Kasse.Setzen(geld?.Kontostand ?? grad.Startgeld,
            (geld?.Buchungen ?? new()).Select(b => new Buchung(b.Tag, b.Gruppe, b.Text ?? "", b.Betrag, b.Raum)));
        welt.Kredit.Setzen(geld?.Schuld ?? 0);
        welt.Pleite.Setzen(geld?.TageImMinus ?? 0, geld?.Pleite ?? false, geld?.OhnePleite ?? grad.OhnePleite);
        welt.Berichte.Setzen((geld?.Berichte ?? new()).Select(b => new Bericht(b.Jahr, b.Jahreszeit, b.Von, b.Bis,
            b.Summen ?? new(), b.Kontostand, b.Schuld, b.Belegung, b.Bewertung)));
        var g = dto.Gaeste;
        welt.Aussenanlagen.Setzen(g?.Haltestelle ?? 0, g?.Stellplaetze ?? 0, g?.Stufe2Erlaubt ?? false);
        welt.Bewertung.Setzen(g?.Bewertung ?? 2.0, g?.Ruf ?? 2.0, (g?.Stimmen ?? new()).Select(s => new Stimme(s.Tag, s.Wert)));
        if (g is not null)
        {
            var klassen = welt.Gaeste.Regeln.Klassen.Select(k => k.Id).ToHashSet();
            welt.Gaeste.Setzen(
                (g.Gaeste ?? new()).Where(x => klassen.Contains(x.Klasse ?? "") && welt.Raumplan.Finde(x.Zimmer) is not null)
                    .Select(x => new Gast(x.Id, x.Klasse!, x.Zimmer, x.Ankunft, x.Abreise, x.Preis, x.Bereitschaft, x.Mangelhaft, x.Art, x.Minute, x.Warte, x.Checkin, x.Bezahlt)),
                (g.Plan ?? new()).Where(a => klassen.Contains(a.Klasse ?? "")).Select(a => new Ankunft(a.Minute, a.Klasse!, a.Art)),
                g.NaechsteId, g.CheckinsHeute, g.Weitergezogen ?? new(),
                (g.Belegung ?? new()).Select(b => new Belegungstag(b.Tag, b.Belegt, b.Zimmer)));
            welt.Gaeste.Markt.PreiseSetzen(g.Preise ?? new());
            welt.Gaeste.EssenGebucht = g.Essen is { Count: 3 } e ? (e[0], e[1], e[2]) : (-1, 0, 0);
        }
        welt.Baufirma.TruppsSetzen(geld?.Bautrupps ?? 1);
        if (dto.Personal is { } p)
        {
            var rollen = welt.Personal.Regeln.Rollen.Select(r => r.Id).ToHashSet();
            IEnumerable<Mitarbeiter> Liste(List<MitarbeiterDto>? l) => (l ?? new()).Where(m => rollen.Contains(m.Rolle ?? ""))
                .Select(m => new Mitarbeiter(m.Id, m.Rolle!, m.Name ?? "", Math.Clamp(m.Stufe, 1, 5), m.Eigenschaft, m.Lohn,
                    m.Alter > 0 ? m.Alter : 40, Math.Max(1, m.Seit), m.Aussehen != 0 ? m.Aussehen : Personalabteilung.AussehenFuer(m.Id)));
            welt.Personal.Setzen(Liste(p.Team), Liste(p.Bewerber), p.NaechsteId);
        }
        var f = dto.Forschung;
        welt.Forschung.Setzen(f?.Fertig ?? new(), f?.Punkte ?? new(), f?.Boost ?? new(), f?.Schlange ?? new(), f?.LetzteRate ?? 0);
        if (welt.Forschung.Erforscht("haltestelle2")) welt.Aussenanlagen.Stufe2Erlaubt = true;
        // Bestwerte und Meilensteine (T-71); ältere Stände haben keine und fangen bei null an.
        var m = dto.Meilensteine;
        welt.Meilensteine.Uebernehmen(
            (m?.Rekorde ?? new()).Select(r => KeyValuePair.Create(r.Wert ?? "", new Rekord(r.Hoechst, r.Tag))),
            m?.Erreicht ?? new());
        BetriebDto.Laden(dto.Betrieb, welt);
        FundeDto.Laden(dto.Funde, welt.Funde);
        welt.Schnee.Setzen(dto.SchneeCm ?? 0); // ältere Stände: kein Schnee
    }

    public static string Speichern(Bauwerk bauwerk, Spielart art = Spielart.Sandkasten, Raumplan? raeume = null, Baufirma? firma = null) =>
        JsonSerializer.Serialize(Dto(bauwerk, art, raeume, firma), Optionen);

    private static DateiDto Dto(Bauwerk bauwerk, Spielart art, Raumplan? raeume, Baufirma? firma)
    {
        var dto = new DateiDto
        {
            Format = AktuellesFormat,
            Stufe = art == Spielart.Motel ? "0.4" : "0.3",
            Spielart = art == Spielart.Motel ? art : null,
            NaechsteRaumId = raeume is { Anzahl: > 0 } ? raeume.NaechsteId : null,
            Raeume = raeume is { Anzahl: > 0 }
                ? raeume.Raeume.Select(r => new RaumDto { Id = r.Id, Art = r.ArtId, Von = r.VonM, Bis = r.BisM, Stockwerk = r.Stockwerk, Zustand = r.Zustand, Kaputt = r.Kaputt, ImBau = r.ImBau, Zwischendecke = r.Zwischendecke, Ofen = r.Ofen, Gesperrt = r.Gesperrt, Ueberflutet = r.Ueberflutet }).ToList()
                : null,
            Baufirma = firma is { Auftraege.Count: > 0 } ? BaufirmaDto.Von(firma) : null,
            Spielminuten = bauwerk.Spielminuten,
            Boden = new BodenDto
            {
                Startzahl = bauwerk.Boden.Startzahl,
                Abschnitte = bauwerk.Boden.Abschnitte.Select(a => new AbschnittDto
                {
                    Von = a.VonMeter,
                    Bis = a.BisMeter,
                    Schichten = a.Schichten.Select(x => new SchichtDto { Art = x.ArtId, Bis = x.BisTiefeM }).ToList(),
                }).ToList(),
                Gebohrt = bauwerk.Boden.Gebohrt.Count > 0 ? bauwerk.Boden.Gebohrt.ToList() : null,
                Aufgedeckt = bauwerk.Boden.AllesAufgedeckt ? null : new Dictionary<int, ulong>(bauwerk.Boden.Aufgedeckt),
                Grundwasser = bauwerk.Boden.GrundwasserTiefeM,
            },
            Setzungen = SetzungenDto.Von(bauwerk),
            Schaden = bauwerk.Schaden.Any(kv => bauwerk.Finde(kv.Key) is not null)
                ? bauwerk.Schaden.Where(kv => bauwerk.Finde(kv.Key) is not null)
                    .OrderBy(kv => kv.Key).Select(kv => new SchadenDto { Id = kv.Key, Anteil = kv.Value }).ToList()
                : null,
            Zustand = bauwerk.Zustaende.Any(kv => bauwerk.Finde(kv.Key) is not null)
                ? bauwerk.Zustaende.Where(kv => bauwerk.Finde(kv.Key) is not null)
                    .OrderBy(kv => kv.Key).Select(kv => new SchadenDto { Id = kv.Key, Anteil = kv.Value }).ToList()
                : null,
            Truemmer = bauwerk.Grundstueck.Truemmer.Any()
                ? bauwerk.Grundstueck.Truemmer.Select(t => new TruemmerDto { Id = t.Id, Von = t.XVonM, Bis = t.XBisM, Material = t.MaterialId, Tonnen = t.Tonnen }).ToList()
                : null,
            NaechsteLastId = bauwerk.NaechsteLastId,
            Testlasten = bauwerk.Testlasten.Any()
                ? bauwerk.Testlasten.Select(t => new TestlastDto { Id = t.Id, X = t.Ort.X, Y = t.Ort.Y, Tonnen = t.Tonnen }).ToList()
                : null,
            NaechsteId = bauwerk.NaechsteId,
            Bauteile = bauwerk.Bauteile.Select(BauteilDto.Von).ToList(),
        };
        return dto;
    }

    /// <summary>Ersetzt den Inhalt des Bauwerks durch den Spielstand und gibt die Spielart zurueck.
    /// Bei einem Fehler bleibt das Bauwerk unveraendert.</summary>
    public static Spielart Laden(Bauwerk bauwerk, string json, Raumplan? raeume = null, Baufirma? firma = null) =>
        Uebernehmen(bauwerk, json, raeume, firma).Spielart ?? Spielart.Sandkasten;

    private static DateiDto Uebernehmen(Bauwerk bauwerk, string json, Raumplan? raeume, Baufirma? firma)
    {
        DateiDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<DateiDto>(json, Optionen);
        }
        catch (JsonException ex)
        {
            throw new SpielstandFehler(T("Der Spielstand ist beschädigt und kann nicht gelesen werden."), ex);
        }
        if (dto is null)
            throw new SpielstandFehler(T("Der Spielstand ist leer."));
        if (dto.Format > AktuellesFormat)
            throw new SpielstandFehler(T("Der Spielstand stammt aus einer neueren Fassung (Format {0}).", dto.Format));
        if (dto.Format < 1)
            throw new SpielstandFehler(T("Der Spielstand hat keine gültige Formatnummer."));

        // Erst in einem Probe-Bauwerk pruefen, dann uebernehmen: so bleibt der alte Bau bei Fehlern erhalten.
        var probe = new Bauwerk(bauwerk.Katalog, bauwerk.Regeln);
        var teile = new List<Bauteil>();
        var roh = (dto.Bauteile ?? new()).Select(t => t.Teil()).ToList();
        foreach (var original in roh)
        {
            // T-119: Stuetzen, die an der Unterkante einer Decke enden, tragen ab jetzt (aeltere Staende).
            var teil = Deckenanschluss.Anschliessen(original, roh);
            try
            {
                try { probe.Einsetzen(teil); }
                catch (InvalidOperationException) when (teil != original)
                {
                    teil = original;
                    probe.Einsetzen(teil);
                }
            }
            catch (InvalidOperationException ex)
            {
                throw new SpielstandFehler(T("Der Spielstand enthält ein ungültiges Bauteil: {0}", ex.Message), ex);
            }
            teile.Add(teil);
        }

        var lasten = new List<Uprise.Core.Statik.Testlast>();
        foreach (var t in dto.Testlasten ?? new())
        {
            var last = new Uprise.Core.Statik.Testlast(t.Id, new Punkt(t.X, t.Y), t.Tonnen);
            try
            {
                probe.TestlastEinsetzen(last);
            }
            catch (InvalidOperationException ex)
            {
                throw new SpielstandFehler(T("Der Spielstand enthält eine ungültige Testlast: {0}", ex.Message), ex);
            }
            lasten.Add(last);
        }

        // Stufe 0.3: Boden (aeltere Spielstaende bekommen den festen Standardboden mit Startzahl 0), Einsinken, Schaeden, Truemmer.
        Bodenkarte boden;
        try
        {
            boden = dto.Boden?.Abschnitte is { Count: > 0 } abschnitte
                ? new Bodenkarte(abschnitte.Select(a => new Bodenabschnitt(a.Von, a.Bis,
                    (a.Schichten ?? new()).Select(x => new Schicht(PruefeArt(x.Art, bauwerk.Regeln), x.Bis)).ToList())),
                    dto.Boden.Startzahl, dto.Boden.Gebohrt, dto.Boden.Aufgedeckt,
                    allesAufgedeckt: dto.Boden.Aufgedeckt is null, // W3: alte Staende kennen ihren Boden
                    grundwasserTiefeM: dto.Boden.Grundwasser)
                : Bodenkarte.Zufall(0, bauwerk.Regeln);
        }
        catch (ArgumentException ex)
        {
            throw new SpielstandFehler(T("Der Spielstand enthält einen ungültigen Boden: {0}", ex.Message), ex);
        }

        bauwerk.Leeren(Math.Max(dto.NaechsteId, probe.NaechsteId), Math.Max(dto.NaechsteLastId, probe.NaechsteLastId));
        bauwerk.Grundstueck.BodenSetzen(boden);
        foreach (var teil in teile) bauwerk.Einsetzen(teil);
        foreach (var last in lasten) bauwerk.TestlastEinsetzen(last);
        foreach (var f in dto.Setzungen?.Fundamente ?? new())
            if (bauwerk.Finde(f.Id) is { IstFundament: true }) bauwerk.Setzungen.SetzeFundament(f.Id, f.Links, f.Rechts);
        foreach (var f in dto.Setzungen?.Fuesse ?? new()) bauwerk.Setzungen.SetzeFuss(f.X, f.Meter);
        foreach (var x in dto.Schaden ?? new())
            if (bauwerk.Finde(x.Id) is not null) bauwerk.SetzeSchaden(x.Id, Math.Clamp(x.Anteil, 0, 0.999));
        bauwerk.ZustaendeSetzen((dto.Zustand ?? new()).Select(x => (x.Id, x.Anteil)));
        foreach (var t in dto.Truemmer ?? new())
            bauwerk.Grundstueck.TruemmerEinsetzen(new Truemmer(t.Id, t.Von, t.Bis, t.Material ?? "", t.Tonnen));
        bauwerk.Spielminuten = Math.Max(0, dto.Spielminuten ?? bauwerk.Regeln.StartStunde * 60);
        if (raeume is not null)
        {
            raeume.Leeren(dto.NaechsteRaumId ?? 1);
            foreach (var r in dto.Raeume ?? new())
                if (AlteArt(r.Art).Art is var artId && raeume.Katalog.Gibt(artId))
                    raeume.Einsetzen(new Raum(r.Id, artId, r.Von, r.Bis, r.Stockwerk, Math.Clamp(r.Zustand, 0, 1), r.Kaputt, r.ImBau, r.Zwischendecke, r.Ofen, r.Gesperrt, r.Ueberflutet));
        }
        if (firma is not null)
        {
            firma.Leeren(dto.Baufirma?.NaechsteId ?? 1, dto.Baufirma?.NaechsteGeplanteId ?? -1);
            foreach (var a in dto.Baufirma?.Auftraege ?? new()) firma.Einsetzen(a.Auftrag(), a.Index, a.Stunden);
        }
        bauwerk.Grundstueck.SetzungGeaendert();
        return dto;
    }

    private static string PruefeArt(string? art, Regelwerk regeln) =>
        art is not null && regeln.GibtBodenart(art) ? art : throw new ArgumentException(T("Bodenart „{0}“ gibt es nicht.", art));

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

    /// <summary>Gaeste, Bewertung, Ruf, Haltestelle und Parkplatz (seit Teil E der Stufe 0.4).</summary>
    private sealed class GaesteDto
    {
        public double Bewertung { get; set; } = 2.0;
        public double Ruf { get; set; } = 2.0;
        public int Haltestelle { get; set; }
        public int Stellplaetze { get; set; }
        public bool Stufe2Erlaubt { get; set; }
        public int NaechsteId { get; set; } = 1;
        public int CheckinsHeute { get; set; }
        /// <summary>R28-1: heute schon gebuchte Essen [Tag, Imbiss, Restaurant]; fehlt in älteren Ständen.</summary>
        public List<int>? Essen { get; set; }
        public List<GastDto>? Gaeste { get; set; }
        public List<AnkunftDto>? Plan { get; set; }
        public List<StimmeDto>? Stimmen { get; set; }
        public Dictionary<string, int>? Weitergezogen { get; set; }
        public List<BelegungDto>? Belegung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, double>? Preise { get; set; }

        public static GaesteDto Von(Spielwelt w) => new()
        {
            Preise = w.Gaeste.Markt.Preise.Count == 0 ? null
                : w.Gaeste.Markt.Preise.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
            Bewertung = w.Bewertung.Bewertung,
            Ruf = w.Bewertung.Ruf,
            Haltestelle = w.Aussenanlagen.HaltestelleStufe,
            Stellplaetze = w.Aussenanlagen.Stellplaetze,
            Stufe2Erlaubt = w.Aussenanlagen.Stufe2Erlaubt,
            NaechsteId = w.Gaeste.NaechsteId,
            CheckinsHeute = w.Gaeste.CheckinsHeute,
            Essen = new() { w.Gaeste.EssenGebucht.Tag, w.Gaeste.EssenGebucht.Imbiss, w.Gaeste.EssenGebucht.Restaurant },
            Gaeste = w.Gaeste.Gaeste.Select(g => new GastDto
            {
                Id = g.Id, Klasse = g.KlasseId, Zimmer = g.ZimmerId, Ankunft = g.AnkunftTag, Abreise = g.AbreiseTag, Preis = g.PreisJeNacht,
                Bereitschaft = g.Bereitschaft, Mangelhaft = g.Mangelhaft, Art = g.Art, Minute = g.AnkunftMinute, Warte = g.Warteabzug, Checkin = g.Checkinwarte,
                Bezahlt = g.Bezahlt,
            }).ToList(),
            Plan = w.Gaeste.Ankuenfte.Select(a => new AnkunftDto { Minute = a.Minute, Klasse = a.KlasseId, Art = a.Art }).ToList(),
            Stimmen = w.Bewertung.Stimmen.Select(s => new StimmeDto { Tag = s.Tag, Wert = s.Zufriedenheit }).ToList(),
            Weitergezogen = w.Gaeste.Weitergezogen.ToDictionary(x => x.Key, x => x.Value),
            Belegung = w.Gaeste.Belegung.Select(b => new BelegungDto { Tag = b.Tag, Belegt = b.Belegt, Zimmer = b.Zimmer }).ToList(),
        };
    }

    /// <summary>Team und Bewerber (seit Teil F der Stufe 0.4).</summary>
    private sealed class PersonalDto
    {
        public int NaechsteId { get; set; } = 1;
        public List<MitarbeiterDto>? Team { get; set; }
        public List<MitarbeiterDto>? Bewerber { get; set; }

        public static PersonalDto Von(Spielwelt w) => new()
        {
            NaechsteId = w.Personal.NaechsteId,
            Team = w.Personal.Team.Select(MitarbeiterDto.Von).ToList(),
            Bewerber = w.Personal.Bewerber.Select(MitarbeiterDto.Von).ToList(),
        };
    }

    private sealed class MitarbeiterDto
    {
        public int Id { get; set; }
        public string? Rolle { get; set; }
        public string? Name { get; set; }
        public int Stufe { get; set; } = 1;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Eigenschaft { get; set; }
        public double Lohn { get; set; }

        /// <summary>Personalakte (T-77); ältere Stände haben 0 und bekommen Ersatzwerte.</summary>
        public int Alter { get; set; }
        public int Seit { get; set; }
        public int Aussehen { get; set; }

        public static MitarbeiterDto Von(Mitarbeiter m) => new()
        {
            Id = m.Id, Rolle = m.Rolle, Name = m.Name, Stufe = m.Stufe, Eigenschaft = m.Eigenschaft, Lohn = m.LohnJeTag,
            Alter = m.Alter, Seit = m.SeitTag, Aussehen = m.Aussehen,
        };
    }

    /// <summary>Forschung (seit Teil F der Stufe 0.4).</summary>
    private sealed class ForschungDto
    {
        public List<string>? Fertig { get; set; }
        public Dictionary<string, double>? Punkte { get; set; }
        public Dictionary<string, double>? Boost { get; set; }
        public List<string>? Schlange { get; set; }
        public double LetzteRate { get; set; }

        public static ForschungDto Von(Spielwelt w) => new()
        {
            Fertig = w.Forschung.Fertig.OrderBy(x => x, StringComparer.Ordinal).ToList(),
            Punkte = w.Forschung.Punkte.OrderBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value),
            Boost = w.Forschung.Boost.OrderBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value),
            Schlange = w.Forschung.Schlange.ToList(),
            LetzteRate = w.Forschung.LetzteRate,
        };
    }

    /// <summary>Bestwerte und Meilensteine (Spieltest 0.5, T-71).</summary>
    private sealed class MeilensteineDto
    {
        public List<RekordDto>? Rekorde { get; set; }
        public Dictionary<string, int>? Erreicht { get; set; }

        public static MeilensteineDto Von(Spielwelt w) => new()
        {
            Rekorde = w.Meilensteine.Rekorde.OrderBy(r => r.Key, StringComparer.Ordinal)
                .Select(r => new RekordDto { Wert = r.Key, Hoechst = r.Value.Hoechst, Tag = r.Value.Tag }).ToList(),
            Erreicht = w.Meilensteine.Erreicht.OrderBy(e => e.Key, StringComparer.Ordinal).ToDictionary(e => e.Key, e => e.Value),
        };
    }

    /// <summary>Betrieb (Stufe 0.6): Sauberkeit je Raum, Reinigungsfirma. Ältere Stände: alles sauber, Firma gebucht.</summary>
    private sealed class BetriebDto
    {
        public Dictionary<int, double>? Sauberkeit { get; set; }
        public bool? Reinigungsfirma { get; set; }
        public double Muell { get; set; }
        public int? AbfuhrAlleTage { get; set; }
        public int? NaechsteAbfuhr { get; set; }
        public Dictionary<int, int>? Ueberlastet { get; set; }

        public static BetriebDto Von(Spielwelt w) => new()
        {
            Muell = w.Muell.Saecke,
            AbfuhrAlleTage = w.Muell.AlleTage,
            NaechsteAbfuhr = w.Muell.NaechsteAbfuhrTag,
            Ueberlastet = w.Stimmungsfolgen.Tage.Count == 0 ? null : w.Stimmungsfolgen.Tage.OrderBy(e => e.Key).ToDictionary(e => e.Key, e => e.Value),
            Sauberkeit = w.Sauberkeit.Werte.Count == 0 ? null : w.Sauberkeit.Werte.OrderBy(e => e.Key).ToDictionary(e => e.Key, e => e.Value),
            Reinigungsfirma = w.Sauberkeit.FirmaGebucht ? null : false,
        };

        public static void Laden(BetriebDto? dto, Spielwelt w)
        {
            w.Sauberkeit.Leeren();
            w.Sauberkeit.FirmaGebucht = dto?.Reinigungsfirma ?? true;
            foreach (var (id, wert) in dto?.Sauberkeit ?? new()) w.Sauberkeit.Setzen(id, wert);
            w.Stimmungsfolgen.Setzen(dto?.Ueberlastet ?? new());
            int heute = w.Kalender.Tag;
            w.Muell.Setzen(dto?.Muell ?? 0, dto?.AbfuhrAlleTage ?? w.Muell.Regeln.AbfuhrAlleTage,
                dto?.NaechsteAbfuhr ?? heute + w.Muell.Regeln.AbfuhrAlleTage);
        }
    }

    private sealed class RekordDto
    {
        public string? Wert { get; set; }
        public double Hoechst { get; set; }
        public int Tag { get; set; }
    }

    private sealed class GastDto
    {
        public int Id { get; set; }
        public string? Klasse { get; set; }
        public int Zimmer { get; set; }
        public int Ankunft { get; set; }
        public int Abreise { get; set; }
        public double Preis { get; set; }
        public double Bereitschaft { get; set; }
        public bool Mangelhaft { get; set; }
        public Anreiseart Art { get; set; }
        public double Minute { get; set; }
        /// <summary>Warteabzug bisher (Stufe 0.7, Teil C); fehlt in älteren Ständen = 0.</summary>
        public double Warte { get; set; }
        /// <summary>Wartezeit an der Rezeption bei der Ankunft (Stufe 0.7, Teil D).</summary>
        public double Checkin { get; set; }
        /// <summary>R28-1: schon laufend bezahlt; fehlt in älteren Ständen = 0 (alles bei der Abreise).</summary>
        public double Bezahlt { get; set; }
    }

    private sealed class AnkunftDto
    {
        public double Minute { get; set; }
        public string? Klasse { get; set; }
        public Anreiseart Art { get; set; }
    }

    private sealed class StimmeDto
    {
        public int Tag { get; set; }
        public double Wert { get; set; }
    }

    private sealed class BelegungDto
    {
        public int Tag { get; set; }
        public int Belegt { get; set; }
        public int Zimmer { get; set; }
    }

    private sealed class BaufirmaDto
    {
        public int NaechsteId { get; set; }
        public int NaechsteGeplanteId { get; set; }
        public List<AuftragDto> Auftraege { get; set; } = new();

        public static BaufirmaDto Von(Baufirma f) => new()
        {
            NaechsteId = f.NaechsteAuftragId,
            NaechsteGeplanteId = f.NaechsteGeplanteId,
            Auftraege = f.Auftraege.Select(a => new AuftragDto
            {
                Id = a.Id,
                Titel = a.Titel,
                RaumId = a.RaumId,
                Index = a.Index,
                Stunden = a.StundenImSchritt,
                Schritte = a.Schritte.Select(s => new SchrittDto
                {
                    Stunden = s.Stunden,
                    Preis = s.PreisEuro,
                    Teil = s.Teil is { } t ? BauteilDto.Von(t) : null,
                    Leitung = s.LeitungId,
                    Zwischendecke = s.ZwischendeckeRaumId,
                    Ofen = s.OfenRaumId,
                    Aufwerten = s.AufwertenTeilId,
                    AufwertenMaterial = s.AufwertenMaterial,
                }).ToList(),
            }).ToList(),
        };
    }

    private sealed class AuftragDto
    {
        public int Id { get; set; }
        public string Titel { get; set; } = "";

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? RaumId { get; set; }

        public int Index { get; set; }
        public double Stunden { get; set; }
        public List<SchrittDto> Schritte { get; set; } = new();

        public Bauauftrag Auftrag() => new(Id, Titel, Schritte.Select(s => new Bauschritt(s.Teil?.Teil(), s.Stunden, s.Preis, s.Leitung, s.Zwischendecke, s.Ofen, s.Aufwerten, s.AufwertenMaterial)).ToList(), RaumId);
    }

    private sealed class SchrittDto
    {
        public double Stunden { get; set; }
        public double Preis { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BauteilDto? Teil { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Leitung { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Zwischendecke { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Ofen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Aufwerten { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AufwertenMaterial { get; set; }
    }

    /// <summary>Strom- und Wasserleitungen (Stufe 0.5). Unbekannte Materialien werden beim Laden uebergangen.</summary>
    private sealed class LeitungenDto
    {
        public int NaechsteId { get; set; } = 1;
        public List<LeitungDto> Liste { get; set; } = new();

        /// <summary>Hausanschluss-Stufen und ausgeloeste Sicherungen.</summary>
        public int HausStrom { get; set; }
        public int HausWasser { get; set; }
        public List<int>? SicherungRaus { get; set; }

        public static LeitungenDto? Von(Leitungsplan plan, Versorgungssystem v) =>
            plan.Alle.Count == 0 && v.Haus.StufeStrom == 0 && v.Haus.StufeWasser == 0 ? null : new LeitungenDto
        {
            HausStrom = v.Haus.StufeStrom,
            HausWasser = v.Haus.StufeWasser,
            SicherungRaus = v.SicherungRaus.Count == 0 ? null : v.SicherungRaus.ToList(),
            NaechsteId = plan.NaechsteId,
            Liste = plan.Alle.Select(l => new LeitungDto
            {
                Id = l.Id, Medium = l.Medium, Material = l.MaterialId, X1 = l.Start.X, Y1 = l.Start.Y, X2 = l.Ende.X, Y2 = l.Ende.Y,
                Zustand = l.Zustand, Fertig = l.Fertig,
            }).ToList(),
        };

        /// <summary>
        /// Laden: Hausanschluss an seinen Ort, Leitungen und Sicherungen einsetzen. Ein Motel-Stand aus 0.4 (ohne Leitungen)
        /// bekommt die alten Leitungen des Startmotels als Uebergang (PruefFall 58).
        /// </summary>
        public static void Laden(LeitungenDto? dto, Spielwelt welt, Spielart art)
        {
            welt.Versorgung.Haus.Setzen(art == Spielart.Motel ? Startmotel.HausanschlussOrt(welt.Start)
                : new Punkt(0, Raster.StockwerkMeter * Punkt.ViertelJeMeter), dto?.HausStrom ?? 0, dto?.HausWasser ?? 0);
            if (dto is not null) dto.Einsetzen(welt.Leitungen);
            else
            {
                welt.Leitungen.Leeren();
                if (art == Spielart.Motel)
                {
                    Startmotel.LeitungenVerlegen(welt.Leitungen, welt.Start);
                    welt.Heizung.OefenEinbauen(); // Stand aus 0.4: jeder Raum, der Waerme braucht, hat einen Ofen
                }
            }
            welt.Leitungen.Aufraeumen();
            welt.Versorgung.SicherungenSetzen(dto?.SicherungRaus ?? new List<int>());
        }

        public void Einsetzen(Leitungsplan plan)
        {
            plan.Leeren(Math.Max(1, NaechsteId));
            foreach (var l in Liste)
            {
                if (!plan.Regeln.Materialien.Any(m => m.Id == l.Material) || (l.X1 != l.X2 && l.Y1 != l.Y2)) continue;
                plan.Einsetzen(Leitung.Gerade(l.Id, l.Medium, l.Material!, new Punkt(l.X1, l.Y1), new Punkt(l.X2, l.Y2),
                    Math.Clamp(l.Zustand, 0, 1), l.Fertig));
            }
        }
    }

    private sealed class LeitungDto
    {
        public int Id { get; set; }
        public Medium Medium { get; set; }
        public string? Material { get; set; }
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }
        public double Zustand { get; set; } = 1;
        public bool Fertig { get; set; } = true;
    }

    private sealed class RaumDto
    {
        public int Id { get; set; }
        public string? Art { get; set; }
        public int Von { get; set; }
        public int Bis { get; set; }
        public int Stockwerk { get; set; }
        public double Zustand { get; set; } = 1;
        public bool Kaputt { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool ImBau { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Zwischendecke { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Ofen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Gesperrt { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Ueberflutet { get; set; }

        /// <summary>Einbauten und aufgerüstete Zimmerteile (Stufe 0.8), z. B. „generator:2“.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Einbauten { get; set; }
    }

    /// <summary>
    /// Ältere Stände (0.7b) kannten zwei Technikräume; ab 0.8 gibt es einen Technikraum mit Einbauten (Annahme P5).
    /// </summary>
    private static (string Art, string? Einbau) AlteArt(string? art) => art switch
    {
        "technik_strom" => (Einbauplan.Technikraum, "generator"),
        "technik_wasser" => (Einbauplan.Technikraum, "wassertank"),
        _ => (art ?? "", null),
    };

    private static List<string>? EinbautenDto(Spielwelt w, int raumId)
    {
        var l = w.Einbauten.Von(raumId);
        return l.Count == 0 ? null : l.Select(e => $"{e.ArtId}:{e.Stufe}").ToList();
    }

    private static void EinbautenLaden(DateiDto dto, Spielwelt w)
    {
        w.Einbauten.Leeren();
        foreach (var r in dto.Raeume ?? new())
        {
            var liste = (r.Einbauten ?? new()).Select(t => t.Split(':'))
                .Where(t => w.Einbauten.Regeln.Finde(t[0]) is not null)
                .Select(t => new Einbau(t[0], t.Length > 1 && int.TryParse(t[1], out var s) ? s : 1)).ToList();
            if (AlteArt(r.Art).Einbau is { } alt) liste.Add(new Einbau(alt));
            if (liste.Count > 0 && w.Raumplan.Finde(r.Id) is not null) w.Einbauten.Setzen(r.Id, liste);
        }
    }

    private sealed class DateiDto
    {
        public int Format { get; set; }

        /// <summary>Kennung des Spiels (T-131); fehlt in aelteren Staenden.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Spiel { get; set; }
        public string? Stufe { get; set; }

        /// <summary>Seit Stufe 0.4; fehlt im Sandkasten und in aelteren Staenden.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Spielart? Spielart { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BaufirmaDto? Baufirma { get; set; }

        /// <summary>Seit Stufe 0.5; fehlt in aelteren Staenden.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public LeitungenDto? Leitungen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GeldDto? Geld { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GaesteDto? Gaeste { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PersonalDto? Personal { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ForschungDto? Forschung { get; set; }
        public MeilensteineDto? Meilensteine { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BetriebDto? Betrieb { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FundeDto? Funde { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? SchneeCm { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? NaechsteRaumId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<RaumDto>? Raeume { get; set; }
        public int NaechsteId { get; set; } = 1;
        public List<BauteilDto>? Bauteile { get; set; }
        public int NaechsteLastId { get; set; } = 1;

        /// <summary>Seit Stufe 0.2, optional: aeltere Spielstaende haben keine Testlasten.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TestlastDto>? Testlasten { get; set; }

        /// <summary>Seit Stufe 0.3, alle optional.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Spielminuten { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public BodenDto? Boden { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SetzungenDto? Setzungen { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SchadenDto>? Schaden { get; set; }

        /// <summary>Zustand der Teile unter 100 % (seit Stufe 0.4); Anteil = Zustand 0 bis 1.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SchadenDto>? Zustand { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TruemmerDto>? Truemmer { get; set; }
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
