using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public class TilemapCollider3D : MonoBehaviour
{
    [Tooltip("Épaisseur des colliders sur l'axe Z.")]
    public float depth = 2f;
    [Tooltip("Partie haute de la case qui est solide (1 = case pleine, 0.42 = plateformes fines).")]
    [Range(0.05f, 1f)] public float heightFraction = 1f;
    [Tooltip("Plateformes traversables par le dessous (on saute à travers, on retombe dessus).")]
    public bool oneWay = false;
    const string ContainerName = "_Colliders3D";
    readonly List<BoxCollider> boxes = new List<BoxCollider>();
    readonly List<Collider> movers = new List<Collider>();
    float nextScan;

    void Awake() => Build();

    [ContextMenu("Reconstruire les colliders")]
    public void Build()
    {
        var tilemap = GetComponent<Tilemap>();
        tilemap.CompressBounds();
        boxes.Clear();
        Transform old = transform.Find(ContainerName);
        if (old != null)
        {
            old.name = ContainerName + "_old";
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        var container = new GameObject(ContainerName);
        container.layer = gameObject.layer;
        container.transform.SetParent(transform, false);
        BoundsInt b = tilemap.cellBounds;
        Vector3 cell = tilemap.layoutGrid != null ? tilemap.layoutGrid.cellSize : Vector3.one;
        bool mergeRows = heightFraction >= 0.999f;
        var open = new Dictionary<(int, int), int>();
        for (int y = b.yMin; y <= b.yMax; y++)
        {
            var runs = new List<(int, int)>();
            if (y < b.yMax)
            {
                int x = b.xMin;
                while (x < b.xMax)
                {
                    if (!Solid(tilemap, x, y)) { x++; continue; }
                    int start = x;
                    while (x < b.xMax && Solid(tilemap, x, y)) x++;
                    runs.Add((start, x - 1));
                }
            }
            var toClose = new List<(int, int)>();
            foreach (var kv in open)
                if (!mergeRows || !runs.Contains(kv.Key)) toClose.Add(kv.Key);
            foreach (var k in toClose)
            {
                AddBox(container.transform, tilemap, cell, k.Item1, k.Item2, open[k], y - 1);
                open.Remove(k);
            }
            foreach (var r in runs)
                if (!open.ContainsKey(r)) open[r] = y;
        }
        foreach (var p in b.allPositionsWithin)
            if (tilemap.GetTile(p) is SlopeTile slope)
                AddSlope(container.transform, tilemap, cell, p, slope);
    }

    void AddSlope(Transform parent, Tilemap tm, Vector3 cell, Vector3Int origin, SlopeTile slope)
    {
        Vector3 min = tm.CellToLocal(origin);
        float s = slope.size * cell.x;
        float len = s * Mathf.Sqrt(2f);
        float thick = Mathf.Max(0.5f, s * 0.7f);
        Vector3 n = slope.risesRight ? new Vector3(-1f, 1f, 0f).normalized : new Vector3(1f, 1f, 0f).normalized;
        Vector3 mid = new Vector3(min.x + s * 0.5f, min.y + s * 0.5f, 0f);

        var go = new GameObject($"Pente {origin.x},{origin.y}");
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = mid - n * (thick * 0.5f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, slope.risesRight ? 45f : -45f);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(len, thick, depth);
        boxes.Add(box);
    }

    static bool Solid(Tilemap tm, int x, int y)
    {
        var p = new Vector3Int(x, y, 0);
        return tm.HasTile(p) && tm.GetColliderType(p) != Tile.ColliderType.None;
    }

    void AddBox(Transform parent, Tilemap tm, Vector3 cell, int x0, int x1, int y0, int y1)
    {
        Vector3 min = tm.CellToLocal(new Vector3Int(x0, y0, 0));
        float w = (x1 - x0 + 1) * cell.x;
        float h = (y1 - y0 + 1) * cell.y;
        float solidH = heightFraction >= 0.999f ? h : cell.y * heightFraction;
        float top = min.y + h;
        var go = new GameObject($"Box {x0}..{x1} / {y0}..{y1}");
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        var box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(min.x + w * 0.5f, top - solidH * 0.5f, 0f);
        box.size = new Vector3(w, solidH, depth);
        boxes.Add(box);
    }

    void FixedUpdate()
    {
        if (!oneWay || boxes.Count == 0) return;
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 1f;
            movers.Clear();
            foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (rb.isKinematic) continue;
                foreach (var c in rb.GetComponentsInChildren<Collider>())
                    if (!c.isTrigger) movers.Add(c);
            }
        }
        foreach (var c in movers)
        {
            if (c == null || c.attachedRigidbody == null) continue;
            float feet = c.bounds.min.y;
            float vy = c.attachedRigidbody.linearVelocity.y;
            Bounds cb = c.bounds;
            foreach (var box in boxes)
            {
                Bounds bb = box.bounds;
                if (cb.max.x < bb.min.x - 0.5f || cb.min.x > bb.max.x + 0.5f) continue;
                float top = bb.max.y;

                if (feet >= top - 0.1f)
                    Physics.IgnoreCollision(c, box, false);
                else if (vy > 0.05f || feet < top - 0.6f)
                    Physics.IgnoreCollision(c, box, true);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
        foreach (var box in boxes)
            if (box != null) Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
    }
}
