using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PoisonFlood : MonoBehaviour
{
    [Tooltip("Hauteur de la surface au lancement (unités monde).")]
    public float niveau = 4.5f;
    [Tooltip("Hauteur quand on appelle Descendre().")]
    public float niveauBas = -62f;
    public float vitesseDescente = 6f;
    [Tooltip("Point de réapparition (le même que celui des LiquidZone).")]
    public Transform respawnPoint;
    public UnityEvent<GameObject> onPlayerKilled;

    [Header("Visuel (rempli par le menu)")]
    public SpriteRenderer surface;
    public SpriteRenderer corps;
    [Tooltip("Hauteur, dans le sprite de surface, du haut du liquide (0 = bas, 1 = haut).")]
    public float hautLiquideDansSurface = 0.83f;

    public float Niveau => niveau;

    float target, speed;
    PoisonRiseZone zoneEnCours;
    readonly List<PoisonRiseZone> zonesDeclenchees = new List<PoisonRiseZone>();
    PlayerMovement[] players;
    float nextScan;

    void Awake()
    {
        target = niveau;
        Place();
    }

    public void Descendre()
    {
        foreach (var z in zonesDeclenchees) if (z != null) z.Terminer();
        zonesDeclenchees.Clear();
        MoveTo(niveauBas, vitesseDescente, null);
    }

    public void MoveTo(float y, float v, PoisonRiseZone zone)
    {
        target = y;
        speed = Mathf.Max(0.01f, v);
        zoneEnCours = zone;
        if (zone != null && !zonesDeclenchees.Contains(zone)) zonesDeclenchees.Add(zone);
    }

    void FixedUpdate()
    {
        niveau = Mathf.MoveTowards(niveau, target, speed * Time.fixedDeltaTime);
        if (Mathf.Approximately(niveau, target)) zoneEnCours = null;
        Place();

        if (Time.time >= nextScan || players == null)
        {
            nextScan = Time.time + 1f;
            players = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        }
        var victims = new List<GameObject>();
        foreach (var p in players)
            if (p != null && Submerged(p.gameObject)) victims.Add(p.gameObject);
        if (victims.Count > 0) Kill(victims);
    }

    bool Submerged(GameObject g)
    {
        var c = g.GetComponent<Collider>();
        float y = c != null ? c.bounds.center.y : g.transform.position.y;
        return y < niveau;
    }

    void Kill(List<GameObject> victims)
    {
        foreach (var g in victims) onPlayerKilled?.Invoke(g);
        if (respawnPoint == null) { foreach (var g in victims) Destroy(g); return; }
        if (zoneEnCours != null)
        {
            niveau = target = zoneEnCours.niveauAvant;
            zoneEnCours.Rearm();
            zoneEnCours = null;
        }
        if (respawnPoint.position.y < niveau + 1f)
        {
            niveau = respawnPoint.position.y - 3f;
            target = Mathf.Min(target, niveau);
        }
        foreach (var g in victims)
        {
            var rb = g.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.position = respawnPoint.position;
            }
            g.transform.position = respawnPoint.position;
        }
        Physics.SyncTransforms();
        Place();
    }

    void Place()
    {
        if (surface != null)
        {
            float h = surface.size.y * surface.transform.lossyScale.y;
            var p = surface.transform.position;
            surface.transform.position = new Vector3(p.x, niveau - (hautLiquideDansSurface - 0.5f) * h, p.z);
            if (corps != null)
            {
                float hc = corps.size.y * corps.transform.lossyScale.y;
                var pc = corps.transform.position;
                corps.transform.position = new Vector3(pc.x, niveau - (hautLiquideDansSurface) * h - hc * 0.5f + 0.02f, pc.z);
            }
        }
    }

    void OnValidate()
    {
        if (!Application.isPlaying) Place();
    }
}
