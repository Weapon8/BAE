using System;
using System.Collections.Generic;
using System.Text;

namespace BAE;

/// <summary>Modele parametrique de la boite a eaux (corps + trop-plein + EP + arriere).</summary>
public class Model
{
    // ----- corps -----
    public double L = 200, P = 200, H = 250, Raid = 10;

    // ----- trop-plein (facade) -----
    public double TPw = 150, TPh = 50;
    public string TPcol = "centre", TProw = "milieu";

    // ----- EP / naissance (fond) -----
    public string EPforme = "rond"; // rond | carre | rect
    public double EPw = 80, EPh = 80;
    public string EPcol = "centre", EProw = "centre"; // centre | avant | arriere | gauche | droite | perso
    // cotes personnalisees (utilisees quand EPcol/EProw == "perso") - centre EP mesure depuis les bords du plancher
    public double EPxCustom = 100; // X du centre EP depuis le bord GAUCHE
    public double EPzCustom = 100; // Z du centre EP depuis le bord ARRIERE

    // ----- arriere (sortie toiture) -----
    public string ARforme = "aucune"; // aucune | rond | carre | rect
    public double ARw = 100, ARh = 100;
    public string ARcol = "centre", ARrow = "milieu";

    public bool Back3 = false;

    public double DesSize = 10;   // desanglage 45 deg (mm) - relief de pliage
    public double Tombee  = 25;   // retombee du fond (mm)
    public double DesFondAngle = 52; // desanglage fond : degres par cote (104 au total)

    public const double Margin = 18;      // marge mini ouverture / bord
    public const double FondTombee = 23.5; // 200 -> 247 (cote + 2x tombee)
    public const double RecArr = 30;       // recouvrement arriere

    public double FondL => L + 2 * FondTombee;
    public double FondP => P + 2 * FondTombee;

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
        // qui viennent se pointer sur l'arriere (dosseret ou fermeture du wrap)
        {
            double rec = RecArr, z = -hz;
            var lg = new[] { new V3(-hx, 0, z), new V3(-hx + rec, 0, z), new V3(-hx + rec, H, z), new V3(-hx, H, z) };
            var rd = new[] { new V3(hx, 0, z), new V3(hx - rec, 0, z), new V3(hx - rec, H, z), new V3(hx, H, z) };
            Loop(lg, Cat.Rec);
            Loop(rd, Cat.Rec);
            // ligne de pli marquee (arete arriere des cotes)
            Ln(new V3(-hx, 0, z), new V3(-hx, H, z), Cat.Rec);
            Ln(new V3(hx, 0, z), new V3(hx, H, z), Cat.Rec);
            notes.Add(new Note(new V3(-hx + rec / 2, H * 0.5, z), $"rec {rec:0}", Cat.Rec));
        }

        // cotes corps
        notes.Add(new Note(new V3(0, -14, hz), $"L {L:0}", Cat.Cote));
        notes.Add(new Note(new V3(hx, H / 2, hz), $"H {H:0}", Cat.Cote));
        notes.Add(new Note(new V3(hx, -14, 0), $"larg {P:0}", Cat.Cote));

        // ----- trop-plein (facade z=+hz) -----
        {
            double w = TPw, h = TPh;
            double cx = TPcol == "gauche" ? -hx + Margin + w / 2 : TPcol == "droite" ? hx - Margin - w / 2 : 0;
            double cy = TProw == "haut" ? H - Margin - h / 2 : TProw == "bas" ? Margin + h / 2 : H / 2;
            double z = hz;
            var o = new[] { new V3(cx - w / 2, cy - h / 2, z), new V3(cx + w / 2, cy - h / 2, z), new V3(cx + w / 2, cy + h / 2, z), new V3(cx - w / 2, cy + h / 2, z) };
            Loop(o, Cat.TP);
            double lip = Math.Min(30, h * 0.6), zo = z + lip;
            Ln(o[0], new V3(cx - w / 2, cy - h / 2, zo), Cat.TP);
            Ln(o[1], new V3(cx + w / 2, cy - h / 2, zo), Cat.TP);
            Ln(new V3(cx - w / 2, cy - h / 2, zo), new V3(cx + w / 2, cy - h / 2, zo), Cat.TP);
            Ln(o[3], new V3(cx - w / 2, cy - h / 2, zo), Cat.TP);
            Ln(o[2], new V3(cx + w / 2, cy - h / 2, zo), Cat.TP);
            notes.Add(new Note(new V3(cx, cy, zo), $"TP {w:0}\u00D7{h:0}", Cat.TP));
        }

        // ----- EP / naissance (fond y=0) -----
        {
            double w = EPw, h = EPforme == "rond" ? EPw : EPforme == "carre" ? EPw : EPh;
            double cx = EPcol == "perso" ? -hx + EPxCustom
                      : EPcol == "gauche" ? -hx + Margin + w / 2
                      : EPcol == "droite" ? hx - Margin - w / 2 : 0;
            double cz = EProw == "perso" ? -hz + EPzCustom
                      : EProw == "avant" ? hz - Margin - h / 2
                      : EProw == "arriere" ? -hz + Margin + h / 2 : 0;
            double len = 70;
            if (EPforme == "rond")
            {
                int N = 40;
                var a0 = new V3[N]; var a1 = new V3[N];
                for (int i = 0; i < N; i++)
                {
                    double a = (double)i / N * Math.PI * 2;
                    a0[i] = new V3(cx + w / 2 * Math.Cos(a), 0, cz + w / 2 * Math.Sin(a));
                    a1[i] = new V3(cx + w / 2 * Math.Cos(a), -len, cz + w / 2 * Math.Sin(a));
                }
                Loop(a0, Cat.EP); Loop(a1, Cat.EP);
                for (int i = 0; i < N; i += 5) Ln(a0[i], a1[i], Cat.EP);
            }
            else
            {
                var c0 = new[] { new V3(cx - w / 2, 0, cz - h / 2), new V3(cx + w / 2, 0, cz - h / 2), new V3(cx + w / 2, 0, cz + h / 2), new V3(cx - w / 2, 0, cz + h / 2) };
                var c1 = new[] { new V3(cx - w / 2, -len, cz - h / 2), new V3(cx + w / 2, -len, cz - h / 2), new V3(cx + w / 2, -len, cz + h / 2), new V3(cx - w / 2, -len, cz + h / 2) };
                Loop(c0, Cat.EP); Loop(c1, Cat.EP);
                for (int i = 0; i < 4; i++) Ln(c0[i], c1[i], Cat.EP);
            }
            string epTxt = EPforme == "rond" ? $"EP \u00D8{EPw:0}" : EPforme == "carre" ? $"EP {EPw:0}" : $"EP {EPw:0}\u00D7{EPh:0}";
            notes.Add(new Note(new V3(cx, -len, cz), epTxt, Cat.EP));
        }

        // ----- arriere (sortie toiture, z=-hz) -----
        if (ARforme != "aucune")
        {
            double w = ARw, h = ARforme == "rect" ? ARh : ARw, z = -hz;
            double cx = ARcol == "gauche" ? -hx + Margin + w / 2 : ARcol == "droite" ? hx - Margin - w / 2 : 0;
            double cy = ARrow == "haut" ? H - Margin - h / 2 : ARrow == "bas" ? Margin + h / 2 : H / 2;
            if (ARforme == "rond")
            {
                int N = 40;
                var a = new V3[N];
                for (int i = 0; i < N; i++)
                {
                    double tt = (double)i / N * Math.PI * 2;
                    a[i] = new V3(cx + w / 2 * Math.Cos(tt), cy + h / 2 * Math.Sin(tt), z);
                }
                Loop(a, Cat.Arr);
            }
            else
            {
                Loop(new[] { new V3(cx - w / 2, cy - h / 2, z), new V3(cx + w / 2, cy - h / 2, z), new V3(cx + w / 2, cy + h / 2, z), new V3(cx - w / 2, cy + h / 2, z) }, Cat.Arr);
            }
            string arTxt = ARforme == "rond" ? $"ARR \u00D8{ARw:0}" : ARforme == "carre" ? $"ARR {ARw:0}" : $"ARR {ARw:0}\u00D7{ARh:0}";
            notes.Add(new Note(new V3(cx, cy, z), arTxt, Cat.Arr));
        }
    }

    /// <summary>Vue a plat : developpe du corps (+ dosseret si 3 pieces) + fond, avec desanglage.</summary>
    public void BuildFlat(List<Seg> segs, List<Note> notes)
    {
        segs.Clear();
        notes.Clear();
        double L = this.L, P = this.P, H = this.H, R = this.Raid, REC = RecArr, D = DesSize;
        double top = H + R, gap = 70, cursorX = 0;

        void Ln(double x1, double y1, double x2, double y2, Cat c) => segs.Add(new Seg(new V3(x1, y1, 0), new V3(x2, y2, 0), c));
        void NoteAt(double x, double y, string t, Cat c) => notes.Add(new Note(new V3(x, y, 0), t, c));
        void Poly((double x, double y)[] p, Cat c) { for (int i = 0; i < p.Length - 1; i++) Ln(p[i].x, p[i].y, p[i + 1].x, p[i + 1].y, c); }

        if (!Back3)
        {
            // CORPS wrap : ARRIERE | COTE | FACADE | COTE | REC, raidisseur desangle
            double xA = L, xB = L + P, xC = 2 * L + P, xD = 2 * L + 2 * P, xE = xD + REC;
            var pts = new System.Collections.Generic.List<(double, double)>
            {
                (0, 0), (xE, 0), (xE, H), (xD, H), (xD, top - D), (xD - D, top)
            };
            foreach (double xf in new[] { xC, xB, xA }) { pts.Add((xf + D, top)); pts.Add((xf, H)); pts.Add((xf - D, top)); }
            pts.Add((D, top)); pts.Add((0, top - D)); pts.Add((0, 0));
            Poly(pts.ToArray(), Cat.Corps);
            foreach (double x in new[] { xA, xB, xC, xD }) Ln(x, 0, x, H, Cat.Raid);
            Ln(0, H, xD, H, Cat.Raid);
            Ln(xD, 0, xD, H, Cat.Rec);
            NoteAt((xD + xE) / 2, H * 0.5, "rec", Cat.Rec);
            NoteAt(L * 0.5, H * 0.45, "ARRIERE", Cat.Cote);
            NoteAt((xA + xB) * 0.5, H * 0.45, "COTE", Cat.Cote);
            NoteAt((xB + xC) * 0.5, H * 0.28, "FACADE", Cat.Cote);
            NoteAt((xC + xD) * 0.5, H * 0.45, "COTE", Cat.Cote);
            NoteAt(xA * 0.5, top + 8, $"desanglage {D:0} a 45\u00B0", Cat.Corps);
            FlatTP(segs, notes, xB);
            FlatArr(segs, notes, 0);
            cursorX = xE + gap;
        }
        else
        {
            // CORPS en U : REC | COTE | FACADE | COTE | REC + dosseret separe
            double xr1 = REC, xc1 = REC + P, xf2 = REC + P + L, xc2 = REC + P + L + P, xe = xc2 + REC;
            var pts = new System.Collections.Generic.List<(double, double)>
            {
                (0, 0), (xe, 0), (xe, H), (xc2, H), (xc2, top - D), (xc2 - D, top)
            };
            foreach (double xf in new[] { xf2, xc1 }) { pts.Add((xf + D, top)); pts.Add((xf, H)); pts.Add((xf - D, top)); }
            pts.Add((xr1 + D, top)); pts.Add((xr1, top - D)); pts.Add((xr1, H)); pts.Add((0, H)); pts.Add((0, 0));
            Poly(pts.ToArray(), Cat.Corps);
            foreach (double x in new[] { xr1, xc1, xf2, xc2 }) Ln(x, 0, x, H, Cat.Raid);
            Ln(xr1, H, xc2, H, Cat.Raid);
            NoteAt(REC / 2, H * 0.5, "rec", Cat.Rec);
            NoteAt(xe - REC / 2, H * 0.5, "rec", Cat.Rec);
            NoteAt((xr1 + xc1) * 0.5, H * 0.45, "COTE", Cat.Cote);
            NoteAt((xc1 + xf2) * 0.5, H * 0.28, "FACADE", Cat.Cote);
            NoteAt((xf2 + xc2) * 0.5, H * 0.45, "COTE", Cat.Cote);
            FlatTP(segs, notes, xc1);
            cursorX = xe + gap;
            DosseretFlat(segs, notes, cursorX);
            cursorX += L + gap;
        }

        FondFlat(segs, notes, cursorX);
    }

    private void DosseretFlat(List<Seg> segs, List<Note> notes, double x0)
    {
        double L = this.L, H = this.H, R = this.Raid, D = DesSize, top = H + R;
        void Ln(double x1, double y1, double x2, double y2, Cat c) => segs.Add(new Seg(new V3(x1, y1, 0), new V3(x2, y2, 0), c));
        var pts = new[] { (x0, 0.0), (x0 + L, 0.0), (x0 + L, top - D), (x0 + L - D, top), (x0 + D, top), (x0, top - D), (x0, 0.0) };
        for (int i = 0; i < pts.Length - 1; i++) Ln(pts[i].Item1, pts[i].Item2, pts[i + 1].Item1, pts[i + 1].Item2, Cat.Corps);
        Ln(x0, H, x0 + L, H, Cat.Raid); // pli raidisseur dosseret
        notes.Add(new Note(new V3(x0 + L * 0.5, H * 0.5, 0), "DOSSERET", Cat.Cote));
        FlatArr(segs, notes, x0);
    }

    private void FondFlat(List<Seg> segs, List<Note> notes, double X)
    {
        double fl = FondL, fp = FondP, TB = Tombee, ha = DesFondAngle;
        // report sur l'arete depuis le coin : e = TB * (1 + tan(ha-45))
        double e = TB * (1 + Math.Tan((ha - 45) * Math.PI / 180.0));
        void Ln(double x1, double y1, double x2, double y2, Cat c) => segs.Add(new Seg(new V3(x1, y1, 0), new V3(x2, y2, 0), c));

        double x0 = X, x1 = X + fl, y0 = 0, y1 = fp;
        // contour avec encoche 25x25 a chaque coin (apex au coin de tombee = contact du fond)
        var pts = new (double, double)[]
        {
            (x0 + e, y0),
            (x1 - e, y0),
            (x1 - TB, y0 + TB),   // apex BR (contact fond)
            (x1, y0 + e),
            (x1, y1 - e),
            (x1 - TB, y1 - TB),   // apex TR
            (x1 - e, y1),
            (x0 + e, y1),
            (x0 + TB, y1 - TB),   // apex TL
            (x0, y1 - e),
            (x0, y0 + e),
            (x0 + TB, y0 + TB),   // apex BL
            (x0 + e, y0),
        };
        for (int i = 0; i < pts.Length - 1; i++) Ln(pts[i].Item1, pts[i].Item2, pts[i + 1].Item1, pts[i + 1].Item2, Cat.Corps);

        // tombees a 25 du bord (pli)
        Ln(X + TB, TB, X + fl - TB, TB, Cat.Raid);
        Ln(X + fl - TB, TB, X + fl - TB, fp - TB, Cat.Raid);
        Ln(X + fl - TB, fp - TB, X + TB, fp - TB, Cat.Raid);
        Ln(X + TB, fp - TB, X + TB, TB, Cat.Raid);

        FlatEP(segs, notes, X + TB, TB);
        notes.Add(new Note(new V3(X + fl * 0.5, fp + 16, 0), $"FOND {fl:0}\u00D7{fp:0} - encoche {TB:0}\u00D7{TB:0} a {ha:0}\u00B0/cote", Cat.Cote));
    }

    private static void FlatRect(List<Seg> segs, double x, double y, double w, double h, Cat c)
    {
        segs.Add(new Seg(new V3(x, y, 0), new V3(x + w, y, 0), c));
        segs.Add(new Seg(new V3(x + w, y, 0), new V3(x + w, y + h, 0), c));
        segs.Add(new Seg(new V3(x + w, y + h, 0), new V3(x, y + h, 0), c));
        segs.Add(new Seg(new V3(x, y + h, 0), new V3(x, y, 0), c));
    }

    private static void FlatCircle(List<Seg> segs, double cx, double cy, double r, Cat c)
    {
        int N = 36;
        var prev = new V3(cx + r, cy, 0);
        for (int i = 1; i <= N; i++)
        {
            double a = (double)i / N * Math.PI * 2;
            var p = new V3(cx + r * Math.Cos(a), cy + r * Math.Sin(a), 0);
            segs.Add(new Seg(prev, p, c));
            prev = p;
        }
    }

    private void FlatTP(List<Seg> segs, List<Note> notes, double panelX)
    {
        double w = TPw, h = TPh;
        double cx = TPcol == "gauche" ? Margin + w / 2 : TPcol == "droite" ? L - Margin - w / 2 : L / 2;
        double cy = TProw == "haut" ? H - Margin - h / 2 : TProw == "bas" ? Margin + h / 2 : H / 2;
        FlatRect(segs, panelX + cx - w / 2, cy - h / 2, w, h, Cat.TP);
        notes.Add(new Note(new V3(panelX + cx, cy, 0), $"TP {w:0}\u00D7{h:0}", Cat.TP));
    }

    private void FlatArr(List<Seg> segs, List<Note> notes, double panelX)
    {
        if (ARforme == "aucune") return;
        double w = ARw, h = ARforme == "rect" ? ARh : ARw;
        double cx = ARcol == "gauche" ? Margin + w / 2 : ARcol == "droite" ? L - Margin - w / 2 : L / 2;
        double cy = ARrow == "haut" ? H - Margin - h / 2 : ARrow == "bas" ? Margin + h / 2 : H / 2;
        if (ARforme == "rond") FlatCircle(segs, panelX + cx, cy, w / 2, Cat.Arr);
        else FlatRect(segs, panelX + cx - w / 2, cy - h / 2, w, h, Cat.Arr);
        string t = ARforme == "rond" ? $"ARR \u00D8{ARw:0}" : ARforme == "carre" ? $"ARR {ARw:0}" : $"ARR {ARw:0}\u00D7{ARh:0}";
        notes.Add(new Note(new V3(panelX + cx, cy, 0), t, Cat.Arr));
    }

    private void FlatEP(List<Seg> segs, List<Note> notes, double fx, double fy)
    {
        // plancher interieur reel du fond (cote boite - jeu) = FondL - 2*tombee
        double floorW = FondL - 2 * Tombee, floorH = FondP - 2 * Tombee;
        double w = EPforme == "rond" ? EPw : EPforme == "carre" ? EPw : EPw;
        double h = EPforme == "rond" ? EPw : EPforme == "carre" ? EPw : EPh;
        double cx = EPcol == "perso" ? EPxCustom
                  : EPcol == "gauche" ? Margin + w / 2
                  : EPcol == "droite" ? floorW - Margin - w / 2 : floorW / 2;
        double cz = EProw == "perso" ? EPzCustom
                  : EProw == "avant" ? floorH - Margin - h / 2
                  : EProw == "arriere" ? Margin + h / 2 : floorH / 2;
        if (EPforme == "rond") FlatCircle(segs, fx + cx, fy + cz, w / 2, Cat.EP);
        else FlatRect(segs, fx + cx - w / 2, fy + cz - h / 2, w, h, Cat.EP);
        string t = EPforme == "rond" ? $"EP \u00D8{EPw:0}" : EPforme == "carre" ? $"EP {EPw:0}" : $"EP {EPw:0}\u00D7{EPh:0}";
        notes.Add(new Note(new V3(fx + cx, fy + cz, 0), t, Cat.EP));
    }

    /// <summary>Texte de decomposition (2 ou 3 pieces) pour le panneau et l'impression.</summary>
    public string Decomp()
    {
        string ep = EPforme == "rond" ? $"ronde \u00D8{EPw:0}" : EPforme == "carre" ? $"carree {EPw:0}" : $"rect {EPw:0}\u00D7{EPh:0}";
        string ar = ARforme == "aucune" ? "lisse" : ARforme == "rond" ? $"ronde \u00D8{ARw:0}" : ARforme == "carre" ? $"carree {ARw:0}" : $"rect {ARw:0}\u00D7{ARh:0}";
        var sb = new StringBuilder();
        if (Back3)
        {
            sb.AppendLine("1 - Corps en U     cote + facade + cote");
            sb.AppendLine($"2 - Dosseret arr.  {ar}");
            sb.AppendLine($"3 - Fond + EP      {FondL:0}\u00D7{FondP:0}");
        }
        else
        {
            sb.AppendLine("1 - Corps (wrap)   4 faces - rec.arr 30");
            sb.AppendLine($"2 - Fond + EP      {FondL:0}\u00D7{FondP:0}");
        }
        sb.AppendLine();
        sb.AppendLine($"Hauteur finie = {H:0} - raidisseur {Raid:0}");
        sb.AppendLine($"interne (flan {H + Raid:0}). Fond = cote +");
        sb.AppendLine($"2x tombee (200 -> 247). EP {ep}.");
        sb.AppendLine($"Arriere : {ar} (sortie toiture).");
        return sb.ToString();
    }
}
