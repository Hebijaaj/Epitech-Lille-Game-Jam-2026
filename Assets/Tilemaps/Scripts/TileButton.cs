using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
public class TileButton : MonoBehaviour
{
    public enum Mode { Verrou, Pression }
    public enum Activateur { TousLesJoueurs, Fire, Water }

    [Header("Comportement")]
    public Mode mode = Mode.Pression;
    [Tooltip("Qui peut appuyer : tous les joueurs, ou seulement le perso Feu / Eau (tags Fire / Water).")]
    public Activateur activateur = Activateur.TousLesJoueurs;
    [Tooltip("Les objets physiques (caisses, pierres…) peuvent aussi appuyer.")]
    public bool lesObjetsAppuient = false;

    [Header("Ce que le bouton pilote")]
    [Tooltip("Activate() à l'appui, Deactivate() au relâchement.")]
    public ActivablePlatforms[] cibles;
    [Tooltip("Appelé quand le bouton s'enfonce.")]
    public UnityEvent onPressed;
    [Tooltip("Appelé quand le bouton remonte (Pression : le joueur part ; Verrou : ResetButton()).")]
    public UnityEvent onReleased;
    [Tooltip("true à l'appui, false au relâchement (pratique pour ActivablePlatforms.SetActivated).")]
    public UnityEvent<bool> onStateChanged;

    [Header("Visuel")]
    public Transform cap;
    public SpriteRenderer glow;
    public float pressDepth = 0.06f;
    [Tooltip("Vitesse d'enfoncement (unités / s).")]
    public float pressSpeed = 0.6f;

    [HideInInspector] public Vector3Int cell;
    [HideInInspector] public ButtonTile sourceTile;

    public bool IsPressed { get; private set; }

    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };
    readonly HashSet<Collider> inside = new HashSet<Collider>();
    Vector3 capRest;
    float glowAlpha;

    void Awake()
    {
        if (cap != null) capRest = cap.localPosition;
        SetGlow(0f);
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!Accepts(other)) return;
        inside.Add(other);
        if (!IsPressed) Press();
    }

    void OnTriggerExit(Collider other)
    {
        if (!inside.Remove(other)) return;
        if (mode == Mode.Pression && inside.Count == 0) Release();
    }

    void FixedUpdate()
    {
        if (inside.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy) > 0
            && mode == Mode.Pression && inside.Count == 0 && IsPressed)
            Release();
    }

    void Update()
    {
        float target = IsPressed ? 1f : 0f;
        if (cap != null)
        {
            Vector3 goal = capRest + Vector3.down * (pressDepth * target);
            cap.localPosition = Vector3.MoveTowards(cap.localPosition, goal, pressSpeed * Time.deltaTime);
        }
        glowAlpha = Mathf.MoveTowards(glowAlpha, target, Time.deltaTime * 4f);
        SetGlow(glowAlpha);
    }

    bool Accepts(Collider other)
    {
        if (other.isTrigger) return false;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        bool isPlayer = go.layer == LayerMask.NameToLayer("Player");
        foreach (var t in PlayerTags) if (go.CompareTag(t)) isPlayer = true;
        if (!isPlayer) return lesObjetsAppuient && other.attachedRigidbody != null;
        switch (activateur)
        {
            case Activateur.Fire: return go.CompareTag("Fire");
            case Activateur.Water: return go.CompareTag("Water");
            default: return true;
        }
    }

    public void Press()
    {
        if (IsPressed) return;
        IsPressed = true;
        if (cibles != null) foreach (var c in cibles) if (c != null) c.Activate();
        onPressed?.Invoke();
        onStateChanged?.Invoke(true);
    }

    public void Release()
    {
        if (!IsPressed) return;
        IsPressed = false;
        if (cibles != null) foreach (var c in cibles) if (c != null) c.Deactivate();
        onReleased?.Invoke();
        onStateChanged?.Invoke(false);
    }

    public void ResetButton()
    {
        Release();
        if (inside.Count > 0) Press();
    }

    void SetGlow(float a)
    {
        if (glow == null) return;
        Color c = glow.color;
        c.a = a;
        glow.color = c;
    }

    void OnDrawGizmosSelected()
    {
        if (cibles == null) return;
        Gizmos.color = mode == Mode.Verrou ? new Color(1f, 0.77f, 0.38f) : new Color(0.47f, 0.86f, 1f);
        foreach (var c in cibles)
            if (c != null)
            {
                var r = c.GetComponent<Renderer>();
                Gizmos.DrawLine(transform.position, r != null ? r.bounds.center : c.transform.position);
            }
    }
}
