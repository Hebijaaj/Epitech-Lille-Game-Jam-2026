using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform[] targets;

    [Header("Follow")]
    [SerializeField] private float smoothTime = 0.25f;

    [Header("Zoom")]
    [SerializeField] private float maxZoomOut = 8f;
    [SerializeField] private float padding = 3f;

    private Camera cam;

    private Vector3 offsetDirection;
    private float baseDistance;
    private float baseOrthoSize;

    private Vector3 positionVelocity;
    private float orthoVelocity;

    private void Start()
    {
        cam = GetComponent<Camera>();

        if (!TryGetBounds(out Bounds bounds))
        {
            enabled = false;
            return;
        }

        Vector3 offset = transform.position - bounds.center;
        baseDistance = offset.magnitude;
        offsetDirection = offset.normalized;
        baseOrthoSize = cam.orthographic ? cam.orthographicSize : 0f;
    }

    private void LateUpdate()
    {
        if (!TryGetBounds(out Bounds bounds))
            return;

        float width = bounds.size.x + padding * 2f;
        float height = bounds.size.y + padding * 2f;

        if (cam.orthographic)
        {
            float neededSize = Mathf.Max(height * 0.5f, width * 0.5f / cam.aspect);
            float targetSize = Mathf.Clamp(neededSize, baseOrthoSize, baseOrthoSize + maxZoomOut);

            cam.orthographicSize = Mathf.SmoothDamp(
                cam.orthographicSize, targetSize, ref orthoVelocity, smoothTime);

            Vector3 desired = bounds.center + offsetDirection * baseDistance;
            transform.position = Vector3.SmoothDamp(
                transform.position, desired, ref positionVelocity, smoothTime);
        }
        else
        {
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * cam.aspect;

            float neededDistance = Mathf.Max(
                height * 0.5f / tanV,
                width * 0.5f / tanH);

            float distance = Mathf.Clamp(neededDistance, baseDistance, baseDistance + maxZoomOut);

            Vector3 desired = bounds.center + offsetDirection * distance;
            transform.position = Vector3.SmoothDamp(
                transform.position, desired, ref positionVelocity, smoothTime);
        }
    }

    private bool TryGetBounds(out Bounds bounds)
    {
        bounds = default;
        bool found = false;

        if (targets == null)
            return false;

        foreach (Transform t in targets)
        {
            if (t == null || !t.gameObject.activeInHierarchy)
                continue;

            if (!found)
            {
                bounds = new Bounds(t.position, Vector3.zero);
                found = true;
            }
            else
            {
                bounds.Encapsulate(t.position);
            }
        }

        return found;
    }
}