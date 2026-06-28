# BAE — Boîte à eaux (suite TolTem)

Outil WinForms .NET 8 : configurateur 3D + cotes éditables + impression (validation client) + export DXF du corps.

## Build EXE autonome

```bat
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

ou double-clic sur **build.bat**.

EXE généré : `bin\Release\net8.0-windows\win-x64\publish\BAE.exe` (autonome, aucune dépendance).

> `--self-contained` est passé au publish (pas dans le csproj) pour rester compatible avec le shell TolTemSuite.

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
