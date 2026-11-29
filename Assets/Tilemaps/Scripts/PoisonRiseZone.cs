using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class PoisonRiseZone : MonoBehaviour
{
    public PoisonFlood poison;
    [Tooltip("Hauteur jusqu'où le poison monte.")]
    public float niveauCible = 0f;
    [Tooltip("Vitesse de montée (unités / s).")]
    public float vitesse = 1.3f;

    [HideInInspector] public float niveauAvant;
    bool armed = true;
    bool fini;
    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };

    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (!armed || poison == null || other.isTrigger) return;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        bool isPlayer = go.layer == LayerMask.NameToLayer("Player");
        foreach (var t in PlayerTags) if (go.CompareTag(t)) isPlayer = true;
        if (!isPlayer) return;
        armed = false;
        niveauAvant = poison.Niveau;
        poison.MoveTo(niveauCible, vitesse, this);
    }

    public void Rearm() { if (!fini) armed = true; }

    public void Terminer() { fini = true; armed = false; }

    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.5f, 1f, 0.3f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
