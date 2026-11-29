using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovingPlatform : MonoBehaviour
{
    public enum Mode { AllerRetour, SurActivation }

    public Mode mode = Mode.AllerRetour;
    [Tooltip("Déplacement jusqu'au point d'arrivée (en unités, 1 case = 1).")]
    public Vector3 deplacement = new Vector3(5f, 0f, 0f);
    [Tooltip("Vitesse (unités / s).")]
    public float vitesse = 2.5f;
    [Tooltip("Pause à chaque bout (s).")]
    public float pause = 0.8f;
    [Tooltip("Aller-retour : bouge seulement si actif. Sur activation : actif = va au bout.")]
    public bool actif = true;

    Rigidbody rb;
    Collider col;
    Vector3 a, b;
    float t, wait;
    int dir = 1;
    readonly HashSet<Rigidbody> riders = new HashSet<Rigidbody>();

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        col = GetComponent<Collider>();
        a = transform.position;
        b = a + deplacement;
    }

    void FixedUpdate()
    {
        float len = deplacement.magnitude;
        if (len < 0.001f) return;
        float dt = Time.fixedDeltaTime;
        if (mode == Mode.AllerRetour)
        {
            if (!actif) return;
            if (wait > 0f) { wait -= dt; return; }
            t += dir * vitesse * dt / len;
            if (t >= 1f) { t = 1f; dir = -1; wait = pause; }
            else if (t <= 0f) { t = 0f; dir = 1; wait = pause; }
        }
        else t = Mathf.MoveTowards(t, actif ? 1f : 0f, vitesse * dt / len);

        Vector3 p = Vector3.Lerp(a, b, t);
        Vector3 delta = p - rb.position;
        rb.MovePosition(p);
        // emporte ceux qui sont dessus (le joueur remet sa vitesse X à chaque frame)
        Vector3 carry = new Vector3(delta.x, Mathf.Min(0f, delta.y), 0f);
        riders.RemoveWhere(r => r == null);
        foreach (var r in riders) r.position += carry;
    }

    void OnCollisionStay(Collision c)
    {
        var r = c.rigidbody;
        if (r == null || r.isKinematic || col == null) return;
        if (c.collider.bounds.min.y >= col.bounds.max.y - 0.2f) riders.Add(r);
        else riders.Remove(r);
    }

    void OnCollisionExit(Collision c)
    {
        if (c.rigidbody != null) riders.Remove(c.rigidbody);
    }

    public void Activate() => actif = true;
    public void Deactivate() => actif = false;
    public void Toggle() => actif = !actif;

    void OnDrawGizmos()
    {
        Vector3 start = Application.isPlaying ? a : transform.position;
        Gizmos.color = new Color(0.47f, 0.86f, 1f);
        Gizmos.DrawLine(start, start + deplacement);
        Gizmos.DrawWireSphere(start + deplacement, 0.2f);
    }
}
