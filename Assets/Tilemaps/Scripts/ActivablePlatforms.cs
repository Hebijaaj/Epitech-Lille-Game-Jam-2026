using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public class ActivablePlatforms : MonoBehaviour
{
    public enum State { Cachee, AfficheeSansCollision, Active }
    public enum CollisionMode { Plateforme, Sol }

    [Tooltip("Plateforme : fine, traversable par en dessous (comme le calque Plateformes).\nSol : boîtes pleines sur toute la case (comme le calque Sol).")]
    public CollisionMode collisionMode = CollisionMode.Plateforme;

    [Tooltip("État au lancement du niveau.")]
    public State startState = State.AfficheeSansCollision;
    [Tooltip("État quand on appelle Deactivate() (ex. quand on relâche le bouton).")]
    public State inactiveState = State.AfficheeSansCollision;
    [Tooltip("Opacité en mode « affichée sans collision ».")]
    [Range(0f, 1f)] public float ghostAlpha = 0.35f;
    [Tooltip("Durée du fondu d'apparition / disparition (s).")]
    public float fadeDuration = 0.35f;
    [Tooltip("Une fois activée, elle le reste même si on appelle Deactivate().")]
    public bool stayActivated = false;

    public bool IsActive { get; private set; }

    Tilemap tilemap;
    Coroutine fade;
    float alpha = 1f;
    readonly Dictionary<Tilemap, float> baseAlpha = new Dictionary<Tilemap, float>();

    void Awake() => ApplyCollisionMode(true);

    void OnValidate() => ApplyCollisionMode(false);

    void ApplyCollisionMode(bool rebuild)
    {
        var col = GetComponent<TilemapCollider3D>();
        if (col == null) return;
        bool plat = collisionMode == CollisionMode.Plateforme;
        col.oneWay = plat;
        col.heightFraction = plat ? 0.42f : 1f;
        if (rebuild && Application.isPlaying) col.Build();
    }

    IEnumerator Start()
    {
        tilemap = GetComponent<Tilemap>();
        yield return null;
        Apply(startState, instant: true);
    }

    public void Activate() => Apply(State.Active, false);

    public void Deactivate()
    {
        if (stayActivated && IsActive) return;
        Apply(inactiveState, false);
    }

    public void Toggle()
    {
        if (IsActive) Deactivate(); else Activate();
    }

    public void SetActivated(bool on)
    {
        if (on) Activate(); else Deactivate();
    }

    void Apply(State s, bool instant)
    {
        if (tilemap == null) tilemap = GetComponent<Tilemap>();
        IsActive = s == State.Active;
        foreach (var c in GetComponentsInChildren<Collider>(true))
            c.enabled = IsActive;
        float target = s == State.Active ? 1f : s == State.Cachee ? 0f : ghostAlpha;
        if (fade != null) StopCoroutine(fade);
        if (instant || fadeDuration <= 0f || !isActiveAndEnabled) SetAlpha(target);
        else fade = StartCoroutine(Fade(target));
    }

    IEnumerator Fade(float target)
    {
        float from = alpha, t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeDuration;
            SetAlpha(Mathf.Lerp(from, target, t));
            yield return null;
        }
        SetAlpha(target);
        fade = null;
    }

    void SetAlpha(float a)
    {
        alpha = a;
        Tint(tilemap, a);
        TintChildren(a);
        if (transform.parent != null)
            foreach (Transform sib in transform.parent)
                if (sib.name.StartsWith(name + "_Depth_") && sib.TryGetComponent(out Tilemap tm))
                    Tint(tm, a);
    }
    readonly Dictionary<SpriteRenderer, float> spriteAlpha = new Dictionary<SpriteRenderer, float>();

    void TintChildren(float a)
    {
        var glows = new HashSet<SpriteRenderer>();
        foreach (var b in GetComponentsInChildren<TileButton>(true))
            if (b.glow != null) glows.Add(b.glow);

        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.enabled = a > 0.001f;
            if (glows.Contains(sr)) continue;
            if (!spriteAlpha.TryGetValue(sr, out float b)) { b = sr.color.a; spriteAlpha[sr] = b; }
            Color c = sr.color;
            c.a = b * a;
            sr.color = c;
        }
    }

    void Tint(Tilemap tm, float a)
    {
        if (!baseAlpha.TryGetValue(tm, out float b)) { b = tm.color.a; baseAlpha[tm] = b; }
        Color c = tm.color;
        c.a = b * a;
        tm.color = c;
    }
}
