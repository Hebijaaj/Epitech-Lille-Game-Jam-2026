using UnityEngine;

public class CheckLava : MonoBehaviour
{
    private bool isActive = true;

    public void SetActive(bool active)
    {
        isActive = active;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActive)
            return;

        if (other.CompareTag("Fire") ||
            other.gameObject.layer == LayerMask.NameToLayer("Ground"))
            return;

        Destroy(other.gameObject);
    }
}