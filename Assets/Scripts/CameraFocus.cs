using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class CameraFocus : MonoBehaviour
{
    public enum Lancement { ZoneTouchee, ParBoutonOuScript }

    [Header("Cible")]
    [Tooltip("Point vers lequel la caméra se déplace.")]
    public Transform point;
    [Tooltip("Caméra à déplacer. Vide = Camera.main.")]
    public Camera cam;

    [Header("Lancement")]
    [Tooltip("ZoneTouchee : quand un joueur entre dans le collider (trigger) de cet objet. ParBoutonOuScript : appeler Lancer() (ex. onPressed d'un bouton).")]
    public Lancement lancement = Lancement.ZoneTouchee;
    [Tooltip("Ne se joue qu'une seule fois.")]
    public bool uneSeuleFois = true;

    [Header("Mouvement")]
    [Tooltip("Durée de l'aller vers le point (s).")]
    public float dureeAller = 1.2f;
    [Tooltip("Temps passé sur le point (s).")]
    public float dureeSurPlace = 1.5f;
    [Tooltip("Durée du retour vers les joueurs (s).")]
    public float dureeRetour = 1f;
    [Tooltip("Revient sur les joueurs après. Décoché = la caméra reste sur le point.")]
    public bool revenir = true;
    [Tooltip("Recul en plus (perspective : distance, orthographique : taille) pour voir plus large sur le point.")]
    public float zoomArriere = 0f;
    public AnimationCurve courbe = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Joueurs")]
    [Tooltip("Les joueurs ne peuvent pas bouger pendant le déplacement.")]
    public bool bloquerJoueurs = true;

    [Header("Événements")]
    public UnityEvent onArriveSurPoint;
    public UnityEvent onFini;

    static readonly string[] PlayerTags = { "Player", "Fire", "Water" };
    bool dejaJoue;
    bool enCours;

    void Awake()
    {
        var c = GetComponent<Collider>();
        if (c != null && lancement == Lancement.ZoneTouchee) c.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (lancement != Lancement.ZoneTouchee || other.isTrigger) return;
        GameObject go = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        bool isPlayer = go.layer == LayerMask.NameToLayer("Player");
        foreach (var t in PlayerTags) if (go.CompareTag(t)) isPlayer = true;
        if (isPlayer) Lancer();
    }

    public void Lancer()
    {
        if (enCours || (uneSeuleFois && dejaJoue) || point == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) { Debug.LogWarning("[CameraFocus] Aucune caméra trouvée."); return; }
        dejaJoue = true;
        StartCoroutine(Routine());
    }

    IEnumerator Routine()
    {
        enCours = true;
        var follow = cam.GetComponent<CameraMovement>();
        bool followActif = follow != null && follow.enabled;
        if (follow != null) follow.enabled = false;

        var players = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        var bloques = new System.Collections.Generic.List<PlayerMovement>();
        if (bloquerJoueurs)
            foreach (var p in players)
                if (p.enabled)
                {
                    p.enabled = false;
                    bloques.Add(p);
                    var rb = p.GetComponent<Rigidbody>();
                    if (rb != null) rb.linearVelocity = new Vector3(0f, Mathf.Min(0f, rb.linearVelocity.y), 0f);
                }

        Vector3 depart = cam.transform.position;
        float tailleDepart = cam.orthographic ? cam.orthographicSize : 0f;
        Vector3 offset = depart - CentreJoueurs(players, depart);
        Vector3 dir = cam.transform.forward;

        Vector3 Cible(Vector3 centre, float recul) => centre + offset - (cam.orthographic ? Vector3.zero : dir * recul);

        yield return Deplacer(depart, Cible(point.position, zoomArriere), tailleDepart, tailleDepart + zoomArriere, dureeAller);
        onArriveSurPoint?.Invoke();
        yield return new WaitForSeconds(dureeSurPlace);

        if (revenir)
        {
            Vector3 retour = Cible(CentreJoueurs(players, depart), 0f);
            yield return Deplacer(cam.transform.position, retour, cam.orthographic ? cam.orthographicSize : 0f, tailleDepart, dureeRetour);
        }

        foreach (var p in bloques) if (p != null) p.enabled = true;
        if (revenir && follow != null && followActif) follow.enabled = true;
        enCours = false;
        onFini?.Invoke();
    }

    IEnumerator Deplacer(Vector3 a, Vector3 b, float tailleA, float tailleB, float duree)
    {
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float k = courbe.Evaluate(Mathf.Clamp01(t / Mathf.Max(0.0001f, duree)));
            cam.transform.position = Vector3.LerpUnclamped(a, b, k);
            if (cam.orthographic) cam.orthographicSize = Mathf.LerpUnclamped(tailleA, tailleB, k);
            yield return null;
        }
        cam.transform.position = b;
        if (cam.orthographic) cam.orthographicSize = tailleB;
    }

    static Vector3 CentreJoueurs(PlayerMovement[] players, Vector3 parDefaut)
    {
        Vector3 somme = Vector3.zero;
        int n = 0;
        foreach (var p in players)
            if (p != null && p.gameObject.activeInHierarchy) { somme += p.transform.position; n++; }
        return n > 0 ? somme / n : parDefaut;
    }

    void OnDrawGizmos()
    {
        if (point == null) return;
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        Gizmos.DrawLine(transform.position, point.position);
        Gizmos.DrawWireSphere(point.position, 0.6f);
    }
}
