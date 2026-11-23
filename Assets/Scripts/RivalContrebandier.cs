using UnityEngine;

// Contrebande Tunisie - contrebandier concurrent qui fait la course contre le joueur
// - Suit sa voie (zigzags, montagne, oued...) et ralentit dans les passages difficiles
// - Evite la voiture du joueur au lieu de la percuter
// - Le premier arrive au depot de la mission gagne
// Ajoute automatiquement par GenerateurRoutes. La mission le place au bon depot.
[RequireComponent(typeof(Rigidbody))]
public class RivalContrebandier : MonoBehaviour
{
    public CheminRoute chemin;
    public string nom = "Rival";
    public float vitesseBase = 18f;      // m/s sur route droite
    public float s;
    public float lateral;
    public float sFin = -1f;             // entree du depot a atteindre (-1 = fin de la route)

    public static int Arrives { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Arrives = 0; }
    public static void RemettreAZero() { Arrives = 0; }

    public bool Fini { get; private set; }

    float vitesse;
    float bruit;
    VoitureController joueur;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        bruit = Random.Range(0f, 100f);
    }

    void Start()
    {
        joueur = FindAnyObjectByType<VoitureController>();
        Placer(true);
    }

    // Appele par la mission : depart a sDebut, arrivee a sCible
    public void Demarrer(float sDebut, float sCible)
    {
        s = sDebut;
        sFin = sCible;
        vitesse = 0f;
        Fini = false;
        Placer(true);
    }

    float Arrivee => sFin > 0f ? sFin : (chemin != null ? chemin.Longueur : 0f);

    void FixedUpdate()
    {
        if (chemin == null || !GestionMissions.EnJeu) return;   // on attend le depart de la mission
        float dt = Time.fixedDeltaTime;
        float L = chemin.Longueur;
        float limite = Mathf.Max(0f, chemin.largeur / 2f - 1.2f);

        // Vitesse voulue : plus lent dans les zigzags, la montagne, l'oued
        float facteur = s < L ? chemin.Facteur(s) : 1f;
        float vise = vitesseBase * facteur * (0.9f + 0.2f * Mathf.PerlinNoise(bruit, Time.time * 0.1f));
        if (s >= Arrivee + 10f || s >= L) vise = 0f;   // gare dans le depot

        // Eviter le joueur
        if (joueur != null && s < L)
        {
            float sJ = chemin.Projeter(joueur.transform.position, out float latJ, out float dist);
            if (dist < chemin.largeur)
            {
                float ds = sJ - s;
                if (ds > -3f && ds < 10f && Mathf.Abs(latJ - lateral) < 2.4f)
                {
                    float cote = latJ >= 0f ? -limite : limite;
                    lateral = Mathf.MoveTowards(lateral, cote, 3f * dt);
                    if (ds > 0f && ds < 6f)
                        vise = Mathf.Min(vise, joueur.VitesseKmh / 3.6f * 0.9f);
                }
            }
        }

        vitesse = Mathf.MoveTowards(vitesse, vise, 6f * dt);
        s = Mathf.Min(L, s + vitesse * dt);
        lateral = Mathf.Clamp(lateral, -limite, limite);

        if (!Fini && s >= Arrivee)
        {
            Fini = true;
            Arrives++;
        }

        Placer(false);
    }

    void Placer(bool directement)
    {
        if (chemin == null) return;
        chemin.Evaluer(s, out Vector3 pos, out Vector3 tan);
        Vector3 droite = Vector3.Cross(Vector3.up, tan).normalized;
        Vector3 p = pos + droite * lateral;
        Quaternion r = Quaternion.LookRotation(tan, Vector3.up);

        if (directement || rb == null) transform.SetPositionAndRotation(p, r);
        else
        {
            rb.MovePosition(p);
            rb.MoveRotation(r);
        }
    }
}
