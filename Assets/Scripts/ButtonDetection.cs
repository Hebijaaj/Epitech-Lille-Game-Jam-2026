using UnityEngine;
using UnityEngine.Events;

public class ButtonDetection : MonoBehaviour
{
    [SerializeField] private CheckLava lava;

    [Tooltip("Appelé quand un joueur appuie sur le bouton (ex. Plateformes_Activables > Activate).")]
    public UnityEvent onPressed;
    [Tooltip("Appelé quand le joueur quitte le bouton (ex. Plateformes_Activables > Deactivate).")]
    public UnityEvent onReleased;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            if (lava != null) lava.SetActive(false);
            onPressed?.Invoke();
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            if (lava != null) lava.SetActive(true);
            onReleased?.Invoke();
        }
    }
}
