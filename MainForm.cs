using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BAE;

public class MainForm : Form
{
    private readonly Model m = new();
    private Viewer3D viewer = null!;

    // champs cotes
    private NumericUpDown nL = null!, nP = null!, nH = null!, nR = null!;
    private NumericUpDown nTW = null!, nTH = null!;
    private NumericUpDown nEW = null!, nEH = null!;
    private NumericUpDown nAW = null!, nAH = null!;
    private ComboBox cEF = null!, cAF = null!;
    private ComboBox cTPc = null!, cTPr = null!, cEPc = null!, cEPr = null!, cARc = null!, cARr = null!;
    private PosGroup pTPx = null!, pTPy = null!, pEPx = null!, pEPz = null!, pARx = null!, pARy = null!;
    private CheckBox chkBack3 = null!, chkAnnot = null!;
    private Label lblDecomp = null!, lblWarn = null!;
    private Button b3d = null!, bflat = null!;
    private bool _ready;

    /// <summary>Saisie "perso" d'une position : depuis quel cote, cote au bord ou a l'axe, valeur.</summary>
    private sealed class PosGroup
    {
        public ComboBox From = null!, Ref = null!;
        public NumericUpDown Val = null!;
        public Control[] Rows = Array.Empty<Control>();
        public string[] FromVals = Array.Empty<string>();
        public string FromV => FromVals[Math.Max(0, From.SelectedIndex)];
        public string RefV => Ref.SelectedIndex == 1 ? "axe" : "bord";
        public double V => (double)Val.Value;
        public void Show(bool v) { foreach (var r in Rows) r.Visible = v; }
    }

    public MainForm()
    {
        Text = "TolTem  ·  Boite a eaux (BAE)";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 640);
        Size = new Size(1180, 780);
        BackColor = Theme.Bg;
        ForeColor = Theme.Txt;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.Font;
        TryLoadIcon();

        BuildUi();
        viewer.Model = m;
        _ready = true;
        Apply();
        SetMode(Viewer3D.ViewMode.ThreeD);
    }

    private void TryLoadIcon()
    {
        try
        {
            string p = Path.Combine(AppContext.BaseDirectory, "toltem.ico");
            if (File.Exists(p)) Icon = new Icon(p);
        }
        catch { /* ignore */ }
    }

    // ---------------- UI ----------------
    private void BuildUi()
    {
        // zone vue : barre d'onglets en haut + viewer
        var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        Controls.Add(right);

        viewer = new Viewer3D { Dock = DockStyle.Fill };
        var topBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Theme.Panel };
        right.Controls.Add(viewer);
        right.Controls.Add(topBar);

        b3d = TopBtn("Vue 3D", 8);
        bflat = TopBtn("Vue a plat cotee", 124);
        bflat.Width = 130;
        b3d.Click += (_, _) => SetMode(Viewer3D.ViewMode.ThreeD);
        bflat.Click += (_, _) => SetMode(Viewer3D.ViewMode.Flat);
        topBar.Controls.Add(b3d);
        topBar.Controls.Add(bflat);
        topBar.Controls.Add(new Label
        {
            Text = "molette : zoom  ·  double-clic : recadrer",
            ForeColor = Theme.Muted, Font = new Font("Segoe UI", 8f), AutoSize = true, Left = 266, Top = 13
        });

        var left = new Panel { Dock = DockStyle.Left, Width = 330, BackColor = Theme.Panel, AutoScroll = true, Padding = new Padding(12) };
        Controls.Add(left);

        var flow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MaximumSize = new Size(292, 0),
            Location = new Point(0, 0)
        };
        left.Controls.Add(flow);

        flow.Controls.Add(Title("BOITE A EAUX  ·  BAE"));
        flow.Controls.Add(Sub("Configurateur — suite TolTem"));

        flow.Controls.Add(Header("Corps"));
        flow.Controls.Add(Row("Longueur", nL = Num(m.L, 50, 9999)));
        flow.Controls.Add(Row("Largeur", nP = Num(m.P, 50, 9999)));
        flow.Controls.Add(Row("Hauteur", nH = Num(m.H, 50, 9999)));
        flow.Controls.Add(Row("Raidisseur", nR = Num(m.Raid, 0, 60)));

        flow.Controls.Add(Header("Trop-plein (facade)"));
        flow.Controls.Add(Row("Largeur", nTW = Num(m.TPw, 10, 2000)));
        flow.Controls.Add(Row("Hauteur", nTH = Num(m.TPh, 5, 2000)));
        flow.Controls.Add(Row("Horizontal", cTPc = Combo(new[] { "Gauche", "Centre", "Droite", "Personnalise" }, 1)));
        pTPx = Pos(flow, new[] { "Gauche", "Droite" }, new[] { "gauche", "droite" }, 0, "TP", 1, m.TPxCustom, "cote (mm)");
        flow.Controls.Add(Row("Vertical", cTPr = Combo(new[] { "Haut", "Milieu", "Bas", "Personnalise" }, 1)));
        pTPy = Pos(flow, new[] { "Bas", "Haut" }, new[] { "bas", "haut" }, 0, "TP", 1, m.TPyCustom, "cote (mm)");

        flow.Controls.Add(Header("EP / naissance (fond)"));
        flow.Controls.Add(Hint("Cotes prises depuis le cote plie du fond (pli de la tombee). Sur le flan : + tombee " + $"{m.Tombee:0}."));
        flow.Controls.Add(Row("Forme", cEF = Combo(new[] { "Ronde", "Carree", "Rectangle" }, 0)));
        flow.Controls.Add(Row("Ø / largeur", nEW = Num(m.EPw, 10, 2000)));
        flow.Controls.Add(Row("Profondeur", nEH = Num(m.EPh, 10, 2000)));
        flow.Controls.Add(Row("Horizontal", cEPc = Combo(new[] { "Gauche", "Centre", "Droite", "Personnalise" }, 1)));
        pEPx = Pos(flow, new[] { "Gauche", "Droite" }, new[] { "gauche", "droite" }, 0, "EP", 0, m.EPxCustom, "du pli (mm)");
        flow.Controls.Add(Row("Av. / arr.", cEPr = Combo(new[] { "Avant", "Centre", "Arriere", "Personnalise" }, 1)));
        pEPz = Pos(flow, new[] { "Arriere", "Avant" }, new[] { "arriere", "avant" }, 0, "EP", 0, m.EPzCustom, "du pli (mm)");

        flow.Controls.Add(Header("Arriere (sortie toiture)"));
        flow.Controls.Add(Hint("Gauche / droite vus de face (cote facade). Cotes depuis l'arete pliee, le pied ou le pli du raidisseur."));
        flow.Controls.Add(Row("Ouverture", cAF = Combo(new[] { "Aucune", "Ronde", "Carree", "Rectangle" }, 0)));
        flow.Controls.Add(Row("Ø / largeur", nAW = Num(m.ARw, 10, 2000)));
        flow.Controls.Add(Row("Hauteur", nAH = Num(m.ARh, 10, 2000)));
        flow.Controls.Add(Row("Horizontal", cARc = Combo(new[] { "Gauche", "Centre", "Droite", "Personnalise" }, 1)));
        pARx = Pos(flow, new[] { "Gauche", "Droite" }, new[] { "gauche", "droite" }, 0, "ouv.", 0, m.ARxCustom, "cote (mm)");
        flow.Controls.Add(Row("Vertical", cARr = Combo(new[] { "Haut", "Milieu", "Bas", "Personnalise" }, 1)));
        pARy = Pos(flow, new[] { "Bas", "Haut" }, new[] { "bas", "haut" }, 0, "ouv.", 0, m.ARyCustom, "cote (mm)");

        flow.Controls.Add(Header("Decomposition"));
        chkBack3 = new CheckBox { Text = "Dosseret arriere lisse separe (3 pieces)", ForeColor = Theme.Txt, AutoSize = false, Width = 288, Height = 38 };
        chkBack3.CheckedChanged += Apply;
        flow.Controls.Add(chkBack3);

        lblDecomp = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(288, 0),
            ForeColor = Theme.Muted,
            Font = new Font("Consolas", 8.25f),
            Margin = new Padding(0, 2, 0, 6)
        };
        flow.Controls.Add(lblDecomp);

        lblWarn = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(288, 0),
            ForeColor = Theme.Warn,
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8),
            Visible = false
        };
        flow.Controls.Add(lblWarn);

        flow.Controls.Add(Header("Sortie"));
        flow.Controls.Add(LegendPanel());
        flow.Controls.Add(Btn("Imprimer (validation client)", false, (_, _) => DoPrint()));
        chkAnnot = new CheckBox { Text = "DXF : tracage + cotes + textes (calques TRACAGE / COTATION / INFOS)", Checked = true, ForeColor = Theme.Txt, AutoSize = false, Width = 288, Height = 40, Margin = new Padding(0, 8, 0, 0) };
        flow.Controls.Add(chkAnnot);
        flow.Controls.Add(Btn("Exporter les flans (1 DXF par piece)", true, (_, _) => DoExportDxf()));

        var sig = new Label { Text = "Made with love by weapon666 pour TolTem", ForeColor = Color.FromArgb(0x4A, 0x52, 0x5E), Font = new Font("Segoe UI", 7.5f), AutoSize = false, Width = 288, Height = 24, Margin = new Padding(0, 12, 0, 0) };
        flow.Controls.Add(sig);
    }

    private Label Title(string t) => new() { Text = t, ForeColor = Theme.Txt, Font = new Font("Segoe UI", 10f, FontStyle.Bold), AutoSize = false, Width = 288, Height = 24 };
    private Label Sub(string t) => new() { Text = t, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 8f), AutoSize = false, Width = 288, Height = 22 };
    private Label Hint(string t) => new() { Text = t, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 7.5f, FontStyle.Italic), AutoSize = true, MaximumSize = new Size(288, 0), Margin = new Padding(0, 0, 0, 4) };

    private Label Header(string t) => new()
    {
        Text = t.ToUpperInvariant(),
        ForeColor = Theme.Muted,
        Font = new Font("Segoe UI", 8f, FontStyle.Bold),
        AutoSize = false,
        Width = 288,
        Height = 26,
        Padding = new Padding(0, 8, 0, 2),
        BorderStyle = BorderStyle.None
    };

    private Panel Row(string label, Control ctrl)
    {
        var p = new Panel { Width = 288, Height = 30, Margin = new Padding(0, 1, 0, 1) };
        var l = new Label { Text = label, ForeColor = Theme.Muted, AutoSize = false, Width = 108, Height = 26, Top = 3, Left = 0, TextAlign = ContentAlignment.MiddleLeft };
        ctrl.Left = 112; ctrl.Top = 3; ctrl.Width = 176;
        p.Controls.Add(l);
        p.Controls.Add(ctrl);
        return p;
    }

    /// <summary>Lignes "perso" : depuis / cote au bord ou a l'axe / valeur (masquees hors mode perso).</summary>
    private PosGroup Pos(FlowLayoutPanel flow, string[] fromLabels, string[] fromVals, int fromSel, string what, int refSel, double val, string valLabel)
    {
        var g = new PosGroup { FromVals = fromVals };
        var r1 = Row("   depuis", g.From = Combo(fromLabels, fromSel));
        var r2 = Row("   cote au", g.Ref = Combo(new[] { "Bord " + what, "Axe " + what }, refSel));
        var r3 = Row("   " + valLabel, g.Val = Num(val, 0, 9999, 1));
        g.Rows = new Control[] { r1, r2, r3 };
        flow.Controls.Add(r1);
        flow.Controls.Add(r2);
        flow.Controls.Add(r3);
        return g;
    }

    private NumericUpDown Num(double val, double min, double max, int decimals = 0)
    {
        var n = new NumericUpDown
        {
            Minimum = (decimal)min,
            Maximum = (decimal)max,
            DecimalPlaces = decimals,
            Increment = 1,
            Value = (decimal)Math.Max(min, Math.Min(max, val)),
            BackColor = Theme.Input,
            ForeColor = Theme.Txt,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Right
        };
        n.ValueChanged += Apply;
        return n;
    }

    private ComboBox Combo(string[] items, int sel)
    {
        var c = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Theme.Input,
            ForeColor = Theme.Txt,
            FlatStyle = FlatStyle.Flat
        };
        c.Items.AddRange(items);
        c.SelectedIndex = sel;
        c.SelectedIndexChanged += Apply;
        return c;
    }

    private Button Btn(string text, bool ghost, EventHandler onClick)
    {
        var b = new Button
        {
            Text = text,
            Width = 288,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            ForeColor = ghost ? Theme.Acc : Color.FromArgb(0x10, 0x14, 0x1A),
            BackColor = ghost ? Theme.Panel : Theme.Acc,
            Margin = new Padding(0, 6, 0, 0),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Theme.Acc;
        b.FlatAppearance.BorderSize = 1;
        b.Click += onClick;
        return b;
    }

    private Button TopBtn(string text, int left)
    {
        var b = new Button
        {
            Text = text,
            Left = left,
            Top = 7,
            Width = 110,
            Height = 26,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Input,
            ForeColor = Theme.Txt,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Theme.Line;
        return b;
    }

    private void SetMode(Viewer3D.ViewMode mode)
    {
        viewer.Mode = mode;
        bool is3d = mode == Viewer3D.ViewMode.ThreeD;
        b3d.BackColor = is3d ? Theme.Acc : Theme.Input;
        b3d.ForeColor = is3d ? Color.FromArgb(0x10, 0x14, 0x1A) : Theme.Txt;
        bflat.BackColor = is3d ? Theme.Input : Theme.Acc;
        bflat.ForeColor = is3d ? Theme.Txt : Color.FromArgb(0x10, 0x14, 0x1A);
        viewer.ResetView();
    }

    private Panel LegendPanel()
    {
        var p = new Panel { Width = 288, Height = 26 };
        void Dot(int x, Color c, string t)
        {
            p.Controls.Add(new Panel { Left = x, Top = 7, Width = 10, Height = 10, BackColor = c });
            p.Controls.Add(new Label { Left = x + 12, Top = 5, Width = 34, Height = 16, Text = t, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 7f) });
        }
        Dot(0, Theme.Acc, "plis");
        Dot(48, Theme.TP, "TP");
        Dot(90, Theme.EP, "EP");
        Dot(132, Theme.Arr, "arr.");
        Dot(178, Theme.Rec, "rec.");
        Dot(226, Theme.Dim, "cotes");
        return p;
    }

    // ---------------- logique ----------------
    private static string ColMap(int i) => i == 0 ? "gauche" : i == 2 ? "droite" : i == 3 ? "perso" : "centre";
    private static string RowMap(int i) => i == 0 ? "haut" : i == 2 ? "bas" : i == 3 ? "perso" : "milieu";
    private static string EpRowMap(int i) => i == 0 ? "avant" : i == 2 ? "arriere" : i == 3 ? "perso" : "centre";
    private static string EpFormeMap(int i) => i == 0 ? "rond" : i == 1 ? "carre" : "rect";
    private static string ArFormeMap(int i) => i == 0 ? "aucune" : i == 1 ? "rond" : i == 2 ? "carre" : "rect";

    private void Apply(object? s = null, EventArgs? e = null)
    {
        if (!_ready) return;

        m.L = (double)nL.Value; m.P = (double)nP.Value; m.H = (double)nH.Value; m.Raid = (double)nR.Value;

        m.TPw = (double)nTW.Value; m.TPh = (double)nTH.Value;
        m.TPcol = ColMap(cTPc.SelectedIndex); m.TProw = RowMap(cTPr.SelectedIndex);
        m.TPxFrom = pTPx.FromV; m.TPxRef = pTPx.RefV; m.TPxCustom = pTPx.V;
        m.TPyFrom = pTPy.FromV; m.TPyRef = pTPy.RefV; m.TPyCustom = pTPy.V;

        m.EPforme = EpFormeMap(cEF.SelectedIndex); m.EPw = (double)nEW.Value; m.EPh = (double)nEH.Value;
        m.EPcol = ColMap(cEPc.SelectedIndex); m.EProw = EpRowMap(cEPr.SelectedIndex);
        m.EPxFrom = pEPx.FromV; m.EPxRef = pEPx.RefV; m.EPxCustom = pEPx.V;
        m.EPzFrom = pEPz.FromV; m.EPzRef = pEPz.RefV; m.EPzCustom = pEPz.V;

        m.ARforme = ArFormeMap(cAF.SelectedIndex); m.ARw = (double)nAW.Value; m.ARh = (double)nAH.Value;
        m.ARcol = ColMap(cARc.SelectedIndex); m.ARrow = RowMap(cARr.SelectedIndex);
        m.ARxFrom = pARx.FromV; m.ARxRef = pARx.RefV; m.ARxCustom = pARx.V;
        m.ARyFrom = pARy.FromV; m.ARyRef = pARy.RefV; m.ARyCustom = pARy.V;

        m.Back3 = chkBack3.Checked;

        bool ar = m.ARforme != "aucune";
        nEH.Enabled = m.EPforme == "rect";
        nAW.Enabled = ar;
        nAH.Enabled = m.ARforme == "rect";
        cARc.Enabled = ar;
        cARr.Enabled = ar;

        SuspendLayout();
        pTPx.Show(m.TPcol == "perso");
        pTPy.Show(m.TProw == "perso");
        pEPx.Show(m.EPcol == "perso");
        pEPz.Show(m.EProw == "perso");
        pARx.Show(ar && m.ARcol == "perso");
        pARy.Show(ar && m.ARrow == "perso");

        lblDecomp.Text = m.Decomp();
        var w = m.Warnings();
        lblWarn.Text = string.Join(Environment.NewLine, w.Select(x => "⚠ " + x));
        lblWarn.Visible = w.Count > 0;
        ResumeLayout(true);

        viewer.Invalidate();
    }

    // ---------------- impression ----------------
    private void DoPrint()
    {
        var doc = new PrintDocument();
        doc.PrintPage += (s, e) =>
        {
            var g = e.Graphics!;
            var mb = e.MarginBounds;
            using var tf = new Font("Arial", 15, FontStyle.Bold);
            using var bf = new Font("Consolas", 8);
            using var sf = new Font("Arial", 8, FontStyle.Italic);

            g.DrawString("Boite a eaux — fiche de validation", tf, Brushes.Black, mb.Left, mb.Top);
            g.DrawString("Suite TolTem  ·  " + DateTime.Now.ToString("dd/MM/yyyy"), bf, Brushes.Gray, mb.Left, mb.Top + 26);

            int imgW = mb.Width, y = mb.Top + 46;
            int h3 = 250, hf = 230;
            using (var bmp = viewer.Snapshot(imgW, h3, Viewer3D.ViewMode.ThreeD))
                g.DrawImage(bmp, mb.Left, y);
            g.DrawRectangle(Pens.LightGray, mb.Left, y, imgW, h3);
            y += h3 + 6;
            using (var bmp = viewer.Snapshot(imgW, hf, Viewer3D.ViewMode.Flat))
                g.DrawImage(bmp, mb.Left, y);
            g.DrawRectangle(Pens.LightGray, mb.Left, y, imgW, hf);
            y += hf + 12;

            foreach (var line in m.CoteLines())
            {
                g.DrawString(line, bf, line.StartsWith("!") ? Brushes.DarkOrange : Brushes.Black, mb.Left, y);
                y += 13;
            }

            g.DrawString("Made with love by weapon666 pour TolTem", sf, Brushes.Gray, mb.Left, y + 8);
        };

        using var dlg = new PrintPreviewDialog { Document = doc, Width = 920, Height = 760 };
        dlg.ShowDialog();
    }

    // ---------------- export DXF (1 fichier par piece) ----------------
    private void DoExportDxf()
    {
        var parts = m.BuildParts();
        var w = m.Warnings();
        if (w.Count > 0 &&
            MessageBox.Show("Attention :\n\n" + string.Join("\n", w.Select(x => "- " + x)) + "\n\nExporter quand meme ?",
                "BAE", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        string suffixes = string.Join(", ", parts.Select((p, i) => $"_P{i + 1}_{p.Tag}"));
        using var sfd = new SaveFileDialog
        {
            Filter = "DXF (*.dxf)|*.dxf",
            OverwritePrompt = false,
            Title = $"Nom de base — 1 DXF par piece ({suffixes})",
            FileName = $"BAE_{m.L:0}x{m.P:0}x{m.H:0}.dxf"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            var paths = DxfWriter.PartPaths(sfd.FileName, parts);
            var exist = paths.FindAll(File.Exists);
            if (exist.Count > 0 &&
                MessageBox.Show("Ces fichiers existent deja :\n\n" + string.Join("\n", exist.Select(Path.GetFileName)) + "\n\nLes remplacer ?",
                    "BAE", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var files = DxfWriter.WriteParts(sfd.FileName, m, chkAnnot.Checked);
            MessageBox.Show(
                $"{files.Count} DXF generes ({(m.Back3 ? "3 pieces, dosseret separe" : "2 pieces")}) dans :\n{Path.GetDirectoryName(files[0])}\n\n" +
                string.Join("\n", files.Select(f => "  " + Path.GetFileName(f))) +
                (chkAnnot.Checked ? "\n\n(contour + ouvertures sur DECOUPE, plis TRACAGE, cotes COTATION, textes INFOS)"
                                  : "\n\n(DECOUPE seul : contour + ouvertures)") +
                "\nVue face exterieure.",
                "BAE", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur : " + ex.Message, "BAE", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
