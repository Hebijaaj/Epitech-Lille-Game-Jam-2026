using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class LevelGoal : MonoBehaviour
{
    [Tooltip("Scène à charger à l'arrivée (vide = rien).")]
    public string sceneSuivante = "";
    [Tooltip("Appelé une fois quand tous les joueurs sont arrivés.")]
    public UnityEvent onAllPlayersArrived;

    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };
    readonly HashSet<GameObject> inside = new HashSet<GameObject>();
    bool done;

    void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    static GameObject PlayerOf(Collider c)
    {
        if (c.isTrigger) return null;
        GameObject go = c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject;
        bool isPlayer = go.layer == LayerMask.NameToLayer("Player");
        foreach (var t in PlayerTags) if (go.CompareTag(t)) isPlayer = true;
        return isPlayer ? go : null;
    }

    void OnTriggerEnter(Collider other)
    {
        var p = PlayerOf(other);
        if (p == null) return;
        inside.Add(p);
        Check();
    }

    void OnTriggerExit(Collider other)
    {
        var p = PlayerOf(other);
        if (p != null) inside.Remove(p);
    }

    void Check()
    {
        if (done) return;
        int total = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).Length;
        inside.RemoveWhere(g => g == null);
        if (total == 0 || inside.Count < total) return;
        done = true;
        onAllPlayersArrived?.Invoke();
        if (!string.IsNullOrEmpty(sceneSuivante)) SceneManager.LoadScene(sceneSuivante);
    }

    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
