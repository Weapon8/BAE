using System.Drawing;

namespace BAE;

/// <summary>Palette sombre commune a la suite TolTem.</summary>
public static class Theme
{
    public static readonly Color Bg    = Color.FromArgb(0x14, 0x18, 0x1F); // canvas
    public static readonly Color Panel = Color.FromArgb(0x1B, 0x20, 0x27); // panneau
    public static readonly Color Input = Color.FromArgb(0x26, 0x2C, 0x35); // champs
    public static readonly Color Line  = Color.FromArgb(0x2F, 0x37, 0x42);
    public static readonly Color Txt   = Color.FromArgb(0xCF, 0xD6, 0xE0);
    public static readonly Color Muted = Color.FromArgb(0x7D, 0x87, 0x94);
    public static readonly Color Acc   = Color.FromArgb(0xFF, 0x7A, 0x1A); // orange

    // couleurs de features / cotes (vue 3D)
    public static readonly Color Corps = Color.FromArgb(0xCF, 0xD6, 0xE0);
    public static readonly Color TP    = Color.FromArgb(0x4F, 0xC3, 0xF7); // trop-plein
    public static readonly Color EP    = Color.FromArgb(0x66, 0xD1, 0x7A); // naissance
    public static readonly Color Arr   = Color.FromArgb(0xC5, 0x8C, 0xF0); // sortie toiture
    public static readonly Color Rec   = Color.FromArgb(0xE0, 0xB0, 0x50); // recouvrement
    public static readonly Color Dim   = Color.FromArgb(0x9F, 0xB3, 0xC8); // cotes
    public static readonly Color Warn  = Color.FromArgb(0xFF, 0xB0, 0x40); // avertissements
}
