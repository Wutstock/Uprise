using Godot;
using Uprise.Core;
using Uprise.Core.Geld;
using Uprise.Core.Statik;
using Uprise.Core.Versorgung;
using Uprise.Core.Welt;

namespace Uprise.Darstellung;

/// <summary>
/// Farben der Turmübersicht je Ansicht (Paket Minikarte Teil A): dieselbe Bedeutung wie im großen Bild, nur als Kästchen.
/// Reine Funktionen; null = gewöhnliche Farben.
/// </summary>
internal static class Turmfarben
{
    private static readonly Color Gut = new("3a9a4a");
    private static readonly Color Schlecht = new("c0392b");
    private static readonly Color Ruhend = new("8a8278");

    /// <param name="einfaerbung">Lärm, Wärme und Nähe: dieselbe Funktion wie im großen Bild.</param>
    public static Uebersichtsfarben? Fuer(Ansicht ansicht, Spielwelt w, Statikergebnis? statik, Func<Raum, (Color Farbe, string Text)?>? einfaerbung)
    {
        switch (ansicht)
        {
            case Ansicht.Normal:
                return null;
            case Ansicht.Statik:
                return new Uebersichtsfarben(_ => Ruhend, b => statik?.Fuer(b.Id) is { AufDemBoden: false } t ? BauAnsicht.FarbeVon(BauAnsicht.StufeVon(t.Auslastung)) : null);
            case Ansicht.Geld:
                var geld = Raumbilanz.Heute(w);
                return new Uebersichtsfarben(r => geld.TryGetValue(r.Id, out double e) ? e < 0 ? Schlecht : Gut : Ruhend, _ => null);
            case Ansicht.Zustand:
                return new Uebersichtsfarben(r => BauAnsicht.Zustandsfarbe(r.Kaputt ? 0 : r.Zustand),
                    b => b.IstFundament ? null : BauAnsicht.Zustandsfarbe(w.Bauwerk.ZustandVon(b.Id)));
            case Ansicht.Versorgung:
                return new Uebersichtsfarben(r => Versorgt(w, r), _ => null);
            default:
                return new Uebersichtsfarben(r => einfaerbung?.Invoke(r)?.Farbe, _ => null);
        }
    }

    /// <summary>Grün = Strom, Wasser und Wärme kommen an, Rot = etwas fehlt, Grau = Raum braucht nichts.</summary>
    private static Color Versorgt(Spielwelt w, Raum r)
    {
        var medien = new[] { Medium.Strom, Medium.Wasser, Medium.Waerme }.Where(m => w.Versorgung.Bedarf(r, m) > 0).ToList();
        if (!r.Benutzbar || medien.Count == 0) return Ruhend;
        return medien.Any(m => w.Versorgung.FehltWeil(r, m) is not null) ? Schlecht : Gut;
    }
}
