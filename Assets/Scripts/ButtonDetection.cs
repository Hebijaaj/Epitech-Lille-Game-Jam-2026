using UnityEngine;

public class ButtonDetection : MonoBehaviour
{
    [SerializeField] private CheckLava lava;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            lava.SetActive(false);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            lava.SetActive(true);
        }
    }
}