using UnityEngine;
using UnityEngine.InputSystem;

public class MenuParallax : MonoBehaviour
{
    [Tooltip("Déplacement max du calque le plus proche, en % de sa largeur.")]
    [Range(0f, 5f)] public float maxOffset = 1.2f;
    public float smooth = 3f;
    [Tooltip("Mouvement automatique léger, même sans souris.")]
    [Range(0f, 1f)] public float idleAmplitude = 0.15f;
    Transform[] layers;
    Vector3[] basePos;
    float[] width;
    Vector2 current;

    void Awake()
    {
        int n = transform.childCount;
        layers = new Transform[n]; basePos = new Vector3[n]; width = new float[n];
        for (int i = 0; i < n; i++)
        {
            layers[i] = transform.GetChild(i);
            basePos[i] = layers[i].localPosition;
            var sr = layers[i].GetComponent<SpriteRenderer>();
            width[i] = sr != null && sr.sprite != null ? sr.sprite.bounds.size.x * layers[i].localScale.x : 1f;
        }
    }

    void Update()
    {
        Vector2 target = Vector2.zero;
        if (Mouse.current != null && Screen.width > 0)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            target = Vector2.ClampMagnitude(new Vector2(m.x / Screen.width - 0.5f, m.y / Screen.height - 0.5f) * 2f, 1f);
        }
        float t = Time.unscaledTime;
        target += new Vector2(Mathf.Sin(t * 0.21f), Mathf.Sin(t * 0.17f + 1f)) * idleAmplitude;
        current = Vector2.Lerp(current, target, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        for (int i = 0; i < layers.Length; i++)
        {
            float k = layers.Length > 1 ? (float)i / (layers.Length - 1) : 1f; // 0 = loin, 1 = proche
            float amount = width[i] * maxOffset * 0.01f * k;
            layers[i].localPosition = basePos[i] + new Vector3(-current.x, -current.y * 0.5f, 0f) * amount;
        }
    }
}
