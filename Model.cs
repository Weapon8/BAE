using System;
using System.Collections.Generic;
using System.Text;

namespace BAE;

/// <summary>
/// Modele parametrique de la boite a eaux (corps + trop-plein + EP + arriere).
///
/// Reperes :
///  - gauche / droite = vus DE FACE (cote facade), partout (3D, saisie, impression).
///  - Placement d'une ouverture : preset (gauche/centre/droite...) ou PERSO = cote depuis un cote au choix,
///    prise au BORD ou a l'AXE de l'ouverture.
///      EP     : cote depuis le COTE PLIE du fond (ligne de pli de la tombee).
///               ex. 40 au bord depuis l'arriere -> sur le flan : 25 (tombee) + 40 = 65 au bord, 65 + D/2 a l'axe.
///      TP/ARR : cote depuis l'arete pliee du panneau (coin de la boite), en bas depuis le pied, en haut depuis le pli du raidisseur.
///  - Vues a plat = FACE EXTERIEURE visible : facade gauche a gauche ; fond vu de dessous (arriere en bas) ;
///    arriere / dosseret vus de derriere (gauche de la boite a DROITE du panneau).
/// </summary>
public class Model
{
    // ----- corps -----
    public double L = 200, P = 200, H = 250, Raid = 10;

    // ----- trop-plein (facade) -----
    public double TPw = 150, TPh = 50;
    public string TPcol = "centre", TProw = "milieu";             // gauche|centre|droite|perso ; haut|milieu|bas|perso
    public string TPxFrom = "gauche", TPxRef = "axe"; public double TPxCustom = 100;
    public string TPyFrom = "bas",    TPyRef = "axe"; public double TPyCustom = 125;

    // ----- EP / naissance (fond) -----
    public string EPforme = "rond"; // rond | carre | rect
    public double EPw = 80, EPh = 80;
    public string EPcol = "centre", EProw = "centre";             // gauche|centre|droite|perso ; avant|centre|arriere|perso
    public string EPxFrom = "gauche",  EPxRef = "bord"; public double EPxCustom = 40;  // depuis le pli
    public string EPzFrom = "arriere", EPzRef = "bord"; public double EPzCustom = 40;  // depuis le pli

    // ----- arriere (sortie toiture) -----
    public string ARforme = "aucune"; // aucune | rond | carre | rect
    public double ARw = 100, ARh = 100;
    public string ARcol = "centre", ARrow = "milieu";             // gauche|centre|droite|perso ; haut|milieu|bas|perso
    public string ARxFrom = "gauche", ARxRef = "bord"; public double ARxCustom = 40;
    public string ARyFrom = "bas",    ARyRef = "bord"; public double ARyCustom = 60;

    public bool Back3 = false;

    public double DesSize = 10;      // desanglage 45 deg (mm) - relief de pliage
    public double Tombee  = 25;      // retombee du fond (mm)
    public double DesFondAngle = 52; // desanglage fond : degres par cote (104 au total)

    public const double Margin = 18;      // marge mini ouverture / bord (presets)
    public const double FondTombee = 23.5; // 200 -> 247 (cote + 2x tombee)
    public const double RecArr = 30;       // recouvrement arriere

    private const double Row = 22;         // pas entre deux lignes de cote (mm)

    public double FondL => L + 2 * FondTombee;
    public double FondP => P + 2 * FondTombee;
    /// <summary>Plancher du fond entre les plis (= cote boite - 2 x jeu).</summary>
    public double FloorW => FondL - 2 * Tombee;
    public double FloorP => FondP - 2 * Tombee;
    /// <summary>Jeu pli du fond -> paroi de la boite (par cote).</summary>
    public double Jeu => (L - FloorW) / 2;

    // ----- tailles des ouvertures -----
    public double EPsx => EPw;
    public double EPsz => EPforme == "rect" ? EPh : EPw;
    public double ARsx => ARw;
    public double ARsy => ARforme == "rect" ? ARh : ARw;

    /// <summary>
    /// Position de l'AXE d'une ouverture sur [0..span], mesuree depuis le cote "lo".
    /// preset lo/hi = colle au bord (marge), "perso" = cote depuis 'from' au bord ou a l'axe, sinon centre.
    /// </summary>
    public static double AxisPos(string preset, string lo, string hi, string from, string refr, double val, double size, double span)
    {
        if (preset == lo) return Margin + size / 2;
        if (preset == hi) return span - Margin - size / 2;
        if (preset == "perso")
        {
            double d = refr == "axe" ? val : val + size / 2; // cote -> axe
            return from == hi ? span - d : d;
        }
        return span / 2;
    }

    /// <summary>La cote de reference part-elle du cote "hi" ? (presets : cote colle ; centre : cote lo)</summary>
    public static bool FromHi(string preset, string hi, string from) => preset == "perso" ? from == hi : preset == hi;

    // axes, depuis le cote "lo" de chaque repere
    public double TPax => AxisPos(TPcol, "gauche", "droite", TPxFrom, TPxRef, TPxCustom, TPw, L);
    public double TPay => AxisPos(TProw, "bas", "haut", TPyFrom, TPyRef, TPyCustom, TPh, H);
    public double EPax => AxisPos(EPcol, "gauche", "droite", EPxFrom, EPxRef, EPxCustom, EPsx, FloorW);   // depuis pli gauche
    public double EPaz => AxisPos(EProw, "arriere", "avant", EPzFrom, EPzRef, EPzCustom, EPsz, FloorP);   // depuis pli arriere
    public double ARax => AxisPos(ARcol, "gauche", "droite", ARxFrom, ARxRef, ARxCustom, ARsx, L);         // depuis cote gauche (vu de face)
    public double ARay => AxisPos(ARrow, "bas", "haut", ARyFrom, ARyRef, ARyCustom, ARsy, H);

    public static string N(double v) => Math.Round(v, 1).ToString("0.#");

    // =====================================================================
    //  VUE 3D
    // =====================================================================

    /// <summary>Construit les segments fil-de-fer 3D et les etiquettes de cotes.</summary>
    public void Build(List<Seg> segs, List<Note> notes)
    {
        segs.Clear();
        notes.Clear();

        double L = this.L, P = this.P, H = this.H, R = this.Raid;
        double hx = L / 2, hz = P / 2;

        void Ln(V3 a, V3 b, Cat c) => segs.Add(new Seg(a, b, c));
        void Loop(V3[] p, Cat c) { for (int i = 0; i < p.Length; i++) Ln(p[i], p[(i + 1) % p.Length], c); }

        // corps (12 aretes)
        var b = new[] { new V3(-hx, 0, -hz), new V3(hx, 0, -hz), new V3(hx, 0, hz), new V3(-hx, 0, hz) };
        var t = new[] { new V3(-hx, H, -hz), new V3(hx, H, -hz), new V3(hx, H, hz), new V3(-hx, H, hz) };
        Loop(b, Cat.Corps);
        Loop(t, Cat.Corps);
        for (int i = 0; i < 4; i++) Ln(b[i], t[i], Cat.Corps);

        // raidisseur interne
        if (R > 0)
        {
            var ti = new[] { new V3(-hx + R, H, -hz + R), new V3(hx - R, H, -hz + R), new V3(hx - R, H, hz - R), new V3(-hx + R, H, hz - R) };
            Loop(ti, Cat.Raid);
            for (int i = 0; i < 4; i++) Ln(t[i], ti[i], Cat.Raid);
        }

        // recouvrement arriere : rabats du corps (cotes) replies dans le plan arriere
        {
            double rec = RecArr, z = -hz;
            var lg = new[] { new V3(-hx, 0, z), new V3(-hx + rec, 0, z), new V3(-hx + rec, H, z), new V3(-hx, H, z) };
            var rd = new[] { new V3(hx, 0, z), new V3(hx - rec, 0, z), new V3(hx - rec, H, z), new V3(hx, H, z) };
            Loop(lg, Cat.Rec);
            Loop(rd, Cat.Rec);
            Ln(new V3(-hx, 0, z), new V3(-hx, H, z), Cat.Rec);
            Ln(new V3(hx, 0, z), new V3(hx, H, z), Cat.Rec);
            notes.Add(new Note(new V3(-hx + rec / 2, H * 0.5, z), $"rec {rec:0}", Cat.Rec));
        }

        // cotes corps + reperes gauche / droite (vus de face)
        notes.Add(new Note(new V3(0, -14, hz), $"L {L:0}", Cat.Cote));
        notes.Add(new Note(new V3(hx, H / 2, hz), $"H {H:0}", Cat.Cote));
        notes.Add(new Note(new V3(hx, -14, 0), $"larg {P:0}", Cat.Cote));
        notes.Add(new Note(new V3(-hx - 6, H, hz), "G", Cat.Cote, 2));
        notes.Add(new Note(new V3(hx + 6, H, hz), "D", Cat.Cote));

        // ----- trop-plein (facade z=+hz) -----
        {
            double w = TPw, h = TPh;
            double cx = -hx + TPax, cy = TPay, z = hz;
            var o = new[] { new V3(cx - w / 2, cy - h / 2, z), new V3(cx + w / 2, cy - h / 2, z), new V3(cx + w / 2, cy + h / 2, z), new V3(cx - w / 2, cy + h / 2, z) };
            Loop(o, Cat.TP);
            double lip = Math.Min(30, h * 0.6), zo = z + lip;
            Ln(o[0], new V3(cx - w / 2, cy - h / 2, zo), Cat.TP);
            Ln(o[1], new V3(cx + w / 2, cy - h / 2, zo), Cat.TP);
            Ln(new V3(cx - w / 2, cy - h / 2, zo), new V3(cx + w / 2, cy - h / 2, zo), Cat.TP);
            Ln(o[3], new V3(cx - w / 2, cy - h / 2, zo), Cat.TP);
            Ln(o[2], new V3(cx + w / 2, cy - h / 2, zo), Cat.TP);
            notes.Add(new Note(new V3(cx, cy, zo), $"TP {w:0}×{h:0}", Cat.TP));
        }

        // ----- EP / naissance (fond y=0) : position depuis les plis du fond (pli = paroi - jeu) -----
        {
            double w = EPsx, h = EPsz;
            double cx = -hx + Jeu + EPax;
            double cz = -hz + Jeu + EPaz;
            double len = 70;
            if (EPforme == "rond")
            {
                int Nn = 40;
                var a0 = new V3[Nn]; var a1 = new V3[Nn];
                for (int i = 0; i < Nn; i++)
                {
                    double a = (double)i / Nn * Math.PI * 2;
                    a0[i] = new V3(cx + w / 2 * Math.Cos(a), 0, cz + w / 2 * Math.Sin(a));
                    a1[i] = new V3(cx + w / 2 * Math.Cos(a), -len, cz + w / 2 * Math.Sin(a));
                }
                Loop(a0, Cat.EP); Loop(a1, Cat.EP);
                for (int i = 0; i < Nn; i += 5) Ln(a0[i], a1[i], Cat.EP);
            }
            else
            {
                var c0 = new[] { new V3(cx - w / 2, 0, cz - h / 2), new V3(cx + w / 2, 0, cz - h / 2), new V3(cx + w / 2, 0, cz + h / 2), new V3(cx - w / 2, 0, cz + h / 2) };
                var c1 = new[] { new V3(cx - w / 2, -len, cz - h / 2), new V3(cx + w / 2, -len, cz - h / 2), new V3(cx + w / 2, -len, cz + h / 2), new V3(cx - w / 2, -len, cz + h / 2) };
                Loop(c0, Cat.EP); Loop(c1, Cat.EP);
                for (int i = 0; i < 4; i++) Ln(c0[i], c1[i], Cat.EP);
            }
            notes.Add(new Note(new V3(cx, -len, cz), EpTxt(), Cat.EP));
        }

        // ----- arriere (sortie toiture, z=-hz) -----
        if (ARforme != "aucune")
        {
            double w = ARsx, h = ARsy, z = -hz;
            double cx = -hx + ARax, cy = ARay;
            if (ARforme == "rond")
            {
                int Nn = 40;
                var a = new V3[Nn];
                for (int i = 0; i < Nn; i++)
                {
                    double tt = (double)i / Nn * Math.PI * 2;
                    a[i] = new V3(cx + w / 2 * Math.Cos(tt), cy + h / 2 * Math.Sin(tt), z);
                }
                Loop(a, Cat.Arr);
            }
            else
            {
                Loop(new[] { new V3(cx - w / 2, cy - h / 2, z), new V3(cx + w / 2, cy - h / 2, z), new V3(cx + w / 2, cy + h / 2, z), new V3(cx - w / 2, cy + h / 2, z) }, Cat.Arr);
            }
            notes.Add(new Note(new V3(cx, cy, z), ArTxt(), Cat.Arr));
        }
    }

    private string EpTxt() => EPforme == "rond" ? $"EP Ø{EPw:0}" : EPforme == "carre" ? $"EP {EPw:0}" : $"EP {EPw:0}×{EPh:0}";
    private string ArTxt() => ARforme == "rond" ? $"ARR Ø{ARw:0}" : ARforme == "carre" ? $"ARR {ARw:0}" : $"ARR {ARw:0}×{ARh:0}";

    // =====================================================================
    //  VUE A PLAT : une FlatPart par piece (= un DXF)
    // =====================================================================

    /// <summary>Pieces du developpe, posees cote a cote (X0) : corps + fond, ou corps en U + dosseret + fond.</summary>
    public List<FlatPart> BuildParts()
    {
        const double gap = 90;
        var parts = new List<FlatPart>();
        double x = 0;
        if (!Back3)
        {
            var c = CorpsWrap(); c.X0 = 0; parts.Add(c);
            x = MaxX(c) + gap;
        }
        else
        {
            var c = CorpsU(); c.X0 = 0; parts.Add(c);
            x = MaxX(c) + gap;
            var d = Dosseret(); d.X0 = x; parts.Add(d);
            x += MaxX(d) + gap;
        }
        var f = Fond(); f.X0 = x; parts.Add(f);
        return parts;
    }

    private static double MaxX(FlatPart p) { double m = 0; foreach (var q in p.Contour) m = Math.Max(m, q.x); return m; }

    /// <summary>Vue a plat assemblee (affichage) : toutes les pieces avec leurs cotes.</summary>
    public void BuildFlat(List<Seg> segs, List<Note> notes)
    {
        segs.Clear();
        notes.Clear();
        foreach (var p in BuildParts())
        {
            double ox = p.X0;
            V3 T(double x, double y) => new(x + ox, y, 0);
            for (int i = 0; i < p.Contour.Count; i++)
            {
                var a = p.Contour[i]; var b = p.Contour[(i + 1) % p.Contour.Count];
                segs.Add(new Seg(T(a.x, a.y), T(b.x, b.y), Cat.Corps));
            }
            foreach (var h in p.Holes)
            {
                if (h.Round)
                {
                    int Nn = 72; double r = h.W / 2;
                    var prev = T(h.Cx + r, h.Cy);
                    for (int i = 1; i <= Nn; i++)
                    {
                        double a = (double)i / Nn * Math.PI * 2;
                        var q = T(h.Cx + r * Math.Cos(a), h.Cy + r * Math.Sin(a));
                        segs.Add(new Seg(prev, q, h.C)); prev = q;
                    }
                }
                else
                {
                    double x0 = h.Cx - h.W / 2, x1 = h.Cx + h.W / 2, y0 = h.Cy - h.H / 2, y1 = h.Cy + h.H / 2;
                    segs.Add(new Seg(T(x0, y0), T(x1, y0), h.C)); segs.Add(new Seg(T(x1, y0), T(x1, y1), h.C));
                    segs.Add(new Seg(T(x1, y1), T(x0, y1), h.C)); segs.Add(new Seg(T(x0, y1), T(x0, y0), h.C));
                }
            }
            foreach (var s in p.Lines) segs.Add(new Seg(T(s.A.X, s.A.Y), T(s.B.X, s.B.Y), s.C));
            foreach (var s in p.Dims) segs.Add(new Seg(T(s.A.X, s.A.Y), T(s.B.X, s.B.Y), Cat.Dim));
            foreach (var n in p.DimTexts) notes.Add(new Note(T(n.P.X, n.P.Y), n.T, Cat.Dim, n.Align, n.Rot));
            foreach (var n in p.Notes) notes.Add(new Note(T(n.P.X, n.P.Y), n.T, n.C, n.Align, n.Rot));
        }
    }

    // ---------- helpers de construction ----------
    private static Seg S(double x1, double y1, double x2, double y2, Cat c) => new(new V3(x1, y1, 0), new V3(x2, y2, 0), c);
    private static void Txt(FlatPart p, double x, double y, string t, Cat c, int align = 0) => p.Notes.Add(new Note(new V3(x, y, 0), t, c, align));

    /// <summary>Cote horizontale : traits d'attache + ligne + texte centre au-dessus.</summary>
    private static void DimH(FlatPart p, double x1, double x2, double y, string t)
    {
        if (Math.Abs(x2 - x1) < 0.05) return;
        const double e = 5;
        p.Dims.Add(S(x1, y - e, x1, y + e, Cat.Dim));
        p.Dims.Add(S(x2, y - e, x2, y + e, Cat.Dim));
        p.Dims.Add(S(x1, y, x2, y, Cat.Dim));
        p.DimTexts.Add(new Note(new V3((x1 + x2) / 2, y + 2, 0), t, Cat.Dim, 1));
    }

    /// <summary>Cote verticale : texte tourne a 90 deg, a gauche de la ligne.</summary>
    private static void DimV(FlatPart p, double y1, double y2, double x, string t)
    {
        if (Math.Abs(y2 - y1) < 0.05) return;
        const double e = 5;
        p.Dims.Add(S(x - e, y1, x + e, y1, Cat.Dim));
        p.Dims.Add(S(x - e, y2, x + e, y2, Cat.Dim));
        p.Dims.Add(S(x, y1, x, y2, Cat.Dim));
        p.DimTexts.Add(new Note(new V3(x - 2, (y1 + y2) / 2, 0), t, Cat.Dim, 1, 90));
    }

    /// <summary>
    /// Cotes d'une ouverture dans un panneau [px0..px0+pw] x [0..ph] (coord. piece) :
    /// chaine horizontale + axe au-dessus de la piece (yRow), chaine verticale + axe a cote de l'ouverture.
    /// refRight / refTop = cote de reference pour la cote a l'axe.
    /// </summary>
    private static void OpeningDims(FlatPart p, double px0, double pw, double ph, Hole h, bool refRight, bool refTop, double yRow)
    {
        double l = h.Cx - h.W / 2, r = h.Cx + h.W / 2, b = h.Cy - h.H / 2, t = h.Cy + h.H / 2, px1 = px0 + pw;
        DimH(p, px0, l, yRow, N(l - px0));
        DimH(p, l, r, yRow, N(h.W));
        DimH(p, r, px1, yRow, N(px1 - r));
        if (refRight) DimH(p, h.Cx, px1, yRow + Row, "axe " + N(px1 - h.Cx));
        else DimH(p, px0, h.Cx, yRow + Row, "axe " + N(h.Cx - px0));

        bool right = px1 - r >= 2.3 * Row || px1 - r >= l - px0;
        double xv = right ? r + Row * 0.9 : l - Row * 0.9;
        double xv2 = right ? xv + Row : xv - Row;
        DimV(p, 0, b, xv, N(b));
        DimV(p, b, t, xv, N(h.H));
        DimV(p, t, ph, xv, N(ph - t));
        if (refTop) DimV(p, h.Cy, ph, xv2, "axe " + N(ph - h.Cy));
        else DimV(p, 0, h.Cy, xv2, "axe " + N(h.Cy));
    }

    private Hole TpHole(double panelX) => new(Cat.TP, false, panelX + TPax, TPay, TPw, TPh);

    /// <summary>Ouverture arriere vue de derriere : la gauche de la boite est a droite du panneau.</summary>
    private Hole? ArHole(double panelX) =>
        ARforme == "aucune" ? null : new Hole(Cat.Arr, ARforme == "rond", panelX + (L - ARax), ARay, ARsx, ARsy);

    /// <summary>Contour du haut d'un panneau (raidisseur desangle) entre xs (droite -> gauche).</summary>
    private void TopEdge(List<(double, double)> pts, double xRight, double xLeft, double[] folds)
    {
        double H = this.H, R = Raid, D = DesSize, top = H + R;
        if (R <= 0) { pts.Add((xRight, H)); pts.Add((xLeft, H)); return; }
        double c = Math.Min(D, R); // chanfrein d'extremite (45 deg)
        pts.Add((xRight, top - c)); pts.Add((xRight - c, top));
        foreach (double xf in folds) { pts.Add((xf + D, top)); pts.Add((xf, H)); pts.Add((xf - D, top)); }
        pts.Add((xLeft + c, top)); pts.Add((xLeft, top - c));
    }

    /// <summary>Hauteur du nom de panneau : en bas si l'ouverture est en haut, sinon en haut.</summary>
    private double LabelY(double openingAxisY) => openingAxisY > H / 2 ? 26 : H - 30;

    // ---------- CORPS wrap (2 pieces) : ARRIERE | COTE G | FACADE | COTE D | REC ----------
    private FlatPart CorpsWrap()
    {
        double L = this.L, P = this.P, H = this.H, R = Raid, REC = RecArr, top = H + Math.Max(0, R);
        double xA = L, xB = L + P, xC = 2 * L + P, xD = 2 * L + 2 * P, xE = xD + REC;
        var p = new FlatPart { Tag = "CORPS", Name = "Corps wrap : arriere | cote G | facade | cote D | rec" };

        var pts = new List<(double, double)> { (0, 0), (xE, 0), (xE, H) };
        if (R > 0) { pts.Add((xD, H)); TopEdge(pts, xD, 0, new[] { xC, xB, xA }); }
        else pts.Add((0, H));
        p.Contour.AddRange(pts);

        foreach (double x in new[] { xA, xB, xC }) p.Lines.Add(S(x, 0, x, H, Cat.Raid));
        p.Lines.Add(S(xD, 0, xD, H, Cat.Rec));
        if (R > 0) p.Lines.Add(S(0, H, xD, H, Cat.Raid));

        Txt(p, (xD + xE) / 2, H * 0.5, "rec", Cat.Rec, 1);
        Txt(p, L * 0.5, LabelY(ARforme == "aucune" ? H : ARay), "ARRIERE", Cat.Cote, 1);
        Txt(p, 6, 8, "D", Cat.Cote);
        Txt(p, L - 6, 8, "G", Cat.Cote, 2);
        Txt(p, (xA + xB) * 0.5, H * 0.45, "COTE G", Cat.Cote, 1);
        Txt(p, (xB + xC) * 0.5, LabelY(TPay), "FACADE", Cat.Cote, 1);
        Txt(p, xB + 6, 8, "G", Cat.Cote);
        Txt(p, xC - 6, 8, "D", Cat.Cote, 2);
        Txt(p, (xC + xD) * 0.5, H * 0.45, "COTE D", Cat.Cote, 1);
        if (R > 0) Txt(p, (xA + xB) * 0.5, top + 8, $"desanglage {DesSize:0} a 45°", Cat.Corps, 1);

        // cotes des faces
        DimH(p, 0, xA, -24, N(L));
        DimH(p, xA, xB, -24, N(P));
        DimH(p, xB, xC, -24, N(L));
        DimH(p, xC, xD, -24, N(P));
        DimH(p, xD, xE, -24, N(REC));
        DimH(p, 0, xE, -24 - Row, "flan " + N(xE));
        DimV(p, 0, H, -24, N(H));
        if (R > 0) DimV(p, H, top, -24, N(R));
        Txt(p, 0, -24 - 2 * Row - 4, "vue face exterieure", Cat.Cote);

        var tp = TpHole(xB); p.Holes.Add(tp);
        OpeningDims(p, xB, L, H, tp, FromHi(TPcol, "droite", TPxFrom), FromHi(TProw, "haut", TPyFrom), top + 18);
        var ar = ArHole(0);
        if (ar != null)
        {
            p.Holes.Add(ar);
            // vu de derriere : reference "gauche" = bord DROIT du panneau
            OpeningDims(p, 0, L, H, ar, !FromHi(ARcol, "droite", ARxFrom), FromHi(ARrow, "haut", ARyFrom), top + 18);
        }
        AddLabels(p);
        return p;
    }

    // ---------- CORPS en U (3 pieces) : REC | COTE G | FACADE | COTE D | REC ----------
    private FlatPart CorpsU()
    {
        double L = this.L, P = this.P, H = this.H, R = Raid, REC = RecArr, top = H + Math.Max(0, R);
        double xr1 = REC, xc1 = REC + P, xf2 = REC + P + L, xc2 = REC + P + L + P, xe = xc2 + REC;
        var p = new FlatPart { Tag = "CORPS", Name = "Corps en U : rec | cote G | facade | cote D | rec" };

        var pts = new List<(double, double)> { (0, 0), (xe, 0), (xe, H) };
        if (R > 0) { pts.Add((xc2, H)); TopEdge(pts, xc2, xr1, new[] { xf2, xc1 }); pts.Add((xr1, H)); }
        pts.Add((0, H));
        p.Contour.AddRange(pts);

        p.Lines.Add(S(xr1, 0, xr1, H, Cat.Rec));
        p.Lines.Add(S(xc1, 0, xc1, H, Cat.Raid));
        p.Lines.Add(S(xf2, 0, xf2, H, Cat.Raid));
        p.Lines.Add(S(xc2, 0, xc2, H, Cat.Rec));
        if (R > 0) p.Lines.Add(S(xr1, H, xc2, H, Cat.Raid));

        Txt(p, REC / 2, H * 0.5, "rec", Cat.Rec, 1);
        Txt(p, xe - REC / 2, H * 0.5, "rec", Cat.Rec, 1);
        Txt(p, (xr1 + xc1) * 0.5, H * 0.45, "COTE G", Cat.Cote, 1);
        Txt(p, (xc1 + xf2) * 0.5, LabelY(TPay), "FACADE", Cat.Cote, 1);
        Txt(p, xc1 + 6, 8, "G", Cat.Cote);
        Txt(p, xf2 - 6, 8, "D", Cat.Cote, 2);
        Txt(p, (xf2 + xc2) * 0.5, H * 0.45, "COTE D", Cat.Cote, 1);
        if (R > 0) Txt(p, (xr1 + xc1) * 0.5, top + 8, $"desanglage {DesSize:0} a 45°", Cat.Corps, 1);

        DimH(p, 0, xr1, -24, N(REC));
        DimH(p, xr1, xc1, -24, N(P));
        DimH(p, xc1, xf2, -24, N(L));
        DimH(p, xf2, xc2, -24, N(P));
        DimH(p, xc2, xe, -24, N(REC));
        DimH(p, 0, xe, -24 - Row, "flan " + N(xe));
        DimV(p, 0, H, -24, N(H));
        if (R > 0) DimV(p, H, top, -24, N(R));
        Txt(p, 0, -24 - 2 * Row - 4, "vue face exterieure", Cat.Cote);

        var tp = TpHole(xc1); p.Holes.Add(tp);
        OpeningDims(p, xc1, L, H, tp, FromHi(TPcol, "droite", TPxFrom), FromHi(TProw, "haut", TPyFrom), top + 18);
        AddLabels(p);
        return p;
    }

    // ---------- DOSSERET (3 pieces) ----------
    private FlatPart Dosseret()
    {
        double L = this.L, H = this.H, R = Raid, top = H + Math.Max(0, R);
        var p = new FlatPart { Tag = "DOSSERET", Name = "Dosseret arriere" };
        var pts = new List<(double, double)> { (0, 0), (L, 0) };
        if (R > 0) TopEdge(pts, L, 0, Array.Empty<double>());
        else { pts.Add((L, H)); pts.Add((0, H)); }
        p.Contour.AddRange(pts);
        if (R > 0) p.Lines.Add(S(0, H, L, H, Cat.Raid));

        Txt(p, L * 0.5, LabelY(ARforme == "aucune" ? H : ARay), "DOSSERET", Cat.Cote, 1);
        Txt(p, 6, 8, "D", Cat.Cote);
        Txt(p, L - 6, 8, "G", Cat.Cote, 2);

        DimH(p, 0, L, -24, N(L));
        DimV(p, 0, H, -24, N(H));
        if (R > 0) DimV(p, H, top, -24, N(R));
        Txt(p, 0, -24 - Row - 4, "vue de derriere (face ext.)", Cat.Cote);

        var ar = ArHole(0);
        if (ar != null)
        {
            p.Holes.Add(ar);
            OpeningDims(p, 0, L, H, ar, !FromHi(ARcol, "droite", ARxFrom), FromHi(ARrow, "haut", ARyFrom), top + 18);
        }
        AddLabels(p);
        return p;
    }

    // ---------- FOND + EP ----------
    private FlatPart Fond()
    {
        double fl = FondL, fp = FondP, TB = Tombee, ha = DesFondAngle;
        // report sur l'arete depuis le coin : e = TB * (1 + tan(ha-45))
        double e = TB * (1 + Math.Tan((ha - 45) * Math.PI / 180.0));
        var p = new FlatPart { Tag = "FOND", Name = $"Fond + EP {fl:0}x{fp:0}" };

        // contour avec encoche a chaque coin (apex au coin de tombee = contact du fond)
        p.Contour.AddRange(new (double, double)[]
        {
            (e, 0), (fl - e, 0), (fl - TB, TB), (fl, e),
            (fl, fp - e), (fl - TB, fp - TB), (fl - e, fp),
            (e, fp), (TB, fp - TB), (0, fp - e),
            (0, e), (TB, TB),
        });

        // tombees (plis)
        p.Lines.Add(S(TB, TB, fl - TB, TB, Cat.Raid));
        p.Lines.Add(S(fl - TB, TB, fl - TB, fp - TB, Cat.Raid));
        p.Lines.Add(S(fl - TB, fp - TB, TB, fp - TB, Cat.Raid));
        p.Lines.Add(S(TB, fp - TB, TB, TB, Cat.Raid));

        // EP : position depuis les plis (fond vu de dessous : gauche a gauche, arriere en bas)
        var ep = new Hole(Cat.EP, EPforme == "rond", TB + EPax, TB + EPaz, EPsx, EPsz);
        p.Holes.Add(ep);
        Txt(p, ep.Cx, ep.Cy - 4, EpTxt(), Cat.EP, 1);

        Txt(p, fl * 0.5, 6, "ARRIERE", Cat.Cote, 1);
        Txt(p, fl * 0.5, fp - TB + 6, "AVANT", Cat.Cote, 1);
        Txt(p, 5, fp * 0.5, "G", Cat.Cote);
        Txt(p, fl - 5, fp * 0.5, "D", Cat.Cote, 2);
        Txt(p, fl * 0.5, fp + 34, $"FOND {fl:0}\u00D7{fp:0} - vu de dessous", Cat.Cote, 1);
        Txt(p, fl * 0.5, fp + 14, $"encoche {TB:0}\u00D7{TB:0} a {ha:0}\u00B0/cote", Cat.Cote, 1);

        // --- cotes EP en largeur (sous le fond) ---
        double l = ep.Cx - ep.W / 2, r = ep.Cx + ep.W / 2;
        bool xHi = FromHi(EPcol, "droite", EPxFrom);
        double y1 = -18, y2 = y1 - Row, y3 = y2 - Row;
        DimH(p, 0, TB, y1, N(TB));
        DimH(p, TB, l, y1, N(l - TB));
        DimH(p, l, r, y1, N(ep.W));
        DimH(p, r, fl - TB, y1, N(fl - TB - r));
        DimH(p, fl - TB, fl, y1, N(TB));
        if (xHi) { DimH(p, r, fl, y2, N(fl - r)); DimH(p, ep.Cx, fl, y3, "axe " + N(fl - ep.Cx)); }
        else     { DimH(p, 0, l, y2, N(l));       DimH(p, 0, ep.Cx, y3, "axe " + N(ep.Cx)); }

        // --- cotes EP en profondeur (a droite du fond) ---
        double a = ep.Cy - ep.H / 2, v = ep.Cy + ep.H / 2;
        bool zHi = FromHi(EProw, "avant", EPzFrom);
        double x1 = fl + 18, x2 = x1 + Row, x3 = x2 + Row;
        DimV(p, 0, TB, x1, N(TB));
        DimV(p, TB, a, x1, N(a - TB));
        DimV(p, a, v, x1, N(ep.H));
        DimV(p, v, fp - TB, x1, N(fp - TB - v));
        DimV(p, fp - TB, fp, x1, N(TB));
        if (zHi) { DimV(p, v, fp, x2, N(fp - v)); DimV(p, ep.Cy, fp, x3, "axe " + N(fp - ep.Cy)); }
        else     { DimV(p, 0, a, x2, N(a));       DimV(p, 0, ep.Cy, x3, "axe " + N(ep.Cy)); }

        AddLabels(p);
        return p;
    }

    /// <summary>Libelle d'ouverture (texte au centre de l'ouverture).</summary>
    private void AddLabels(FlatPart p)
    {
        foreach (var h in p.Holes)
        {
            if (h.C == Cat.TP) Txt(p, h.Cx, h.Cy - 4, $"TP {TPw:0}\u00D7{TPh:0}", Cat.TP, 1);
            else if (h.C == Cat.Arr) Txt(p, h.Cx, h.Cy - 4, ArTxt(), Cat.Arr, 1);
        }
    }

    // =====================================================================
    //  TEXTES : decomposition, controles, fiche
    // =====================================================================

    /// <summary>Texte de decomposition (2 ou 3 pieces) pour le panneau.</summary>
    public string Decomp()
    {
        string ep = EpDesc();
        string ar = ArDesc();
        var sb = new StringBuilder();
        if (Back3)
        {
            sb.AppendLine("1 - Corps en U     cote + facade + cote");
            sb.AppendLine($"2 - Dosseret arr.  {ar}");
            sb.AppendLine($"3 - Fond + EP      {FondL:0}×{FondP:0}");
        }
        else
        {
            sb.AppendLine("1 - Corps (wrap)   4 faces - rec.arr 30");
            sb.AppendLine($"2 - Fond + EP      {FondL:0}×{FondP:0}");
        }
        sb.AppendLine();
        sb.AppendLine($"Hauteur finie = {H:0} - raidisseur {Raid:0}");
        sb.AppendLine($"interne (flan {H + Raid:0}). Fond = cote +");
        sb.AppendLine($"2x tombee. EP {ep}.");
        sb.AppendLine($"Arriere : {ar} (sortie toiture).");
        sb.AppendLine();
        foreach (var s in EpPosLines()) sb.AppendLine(s);
        foreach (var s in ArPosLines()) sb.AppendLine(s);
        return sb.ToString().TrimEnd();
    }

    private string EpDesc() => EPforme == "rond" ? $"ronde Ø{EPw:0}" : EPforme == "carre" ? $"carree {EPw:0}" : $"rect {EPw:0}×{EPh:0}";
    private string ArDesc() => ARforme == "aucune" ? "lisse" : ARforme == "rond" ? $"ronde Ø{ARw:0}" : ARforme == "carre" ? $"carree {ARw:0}" : $"rect {ARw:0}×{ARh:0}";

    /// <summary>Cote au bord et a l'axe depuis le cote de reference.</summary>
    private static (double bord, double axe) FromRef(bool hi, double axis, double size, double span)
        => hi ? (span - axis - size / 2, span - axis) : (axis - size / 2, axis);

    private static string Up(string s) => s.ToUpperInvariant();

    /// <summary>Position EP : depuis le pli + report sur le flan (tombee comprise).</summary>
    public string[] EpPosLines()
    {
        bool xh = FromHi(EPcol, "droite", EPxFrom), zh = FromHi(EProw, "avant", EPzFrom);
        var (bx, ax) = FromRef(xh, EPax, EPsx, FloorW);
        var (bz, az) = FromRef(zh, EPaz, EPsz, FloorP);
        string sx = xh ? "droite" : "gauche", sz = zh ? "avant" : "arriere";
        return new[]
        {
            $"EP depuis pli {sx} : bord {N(bx)} / axe {N(ax)}",
            $"   sur flan : bord {N(bx + Tombee)} / axe {N(ax + Tombee)}",
            $"EP depuis pli {sz} : bord {N(bz)} / axe {N(az)}",
            $"   sur flan : bord {N(bz + Tombee)} / axe {N(az + Tombee)}",
        };
    }

    public string[] ArPosLines()
    {
        if (ARforme == "aucune") return Array.Empty<string>();
        bool xh = FromHi(ARcol, "droite", ARxFrom), yh = FromHi(ARrow, "haut", ARyFrom);
        var (bx, ax) = FromRef(xh, ARax, ARsx, L);
        var (by, ay) = FromRef(yh, ARay, ARsy, H);
        return new[]
        {
            $"ARR depuis {(xh ? "droite" : "gauche")} : bord {N(bx)} / axe {N(ax)}",
            $"ARR depuis {(yh ? "haut" : "bas")} : bord {N(by)} / axe {N(ay)}",
        };
    }

    public string[] TpPosLines()
    {
        bool xh = FromHi(TPcol, "droite", TPxFrom), yh = FromHi(TProw, "haut", TPyFrom);
        var (bx, ax) = FromRef(xh, TPax, TPw, L);
        var (by, ay) = FromRef(yh, TPay, TPh, H);
        return new[]
        {
            $"TP depuis {(xh ? "droite" : "gauche")} : bord {N(bx)} / axe {N(ax)}",
            $"TP depuis {(yh ? "haut" : "bas")} : bord {N(by)} / axe {N(ay)}",
        };
    }

    /// <summary>Controles de faisabilite (ouverture hors panneau, sous un recouvrement...).</summary>
    public List<string> Warnings()
    {
        var w = new List<string>();
        const double eps = 0.01;
        bool Out(double c, double s, double span) => c - s / 2 < -eps || c + s / 2 > span + eps;

        if (Out(EPax, EPsx, FloorW) || Out(EPaz, EPsz, FloorP)) w.Add("EP deborde du plancher (passe sur un pli du fond)");
        if (Out(TPax, TPw, L) || Out(TPay, TPh, H)) w.Add("Trop-plein deborde de la facade");
        if (ARforme != "aucune")
        {
            if (Out(ARax, ARsx, L) || Out(ARay, ARsy, H)) w.Add("Ouverture arriere deborde du panneau");
            double gl = ARax - ARsx / 2, dr = ARax + ARsx / 2;
            if (!Back3 && dr > L - RecArr + eps) w.Add($"Ouverture arriere sous le recouvrement ({RecArr:0}, cote droit)");
            if (Back3 && (gl < RecArr - eps || dr > L - RecArr + eps)) w.Add($"Ouverture arriere sous un recouvrement ({RecArr:0})");
        }
        return w;
    }

    /// <summary>Lignes de la fiche de validation (impression).</summary>
    public string[] CoteLines()
    {
        var l = new List<string>
        {
            $"Longueur (L)        : {L:0} mm",
            $"Largeur             : {P:0} mm",
            $"Hauteur finie       : {H:0} mm",
            $"Raidisseur interne  : {Raid:0} mm  (flan {H + Raid:0})",
            $"Trop-plein          : {TPw:0}x{TPh:0} mm",
        };
        foreach (var s in TpPosLines()) l.Add("   " + s);
        l.Add($"EP / naissance      : {EpDesc()}");
        foreach (var s in EpPosLines()) l.Add("   " + s);
        l.Add($"Sortie toiture arr. : {ArDesc()}");
        foreach (var s in ArPosLines()) l.Add("   " + s);
        l.Add($"Fond                : {FondL:0}x{FondP:0} mm");
        l.Add($"Decomposition       : {(Back3 ? "3 pieces (dosseret separe)" : "2 pieces (corps + fond)")}");
        foreach (var s in Warnings()) l.Add("! " + s);
        return l.ToArray();
    }
}
