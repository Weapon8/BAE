namespace BAE;

public readonly struct V3
{
    public readonly double X, Y, Z;
    public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
}

/// <summary>Categorie de trait (pilote la couleur en vue 3D).</summary>
public enum Cat { Corps, Raid, TP, EP, Arr, Rec, Cote }

public readonly struct Seg
{
    public readonly V3 A, B;
    public readonly Cat C;
    public Seg(V3 a, V3 b, Cat c) { A = a; B = b; C = c; }
}

public readonly struct Note
{
    public readonly V3 P;
    public readonly string T;
    public readonly Cat C;
    public Note(V3 p, string t, Cat c) { P = p; T = t; C = c; }
}
