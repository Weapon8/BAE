using System.Collections.Generic;

namespace BAE;

public readonly struct V3
{
    public readonly double X, Y, Z;
    public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
}

/// <summary>Categorie de trait (pilote la couleur en vue 3D / a plat et le calque DXF).</summary>
public enum Cat { Corps, Raid, TP, EP, Arr, Rec, Cote, Dim }

public readonly struct Seg
{
    public readonly V3 A, B;
    public readonly Cat C;
    public Seg(V3 a, V3 b, Cat c) { A = a; B = b; C = c; }
}

/// <summary>Texte pose dans la vue. Align : 0 = part du point, 1 = centre au-dessus du point, 2 = finit au point.
/// Rot : 0 ou 90 (texte de cote verticale, lu de bas en haut).</summary>
public readonly struct Note
{
    public readonly V3 P;
    public readonly string T;
    public readonly Cat C;
    public readonly int Align;
    public readonly double Rot;
    public Note(V3 p, string t, Cat c, int align = 0, double rot = 0) { P = p; T = t; C = c; Align = align; Rot = rot; }
}

/// <summary>Ouverture dans une piece a plat (coordonnees locales de la piece).</summary>
public sealed class Hole
{
    public Cat C;
    public bool Round;          // true = rond (W = diametre)
    public double Cx, Cy, W, H; // centre + encombrement
    public Hole(Cat c, bool round, double cx, double cy, double w, double h) { C = c; Round = round; Cx = cx; Cy = cy; W = w; H = h; }
}

/// <summary>Une piece du developpe (corps, dosseret, fond) = un fichier DXF.</summary>
public sealed class FlatPart
{
    public string Tag = "";     // CORPS | DOSSERET | FOND (suffixe du fichier DXF)
    public string Name = "";    // libelle cartouche
    public double X0;           // position dans la vue a plat assemblee
    public readonly List<(double x, double y)> Contour = new(); // contour ferme, 1er point non repete
    public readonly List<Hole> Holes = new();
    public readonly List<Seg> Lines = new();     // plis / recouvrement -> TRACAGE
    public readonly List<Seg> Dims = new();      // traits de cote -> COTATION
    public readonly List<Note> DimTexts = new(); // textes de cote -> COTATION
    public readonly List<Note> Notes = new();    // libelles -> INFOS
}
