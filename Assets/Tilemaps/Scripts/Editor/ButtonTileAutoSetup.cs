using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
static class ButtonTileAutoSetup
{
    static ButtonTileAutoSetup()
    {
        Tilemap.tilemapTileChanged -= OnChanged;
        Tilemap.tilemapTileChanged += OnChanged;
    }

    static void OnChanged(Tilemap tm, Tilemap.SyncTile[] tiles)
    {
        if (Application.isPlaying || tm == null) return;
        if (tm.GetComponent<InteractiveTilemap>() != null) return;
        var scene = tm.gameObject.scene;
        if (!scene.IsValid() || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene)) return;
        if (EditorUtility.IsPersistent(tm.gameObject) || tm.name.Contains("_Depth_")) return;
        foreach (var t in tiles)
        {
            if (!(t.tile is ButtonTile)) continue;
            Undo.AddComponent<InteractiveTilemap>(tm.gameObject);
            return;
        }
    }
}
