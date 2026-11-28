using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Move the camera between screen menu

public class CameraMover : MonoBehaviour
{
    [Header("Réglages")]
    [Tooltip("Caméra à déplacer; Vide = la caméra sur laquelle est le script, sinon Camera.main")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Point de vue de départ (optionnel) / Starting Point of the camera")]
    [SerializeField] private Transform startPoint;

    [Tooltip("Durée du déplacement")]
    [SerializeField, Min(0.01f)] private float duration = 1f;

    [Tooltip("Lissage")]
    [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [SerializeField] private bool useUnscaledTime = true;

    [Tooltip("Ignore les clics pendant un déplacement")]
    [SerializeField] private bool blockWhileMoving = false;

    [Header("Événements")]
    public UnityEvent onMoveStart;
    public UnityEvent onMoveEnd;

    private readonly Stack<Transform> history = new Stack<Transform>();
    private Transform current;
    private Coroutine routine;

    public bool IsMoving => routine != null;

    private void Awake()
    {
        if (cameraTransform == null)
        {
            var cam = GetComponent<Camera>() != null ? GetComponent<Camera>() : Camera.main;
            cameraTransform = cam != null ? cam.transform : transform;
        }
        if (startPoint != null)
        {
            cameraTransform.SetPositionAndRotation(startPoint.position, startPoint.rotation);
            current = startPoint;
        }
    }

    public void MoveTo(Transform target)
    {
        if (target == null || (blockWhileMoving && IsMoving)) return;
        if (current != null && current != target) history.Push(current);
        Go(target);
    }

/*
    // Doesn't work, I don't know why
    public void Back()
    {
        if ((blockWhileMoving && IsMoving) || history.Count == 0) return;
        Go(history.Pop());
    }
*/

    // Téléporte sans animation
    public void SnapTo(Transform target)
    {
        if (target == null) return;
        if (routine != null) StopCoroutine(routine);
        routine = null;
        cameraTransform.SetPositionAndRotation(target.position, target.rotation);
        current = target;
    }

    // Change the timer inside Unity Inspector
    public void SetDuration(float seconds) => duration = Mathf.Max(0.01f, seconds);

    private void Go(Transform target)
    {
        if (routine != null) StopCoroutine(routine);
        current = target;
        routine = StartCoroutine(MoveRoutine(target));
    }

    private IEnumerator MoveRoutine(Transform target)
    {
        onMoveStart?.Invoke();
        Vector3 fromPos = cameraTransform.position;
        Quaternion fromRot = cameraTransform.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t += (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) / duration;
            float k = curve.Evaluate(Mathf.Clamp01(t));
            cameraTransform.SetPositionAndRotation(
                Vector3.LerpUnclamped(fromPos, target.position, k),
                Quaternion.SlerpUnclamped(fromRot, target.rotation, k));
            yield return null;
        }
        cameraTransform.SetPositionAndRotation(target.position, target.rotation);
        routine = null;
        onMoveEnd?.Invoke();
    }
}
