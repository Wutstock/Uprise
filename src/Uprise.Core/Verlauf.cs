namespace Uprise.Core;

/// <summary>Rueckgaengig (Strg+Z) und Wiederholen (Strg+Y) fuer Setzen und Loeschen.</summary>
public sealed class Verlauf
{
    public const int MaxSchritte = 500;

    private readonly Bauwerk _bauwerk;
    private readonly LinkedList<Schritt> _zurueck = new();
    private readonly Stack<Schritt> _vor = new();

    public Verlauf(Bauwerk bauwerk) => _bauwerk = bauwerk;

    public bool KannZurueck => _zurueck.Count > 0;
    public bool KannVor => _vor.Count > 0;

    /// <summary>
    /// Ein Schritt: gesetzte und entfernte Teile. Ein Abriss samt allem, was dabei mit einstuerzt, ist ein Schritt
    /// (Bauplan 0.3, A3); dazu die mitgefallenen Testlasten und die entstandenen Truemmer.
    /// </summary>
    private sealed record Schritt(
        IReadOnlyList<Bauteil> Hinzu,
        IReadOnlyList<Bauteil> Weg,
        IReadOnlyList<Statik.Testlast> LastenWeg,
        IReadOnlyList<Truemmer> Truemmer)
    {
        /// <summary>Stuecke aus geteilten Decken (R14-2); die geteilten Originale stehen in <see cref="Weg"/>.</summary>
        public IReadOnlyList<Bauteil> Neu { get; init; } = Array.Empty<Bauteil>();
    }

    private static Schritt AusEinsturz(IReadOnlyList<Bauteil> hinzu, Versagen.Einsturz folge) =>
        new(hinzu, folge.Teile.Concat(folge.Geteilt).ToList(), folge.Lasten, folge.Truemmer) { Neu = folge.Neu };

    /// <summary>Was beim letzten Setzen oder Loeschen eingestuerzt ist (fuer die Meldung).</summary>
    public Versagen.Einsturz LetzterEinsturz { get; private set; } = Versagen.Einsturz.Keiner;

    /// <summary>Setzt ein Bauteil und merkt sich den Schritt. Bricht dadurch etwas sofort, gehoert es zum Schritt.</summary>
    public Bauteil? Setzen(BauteilArt art, string materialId, Punkt a, Punkt b, out string? grund, int tiefeMeter = 0)
    {
        LetzterEinsturz = Versagen.Einsturz.Keiner;
        var bauteil = _bauwerk.Hinzufuegen(art, materialId, a, b, out grund, tiefeMeter);
        if (bauteil is null) return null;
        var folge = Versagen.Versagensrechnung.Sofort(_bauwerk);
        LetzterEinsturz = folge;
        Merken(AusEinsturz(new[] { bauteil }, folge));
        return bauteil;
    }

    /// <summary>Reisst ein Bauteil ab; was danach nicht mehr steht oder sofort bricht, stuerzt mit ein (ein Schritt).</summary>
    public bool Loeschen(int id, out string? grund)
    {
        LetzterEinsturz = Versagen.Einsturz.Keiner;
        var pruefung = _bauwerk.PruefeAbriss(id);
        grund = pruefung.Grund;
        if (!pruefung.Erlaubt || _bauwerk.Finde(id) is null) return false;
        var folge = Versagen.Versagensrechnung.Kette(_bauwerk, Array.Empty<int>(), abriss: id);
        if (folge.Teile.Count == 0) return false;
        // Das abgerissene Teil selbst ist kein Einsturz.
        LetzterEinsturz = new Versagen.Einsturz(folge.Teile.Skip(1).ToList(), folge.Lasten, folge.Truemmer)
        {
            Geteilt = folge.Geteilt,
            Neu = folge.Neu,
        };
        Merken(AusEinsturz(Array.Empty<Bauteil>(), folge));
        return true;
    }

    public bool Zurueck()
    {
        if (_zurueck.Last is not { } letzter) return false;
        _zurueck.RemoveLast();
        Umkehren(letzter.Value, rueckwaerts: true);
        _vor.Push(letzter.Value);
        return true;
    }

    public bool Vor()
    {
        if (!_vor.TryPop(out var schritt)) return false;
        Umkehren(schritt, rueckwaerts: false);
        _zurueck.AddLast(schritt);
        return true;
    }

    /// <summary>Vergisst alle Schritte (nach dem Laden).</summary>
    public void Leeren()
    {
        _zurueck.Clear();
        _vor.Clear();
    }

    private void Merken(Schritt schritt)
    {
        _zurueck.AddLast(schritt);
        if (_zurueck.Count > MaxSchritte) _zurueck.RemoveFirst();
        _vor.Clear();
    }

    private void Umkehren(Schritt schritt, bool rueckwaerts)
    {
        if (rueckwaerts)
        {
            // Erst Eingestuerztes zurueck, dann das Gesetzte weg (es kann selbst eingestuerzt sein).
            foreach (var t in schritt.Truemmer) _bauwerk.Grundstueck.TruemmerRaeumen(t.Id);
            // Stuecke geteilter Decken zuerst weg, damit die ganze Decke wieder hineinpasst.
            var stuecke = schritt.Neu.Select(b => b.Id).ToHashSet();
            foreach (var b in schritt.Neu) _bauwerk.Entfernen(b.Id);
            foreach (var b in schritt.Weg)
                if (!stuecke.Contains(b.Id) && _bauwerk.Finde(b.Id) is null) _bauwerk.Einsetzen(b);
            foreach (var l in schritt.LastenWeg)
                if (_bauwerk.Testlasten.All(x => x.Id != l.Id && x.Ort != l.Ort)) _bauwerk.TestlastEinsetzen(l);
            foreach (var b in schritt.Hinzu) _bauwerk.Entfernen(b.Id);
        }
        else
        {
            foreach (var b in schritt.Hinzu)
                if (_bauwerk.Finde(b.Id) is null) _bauwerk.Einsetzen(b);
            foreach (var l in schritt.LastenWeg) _bauwerk.TestlastEntfernen(l.Id);
            foreach (var b in schritt.Weg) _bauwerk.Entfernen(b.Id);
            var weg = schritt.Weg.Select(b => b.Id).ToHashSet();
            foreach (var b in schritt.Neu)
                if (!weg.Contains(b.Id) && _bauwerk.Finde(b.Id) is null) _bauwerk.Einsetzen(b);
            foreach (var t in schritt.Truemmer)
                if (_bauwerk.Grundstueck.Truemmer.All(x => x.Id != t.Id)) _bauwerk.Grundstueck.TruemmerEinsetzen(t);
        }
    }
}
