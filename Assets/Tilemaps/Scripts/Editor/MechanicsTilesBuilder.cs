using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class MechanicsTilesBuilder
{
    const string Root = "Assets/Tilemaps";
    const string SpriteDir = Root + "/Sprites/Level8";
    const string TileDir = Root + "/Tiles/Mecaniques";
    const string PalettePath = Root + "/Palette/Cavernes.prefab";
    const int PaletteRow = -14;

    [MenuItem("Tools/Tilemaps/9. Mécaniques : caisse, plateforme fragile, courants d'air")]
    public static void BuildMenu()
    {
        var tiles = BuildTiles();
        if (tiles == null) return;
        AddToPalette(tiles);
        Debug.Log("[Tilemaps] Tiles Caisse / Plateforme fragile / Courants ajoutées en bas de la palette Cavernes.");
    }

    static Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{name}.png");

    public static MecaniqueTile[] BuildTiles()
    {
        if (!AssetDatabase.IsValidFolder(SpriteDir)) { Debug.LogError("[Tilemaps] Dossier manquant : " + SpriteDir); return null; }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            string n = Path.GetFileNameWithoutExtension(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spritePixelsPerUnit = n == "vent" ? 128 : 256;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.mipmapEnabled = false;
            st.wrapMode = n.StartsWith("poison") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            st.alphaIsTransparency = true;
            imp.SetTextureSettings(st);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        Directory.CreateDirectory(TileDir);

        var caisse = Make("Caisse", MecaniqueTile.Type.Caisse, S("caisse"));
        caisse.caisse = S("caisse");

        var fragile = Make("Plateforme_Fragile", MecaniqueTile.Type.PlateformeFragile, S("crumble_single"));
        fragile.fragileSeule = S("crumble_single");
        fragile.fragileGauche = S("crumble_left");
        fragile.fragileMilieu = S("crumble_mid");
        fragile.fragileDroite = S("crumble_right");

        MecaniqueTile Wind(string name, Vector2 dir, float speed)
        {
            var t = Make("Courant_" + name, MecaniqueTile.Type.Courant, S("courant_" + name.ToLower()));
            t.direction = dir;
            t.vitesse = speed;
            t.trainee = S("vent");
            return t;
        }
        var haut = Wind("Haut", Vector2.up, 7f);
        var bas = Wind("Bas", Vector2.down, 9f);
        var gauche = Wind("Gauche", Vector2.left, 4f);
        var droite = Wind("Droite", Vector2.right, 4f);

        foreach (var t in new[] { caisse, fragile, haut, bas, gauche, droite }) EditorUtility.SetDirty(t);
        AssetDatabase.SaveAssets();
        return new[] { caisse, fragile, haut, bas, gauche, droite };
    }

    static MecaniqueTile Make(string name, MecaniqueTile.Type type, Sprite icon)
    {
        string path = $"{TileDir}/{name}.asset";
        var t = AssetDatabase.LoadAssetAtPath<MecaniqueTile>(path);
        if (t == null)
        {
            t = ScriptableObject.CreateInstance<MecaniqueTile>();
            AssetDatabase.CreateAsset(t, path);
        }
        t.type = type;
        t.icon = icon;
        return t;
    }

    public static void AddToPalette(MecaniqueTile[] tiles)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath) == null)
        {
            Debug.LogWarning("[Tilemaps] Palette Cavernes introuvable : lance d'abord le menu 1.");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(PalettePath);
        var tm = root.GetComponentInChildren<Tilemap>();
        // caisse, puis 3 cases de plateforme fragile, puis les 4 courants
        tm.SetTile(new Vector3Int(0, PaletteRow, 0), tiles[0]);
        for (int i = 0; i < 3; i++) tm.SetTile(new Vector3Int(2 + i, PaletteRow, 0), tiles[1]);
        for (int i = 0; i < 4; i++) tm.SetTile(new Vector3Int(6 + i * 2, PaletteRow, 0), tiles[2 + i]);
        PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
        PrefabUtility.UnloadPrefabContents(root);
    }
}

[InitializeOnLoad]
static class MechanicsTileAutoSetup
{
    static MechanicsTileAutoSetup()
    {
        Tilemap.tilemapTileChanged -= OnChanged;
        Tilemap.tilemapTileChanged += OnChanged;
    }

    static void OnChanged(Tilemap tm, Tilemap.SyncTile[] tiles)
    {
        if (Application.isPlaying || tm == null) return;
        if (tm.GetComponent<MechanicsTilemap>() != null) return;
        var scene = tm.gameObject.scene;
        if (!scene.IsValid() || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene)) return;
        if (EditorUtility.IsPersistent(tm.gameObject) || tm.name.Contains("_Depth_")) return;
        foreach (var t in tiles)
        {
            if (!(t.tile is MecaniqueTile)) continue;
            Undo.AddComponent<MechanicsTilemap>(tm.gameObject);
            return;
        }
    }
}
