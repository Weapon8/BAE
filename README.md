# BAE — Boîte à eaux (suite TolTem)

Outil WinForms .NET 8 : configurateur 3D + vue à plat cotée + impression (validation client) + export DXF **une pièce par fichier**.

## Placement des ouvertures (v0.2)

Chaque ouverture (trop-plein, EP, sortie arrière) se place par preset (gauche / centre / droite, haut / milieu / bas…) ou en **Personnalisé** :

- **depuis** : le côté de référence (gauche ou droite, arrière ou avant, bas ou haut) ;
- **cote au** : **bord** de l'ouverture ou **axe** de l'ouverture ;
- **valeur** en mm.

Références :

| Ouverture | Cote prise depuis |
|-----------|-------------------|
| EP (fond) | le **côté plié** du fond (ligne de pli de la tombée). Sur le flan on ajoute la tombée : 40 au bord depuis l'arrière → **65** au bord, **65 + Ø/2** à l'axe |
| Trop-plein / arrière | l'arête pliée du panneau (coin de la boîte) ; en hauteur depuis le pied ou le pli du raidisseur |

Gauche / droite = **vus de face (côté façade)**, partout.

Contrôles : EP qui passe sur un pli du fond, ouverture qui déborde, ouverture arrière sous un recouvrement (30).

## Vue à plat cotée

- Fond : chaîne tombée + déport + EP + déport + tombée, puis cote cumulée au bord et cote à l'axe depuis le bord du flan (largeur sous le fond, profondeur à droite).
- Trop-plein / arrière : chaîne + axe au-dessus de la pièce, chaîne verticale + axe à côté de l'ouverture.
- Faces, flan total, hauteur, raidisseur.
- **Vue face extérieure** : façade gauche à gauche, fond vu de dessous (arrière en bas), arrière / dosseret vus de derrière (gauche de la boîte à **droite** du panneau, repères G / D sur chaque pièce).

## Export DXF

Un fichier par pièce, AC1015 (R2000), pièce posée en 0,0 :

- 2 pièces : `BAE_..._P1_CORPS.dxf`, `BAE_..._P2_FOND.dxf`
- 3 pièces (dosseret séparé) : `_P1_CORPS`, `_P2_DOSSERET`, `_P3_FOND`

Calques : `DECOUPE` = contour en une seule LWPOLYLINE fermée + ouvertures (ronde = CIRCLE, carrée / rect = LWPOLYLINE fermée).
Option « traçage + cotes + textes » : `TRACAGE` (plis, recouvrement), `COTATION` (cotes), `INFOS` (libellés, cartouche).

## Build EXE autonome

Double-clic sur **build.bat** (ou la commande ci-dessous).

```bat
dotnet publish BAE.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o exe
```

EXE généré : **`exe\BAE.exe`** à la racine du projet (autonome, aucune dépendance) — convention suite TolTem.

> `--self-contained` est passé au publish (pas dans le csproj) pour rester compatible avec le shell TolTemSuite. Le `PublishDir = exe\` du csproj garantit la même sortie même sans `-o`.

## Lancer en dev (Visual Studio)

F5 → build Debug dans `bin\Debug\net8.0-windows\BAE.exe`. Le dossier `exe\` n'est rempli que par le publish.

```bat
dotnet run
```

## Fichiers

| Fichier        | Rôle |
|----------------|------|
| `Program.cs`   | point d'entrée, high-DPI |
| `Theme.cs`     | palette TolTem |
| `Geom.cs`      | V3 / Seg / Note / Cat, Hole / FlatPart (pièce à plat) |
| `Model.cs`     | paramètres, placement bord / axe, 3D, pièces à plat cotées, contrôles, textes |
| `Viewer3D.cs`  | rendu GDI+ (3D : orbite ; à plat : déplacer ; molette : zoom ; double-clic : recadrer) |
| `DxfWriter.cs` | export DXF AC1015, un fichier par pièce |
| `MainForm.cs`  | UI, impression (3D + flan coté + cotes), export |

Made with love by weapon666 pour TolTem
