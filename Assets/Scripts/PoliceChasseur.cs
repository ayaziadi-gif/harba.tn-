using UnityEngine;

// Contrebande Tunisie - voiture de police qui te POURSUIT PAR DERRIERE
// - Attend garee au bord de la route.
// - Quand tu la depasses, elle demarre avec la sirene et te suit.
// - Elle roule un peu MOINS VITE que toi : si tu gardes ta vitesse, tu la semes.
//   Si tu ralentis (montagne, oued, trou, accident), elle te rattrape !
// - Si elle reste collee a toi, une jauge d'arrestation monte (3 secondes).
//   Accelere pour t'enfuir : la jauge redescend. Jauge pleine = ARRESTATION.
// - Si tu as 50 m d'avance : "Police semee !" + points.
// Ajoute automatiquement par GenerateurRoutes : pas besoin de le placer a la main.
// Son apparence (police tunisienne) est construite par VoiturePoliceTunisie.
[RequireComponent(typeof(Rigidbody))]
public class PoliceChasseur : MonoBehaviour
{
    public CheminRoute chemin;
    public float s;                       // position le long de la route
    public float lateral;                 // decalage a gauche / a droite

    [Header("Conduite")]
    public float vitesseMax = 20f;        // m/s, vitesse maximum de la police
    public float vitesseMin = 4f;         // meme si tu es arrete, elle avance a cette vitesse
    [Range(0.5f, 1f)]
    public float rapportVitesse = 0.85f;  // 0.85 = elle roule a 85 % de ta vitesse
    public float acceleration = 4f;
    public float vitesseLaterale = 2f;    // vitesse pour changer de file (m/s)
    public float distanceSemee = 35f;     // avance a prendre pour la semer

    [Header("Niveau et barrage")]
    public int niveauMin = 1;             // cette voiture n'existe qu'a partir de ce niveau
    public bool seulementSiForce;         // voiture d'un barrage : poursuit seulement si on force le barrage
    public Collider corpsSolide;          // carrosserie solide quand elle est garee au barrage
    public bool endormi;                  // le policier dort ! Il se reveille si tu passes trop vite ou si tu klaxonnes
    public static System.Action<PoliceChasseur> QuandReveil;   // pour afficher "Hein ?!"

    // Reglages du niveau (donnes par GestionMissions)
    public static float RapportNiveau = 0.85f;     // part de ta vitesse
    public static float VitesseMaxNiveau = 20f;    // m/s

    [Header("Points quand tu la semes")]
    public int points = 100;

    [Header("Sirene")]
    public Light sirene;

    public static bool Arrestation { get; private set; }
    public static float FacteurJauge = 1f;          // < 1 = la jauge monte moins vite (atout du personnage)
    public static int PoursuitesEnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser()
    {
        RemettreAZero();
    }

    public static void RemettreAZero()
    {
        Arrestation = false;
        PoursuitesEnCours = 0;
        Jauge = 0f;
        contactCeTour = false;
        dernierTour = -1f;
    }

    // Jauge d'arrestation : 0 = libre, 1 = arrete
    public static float Jauge { get; private set; }
    const float TEMPS_ARRESTATION = 4.5f; // 4,5 secondes collee a toi = arrestation
    const float VITESSE_BAISSE = 0.6f;    // la jauge redescend quand tu t'enfuis
    const float TEMPS_DEMARRAGE = 2.5f;   // au demarrage, elle ne peut pas t'arreter tout de suite
    static bool contactCeTour;
    static float dernierTour = -1f;

    [Header("Contact")]
    public float distanceContact = 5.5f;  // a moins de 5,5 m, la jauge d'arrestation monte

    enum Etat { Attente, Poursuite, Semee }

    Etat etat = Etat.Attente;
    float vitesse;
    float chronoSirene;
    float debutPoursuite;
    float finSirene;
    bool aRegarde;      // la police garee a deja regarde la voiture du joueur
    bool rienVu;        // grace a la cachette, elle n'a rien remarque
    VoitureController joueur;
    Rigidbody rb;
    Rigidbody rbJoueur;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        joueur = FindAnyObjectByType<VoitureController>();
        if (joueur != null) rbJoueur = joueur.GetComponent<Rigidbody>();
        if (sirene != null) sirene.enabled = false;
        Placer(true);
        // Voiture de police tunisienne (Police ou Garde nationale, drapeau, ecritures en arabe)
        if (GetComponent<VoiturePoliceTunisie>() == null) gameObject.AddComponent<VoiturePoliceTunisie>();
    }

    // Demarrer la poursuite (barrage force, ou le joueur vient de passer)
    public void Declencher()
    {
        if (etat != Etat.Attente) return;
        etat = Etat.Poursuite;
        debutPoursuite = Time.time;
        vitesse = 0f;
        PoursuitesEnCours++;
        if (corpsSolide != null) corpsSolide.enabled = false;
        JournalPartie.Noter("poursuite", "LA POLICE ME SUIT !", "Sirene, gyrophares... yalla, a fond !", true, 1.0f);
    }

    void Placer(bool directement)
    {
        if (chemin == null) return;
        chemin.Evaluer(s, out Vector3 pos, out Vector3 tan);
        Vector3 droite = Vector3.Cross(Vector3.up, tan).normalized;
        Vector3 p = pos + droite * lateral;
        Quaternion r = Quaternion.LookRotation(tan, Vector3.up);   // dans le sens de la course

        if (directement) transform.SetPositionAndRotation(p, r);
        else
        {
            rb.MovePosition(p);
            rb.MoveRotation(r);
        }
    }

    void FixedUpdate()
    {
        if (joueur == null || chemin == null || !GestionMissions.EnJeu) return;
        float dt = Time.fixedDeltaTime;
        MettreAJourJauge(dt);

        bool fini = !joueur.enabled || joueur.EstRetournee || Arrestation;

        float sJ = chemin.Projeter(joueur.transform.position, out float latJ, out float distChemin);
        bool joueurSurMaVoie = distChemin < chemin.largeur;
        float avance = sJ - s;   // > 0 : le joueur est devant moi

        switch (etat)
        {
            case Etat.Attente:
                // Le joueur vient de me depasser : je demarre (sauf voiture de barrage)
                if (endormi)
                {
                    float kmh = rbJoueur != null ? rbJoueur.linearVelocity.magnitude * 3.6f : 0f;
                    bool proche = joueurSurMaVoie && Mathf.Abs(avance) < 20f;
                    bool klaxon = Time.time - AnimationsRoute.TempsKlaxon < 0.3f &&
                                  Vector3.Distance(AnimationsRoute.PositionKlaxon, transform.position) < 40f;
                    if (!fini && ((proche && kmh > 60f) || klaxon))
                    {
                        endormi = false;
                        QuandReveil?.Invoke(this);
                        Declencher();
                    }
                }
                else if (!seulementSiForce && !fini && joueurSurMaVoie && avance > 10f && avance < 25f)
                {
                    // Elle regarde une seule fois : avec une cachette, elle peut ne rien remarquer
                    if (!aRegarde)
                    {
                        aRegarde = true;
                        rienVu = Random.value < GarageVoiture.ChanceIgnoree();
                        if (rienVu)
                        {
                            PointPolice.AjouterBonus(50, "La police n'a rien vu !  +5 DT");
                            JournalPartie.Noter("rien_vu", "ILS N'ONT RIEN VU", "La cachette a marche, on passe comme des agriculteurs", true);
                        }
                    }
                    if (!rienVu) Declencher();
                }
                break;

            case Etat.Poursuite:
                if (fini)
                {
                    vitesse = Mathf.MoveTowards(vitesse, 0f, acceleration * 2f * dt);
                }
                else if (avance > distanceSemee)
                {
                    // Le joueur a assez d'avance : police semee !
                    etat = Etat.Semee;
                    PoursuitesEnCours = Mathf.Max(0, PoursuitesEnCours - 1);
                    PointPolice.Ajouter(points, "Police semee !  +" + Mathf.RoundToInt(points / 10f) + " DT");
                    JournalPartie.Noter("police_semee", "POLICE SEMEE !", "Ils ont mange ma poussiere", true);
                    finSirene = Time.time + 2f;
                }
                else if (avance < 3f)
                {
                    // La police est DEVANT toi (policier reveille ou barrage force avant de l'avoir depasse) :
                    // elle freine et se range sur le cote pour te laisser passer, puis elle te suit PAR DERRIERE.
                    vitesse = Mathf.MoveTowards(vitesse, 0f, acceleration * 3f * dt);
                    float bord = Mathf.Max(0f, chemin.largeur / 2f - 1.2f);
                    lateral = Mathf.MoveTowards(lateral, latJ >= lateral ? -bord : bord, vitesseLaterale * dt);
                }
                else
                {
                    // Toujours un peu moins vite que le joueur
                    float vJ = rbJoueur != null ? rbJoueur.linearVelocity.magnitude : 0f;
                    float vise = Mathf.Clamp(vJ * RapportNiveau, vitesseMin, Mathf.Min(vitesseMax, VitesseMaxNiveau));
                    vitesse = Mathf.MoveTowards(vitesse, vise, acceleration * dt);
                    if (joueurSurMaVoie)
                        lateral = Mathf.MoveTowards(lateral, latJ, vitesseLaterale * dt);
                }
                break;

            case Etat.Semee:
                vitesse = Mathf.MoveTowards(vitesse, 0f, acceleration * 1.5f * dt);
                break;
        }

        if (etat == Etat.Attente) return;

        s = Mathf.Min(chemin.Longueur, s + vitesse * dt);

        // Elle reste collee derriere toi (sans te traverser)
        if (etat == Etat.Poursuite && avance > 0f && s > sJ - 4.5f)
        {
            s = sJ - 4.5f;
            float vJ = rbJoueur != null ? rbJoueur.linearVelocity.magnitude : 0f;
            vitesse = Mathf.Min(vitesse, vJ);
        }

        // Contact : la jauge d'arrestation monte
        if (etat == Etat.Poursuite && !fini && Time.time - debutPoursuite > TEMPS_DEMARRAGE)
        {
            Vector3 d = joueur.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 2.5f && new Vector2(d.x, d.z).magnitude < distanceContact)
                contactCeTour = true;
        }
        float limite = Mathf.Max(0f, chemin.largeur / 2f - 1.2f);
        lateral = Mathf.Clamp(lateral, -limite, limite);
        Placer(false);
    }

    // Jauge d'arrestation commune a toutes les polices :
    // elle monte quand une police est collee au joueur, elle redescend quand il s'enfuit.
    static void MettreAJourJauge(float dt)
    {
        if (Time.fixedTime == dernierTour) return;   // une seule fois par pas de physique
        dernierTour = Time.fixedTime;

        if (contactCeTour) Jauge += dt / TEMPS_ARRESTATION * FacteurJauge;
        else Jauge -= dt * VITESSE_BAISSE;
        Jauge = Mathf.Clamp01(Jauge);
        contactCeTour = false;

        if (Jauge >= 1f) Arrestation = true;
    }

    void Update()
    {
        if (sirene == null) return;
        bool allumee = etat == Etat.Poursuite || Time.time < finSirene;
        sirene.enabled = allumee;
        SonsJeu.Sirene(transform, allumee);
        if (!allumee) return;
        chronoSirene += Time.deltaTime;
        sirene.color = ((int)(chronoSirene * 4f)) % 2 == 0 ? Color.red : new Color(0.2f, 0.4f, 1f);
    }
}
