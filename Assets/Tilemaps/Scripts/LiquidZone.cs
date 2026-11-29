using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public class LiquidZone : MonoBehaviour
{
    [Tooltip("Seuls les objets avec un de ces tags peuvent mourir dans un liquide.")]
    public string[] playerTags = { "Fire", "Water", "Player" };

    [Tooltip("Optionnel : au lieu de détruire le perso, le renvoyer ici.")]
    public Transform respawnPoint;

    public float depth = 2f;

    [Tooltip("Décoché : le liquide ne tue plus personne (piloté par ActivableLiquid).")]
    public bool deadly = true;
    public UnityEvent<GameObject> onPlayerKilled;

    const string ContainerName = "_LiquidTriggers";

    void Awake() => Build();

    [ContextMenu("Reconstruire les zones")]
    public void Build()
    {
        var tm = GetComponent<Tilemap>();
        tm.CompressBounds();
        Transform old = transform.Find(ContainerName);
        if (old != null)
        {
            old.name += "_old";
            if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject);
        }
        var container = new GameObject(ContainerName).transform;
        container.SetParent(transform, false);

        Vector3 cell = tm.layoutGrid != null ? tm.layoutGrid.cellSize : Vector3.one;
        BoundsInt b = tm.cellBounds;
        for (int y = b.yMin; y < b.yMax; y++)
        {
            int x = b.xMin;
            while (x < b.xMax)
            {
                var p = new Vector3Int(x, y, 0);
                var liquid = tm.GetTile(p) as LiquidTile;
                if (liquid == null) { x++; continue; }
                bool surface = liquid.IsSurface(p, tm);
                int start = x;
                while (x < b.xMax)
                {
                    var q = new Vector3Int(x, y, 0);
                    if (tm.GetTile(q) != liquid || liquid.IsSurface(q, tm) != surface) break;
                    x++;
                }
                Vector3 min = tm.CellToLocal(new Vector3Int(start, y, 0));
                float w = (x - start) * cell.x;
                float h = cell.y * (surface ? liquid.surfaceHeight : 1f);

                var go = new GameObject($"{liquid.name} {start}..{x - 1} / {y}");
                go.transform.SetParent(container, false);
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(min.x + w * 0.5f, min.y + h * 0.5f, 0f);
                box.size = new Vector3(w, h, depth);
                var trig = go.AddComponent<LiquidZoneTrigger>();
                trig.zone = this;
                trig.liquid = liquid;
            }
        }
    }

    public void OnEnterLiquid(LiquidTile liquid, Collider other)
    {
        GameObject target = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        bool isPlayer = false;
        foreach (var t in playerTags)
            if (target.CompareTag(t)) { isPlayer = true; break; }
        if (!deadly || !isPlayer || target.CompareTag(liquid.safeTag)) return;

        onPlayerKilled?.Invoke(target);
        if (respawnPoint != null)
        {
            target.transform.position = respawnPoint.position;
            var rb = target.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }
        else
        {
            Destroy(target);
        }
    }
}
