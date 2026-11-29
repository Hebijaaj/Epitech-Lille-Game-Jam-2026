using UnityEngine;

public class ButtonDetection : MonoBehaviour
{
    [Header("Bridge")]
    [SerializeField] private GameObject bridge;

    [Header("Materials")]
    [SerializeField] private Material normalMaterial;
    [SerializeField] private Material pressedMaterial;

    private MeshRenderer buttonRenderer;

    private void Awake()
    {
        buttonRenderer = GetComponentInChildren<MeshRenderer>();
    }

    private void Start()
    {
        bridge.SetActive(false);
        buttonRenderer.material = normalMaterial;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            bridge.SetActive(true);
            buttonRenderer.material = pressedMaterial;
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            bridge.SetActive(false);
            buttonRenderer.material = normalMaterial;
        }
    }
}