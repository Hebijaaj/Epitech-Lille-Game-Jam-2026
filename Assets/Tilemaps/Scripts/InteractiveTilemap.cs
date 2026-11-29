using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[ExecuteAlways]
[RequireComponent(typeof(Tilemap))]
public class InteractiveTilemap : MonoBehaviour
{
    const string ContainerName = "_Interactifs";
    Tilemap tilemap;
    bool startedInPlay;

    void OnEnable()
    {
        tilemap = GetComponent<Tilemap>();
        Tilemap.tilemapTileChanged += OnTilesChanged;
        if (!Application.isPlaying)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += Sync;
#endif
            return;
        }
        if (startedInPlay) return;
        startedInPlay = true;
        Sync();
        tilemap.CompressBounds();
        foreach (var p in tilemap.cellBounds.allPositionsWithin)
            if (tilemap.GetTile(p) is ButtonTile) tilemap.SetTile(p, null);
    }

    void OnDisable()
    {
        Tilemap.tilemapTileChanged -= OnTilesChanged;
    }

    void OnTilesChanged(Tilemap tm, Tilemap.SyncTile[] tiles)
    {
        if (tm != tilemap || Application.isPlaying) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall -= Sync;
        UnityEditor.EditorApplication.delayCall += Sync;
#endif
    }

    [ContextMenu("Resynchroniser les boutons")]
    public void Sync()
    {
        if (this == null) return;
        if (tilemap == null) tilemap = GetComponent<Tilemap>();
        Transform container = transform.Find(ContainerName);
        if (container == null)
        {
            container = new GameObject(ContainerName).transform;
            container.SetParent(transform, false);
        }

        var existing = new Dictionary<Vector3Int, TileButton>();
        bool changed = false;
        foreach (var b in container.GetComponentsInChildren<TileButton>(true))
        {
            var tile = tilemap.GetTile(b.cell) as ButtonTile;
            if (tile == null || tile != b.sourceTile || existing.ContainsKey(b.cell))
            {
                Kill(b.gameObject);
                changed = true;
                continue;
            }
            b.transform.localPosition = tilemap.GetCellCenterLocal(b.cell);
            existing[b.cell] = b;
        }

        tilemap.CompressBounds();
        foreach (var p in tilemap.cellBounds.allPositionsWithin)
        {
            if (!(tilemap.GetTile(p) is ButtonTile tile) || existing.ContainsKey(p)) continue;
            Create(container, tile, p);
            changed = true;
        }
#if UNITY_EDITOR
        if (changed && !Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    void Create(Transform container, ButtonTile tile, Vector3Int p)
    {
        string label = tile.mode == TileButton.Mode.Verrou ? "Bouton Verrou" : "Bouton Pression";
        var go = new GameObject($"{label} ({p.x},{p.y})");
        go.transform.SetParent(container, false);
        go.transform.localPosition = tilemap.GetCellCenterLocal(p);

        var tr = GetComponent<TilemapRenderer>();
        int layerId = tr != null ? tr.sortingLayerID : 0;
        int order = tr != null ? tr.sortingOrder : 1;

        SpriteRenderer Part(string n, Sprite s, Transform parent, int o)
        {
            var child = new GameObject(n);
            child.transform.SetParent(parent, false);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingLayerID = layerId;
            sr.sortingOrder = order + o;
            return sr;
        }
        Part("Socle", tile.socle, go.transform, 0);
        var cap = Part("Cap", tile.cap, go.transform, 1);
        var glow = Part("Glow", tile.glow, cap.transform, 2);
        glow.color = new Color(1f, 1f, 1f, 0f);
        Part("Front", tile.front, go.transform, 3);
        Vector3 cell = tilemap.layoutGrid != null ? tilemap.layoutGrid.cellSize : Vector3.one;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, -cell.y * 0.5f + cell.y * 0.2f, 0f);
        box.size = new Vector3(cell.x * 0.85f, cell.y * 0.4f, 2f);

        var btn = go.AddComponent<TileButton>();
        btn.mode = tile.mode;
        btn.cap = cap.transform;
        btn.glow = glow;
        btn.pressDepth = tile.pressDepth;
        btn.cell = p;
        btn.sourceTile = tile;
    }

    static void Kill(GameObject go)
    {
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }
}
