using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Crate : MonoBehaviour
{
    [Tooltip("En dessous de cette hauteur, la caisse revient à sa place.")]
    public float hauteurMin = -70f;
    Vector3 start;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        start = transform.position;
    }

    void FixedUpdate()
    {
        if (transform.position.y < hauteurMin) ResetCrate();
    }

    public void ResetCrate()
    {
        rb.linearVelocity = Vector3.zero;
        rb.position = start;
        transform.position = start;
    }
}
