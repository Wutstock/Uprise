using static Uprise.Core.Texte.Sprache;
using Uprise.Core.Versagen;

namespace Uprise.Core.Spezialisierung;

/// <summary>Gästenächte eines Tages je Gästeklasse (eine belegte Zimmernacht = 1, Annahme S-1).</summary>
public sealed record Profiltag(int Tag, IReadOnlyDictionary<string, int> Naechte)
{
    public int Summe => Naechte.Values.Sum();
}

/// <summary>Was gespeichert wird: Profil, Stufe, Tage unter der Haltegrenze und die Tageswerte des Fensters.</summary>
public sealed record Profilstand(string? Profil, int Stufe, int TageUnter, IReadOnlyList<Profiltag> Tage);

/// <summary>
/// Paket „Spezialisierung“ (Norman R34/R35, 24.12.2026; OF-090): zählt um Mitternacht die Gästenächte je Gästeklasse,
/// rechnet den Anteil über die letzten 7 Tage und vergibt daraus ein Profil (Herberge, Gasthaus) mit Stufe Bronze/Silber/Gold.
/// Fällt der Anteil unter die Haltegrenze, läuft eine Schonfrist mit Warnung; danach ist das Profil weg. Die Wirkungen
/// (Boni und der kleine Nachteil für die andere Klasse) gibt er als Faktoren heraus; die Spielwelt hängt sie an Anreise,
/// Betriebskosten, Zahlungsbereitschaft, Ruf und Forschung. Ohne Godot, Werte in <c>Daten/spezialisierung.json</c>.
/// </summary>
public sealed class Profilwaechter
{
    private readonly List<Profiltag> _tage = new();

    public Profilwaechter(Spezialisierungsregeln regeln) => Regeln = regeln;

    public Spezialisierungsregeln Regeln { get; }

    /// <summary>Das erreichte Profil oder null.</summary>
    public Profilart? Profil { get; private set; }

    /// <summary>1 Bronze, 2 Silber, 3 Gold; 0 ohne Profil.</summary>
    public int Stufe { get; private set; }

    /// <summary>Wie viele Tage in Folge der Anteil schon unter der Haltegrenze liegt (0 = alles gut).</summary>
    public int TageUnter { get; private set; }

    /// <summary>Verbleibende Tage der Schonfrist, null ohne Gefahr.</summary>
    public int? Schonfrist => Profil is not null && TageUnter > 0 ? Regeln.SchonfristTage - TageUnter + 1 : null;

    public IReadOnlyList<Profiltag> Tage => _tage;

    /// <summary>Genug Tage gemessen? Vorher gibt es kein Profil (Annahme S-2).</summary>
    public bool GenugTage => _tage.Count >= Regeln.Tage;

    public string? StufenName => Stufe > 0 ? Regeln.Stufen[Stufe - 1].Name : null;

    public event Action? Geaendert;

    /// <summary>Anteil dieser Gästeklasse an den Nächten im Fenster (0 bis 1).</summary>
    public double Anteil(string klasse)
    {
        int summe = _tage.Sum(t => t.Summe);
        return summe == 0 ? 0 : _tage.Sum(t => t.Naechte.GetValueOrDefault(klasse)) / (double)summe;
    }

    /// <summary>Durchschnittlich belegte Zimmer je Nacht im Fenster.</summary>
    public double ZimmerSchnitt => _tage.Count == 0 ? 0 : _tage.Average(t => t.Summe);

    /// <summary>Höchste Stufe, die diese Klasse gerade erfüllt (0 = keine).</summary>
    public int ErfuellteStufe(string klasse)
    {
        if (!GenugTage) return 0;
        double anteil = Anteil(klasse), zimmer = ZimmerSchnitt;
        int stufe = 0;
        for (int i = 0; i < Regeln.Stufen.Count; i++)
            if (anteil + 1e-9 >= Regeln.Stufen[i].Anteil && zimmer + 1e-9 >= Regeln.Stufen[i].Zimmer) stufe = i + 1;
        return stufe;
    }

    /// <summary>Um Mitternacht: Nächte von gestern eintragen, Profil und Stufe neu bewerten, Meldungen schreiben.</summary>
    public void Tagesabschluss(int tag, IReadOnlyDictionary<string, int> naechte, List<Meldung> meldungen)
    {
        _tage.Add(new Profiltag(tag, new Dictionary<string, int>(naechte)));
        _tage.RemoveAll(t => t.Tag <= tag - Regeln.Tage);
        if (Profil is { } p) Halten(p, meldungen);
        if (Profil is null) Suchen(meldungen);
        Geaendert?.Invoke();
    }

    private void Halten(Profilart p, List<Meldung> meldungen)
    {
        if (Anteil(p.Klasse) + 1e-9 >= Regeln.HaltenAb)
        {
            if (TageUnter > 0) meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Profil „{0}“ gehalten: Der Anteil ist wieder hoch genug.", p.Name)));
            TageUnter = 0;
            int neu = Math.Max(1, ErfuellteStufe(p.Klasse));
            if (neu > Stufe) meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Profil „{0}“ steigt auf: jetzt {1}.", p.Name, Regeln.Stufen[neu - 1].Name)));
            else if (neu < Stufe) meldungen.Add(new Meldung(Meldungsart.Warnung, T("Profil „{0}“ sinkt auf {1}.", p.Name, Regeln.Stufen[neu - 1].Name)));
            Stufe = neu;
            return;
        }
        TageUnter++;
        if (TageUnter > Regeln.SchonfristTage)
        {
            meldungen.Add(new Meldung(Meldungsart.Warnung, T("Profil „{0}“ verloren: zu wenige passende Gäste. Die Boni sind weg.", p.Name)));
            Profil = null;
            Stufe = 0;
            TageUnter = 0;
            return;
        }
        meldungen.Add(new Meldung(Meldungsart.Warnung, T("Profil „{0}“ in Gefahr: nur noch {1} % passende Gäste. Noch {2} Tage, dann ist es weg.",
            p.Name, (int)Math.Round(Anteil(p.Klasse) * 100), Schonfrist ?? 0)));
    }

    private void Suchen(List<Meldung> meldungen)
    {
        foreach (var p in Regeln.Profile)
        {
            int stufe = ErfuellteStufe(p.Klasse);
            if (stufe == 0) continue;
            Profil = p;
            Stufe = stufe;
            TageUnter = 0;
            meldungen.Add(new Meldung(Meldungsart.Hinweis, T("Dein Haus ist jetzt bekannt als „{0}“ ({1}). Das bringt Boni, solange du dabei bleibst.",
                p.Name, Regeln.Stufen[stufe - 1].Name)));
            return;
        }
    }

    /// <summary>„Noch 4 % bis Silber“ (bzw. Zimmer), null ohne nächste Stufe.</summary>
    public string? BisZurNaechstenStufe()
    {
        var klasse = Profil?.Klasse ?? Regeln.Profile.OrderByDescending(p => Anteil(p.Klasse)).FirstOrDefault()?.Klasse;
        if (klasse is null || Stufe >= Regeln.Stufen.Count) return null;
        var ziel = Regeln.Stufen[Stufe];
        int prozent = (int)Math.Ceiling((ziel.Anteil - Anteil(klasse)) * 100 - 1e-9);
        int zimmer = (int)Math.Ceiling(ziel.Zimmer - ZimmerSchnitt - 1e-9);
        if (!GenugTage) return T("Noch {0} Tage messen, dann zählt das Profil.", Regeln.Tage - _tage.Count);
        if (prozent > 0 && zimmer > 0) return T("Noch {0} % und {1} Zimmer bis {2}", prozent, zimmer, ziel.Name);
        if (prozent > 0) return T("Noch {0} % bis {1}", prozent, ziel.Name);
        if (zimmer > 0) return T("Noch {0} belegte Zimmer im Schnitt bis {1}", zimmer, ziel.Name);
        return null;
    }

    // ---- Wirkungen (alle 1 bzw. 0 ohne Profil) ----

    private double Wert(Func<Profilart, IReadOnlyList<double>> liste) => Profil is { } p && Stufe > 0 ? liste(p)[Stufe - 1] : 0;

    /// <summary>Faktor auf die Gäste je Bus (Annahme S-3: mehr Gäste je Bus, nicht mehr Busse).</summary>
    public double BusFaktor => 1 + Wert(p => p.Busse);

    /// <summary>Kleiner Nachteil (R34-2): Gäste der anderen Klassen kommen etwas seltener.</summary>
    public double Klassenfaktor(string klasse) => Profil is { } p && klasse != p.Klasse && Regeln.ZurKlasse(klasse) is not null ? 1 - Regeln.Nachteil : 1; // G-3: nur Rucksack/Standard

    /// <summary>Faktor auf Wartung und Verbrauch eines Raums dieser Art.</summary>
    public double Unterhaltsfaktor(string raumart) => Profil is { } p && raumart == p.UnterhaltRaumart ? 1 - Wert(q => q.Unterhalt) : 1;

    /// <summary>Faktor auf die Zahlungsbereitschaft aller Gäste.</summary>
    public double Bereitschaft => 1 + Wert(p => p.Bereitschaft);

    /// <summary>Zuschlag auf den Ruf.</summary>
    public double Ruf => Wert(p => p.Ruf);

    /// <summary>Faktor auf das Forschungstempo in diesem Thema.</summary>
    public double Forschungsfaktor(string thema) => Profil is { } p && thema == p.Thema ? 1 + Wert(q => q.Forschung) : 1;

    /// <summary>Was das Profil gerade bringt, als kurze Texte (für Firmendaten und Tooltip).</summary>
    /// <param name="themaName">Name eines Forschungsthemas zur Id.</param>
    /// <param name="klassenName">Mehrzahl einer Gästeklasse zur Id.</param>
    public IEnumerable<string> Wirkungen(Func<string, string> themaName, Func<string, string> klassenName)
    {
        if (Profil is not { } p || Stufe == 0) yield break;
        static int Pz(double x) => (int)Math.Round(x * 100);
        if (Wert(q => q.Busse) > 0) yield return T("Busse bringen +{0} % Gäste", Pz(Wert(q => q.Busse)));
        if (Wert(q => q.Unterhalt) > 0) yield return T("Unterhalt einfacher Zimmer −{0} %", Pz(Wert(q => q.Unterhalt)));
        if (Wert(q => q.Bereitschaft) > 0) yield return T("Zahlungsbereitschaft +{0} %", Pz(Wert(q => q.Bereitschaft)));
        if (Wert(q => q.Ruf) > 0) yield return T("Ruf +{0}", Wert(q => q.Ruf).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")));
        if (Wert(q => q.Forschung) > 0) yield return T("Forschung „{0}“ +{1} %", themaName(p.Thema), Pz(Wert(q => q.Forschung)));
        foreach (var k in Regeln.Profile.Where(q => q.Klasse != p.Klasse))
            yield return T("{0} kommen {1} % seltener", klassenName(k.Klasse), Pz(Regeln.Nachteil));
    }

    // ---- Speichern ----

    public Profilstand Stand() => new(Profil?.Id, Stufe, TageUnter, _tage.ToList());

    public void Laden(Profilstand? stand)
    {
        _tage.Clear();
        Profil = null;
        Stufe = 0;
        TageUnter = 0;
        if (stand is not null)
        {
            _tage.AddRange(stand.Tage);
            Profil = stand.Profil is null ? null : Regeln.Finde(stand.Profil);
            Stufe = Profil is null ? 0 : Math.Clamp(stand.Stufe, 1, Regeln.Stufen.Count);
            TageUnter = Profil is null ? 0 : stand.TageUnter;
        }
        Geaendert?.Invoke();
    }
}
