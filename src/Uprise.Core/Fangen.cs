namespace Uprise.Core;

/// <summary>Woran ein Punkt eingerastet ist (fuer die Anzeige).</summary>
public enum FangArt
{
    Raster,
    Hilfslinie,
    AufBauteil,
    Endpunkt,
}

/// <summary>Eine Hilfslinie durch den Endpunkt eines bestehenden Teils.</summary>
public readonly record struct Hilfslinie(bool Senkrecht, int Wert, Punkt Bezug);

public readonly record struct Fangergebnis(Punkt Punkt, FangArt Art, IReadOnlyList<Hilfslinie> Hilfslinien);

/// <summary>
/// Fangen an bestehende Teile und Hilfslinien (Norman 08.12.2026: „Hilfslinien und ein Snappen zu bestehenden Teilen“).
/// Reihenfolge: Endpunkt eines Teils, Punkt auf einem Teil, Hilfslinie durch einen Endpunkt, Raster.
/// Wände bleiben auf dem 1-m-Raster.
/// </summary>
public static class Fangen
{
    /// <summary>Punkt fuer den Beginn eines Bauteils.</summary>
    public static Fangergebnis Start(Bauwerk bauwerk, BauteilArt art, double x, double y, double radiusMeter) =>
        Finde(bauwerk, art, x, y, radiusMeter, null);

    /// <summary>Endpunkt beim Ziehen: bleibt auf der Linie des Starts (senkrecht bzw. waagerecht).</summary>
    public static Fangergebnis Ende(Bauwerk bauwerk, BauteilArt art, Punkt start, double x, double y, double radiusMeter) =>
        Finde(bauwerk, art, x, y, radiusMeter, start);

    private static Fangergebnis Finde(Bauwerk bauwerk, BauteilArt art, double x, double y, double radiusMeter, Punkt? start)
    {
        int schritt = Raster.Schritt(art);
        bool senkrecht = Bauteil.IstSenkrechteArt(art);
        double r = radiusMeter * Punkt.ViertelJeMeter;
        double mx = x * Punkt.ViertelJeMeter, my = y * Punkt.ViertelJeMeter;
        // Beim Ziehen ist eine Koordinate durch den Start festgelegt.
        if (start is { } s)
        {
            if (senkrecht) mx = s.X;
            else my = s.Y;
        }
        bool Passt(Punkt p) => p.X % schritt == 0 && p.Y % schritt == 0 && Raster.ImBaugelaende(p)
            && (start is not { } st || (senkrecht ? p.X == st.X : p.Y == st.Y));
        double Abstand(Punkt p) => Math.Sqrt((p.X - mx) * (p.X - mx) + (p.Y - my) * (p.Y - my));

        var teile = bauwerk.Bauteile.Where(b => !b.IstWindverband).ToList(); // an Streben rastet nichts ein
        // Die Installationswand rastet frei auf 0,5 m und nur an Stockwerkshöhen, nicht auf Wände/Decken-Enden:
        // sonst landet sie immer auf der Wand statt direkt daneben (T-88).
        bool frei = art == BauteilArt.Installationswand;

        // 0. Stuetzen und Waende an der sichtbaren Unterkante einer Decke rasten auf die Deckenlinie (T-119).
        if (senkrecht && !frei && Deckenanschluss.Linie(teile, mx, my) is { } deckenLinie)
        {
            var dp = new Punkt(start?.X ?? Runde(mx, schritt), deckenLinie);
            if (Passt(dp)) return new Fangergebnis(dp, FangArt.AufBauteil, Array.Empty<Hilfslinie>());
        }

        // 1. Endpunkte
        var endpunkt = teile.SelectMany(b => new[] { b.Start, b.Ende })
            .Where(p => !frei && Passt(p) && Abstand(p) <= r)
            .OrderBy(Abstand).Cast<Punkt?>().FirstOrDefault();
        if (endpunkt is { } ep) return new Fangergebnis(ep, FangArt.Endpunkt, Array.Empty<Hilfslinie>());

        // 2. Auf einem Teil (senkrecht projiziert, auf das Raster der Bauteilart)
        Punkt? aufTeil = null;
        double besterAbstand = double.MaxValue;
        foreach (var b in frei ? new List<Bauteil>() : teile)
        {
            Punkt kandidat = b.IstSenkrecht
                ? new Punkt(b.Start.X, Runde(Math.Clamp(my, b.Start.Y, b.Ende.Y), schritt))
                : new Punkt(Runde(Math.Clamp(mx, b.Start.X, b.Ende.X), schritt), b.Start.Y);
            if (!b.Enthaelt(kandidat) || !Passt(kandidat)) continue;
            double d = Abstand(kandidat);
            if (d <= r && d < besterAbstand)
            {
                besterAbstand = d;
                aufTeil = kandidat;
            }
        }
        if (aufTeil is { } at) return new Fangergebnis(at, FangArt.AufBauteil, Array.Empty<Hilfslinie>());

        // 3. Hilfslinien durch Endpunkte, sonst Raster
        int gx = start is { } s1 && senkrecht ? s1.X : Runde(mx, schritt);
        int gy = start is { } s2 && !senkrecht ? s2.Y : RundeY(my, schritt, art);
        var linien = new List<Hilfslinie>();
        if (!frei && !(start is not null && senkrecht))
        {
            var naechst = teile.SelectMany(b => new[] { b.Start, b.Ende })
                .Where(p => p.X % schritt == 0 && Math.Abs(p.X - mx) <= r)
                .OrderBy(p => Math.Abs(p.X - mx)).Cast<Punkt?>().FirstOrDefault();
            if (naechst is { } n) { gx = n.X; linien.Add(new Hilfslinie(true, n.X, n)); }
        }
        if (!(start is not null && !senkrecht))
        {
            var naechst = teile.SelectMany(b => new[] { b.Start, b.Ende })
                .Where(p => p.Y > 0 && p.Y % schritt == 0 && Math.Abs(p.Y - my) <= r) // Bodenlinie braucht keine Hilfslinie
                .OrderBy(p => Math.Abs(p.Y - my)).Cast<Punkt?>().FirstOrDefault();
            if (naechst is { } n) { gy = n.Y; linien.Add(new Hilfslinie(false, n.Y, n)); }
        }
        var punkt = new Punkt(Math.Clamp(gx, 0, Raster.MaxX), Math.Clamp(gy, 0, Raster.MaxY));
        return new Fangergebnis(punkt, linien.Count > 0 ? FangArt.Hilfslinie : FangArt.Raster, linien);
    }

    private static int Runde(double viertel, int schritt) =>
        (int)Math.Round(viertel / schritt, MidpointRounding.AwayFromZero) * schritt;

    private static int RundeY(double viertel, int schritt, BauteilArt art)
    {
        // Decken springen weiter bevorzugt auf Stockwerkslinien (Bauplan 3).
        var p = Raster.Einrasten(0, viertel / Punkt.ViertelJeMeter, art);
        return art == BauteilArt.Decke ? p.Y : Runde(viertel, schritt);
    }
}
