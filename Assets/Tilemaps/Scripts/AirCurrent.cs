using System.Collections.Generic;
using UnityEngine;

// Courant d'air : pousse les joueurs (et les caisses) dans une direction tant qu'ils sont dans la zone.
// S'exécute après PlayerMovement (qui remet la vitesse X à chaque frame).
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BoxCollider))]
public class AirCurrent : MonoBehaviour
{
    [Tooltip("Direction de la poussée (haut, bas, gauche, droite...).")]
    public Vector2 direction = Vector2.up;
    [Tooltip("Vitesse donnée par le courant (unités / s).")]
    public float vitesse = 7f;
    [Tooltip("À quelle vitesse on atteint cette vitesse (verticale).")]
    public float acceleration = 60f;
    public bool actif = true;

    [Header("Visuel")]
    public Sprite trainee;
    public int nombreTrainees = 24;
    public Color couleur = new Color(0.85f, 0.93f, 1f, 0.35f);
    public int ordreAffichage = 3;

    readonly HashSet<Rigidbody> inside = new HashSet<Rigidbody>();
    BoxCollider box;
    Transform[] streaks;
    float[] phase;

    void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        if (trainee != null && nombreTrainees > 0)
        {
            streaks = new Transform[nombreTrainees];
            phase = new float[nombreTrainees];
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            for (int i = 0; i < nombreTrainees; i++)
            {
                var go = new GameObject("Trainee");
                go.transform.SetParent(transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = trainee;
                sr.color = couleur;
                sr.sortingOrder = ordreAffichage;
                streaks[i] = go.transform;
                phase[i] = Random.value;
                go.transform.localPosition = RandomPoint(Random.value);
            }
        }
    }

    Vector3 RandomPoint(float along)
    {
        Vector3 c = box.center, s = box.size;
        Vector2 d = direction.normalized;
        Vector3 p = new Vector3(c.x + (Random.value - 0.5f) * s.x, c.y + (Random.value - 0.5f) * s.y, -0.05f);
        if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) p.x = c.x - s.x * 0.5f * Mathf.Sign(d.x) + s.x * along * Mathf.Sign(d.x);
        else p.y = c.y - s.y * 0.5f * Mathf.Sign(d.y) + s.y * along * Mathf.Sign(d.y);
        return p;
    }

    void Update()
    {
        if (streaks == null) return;
        Vector3 c = box.center, s = box.size;
        Vector2 d = direction.normalized;
        bool horizontal = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        float half = (horizontal ? s.x : s.y) * 0.5f;
        for (int i = 0; i < streaks.Length; i++)
        {
            var t = streaks[i];
            if (t.gameObject.activeSelf != actif) t.gameObject.SetActive(actif);
            if (!actif) continue;
            t.localPosition += (Vector3)(d * vitesse * 1.5f * Time.deltaTime);
            float along = horizontal ? (t.localPosition.x - c.x) * Mathf.Sign(d.x) : (t.localPosition.y - c.y) * Mathf.Sign(d.y);
            if (along > half) { t.localPosition = RandomPoint(0f); along = -half; }
            var sr = t.GetComponent<SpriteRenderer>();
            var col = couleur;
            col.a *= Mathf.Clamp01(Mathf.Min(along + half, half - along) / 1.5f);
            sr.color = col;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        var rb = other.attachedRigidbody;
        if (rb != null && !rb.isKinematic) inside.Add(rb);
    }

    void OnTriggerExit(Collider other)
    {
        var rb = other.attachedRigidbody;
        if (rb != null) inside.Remove(rb);
    }

    void FixedUpdate()
    {
        if (!actif) return;
        inside.RemoveWhere(r => r == null);
        Vector2 d = direction.normalized;
        float dt = Time.fixedDeltaTime;
        foreach (var rb in inside)
        {
            Vector3 v = rb.linearVelocity;
            if (Mathf.Abs(d.x) > 0.01f)
            {
                if (rb.GetComponent<PlayerMovement>() != null) v.x += d.x * vitesse;
                else v.x = Mathf.MoveTowards(v.x, d.x * vitesse, acceleration * dt);
            }
            if (Mathf.Abs(d.y) > 0.01f)
            {
                v.y = Mathf.MoveTowards(v.y, d.y * vitesse, acceleration * dt);
                if (d.y > 0f) v.y += 40f * dt * d.y; // compense la gravité renforcée du joueur
            }
            rb.linearVelocity = v;
        }
    }

    public void Activate() => actif = true;
    public void Deactivate() => actif = false;
    public void Toggle() => actif = !actif;

    void OnDrawGizmos()
    {
        var b = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.8f, 0.95f, 1f, 0.7f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(b.center, b.size);
        Gizmos.DrawLine(b.center, b.center + (Vector3)direction.normalized * 1.5f);
    }
}
