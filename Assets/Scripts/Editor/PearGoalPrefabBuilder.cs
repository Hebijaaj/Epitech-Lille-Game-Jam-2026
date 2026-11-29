using UnityEditor;
using UnityEngine;

public static class PearGoalPrefabBuilder
{
    const string PrefabPath = "Assets/Prefab/Arrivee_Poire.prefab";
    const float HauteurPoire = 1.6f;

    [MenuItem("Tools/Prefabs/Créer le prefab Arrivée (poire)")]
    static void Build()
    {
        var guids = AssetDatabase.FindAssets("pngtree-fresh-pear t:Texture2D");
        if (guids.Length == 0) guids = AssetDatabase.FindAssets("pear t:Texture2D");
        if (guids.Length == 0) { Debug.LogError("[Arrivée] Image de poire (pngtree...) introuvable dans Assets."); return; }
        string texPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 120f;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        if (sprite == null) { Debug.LogError("[Arrivée] Impossible de charger la poire comme Sprite."); return; }

        var root = new GameObject("Arrivee_Poire");
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = HauteurPoire * 0.55f;
        root.AddComponent<SceneTransition>();

        var vis = new GameObject("Poire");
        vis.transform.SetParent(root.transform, false);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 10;
        float h = sprite.bounds.size.y * 0.73f;
        float s = h > 0f ? HauteurPoire / h : 1f;
        vis.transform.localScale = new Vector3(s, s, 1f);

        var halo = new GameObject("Halo");
        halo.transform.SetParent(vis.transform, false);
        halo.transform.localScale = Vector3.one * 1.25f;
        var hsr = halo.AddComponent<SpriteRenderer>();
        hsr.sprite = sprite;
        hsr.sortingOrder = 9;
        hsr.color = new Color(1f, 0.95f, 0.5f, 0.35f);

        var goal = root.AddComponent<PearGoal>();
        goal.visuel = vis.transform;

        if (!AssetDatabase.IsValidFolder("Assets/Prefab")) AssetDatabase.CreateFolder("Assets", "Prefab");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log($"[Arrivée] Prefab créé : {PrefabPath}. Règle « Target Scene » du SceneTransition sur l'instance posée dans le niveau.");
    }
}
