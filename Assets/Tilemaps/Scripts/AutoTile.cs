using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Tiles/Auto Tile")]
public class AutoTile : TileBase
{
    public enum Mode { Blob47, Horizontal }

    public Mode mode = Mode.Blob47;
    public Tile.ColliderType colliderType = Tile.ColliderType.Grid;
    public Color color = Color.white;
    [Tooltip("Un sprite par combinaison de voisins (256 entrées, remplies par l'outil).")]
    public Sprite[] blobSprites = new Sprite[256];
    [Header("Mode Horizontal")]
    public Sprite single;
    public Sprite left;
    public Sprite middle;
    public Sprite right;
    public const int N = 1, NE = 2, E = 4, SE = 8, S = 16, SW = 32, W = 64, NW = 128;

    static readonly Vector3Int[] Offsets =
    {
        new Vector3Int(0, 1, 0),   // N
        new Vector3Int(1, 1, 0),   // NE
        new Vector3Int(1, 0, 0),   // E
        new Vector3Int(1, -1, 0),  // SE
        new Vector3Int(0, -1, 0),  // S
        new Vector3Int(-1, -1, 0), // SW
        new Vector3Int(-1, 0, 0),  // W
        new Vector3Int(-1, 1, 0),  // NW
    };

    public static int Normalize(int m)
    {
        if ((m & N) == 0 || (m & E) == 0) m &= ~NE;
        if ((m & S) == 0 || (m & E) == 0) m &= ~SE;
        if ((m & S) == 0 || (m & W) == 0) m &= ~SW;
        if ((m & N) == 0 || (m & W) == 0) m &= ~NW;
        return m & 0xFF;
    }

    bool Has(ITilemap tilemap, Vector3Int p) => tilemap.GetTile(p) == this;

    bool SolidNeighbour(ITilemap tilemap, Vector3Int position, Vector3Int offset)
    {
        Vector3Int p = position + offset;
        if (Has(tilemap, p)) return true;
        SlopeTile slope = SlopeTile.Covering(tilemap, p, out int i, out int j);
        return slope != null && slope.TouchSolid(i, j, offset.x, offset.y);
    }

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
                tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        tileData.sprite = PickSprite(position, tilemap);
        tileData.color = color;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.colliderType = colliderType;
        tileData.gameObject = null;
    }

    Sprite PickSprite(Vector3Int position, ITilemap tilemap)
    {
        if (mode == Mode.Horizontal)
        {
            bool l = Has(tilemap, position + Vector3Int.left);
            bool r = Has(tilemap, position + Vector3Int.right);
            if (l && r) return middle;
            if (r) return left;
            if (l) return right;
            return single;
        }
        int mask = 0;
        for (int i = 0; i < 8; i++)
            if (SolidNeighbour(tilemap, position, Offsets[i])) mask |= 1 << i;
        mask = Normalize(mask);
        if (blobSprites == null || blobSprites.Length < 256) return null;
        Sprite s = blobSprites[mask];
        return s != null ? s : blobSprites[255];
    }
}
