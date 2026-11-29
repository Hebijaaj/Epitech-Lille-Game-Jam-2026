using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class PoisonRiseZone : MonoBehaviour
{
    public PoisonFlood poison;
    [Tooltip("Hauteur jusqu'où le poison monte.")]
    public float niveauCible = 0f;
    [Tooltip("Vitesse de montée (unités / s).")]
    public float vitesse = 1.3f;

    [Tooltip("Bouton qui fait redescendre le poison après cette zone : dès qu'il est appuyé, la zone ne fait plus jamais monter le poison. Vide = le bouton « Descendre » le plus proche est trouvé tout seul.")]
    public TileButton annuleePar;

    [HideInInspector] public float niveauAvant;
    bool armed = true;
    bool fini;
    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };

    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void Start()
    {
        if (annuleePar == null) annuleePar = TrouverBoutonDescendre();
        if (annuleePar != null)
        {
            if (annuleePar.IsPressed) Terminer();
            annuleePar.onPressed.AddListener(Terminer);
        }
    }

    TileButton TrouverBoutonDescendre()
    {
        if (poison == null) return null;
        TileButton best = null;
        float bestD = float.MaxValue;
        foreach (var b in FindObjectsByType<TileButton>(FindObjectsSortMode.None))
        {
            bool descend = false;
            for (int i = 0; i < b.onPressed.GetPersistentEventCount(); i++)
                if (b.onPressed.GetPersistentTarget(i) == poison && b.onPressed.GetPersistentMethodName(i) == nameof(PoisonFlood.Descendre))
                    descend = true;
            if (!descend) continue;
            float d = Vector2.Distance(b.transform.position, transform.position);
            if (d < bestD) { bestD = d; best = b; }
        }
        return best;
    }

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
