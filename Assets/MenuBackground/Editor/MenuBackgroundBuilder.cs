using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class MenuBackgroundBuilder
{
    const string Folder = "Assets/MenuBackground/Sprites";
    const string RootName = "Menu Background";

    static readonly float[] DepthFactor = { 9f, 6f, 4f, 2.6f, 1.6f, 1.25f };

    const float Margin = 1.12f;

    [MenuItem("Tools/Menu/Créer le fond du menu")]
    public static void Build()
    {
        var paths = AssetDatabase.FindAssets("t:Texture2D menu_", new[] { Folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.Contains("fond_complet"))
            .OrderBy(p => p)
            .ToList();
        if (paths.Count == 0) { Debug.LogError("[Menu] Aucun calque trouvé dans " + Folder); return; }

        foreach (var p in paths)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp.textureType == TextureImporterType.Sprite && imp.maxTextureSize == 4096) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            imp.maxTextureSize = 4096;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }

        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
        if (cam == null) { Debug.LogError("[Menu] Aucune caméra dans la scène."); return; }

        foreach (var old in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(t => t != null && t.name == RootName).Select(t => t.gameObject).ToList())
            Undo.DestroyObjectImmediate(old);

        Transform ct = cam.transform;
        Vector3 camPos = ct.position;
        Quaternion camRot = ct.rotation;

        var pts = new List<Vector3>();
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c.renderMode != RenderMode.WorldSpace || !c.isRootCanvas) continue;
            var corners = new Vector3[4];
            ((RectTransform)c.transform).GetWorldCorners(corners);
            foreach (var w in corners) pts.Add(ct.InverseTransformPoint(w));
        }

        float canvasDist;
        Vector2 center, span;
        if (pts.Count > 0)
        {
            canvasDist = Mathf.Max(0.01f, pts.Where(p => p.z > 0).Select(p => p.z).DefaultIfEmpty(10f).Min());
            var proj = pts.Where(p => p.z > 0.001f).Select(p => new Vector2(p.x, p.y) * (canvasDist / p.z)).ToList();
            if (proj.Count == 0) proj.Add(Vector2.zero);
            Vector2 min = new Vector2(proj.Min(p => p.x), proj.Min(p => p.y));
            Vector2 max = new Vector2(proj.Max(p => p.x), proj.Max(p => p.y));
            center = (min + max) * 0.5f;
            span = max - min;
        }
        else
        {
            canvasDist = 10f;
            center = Vector2.zero;
            span = Vector2.zero;
            Debug.LogWarning("[Menu] Aucun Canvas World Space trouvé : fond calé sur la vue actuelle.");
        }

        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * cam.aspect;

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, RootName);
        root.transform.SetPositionAndRotation(camPos, camRot);

        for (int i = 0; i < paths.Count; i++)
        {
            float f = DepthFactor[Mathf.Min(i, DepthFactor.Length - 1)];
            float d = canvasDist * f;
            bool fitScreenOnly = i >= 4;
            float travelW = fitScreenOnly ? 0f : Mathf.Max(0f, span.x - 2f * canvasDist * tanH);
            float travelH = fitScreenOnly ? 0f : Mathf.Max(0f, span.y - 2f * canvasDist * tanV);
            float needW = 2f * d * tanH * Margin + travelW;
            float needH = 2f * d * tanV * Margin + travelH;
            float scale = Mathf.Max(needW / 25.6f, needH / 14.4f);
            var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(paths[i]));
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = fitScreenOnly ? new Vector3(0f, 0f, d) : new Vector3(center.x, center.y, d);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
            sr.sortingOrder = -100 + i;
        }

        if (cam.farClipPlane < canvasDist * DepthFactor[0] * 1.2f)
        {
            Undo.RecordObject(cam, "Far clip");
            cam.farClipPlane = canvasDist * DepthFactor[0] * 1.5f;
            Debug.Log("[Menu] Far Clip Plane de la caméra augmenté à " + cam.farClipPlane);
        }
        root.AddComponent<MenuParallax>();
        Selection.activeGameObject = root;
        Debug.Log($"[Menu] Fond créé : {paths.Count} calques entre {canvasDist * DepthFactor[DepthFactor.Length - 1]:0.#} " +
                  $"et {canvasDist * DepthFactor[0]:0.#} unités derrière la caméra.");
    }
}
