using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BAE;

/// <summary>Vue 3D fil-de-fer (GDI+, sans dependance externe). Orbite a la souris, zoom molette.</summary>
public class Viewer3D : Control
{
    public enum ViewMode { ThreeD, Flat }
    public ViewMode Mode = ViewMode.ThreeD;

    public Model Model = new();

    private double _rotX = -0.5, _rotY = 0.7, _zoom = 1.0;
    private Point _last;
    private bool _drag;
    private readonly List<Seg> _segs = new();
    private readonly List<Note> _notes = new();

    public Viewer3D()
    {
        DoubleBuffered = true;
        BackColor = Theme.Bg;
        TabStop = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _drag = true; _last = e.Location; Focus(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _drag = false; }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_drag || Mode == ViewMode.Flat) return;
        _rotY += (e.X - _last.X) * 0.01;
        _rotX += (e.Y - _last.Y) * 0.01;
        _rotX = Math.Max(-1.4, Math.Min(1.4, _rotX));
        _last = e.Location;
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _zoom *= e.Delta > 0 ? 1.1 : 0.9;
        _zoom = Math.Max(0.3, Math.Min(4.0, _zoom));
        Invalidate();
    }

    private static Color Col(Cat c, bool print) => c switch
    {
        Cat.Corps => print ? Color.FromArgb(0x33, 0x33, 0x33) : Theme.Corps,
        Cat.Raid  => print ? Color.FromArgb(0xC8, 0x5F, 0x12) : Theme.Acc,
        Cat.TP    => print ? Color.FromArgb(0x15, 0x65, 0xC0) : Theme.TP,
        Cat.EP    => print ? Color.FromArgb(0x2E, 0x7D, 0x32) : Theme.EP,
        Cat.Arr   => print ? Color.FromArgb(0x6A, 0x1B, 0x9A) : Theme.Arr,
        Cat.Rec   => print ? Color.FromArgb(0x9E, 0x7B, 0x1E) : Theme.Rec,
        _         => print ? Color.FromArgb(0x55, 0x55, 0x55) : Theme.Muted,
    };

    private (double x, double y) Rot(V3 p)
    {
        double X = p.X, Y = p.Y - Model.H / 2, Z = p.Z;
        double cy = Math.Cos(_rotY), sy = Math.Sin(_rotY);
        double x1 = X * cy + Z * sy;
        double z1 = -X * sy + Z * cy;
        double cx = Math.Cos(_rotX), sx = Math.Sin(_rotX);
        double y2 = Y * cx - z1 * sx;
        return (x1, y2);
    }

    /// <summary>Rendu dans un Graphics arbitraire (ecran ou impression).</summary>
    public void Render(Graphics g, Rectangle area, bool print)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        if (print) g.Clear(Color.White);

        if (Mode == ViewMode.Flat) Model.BuildFlat(_segs, _notes);
        else Model.Build(_segs, _notes);
        if (_segs.Count == 0) return;

        (double x, double y) Tr(V3 p) => Mode == ViewMode.Flat ? (p.X, p.Y) : Rot(p);

        var ra = new (double x, double y)[_segs.Count];
        var rb = new (double x, double y)[_segs.Count];
        double minx = 1e9, maxx = -1e9, miny = 1e9, maxy = -1e9;
        for (int i = 0; i < _segs.Count; i++)
        {
            ra[i] = Tr(_segs[i].A);
            rb[i] = Tr(_segs[i].B);
            minx = Math.Min(minx, Math.Min(ra[i].x, rb[i].x));
            maxx = Math.Max(maxx, Math.Max(ra[i].x, rb[i].x));
            miny = Math.Min(miny, Math.Min(ra[i].y, rb[i].y));
            maxy = Math.Max(maxy, Math.Max(ra[i].y, rb[i].y));
        }

        double spanx = Math.Max(1, maxx - minx), spany = Math.Max(1, maxy - miny);
        double scale = Math.Min(area.Width / spanx, area.Height / spany) * 0.80 * _zoom;
        double cx0 = area.Left + area.Width / 2.0 - (minx + maxx) / 2 * scale;
        double cy0 = area.Top + area.Height / 2.0 + (miny + maxy) / 2 * scale;

        PointF SP((double x, double y) p) => new PointF((float)(cx0 + p.x * scale), (float)(cy0 - p.y * scale));

        var pens = new Dictionary<Cat, Pen>();
        Pen GetPen(Cat c)
        {
            if (!pens.TryGetValue(c, out var pen)) { pen = new Pen(Col(c, print), 1.4f); pens[c] = pen; }
            return pen;
        }
        for (int i = 0; i < _segs.Count; i++)
            g.DrawLine(GetPen(_segs[i].C), SP(ra[i]), SP(rb[i]));
        foreach (var p in pens.Values) p.Dispose();

        using var f = new Font("Segoe UI", print ? 8f : 8.5f, FontStyle.Bold);
        foreach (var n in _notes)
        {
            var sp = SP(Tr(n.P));
            using var br = new SolidBrush(Col(n.C, print));
            g.DrawString(n.T, f, br, sp.X + 4, sp.Y - 7);
        }
    }

    protected override void OnPaint(PaintEventArgs e) => Render(e.Graphics, ClientRectangle, false);

    /// <summary>Snapshot pour l'impression (fond blanc, palette sombre lisible).</summary>
    public Bitmap Snapshot(int w, int h)
    {
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        Render(g, new Rectangle(0, 0, w, h), true);
        return bmp;
    }
}
