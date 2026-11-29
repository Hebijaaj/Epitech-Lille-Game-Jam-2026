using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CrumblingPlatform : MonoBehaviour
{
    [Tooltip("Temps avant qu'elle tombe (s).")]
    public float delai = 0.6f;
    [Tooltip("Temps avant qu'elle revienne (s).")]
    public float reapparition = 3f;
    [Tooltip("L'objet qui porte les sprites (il tremble et tombe).")]
    public Transform visuel;

    BoxCollider col;
    SpriteRenderer[] srs;
    bool busy;
    readonly List<Collider> movers = new List<Collider>();
    float nextScan;

    void Awake()
    {
        col = GetComponent<BoxCollider>();
        if (visuel == null) visuel = transform;
        srs = visuel.GetComponentsInChildren<SpriteRenderer>();
    }

    void FixedUpdate()
    {
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 1f;
            movers.Clear();
            foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (rb.isKinematic) continue;
                foreach (var cc in rb.GetComponentsInChildren<Collider>())
                    if (!cc.isTrigger) movers.Add(cc);
            }
        }
        Bounds bb = col.bounds;
        float top = bb.max.y;
        foreach (var m in movers)
        {
            if (m == null || m.attachedRigidbody == null) continue;
            Bounds cb = m.bounds;
            if (cb.max.x < bb.min.x - 0.5f || cb.min.x > bb.max.x + 0.5f) continue;
            float feet = cb.min.y;
            float vy = m.attachedRigidbody.linearVelocity.y;
            if (feet >= top - 0.1f) Physics.IgnoreCollision(m, col, false);
            else if (vy > 0.05f || feet < top - 0.6f) Physics.IgnoreCollision(m, col, true);
        }
    }

    void OnCollisionEnter(Collision c)
    {
        if (busy || c.rigidbody == null || c.rigidbody.isKinematic) return;
        if (c.collider.bounds.min.y < col.bounds.max.y - 0.3f) return; // touché par en dessous ou le côté
        StartCoroutine(Crumble());
    }

    IEnumerator Crumble()
    {
        busy = true;
        Vector3 rest = visuel.localPosition;
        for (float t = 0f; t < delai; t += Time.deltaTime)
        {
            visuel.localPosition = rest + (Vector3)(Random.insideUnitCircle * 0.05f);
            yield return null;
        }
        col.enabled = false;
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            visuel.localPosition = rest + Vector3.down * (t * t * 12f);
            SetAlpha(1f - t / 0.45f);
            yield return null;
        }
        SetAlpha(0f);
        visuel.localPosition = rest;
        yield return new WaitForSeconds(reapparition);
        col.enabled = true;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) { SetAlpha(t / 0.3f); yield return null; }
        SetAlpha(1f);
        busy = false;
    }

    void SetAlpha(float a)
    {
        foreach (var sr in srs) { var c = sr.color; c.a = a; sr.color = c; }
    }
}
