# BAE — Boîte à eaux (suite TolTem)

Outil WinForms .NET 8 : configurateur 3D + cotes éditables + impression (validation client) + export DXF du corps.

## Build EXE autonome

Double-clic sur **build.bat** (ou la commande ci-dessous).

```bat
dotnet publish BAE.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o exe
```

EXE généré : **`exe\BAE.exe`** à la racine du projet (autonome, aucune dépendance) — convention suite TolTem.

> `--self-contained` est passé au publish (pas dans le csproj) pour rester compatible avec le shell TolTemSuite. Le `PublishDir = exe\` du csproj garantit la même sortie même sans `-o`.

## Lancer en dev (Visual Studio)

F5 → build Debug dans `bin\Debug\net8.0-windows\BAE.exe`. Le dossier `exe\` n'est rempli que par le publish.

## Lancer en dev

```bat
dotnet run
```

## Fichiers

| Fichier        | Rôle |
|----------------|------|
| `Program.cs`   | point d'entrée, high-DPI |
| `Theme.cs`     | palette TolTem |
| `Geom.cs`      | V3 / Seg / Note / Cat |
| `Model.cs`     | paramètres + construction géométrie + décomposition |
| `Viewer3D.cs`  | rendu fil-de-fer GDI+ (orbite souris, zoom molette) |
| `DxfWriter.cs` | export DXF corps (R12, round-trip ezdxf → R2000) |
| `MainForm.cs`  | UI, impression, export |

## À venir
- Développés à plat complets : trop-plein découpé sur la façade, fond + EP, dosseret arrière.
- **Désanglage 52° / 25** : placement à caler (coins raidisseur, grugeage en pied, ou coins recouvrement).
- DxfWriter natif R2000/AC1015.
- Ajouter `toltem.ico` dans le dossier pour l'icône embarquée.

Made with love by weapon666 pour TolTem
