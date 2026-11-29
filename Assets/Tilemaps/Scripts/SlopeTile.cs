using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Tiles/Slope Tile")]
public class SlopeTile : Tile
{
    public const int MaxSize = 2;

    [Range(1, MaxSize)] public int size = 1;
    [Tooltip("Vrai = la pente monte vers la droite.")]
    public bool risesRight = true;
    public bool PointSolid(float fx, float fy) => fy <= (risesRight ? fx : size - fx) + 0.001f;

    public bool TouchSolid(int i, int j, int dx, int dy)
    {
        int x0 = dx < 0 ? i + 1 : i, x1 = dx > 0 ? i : i + 1;
        int y0 = dy > 0 ? j : j + 1, y1 = dy < 0 ? j + 1 : j;
        if (dx == 0) { x0 = i; x1 = i + 1; }
        if (dy == 0) { y0 = j; y1 = j + 1; }
        return PointSolid(x0, y0) && PointSolid(x1, y1) && PointSolid(x0, y1) && PointSolid(x1, y0);
    }

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (int y = -1; y <= size; y++)
            for (int x = -1; x <= size; x++)
                tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        base.GetTileData(position, tilemap, ref tileData);
        tileData.colliderType = ColliderType.None;
    }

    public static SlopeTile Covering(ITilemap tm, Vector3Int p, out int i, out int j)
    {
        for (int ox = 0; ox < MaxSize; ox++)
            for (int oy = 0; oy < MaxSize; oy++)
            {
                if (tm.GetTile(p - new Vector3Int(ox, oy, 0)) is SlopeTile st && ox < st.size && oy < st.size)
                {
                    i = ox; j = oy;
                    return st;
                }
            }
        i = j = 0;
        return null;
    }
}
