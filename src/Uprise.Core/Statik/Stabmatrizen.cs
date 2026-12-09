namespace Uprise.Core.Statik;

/// <summary>Steifigkeit und Ersatzlasten eines biegesteifen Stabs (ebenes Stabwerk, 3 Freiheitsgrade je Knoten).</summary>
internal static class Stabmatrizen
{
    public static void LokaleSteifigkeit(Stab s, double[,] k)
    {
        double l = s.L, ea = s.E * s.Q.FlaecheM2, ei = s.E * s.Q.TraegheitM4;
        double a = ea / l, b = 12 * ei / (l * l * l), c = 6 * ei / (l * l), d = 4 * ei / l, e = 2 * ei / l;
        Array.Clear(k);
        k[0, 0] = a; k[0, 3] = -a; k[3, 0] = -a; k[3, 3] = a;
        k[1, 1] = b; k[1, 2] = c; k[1, 4] = -b; k[1, 5] = c;
        k[2, 1] = c; k[2, 2] = d; k[2, 4] = -c; k[2, 5] = e;
        k[4, 1] = -b; k[4, 2] = -c; k[4, 4] = b; k[4, 5] = -c;
        k[5, 1] = c; k[5, 2] = e; k[5, 4] = -c; k[5, 5] = d;
    }

    /// <summary>Steifigkeit in Weltrichtung (Tᵀ·k·T) in geschlossener Form, ohne Zwischenspeicher.</summary>
    public static void GlobaleSteifigkeit(Stab s, double[,] kg)
    {
        double l = s.L, ea = s.E * s.Q.FlaecheM2, ei = s.E * s.Q.TraegheitM4;
        double x = ea / l, y1 = 12 * ei / (l * l * l), y2 = 6 * ei / (l * l), y3 = 4 * ei / l, y4 = 2 * ei / l;
        double c = s.C, sn = s.S;
        double k11 = x * c * c + y1 * sn * sn, k12 = (x - y1) * c * sn, k22 = x * sn * sn + y1 * c * c;
        double k13 = -y2 * sn, k23 = y2 * c;
        double[] zeile0 = { k11, k12, k13, -k11, -k12, k13 };
        double[] zeile1 = { k12, k22, k23, -k12, -k22, k23 };
        double[] zeile2 = { k13, k23, y3, -k13, -k23, y4 };
        double[] zeile3 = { -k11, -k12, -k13, k11, k12, -k13 };
        double[] zeile4 = { -k12, -k22, -k23, k12, k22, -k23 };
        double[] zeile5 = { k13, k23, y4, -k13, -k23, y3 };
        var zeilen = new[] { zeile0, zeile1, zeile2, zeile3, zeile4, zeile5 };
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 6; j++)
                kg[i, j] = zeilen[i][j];
    }

    /// <summary>Ersatzlasten der gleichmaessigen Last an den Stabenden (lokal oder in Weltrichtung).</summary>
    public static void AequivalenteLasten(Stab s, double[] p, bool global)
    {
        double l = s.L;
        p[0] = s.Px * l / 2; p[1] = s.Py * l / 2; p[2] = s.Py * l * l / 12;
        p[3] = s.Px * l / 2; p[4] = s.Py * l / 2; p[5] = -s.Py * l * l / 12;
        if (!global) return;
        for (int o = 0; o < 6; o += 3)
        {
            double u = p[o], v = p[o + 1];
            p[o] = s.C * u - s.S * v;
            p[o + 1] = s.S * u + s.C * v;
        }
    }
}
