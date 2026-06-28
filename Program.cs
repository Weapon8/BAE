using System;
using System.Windows.Forms;

namespace BAE;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        // DPI : on rend l'UI en 100 % (layout propre) et on laisse Windows
        // agrandir la fenêtre. Garantit zéro texte tronqué à 150/200 %
        // (utile sur grand écran de loin). Léger flou accepté.
        Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
