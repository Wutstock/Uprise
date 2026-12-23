using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Versagen;
using static Uprise.Core.Texte.Sprache;

namespace Uprise.Core.Wetter;

/// <summary>Zahlen für Schnee und Regen auf den Dächern (Daten/wetter.json „schnee“).</summary>
public sealed record Schneeregeln(double CmJeStunde, double HoechstensCm, double DichteKgM3, double TauenCmJeStunde,
    double TauenWarmCmJeStunde, double WarmAb, double RegenKgM2, double WarnCm, double RaeumenEuroJeMeter, double LastSchrittCm = 5)
{
    public static Schneeregeln Standard() => Datenquelle.Json<Huelle>(Datenquelle.Text("wetter.json")).Schnee;

    private sealed record Huelle(Schneeregeln Schnee);
}

/// <summary>
/// Schnee und Regen auf den Dächern (Paket Wetter, Teil C/D; DR 5.4; Norman R33 „Freigeben wie vorgeschlagen“): Bei
/// Schneefall wächst eine Schneedecke auf allen Dachflächen, über 0 °C taut sie. Dachfläche = das oberste waagerechte
/// Bauteil (Decke oder Träger) über jedem Meter. Die Last geht als Flächenlast in die Statik, wie die Nutzlast der Räume;
/// überlastete Teile warnen und brechen wie bei jeder Überlast. „Dach räumen“ nimmt allen Schnee weg.
/// </summary>
public sealed class Schneedecke : ISpielsystem
{
    private readonly Wetterdienst _wetter;
    private readonly Schneeregeln _regeln;
    private readonly Bauwerk _bw;
    private readonly Func<bool> _aktiv;
    private int _gesetzteCm = -1;
    private bool _gesetzterRegen;
    private bool _gewarnt;

    public Schneedecke(Wetterdienst wetter, Schneeregeln regeln, Bauwerk bauwerk, Func<bool> aktiv)
    {
        _wetter = wetter;
        _regeln = regeln;
        _bw = bauwerk;
        _aktiv = aktiv;
        bauwerk.Geaendert += () => _dachmeter = null;
    }

    private IReadOnlyList<(int Meter, Bauteil Dach)>? _dachmeter;

    public Schneeregeln Regeln => _regeln;

    /// <summary>Schneehöhe auf den Dächern in cm.</summary>
    public double HoeheCm { get; private set; }

    /// <summary>Regnet es gerade (Wasser auf den Dächern)?</summary>
    public bool Regen { get; private set; }

    /// <summary>Last auf einem Quadratmeter Dach in kg (Schnee + Wasser).</summary>
    public double KgJeM2 => HoeheCm / 100 * _regeln.DichteKgM3 + (Regen ? _regeln.RegenKgM2 : 0);

    public void Zuruecksetzen()
    {
        HoeheCm = 0;
        Regen = false;
        _gewarnt = false;
        _gesetzteCm = -1;
    }

    /// <summary>Beim Laden: gespeicherte Schneehöhe.</summary>
    public void Setzen(double hoeheCm)
    {
        HoeheCm = Math.Clamp(hoeheCm, 0, _regeln.HoechstensCm);
        _gewarnt = HoeheCm >= _regeln.WarnCm;
        LastenAuffrischen(erzwingen: true);
    }

    public void Fortschreiten(double stunden, List<Meldung> meldungen)
    {
        if (!_aktiv())
        {
            if (HoeheCm > 0 || Regen) Zuruecksetzen();
            return;
        }
        double jetzt = _bw.Spielminuten / 60 - stunden / 2;
        var lage = _wetter.Lage(jetzt);
        double grad = _wetter.Temperatur(jetzt);
        if (lage == Wetterlage.Schnee) HoeheCm = Math.Min(_regeln.HoechstensCm, HoeheCm + _regeln.CmJeStunde * stunden);
        else if (grad > 0) HoeheCm = Math.Max(0, HoeheCm - (grad > _regeln.WarmAb ? _regeln.TauenWarmCmJeStunde : _regeln.TauenCmJeStunde) * stunden);
        Regen = lage is Wetterlage.Regen or Wetterlage.Sturm;
        if (HoeheCm >= _regeln.WarnCm && !_gewarnt && Dachflaechen().Count > 0)
        {
            _gewarnt = true;
            meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Viel Schnee auf den Dächern ({0} cm). Oben „Dach räumen“ kostet {1}.",
                Math.Round(HoeheCm), Texte.Format.Euro(RaeumenKosten))));
        }
        if (HoeheCm < _regeln.WarnCm / 2) _gewarnt = false;
        LastenAuffrischen();
    }

    public void NachAenderung(List<Meldung> meldungen) => LastenAuffrischen(erzwingen: true);

    /// <summary>Was „Dach räumen“ gerade kostet (je Meter Dach).</summary>
    public double RaeumenKosten => Dachmeter().Count * _regeln.RaeumenEuroJeMeter;

    /// <summary>Allen Schnee von den Dächern räumen, wenn das Geld reicht.</summary>
    public bool Raeumen(Kasse kasse, out string? grund)
    {
        grund = null;
        if (HoeheCm < 0.5) { grund = T("Auf den Dächern liegt kein Schnee."); return false; }
        double kosten = RaeumenKosten;
        // Notdienst (Annahme 🟡): wird auch bei knapper Kasse gemacht, sonst könnte ein leeres Konto das Haus einstürzen lassen.
        if (kosten > 0) kasse.Buchen(Buchungsgruppe.Betrieb, T("Dach räumen"), -kosten);
        HoeheCm = 0;
        _gewarnt = false;
        LastenAuffrischen(erzwingen: true);
        return true;
    }

    /// <summary>Oberstes waagerechtes Bauteil je Meter (Meter, Bauteil). Nur über dem Boden.</summary>
    public IReadOnlyList<(int Meter, Bauteil Dach)> Dachmeter() => _dachmeter ??= DachmeterRechnen();

    private IReadOnlyList<(int Meter, Bauteil Dach)> DachmeterRechnen()
    {
        var waagerecht = _bw.Bauteile.Where(b => b.Art is BauteilArt.Decke or BauteilArt.Traeger && b.Start.Y > 0).ToList();
        if (waagerecht.Count == 0) return Array.Empty<(int, Bauteil)>();
        int bis = waagerecht.Max(b => Math.Max(b.Start.X, b.Ende.X)) / Punkt.ViertelJeMeter;
        var liste = new List<(int, Bauteil)>();
        for (int m = 0; m <= bis; m++)
        {
            int mitte = m * Punkt.ViertelJeMeter + 2;
            var oben = waagerecht.Where(b => Math.Min(b.Start.X, b.Ende.X) <= mitte && mitte <= Math.Max(b.Start.X, b.Ende.X))
                .OrderByDescending(b => b.Start.Y).ThenBy(b => b.Id).FirstOrDefault();
            if (oben is not null) liste.Add((m, oben));
        }
        return liste;
    }

    /// <summary>Verschiedene Dachflächen (Bauteile, die irgendwo ganz oben liegen).</summary>
    public IReadOnlyList<Bauteil> Dachflaechen() => Dachmeter().Select(d => d.Dach).Distinct().ToList();

    private void LastenAuffrischen(bool erzwingen = false)
    {
        // Die Statik rechnet die Schneelast in Stufen nach (Standard 5 cm = 10 kg/m²), nicht bei jedem Zentimeter: spart Rechenzeit.
        double schritt = Math.Max(1, _regeln.LastSchrittCm);
        int cm = (int)(Math.Round(HoeheCm / schritt, MidpointRounding.AwayFromZero) * schritt);
        if (!erzwingen && cm == _gesetzteCm && Regen == _gesetzterRegen) return;
        _gesetzteCm = cm;
        _gesetzterRegen = Regen;
        double kg = cm / 100.0 * _regeln.DichteKgM3 + (Regen ? _regeln.RegenKgM2 : 0);
        if (kg <= 0)
        {
            if (_bw.Wetterlasten.Count > 0) _bw.WetterlastenSetzen(Array.Empty<Testlast>());
            return;
        }
        double tonnen = kg * Materialkatalog.GebaeudetiefeMeter / 1000;
        var lasten = Dachmeter().Select(d => new Testlast(-(9_000_000 + d.Meter), new Punkt(d.Meter * Punkt.ViertelJeMeter + 2, d.Dach.Start.Y), tonnen)).ToList();
        _bw.WetterlastenSetzen(lasten);
    }
}
