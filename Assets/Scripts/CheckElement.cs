
using UnityEngine;

public class CheckElement : MonoBehaviour
{
    [Header("Authorized elements:")]
    [SerializeField] private string[] allowedTags;

    private void OnTriggerEnter(Collider other)
    {
        foreach (string allowedTag in allowedTags)
        {
            if (other.CompareTag(allowedTag))
                return;
        }

        Destroy(other.gameObject);
    }
}
