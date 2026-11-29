using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Tiles/Mecanique Tile")]
public class MecaniqueTile : TileBase
{
    public enum Type { Caisse, PlateformeFragile, Courant }

    public Type type = Type.Caisse;
    [Tooltip("Aperçu affiché dans la palette et dans l'éditeur (caché en jeu).")]
    public Sprite icon;

    [Header("Caisse")]
    public Sprite caisse;
    public float masseCaisse = 20f;

    [Header("Plateforme fragile")]
    public Sprite fragileSeule;
    public Sprite fragileGauche, fragileMilieu, fragileDroite;
    public float delai = 0.6f;
    public float reapparition = 3f;

    [Header("Courant d'air (les cases voisines identiques forment une seule zone)")]
    public Vector2 direction = Vector2.up;
    public float vitesse = 7f;
    public Sprite trainee;

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        tileData.sprite = icon;
        tileData.color = Color.white;
        tileData.transform = Matrix4x4.identity;
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.colliderType = Tile.ColliderType.None;
    }
}
