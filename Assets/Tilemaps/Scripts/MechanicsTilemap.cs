using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[ExecuteAlways]
[RequireComponent(typeof(Tilemap))]
public class MechanicsTilemap : MonoBehaviour
{
    const string ContainerName = "_Mecaniques";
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
            if (tilemap.GetTile(p) is MecaniqueTile) tilemap.SetTile(p, null);
    }

    void OnDisable() => Tilemap.tilemapTileChanged -= OnTilesChanged;

    void OnTilesChanged(Tilemap tm, Tilemap.SyncTile[] tiles)
    {
        if (tm != tilemap || Application.isPlaying) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall -= Sync;
        UnityEditor.EditorApplication.delayCall += Sync;
#endif
    }

    struct Item { public string key; public MecaniqueTile tile; public RectInt rect; }

    [ContextMenu("Resynchroniser les mécaniques")]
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

        var items = Collect();
        var wanted = new Dictionary<string, Item>();
        foreach (var it in items) wanted[it.key] = it;

        bool changed = false;
        var have = new HashSet<string>();
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            var c = container.GetChild(i);
            if (!wanted.ContainsKey(c.name) || have.Contains(c.name)) { Kill(c.gameObject); changed = true; continue; }
            have.Add(c.name);
        }
        foreach (var it in items)
        {
            if (have.Contains(it.key)) continue;
            Create(container, it);
            changed = true;
        }
#if UNITY_EDITOR
        if (changed && !Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    List<Item> Collect()
    {
        var list = new List<Item>();
        tilemap.CompressBounds();
        var b = tilemap.cellBounds;
        var used = new HashSet<Vector3Int>();
        MecaniqueTile At(int x, int y) => tilemap.GetTile(new Vector3Int(x, y, 0)) as MecaniqueTile;

        for (int y = b.yMin; y < b.yMax; y++)
            for (int x = b.xMin; x < b.xMax; x++)
            {
                var p = new Vector3Int(x, y, 0);
                var t = At(x, y);
                if (t == null || used.Contains(p)) continue;
                switch (t.type)
                {
                    case MecaniqueTile.Type.Caisse:
                        used.Add(p);
                        list.Add(new Item { key = $"Caisse ({x},{y})", tile = t, rect = new RectInt(x, y, 1, 1) });
                        break;
                    case MecaniqueTile.Type.PlateformeFragile:
                    {
                        int x1 = x;
                        while (At(x1 + 1, y) == t) x1++;
                        for (int i = x; i <= x1; i++) used.Add(new Vector3Int(i, y, 0));
                        list.Add(new Item { key = $"Plateforme fragile ({x}..{x1},{y})", tile = t, rect = new RectInt(x, y, x1 - x + 1, 1) });
                        break;
                    }
                    case MecaniqueTile.Type.Courant:
                    {
                        int x1 = x;
                        while (At(x1 + 1, y) == t && !used.Contains(new Vector3Int(x1 + 1, y, 0))) x1++;
                        int y1 = y;
                        while (true)
                        {
                            bool full = true;
                            for (int i = x; i <= x1 && full; i++)
                                if (At(i, y1 + 1) != t || used.Contains(new Vector3Int(i, y1 + 1, 0))) full = false;
                            if (!full) break;
                            y1++;
                        }
                        for (int j = y; j <= y1; j++) for (int i = x; i <= x1; i++) used.Add(new Vector3Int(i, j, 0));
                        list.Add(new Item { key = $"Courant {t.name} ({x}..{x1},{y}..{y1})", tile = t, rect = new RectInt(x, y, x1 - x + 1, y1 - y + 1) });
                        break;
                    }
                }
            }
        return list;
    }

    Vector3 CellCenter(int x, int y) => tilemap.GetCellCenterLocal(new Vector3Int(x, y, 0));

    void Create(Transform container, Item it)
    {
        var t = it.tile;
        var go = new GameObject(it.key);
        go.transform.SetParent(container, false);
        int ground = LayerMask.NameToLayer("Ground");
        var r = it.rect;
        Vector3 a = CellCenter(r.xMin, r.yMin), z = CellCenter(r.xMax - 1, r.yMax - 1);
        go.transform.localPosition = (a + z) * 0.5f;
        Vector3 cell = tilemap.layoutGrid != null ? tilemap.layoutGrid.cellSize : Vector3.one;

        switch (t.type)
        {
            case MecaniqueTile.Type.Caisse:
            {
                if (ground >= 0) go.layer = ground;
                go.transform.localPosition += new Vector3(0f, -0.04f, 0f);
                go.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = t.caisse;
                sr.sortingOrder = 1;
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(cell.x, cell.y, 1.6f);
                box.sharedMaterial = new PhysicsMaterial("Caisse") { dynamicFriction = 0.15f, staticFriction = 0.15f, frictionCombine = PhysicsMaterialCombine.Minimum };
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = t.masseCaisse;
                go.AddComponent<Crate>();
                break;
            }
            case MecaniqueTile.Type.PlateformeFragile:
            {
                if (ground >= 0) go.layer = ground;
                var visuel = new GameObject("Visuel").transform;
                visuel.SetParent(go.transform, false);
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    Sprite s = r.width == 1 ? t.fragileSeule : x == r.xMin ? t.fragileGauche : x == r.xMax - 1 ? t.fragileDroite : t.fragileMilieu;
                    var c = new GameObject($"case {x}");
                    c.transform.SetParent(visuel, false);
                    c.transform.localPosition = CellCenter(x, r.yMin) - go.transform.localPosition;
                    var sr = c.AddComponent<SpriteRenderer>();
                    sr.sprite = s;
                }
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(r.width * cell.x, 0.42f * cell.y, 2f);
                box.center = new Vector3(0f, cell.y * (0.5f - 0.21f), 0f);
                var cp = go.AddComponent<CrumblingPlatform>();
                cp.visuel = visuel;
                cp.delai = t.delai;
                cp.reapparition = t.reapparition;
                break;
            }
            case MecaniqueTile.Type.Courant:
            {
                int ir = LayerMask.NameToLayer("Ignore Raycast");
                if (ir >= 0) go.layer = ir;
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(r.width * cell.x, r.height * cell.y, 2f);
                var ac = go.AddComponent<AirCurrent>();
                ac.direction = t.direction;
                ac.vitesse = t.vitesse;
                ac.trainee = t.trainee;
                ac.nombreTrainees = Mathf.Clamp(r.width * r.height / 8, 4, 60);
                break;
            }
        }
    }

    static void Kill(GameObject go)
    {
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }
}
