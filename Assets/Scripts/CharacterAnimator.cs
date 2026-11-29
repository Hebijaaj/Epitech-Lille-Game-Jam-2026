using UnityEngine;

/// <summary>
/// Pilote un Animator 2D (Idle / Move / Sprint) à partir du déplacement du perso,
/// et retourne le sprite selon la direction.
/// À mettre sur l'objet qui porte le SpriteRenderer + Animator (souvent un enfant du joueur).
/// Paramètres attendus dans l'Animator : "Speed" (float) et "IsSprinting" (bool).
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterAnimator : MonoBehaviour
{
    [Header("Source du mouvement")]
    [Tooltip("Rigidbody (3D) du joueur. Vide = cherché dans les parents.")]
    [SerializeField] private Rigidbody body3D;

    [Tooltip("Rigidbody2D du joueur. Vide = cherché dans les parents.")]
    [SerializeField] private Rigidbody2D body2D;

    [Header("Seuils")]
    [Tooltip("En dessous de cette vitesse horizontale, le perso est considéré immobile.")]
    [SerializeField] private float moveThreshold = 0.1f;

    [Tooltip("Sprint automatique au-dessus de cette vitesse. 0 = désactivé (utiliser SetSprinting).")]
    [SerializeField] private float autoSprintSpeed = 0f;

    [Header("Orientation")]
    [Tooltip("Coché si le dessin regarde vers la droite (c'est le cas du fantôme).")]
    [SerializeField] private bool artFacesRight = true;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int SprintHash = Animator.StringToHash("IsSprinting");

    private Animator animator;
    private SpriteRenderer sprite;
    private Vector3 lastPosition;
    private bool sprintRequested;

    /// <summary>À appeler depuis le script de déplacement (ex : touche Shift).</summary>
    public void SetSprinting(bool value) => sprintRequested = value;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        if (body3D == null) body3D = GetComponentInParent<Rigidbody>();
        if (body2D == null) body2D = GetComponentInParent<Rigidbody2D>();
        lastPosition = transform.position;
    }

    private void Update()
    {
        float vx = HorizontalVelocity();
        float speed = Mathf.Abs(vx);
        bool moving = speed > moveThreshold;

        bool sprinting = moving && (sprintRequested || (autoSprintSpeed > 0f && speed >= autoSprintSpeed));

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(SprintHash, sprinting);

        if (moving)
            sprite.flipX = artFacesRight ? vx < 0f : vx > 0f;
    }

    private float HorizontalVelocity()
    {
        if (body3D != null) return body3D.linearVelocity.x;
        if (body2D != null) return body2D.linearVelocity.x;

        // Pas de Rigidbody : on déduit la vitesse du déplacement du transform.
        Vector3 pos = transform.position;
        float vx = Time.deltaTime > 0f ? (pos.x - lastPosition.x) / Time.deltaTime : 0f;
        lastPosition = pos;
        return vx;
    }
}
