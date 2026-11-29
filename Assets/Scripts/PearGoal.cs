using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(SceneTransition))]
public class PearGoal : MonoBehaviour
{
    public enum Declenchement { UnJoueur, TousLesJoueurs }

    [Tooltip("UnJoueur : la scène se charge dès qu'un joueur touche la poire. TousLesJoueurs : il faut que tous les joueurs soient dessus.")]
    public Declenchement declenchement = Declenchement.UnJoueur;

    [Header("Animation")]
    public Transform visuel;
    public float amplitude = 0.2f;
    public float vitesseFlottement = 2f;
    public float balancement = 10f;

    [Header("Événement")]
    public UnityEvent onRamassee;

    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };
    readonly HashSet<GameObject> dedans = new HashSet<GameObject>();
    Vector3 basePos;
    bool ramassee;

    void Awake()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
        if (visuel != null) basePos = visuel.localPosition;
    }

    void Update()
    {
        if (visuel == null) return;
        float t = Time.time * vitesseFlottement;
        visuel.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * amplitude);
        visuel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * balancement);
    }

    void OnTriggerEnter(Collider other)
    {
        var go = Joueur(other);
        if (go == null || ramassee) return;
        dedans.Add(go);
        if (declenchement == Declenchement.TousLesJoueurs)
        {
            int total = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).Length;
            if (dedans.Count < Mathf.Max(1, total)) return;
        }
        Ramasser();
    }

    void OnTriggerExit(Collider other)
    {
        var go = Joueur(other);
        if (go != null) dedans.Remove(go);
    }

    void Ramasser()
    {
        ramassee = true;
        onRamassee?.Invoke();
        if (visuel != null) visuel.gameObject.SetActive(false);
        GetComponent<SceneTransition>().LoadTarget();
    }

    static GameObject Joueur(Collider other)
    {
        if (other.isTrigger) return null;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (go.layer == LayerMask.NameToLayer("Player")) return go;
        foreach (var t in PlayerTags) if (go.CompareTag(t)) return go;
        return null;
    }
}
