using System;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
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
    private NumericUpDown nEPx = null!, nEPz = null!;
    private NumericUpDown nAW = null!, nAH = null!;
    private ComboBox cEF = null!, cAF = null!;
    private ComboBox cTPc = null!, cTPr = null!, cEPc = null!, cEPr = null!, cARc = null!, cARr = null!;
    private CheckBox chkBack3 = null!;
    private Label lblDecomp = null!;
    private Button b3d = null!, bflat = null!;

    public MainForm()
    {
        Text = "TolTem  \u00B7  Boite a eaux (BAE)";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 640);
        Size = new Size(1120, 740);
        BackColor = Theme.Bg;
        ForeColor = Theme.Txt;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.Font;
        TryLoadIcon();

        BuildUi();
        viewer.Model = m;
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
        bflat = TopBtn("Vue a plat", 124);
        b3d.Click += (_, _) => SetMode(Viewer3D.ViewMode.ThreeD);
        bflat.Click += (_, _) => SetMode(Viewer3D.ViewMode.Flat);
        topBar.Controls.Add(b3d);
        topBar.Controls.Add(bflat);

        var left = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Theme.Panel, AutoScroll = true, Padding = new Padding(12) };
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

        flow.Controls.Add(Title("BOITE A EAUX  \u00B7  BAE"));
        flow.Controls.Add(Sub("Configurateur \u2014 suite TolTem"));

        flow.Controls.Add(Header("Corps"));
        flow.Controls.Add(Row("Longueur", nL = Num(m.L, 50, 9999)));
        flow.Controls.Add(Row("Largeur", nP = Num(m.P, 50, 9999)));
        flow.Controls.Add(Row("Hauteur", nH = Num(m.H, 50, 9999)));
        flow.Controls.Add(Row("Raidisseur", nR = Num(m.Raid, 0, 60)));

        flow.Controls.Add(Header("Trop-plein (facade)"));
        flow.Controls.Add(Row("Largeur", nTW = Num(m.TPw, 10, 2000)));
        flow.Controls.Add(Row("Hauteur", nTH = Num(m.TPh, 5, 2000)));
        flow.Controls.Add(Row("Horizontal", cTPc = Combo(new[] { "Gauche", "Centre", "Droite" }, 1)));
        flow.Controls.Add(Row("Vertical", cTPr = Combo(new[] { "Haut", "Milieu", "Bas" }, 1)));

        flow.Controls.Add(Header("EP / naissance (fond)"));
        flow.Controls.Add(Row("Forme", cEF = Combo(new[] { "Ronde", "Carree", "Rectangle" }, 0)));
        flow.Controls.Add(Row("\u00D8 / largeur", nEW = Num(m.EPw, 10, 2000)));
        flow.Controls.Add(Row("Profondeur", nEH = Num(m.EPh, 10, 2000)));
        flow.Controls.Add(Row("Horizontal", cEPc = Combo(new[] { "Gauche", "Centre", "Droite", "Personnalise" }, 1)));
        flow.Controls.Add(Row("X depuis gauche", nEPx = Num(m.EPxCustom, 0, 9999)));
        flow.Controls.Add(Row("Profondeur", cEPr = Combo(new[] { "Avant", "Centre", "Arriere", "Personnalise" }, 1)));
        flow.Controls.Add(Row("Z depuis arriere", nEPz = Num(m.EPzCustom, 0, 9999)));

        flow.Controls.Add(Header("Arriere (sortie toiture)"));
        flow.Controls.Add(Row("Ouverture", cAF = Combo(new[] { "Aucune", "Ronde", "Carree", "Rectangle" }, 0)));
        flow.Controls.Add(Row("\u00D8 / largeur", nAW = Num(m.ARw, 10, 2000)));
        flow.Controls.Add(Row("Hauteur", nAH = Num(m.ARh, 10, 2000)));
        flow.Controls.Add(Row("Horizontal", cARc = Combo(new[] { "Gauche", "Centre", "Droite" }, 1)));
        flow.Controls.Add(Row("Vertical", cARr = Combo(new[] { "Haut", "Milieu", "Bas" }, 1)));

        flow.Controls.Add(Header("Decomposition"));
        chkBack3 = new CheckBox { Text = "Dosseret arriere lisse separe (3 pieces)", ForeColor = Theme.Txt, AutoSize = false, Width = 288, Height = 38 };
        chkBack3.CheckedChanged += Apply;
        flow.Controls.Add(chkBack3);

        lblDecomp = new Label
        {
            AutoSize = false,
            Width = 288,
            Height = 130,
            ForeColor = Theme.Muted,
            Font = new Font("Consolas", 8.25f),
            Margin = new Padding(0, 2, 0, 8)
        };
        flow.Controls.Add(lblDecomp);

        flow.Controls.Add(Header("Sortie"));
        flow.Controls.Add(LegendPanel());
        flow.Controls.Add(Btn("Imprimer (validation client)", false, (_, _) => DoPrint()));
        flow.Controls.Add(Btn("Exporter le flan (DXF)", true, (_, _) => DoExportDxf()));

        var sig = new Label { Text = "Made with love by weapon666 pour TolTem", ForeColor = Color.FromArgb(0x4A, 0x52, 0x5E), Font = new Font("Segoe UI", 7.5f), AutoSize = false, Width = 288, Height = 24, Margin = new Padding(0, 12, 0, 0) };
        flow.Controls.Add(sig);
    }

    private Label Title(string t) => new() { Text = t, ForeColor = Theme.Txt, Font = new Font("Segoe UI", 10f, FontStyle.Bold), AutoSize = false, Width = 288, Height = 24 };
    private Label Sub(string t) => new() { Text = t, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 8f), AutoSize = false, Width = 288, Height = 22 };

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

    private NumericUpDown Num(double val, double min, double max)
    {
        var n = new NumericUpDown
        {
            Minimum = (decimal)min,
            Maximum = (decimal)max,
            Value = (decimal)Math.Max(min, Math.Min(max, val)),
            DecimalPlaces = 0,
            Increment = 1,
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
        viewer.Invalidate();
    }

    private Panel LegendPanel()
    {
        var p = new Panel { Width = 288, Height = 26 };
        void Dot(int x, Color c, string t)
        {
            p.Controls.Add(new Panel { Left = x, Top = 7, Width = 10, Height = 10, BackColor = c });
            p.Controls.Add(new Label { Left = x + 12, Top = 5, Width = 38, Height = 16, Text = t, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 7f) });
        }
        Dot(0, Theme.Acc, "raid.");
        Dot(56, Theme.TP, "TP");
        Dot(100, Theme.EP, "EP");
        Dot(142, Theme.Arr, "arr.");
        Dot(192, Theme.Rec, "rec.");
        return p;
    }

    // ---------------- logique ----------------
    private static string ColMap(int i) => i == 0 ? "gauche" : i == 2 ? "droite" : i == 3 ? "perso" : "centre";
    private static string RowMap(int i) => i == 0 ? "haut" : i == 2 ? "bas" : "milieu";
    private static string EpRowMap(int i) => i == 0 ? "avant" : i == 2 ? "arriere" : i == 3 ? "perso" : "centre";
    private static string EpFormeMap(int i) => i == 0 ? "rond" : i == 1 ? "carre" : "rect";
    private static string ArFormeMap(int i) => i == 0 ? "aucune" : i == 1 ? "rond" : i == 2 ? "carre" : "rect";

    private void Apply(object? s = null, EventArgs? e = null)
    {
        m.L = (double)nL.Value; m.P = (double)nP.Value; m.H = (double)nH.Value; m.Raid = (double)nR.Value;
        m.TPw = (double)nTW.Value; m.TPh = (double)nTH.Value;
        m.TPcol = ColMap(cTPc.SelectedIndex); m.TProw = RowMap(cTPr.SelectedIndex);
        m.EPforme = EpFormeMap(cEF.SelectedIndex); m.EPw = (double)nEW.Value; m.EPh = (double)nEH.Value;
        m.EPcol = ColMap(cEPc.SelectedIndex); m.EProw = EpRowMap(cEPr.SelectedIndex);
        m.EPxCustom = (double)nEPx.Value; m.EPzCustom = (double)nEPz.Value;
        m.ARforme = ArFormeMap(cAF.SelectedIndex); m.ARw = (double)nAW.Value; m.ARh = (double)nAH.Value;
        m.ARcol = ColMap(cARc.SelectedIndex); m.ARrow = RowMap(cARr.SelectedIndex);
        m.Back3 = chkBack3.Checked;

        nEH.Enabled = m.EPforme == "rect";
        nEPx.Enabled = m.EPcol == "perso";
        nEPz.Enabled = m.EProw == "perso";
        nAW.Enabled = m.ARforme != "aucune";
        nAH.Enabled = m.ARforme == "rect";

        lblDecomp.Text = m.Decomp();
        viewer.Invalidate();
    }

    // ---------------- impression ----------------
    private string[] CoteLines()
    {
        string ep = m.EPforme == "rond" ? $"ronde \u00D8{m.EPw:0}" : m.EPforme == "carre" ? $"carree {m.EPw:0}" : $"rect {m.EPw:0}\u00D7{m.EPh:0}";
        string ar = m.ARforme == "aucune" ? "lisse" : m.ARforme == "rond" ? $"ronde \u00D8{m.ARw:0}" : m.ARforme == "carre" ? $"carree {m.ARw:0}" : $"rect {m.ARw:0}\u00D7{m.ARh:0}";
        string epCol = m.EPcol == "perso" ? $"X{m.EPxCustom:0} depuis gauche" : m.EPcol;
        string epRow = m.EProw == "perso" ? $"Z{m.EPzCustom:0} depuis arriere" : m.EProw;
        return new[]
        {
            $"Longueur (L)        : {m.L:0} mm",
            $"Largeur             : {m.P:0} mm",
            $"Hauteur finie       : {m.H:0} mm",
            $"Raidisseur interne  : {m.Raid:0} mm  (flan {m.H + m.Raid:0})",
            $"Trop-plein          : {m.TPw:0}x{m.TPh:0} mm  ({m.TProw}/{m.TPcol})",
            $"EP / naissance      : {ep}  ({epRow}/{epCol})",
            $"Sortie toiture arr. : {ar}",
            $"Fond                : {m.FondL:0}x{m.FondP:0} mm",
            $"Decomposition       : {(m.Back3 ? "3 pieces (dosseret separe)" : "2 pieces (corps + fond)")}",
        };
    }

    private void DoPrint()
    {
        var doc = new PrintDocument();
        doc.PrintPage += (s, e) =>
        {
            var g = e.Graphics!;
            var mb = e.MarginBounds;
            using var tf = new Font("Arial", 15, FontStyle.Bold);
            using var bf = new Font("Consolas", 9);
            using var sf = new Font("Arial", 8, FontStyle.Italic);

            g.DrawString("Boite a eaux \u2014 fiche de validation", tf, Brushes.Black, mb.Left, mb.Top);
            g.DrawString("Suite TolTem  \u00B7  " + DateTime.Now.ToString("dd/MM/yyyy"), bf, Brushes.Gray, mb.Left, mb.Top + 26);

            int imgW = Math.Min(560, mb.Width), imgH = 340;
            using (var bmp = viewer.Snapshot(imgW, imgH))
                g.DrawImage(bmp, mb.Left, mb.Top + 48);
            g.DrawRectangle(Pens.LightGray, mb.Left, mb.Top + 48, imgW, imgH);

            int ty = mb.Top + 48 + imgH + 18;
            foreach (var line in CoteLines()) { g.DrawString(line, bf, Brushes.Black, mb.Left, ty); ty += 17; }

            g.DrawString("Made with love by weapon666 pour TolTem", sf, Brushes.Gray, mb.Left, ty + 10);
        };

        using var dlg = new PrintPreviewDialog { Document = doc, Width = 920, Height = 720 };
        dlg.ShowDialog();
    }

    private void DoExportDxf()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "DXF (*.dxf)|*.dxf",
            FileName = $"flan_bae_{m.L:0}x{m.P:0}x{m.H:0}.dxf"
        };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            File.WriteAllText(sfd.FileName, DxfWriter.FlatDxf(m));
            MessageBox.Show("Flan DXF exporte :\n" + sfd.FileName, "BAE", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
