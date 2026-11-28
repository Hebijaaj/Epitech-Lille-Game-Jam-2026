using UnityEngine;

public class QuitButton : MonoBehaviour
{
    [Tooltip("Cache ce GameObject")]
    [SerializeField] private bool hideOnWebGL = true;

    private void Awake()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (hideOnWebGL) gameObject.SetActive(false);
#endif
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
