using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BAE;

/// <summary>
/// Export DXF. FlatDxf sort le flan complet (corps desangle + trous + fond encoche + EP + dosseret)
/// a partir de Model.BuildFlat, en mappant chaque categorie sur un layer TolTem.
/// R12 (AC1009) : robuste, lisible cncKad/Metalix. Round-trip ezdxf -> R2000 valide.
/// </summary>
public static class DxfWriter
{
    private static readonly (string n, int col)[] Layers =
    {
        ("DECOUPE", 7), ("TRACAGE", 6), ("REPERE", 5), ("INFOS", 8), ("COTATION", 4)
    };

    // categorie -> layer
    private static string LayerOf(Cat c) => c switch
    {
        Cat.Raid => "TRACAGE",   // plis (verticaux, raidisseur, tombees)
        Cat.Rec  => "TRACAGE",   // pli de recouvrement
        Cat.Cote => "INFOS",     // libelles
        _        => "DECOUPE",   // Corps, TP, EP, Arr = contours a decouper
    };

    private static string Clean(string s) =>
        s.Replace('\u00D7', 'x').Replace("\u00B0", "").Replace('\u00D8', 'O');

    /// <summary>Flan complet (vue a plat) en DXF.</summary>
    public static string FlatDxf(Model m)
    {
        var ci = CultureInfo.InvariantCulture;
        var segs = new List<Seg>();
        var notes = new List<Note>();
        m.BuildFlat(segs, notes);

        var sb = new StringBuilder();
        sb.Append("0\nSECTION\n2\nHEADER\n9\n$ACADVER\n1\nAC1009\n0\nENDSEC\n");
        sb.Append("0\nSECTION\n2\nTABLES\n0\nTABLE\n2\nLAYER\n70\n").Append(Layers.Length).Append('\n');
        foreach (var (n, col) in Layers)
            sb.Append("0\nLAYER\n2\n").Append(n).Append("\n70\n0\n62\n").Append(col).Append("\n6\nCONTINUOUS\n");
        sb.Append("0\nENDTAB\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n");

        foreach (var s in segs)
            sb.Append("0\nLINE\n8\n").Append(LayerOf(s.C))
              .Append("\n10\n").Append(s.A.X.ToString(ci)).Append("\n20\n").Append(s.A.Y.ToString(ci)).Append("\n30\n0")
              .Append("\n11\n").Append(s.B.X.ToString(ci)).Append("\n21\n").Append(s.B.Y.ToString(ci)).Append("\n31\n0\n");

        foreach (var nt in notes)
            sb.Append("0\nTEXT\n8\nINFOS\n10\n").Append(nt.P.X.ToString(ci)).Append("\n20\n").Append(nt.P.Y.ToString(ci))
              .Append("\n30\n0\n40\n8\n1\n").Append(Clean(nt.T)).Append('\n');

        sb.Append("0\nTEXT\n8\nINFOS\n10\n0\n20\n-35\n30\n0\n40\n8\n1\nBoite a eaux BAE - L")
          .Append(m.L.ToString(ci)).Append(" P").Append(m.P.ToString(ci)).Append(" H").Append(m.H.ToString(ci)).Append('\n');
        sb.Append("0\nTEXT\n8\nINFOS\n10\n0\n20\n-50\n30\n0\n40\n8\n1\nMade with love by weapon666 pour TolTem\n");
        sb.Append("0\nENDSEC\n0\nEOF\n");
        return sb.ToString();
    }
}
