using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Texte;

namespace Uprise.Core.Geld;

/// <summary>
/// Die Kasse (Bauplan 0.4, Abschnitt 10): Kontostand und alle Buchungen mit Tag, Gruppe und Raum. Daraus entstehen Statusleiste,
/// Geld-Ansicht und Berichte. Im Sandkasten ist sie <see cref="Unbegrenzt"/>: Bezahlen geht immer, nichts wird gebucht.
/// </summary>
public sealed class Kasse
{
    /// <summary>Buchungen aelter als zwei Jahre werden weggelassen; die Berichte behalten die Summen.</summary>
    public const int AufbewahrenTage = 56;

    private readonly List<Buchung> _buchungen = new();
    private readonly Func<int> _heute;

    /// <param name="heute">Der aktuelle Spieltag (aus der Uhr).</param>
    public Kasse(Func<int> heute) => _heute = heute;

    public double Kontostand { get; private set; }

    public bool Unbegrenzt { get; set; } = true;

    public bool ImMinus => !Unbegrenzt && Kontostand < 0;

    public IReadOnlyList<Buchung> Buchungen => _buchungen;

    public event Action? Geaendert;

    /// <summary>Eine neue Buchung (z. B. für die schwebenden Anzeigen über dem Raum, T-74).</summary>
    public event Action<Buchung>? Gebucht;

    /// <summary>Geht diese Ausgabe? Im Minus und ohne Deckung nicht (Annahme D-A1).</summary>
    public string? Grund(double betrag)
    {
        if (Unbegrenzt || betrag <= 0) return null;
        if (Kontostand < 0) return T("Im Minus nimmt niemand Aufträge an. Erst Geld beschaffen (Kredit in der Verwaltung).");
        if (Kontostand < betrag) return T("Zu wenig Geld: Es fehlen {0}.", Format.Euro(betrag - Kontostand));
        return null;
    }

    /// <summary>Bezahlt eine Ausgabe, wenn das Geld reicht; sonst false mit Grund.</summary>
    public bool Bezahlen(Buchungsgruppe gruppe, string text, double betrag, out string? grund, int? raumId = null)
    {
        grund = Grund(betrag);
        if (grund is not null) return false;
        Buchen(gruppe, text, -betrag, raumId);
        return true;
    }

    /// <summary>Bucht ohne Pruefung (laufende Kosten, Erstattungen, Einnahmen). Positiv = Einnahme.</summary>
    public void Buchen(Buchungsgruppe gruppe, string text, double betrag, int? raumId = null, int? tag = null)
    {
        if (Unbegrenzt || Math.Abs(betrag) < 0.005) return;
        var buchung = new Buchung(tag ?? _heute(), gruppe, text, Math.Round(betrag, 2), raumId);
        _buchungen.Add(buchung);
        Kontostand = Math.Round(Kontostand + betrag, 2);
        Gebucht?.Invoke(buchung);
        Geaendert?.Invoke();
    }

    /// <summary>R28-1: Die Teilbuchungen eines vergangenen Tags (alle 4 Stunden) zu je einer Zeile je Posten zusammenfassen,
    /// damit das Kassenbuch und der Spielstand nicht sechsmal so lang werden.</summary>
    public void Verdichten(int tag)
    {
        int erste = _buchungen.FindIndex(b => b.Tag == tag);
        if (erste < 0) return;
        var tagesBuchungen = _buchungen.Where(b => b.Tag == tag).ToList();
        // Imbiss und Restaurant nennen im Text die Zahl der Gäste („Imbiss: 3 Gäste“) und bleiben einzeln.
        var zusammen = tagesBuchungen.Select((b, i) => (b, i))
            .GroupBy(x => (x.b.Gruppe, x.b.Text, x.b.RaumId, Plus: x.b.Betrag > 0, Einzeln: x.b.Gruppe == Buchungsgruppe.Imbiss ? x.i : -1))
            .Select(g => g.First().b with { Betrag = Math.Round(g.Sum(x => x.b.Betrag), 2) }).ToList();
        if (zusammen.Count == tagesBuchungen.Count) return;
        _buchungen.RemoveAll(b => b.Tag == tag);
        _buchungen.InsertRange(Math.Min(erste, _buchungen.Count), zusammen);
    }

    /// <summary>Summe der Buchungen von Tag bis Tag (beide eingeschlossen), wahlweise gefiltert.</summary>
    public double Summe(int vonTag, int bisTag, Func<Buchung, bool>? filter = null) =>
        _buchungen.Where(b => b.Tag >= vonTag && b.Tag <= bisTag && (filter is null || filter(b))).Sum(b => b.Betrag);

    /// <summary>Gewinn oder Verlust eines Tages ohne Kredit aufnehmen und tilgen.</summary>
    public double Tagesbilanz(int tag) => Summe(tag, tag, b => b.Gruppe != Buchungsgruppe.Finanzierung);

    /// <summary>Laufender Betrieb eines Tages: Einnahmen minus laufende Kosten, ohne Bauen, Forschung und Kredit
    /// aufnehmen/tilgen (T-24, Norman 09.12.2026: oben soll nicht der Bau als „Kosten am Tag“ erscheinen).</summary>
    public double Betriebsbilanz(int tag) => Summe(tag, tag, b => b.Gruppe is not (Buchungsgruppe.Finanzierung
        or Buchungsgruppe.Bau or Buchungsgruppe.Forschung));

    /// <summary>
    /// Echter Schnitt des laufenden Betriebs über die letzten <paramref name="tage"/> fertigen Tage vor <paramref name="heute"/>
    /// (Normans Test 0.9, T-196: die Hochrechnung aus dem Augenblick schwankte zwischen −45 € und +56 €). null am ersten Tag.
    /// </summary>
    public double? BetriebsSchnitt(int heute, int tage = 3)
    {
        int bis = heute - 1, von = Math.Max(1, heute - tage);
        if (bis < von) return null;
        return Enumerable.Range(von, bis - von + 1).Average(Betriebsbilanz);
    }

    public void Leeren(double startgeld, bool unbegrenzt)
    {
        _buchungen.Clear();
        Unbegrenzt = unbegrenzt;
        Kontostand = unbegrenzt ? 0 : startgeld;
        Geaendert?.Invoke();
    }

    /// <summary>Stand wiederherstellen (Laden).</summary>
    public void Setzen(double kontostand, IEnumerable<Buchung> buchungen)
    {
        _buchungen.Clear();
        _buchungen.AddRange(buchungen);
        Kontostand = kontostand;
        Geaendert?.Invoke();
    }

    /// <summary>Alte Buchungen weglassen (am Jahreszeitende).</summary>
    public void Aufraeumen(int heute) => _buchungen.RemoveAll(b => b.Tag < heute - AufbewahrenTage);
}
