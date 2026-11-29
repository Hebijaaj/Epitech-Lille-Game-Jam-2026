using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour
{
    [Header("Scène cible (pour LoadTarget)")]
    [Tooltip("Nom exact de la scène")]
    [SerializeField] private string targetScene = "Game";

    [Header("Fondu")]
    [SerializeField] private Color fadeColor = Color.black;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.5f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.5f;
    [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Audio (Optionnel)")]
    [SerializeField] private AudioClip transitionSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    private static bool isTransitioning;

    public void LoadTarget() => LoadScene(targetScene);

    public void LoadScene(string sceneName)
    {
        if (isTransitioning || string.IsNullOrEmpty(sceneName)) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[SceneTransition] La scène \"{sceneName}\" n'est pas dans Build Profiles / Build Settings");
            return;
        }
        Fader.Create(fadeColor).Run(sceneName, fadeOutDuration, fadeInDuration, curve, transitionSound, soundVolume);
    }

    public void ReloadCurrent() => LoadScene(SceneManager.GetActiveScene().name);

    private class Fader : MonoBehaviour
    {
        private CanvasGroup group;

        public static Fader Create(Color color)
        {
            var go = new GameObject("[SceneTransition Fader]");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            go.AddComponent<GraphicRaycaster>();
            var fader = go.AddComponent<Fader>();
            fader.group = go.AddComponent<CanvasGroup>();
            fader.group.alpha = 0f;
            fader.group.blocksRaycasts = true;
            var img = new GameObject("Fade").AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            img.color = color;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return fader;
        }

        public void Run(string scene, float outDur, float inDur, AnimationCurve curve, AudioClip clip, float volume)
            => StartCoroutine(Routine(scene, outDur, inDur, curve, clip, volume));

        private IEnumerator Routine(string scene, float outDur, float inDur, AnimationCurve curve, AudioClip clip, float volume)
        {
            isTransitioning = true;

            if (clip != null)
            {
                var audio = gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;
                audio.PlayOneShot(clip, volume);
            }

            yield return Fade(0f, 1f, outDur, curve);
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return Fade(1f, 0f, inDur, curve);

            // Attend la fin du son s'il est plus long que le fondu avant de détruire le Fader
            var activeAudio = GetComponent<AudioSource>();
            if (activeAudio != null)
            {
                while (activeAudio.isPlaying) yield return null;
            }

            isTransitioning = false;
            Destroy(gameObject);
        }

        private IEnumerator Fade(float from, float to, float duration, AnimationCurve curve)
        {
            if (duration <= 0f) { group.alpha = to; yield break; }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
            {
                group.alpha = Mathf.LerpUnclamped(from, to, curve.Evaluate(t));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
