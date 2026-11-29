using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class TilesetBuilder
{
    const string Root = "Assets/Tilemaps";
    const string TilesDir = Root + "/Tiles";
    const string PaletteDir = Root + "/Palette";
    const string PaletteName = "Cavernes";
    const int PixelsPerUnit = 256;

    [MenuItem("Tools/Tilemaps/1. Créer les tiles + la palette")]
    public static void BuildTiles()
    {
        Directory.CreateDirectory(TilesDir);
        Directory.CreateDirectory(PaletteDir);
        var center = new Vector2(0.5f, 0.5f);
        var ground = ImportFolder(Root + "/Sprites/Ground", _ => center);
        var groundBg = ImportFolder(Root + "/Sprites/GroundBG", _ => center);
        var platform = ImportFolder(Root + "/Sprites/Platform", _ => center);
        var deco = ImportFolder(Root + "/Sprites/Deco", n =>
            n.Contains("roots") ? new Vector2(0.5f, 0.42f) : new Vector2(0.5f, 0.6f));
        AutoTile groundTile = MakeBlob("Sol", ground, Tile.ColliderType.Grid);
        AutoTile bgTile = MakeBlob("Sol_Fond", groundBg, Tile.ColliderType.None);
        bgTile.color = Color.white;
        AutoTile platTile = LoadOrCreate<AutoTile>(TilesDir + "/Plateforme.asset");
        platTile.mode = AutoTile.Mode.Horizontal;
        platTile.colliderType = Tile.ColliderType.Grid;
        platTile.single = Find(platform, "platform_single");
        platTile.left = Find(platform, "platform_left");
        platTile.middle = Find(platform, "platform_mid");
        platTile.right = Find(platform, "platform_right");
        EditorUtility.SetDirty(platTile);
        var decoTiles = new List<Tile>();
        foreach (var s in deco.OrderBy(s => s.name))
        {
            var t = LoadOrCreate<Tile>($"{TilesDir}/Deco/{s.name}.asset");
            t.sprite = s;
            t.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(t);
            decoTiles.Add(t);
        }

        var slopes = ImportFolder(Root + "/Sprites/Slope", n =>
            n.Contains("2x2") ? new Vector2(0.25f, 0.25f) : new Vector2(0.5f, 0.5f));
        var slopeTiles = new List<SlopeTile>();
        foreach (var s in slopes.OrderBy(s => s.name))
        {
            var t = LoadOrCreate<SlopeTile>($"{TilesDir}/Pentes/{s.name}.asset");
            t.sprite = s;
            t.size = s.name.Contains("2x2") ? 2 : 1;
            t.risesRight = s.name.Contains("droite");
            t.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(t);
            slopeTiles.Add(t);
        }
        var liquids = ImportFolder(Root + "/Sprites/Liquid", _ => new Vector2(0.5f, 144f / 272f));
        var lave = MakeLiquid("Lave", "lave", "Fire", liquids);
        var eau = MakeLiquid("Eau", "eau", "Water", liquids);

        AssetDatabase.SaveAssets();
        BuildPalette(groundTile, bgTile, platTile, decoTiles, slopeTiles, lave, eau);
        if (AssetDatabase.IsValidFolder(Root + "/Sprites/Interactive"))
            InteractiveTilesBuilder.AddToPalette();   // boutons (menu 8)
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Tilemaps] OK : {ground.Count} sprites de sol, {platform.Count} de plateforme, {deco.Count} décos. " +
                  "Ouvre Window > 2D > Tile Palette et choisis la palette \"Cavernes\".");
    }

    static List<Sprite> ImportFolder(string folder, System.Func<string, Vector2> pivotFor)
    {
        var list = new List<Sprite>();
        if (!AssetDatabase.IsValidFolder(folder))
        {
            Debug.LogWarning("[Tilemaps] Dossier manquant : " + folder);
            return list;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spritePixelsPerUnit = PixelsPerUnit;
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = pivotFor(Path.GetFileNameWithoutExtension(path));
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteExtrude = 0;
            st.mipmapEnabled = false;
            st.filterMode = FilterMode.Bilinear;
            st.wrapMode = TextureWrapMode.Clamp;
            st.alphaIsTransparency = true;
            imp.SetTextureSettings(st);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) list.Add(sprite);
        }
        return list;
    }

    static AutoTile MakeBlob(string name, List<Sprite> sprites, Tile.ColliderType collider)
    {
        var tile = LoadOrCreate<AutoTile>($"{TilesDir}/{name}.asset");
        tile.mode = AutoTile.Mode.Blob47;
        tile.colliderType = collider;
        var byMask = new Dictionary<int, Sprite>();
        foreach (var s in sprites)
        {
            var m = Regex.Match(s.name, @"_m(\d+)$");
            if (m.Success) byMask[int.Parse(m.Groups[1].Value)] = s;
        }
        tile.blobSprites = new Sprite[256];
        for (int mask = 0; mask < 256; mask++)
            byMask.TryGetValue(AutoTile.Normalize(mask), out tile.blobSprites[mask]);
        if (byMask.Count != 47)
            Debug.LogWarning($"[Tilemaps] {name} : {byMask.Count} variantes trouvées au lieu de 47.");
        EditorUtility.SetDirty(tile);
        return tile;
    }

    static Sprite Find(List<Sprite> list, string name) => list.FirstOrDefault(s => s.name == name);

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a != null) return a;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        a = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    static void BuildPalette(TileBase ground, TileBase bg, TileBase plat, List<Tile> deco, List<SlopeTile> slopes, TileBase lave, TileBase eau)
    {
        string palPath = $"{PaletteDir}/{PaletteName}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(palPath) == null)
        {
            string absFolder = Path.GetFullPath(PaletteDir).Replace('\\', '/');
            GameObject created = GridPaletteUtility.CreateNewPalette(absFolder, PaletteName,
                GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Automatic,
                Vector3.one, GridLayout.CellSwizzle.XYZ);
            if (created == null)
            {
                Debug.LogWarning("[Tilemaps] Palette non créée : crée-la à la main (Tile Palette > Create New Palette) " +
                                 "puis glisse le dossier Assets/Tilemaps/Tiles dedans.");
                return;
            }
            palPath = AssetDatabase.GetAssetPath(created);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(palPath);
        var tm = root.GetComponentInChildren<Tilemap>();
        tm.ClearAllTiles();
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                tm.SetTile(new Vector3Int(x, y, 0), ground);
        for (int x = 4; x < 6; x++)
            for (int y = 0; y < 2; y++)
                tm.SetTile(new Vector3Int(x, y, 0), bg);
        for (int x = 7; x < 10; x++)
            tm.SetTile(new Vector3Int(x, 2, 0), plat);
        for (int i = 0; i < deco.Count; i++)
            tm.SetTile(new Vector3Int(i, -2, 0), deco[i]);
        int px = 0;
        foreach (var sl in slopes) { tm.SetTile(new Vector3Int(px, -5, 0), sl); px += sl.size + 1; }
        for (int x = 0; x < 3; x++) for (int y = -8; y <= -7; y++)
        {
            tm.SetTile(new Vector3Int(x, y, 0), lave);
            tm.SetTile(new Vector3Int(x + 4, y, 0), eau);
        }

        PrefabUtility.SaveAsPrefabAsset(root, palPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    [MenuItem("Tools/Tilemaps/2. Ajouter la Grid au niveau")]
    public static void AddGrid()
    {
        var gridGo = new GameObject("Level Grid", typeof(Grid));
        Undo.RegisterCreatedObjectUndo(gridGo, "Level Grid");
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0)
            Debug.LogWarning("[Tilemaps] Le layer \"Ground\" n'existe pas");
        MakeLayer(gridGo.transform, "Fond", -10, 3f, -1, null);
        var sol = MakeLayer(gridGo.transform, "Sol", -1, 0f, groundLayer, null);
        var plat = MakeLayer(gridGo.transform, "Plateformes", -1, 0f, groundLayer, null);
        MakeLayer(gridGo.transform, "Deco", 2, -0.01f, -1, null);
        AddLiquidLayer(gridGo.transform);
        sol.AddComponent<TilemapCollider3D>();
        var pc = plat.AddComponent<TilemapCollider3D>();
        pc.heightFraction = 0.42f;
        pc.oneWay = true;
        AddDepth(gridGo.transform);
        Selection.activeGameObject = sol;
        Debug.Log("[Tilemaps] Grid ajoutée");
    }

    [MenuItem("Tools/Tilemaps/6. Ajouter la profondeur (fausse 2D)")]
    public static void AddDepthMenu()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { Debug.LogError("[Tilemaps] Pas de Grid dans la scène."); return; }
        AddDepth(grid.transform);
        Debug.Log("[Tilemaps] Profondeur ajoutée sur Sol, Plateformes et Liquides (visible en Play, ou clic droit > Générer la profondeur).");
    }

    static void AddDepth(Transform grid)
    {
        foreach (var (name, thickness, slices) in new[] { ("Sol", 1f, 8), ("Plateformes", 0.8f, 6), ("Liquides", 0.9f, 6) })
        {
            var t = grid.Find(name);
            if (t == null || t.GetComponent<TilemapDepth>() != null) continue;
            var d = Undo.AddComponent<TilemapDepth>(t.gameObject);
            d.thickness = thickness;
            d.slices = slices;
        }
    }

    [MenuItem("Tools/Tilemaps/7. Ajouter un calque de plateformes activables")]
    public static void AddActivableLayer()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { Debug.LogError("[Tilemaps] Pas de Grid dans la scène."); return; }
        string name = "Plateformes_Activables";
        int i = 2;
        while (grid.transform.Find(name) != null) name = "Plateformes_Activables_" + i++;

        int groundLayer = LayerMask.NameToLayer("Ground");
        var go = MakeLayer(grid.transform, name, -1, 0f, groundLayer, null);
        var col = go.AddComponent<TilemapCollider3D>();
        col.heightFraction = 0.42f;
        col.oneWay = true;
        var depth = go.AddComponent<TilemapDepth>();
        depth.thickness = 0.8f;
        depth.slices = 6;
        go.AddComponent<ActivablePlatforms>();
        Selection.activeGameObject = go;
        Debug.Log($"[Tilemaps] Calque {name} ajouté : peins-y des Plateformes, puis branche un bouton sur ActivablePlatforms.Activate.");
    }

    [MenuItem("Tools/Tilemaps/8. Ajouter un calque de liquide activable")]
    public static void AddActivableLiquidLayer()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { Debug.LogError("[Tilemaps] Pas de Grid dans la scène."); return; }
        string name = "Liquides_Activables";
        int i = 2;
        while (grid.transform.Find(name) != null) name = "Liquides_Activables_" + i++;
        var go = MakeLayer(grid.transform, name, -2, 0.01f, -1, null);
        go.AddComponent<LiquidZone>();
        var depth = go.AddComponent<TilemapDepth>();
        depth.thickness = 0.9f;
        depth.slices = 6;
        go.AddComponent<ActivableLiquid>();
        Selection.activeGameObject = go;
        Debug.Log($"[Tilemaps] Calque {name} ajouté : peins-y Lave / Eau, puis branche un événement sur ActivableLiquid.");
    }

    static GameObject AddLiquidLayer(Transform grid)
    {
        var liq = MakeLayer(grid, "Liquides", -2, 0.01f, -1, null);
        liq.AddComponent<LiquidZone>();
        return liq;
    }

    [MenuItem("Tools/Tilemaps/5. Ajouter le calque Liquides (lave / eau)")]
    public static void AddLiquidsToExistingGrid()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { Debug.LogError("[Tilemaps] Pas de Grid : utilise d'abord le menu 2."); return; }
        if (grid.transform.Find("Liquides") != null) { Debug.Log("[Tilemaps] Le calque Liquides existe déjà."); return; }
        Selection.activeGameObject = AddLiquidLayer(grid.transform);
        Debug.Log("[Tilemaps] Calque Liquides ajouté : peins Lave / Eau dedans.");
    }

    static LiquidTile MakeLiquid(string assetName, string key, string safeTag, List<Sprite> sprites)
    {
        var t = LoadOrCreate<LiquidTile>($"{TilesDir}/{assetName}.asset");
        t.safeTag = safeTag;
        t.surfaceFrames = sprites.Where(s => s.name.StartsWith($"liquid_{key}_surface_")).OrderBy(s => s.name).ToArray();
        t.bodyFrames = sprites.Where(s => s.name.StartsWith($"liquid_{key}_fond_")).OrderBy(s => s.name).ToArray();
        EditorUtility.SetDirty(t);
        return t;
    }

    static GameObject MakeLayer(Transform parent, string name, int order, float z, int layer, Material mat)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 0, z);
        if (layer >= 0) go.layer = layer;
        var r = go.GetComponent<TilemapRenderer>();
        r.sortingOrder = order;
        r.mode = TilemapRenderer.Mode.Chunk;
        if (mat != null) r.sharedMaterial = mat;
        Undo.RegisterCreatedObjectUndo(go, name);
        return go;
    }

    [MenuItem("Tools/Tilemaps/3. Peindre un niveau d'exemple")]
    public static void PaintSample()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { AddGrid(); grid = Object.FindFirstObjectByType<Grid>(); }

        Tilemap Get(string n) => grid.transform.Find(n)?.GetComponent<Tilemap>();
        var sol = Get("Sol"); var plat = Get("Plateformes"); var fond = Get("Fond"); var deco = Get("Deco");
        if (sol == null || plat == null || fond == null || deco == null)
        {
            Debug.LogError("[Tilemaps] Il faut une Grid avec les calques Sol / Plateformes / Fond / Deco");
            return;
        }

        var tSol = AssetDatabase.LoadAssetAtPath<TileBase>(TilesDir + "/Sol.asset");
        var tFond = AssetDatabase.LoadAssetAtPath<TileBase>(TilesDir + "/Sol_Fond.asset");
        var tPlat = AssetDatabase.LoadAssetAtPath<TileBase>(TilesDir + "/Plateforme.asset");
        if (tSol == null) { Debug.LogError("[Tilemaps] Lance d'abord le menu 1."); return; }
        TileBase D(string n) => AssetDatabase.LoadAssetAtPath<TileBase>($"{TilesDir}/Deco/deco_{n}.asset");

        Undo.RegisterCompleteObjectUndo(new Object[] { sol, plat, fond, deco }, "Niveau d'exemple");

        // # sol   - plateforme   B fond   g herbe   r racines   x épines   p cailloux
        string[] map =
        {
            "########################",
            "####......###r....######",
            "#..r.......#........r###",
            "#.....BBB.......BB.....#",
            "#....BBBBB..---.BBB....#",
            "#...BBBBBB.....BBBB.---#",
            "#..BBBBBBB..g..BBBB....#",
            "#g.BBp...g.###..g..xx..#",
            "#######..####..#########",
            "#######xx####xx#########",
            "########################",
        };
        int h = map.Length;
        for (int row = 0; row < h; row++)
        {
            for (int x = 0; x < map[row].Length; x++)
            {
                var p = new Vector3Int(x, h - 1 - row, 0);
                switch (map[row][x])
                {
                    case '#': sol.SetTile(p, tSol); break;
                    case '-': plat.SetTile(p, tPlat); break;
                    case 'B': fond.SetTile(p, tFond); break;
                    case 'g': deco.SetTile(p, D("grass_" + (1 + x % 3))); break;
                    case 'r': deco.SetTile(p, D("roots_" + (1 + x % 3))); break;
                    case 'x': deco.SetTile(p, D("spikes")); break;
                    case 'p': deco.SetTile(p, D("pebbles_1")); break;
                }
            }
        }
        foreach (var c in grid.GetComponentsInChildren<TilemapCollider3D>()) c.Build();
        Debug.Log("[Tilemaps] Niveau d'exemple peint");
    }

    [MenuItem("Tools/Tilemaps/4. Corriger les tiles peintes dans le mauvais calque")]
    public static void FixLayers()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { Debug.LogError("[Tilemaps] Pas de Grid dans la scène."); return; }
        Tilemap Get(string n) => grid.transform.Find(n)?.GetComponent<Tilemap>();
        var sol = Get("Sol"); var plat = Get("Plateformes");
        if (sol == null || plat == null) { Debug.LogError("[Tilemaps] Calques Sol / Plateformes introuvables."); return; }

        var tSol = AssetDatabase.LoadAssetAtPath<TileBase>(TilesDir + "/Sol.asset");
        var tFond = AssetDatabase.LoadAssetAtPath<TileBase>(TilesDir + "/Sol_Fond.asset");
        Undo.RegisterCompleteObjectUndo(new Object[] { sol, plat }, "Corriger calques");
        int swapped = 0;
        foreach (var p in sol.cellBounds.allPositionsWithin)
            if (sol.GetTile(p) == tFond) { sol.SetTile(p, tSol); swapped++; }
        int moved = 0;
        foreach (var p in plat.cellBounds.allPositionsWithin)
            if (plat.GetTile(p) == tSol) { sol.SetTile(p, tSol); plat.SetTile(p, null); moved++; }
        foreach (var c in grid.GetComponentsInChildren<TilemapCollider3D>()) c.Build();
        EditorUtility.SetDirty(sol); EditorUtility.SetDirty(plat);
        Debug.Log($"[Tilemaps] {swapped} cases Sol_Fond -> Sol dans le calque Sol, {moved} cases de Sol déplacées de Plateformes vers Sol.");
    }
}
