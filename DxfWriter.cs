using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace BAE;

/// <summary>
/// Export DXF AC1015 (R2000), UN FICHIER PAR PIECE (meme principe que CoudeDev) :
///   2 pieces : base_P1_CORPS.dxf + base_P2_FOND.dxf
///   3 pieces : base_P1_CORPS.dxf + base_P2_DOSSERET.dxf + base_P3_FOND.dxf
/// DECOUPE   = contour exterieur en UNE LWPOLYLINE fermee + ouvertures (rond = CIRCLE, carre/rect = LWPOLYLINE fermee).
/// En option (annotations) : TRACAGE = plis / recouvrement, COTATION = cotes (traits + textes), INFOS = libelles + cartouche.
/// Piece posee coin bas-gauche en 0,0 ; vue face exterieure.
/// </summary>
public static class DxfWriter
{
    const string L_DECOUPE = "DECOUPE";   const int ACI_DECOUPE = 7;
    const string L_TRACAGE = "TRACAGE";   const int ACI_TRACAGE = 6;
    const string L_REPERE = "REPERE";     const int ACI_REPERE = 5;
    const string L_INFOS = "INFOS";       const int ACI_INFOS = 8;
    const string L_COTATION = "COTATION"; const int ACI_COTATION = 4;

    static readonly Regex PartSuffix = new(@"_P\d+_[A-Z0-9]+$", RegexOptions.IgnoreCase);

    /// <summary>Chemins des fichiers qui seront ecrits a partir du nom choisi.</summary>
    public static List<string> PartPaths(string chosenPath, List<FlatPart> parts)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(chosenPath)) ?? ".";
        string bn = PartSuffix.Replace(Path.GetFileNameWithoutExtension(chosenPath), "");
        var l = new List<string>();
        for (int i = 0; i < parts.Count; i++) l.Add(Path.Combine(dir, $"{bn}_P{i + 1}_{parts[i].Tag}.dxf"));
        return l;
    }

    /// <summary>Ecrit un DXF par piece. Renvoie les chemins ecrits.</summary>
    public static List<string> WriteParts(string chosenPath, Model m, bool annotations)
    {
        var parts = m.BuildParts();
        var paths = PartPaths(chosenPath, parts);
        for (int i = 0; i < parts.Count; i++)
            File.WriteAllText(paths[i], BuildPart(m, parts[i], i + 1, parts.Count, annotations), new UTF8Encoding(false));
        return paths;
    }

    public static string BuildPart(Model m, FlatPart p, int no, int count, bool annotations)
        => new Writer().Build(m, p, no, count, annotations);

    // Textes DXF en ASCII pur (Ø -> %%c, ° -> %%d, accents retires) : lisibles partout.
    static string Ascii(string s)
    {
        s = s.Replace("Ø", "%%c").Replace("°", "%%d").Replace("×", "x");
        var sb = new StringBuilder();
        foreach (char ch in s.Normalize(NormalizationForm.FormD))
        {
            if (ch < 128) sb.Append(ch);
            else if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append('?');
        }
        return sb.ToString();
    }

    sealed class Writer
    {
        static readonly CultureInfo C = CultureInfo.InvariantCulture;
        readonly StringBuilder s = new();
        int handle = 0x100;
        string Hx() => (++handle).ToString("X", C);
        static string F(double v) => v.ToString("0.######", C);
        void P(int code, string val) { s.Append(code.ToString(C)).Append('\n').Append(val).Append('\n'); }
        void P(int code, double val) => P(code, F(val));
        void P(int code, int val) => P(code, val.ToString(C));

        void LayerRec(string name, int color)
        {
            P(0, "LAYER"); P(5, Hx()); P(100, "AcDbSymbolTableRecord"); P(100, "AcDbLayerTableRecord");
            P(2, name); P(70, 0); P(62, color); P(6, "CONTINUOUS");
        }
        void Line(string layer, double x1, double y1, double x2, double y2)
        {
            P(0, "LINE"); P(5, Hx()); P(100, "AcDbEntity"); P(8, layer); P(100, "AcDbLine");
            P(10, x1); P(20, y1); P(30, 0.0); P(11, x2); P(21, y2); P(31, 0.0);
        }
        // UN contour ferme continu : LWPOLYLINE (segments droits).
        void Poly(string layer, IReadOnlyList<(double x, double y)> pts)
        {
            P(0, "LWPOLYLINE"); P(5, Hx()); P(100, "AcDbEntity"); P(8, layer); P(100, "AcDbPolyline");
            P(90, pts.Count); P(70, 1);
            foreach (var q in pts) { P(10, q.x); P(20, q.y); }
        }
        void Circle(string layer, double cx, double cy, double r)
        {
            P(0, "CIRCLE"); P(5, Hx()); P(100, "AcDbEntity"); P(8, layer); P(100, "AcDbCircle");
            P(10, cx); P(20, cy); P(30, 0.0); P(40, r);
        }
        /// <summary>align : 0 = gauche, 1 = centre (point = milieu de la ligne de base), 2 = droite.</summary>
        void Text(string layer, double x, double y, string txt, double h, int align = 0, double rot = 0)
        {
            P(0, "TEXT"); P(5, Hx()); P(100, "AcDbEntity"); P(8, layer); P(100, "AcDbText");
            P(10, x); P(20, y); P(30, 0.0); P(40, h); P(1, Ascii(txt));
            if (rot != 0) P(50, rot);
            if (align != 0) { P(72, align == 1 ? 1 : 2); P(11, x); P(21, y); P(31, 0.0); }
            P(100, "AcDbText");
        }

        public string Build(Model m, FlatPart p, int no, int count, bool annot)
        {
            // ---- HEADER ----
            P(0, "SECTION"); P(2, "HEADER");
            P(9, "$ACADVER"); P(1, "AC1015");
            P(9, "$INSUNITS"); P(70, 4);
            P(9, "$HANDSEED"); P(5, "FFFFF");
            P(0, "ENDSEC");

            // ---- TABLES ----
            P(0, "SECTION"); P(2, "TABLES");
            P(0, "TABLE"); P(2, "LTYPE"); P(5, Hx()); P(100, "AcDbSymbolTable"); P(70, 1);
            P(0, "LTYPE"); P(5, Hx()); P(100, "AcDbSymbolTableRecord"); P(100, "AcDbLinetypeTableRecord");
            P(2, "CONTINUOUS"); P(70, 0); P(3, "Solid line"); P(72, 65); P(73, 0); P(40, 0.0);
            P(0, "ENDTAB");
            P(0, "TABLE"); P(2, "LAYER"); P(5, Hx()); P(100, "AcDbSymbolTable"); P(70, annot ? 5 : 1);
            LayerRec(L_DECOUPE, ACI_DECOUPE);
            if (annot)
            {
                LayerRec(L_TRACAGE, ACI_TRACAGE); LayerRec(L_REPERE, ACI_REPERE);
                LayerRec(L_INFOS, ACI_INFOS); LayerRec(L_COTATION, ACI_COTATION);
            }
            P(0, "ENDTAB");
            P(0, "ENDSEC");

            // ---- BLOCKS ----
            P(0, "SECTION"); P(2, "BLOCKS");
            foreach (var bn in new[] { "*Model_Space", "*Paper_Space" })
            {
                P(0, "BLOCK"); P(5, Hx()); P(100, "AcDbEntity"); P(8, "0"); P(100, "AcDbBlockBegin");
                P(2, bn); P(70, 0); P(10, 0.0); P(20, 0.0); P(30, 0.0); P(3, bn); P(1, "");
                P(0, "ENDBLK"); P(5, Hx()); P(100, "AcDbEntity"); P(8, "0"); P(100, "AcDbBlockEnd");
            }
            P(0, "ENDSEC");

            // ---- ENTITIES ----
            P(0, "SECTION"); P(2, "ENTITIES");

            // piece posee coin bas-gauche (encombrement decoupe) en 0,0
            double minX = 1e18, minY = 1e18;
            foreach (var q in p.Contour) { minX = Math.Min(minX, q.x); minY = Math.Min(minY, q.y); }
            double ox = -minX, oy = -minY;

            // --- DECOUPE : contour (1 seule entite) + ouvertures ---
            var cont = new List<(double, double)>();
            foreach (var q in p.Contour) cont.Add((q.x + ox, q.y + oy));
            Poly(L_DECOUPE, cont);
            foreach (var h in p.Holes)
            {
                double cx = h.Cx + ox, cy = h.Cy + oy;
                if (h.Round) Circle(L_DECOUPE, cx, cy, h.W / 2);
                else
                {
                    double x0 = cx - h.W / 2, x1 = cx + h.W / 2, y0 = cy - h.H / 2, y1 = cy + h.H / 2;
                    Poly(L_DECOUPE, new List<(double, double)> { (x0, y0), (x1, y0), (x1, y1), (x0, y1) });
                }
            }

            if (annot)
            {
                // plis / recouvrement
                foreach (var l in p.Lines) Line(L_TRACAGE, l.A.X + ox, l.A.Y + oy, l.B.X + ox, l.B.Y + oy);

                // cotes
                foreach (var d in p.Dims) Line(L_COTATION, d.A.X + ox, d.A.Y + oy, d.B.X + ox, d.B.Y + oy);
                foreach (var t in p.DimTexts) Text(L_COTATION, t.P.X + ox, t.P.Y + oy, t.T, 5, t.Align, t.Rot);

                // libelles
                foreach (var n in p.Notes) Text(L_INFOS, n.P.X + ox, n.P.Y + oy, n.T, 6, n.Align, n.Rot);

                // cartouche sous la piece (sous la cote la plus basse)
                double low = 0;
                foreach (var d in p.Dims) low = Math.Min(low, Math.Min(d.A.Y, d.B.Y));
                foreach (var n in p.Notes) low = Math.Min(low, n.P.Y);
                double ys = low + oy - 16;
                Text(L_INFOS, 0, ys, $"P{no}/{count}  {p.Name}", 7);
                Text(L_INFOS, 0, ys - 11, $"Boite a eaux BAE  L{m.L:0} x l{m.P:0} x H{m.H:0}  raid. {m.Raid:0}  -  {(m.Back3 ? "3 pieces (dosseret separe)" : "2 pieces (corps + fond)")}", 5);
                Text(L_INFOS, 0, ys - 20, "Made with love by weapon666 pour TolTem", 4);
            }

            P(0, "ENDSEC"); P(0, "EOF");
            return s.ToString();
        }
    }
}
