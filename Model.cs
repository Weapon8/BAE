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
    public string EPcol = "centre", EProw = "centre"; // centre | avant | arriere | gauche | droite

    // ----- arriere (sortie toiture) -----
    public string ARforme = "aucune"; // aucune | rond | carre | rect
    public double ARw = 100, ARh = 100;
    public string ARcol = "centre", ARrow = "milieu";

    public bool Back3 = false;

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
            double cx = EPcol == "gauche" ? -hx + Margin + w / 2 : EPcol == "droite" ? hx - Margin - w / 2 : 0;
            double cz = EProw == "avant" ? hz - Margin - h / 2 : EProw == "arriere" ? -hz + Margin + h / 2 : 0;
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
