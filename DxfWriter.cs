using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BAE;

/// <summary>
/// Ecriture DXF du developpe du corps. Premier jet en R12 (AC1009) : robuste,
/// lisible direct par cncKad/Metalix. Round-trip ezdxf -> R2000 (AC1015) valide.
/// Layers TolTem : DECOUPE(7) TRACAGE(6) REPERE(5) INFOS(8) COTATION(4).
/// </summary>
public static class DxfWriter
{
    public static string CorpsDxf(Model m)
    {
        var ci = CultureInfo.InvariantCulture;
        double L = m.L, P = m.P, H = m.H, R = m.Raid, REC = Model.RecArr;
        double xA = L, xB = L + P, xC = 2 * L + P, xD = 2 * L + 2 * P, xE = xD + REC, top = H + R;

        var lines = new List<(double x1, double y1, double x2, double y2, string lay)>();
        void Ln(double x1, double y1, double x2, double y2, string lay) => lines.Add((x1, y1, x2, y2, lay));

        // contour DECOUPE
        var c = new (double x, double y)[] { (0, 0), (xE, 0), (xE, H), (xD, H), (xD, top), (0, top), (0, 0) };
        for (int i = 0; i < c.Length - 1; i++) Ln(c[i].x, c[i].y, c[i + 1].x, c[i + 1].y, "DECOUPE");
        // plis verticaux + raidisseur (TRACAGE)
        foreach (var x in new[] { xA, xB, xC, xD }) Ln(x, 0, x, H, "TRACAGE");
        Ln(0, H, xD, H, "TRACAGE");

        var texts = new List<(double x, double y, double h, string s)>();
        void Tx(double x, double y, double h, string s) => texts.Add((x, y, h, s));
        Tx(L * 0.5, H * 0.5, 12, "ARRIERE");
        Tx((xA + xB) * 0.5, H * 0.5, 12, "COTE");
        Tx((xB + xC) * 0.5, H * 0.5, 12, "FACADE");
        Tx((xC + xD) * 0.5, H * 0.5, 12, "COTE");
        Tx(0, -22, 8, $"Boite a eaux - CORPS - L{L:0} P{P:0} H{H:0}");
        Tx(0, -40, 8, "Made with love by weapon666 pour TolTem");

        var layers = new (string n, int col)[]
        {
            ("DECOUPE", 7), ("TRACAGE", 6), ("REPERE", 5), ("INFOS", 8), ("COTATION", 4)
        };

        var sb = new StringBuilder();
        sb.Append("0\nSECTION\n2\nHEADER\n9\n$ACADVER\n1\nAC1009\n0\nENDSEC\n");
        sb.Append("0\nSECTION\n2\nTABLES\n0\nTABLE\n2\nLAYER\n70\n").Append(layers.Length).Append('\n');
        foreach (var (n, col) in layers)
            sb.Append("0\nLAYER\n2\n").Append(n).Append("\n70\n0\n62\n").Append(col).Append("\n6\nCONTINUOUS\n");
        sb.Append("0\nENDTAB\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n");
        foreach (var (x1, y1, x2, y2, lay) in lines)
            sb.Append("0\nLINE\n8\n").Append(lay)
              .Append("\n10\n").Append(x1.ToString(ci)).Append("\n20\n").Append(y1.ToString(ci)).Append("\n30\n0")
              .Append("\n11\n").Append(x2.ToString(ci)).Append("\n21\n").Append(y2.ToString(ci)).Append("\n31\n0\n");
        foreach (var (x, y, h, s) in texts)
            sb.Append("0\nTEXT\n8\nINFOS\n10\n").Append(x.ToString(ci)).Append("\n20\n").Append(y.ToString(ci))
              .Append("\n30\n0\n40\n").Append(h.ToString(ci)).Append("\n1\n").Append(s).Append('\n');
        sb.Append("0\nENDSEC\n0\nEOF\n");
        return sb.ToString();
    }
}
