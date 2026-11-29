using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class InteractiveTilesBuilder
{
    const string Root = "Assets/Tilemaps";
    const string SpriteDir = Root + "/Sprites/Interactive";
    const string TileDir = Root + "/Tiles/Interactifs";
    const string PalettePath = Root + "/Palette/Cavernes.prefab";
    const int PixelsPerUnit = 256;
    const int PaletteRow = -11;

    [MenuItem("Tools/Tilemaps/8. Boutons interactifs (tiles + calque)")]
    public static void BuildMenu()
    {
        var tiles = BuildTiles();
        if (tiles == null) return;
        AddToPalette(tiles);
        var layer = AddLayer();
        if (layer != null) Selection.activeGameObject = layer;
        Debug.Log("[Tilemaps] Boutons prêts");
    }

    public static ButtonTile[] BuildTiles()
    {
        if (!AssetDatabase.IsValidFolder(SpriteDir))
        {
            Debug.LogError("[Tilemaps] Dossier manquant : " + SpriteDir);
            return null;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spritePixelsPerUnit = PixelsPerUnit;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.mipmapEnabled = false;
            st.wrapMode = TextureWrapMode.Clamp;
            st.alphaIsTransparency = true;
            imp.SetTextureSettings(st);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        Directory.CreateDirectory(TileDir);
        var verrou = MakeTile("Bouton_Verrou", "latch", TileButton.Mode.Verrou, 20f / PixelsPerUnit);
        var pression = MakeTile("Bouton_Pression", "hold", TileButton.Mode.Pression, 14f / PixelsPerUnit);
        AssetDatabase.SaveAssets();
        return new[] { verrou, pression };
    }

    static ButtonTile MakeTile(string name, string key, TileButton.Mode mode, float depth)
    {
        string path = $"{TileDir}/{name}.asset";
        var t = AssetDatabase.LoadAssetAtPath<ButtonTile>(path);
        if (t == null)
        {
            t = ScriptableObject.CreateInstance<ButtonTile>();
            AssetDatabase.CreateAsset(t, path);
        }
        Sprite S(string part) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/button_{key}_{part}.png");
        t.mode = mode;
        t.icon = S("icon");
        t.socle = S("socle");
        t.cap = S("cap");
        t.front = S("front");
        t.glow = S("glow");
        t.pressDepth = depth;
        EditorUtility.SetDirty(t);
        return t;
    }
    public static void AddToPalette(ButtonTile[] tiles)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath) == null)
        {
            Debug.LogWarning("[Tilemaps] Palette Cavernes introuvable : lance d'abord le menu 1.");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(PalettePath);
        var tm = root.GetComponentInChildren<Tilemap>();
        for (int i = 0; i < tiles.Length; i++)
            tm.SetTile(new Vector3Int(i * 2, PaletteRow, 0), tiles[i]);
        PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    public static void AddToPalette()
    {
        var tiles = BuildTiles();
        if (tiles != null) AddToPalette(tiles);
    }

    static GameObject AddLayer()
    {
        var grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) { Debug.LogWarning("[Tilemaps] Pas de Grid dans la scène : le calque Interactifs n'a pas été ajouté"); return null; }
        var existing = grid.transform.Find("Interactifs");
        if (existing != null)
        {
            if (existing.GetComponent<InteractiveTilemap>() == null) Undo.AddComponent<InteractiveTilemap>(existing.gameObject);
            return existing.gameObject;
        }
        var go = new GameObject("Interactifs", typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.005f);
        var r = go.GetComponent<TilemapRenderer>();
        r.sortingOrder = 1;
        r.mode = TilemapRenderer.Mode.Chunk;
        go.AddComponent<InteractiveTilemap>();
        Undo.RegisterCreatedObjectUndo(go, "Calque Interactifs");
        return go;
    }
}
