using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Tiles/Liquid Tile")]
public class LiquidTile : TileBase
{
    [Tooltip("Tag du perso qui ne meurt PAS dans ce liquide (Fire pour la lave, Water pour l'eau).")]
    public string safeTag = "Fire";
    public Sprite[] surfaceFrames;
    public Sprite[] bodyFrames;
    [Tooltip("Images par seconde de l'animation.")]
    public float animationSpeed = 6f;

    [Tooltip("Hauteur de la surface du liquide dans la case du haut")]
    [Range(0.1f, 1f)] public float surfaceHeight = 0.72f;

    public bool IsSurface(Vector3Int p, ITilemap tm) => tm.GetTile(p + Vector3Int.up) != this;
    public bool IsSurface(Vector3Int p, Tilemap tm) => tm.GetTile(p + Vector3Int.up) != this;

    Sprite[] Frames(Vector3Int p, ITilemap tm) => IsSurface(p, tm) ? surfaceFrames : bodyFrames;

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        tilemap.RefreshTile(position);
        tilemap.RefreshTile(position + Vector3Int.down);
        tilemap.RefreshTile(position + Vector3Int.up);
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        var f = Frames(position, tilemap);
        tileData.sprite = f != null && f.Length > 0 ? f[0] : null;
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.colliderType = Tile.ColliderType.None;
    }

    public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData tileAnimationData)
    {
        var f = Frames(position, tilemap);
        if (f == null || f.Length < 2) return false;
        tileAnimationData.animatedSprites = f;
        tileAnimationData.animationSpeed = animationSpeed;
        tileAnimationData.animationStartTime = 0f;
        return true;
    }
}
