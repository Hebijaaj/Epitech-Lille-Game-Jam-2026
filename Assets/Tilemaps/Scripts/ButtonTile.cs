using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Tiles/Button Tile")]
public class ButtonTile : TileBase
{
    public TileButton.Mode mode = TileButton.Mode.Pression;

    [Header("Sprites (256 px = 1 case)")]
    [Tooltip("Aperçu complet, affiché dans la palette et dans la scène.")]
    public Sprite icon;
    public Sprite socle;
    public Sprite cap;
    public Sprite front;
    public Sprite glow;

    [Tooltip("De combien le bouton s'enfonce (en unités, 1 = une case).")]
    public float pressDepth = 0.06f;

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        tileData.sprite = icon != null ? icon : socle;
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.colliderType = Tile.ColliderType.None;
    }
}
