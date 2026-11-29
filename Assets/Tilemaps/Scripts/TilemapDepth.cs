using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public class TilemapDepth : MonoBehaviour
{
    [Tooltip("Profondeur totale en unités (1 = une case).")]
    public float thickness = 1f;
    [Range(1, 24)] public int slices = 8;
    [Tooltip("Teinte de la tranche la plus au fond.")]
    public Color backColor = new Color(0.32f, 0.36f, 0.45f, 1f);

    string Prefix => name + "_Depth_";
    Transform Parent => transform.parent;
    void Start() => Build();
    [ContextMenu("Générer la profondeur")]
    public void Build()
    {
        Clear();
        var src = GetComponent<Tilemap>();
        var srcRenderer = GetComponent<TilemapRenderer>();
        src.CompressBounds();
        BoundsInt b = src.cellBounds;
        TileBase[] tiles = src.GetTilesBlock(b);

        for (int i = 1; i <= slices; i++)
        {
            float t = (float)i / slices;
            var go = new GameObject(Prefix + i);
            go.layer = gameObject.layer;
            go.transform.SetParent(Parent, false);
            go.transform.localPosition = transform.localPosition + new Vector3(0f, 0f, thickness * t);
            go.transform.localRotation = transform.localRotation;
            go.transform.localScale = transform.localScale;

            var tm = go.AddComponent<Tilemap>();
            tm.tileAnchor = src.tileAnchor;
            tm.orientation = src.orientation;
            tm.SetTilesBlock(b, tiles);
            Color c = Color.Lerp(Color.white, backColor, t);
            c.a = src.color.a;
            tm.color = src.color * c;
            var r = go.AddComponent<TilemapRenderer>();
            if (srcRenderer != null)
            {
                r.sharedMaterial = srcRenderer.sharedMaterial;
                r.sortingLayerID = srcRenderer.sortingLayerID;
                r.sortingOrder = srcRenderer.sortingOrder - 1;   // toujours derrière la face avant
                r.mode = srcRenderer.mode;
            }
        }
    }

    [ContextMenu("Supprimer la profondeur")]
    public void Clear()
    {
        if (Parent == null) return;
        for (int i = Parent.childCount - 1; i >= 0; i--)
        {
            var c = Parent.GetChild(i);
            if (!c.name.StartsWith(Prefix)) continue;
            if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject);
        }
    }
}
