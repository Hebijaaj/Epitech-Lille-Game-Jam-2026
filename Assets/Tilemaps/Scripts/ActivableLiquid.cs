using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
[RequireComponent(typeof(LiquidZone))]
public class ActivableLiquid : MonoBehaviour
{
    public enum State { Cachee, Inoffensive, Active }

    [Tooltip("État au lancement du niveau.")]
    public State startState = State.Active;
    [Tooltip("État quand on appelle Deactivate()")]
    public State inactiveState = State.Cachee;
    [Tooltip("Opacité en mode Inoffensive.")]
    [Range(0f, 1f)] public float harmlessAlpha = 0.45f;
    [Tooltip("Durée du fondu (s).")]
    public float fadeDuration = 0.5f;
    [Tooltip("Une fois dans l'état activé, n'en sort plus.")]
    public bool stayActivated = false;

    public bool IsActive { get; private set; }

    Tilemap tilemap;
    LiquidZone zone;
    Coroutine fade;
    float alpha = 1f;
    readonly Dictionary<Tilemap, float> baseAlpha = new Dictionary<Tilemap, float>();

    IEnumerator Start()
    {
        tilemap = GetComponent<Tilemap>();
        zone = GetComponent<LiquidZone>();
        yield return null;
        Apply(startState, true);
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
        if (zone == null) zone = GetComponent<LiquidZone>();
        IsActive = s == State.Active;
        zone.deadly = IsActive;
        foreach (var c in GetComponentsInChildren<Collider>(true))
            c.enabled = s != State.Cachee;

        float target = s == State.Active ? 1f : s == State.Cachee ? 0f : harmlessAlpha;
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
        if (transform.parent != null)
            foreach (Transform sib in transform.parent)
                if (sib.name.StartsWith(name + "_Depth_") && sib.TryGetComponent(out Tilemap tm))
                    Tint(tm, a);
    }

    void Tint(Tilemap tm, float a)
    {
        if (!baseAlpha.TryGetValue(tm, out float b)) { b = tm.color.a; baseAlpha[tm] = b; }
        Color c = tm.color;
        c.a = b * a;
        tm.color = c;
    }
}
