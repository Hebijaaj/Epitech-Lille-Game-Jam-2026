using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Le point de réapparition partagé (mis dans Respawn Point des LiquidZone).")]
    public Transform respawnPoint;
    [Tooltip("Décalage du point de réapparition par rapport au centre de la zone.")]
    public Vector3 offset = new Vector3(0f, 0.2f, 0f);

    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };

    void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (respawnPoint == null || other.isTrigger) return;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        bool isPlayer = go.layer == LayerMask.NameToLayer("Player");
        foreach (var t in PlayerTags) if (go.CompareTag(t)) isPlayer = true;
        if (isPlayer) respawnPoint.position = transform.position + offset;
    }

    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.6f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
