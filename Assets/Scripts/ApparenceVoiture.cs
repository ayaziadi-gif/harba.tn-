using UnityEngine;

// Contrebande Tunisie - apparence de la voiture du joueur
// Pick-up SIMPLE CABINE blanc a benne longue, comme ceux qu'on voit partout en Tunisie :
// - capot, grande calandre a barres chromees, phares en amande, antibrouillards
// - elargisseurs d'ailes noirs, marchepieds, retroviseurs, poignees chromees
// - simple cabine 2 portes, tableau de bord avec 2 compteurs a aiguilles, autoradio, levier de vitesses
// - benne longue avec revetement noir, ridelle de protection derriere la cabine, feu stop haut
// - benne avec ridelles et hayon, feux arriere verticaux, plaques noires
// - CHAUFFEUR (homme) : chemise a manches longues + PULL SANS MANCHE, chechia,
//   lunettes de soleil, barbe, les deux mains sur le volant
// - CHAUFFEUSE (femme) : JEAN + VESTE + FOULARD (choisie dans le menu)
// - le volant et la tete du chauffeur tournent quand tu tournes
// - la benne se remplit de jerricans d'essence (20 L) selon la charge (Charge Kg),
//   tenus par des cordes, et sur le siege passager : la voiture est PLEINE
// A mettre sur l'objet "Voiture" (Add Component -> Apparence Voiture).
// Clic droit sur le titre du composant -> "Construire l'apparence" pour la voir tout de suite.
[RequireComponent(typeof(VoitureController))]
public class ApparenceVoiture : MonoBehaviour
{
    [Header("Voiture")]
    public Color couleurCarrosserie = new Color(0.95f, 0.95f, 0.94f);   // blanc
    public string numeroPlaque = "214 TU 2998";   // le 1er et le dernier nombre vont sur la plaque, "تونس" au milieu

    [Header("Chauffeur")]
    public Color couleurPeau = new Color(0.72f, 0.52f, 0.38f);
    public Color couleurChemise = new Color(0.78f, 0.84f, 0.92f);        // chemise bleu clair
    public Color couleurPull = new Color(0.35f, 0.30f, 0.26f);           // pull sans manche marron-gris
    public Color couleurPantalon = new Color(0.20f, 0.20f, 0.26f);

    [Header("Chauffeuse")]
    public Color couleurJean = new Color(0.22f, 0.33f, 0.55f);           // jean bleu
    public Color couleurVeste = new Color(0.36f, 0.25f, 0.18f);          // veste marron
    public Color couleurHaut = new Color(0.90f, 0.88f, 0.82f);           // haut clair sous la veste
    public Color couleurFoulard = new Color(0.55f, 0.13f, 0.30f);        // foulard bordeaux

    // Choix du menu : homme ou femme (garde dans les sauvegardes)
    public static bool Femme
    {
        get { return PlayerPrefs.GetInt("joueur_femme", 0) == 1; }
        set { PlayerPrefs.SetInt("joueur_femme", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    const string NOM = "Apparence";

    VoitureController voiture;
    Transform pivotVolant;
    Transform pivotTete;
    Transform benne;
    Transform aiguilleVitesse, aiguilleTours;
    int bidonsAffiches = -1;
    Material matBidonJaune, matBidonBleu, matBidonBlanc, matBidonVert, matBouchon, matCorde;

    void Start()
    {
        voiture = GetComponent<VoitureController>();
        if (transform.Find(NOM) == null) Construire();
        Retrouver();
    }

    // ------------------------------------------------------------------ Pour l'introduction

    public Transform Plaque(bool arriere)
    {
        Transform a = transform.Find(NOM);
        if (a == null) return null;
        foreach (Transform t in a)
            if (t.name == "Plaque" && (t.localPosition.z < 0f) == arriere) return t;
        return null;
    }

    // Remettre les plaques (au debut de l'intro : Zgaw va les enlever devant toi)
    public void RemettrePlaques()
    {
        foreach (bool arriere in new[] { true, false })
        {
            Transform p = Plaque(arriere);
            if (p == null) continue;
            p.gameObject.SetActive(true);
            ImagePlaque(p);
        }
    }

    public void EnleverPlaques()
    {
        Transform p1 = Plaque(true), p2 = Plaque(false);
        if (p1 != null) p1.gameObject.SetActive(false);
        if (p2 != null) p2.gameObject.SetActive(false);
    }

    // Voiture sans lumiere : phares, antibrouillards, feux et clignotants eteints
    public void EteindreFeux()
    {
        Transform a = transform.Find(NOM);
        if (a == null) return;
        Material verreEteint = Mat(new Color(0.55f, 0.55f, 0.52f));
        Material rougeEteint = Mat(new Color(0.30f, 0.05f, 0.05f));
        Material orangeEteint = Mat(new Color(0.45f, 0.28f, 0.08f));
        foreach (Renderer r in a.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "Phare" || r.name == "Antibrouillard") r.sharedMaterial = verreEteint;
            else if (r.name == "Feu arriere" || r.name == "Feu stop haut") r.sharedMaterial = rougeEteint;
            else if (r.name == "Feu recul") r.sharedMaterial = verreEteint;
            else if (r.name == "Clignotant") r.sharedMaterial = orangeEteint;
        }
        foreach (Light l in a.GetComponentsInChildren<Light>(true))
            if (l.name == "Lumiere phare") l.enabled = false;
    }

    // Reconstruit seulement le chauffeur (homme ou femme selon le menu)
    public void ChangerChauffeur()
    {
        Transform a = transform.Find(NOM);
        if (a == null) { Construire(); return; }
        Transform ancien = a.Find("Chauffeur");
        if (ancien != null)
        {
            ancien.name = "Ancien chauffeur";
            ancien.gameObject.SetActive(false);
            Detruire(ancien.gameObject);
        }
        ConstruireChauffeur(a, Mat(new Color(0.08f, 0.08f, 0.08f)));
        Retrouver();
    }

    // Le chauffeur construit correspond-il au choix du menu ?
    public void VerifierChauffeur()
    {
        // le chauffeur porte une "marque" avec le nom du personnage choisi (Heros.cs)
        Transform c = transform.Find(NOM + "/Chauffeur");
        if (c == null || c.Find(ModeleHeros.NomMarque(Heros.Choisi)) == null) ChangerChauffeur();
    }

    public void MontrerChauffeur(bool visible)
    {
        Transform c = transform.Find(NOM + "/Chauffeur");
        if (c != null) c.gameObject.SetActive(visible);
    }

    // Un jerrican a part (porte par l'homme pendant l'introduction)
    public Transform CreerBidon(Transform parent, Vector3 posLocale, int index)
    {
        Retrouver();
        return Bidon(parent, posLocale, 0f, index);
    }

    public Transform Benne
    {
        get { Retrouver(); return benne; }
    }

    Transform autocollantsSur;

    void Retrouver()
    {
        Transform a = transform.Find(NOM);
        if (a == null) return;
        if (Application.isPlaying && autocollantsSur != a)
        {
            autocollantsSur = a;   // les phrases en derja devant et derriere
            try { AutocollantsVoiture.Poser(a); } catch (System.Exception e) { Debug.LogException(e); }
        }
        pivotVolant = a.Find("Pivot volant");
        pivotTete = a.Find("Chauffeur/Pivot tete");
        benne = a.Find("Chargement");
        if (matBidonJaune == null) matBidonJaune = Mat(new Color(0.93f, 0.72f, 0.10f));
        if (matBidonBleu == null) matBidonBleu = Mat(new Color(0.12f, 0.33f, 0.70f));
        if (matBidonBlanc == null) matBidonBlanc = Mat(new Color(0.90f, 0.90f, 0.86f));
        if (matBidonVert == null) matBidonVert = Mat(new Color(0.20f, 0.45f, 0.22f));
        if (matBouchon == null) matBouchon = Mat(new Color(0.08f, 0.08f, 0.08f));
        if (matCorde == null) matCorde = Mat(new Color(0.70f, 0.55f, 0.30f));
        // Bidons en plastique : un peu satines. Corde : mate.
        Surface(matBidonJaune, 0.38f, 0f); Surface(matBidonBleu, 0.38f, 0f); Surface(matBidonBlanc, 0.35f, 0f);
        Surface(matBidonVert, 0.38f, 0f); Surface(matBouchon, 0.25f, 0f); Surface(matCorde, 0.05f, 0f);
    }

    void Update()
    {
        if (voiture == null) return;

        // Volant et tete du chauffeur suivent la direction
        float braquage = voiture.roueAvantGauche != null ? voiture.roueAvantGauche.steerAngle : 0f;
        if (pivotVolant != null) pivotVolant.localRotation = Quaternion.Euler(-60f, 0f, 0f) * Quaternion.Euler(0f, braquage * 4f, 0f);
        if (pivotTete != null) pivotTete.localRotation = Quaternion.Euler(0f, braquage * 0.8f, 0f);

        // Aiguilles des compteurs
        if (aiguilleVitesse == null) aiguilleVitesse = transform.Find(NOM + "/Pivot aiguille vitesse");
        if (aiguilleTours == null) aiguilleTours = transform.Find(NOM + "/Pivot aiguille tours");
        float kmh = voiture.VitesseKmh;
        if (aiguilleVitesse != null) aiguilleVitesse.localRotation = Quaternion.Euler(0f, 0f, 120f - Mathf.Clamp(kmh, 0f, 180f) / 180f * 240f);
        if (aiguilleTours != null)
        {
            float tours = SonsJeu.MoteurAllume ? 0.15f + Mathf.Repeat(kmh / 35f, 1f) * 0.6f : 0f;
            aiguilleTours.localRotation = Quaternion.Euler(0f, 0f, 120f - tours * 240f);
        }

        // Bidons dans la benne selon la charge
        int n = NombreBidons();
        if (n != bidonsAffiches) RemplirBenne(n);
    }

    // Construction AUTOMATIQUE a chaque chargement de la scene
    // (au lancement du jeu ET quand on recommence apres une mission ratee).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Enregistrer()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneChargee;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
    }

    static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Preparer();
    }

    // Au lancement du Play (marche aussi avec "Fast Enter Play Mode")
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AuLancement()
    {
        Preparer();
    }

    // Ajoute le script a la voiture du joueur si besoin et construit le pick-up
    public static ApparenceVoiture Preparer()
    {
        VoitureController v = Object.FindAnyObjectByType<VoitureController>();
        if (v == null)
        {
            Debug.LogWarning("ApparenceVoiture : aucune voiture avec Voiture Controller trouvee.");
            return null;
        }
        ApparenceVoiture app = v.GetComponent<ApparenceVoiture>();
        if (app == null) app = v.gameObject.AddComponent<ApparenceVoiture>();
        if (v.transform.Find(NOM) == null) app.Construire();
        else app.VerifierChauffeur();
        return app;
    }

#if UNITY_EDITOR
    // Menu en haut de Unity : Contrebande > Construire le pick-up et le chauffeur
    // Trouve la voiture du joueur, ajoute ce script si besoin et construit tout.
    [UnityEditor.MenuItem("Contrebande/Construire le pick-up et le chauffeur")]
    static void MenuConstruire()
    {
        VoitureController v = Object.FindAnyObjectByType<VoitureController>();
        if (v == null)
        {
            UnityEditor.EditorUtility.DisplayDialog("Contrebande",
                "Je ne trouve pas la voiture (objet avec le script Voiture Controller).", "OK");
            return;
        }
        ApparenceVoiture app = v.GetComponent<ApparenceVoiture>();
        if (app == null) app = UnityEditor.Undo.AddComponent<ApparenceVoiture>(v.gameObject);
        app.Construire();
        UnityEditor.Selection.activeGameObject = v.gameObject;
        UnityEditor.SceneView.lastActiveSceneView?.FrameSelected();
    }
#endif

    [ContextMenu("Construire l'apparence")]
    public void Construire()
    {
        voiture = GetComponent<VoitureController>();
        Transform ancien = transform.Find(NOM);
        if (ancien != null) Detruire(ancien.gameObject);

        Transform a = new GameObject(NOM).transform;
        a.SetParent(transform, false);

        Material blanc = Mat(couleurCarrosserie);
        Material noirMat = Mat(new Color(0.08f, 0.08f, 0.08f));
        Material plastique = Mat(new Color(0.14f, 0.14f, 0.15f));
        Material chrome = Mat(new Color(0.80f, 0.81f, 0.84f));
        Material grisFonce = Mat(new Color(0.25f, 0.25f, 0.27f));
        Material interieur = Mat(new Color(0.16f, 0.15f, 0.15f));
        Material tissu = Mat(new Color(0.28f, 0.27f, 0.26f));
        Material verre = Verre(new Color(0.32f, 0.40f, 0.45f, 0.38f));   // vitre teintee, reflete le ciel

        // Phase 5 : vraies surfaces (apparence seulement, rien ne change dans la conduite)
        Surface(blanc, 0.62f, 0f);       // peinture de carrosserie satinee
        Surface(noirMat, 0.12f, 0f);     // pneus, caoutchouc
        Surface(plastique, 0.22f, 0f);   // pare-chocs, retros, plastiques
        Surface(chrome, 0.75f, 0.5f);    // metal clair (pas 100 % metal : sinon il prend la couleur bleue du ciel)
        Surface(grisFonce, 0.35f, 0.3f); // jantes, metal peint
        Surface(interieur, 0.18f, 0f);
        Surface(tissu, 0.05f, 0f);
        Material phare = Lumineux(new Color(1f, 0.97f, 0.85f), 2.5f);
        Material clignotant = Lumineux(new Color(1f, 0.55f, 0.05f), 1.2f);
        Material feu = Lumineux(new Color(0.9f, 0.05f, 0.05f), 1.5f);

        // ================================================================ Carrosserie

        // Bas de caisse (les roues depassent sur les cotes, comme un vrai 4x4)
        Piece(a, "Caisse", new Vector3(0f, 0.8f, 0f), new Vector3(1.66f, 0.42f, 4.5f), blanc);
        Piece(a, "Bas de caisse noir", new Vector3(0f, 0.6f, 0f), new Vector3(1.62f, 0.06f, 4.4f), plastique);

        // Capot legerement incline vers l'avant
        Piece(a, "Capot", new Vector3(0f, 1.07f, 1.72f), new Vector3(1.64f, 0.14f, 1.12f), blanc)
            .localRotation = Quaternion.Euler(5f, 0f, 0f);
        Piece(a, "Bossage capot", new Vector3(0f, 1.14f, 1.62f), new Vector3(0.8f, 0.05f, 0.75f), blanc)
            .localRotation = Quaternion.Euler(5f, 0f, 0f);

        // Face avant : calandre, phares, pare-chocs
        Piece(a, "Calandre", new Vector3(0f, 0.9f, 2.255f), new Vector3(1.05f, 0.3f, 0.04f), grisFonce);
        for (int i = 0; i < 3; i++)
            Piece(a, "Barre chrome", new Vector3(0f, 0.81f + i * 0.09f, 2.28f), new Vector3(1.0f, 0.025f, 0.02f), chrome);
        Piece(a, "Contour calandre", new Vector3(0f, 1.06f, 2.27f), new Vector3(1.1f, 0.03f, 0.03f), chrome);
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(a, "Phare", new Vector3(c * 0.68f, 0.98f, 2.235f), new Vector3(0.34f, 0.12f, 0.05f), phare)
                .localRotation = Quaternion.Euler(0f, c * -12f, c * 8f);
            Piece(a, "Clignotant", new Vector3(c * 0.8f, 0.92f, 2.22f), new Vector3(0.08f, 0.05f, 0.05f), clignotant);
            Piece(a, "Antibrouillard", new Vector3(c * 0.62f, 0.6f, 2.39f), new Vector3(0.14f, 0.07f, 0.02f), phare);

            // Vrai faisceau de phare (s'eteint avec EteindreFeux)
            GameObject lp = new GameObject("Lumiere phare");
            lp.transform.SetParent(a, false);
            lp.transform.localPosition = new Vector3(c * 0.68f, 0.98f, 2.3f);
            lp.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            Light spot = lp.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 28f;
            spot.spotAngle = 55f;
            spot.intensity = 6f;
            spot.color = new Color(1f, 0.95f, 0.8f);
        }
        Piece(a, "Pare-chocs avant", new Vector3(0f, 0.64f, 2.3f), new Vector3(1.76f, 0.22f, 0.18f), chrome);
        Piece(a, "Bouclier noir", new Vector3(0f, 0.5f, 2.32f), new Vector3(1.3f, 0.08f, 0.22f), plastique);

        // Elargisseurs d'ailes noirs au-dessus des roues
        float[] zRoues = { 1.3f, -1.3f };
        foreach (float zr in zRoues)
            for (int c = -1; c <= 1; c += 2)
            {
                Piece(a, "Aile dessus", new Vector3(c * 0.89f, 0.84f, zr), new Vector3(0.14f, 0.07f, 0.62f), plastique);
                Piece(a, "Aile avant", new Vector3(c * 0.89f, 0.72f, zr + 0.4f), new Vector3(0.14f, 0.07f, 0.32f), plastique)
                    .localRotation = Quaternion.Euler(-50f, 0f, 0f);
                Piece(a, "Aile arriere", new Vector3(c * 0.89f, 0.72f, zr - 0.4f), new Vector3(0.14f, 0.07f, 0.32f), plastique)
                    .localRotation = Quaternion.Euler(50f, 0f, 0f);
            }

        // Marchepieds
        for (int c = -1; c <= 1; c += 2)
            Piece(a, "Marchepied", new Vector3(c * 0.9f, 0.55f, 0.55f), new Vector3(0.18f, 0.04f, 0.95f), plastique);

        // ================================================================ Simple cabine (comme le pick-up tunisien)

        const float yCeinture = 1.15f;   // ligne des vitres
        const float zAvant = 1.15f;      // bas du pare-brise
        const float zHautPB = 0.72f;     // haut du pare-brise
        const float zArriere = -0.02f;   // arriere de la cabine (une seule rangee de sieges)
        const float yToit = 2.02f;

        Piece(a, "Ceinture cabine", new Vector3(0f, 1.075f, (zAvant + zArriere) / 2f),
              new Vector3(1.66f, 0.15f, zAvant - zArriere), blanc);
        Piece(a, "Toit", new Vector3(0f, yToit, (zHautPB + zArriere) / 2f + 0.02f),
              new Vector3(1.58f, 0.07f, zHautPB - zArriere + 0.06f), blanc);
        Piece(a, "Antenne", new Vector3(0.7f, yToit + 0.25f, 0.6f), new Vector3(0.015f, 0.5f, 0.015f), noirMat);

        // Pare-brise incline
        Plaque3D(a, "Pare-brise", new Vector3(0f, yCeinture, zAvant), new Vector3(0f, yToit - 0.03f, zHautPB), 1.52f, 0.02f, verre);

        for (int c = -1; c <= 1; c += 2)
        {
            float x = c * 0.8f;
            Membre(a, "Montant A", new Vector3(x, yCeinture, zAvant), new Vector3(x * 0.97f, yToit, zHautPB), 0.07f, blanc);
            Piece(a, "Montant B", new Vector3(x, (yCeinture + yToit) / 2f, zArriere + 0.06f), new Vector3(0.07f, yToit - yCeinture, 0.14f), blanc);

            // Une grande porte par cote
            Piece(a, "Vitre avant", new Vector3(c * 0.805f, 1.56f, 0.38f), new Vector3(0.02f, 0.76f, 0.66f), verre);
            Piece(a, "Joint porte avant", new Vector3(c * 0.832f, 0.86f, 1.12f), new Vector3(0.01f, 0.56f, 0.02f), noirMat);
            Piece(a, "Joint porte arriere", new Vector3(c * 0.832f, 0.86f, 0.0f), new Vector3(0.01f, 0.56f, 0.02f), noirMat);
            Piece(a, "Poignee avant", new Vector3(c * 0.84f, 1.02f, 0.14f), new Vector3(0.02f, 0.035f, 0.14f), plastique);
            Piece(a, "Baguette", new Vector3(c * 0.835f, 0.72f, 0.55f), new Vector3(0.01f, 0.05f, 1.1f), plastique);

            // Retroviseurs noirs
            Piece(a, "Bras retro", new Vector3(c * 0.9f, 1.22f, 1.0f), new Vector3(0.14f, 0.04f, 0.05f), plastique);
            Piece(a, "Retroviseur", new Vector3(c * 1.0f, 1.28f, 0.98f), new Vector3(0.07f, 0.19f, 0.25f), plastique);
            Piece(a, "Miroir", new Vector3(c * 1.0f, 1.28f, 0.85f), new Vector3(0.05f, 0.15f, 0.01f), chrome);
        }

        // Lunette arriere (vitre transparente) et paroi de cabine
        Piece(a, "Lunette arriere", new Vector3(0f, 1.6f, zArriere), new Vector3(1.4f, 0.62f, 0.02f), verre);
        Piece(a, "Cadre lunette", new Vector3(0f, 1.94f, zArriere), new Vector3(1.5f, 0.07f, 0.05f), blanc);
        Piece(a, "Cadre lunette", new Vector3(0f, 1.27f, zArriere), new Vector3(1.5f, 0.06f, 0.05f), blanc);

        // ================================================================ Interieur (tableau de bord facon pick-up)

        Material grisInt = Mat(new Color(0.30f, 0.30f, 0.31f));
        Material cadranMat = Mat(new Color(0.85f, 0.86f, 0.88f));
        Material ecran = Lumineux(new Color(0.2f, 0.55f, 1f), 1.2f);
        Material rougeBouton = Lumineux(new Color(0.9f, 0.1f, 0.1f), 0.6f);
        Material aiguilleMat = Lumineux(new Color(1f, 0.3f, 0.05f), 1.5f);

        // Planche de bord : partie haute et partie basse
        Piece(a, "Tableau de bord", new Vector3(0f, 1.2f, 1.0f), new Vector3(1.54f, 0.16f, 0.36f), grisInt);
        Piece(a, "Bas tableau", new Vector3(0f, 1.0f, 0.97f), new Vector3(1.54f, 0.24f, 0.2f), interieur);
        Piece(a, "Haut tableau", new Vector3(0f, 1.285f, 1.06f), new Vector3(1.5f, 0.03f, 0.3f), interieur)
            .localRotation = Quaternion.Euler(-8f, 0f, 0f);

        // Bloc compteurs : visiere + 2 cadrans ronds (compte-tours et vitesse) avec aiguilles
        Piece(a, "Visiere compteurs", new Vector3(-0.42f, 1.34f, 0.84f), new Vector3(0.46f, 0.04f, 0.1f), interieur);
        Piece(a, "Fond compteurs", new Vector3(-0.42f, 1.24f, 0.81f), new Vector3(0.44f, 0.17f, 0.02f), noirMat);
        for (int k = 0; k < 2; k++)
        {
            float xc = -0.42f + (k == 0 ? -0.1f : 0.1f);
            Transform cad = Piece(a, k == 0 ? "Compte-tours" : "Compteur vitesse", new Vector3(xc, 1.24f, 0.8f),
                                  new Vector3(0.14f, 0.005f, 0.14f), cadranMat, PrimitiveType.Cylinder);
            cad.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Transform piv = new GameObject(k == 0 ? "Pivot aiguille tours" : "Pivot aiguille vitesse").transform;
            piv.SetParent(a, false);
            piv.localPosition = new Vector3(xc, 1.24f, 0.795f);
            piv.localRotation = Quaternion.Euler(0f, 0f, 120f);
            Piece(piv, "Aiguille", new Vector3(0f, 0.03f, 0f), new Vector3(0.006f, 0.06f, 0.003f), aiguilleMat);
        }

        // Console centrale : aerateurs, autoradio a ecran bleu, 3 molettes de clim, warning
        Piece(a, "Console centrale", new Vector3(0f, 1.08f, 0.8f), new Vector3(0.3f, 0.36f, 0.06f), grisInt);
        for (int k = 0; k < 3; k++)
            Piece(a, "Aerateur", new Vector3(-0.07f + k * 0.07f, 1.23f, 0.765f), new Vector3(0.05f, 0.06f, 0.01f), noirMat);
        Piece(a, "Warning", new Vector3(0f, 1.18f, 0.765f), new Vector3(0.035f, 0.02f, 0.01f), rougeBouton);
        Piece(a, "Autoradio", new Vector3(0f, 1.12f, 0.765f), new Vector3(0.2f, 0.06f, 0.012f), noirMat);
        Piece(a, "Ecran radio", new Vector3(0f, 1.125f, 0.758f), new Vector3(0.09f, 0.025f, 0.004f), ecran);
        for (int k = -1; k <= 1; k++)
            Piece(a, "Molette clim", new Vector3(k * 0.08f, 1.0f, 0.762f), new Vector3(0.045f, 0.01f, 0.045f), noirMat, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(-90f, 0f, 0f);
        for (int c = -1; c <= 1; c += 2)
            for (int k = 0; k < 4; k++)
                Piece(a, "Lame aerateur", new Vector3(c * 0.7f, 1.2f + k * 0.022f, 0.81f), new Vector3(0.1f, 0.006f, 0.02f), noirMat);
        Piece(a, "Boite a gants", new Vector3(0.42f, 1.08f, 0.865f), new Vector3(0.4f, 0.005f, 0.01f), noirMat);

        // Levier de vitesses manuel avec soufflet, entre les sieges
        Piece(a, "Tunnel", new Vector3(0f, 0.86f, 0.62f), new Vector3(0.22f, 0.12f, 0.5f), interieur);
        Piece(a, "Soufflet", new Vector3(0f, 0.95f, 0.72f), new Vector3(0.09f, 0.06f, 0.09f), noirMat, PrimitiveType.Cylinder);
        Piece(a, "Levier", new Vector3(0f, 1.06f, 0.71f), new Vector3(0.02f, 0.11f, 0.02f), noirMat, PrimitiveType.Cylinder)
            .localRotation = Quaternion.Euler(-10f, 0f, 0f);
        Piece(a, "Pommeau", new Vector3(0f, 1.17f, 0.69f), new Vector3(0.055f, 0.055f, 0.055f), noirMat, PrimitiveType.Sphere);

        // 2 sieges (pas de banquette : simple cabine)
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(a, "Siege", new Vector3(c * 0.42f, 1.0f, 0.38f), new Vector3(0.5f, 0.14f, 0.5f), tissu);
            Piece(a, "Dossier", new Vector3(c * 0.42f, 1.35f, 0.1f), new Vector3(0.5f, 0.6f, 0.1f), tissu)
                .localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Piece(a, "Appui-tete", new Vector3(c * 0.42f, 1.75f, 0.06f), new Vector3(0.26f, 0.18f, 0.1f), tissu);
            Piece(a, "Panneau porte", new Vector3(c * 0.79f, 1.0f, 0.55f), new Vector3(0.03f, 0.3f, 1.0f), grisInt);
            Piece(a, "Accoudoir", new Vector3(c * 0.76f, 1.12f, 0.45f), new Vector3(0.06f, 0.04f, 0.4f), interieur);
        }
        Piece(a, "Tapis", new Vector3(0f, 0.8f, 0.6f), new Vector3(1.5f, 0.02f, 0.8f), noirMat);

        // ================================================================ Benne longue

        const float zDebutBenne = -0.12f, zFinBenne = -2.24f;
        float lBenne = zDebutBenne - zFinBenne;
        float zcBenne = (zDebutBenne + zFinBenne) / 2f;
        Piece(a, "Fond benne", new Vector3(0f, 1.03f, zcBenne), new Vector3(1.52f, 0.04f, lBenne), plastique);
        for (int k = 0; k < 9; k++)   // nervures du revetement de benne
            Piece(a, "Nervure", new Vector3(-0.6f + k * 0.15f, 1.055f, zcBenne), new Vector3(0.04f, 0.015f, lBenne - 0.1f), noirMat);
        Piece(a, "Paroi avant benne", new Vector3(0f, 1.18f, zDebutBenne), new Vector3(1.6f, 0.34f, 0.05f), blanc);
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(a, "Ridelle", new Vector3(c * 0.8f, 1.17f, zcBenne), new Vector3(0.06f, 0.34f, lBenne), blanc);
            Piece(a, "Rebord ridelle", new Vector3(c * 0.8f, 1.35f, zcBenne), new Vector3(0.1f, 0.03f, lBenne + 0.02f), plastique);
            Piece(a, "Doublure", new Vector3(c * 0.765f, 1.17f, zcBenne), new Vector3(0.01f, 0.3f, lBenne - 0.04f), plastique);
            // Passage de roue dans la benne
            Piece(a, "Passage de roue", new Vector3(c * 0.66f, 1.1f, -1.3f), new Vector3(0.22f, 0.14f, 0.7f), plastique);
            // Feux arriere verticaux : rouge / blanc (recul) / rouge
            Piece(a, "Feu arriere", new Vector3(c * 0.75f, 1.24f, -2.265f), new Vector3(0.15f, 0.14f, 0.04f), feu);
            Piece(a, "Feu recul", new Vector3(c * 0.75f, 1.12f, -2.265f), new Vector3(0.15f, 0.09f, 0.04f), phare);
            Piece(a, "Feu arriere", new Vector3(c * 0.75f, 0.98f, -2.265f), new Vector3(0.15f, 0.18f, 0.04f), feu);
            Piece(a, "Bavette", new Vector3(c * 0.89f, 0.5f, -1.75f), new Vector3(0.14f, 0.2f, 0.02f), plastique);
        }
        // Hayon haut couleur carrosserie, poignee noire au centre
        Piece(a, "Hayon", new Vector3(0f, 1.1f, -2.25f), new Vector3(1.36f, 0.5f, 0.05f), blanc);
        Piece(a, "Rebord hayon", new Vector3(0f, 1.35f, -2.25f), new Vector3(1.36f, 0.03f, 0.07f), plastique);
        Piece(a, "Poignee hayon", new Vector3(0f, 1.22f, -2.28f), new Vector3(0.18f, 0.05f, 0.02f), plastique);
        Piece(a, "Bas hayon", new Vector3(0f, 0.87f, -2.28f), new Vector3(1.36f, 0.02f, 0.01f), noirMat);

        // Pare-chocs arriere noir avec marchepied
        Piece(a, "Pare-chocs arriere", new Vector3(0f, 0.66f, -2.33f), new Vector3(1.76f, 0.2f, 0.2f), plastique);
        Piece(a, "Marche arriere", new Vector3(0f, 0.77f, -2.4f), new Vector3(1.2f, 0.03f, 0.14f), noirMat);
        Piece(a, "Attelage", new Vector3(0f, 0.55f, -2.43f), new Vector3(0.12f, 0.08f, 0.12f), noirMat);

        // Ridelle de protection derriere la cabine (barres) + feu stop haut
        for (int c = -1; c <= 1; c += 2)
            Piece(a, "Montant ridelle", new Vector3(c * 0.72f, 1.62f, zDebutBenne - 0.06f), new Vector3(0.05f, 0.56f, 0.05f), noirMat);
        for (int k = 0; k < 3; k++)
            Piece(a, "Barre ridelle", new Vector3(0f, 1.5f + k * 0.2f, zDebutBenne - 0.06f), new Vector3(1.44f, 0.035f, 0.035f), noirMat);
        for (int k = -1; k <= 1; k += 2)
            Piece(a, "Barre verticale", new Vector3(k * 0.22f, 1.62f, zDebutBenne - 0.06f), new Vector3(0.03f, 0.42f, 0.03f), noirMat);
        Piece(a, "Feu stop haut", new Vector3(0f, 1.96f, zArriere - 0.03f), new Vector3(0.3f, 0.05f, 0.03f), feu);

        Transform chargement = new GameObject("Chargement").transform;
        chargement.SetParent(a, false);

        // Plaques d'immatriculation noires
        Plaque(a, new Vector3(0f, 0.64f, -2.44f), 180f);
        Plaque(a, new Vector3(0f, 0.64f, 2.395f), 0f);

        // ================================================================ Volant 3 branches

        Transform pv = new GameObject("Pivot volant").transform;
        pv.SetParent(a, false);
        pv.localPosition = new Vector3(-0.42f, 1.36f, 0.78f);
        pv.localRotation = Quaternion.Euler(-60f, 0f, 0f);
        for (int k = 0; k < 18; k++)   // jante du volant en 18 morceaux
        {
            float t = k / 18f * Mathf.PI * 2f;
            Piece(pv, "Volant", new Vector3(Mathf.Cos(t) * 0.18f, 0f, Mathf.Sin(t) * 0.18f), new Vector3(0.035f, 0.03f, 0.068f), noirMat)
                .localRotation = Quaternion.Euler(0f, -t * Mathf.Rad2Deg, 0f);
        }
        Piece(pv, "Coussin volant", new Vector3(0f, 0.02f, -0.02f), new Vector3(0.13f, 0.04f, 0.12f), noirMat, PrimitiveType.Sphere);
        Piece(pv, "Branche", new Vector3(0f, 0f, -0.04f), new Vector3(0.34f, 0.025f, 0.05f), grisFonce);
        Piece(pv, "Branche basse", new Vector3(0f, 0f, -0.11f), new Vector3(0.05f, 0.025f, 0.15f), grisFonce);
        Piece(a, "Colonne", new Vector3(-0.42f, 1.26f, 0.9f), new Vector3(0.06f, 0.06f, 0.26f), noirMat)
            .localRotation = Quaternion.Euler(-30f, 0f, 0f);
        Piece(a, "Commodo", new Vector3(-0.58f, 1.3f, 0.86f), new Vector3(0.12f, 0.02f, 0.02f), noirMat);

        // ================================================================ Chauffeur

        ConstruireChauffeur(a, noirMat);

        // ================================================================ Roues

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("Visuel_")) continue;
            Transform ancienneJante = t.Find("Jante");
            if (ancienneJante != null) Detruire(ancienneJante.gameObject);
            Transform ancienMoyeu = t.Find("Moyeu");
            if (ancienMoyeu != null) Detruire(ancienMoyeu.gameObject);
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = noirMat;

            Piece(t, "Jante", Vector3.zero, new Vector3(0.44f, 0.13f, 0.44f), chrome, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
            Piece(t, "Moyeu", Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), grisFonce, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // On cache l'ancien cube (sa collision reste active)
        Transform cube = transform.Find("Carrosserie");
        if (cube != null)
        {
            Renderer r = cube.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }

        Retrouver();
        bidonsAffiches = -1;
        if (voiture != null) RemplirBenne(NombreBidons());
        Debug.Log("Pick-up et chauffeur construits sur " + name + ".");

#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    // Chauffeur : chemise manches longues + pull sans manche
    void ConstruireChauffeur(Transform a, Material noir)
    {
        // Le personnage choisi dans la galerie (ModeleHeros.cs). S'il y a un probleme : l'ancien chauffeur.
        try
        {
            ModeleHeros.ConstruireAssis(a, Heros.Choisi);
            return;
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            Transform rate = a.Find("Chauffeur");
            if (rate != null) { rate.name = "Chauffeur rate"; rate.gameObject.SetActive(false); Detruire(rate.gameObject); }
        }
        if (Femme) { ConstruireChauffeuse(a, noir); return; }
        Material peau = Mat(couleurPeau);
        Material chemise = Mat(couleurChemise);
        Material pull = Mat(couleurPull);
        Material pullFonce = Mat(couleurPull * 0.7f);
        Material pantalon = Mat(couleurPantalon);
        Material chechia = Mat(new Color(0.75f, 0.08f, 0.08f));
        Material cheveux = Mat(new Color(0.10f, 0.07f, 0.05f));
        Material lunettes = Mat(new Color(0.02f, 0.02f, 0.02f));

        Transform ch = new GameObject("Chauffeur").transform;
        ch.SetParent(a, false);
        ch.localPosition = new Vector3(-0.42f, 0f, 0f);

        // Jambes
        Piece(ch, "Bassin", new Vector3(0f, 1.12f, 0.4f), new Vector3(0.4f, 0.2f, 0.36f), pantalon);
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(ch, "Cuisse", new Vector3(c * 0.1f, 1.12f, 0.62f), new Vector3(0.15f, 0.15f, 0.46f), pantalon);
            Piece(ch, "Jambe", new Vector3(c * 0.1f, 0.9f, 0.84f), new Vector3(0.13f, 0.42f, 0.13f), pantalon);
            Piece(ch, "Chaussure", new Vector3(c * 0.1f, 0.71f, 0.91f), new Vector3(0.12f, 0.08f, 0.24f), noir);
        }

        // Torse : chemise dessous, pull sans manche par-dessus
        Piece(ch, "Torse chemise", new Vector3(0f, 1.43f, 0.24f), new Vector3(0.4f, 0.46f, 0.22f), chemise);
        Piece(ch, "Pull sans manche", new Vector3(0f, 1.4f, 0.24f), new Vector3(0.43f, 0.42f, 0.25f), pull);
        Piece(ch, "Bas cotele", new Vector3(0f, 1.21f, 0.24f), new Vector3(0.44f, 0.05f, 0.26f), pullFonce);
        // Encolure en V : on voit la chemise
        Piece(ch, "Col V", new Vector3(0f, 1.58f, 0.368f), new Vector3(0.13f, 0.13f, 0.01f), chemise)
            .localRotation = Quaternion.Euler(0f, 0f, 45f);
        Piece(ch, "Bord V gauche", new Vector3(-0.045f, 1.565f, 0.372f), new Vector3(0.025f, 0.12f, 0.01f), pullFonce)
            .localRotation = Quaternion.Euler(0f, 0f, -28f);
        Piece(ch, "Bord V droit", new Vector3(0.045f, 1.565f, 0.372f), new Vector3(0.025f, 0.12f, 0.01f), pullFonce)
            .localRotation = Quaternion.Euler(0f, 0f, 28f);
        Piece(ch, "Col chemise", new Vector3(0f, 1.65f, 0.25f), new Vector3(0.16f, 0.05f, 0.16f), chemise);
        // Emmanchures du pull (bord cotele autour des bras)
        for (int c = -1; c <= 1; c += 2)
            Piece(ch, "Emmanchure", new Vector3(c * 0.2f, 1.52f, 0.24f), new Vector3(0.04f, 0.16f, 0.2f), pullFonce);

        // Bras : manches de chemise jusqu'aux poignets, mains sur le volant
        for (int c = -1; c <= 1; c += 2)
        {
            Vector3 epaule = new Vector3(c * 0.24f, 1.58f, 0.24f);
            Vector3 coude = new Vector3(c * 0.27f, 1.35f, 0.47f);
            Vector3 poignet = new Vector3(c * 0.17f, 1.4f, 0.69f);
            Vector3 main = new Vector3(c * 0.16f, 1.4f, 0.73f);
            Piece(ch, "Epaule", epaule, new Vector3(0.13f, 0.13f, 0.13f), chemise, PrimitiveType.Sphere);
            Membre(ch, "Bras", epaule, coude, 0.11f, chemise);
            Membre(ch, "Avant-bras", coude, poignet, 0.095f, chemise);
            Piece(ch, "Main", main, new Vector3(0.09f, 0.09f, 0.09f), peau, PrimitiveType.Sphere);
        }

        // Tete
        Transform pt = new GameObject("Pivot tete").transform;
        pt.SetParent(ch, false);
        pt.localPosition = new Vector3(0f, 1.66f, 0.24f);
        Piece(pt, "Cou", Vector3.zero, new Vector3(0.1f, 0.05f, 0.1f), peau, PrimitiveType.Cylinder);
        Piece(pt, "Tete", new Vector3(0f, 0.12f, 0f), new Vector3(0.23f, 0.26f, 0.23f), peau, PrimitiveType.Sphere);
        Piece(pt, "Cheveux", new Vector3(0f, 0.16f, -0.03f), new Vector3(0.24f, 0.19f, 0.22f), cheveux, PrimitiveType.Sphere);
        Piece(pt, "Chechia", new Vector3(0f, 0.25f, -0.01f), new Vector3(0.21f, 0.05f, 0.21f), chechia, PrimitiveType.Cylinder);
        Piece(pt, "Pompon", new Vector3(0f, 0.305f, -0.01f), new Vector3(0.04f, 0.025f, 0.04f), lunettes, PrimitiveType.Sphere);
        Piece(pt, "Lunettes", new Vector3(0f, 0.14f, 0.113f), new Vector3(0.19f, 0.05f, 0.02f), lunettes);
        Piece(pt, "Nez", new Vector3(0f, 0.1f, 0.12f), new Vector3(0.035f, 0.05f, 0.04f), peau);
        Piece(pt, "Moustache", new Vector3(0f, 0.06f, 0.115f), new Vector3(0.11f, 0.022f, 0.02f), cheveux);
        Piece(pt, "Barbe", new Vector3(0f, 0.02f, 0.065f), new Vector3(0.19f, 0.08f, 0.13f), cheveux, PrimitiveType.Sphere);
        for (int c = -1; c <= 1; c += 2)
            Piece(pt, "Oreille", new Vector3(c * 0.115f, 0.12f, 0f), new Vector3(0.03f, 0.07f, 0.05f), peau);
    }

    // Chauffeuse : jean + veste (manches longues) + foulard
    void ConstruireChauffeuse(Transform a, Material noir)
    {
        Material peau = Mat(couleurPeau);
        Material jean = Mat(couleurJean);
        Material jeanFonce = Mat(couleurJean * 0.75f);
        Material veste = Mat(couleurVeste);
        Material vesteFonce = Mat(couleurVeste * 0.7f);
        Material haut = Mat(couleurHaut);
        Material foulard = Mat(couleurFoulard);
        Material foulardFonce = Mat(couleurFoulard * 0.75f);
        Material lunettes = Mat(new Color(0.02f, 0.02f, 0.02f));

        Transform ch = new GameObject("Chauffeur").transform;
        ch.SetParent(a, false);
        ch.localPosition = new Vector3(-0.42f, 0f, 0f);

        // Jambes en jean
        Piece(ch, "Bassin", new Vector3(0f, 1.12f, 0.4f), new Vector3(0.38f, 0.2f, 0.34f), jean);
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(ch, "Cuisse", new Vector3(c * 0.1f, 1.12f, 0.62f), new Vector3(0.14f, 0.14f, 0.46f), jean);
            Piece(ch, "Couture", new Vector3(c * 0.17f, 1.12f, 0.62f), new Vector3(0.005f, 0.13f, 0.44f), jeanFonce);
            Piece(ch, "Jambe", new Vector3(c * 0.1f, 0.9f, 0.84f), new Vector3(0.12f, 0.42f, 0.12f), jean);
            Piece(ch, "Chaussure", new Vector3(c * 0.1f, 0.71f, 0.91f), new Vector3(0.11f, 0.08f, 0.23f), noir);
        }

        // Haut clair et veste ouverte par-dessus
        Piece(ch, "Haut", new Vector3(0f, 1.43f, 0.24f), new Vector3(0.36f, 0.46f, 0.21f), haut);
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(ch, "Pan veste", new Vector3(c * 0.12f, 1.4f, 0.245f), new Vector3(0.17f, 0.5f, 0.24f), veste);
            Piece(ch, "Revers", new Vector3(c * 0.07f, 1.52f, 0.37f), new Vector3(0.05f, 0.2f, 0.01f), vesteFonce)
                .localRotation = Quaternion.Euler(0f, 0f, c * -15f);
            Piece(ch, "Poche", new Vector3(c * 0.13f, 1.26f, 0.37f), new Vector3(0.1f, 0.012f, 0.01f), vesteFonce);
        }
        Piece(ch, "Bas veste", new Vector3(0f, 1.17f, 0.24f), new Vector3(0.4f, 0.04f, 0.25f), vesteFonce);

        // Bras : manches de veste, mains sur le volant
        for (int c = -1; c <= 1; c += 2)
        {
            Vector3 epaule = new Vector3(c * 0.22f, 1.58f, 0.24f);
            Vector3 coude = new Vector3(c * 0.26f, 1.35f, 0.47f);
            Vector3 poignet = new Vector3(c * 0.17f, 1.4f, 0.69f);
            Vector3 main = new Vector3(c * 0.16f, 1.4f, 0.73f);
            Piece(ch, "Epaule", epaule, new Vector3(0.13f, 0.13f, 0.13f), veste, PrimitiveType.Sphere);
            Membre(ch, "Bras", epaule, coude, 0.11f, veste);
            Membre(ch, "Avant-bras", coude, poignet, 0.095f, veste);
            Piece(ch, "Poignet", poignet, new Vector3(0.1f, 0.1f, 0.03f), vesteFonce);
            Piece(ch, "Main", main, new Vector3(0.085f, 0.085f, 0.085f), peau, PrimitiveType.Sphere);
        }

        // Tete avec foulard (cheveux caches), qui tombe sur les epaules
        Transform pt = new GameObject("Pivot tete").transform;
        pt.SetParent(ch, false);
        pt.localPosition = new Vector3(0f, 1.66f, 0.24f);
        Piece(pt, "Cou", Vector3.zero, new Vector3(0.09f, 0.05f, 0.09f), foulard, PrimitiveType.Cylinder);
        Piece(pt, "Tete", new Vector3(0f, 0.12f, 0.01f), new Vector3(0.21f, 0.25f, 0.21f), peau, PrimitiveType.Sphere);
        Piece(pt, "Foulard", new Vector3(0f, 0.15f, -0.025f), new Vector3(0.25f, 0.29f, 0.24f), foulard, PrimitiveType.Sphere);
        Piece(pt, "Tour du visage", new Vector3(0f, 0.12f, 0.06f), new Vector3(0.235f, 0.27f, 0.12f), foulard, PrimitiveType.Sphere);
        Piece(pt, "Pan foulard", new Vector3(0f, -0.04f, -0.02f), new Vector3(0.3f, 0.1f, 0.22f), foulardFonce, PrimitiveType.Sphere);
        Piece(pt, "Bout foulard", new Vector3(0.09f, -0.1f, 0.08f), new Vector3(0.07f, 0.16f, 0.03f), foulard)
            .localRotation = Quaternion.Euler(0f, 0f, 12f);
        // Visage (devant le foulard)
        Piece(pt, "Visage", new Vector3(0f, 0.11f, 0.075f), new Vector3(0.15f, 0.19f, 0.08f), peau, PrimitiveType.Sphere);
        Piece(pt, "Lunettes", new Vector3(0f, 0.14f, 0.115f), new Vector3(0.17f, 0.045f, 0.02f), lunettes);
        Piece(pt, "Nez", new Vector3(0f, 0.1f, 0.12f), new Vector3(0.03f, 0.045f, 0.035f), peau);
        Piece(pt, "Bouche", new Vector3(0f, 0.055f, 0.112f), new Vector3(0.05f, 0.012f, 0.01f), Mat(new Color(0.55f, 0.22f, 0.22f)));
    }

    // Voiture PLEINE : 58 bidons pour 1000 kg (1 bidon = environ 17 kg)
    public const int BIDONS_MAX = 58;
    int NombreBidons()
    {
        return voiture == null ? 0 : Mathf.Clamp(Mathf.RoundToInt(voiture.chargeKg / 17f), 0, BIDONS_MAX);
    }

    // Ordre de remplissage : benne (1er etage, 35), siege passager (2),
    // puis 2e etage de la benne (21). Quand des bidons tombent, ce sont ceux du dessus qui partent.
    void RemplirBenne(int n)
    {
        bidonsAffiches = n;
        if (benne == null) return;
        for (int i = benne.childCount - 1; i >= 0; i--) Detruire(benne.GetChild(i).gameObject);

        const int parRangee = 7;     // 7 bidons cote a cote dans la largeur de la benne
        const int rangees = 5;       // 5 rangees dans la longueur (benne longue)
        int k = 0;
        Random.State avant = Random.state;
        Random.InitState(7);

        // 1er etage de la benne (35)
        for (int j = 0; j < parRangee * rangees && k < n; j++, k++)
            Bidon(benne, new Vector3(-0.6f + (j % parRangee) * 0.2f, 1.05f, -0.36f - (j / parRangee) * 0.38f),
                  Random.Range(-4f, 4f), k);

        // Siege passager (2)
        for (int j = 0; j < 2 && k < n; j++, k++)
            Bidon(benne, new Vector3(0.33f + j * 0.19f, 1.08f, 0.4f), Random.Range(-6f, 6f), k);

        // 2e etage de la benne, en commencant par le fond (on voit encore le chauffeur)
        bool deuxEtages = false;
        for (int j = parRangee * rangees - 1; j >= parRangee && k < n; j--, k++)
        {
            Bidon(benne, new Vector3(-0.6f + (j % parRangee) * 0.2f, 1.52f, -0.36f - (j / parRangee) * 0.38f),
                  Random.Range(-4f, 4f), k + 1);
            deuxEtages = true;
        }
        Random.state = avant;

        // Cordes pour tenir le chargement
        if (n > 8)
        {
            float hautCorde = deuxEtages ? 2.0f : 1.53f;
            for (int c = 0; c < 3; c++)
            {
                float z = -0.6f - c * 0.6f;
                Piece(benne, "Corde", new Vector3(0f, hautCorde, z), new Vector3(1.6f, 0.02f, 0.02f), matCorde);
                for (int cote = -1; cote <= 1; cote += 2)
                    Piece(benne, "Corde cote", new Vector3(cote * 0.8f, (hautCorde + 1.33f) / 2f, z), new Vector3(0.02f, hautCorde - 1.33f, 0.02f), matCorde);
            }
        }
    }

    // Jerrican en plastique de 20 litres : corps, moulure, poignee, bouchon
    Transform Bidon(Transform parent, Vector3 pos, float angle, int index)
    {
        Material[] couleurs = { matBidonBleu, matBidonJaune, matBidonBleu, matBidonBlanc, matBidonBleu, matBidonVert };
        Material mat = couleurs[index % couleurs.Length];

        Transform b = new GameObject("Bidon").transform;
        b.SetParent(parent, false);
        b.localPosition = pos;
        b.localRotation = Quaternion.Euler(0f, angle, 0f);

        // Le bidon est fin dans la largeur de la voiture (x) et large dans sa longueur (z)
        Piece(b, "Corps", new Vector3(0f, 0.2f, 0f), new Vector3(0.17f, 0.4f, 0.33f), mat);
        Piece(b, "Moulure", new Vector3(0f, 0.2f, 0f), new Vector3(0.18f, 0.04f, 0.34f), mat);
        Piece(b, "Epaule", new Vector3(0f, 0.415f, 0f), new Vector3(0.15f, 0.03f, 0.3f), mat);
        Piece(b, "Poignee", new Vector3(0f, 0.475f, -0.03f), new Vector3(0.04f, 0.025f, 0.18f), mat);
        Piece(b, "Pied poignee", new Vector3(0f, 0.445f, -0.11f), new Vector3(0.04f, 0.04f, 0.025f), mat);
        Piece(b, "Pied poignee", new Vector3(0f, 0.445f, 0.05f), new Vector3(0.04f, 0.04f, 0.025f), mat);
        Piece(b, "Bouchon", new Vector3(0f, 0.445f, 0.12f), new Vector3(0.06f, 0.025f, 0.06f), matBouchon, PrimitiveType.Cylinder);
        return b;
    }

    // ------------------------------------------------------------------ Outils

    Transform Piece(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat,
                    PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        // (Phase 5) collision retiree AVANT d'accrocher la piece a la voiture (sinon erreur "Concave Mesh Collider")
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;   // decoration seulement : aucune collision
            if (Application.isPlaying) Object.DestroyImmediate(col); else Detruire(col);
        }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    // Barre entre deux points (bras, montants...)
    void Membre(Transform parent, string nom, Vector3 debut, Vector3 fin, float epaisseur, Material mat)
    {
        Transform t = Piece(parent, nom, (debut + fin) / 2f, new Vector3(epaisseur, epaisseur, Vector3.Distance(debut, fin)), mat);
        t.localRotation = Quaternion.LookRotation(fin - debut);
    }

    // Plaque plate entre deux points (pare-brise incline)
    void Plaque3D(Transform parent, string nom, Vector3 bas, Vector3 haut, float largeur, float epaisseur, Material mat)
    {
        Transform t = Piece(parent, nom, (bas + haut) / 2f, new Vector3(largeur, epaisseur, Vector3.Distance(bas, haut)), mat);
        t.localRotation = Quaternion.LookRotation(haut - bas);
    }

    // Plaque noire avec numero blanc
    void Plaque(Transform parent, Vector3 pos, float angleY)
    {
        Transform p = new GameObject("Plaque").transform;
        p.SetParent(parent, false);
        p.localPosition = pos;
        p.localRotation = Quaternion.Euler(0f, angleY, 0f);
        Piece(p, "Fond", Vector3.zero, new Vector3(0.52f, 0.12f, 0.02f), Mat(new Color(0.03f, 0.03f, 0.03f)));

        ImagePlaque(p);
    }

    // L'image de la plaque tunisienne : fond noir, "214  تونس  2998" en blanc
    void ImagePlaque(Transform p)
    {
        if (p.Find("Image") != null) return;
        string[] mots = numeroPlaque.Split(' ');
        string gauche = mots.Length > 0 ? mots[0] : "214";
        string droite = mots.Length > 1 ? mots[mots.Length - 1] : "2998";
        Material m = null;
        try { m = VoiturePoliceTunisie.MateriauPlaque(gauche, droite); } catch (System.Exception e) { Debug.LogException(e); }
        if (m == null) { AncienNumero(p); return; }
        Transform ancien = p.Find("Numero");
        if (ancien != null) Detruire(ancien.gameObject);
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Image";
        Collider c = q.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);   // (Phase 5) tout de suite : sinon erreur "Concave Mesh Collider" sous la voiture
        q.transform.SetParent(p, false);
        q.transform.localPosition = new Vector3(0f, 0f, 0.0115f);
        q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        q.transform.localScale = new Vector3(0.5f, 0.1f, 1f);
        q.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    // Ancien numero en texte (si l'image ne peut pas etre faite)
    void AncienNumero(Transform p)
    {
        GameObject t = new GameObject("Numero");
        t.transform.SetParent(p, false);
        t.transform.localPosition = new Vector3(0f, 0f, 0.012f);
        t.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh tm = t.AddComponent<TextMesh>();
        tm.text = numeroPlaque;
        tm.fontSize = 60;
        tm.characterSize = 0.012f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null)
        {
            tm.font = f;
            t.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        }
    }

    static void Detruire(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    static Material Mat(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.45f);
        return m;
    }

    // Brillance et metal d'un materiau (Phase 5)
    static void Surface(Material m, float lisse, float metal)
    {
        if (m == null) return;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
    }

    // Vitre transparente (URP ou Standard)
    static Material Verre(Color c)
    {
        Material m = Mat(c);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        else
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    static Material Lumineux(Color c, float intensite)
    {
        Material m = Mat(c);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensite);
        return m;
    }
}
