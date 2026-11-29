using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public class LevelBackgroundWindow : EditorWindow
{
    const string Folder = "Assets/LevelBackground/Generated";
    const string RootName = "Level Background";
    const float PPU = 100f;

    [SerializeField] LevelBackgroundPainter.Settings settings = new LevelBackgroundPainter.Settings();
    [SerializeField] float[] depths = { 45f, 28f, 17f, 9f, 5f };
    [SerializeField] float decorSize = 0.55f;
    [SerializeField] float cameraZoomOut = 8f;
    [SerializeField] float margin = 1.2f;
    [SerializeField] Vector2 extraLevelSize = Vector2.zero;
    Vector2 scroll;

    static readonly string[] Pretty = { "Fond lumineux", "Lointain", "Piliers / arches", "Proche", "Lucioles" };
    static readonly int[] Sizes = { 1024, 2048, 4096 };

    [MenuItem("Tools/Fond de niveau/Générateur")]
    static void Open() => GetWindow<LevelBackgroundWindow>("Fond de niveau").minSize = new Vector2(340, 420);

    [MenuItem("Tools/Fond de niveau/Placer dans la scène (images déjà générées)")]
    static void PlaceMenu()
    {
        var w = HasOpenInstances<LevelBackgroundWindow>() ? GetWindow<LevelBackgroundWindow>() : CreateInstance<LevelBackgroundWindow>();
        w.Place();
    }
    [MenuItem("Tools/Fond de niveau/Supprimer le fond de la scène")]
    static void RemoveMenu() => RemoveOld();
    const string PrefKey = "LevelBackgroundWindow.Settings.v2";
    void OnEnable() { var j = EditorPrefs.GetString(PrefKey, ""); if (!string.IsNullOrEmpty(j)) EditorJsonUtility.FromJsonOverwrite(j, this); }
    void OnDisable() => EditorPrefs.SetString(PrefKey, EditorJsonUtility.ToJson(this));

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Images", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            settings.seed = EditorGUILayout.IntField("Graine", settings.seed);
            if (GUILayout.Button("Au hasard", GUILayout.Width(80))) settings.seed = Random.Range(1, 99999);
        }
        settings.width = EditorGUILayout.IntPopup("Largeur d'une tuile", settings.width,
            Sizes.Select(s => s + " px").ToArray(), Sizes);
        settings.height = EditorGUILayout.IntPopup("Hauteur", settings.height,
            Sizes.Select(s => s + " px").ToArray(), Sizes);
        settings.mist = EditorGUILayout.Slider("Brume", settings.mist, 0f, 2f);
        settings.brightness = EditorGUILayout.Slider("Luminosité", settings.brightness, 0.5f, 1.5f);
        settings.density = EditorGUILayout.Slider("Densité (piliers, herbes…)", settings.density, 0.3f, 2f);
        EditorGUILayout.HelpBox("Chaque image se raccorde à elle-même sur la largeur : le fond est répété " +
                                "sur toute la longueur du niveau, sans couture.", MessageType.None);
        if (GUILayout.Button("1. Générer les images", GUILayout.Height(28))) Generate();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Placement dans la scène", EditorStyles.boldLabel);
        for (int i = 0; i < depths.Length; i++)
            depths[i] = EditorGUILayout.FloatField($"Z {Pretty[i]}", depths[i]);
        cameraZoomOut = EditorGUILayout.FloatField(new GUIContent("Recul max caméra",
            "Max Zoom Out de CameraMovement : la caméra peut reculer d'autant, le fond est agrandi en conséquence."), cameraZoomOut);
        decorSize = EditorGUILayout.Slider(new GUIContent("Taille du décor",
            "Plus petit = piliers et stalactites plus petits à l'écran. Au-dessus et en dessous, le calque est prolongé par la roche."), decorSize, 0.15f, 1f);
        margin = EditorGUILayout.Slider("Marge", margin, 1f, 2f);
        extraLevelSize = EditorGUILayout.Vector2Field(new GUIContent("Agrandir la zone (unités)",
            "Si la caméra sort des tilemaps (cinématique, zone vide…)"), extraLevelSize);
        if (GUILayout.Button("2. Placer dans la scène ouverte", GUILayout.Height(28))) Place();
        if (GUILayout.Button("Supprimer le fond de la scène")) RemoveOld();

        EditorGUILayout.Space(10);
        if (GUILayout.Button("Tout faire (1 + 2)", GUILayout.Height(32))) { if (Generate()) Place(); }
        EditorGUILayout.EndScrollView();
    }
    bool Generate()
    {
        Directory.CreateDirectory(Folder);
        try
        {
            for (int i = 0; i < LevelBackgroundPainter.LayerCount; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Fond de niveau",
                        $"Peinture du calque {i + 1}/{LevelBackgroundPainter.LayerCount} : {Pretty[i]}…",
                        (float)i / LevelBackgroundPainter.LayerCount))
                    return false;
                int W = settings.width, H = settings.height;
                byte[] rgba = LevelBackgroundPainter.PaintLayer(settings, i);
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    int src = (H - 1 - y) * W * 4, dst = y * W;
                    for (int x = 0; x < W; x++, src += 4)
                        px[dst + x] = new Color32(rgba[src], rgba[src + 1], rgba[src + 2], rgba[src + 3]);
                }
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply();
                string path = $"{Folder}/level_bg_{LevelBackgroundPainter.LayerNames[i]}.png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                SetupImporter(path, i == 0);
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        Debug.Log($"[Fond de niveau] 5 calques générés dans {Folder} (graine {settings.seed}).");
        return true;
    }

    static void SetupImporter(string path, bool opaque)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PPU;
        imp.maxTextureSize = 4096;
        imp.mipmapEnabled = true;
        imp.alphaIsTransparency = !opaque;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        var ts = new TextureImporterSettings();
        imp.ReadTextureSettings(ts);
        ts.spriteMeshType = SpriteMeshType.FullRect;
        ts.spriteAlignment = (int)SpriteAlignment.Center;
        imp.SetTextureSettings(ts);
        imp.SaveAndReimport();
    }

    void Place()
    {
        var sprites = LevelBackgroundPainter.LayerNames
            .Select(n => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/level_bg_{n}.png")).ToArray();
        if (sprites.Any(s => s == null))
        {
            Debug.LogError("[Fond de niveau] Images manquantes : clique d'abord sur « 1. Générer les images ».");
            return;
        }
        Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (cam == null) { Debug.LogError("[Fond de niveau] Aucune caméra dans la scène."); return; }

        Bounds level = default; bool found = false;
        foreach (var tr in Object.FindObjectsByType<TilemapRenderer>(FindObjectsSortMode.None))
        {
            var tm = tr.GetComponent<Tilemap>();
            if (tm == null || tm.GetUsedTilesCount() == 0) continue;
            if (tr.name.Contains("_Depth_")) continue;
            var b = tr.bounds;
            if (!found) { level = b; found = true; } else level.Encapsulate(b);
        }
        if (!found)
        {
            Vector3 c = cam.transform.position; c.z = 0f;
            level = new Bounds(c, new Vector3(40f, 20f, 0f));
            Debug.LogWarning("[Fond de niveau] Aucune tilemap peinte : fond calé sur la caméra (40 × 20 unités).");
        }
        level.Expand(new Vector3(extraLevelSize.x, extraLevelSize.y, 0f));
        float planeZ = found ? level.min.z : 0f;

        float camDist = Mathf.Abs(planeZ - cam.transform.position.z) + Mathf.Max(0f, cameraZoomOut);
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * Mathf.Max(cam.aspect, 16f / 9f);
        if (cam.orthographic)
            Debug.LogWarning("[Fond de niveau] Caméra orthographique : pas de parallax par la profondeur.");

        RemoveOld();
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, RootName);
        root.transform.position = new Vector3(level.center.x, level.center.y, planeZ);

        var rnd = new System.Random(settings.seed);
        var pixel = PixelSprite();
        float farthest = 0f;
        for (int i = 0; i < sprites.Length; i++)
        {
            float z = depths[Mathf.Min(i, depths.Length - 1)];
            float D = camDist + z;
            float needW = level.size.x + 2f * D * tanH * margin;
            float needH = level.size.y + 2f * D * tanV * margin;
            bool motes = i == sprites.Length - 1;
            Vector2 spr = sprites[i].bounds.size;
            float tileH = Mathf.Min(needH, Mathf.Max(needH * decorSize, 2f * D * tanV * 0.35f));
            float scale = tileH / spr.y;
            float tileW = spr.x * scale;
            float width = needW + tileW;
            float shift = (float)rnd.NextDouble() * tileW * 0.5f;

            var go = new GameObject("Fond " + LevelBackgroundPainter.LayerNames[i]);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(shift - tileW * 0.25f, 0f, z);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[i];
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(width / scale, motes ? needH / scale : spr.y);
            sr.sortingOrder = -300 + i * 2 + 1;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;

            float gap = (needH - tileH) * 0.5f;
            if (!motes && gap > 0.001f && pixel != null)
            {
                EdgeColors(LevelBackgroundPainter.LayerNames[i], out Color topC, out Color botC);
                float overlap = tileH * 0.01f;
                Cap(root.transform, "Haut", i, pixel, topC, new Vector3(0f, (tileH + gap) * 0.5f, z), width, gap + overlap);
                Cap(root.transform, "Bas", i, pixel, botC, new Vector3(0f, -(tileH + gap) * 0.5f, z), width, gap + overlap);
            }
            farthest = Mathf.Max(farthest, D);
        }

        if (cam.farClipPlane < farthest * 1.15f)
        {
            Undo.RecordObject(cam, "Far clip");
            cam.farClipPlane = farthest * 1.3f;
            Debug.Log($"[Fond de niveau] Far Clip Plane de la caméra augmenté à {cam.farClipPlane:0}.");
        }
        Selection.activeGameObject = root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log($"[Fond de niveau] Fond placé sur {level.size.x:0} × {level.size.y:0} unités, " +
                  $"calques de Z = {depths.Min():0} à {depths.Max():0}.");
    }
    static void Cap(Transform root, string side, int i, Sprite pixel, Color c, Vector3 pos, float w, float h)
    {
        var go = new GameObject($"Fond {LevelBackgroundPainter.LayerNames[i]} ({side})");
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pixel;
        sr.color = c;
        sr.sortingOrder = -300 + i * 2;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }
    static void EdgeColors(string layerName, out Color top, out Color bottom)
    {
        top = bottom = new Color(0.08f, 0.1f, 0.15f, 1f);
        string path = $"{Folder}/level_bg_{layerName}.png";
        if (!File.Exists(path)) return;
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(File.ReadAllBytes(path))) { DestroyImmediate(tex); return; }
        Color Avg(int y)
        {
            Color sum = Color.clear; float wsum = 0f;
            for (int x = 0; x < tex.width; x += 4)
            {
                Color p = tex.GetPixel(x, y);
                sum += p * p.a; wsum += p.a;
            }
            if (wsum <= 0f) return new Color(0.08f, 0.1f, 0.15f, 1f);
            Color c = sum / wsum; c.a = 1f;
            return c;
        }
        top = Avg(tex.height - 1);
        bottom = Avg(0);
        DestroyImmediate(tex);
    }

    static Sprite PixelSprite()
    {
        string path = $"{Folder}/level_bg_pixel.png";
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Folder);
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int k = 0; k < 16; k++) px[k] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 4;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void RemoveOld()
    {
        foreach (var old in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(t => t != null && t.parent == null && t.name == RootName).Select(t => t.gameObject).ToList())
            Undo.DestroyObjectImmediate(old);
    }
}
