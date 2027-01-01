using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// Contrebande Tunisie - le menu et la partie
// MENU : 1. Homme ou femme   2. La route (nationale / piste du desert / montagne)
//        3. Le niveau (1, 2, 3 : il faut gagner un niveau pour debloquer le suivant)
//        4. Le depart : etape 1 (introduction a Ben Guerdane), ou directement l'etape 2 ou 3
//           (apres un barrage) pour montrer chaque partie sans refaire tout le trajet.
// PARTIE : la voiture est pleine de bidons. Le trajet est coupe en etapes par des BARRAGES :
//        passe a moins de 30 km/h = controle passe ; plus vite = barrage force et poursuite.
//        Pas de chrono : tu livres tous tes bidons a Sfax, a ton rythme.
// ARGENT : le chef paie chaque bidon livre + les bonus (barrages passes calmement, police semee).
//        Les gains de la course sont payes seulement a la livraison.
// Perdu si : voiture retournee, ou arrete par la police (amende, la sel3a est confisquee).
// Rien a placer dans la scene : ce script se cree tout seul.
public partial class GestionMissions : MonoBehaviour
{
    public static bool EnJeu { get; private set; }          // true = la voiture roule, la police bouge
    public static float ProgressionSoleil { get; private set; }   // 0 = aube, 1 = soleil leve
    static bool lancerAuto;                                 // relancer directement apres un rechargement
    static GestionMissions instance;
    // true = une partie est lancee (introduction, compte a rebours, course) : la musique de route joue
    public static bool EnPartie
    {
        get { return instance != null && (instance.etat == Etat.Intro || instance.etat == Etat.Compte || instance.etat == Etat.Course || instance.etat == Etat.Controle); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Enregistrer()
    {
        EnJeu = false;
        ProgressionSoleil = 0f;
        lancerAuto = false;
        instance = null;
        SceneManager.sceneLoaded -= SceneChargee;
        SceneManager.sceneLoaded += SceneChargee;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AuLancement() { SceneChargee(SceneManager.GetActiveScene(), LoadSceneMode.Single); }

    static void SceneChargee(Scene scene, LoadSceneMode mode)
    {
        if (Object.FindAnyObjectByType<VoitureController>() == null) return;
        if (Object.FindAnyObjectByType<GestionMissions>() != null) return;
        EnJeu = false;
        GameObject go = new GameObject("Missions");
        go.AddComponent<PointPolice>();          // affichage du score
        go.AddComponent<GestionMissions>();
    }

    // ------------------------------------------------------------------ Choix du menu (sauvegardes)

    static int Route
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("route", 1), 0, 2); }
        set { PlayerPrefs.SetInt("route", value); }
    }
    static int Niveau
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("niveau", 1), 1, 3); }
        set { PlayerPrefs.SetInt("niveau", value); }
    }
    static int NiveauDebloque
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("niveau_debloque", 1), 1, 3); }
        set { PlayerPrefs.SetInt("niveau_debloque", value); }
    }
    static int EtapeDepart
    {
        get { return Mathf.Max(1, PlayerPrefs.GetInt("etape_depart", 1)); }
        set { PlayerPrefs.SetInt("etape_depart", value); }
    }

    static readonly string[] nomsNiveaux = { "", "Facile", "Moyen", "Difficile" };
    static readonly string[] descriptionsRoutes =
    {
        "Beaucoup de police, route lisse et rapide",
        "Trous et oued, peu de police",
        "Virages et pentes, police moyenne",
    };

    // Reglages de chaque niveau : police (part de ta vitesse, vitesse max m/s) et temps
    static readonly float[] rapportPolice = { 0f, 0.70f, 0.80f, 0.88f };
    static readonly float[] vitessePolice = { 0f, 15f, 19f, 23f };   // 54, 68, 83 km/h (toi : 120 km/h)
    static readonly float[] vitesseReference = { 0f, 5f, 7.5f, 10f };   // m/s moyens demandes pour arriver a temps

    // Phrases dites au depart des etapes 2 et 3 (voix : Assets/Resources/Sons/voix_2, voix_3)
    static readonly string[] phrases =
    {
        "\"Yalla, bismillah. El sel3a lazem toussel l Sfax.\"",
        "\"Rodd belek, el 7akem yestanna fel triq.\"",
        "\"E5er trajet... w ba3dou nerta7.\"",
    };

    // ------------------------------------------------------------------ Etat

    // Cinematique = fin de partie au ralenti ; Story = la discussion de groupe est ouverte
    enum Etat { Menu, Garage, Intro, Compte, Course, Fin, Cinematique, Story, Generique, Controle }

    Etat etat = Etat.Menu;
    bool pret = false;   // devient vrai a la fin de Start()
    VoitureController voiture;
    Rigidbody rbVoiture;
    ApparenceVoiture apparence;
    GenerateurRoutes generateur;
    ZoneDepot coursDepart, coursArrivee;
    List<ZoneBarrage> barrages = new List<ZoneBarrage>();
    List<PoliceChasseur> polices = new List<PoliceChasseur>();
    CheminRoute chemin;

    int etapeCourante = 1;
    int nombreEtapes = 1;
    float tempsDebut, tempsFinal, tempsLimite;
    bool ratee;
    string raisonEchec = "";
    int gainBidons, gainBonus, gainTotal, amende;
    bool niveauDebloqueIci;
    string compteur = "";
    string message = "";
    Color couleurMessage = Color.white;
    float finMessage;
    string sousTitre = "";
    float finSousTitre;
    Etat retourStory = Etat.Menu;
    bool controleFait;              // le controle de police (premier barrage) est deja passe
    ZoneBarrage barrageFui;         // le barrage ou Zgaw s'est enfui : il compte comme force
    float debutCinematique;   // securite : si la fin bloque, on affiche quand meme les resultats

    const float CHARGE_PLEINE = 1000f;   // la voiture est pleine (58 bidons)
    static readonly float[] multiplicateurPaie = { 0f, 1f, 1.5f, 2f };   // le niveau 3 paie le double

    // ------------------------------------------------------------------ Demarrage

    IEnumerator Start()
    {
        instance = this;
        yield return null;   // laisser la scene se construire

        // Le generateur d'abord : le menu en a besoin pour afficher les routes
        generateur = FindAnyObjectByType<GenerateurRoutes>(FindObjectsInactive.Include);
        voiture = FindAnyObjectByType<VoitureController>();
        rbVoiture = voiture.GetComponent<Rigidbody>();
        // Le look de la voiture : si quelque chose plante ici, le menu doit quand meme marcher
        try
        {
            apparence = ApparenceVoiture.Preparer();
            if (GetComponent<CameraJeu>() == null) gameObject.AddComponent<CameraJeu>();
            if (GetComponent<LeverSoleil>() == null) gameObject.AddComponent<LeverSoleil>();
            ProgressionSoleil = 0f;
            GarageVoiture.Appliquer(apparence, voiture);
        }
        catch (System.Exception e) { Debug.LogException(e); }
        if (OptionsJeu.Actuel.avecArgent && Argent.BonusDuJour())
            Message("Bonus du jour :  +" + Argent.BONUS_JOUR + " DT !", new Color(1f, 0.85f, 0.2f), 4f);

        foreach (ZoneDepot d in FindObjectsByType<ZoneDepot>(FindObjectsSortMode.None))
        {
            if (d.index == 0) coursDepart = d;
            else coursArrivee = d;
        }
        barrages.AddRange(FindObjectsByType<ZoneBarrage>(FindObjectsSortMode.None));
        polices.AddRange(FindObjectsByType<PoliceChasseur>(FindObjectsSortMode.None));

        Bloquer(true);

        if (generateur == null || coursDepart == null || coursArrivee == null || generateur.voies.Count < 3)
        {
            Debug.LogWarning("Le niveau n'est pas genere : clique sur GenerateurRoutes -> Generer les routes.");
            etat = Etat.Course;
            Bloquer(false);
            EnJeu = true;
            pret = true;
            yield break;
        }

        nombreEtapes = generateur.etapesTrajet.Count;
        if (EtapeDepart > nombreEtapes) EtapeDepart = 1;
        if (Niveau > NiveauDebloque) Niveau = NiveauDebloque;

        pret = true;
        if (lancerAuto)
        {
            lancerAuto = false;
            Lancer();
        }
        else etat = Etat.Menu;
    }

    void Bloquer(bool bloque)
    {
        if (voiture == null) return;
        voiture.enabled = !bloque;
        if (bloque)
        {
            rbVoiture.linearVelocity = Vector3.zero;
            rbVoiture.angularVelocity = Vector3.zero;
            rbVoiture.constraints = RigidbodyConstraints.FreezeAll;
        }
        else rbVoiture.constraints = RigidbodyConstraints.None;
    }

    void PlacerVoiture(Vector3 p)
    {
        rbVoiture.constraints = RigidbodyConstraints.None;
        rbVoiture.linearVelocity = Vector3.zero;
        rbVoiture.angularVelocity = Vector3.zero;
        voiture.transform.SetPositionAndRotation(p, Quaternion.identity);
        rbVoiture.position = p;
        rbVoiture.rotation = Quaternion.identity;
        Bloquer(true);
    }

    // ------------------------------------------------------------------ Lancer la partie

    void Lancer()
    {
        PlayerPrefs.Save();
        if (decor != null) decor.Rien();   // on quitte le decor du menu
        ligneHeros = ""; ligneResultat = ""; nouveauxIci.Clear(); poursuitesAvant = 0;
        int route = Route;
        int niveau = Niveau;

        // Securite : retrouver le generateur et la voiture s'ils ont ete perdus
        if (generateur == null) generateur = FindAnyObjectByType<GenerateurRoutes>(FindObjectsInactive.Include);
        if (voiture == null) { voiture = FindAnyObjectByType<VoitureController>(); if (voiture != null) rbVoiture = voiture.GetComponent<Rigidbody>(); }
        if (generateur == null || generateur.voies == null || generateur.voies.Count < 3 || voiture == null || coursDepart == null)
        {
            Debug.LogError("Impossible de lancer : clique sur GenerateurRoutes -> Generer les routes, puis Ctrl+S.");
            Message("Routes manquantes : GenerateurRoutes -> Generer les routes", new Color(1f, 0.4f, 0.3f), 5f);
            return;
        }
        route = Mathf.Clamp(route, 0, generateur.voies.Count - 1);
        GenerateurRoutes.Voie voie = generateur.voies[route];
        if (voie == null) voie = new GenerateurRoutes.Voie { nom = NomRoute(route) };

        etapeCourante = Mathf.Clamp(EtapeDepart, 1, nombreEtapes);

        // Remettre tout a zero
        PointPolice.RemettreAZero();
        PoliceChasseur.RemettreAZero();
        ratee = false;
        amende = 0;
        niveauDebloqueIci = false;
        foreach (ZoneBarrage b in barrages) b.RemettreAZero();
        controleFait = false;
        barrageFui = null;
        JournalPartie.Commencer(NomRoute(route), niveau);   // la Story de fin note tout a partir d'ici

        // Police selon le niveau
        float reglage = OptionsJeu.Actuel.vitessePolice;
        PoliceChasseur.RapportNiveau = Mathf.Min(0.95f, rapportPolice[niveau] * reglage);
        // la police ralentit aussi quand la voiture est plus lente (Options Jeu -> Vitesse Voiture) : meme difficulte
        PoliceChasseur.VitesseMaxNiveau = vitessePolice[niveau] * reglage * OptionsJeu.Actuel.vitesseVoiture;
        // les ATOUTS du personnage choisi (Heros.cs)
        PoliceChasseur.VitesseMaxNiveau *= Heros.FacteurPolice;     // 3am Hedi : la police roule moins vite
        PoliceChasseur.FacteurJauge = Heros.FacteurJauge;           // Mehdi : plus dur a arreter
        // MOINS de police garee : on n'en garde qu'une partie (Options Jeu -> Proportion Police Garee, 0.5 = la moitie)
        // Les voitures des barrages restent toutes.
        float garder = Mathf.Clamp01(OptionsJeu.Actuel.proportionPoliceGaree);
        int rang = 0;
        foreach (PoliceChasseur pc in polices)
        {
            if (pc == null) continue;
            bool actif = pc.niveauMin <= niveau && (OptionsJeu.Actuel.avecPoliceGaree || pc.seulementSiForce);
            if (actif && !pc.seulementSiForce)
            {
                actif = Mathf.FloorToInt((rang + 1) * garder) > Mathf.FloorToInt(rang * garder);
                rang++;
            }
            pc.gameObject.SetActive(actif);
        }

        // La route choisie
        chemin = null;
        foreach (CheminRoute c in FindObjectsByType<CheminRoute>(FindObjectsSortMode.None))
            if (c != null && c.name == voie.nom) chemin = c;
        if (chemin == null) Debug.LogWarning("Route \"" + voie.nom + "\" introuvable dans la scene : regenere les routes (GenerateurRoutes -> Generer les routes).");

        // Voiture pleine, sans plaques et sans lumiere, chauffeur choisi
        voiture.chargeKg = CHARGE_PLEINE;
        ProgressionSoleil = 0f;
        try { GarageVoiture.Appliquer(apparence, voiture); }   // couleur, jantes, vitres, accessoires, moteur
        catch (System.Exception e) { Debug.LogException(e); }
        // La route amusante : tremplins, animaux, camion, policier qui dort (touche K : klaxon)
        AnimationsRoute anim = GetComponent<AnimationsRoute>();
        if (anim == null) anim = gameObject.AddComponent<AnimationsRoute>();
        if (anim != null && chemin != null)
        {
            try { anim.Preparer(chemin, voiture, voie.style, niveau); }
            catch (System.Exception e) { Debug.LogException(e); }
        }
        // L'ami bavard : il previent avant chaque barrage de la route choisie
        AmiBavard ami = GetComponent<AmiBavard>();
        if (ami == null) ami = gameObject.AddComponent<AmiBavard>();
        List<float> zBarrages = new List<float>();
        foreach (ZoneBarrage zb in barrages) if (zb != null && zb.voie == route) zBarrages.Add(zb.z);
        try { ami.Preparer(voiture, zBarrages); } catch (System.Exception e) { Debug.LogException(e); }
        Panne panne = GetComponent<Panne>();
        if (panne == null) panne = gameObject.AddComponent<Panne>();
        if (panne != null)
        {
            try { panne.Preparer(voiture, niveau); }
            catch (System.Exception e) { Debug.LogException(e); }
        }
        if (apparence != null)
        {
            apparence.VerifierChauffeur();
            apparence.EnleverPlaques();
            apparence.EteindreFeux();
            apparence.MontrerChauffeur(true);
        }

        float xRoute = voie.x;
        if (etapeCourante == 1)
        {
            // Etape 1 : introduction dans la cour de Ben Guerdane, devant la route choisie
            Vector3 p = new Vector3(xRoute, coursDepart.depart.y, coursDepart.depart.z + 2f);
            PlacerVoiture(p);
            etat = Etat.Intro;
            EnJeu = false;
            string nomVoie = voie.nom;
            // D'abord la discussion de groupe des contrebandiers (les nouvelles infos), puis l'introduction
            // (avec la nouvelle intro, les messages du groupe sont DANS le film, facon serie : pas de telephone avant)
            if (OptionsJeu.Actuel.avecStoryFin && OptionsJeu.Actuel.avecStoryDebut && !OptionsJeu.Actuel.introCourte) StartCoroutine(DiscussionDebut(p, nomVoie));
            else JouerIntroduction(p, nomVoie);
        }
        else
        {
            // Etape 2 ou 3 : on part juste apres le barrage precedent
            ZoneBarrage b = TrouverBarrage(route, etapeCourante - 1);
            Vector3 p = b != null
                ? new Vector3(b.transform.position.x, b.transform.position.y - 1f, b.z + 14f)
                : coursDepart.depart;
            PlacerVoiture(p);
            if (apparence != null) apparence.MontrerChauffeur(true);
            if (Heros.Choisi.id == "ba5ano")
            {
                sousTitre = phrases[(etapeCourante - 1) % phrases.Length];
                finSousTitre = Time.time + 4f;
                SonsJeu.Voix(etapeCourante);
            }
            else DireHeros(Heros.Moment.Depart, 0.5f);
            DemarrerCourse(true);
        }
    }

    void JouerIntroduction(Vector3 p, string nomVoie)
    {
        if (etat != Etat.Intro) return;
        if (OptionsJeu.Actuel.introCourte)
        {
            // la nouvelle intro courte, facon film (si elle plante : on demarre quand meme)
            try
            {
                IntroCinema ic = gameObject.AddComponent<IntroCinema>();
                try { ic.Infos = InfosDuDepart(nomVoie); } catch (System.Exception e) { Debug.LogException(e); }   // pour la carte "TA MISSION"
                ic.Jouer(voiture, apparence, ThePlusProche(p), () => DemarrerCourse(false));
                return;
            }
            catch (System.Exception e) { Debug.LogException(e); DemarrerCourse(false); return; }
        }
        Introduction intro = gameObject.AddComponent<Introduction>();
        intro.Jouer(p, ThePlusProche(p), () => DemarrerCourse(false), nomVoie);
    }

    // La discussion de groupe AVANT de partir : le chef et le guetteur donnent les nouvelles infos
    // (route, barrages, vitesse de la police...) et Zgaw ecrit "cc les babies, tw inchallah...".
    // A la fin de la partie, la meme discussion continue (le lien entre le debut et la fin).
    IEnumerator DiscussionDebut(Vector3 p, string nomVoie)
    {
        yield return null;
        yield return null;   // la camera se place derriere la voiture, dans la cour
        string texte = OptionsJeu.Actuel.texteStoryDebut;
        if (string.IsNullOrEmpty(texte)) texte = "cc les babies, tw inchallah bech netwaklou 3ala allah";
        JournalPartie.Noter("annonce", "AVANT DE PARTIR", texte, true);
        float limite = Time.unscaledTime + 1.5f;
        while (JournalPartie.PhotoEnCours && Time.unscaledTime < limite) yield return null;

        JournalPartie.Evenement annonce = JournalPartie.Actuelle != null ? JournalPartie.Actuelle.Dernier("annonce") : null;
        bool fini = false;
        try { GroupeDiscussion.OuvrirDebut(InfosDuDepart(nomVoie), annonce, () => fini = true); }
        catch (System.Exception e) { Debug.LogException(e); fini = true; }
        limite = Time.unscaledTime + 90f;   // securite
        while (!fini && Time.unscaledTime < limite) yield return null;
        JouerIntroduction(p, nomVoie);
    }

    GroupeDiscussion.InfosDepart InfosDuDepart(string nomVoie)
    {
        GroupeDiscussion.InfosDepart i = new GroupeDiscussion.InfosDepart();
        i.route = NomRoute(Route);
        i.niveau = Niveau;
        i.policeKmh = Mathf.RoundToInt(PoliceChasseur.VitesseMaxNiveau * 3.6f);
        for (int k = 1; k <= 3; k++)
        {
            ZoneBarrage b = TrouverBarrage(Route, k);
            if (b != null && !string.IsNullOrEmpty(b.nom) && !i.barrages.Contains(b.nom)) i.barrages.Add(b.nom);
        }
        i.policierQuiDort = OptionsJeu.Actuel.avecPolicierQuiDort;
        i.fouille = OptionsJeu.Actuel.avecControlePolice;
        return i;
    }

    void LancerGenerique(JournalPartie.Donnees d, Etat retour)
    {
        etat = Etat.Generique;
        retourStory = retour;
        try { GeneriqueFin.Jouer(d, () => { etat = retour; }); }
        catch (System.Exception e) { Debug.LogException(e); etat = retour; }
    }

    void LancerControle(ZoneBarrage b)
    {
        controleFait = true;
        etat = Etat.Controle;
        EnJeu = false;
        try
        {
            ControlePolice c = gameObject.AddComponent<ControlePolice>();
            c.Jouer(voiture, b, () =>
            {
                barrageFui = b;
                etat = Etat.Course;
                EnJeu = true;
                Message("FUITE !  La police te poursuit !", new Color(1f, 0.25f, 0.2f), 3f);
            });
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            etat = Etat.Course;
            EnJeu = true;
            Bloquer(false);
        }
    }

    void OuvrirGarage()
    {
        if (decor != null) decor.Rien();   // le garage prend la camera
        etat = Etat.Garage;
        GarageVoiture g = gameObject.AddComponent<GarageVoiture>();
        g.Ouvrir(voiture, apparence, () => { etat = Etat.Menu; });
    }

    ZoneBarrage TrouverBarrage(int voie, int index)
    {
        foreach (ZoneBarrage b in barrages) if (b.voie == voie && b.index == index) return b;
        return null;
    }

    AmbianceThe ThePlusProche(Vector3 p)
    {
        AmbianceThe meilleur = null;
        float d = float.MaxValue;
        foreach (AmbianceThe a in FindObjectsByType<AmbianceThe>(FindObjectsSortMode.None))
        {
            float e = (a.transform.position - p).sqrMagnitude;
            if (e < d) { d = e; meilleur = a; }
        }
        return meilleur;
    }

    void DemarrerCourse(bool compte)
    {
        // Pas de chrono : la nuit reste la nuit, tu livres a ton rythme
        ProgressionSoleil = 0f;
        SonsJeu.MoteurAllume = true;
        StartCoroutine(CompteARebours(compte));
    }

    IEnumerator CompteARebours(bool compte)
    {
        etat = Etat.Compte;
        EnJeu = false;
        string[] c = compte ? new[] { "3", "2", "1", "YALLA !" } : new[] { "YALLA !" };
        foreach (string s in c)
        {
            compteur = s;
            SonsJeu.Effet(s == "YALLA !" ? "bip_fort" : "bip", 0.8f);
            if (s == "YALLA !")
            {
                Bloquer(false);
                EnJeu = true;
                etat = Etat.Course;
                tempsDebut = Time.time;
                Message("Etape " + etapeCourante + " / " + nombreEtapes + "  -  Niveau " + Niveau, Color.white, 3f);
                JournalPartie.Noter("depart", "C'EST PARTI !", "Bismillah... cap sur Sfax", true, 1.2f);
                if (!compte) DireHeros(Heros.Moment.Depart, 1f);
            }
            yield return new WaitForSeconds(0.8f);
        }
        compteur = "";
    }

    // ------------------------------------------------------------------ Pendant la course

    void Update()
    {
        var kb = Keyboard.current;
        GererDecor();   // le decor 3D du menu (DecorMenu.cs)

        if (etat == Etat.Menu)
        {
            MenuClavier(kb);   // Entree = lancer, fleches dans la galerie, Echap = retour
            return;
        }
        if (etat == Etat.Course) SurveillerPoursuites();   // le personnage parle quand la police arrive / est semee

        // Le controle de police au premier barrage (etape 1) : Zgaw s'arrete... puis s'enfuit
        if (etat == Etat.Course && !controleFait && etapeCourante == 1 && OptionsJeu.Actuel.avecControlePolice
            && PoliceChasseur.PoursuitesEnCours == 0 && !voiture.EstRetournee)
        {
            ZoneBarrage b1 = TrouverBarrage(Route, 1);
            if (b1 == null) controleFait = true;
            else
            {
                float d = b1.z - voiture.transform.position.z;
                if (d < 12f) controleFait = true;   // deja trop pres : pas de scene
                else if (d < 55f) LancerControle(b1);
            }
        }

        if (etat == Etat.Course)
        {
            if (voiture.EstRetournee) Echec("La voiture s'est retournee, la sel3a est perdue.");
            else if (PoliceChasseur.Arrestation)
            {
                amende = OptionsJeu.Actuel.avecArgent ? Mathf.Min(OptionsJeu.Actuel.amendeArrestation, Argent.Total) : 0;
                if (amende > 0) Argent.Amende(amende);
                Echec("Arrete par la police ! La sel3a est confisquee.");
            }
        }

        // Securite : si la cinematique reste bloquee (erreur), on montre quand meme les resultats
        if (etat == Etat.Cinematique && Time.unscaledTime - debutCinematique > 20f) { Time.timeScale = 1f; etat = Etat.Fin; }
        if (etat == Etat.Story && !GroupeDiscussion.Ouverte) etat = retourStory;
        if (etat == Etat.Generique && !GeneriqueFin.EnCours) etat = retourStory;

        if (etat == Etat.Fin && kb != null)
        {
            if (kb.sKey.wasPressedThisFrame && JournalPartie.Actuelle != null && OptionsJeu.Actuel.avecStoryFin) OuvrirStory(JournalPartie.Actuelle, true);
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Recharger(true);
            else if (kb.nKey.wasPressedThisFrame && niveauDebloqueIci) NiveauSuivant();
            else if (kb.escapeKey.wasPressedThisFrame) Recharger(false);
        }
        else if ((etat == Etat.Course || etat == Etat.Compte) && kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Recharger(false);
        }
    }

    // Appele par ZoneBarrage quand la voiture passe un barrage
    public static void Barrage(ZoneBarrage b, float kmh)
    {
        if (instance == null || instance.etat != Etat.Course) return;
        instance.PasserBarrage(b, kmh);
    }

    void PasserBarrage(ZoneBarrage b, float kmh)
    {
        if (b == barrageFui) kmh = Mathf.Max(kmh, 45f);   // Zgaw s'est enfui du controle : barrage force
        etapeCourante = Mathf.Min(nombreEtapes, b.index + 1);
        if (kmh <= 31f && Random.value < GarageVoiture.ChanceVue() * Heros.FacteurFouille)
        {
            // FOUILLE : la police a vu la sel3a (achete une cachette au garage pour l'eviter)
            b.Forcer();
            SonsJeu.Effet("alarme", 0.8f);
            Message("FOUILLE !  La police a vu la sel3a !  Fuis !", new Color(1f, 0.25f, 0.2f), 3.5f);
            sousTitre = "\"Chnowa hedha ?! Bidouna ?! O9ef !\"";
            finSousTitre = Time.time + 3f;
            JournalPartie.Noter("fouille", "FOUILLE AU BARRAGE !", "Ils ont vu les bidons a " + b.nom + "... yalla on fuit", true, 0.2f);
            DireHeros(Heros.Moment.Fouille, 1.4f);
        }
        else if (kmh <= 31f)
        {
            float tchatche = Heros.FacteurControle;   // Zgaw : la tchatche = bonus x2
            PointPolice.Ajouter(Mathf.RoundToInt(200 * tchatche), "Controle passe a " + b.nom + " !  +" + Mathf.RoundToInt(20 * tchatche) + " DT");
            DireHeros(Heros.Moment.BarragePasse, 1.6f);
            Message("CONTROLE PASSE (" + Mathf.RoundToInt(kmh) + " km/h)  -  Etape " + etapeCourante, new Color(0.4f, 1f, 0.5f), 3f);
            sousTitre = GarageVoiture.Cachette > 0
                ? "\"Ma famma chay... bslema, rabbi m3ak.\""
                : "\"Bslema... 3aychek, rabbi m3ak.\"";
            finSousTitre = Time.time + 3f;
            JournalPartie.Noter("barrage", "CONTROLE PASSE", "Barrage de " + b.nom + " a " + Mathf.RoundToInt(kmh) + " km/h, tranquille", true, 0.1f);
        }
        else
        {
            b.Forcer();
            SonsJeu.Effet("alarme", 0.8f);
            Message("BARRAGE FORCE a " + Mathf.RoundToInt(kmh) + " km/h !  La police te poursuit !", new Color(1f, 0.25f, 0.2f), 3.5f);
            sousTitre = "\"O9ef ! O9ef !\"";
            finSousTitre = Time.time + 2.5f;
            JournalPartie.Noter("barrage_force", "BARRAGE FORCE !", b.nom + " a " + Mathf.RoundToInt(kmh) + " km/h... O9ef ! O9ef !", true, 0.2f);
            DireHeros(Heros.Moment.BarrageForce, 1.2f);
        }
    }

    // Appele par ZoneDepot quand la voiture entre dans une cour
    public static void Livraison(int indexDepot)
    {
        if (instance == null || instance.etat != Etat.Course) return;
        if (indexDepot == 0) return;   // la cour de depart
        instance.Reussite();
    }

    void Reussite()
    {
        etat = Etat.Fin;
        EnJeu = false;
        tempsFinal = Time.time - tempsDebut;
        // La paie du chef : chaque bidon livre + les bonus de la route (10 points = 1 DT), selon le niveau
        float m = multiplicateurPaie[Niveau];
        gainBidons = Mathf.RoundToInt(ApparenceVoiture.BIDONS_MAX * OptionsJeu.Actuel.dinarsParBidon * m * Heros.FacteurBidons);   // Mongia negocie
        gainBonus = Mathf.RoundToInt(PointPolice.Score / 10f * m * Heros.FacteurBonusRoute);   // Rym : debrouillarde
        gainTotal = gainBidons + gainBonus;
        if (OptionsJeu.Actuel.avecArgent) Argent.Gagner(gainTotal);
        int scoreFinal = gainTotal;
        Bloquer(true);
        SonsJeu.Effet("bip_fort", 0.7f);

        // Sauvegarde : niveau suivant debloque + meilleur score (seulement pour le trajet complet)
        if (EtapeDepart == 1 && Niveau < 3 && NiveauDebloque <= Niveau)
        {
            NiveauDebloque = Niveau + 1;
        }
        niveauDebloqueIci = EtapeDepart == 1 && Niveau < 3;
        // les PERSONNAGES : chaque livraison compte (Heros.cs)
        try { nouveauxIci = Heros.LivraisonReussie(Niveau, EtapeDepart == 1); } catch (System.Exception e) { Debug.LogException(e); }
        DireHeros(Heros.Moment.Victoire, 0.3f);
        string cle = "paie_route" + Route + "_niveau" + Niveau;
        if (EtapeDepart == 1 && scoreFinal > PlayerPrefs.GetInt(cle, 0)) PlayerPrefs.SetInt(cle, scoreFinal);
        PlayerPrefs.Save();

        // La fin de partie : cinematique, puis la discussion de groupe, puis les resultats
        bool finDuJeu = Niveau == 3 && EtapeDepart == 1;
        JournalPartie.Noter("livraison", finDuJeu ? "LA DERNIERE LIVRAISON !" : "LIVRE A SFAX !", "+" + gainTotal + " DT, le chef est content", true);
        JournalPartie.Terminer(true, "", gainTotal, 0, finDuJeu);
        LancerFin(true, finDuJeu ? "FIN DE L'AVENTURE !" : "SEL3A LIVREE A SFAX !",
                  "Le chef te paie " + gainTotal + " DT" + (finDuJeu ? "  -  tu as fini le jeu, bravo !" : ""));
    }

    void Echec(string raison)
    {
        etat = Etat.Fin;
        EnJeu = false;
        ratee = true;
        raisonEchec = raison;
        tempsFinal = Time.time - tempsDebut;
        Bloquer(true);

        bool accident = raison.Contains("retourn");
        DireHeros(Heros.Moment.Defaite, 0.5f);
        JournalPartie.Noter(accident ? "accident" : "arrestation", accident ? "LA VOITURE S'EST RETOURNEE" : "ARRETE PAR LA POLICE",
                            accident ? "Les bidons partout sur la route..." : "La sel3a est confisquee" + (amende > 0 ? ", amende " + amende + " DT" : ""), true);
        JournalPartie.Terminer(false, raison, 0, amende, false);
        LancerFin(false, accident ? "ACCIDENT !" : "ARRETE !", raison);
    }

    // Cinematique de fin -> discussion de groupe -> panneau des resultats
    void LancerFin(bool reussie, string titre, string detail)
    {
        if (!OptionsJeu.Actuel.avecStoryFin) { etat = Etat.Fin; return; }
        etat = Etat.Cinematique;
        debutCinematique = Time.unscaledTime;
        try
        {
            FinCinematique f = gameObject.AddComponent<FinCinematique>();
            f.Jouer(voiture, reussie, titre, detail, () => OuvrirStory(JournalPartie.Actuelle, true));
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            Time.timeScale = 1f;
            etat = Etat.Fin;
        }
    }

    // Ouvre la Story. apresPartie = on revient aux resultats ; sinon on revient au menu
    void OuvrirStory(JournalPartie.Donnees d, bool apresPartie)
    {
        Etat retour = apresPartie ? Etat.Fin : Etat.Menu;
        retourStory = retour;
        if (d == null)
        {
            Message("Pas encore de discussion : finis une partie !", new Color(1f, 0.6f, 0.3f), 3f);
            etat = retour;
            return;
        }
        etat = Etat.Story;
        // Apres la story de la FIN DU JEU : le generique de fin
        System.Action apres = () => { etat = retour; };
        if (apresPartie && d.finDuJeu) apres = () => LancerGenerique(d, Etat.Fin);
        try { if (GroupeDiscussion.OuvrirFin(d, apres) == null) etat = retour; }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            etat = retour;
        }
    }

    void NiveauSuivant()
    {
        Niveau = Mathf.Min(3, Niveau + 1);
        EtapeDepart = 1;
        Recharger(true);
    }

    // Recharger la scene (remet la police a zero) puis relancer ou revenir au menu
    void Recharger(bool relancer)
    {
        lancerAuto = relancer;
        EnJeu = false;
        PlayerPrefs.Save();
        Scene sc = SceneManager.GetActiveScene();
        if (sc.buildIndex >= 0) { SceneManager.LoadScene(sc.buildIndex); return; }
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(sc.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(sc.name);
#endif
    }

    void Message(string texte, Color couleur, float duree)
    {
        message = texte;
        couleurMessage = couleur;
        finMessage = Time.time + duree;
    }

    // ------------------------------------------------------------------ Ecran

    void OnGUI()
    {
        if (!pret) return;   // attendre que Start() ait tout trouve
        if (etat == Etat.Menu) { MenuModerne(); return; }   // le nouveau menu (GestionMissionsMenu.cs)
        if (etat == Etat.Garage) return;   // le garage affiche son propre ecran
        if (etat == Etat.Intro) return;   // l'introduction affiche ses propres textes
        if (etat == Etat.Cinematique || etat == Etat.Story || etat == Etat.Generique || etat == Etat.Controle) return;   // la fin et la story ont leur propre ecran

        GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
        st.normal.textColor = Color.white;   // texte blanc avec contour noir : lisible sur le ciel comme sur la route

        if (etat == Etat.Course || etat == Etat.Compte)
        {
            GUIStyle g = new GUIStyle(st) { alignment = TextAnchor.UpperLeft };
            string route = NomRoute(Route);
            float reste = coursArrivee != null ? Mathf.Max(0f, coursArrivee.zEntree - voiture.transform.position.z) : 0f;
            StyleUI.TexteContour(new Rect(14, 110, 760, 30), route + "  -  Etape " + etapeCourante + " / " + nombreEtapes + "  -  Niveau " + Niveau, g);
            StyleUI.TexteContour(new Rect(14, 140, 760, 30), "Sfax : " + Mathf.RoundToInt(reste) + " m", g);
            int bidons = Mathf.Clamp(Mathf.RoundToInt(voiture.chargeKg / 17f), 0, ApparenceVoiture.BIDONS_MAX);
            StyleUI.TexteContour(new Rect(14, 170, 760, 30), "Bidons : " + bidons + " / " + ApparenceVoiture.BIDONS_MAX, g);

            // Argent : le total, et ce que la course rapporte deja en bonus
            if (OptionsJeu.Actuel.avecArgent)
            {
                GUIStyle dt = new GUIStyle(st);
                dt.normal.textColor = new Color(0.45f, 1f, 0.45f);
                StyleUI.TexteContour(new Rect(Screen.width - 460, 70, 450, 30),
                          "Argent : " + Argent.Texte(Argent.Total), dt);
            }
            if (PoliceChasseur.PoursuitesEnCours > 0)
            {
                GUIStyle a = new GUIStyle(st);
                a.normal.textColor = new Color(1f, 0.35f, 0.3f);
                StyleUI.TexteContour(new Rect(Screen.width - 460, 100, 450, 30), "Police derriere toi : " + PoliceChasseur.PoursuitesEnCours, a);
            }
            JaugeArrestation();

            GUIStyle petit = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerLeft };
            petit.normal.textColor = new Color(1f, 1f, 1f, 0.95f);
            StyleUI.TexteContour(new Rect(14, Screen.height - 30, 900, 26), "Barrage : moins de 30 km/h   -   K : klaxon   -   P : reparer   -   ECHAP : menu   -   M : musique   -   R : radio", petit);
        }

        if (Time.time < finMessage && message != "")
        {
            GUIStyle m = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            m.normal.textColor = couleurMessage;
            Ombre(new Rect(0, Screen.height * 0.2f, Screen.width, 50), message, m);
        }

        if (Time.time < finSousTitre && sousTitre != "")
        {
            GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            s.normal.textColor = Color.white;
            Ombre(new Rect(0, Screen.height * 0.8f, Screen.width, 50), sousTitre, s);
        }

        if (compteur != "")
        {
            GUIStyle c = new GUIStyle(GUI.skin.label) { fontSize = 90, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            c.normal.textColor = compteur == "YALLA !" ? new Color(0.3f, 1f, 0.4f) : Color.white;
            Ombre(new Rect(0, Screen.height * 0.3f, Screen.width, 140), compteur, c);
        }

        if (etat == Etat.Course || etat == Etat.Compte || etat == Etat.Fin) DessinerRepliqueHeros();   // le personnage parle
        if (etat == Etat.Fin) PanneauFin();
    }

    // Nom d'une route, meme si le generateur manque
    static readonly string[] nomsParDefaut = { "Route nationale", "Piste du desert", "Route de montagne" };
    string NomRoute(int i)
    {
        if (generateur != null && i < generateur.voies.Count && !string.IsNullOrEmpty(generateur.voies[i].nom))
            return generateur.voies[i].nom;
        return nomsParDefaut[Mathf.Clamp(i, 0, 2)];
    }

    // Une rangee de boutons a choix ; renvoie l'index choisi
    int Choix(float x, float y, float l, float h, string[] textes, int actuel, bool[] bloques = null)
    {
        GUIStyle b = new GUIStyle(GUI.skin.button) { fontSize = 17, wordWrap = true, richText = true };
        float pas = l / textes.Length;
        int choisi = actuel;
        for (int i = 0; i < textes.Length; i++)
        {
            bool bloque = bloques != null && bloques[i];
            Color avant = GUI.backgroundColor;
            GUI.backgroundColor = i == actuel ? new Color(1f, 0.8f, 0.2f) : (bloque ? new Color(0.35f, 0.35f, 0.35f) : Color.white);
            GUI.enabled = !bloque;
            if (GUI.Button(new Rect(x + i * pas + 4, y, pas - 8, h), (i == actuel ? "✔ " : "") + textes[i], b)) choisi = i;
            GUI.enabled = true;
            GUI.backgroundColor = avant;
        }
        return choisi;
    }

    void Menu()
    {
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float l = Mathf.Min(900f, Screen.width - 40f);
        float x = (Screen.width - l) / 2f;
        float y = Mathf.Max(10f, Screen.height * 0.04f);

        GUIStyle titre = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        titre.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUI.Label(new Rect(x, y, l, 56), "CONTREBANDE TUNISIE", titre);
        if (OptionsJeu.Actuel.avecArgent)
        {
            GUIStyle dt = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            dt.normal.textColor = new Color(0.4f, 1f, 0.5f);
            GUI.Label(new Rect(x, y + 6, l, 40), Argent.Texte(Argent.Total), dt);
        }
        y += 54;
        GUIStyle sous = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        sous.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        GUI.Label(new Rect(x, y, l, 26), "Ben Guerdane  →  Sfax  -  livre tous tes bidons sans te faire prendre", sous);
        y += 36;

        GUIStyle rubrique = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        rubrique.normal.textColor = Color.white;

        // 1. Homme ou femme
        GUI.Label(new Rect(x + 4, y, l, 28), "1.  Qui conduit ?", rubrique);
        y += 30;
        int f = Choix(x, y, l, 56, new[]
        {
            "HOMME\n<size=13>chemise, pull sans manche, chechia</size>",
            "FEMME\n<size=13>jean, veste, foulard</size>",
        }, ApparenceVoiture.Femme ? 1 : 0);
        if ((f == 1) != ApparenceVoiture.Femme)
        {
            ApparenceVoiture.Femme = f == 1;
            if (apparence != null) apparence.ChangerChauffeur();
        }
        y += 66;

        // 2. La route
        GUI.Label(new Rect(x + 4, y, l, 28), "2.  Quelle route ?", rubrique);
        y += 30;
        string[] routes = new string[3];
        for (int i = 0; i < 3; i++)
            routes[i] = NomRoute(i).ToUpper() + "\n<size=13>" + descriptionsRoutes[i] + "</size>";
        Route = Choix(x, y, l, 56, routes, Route);
        y += 66;

        // 3. Le niveau
        GUI.Label(new Rect(x + 4, y, l, 28), "3.  Niveau  (gagne un niveau pour debloquer le suivant)", rubrique);
        y += 30;
        string[] niveaux = new string[3];
        bool[] bloques = new bool[3];
        for (int i = 0; i < 3; i++)
        {
            int n = i + 1;
            bloques[i] = n > NiveauDebloque;
            int meilleur = PlayerPrefs.GetInt("paie_route" + Route + "_niveau" + n, 0);
            niveaux[i] = "NIVEAU " + n + "  -  " + nomsNiveaux[n] + "\n<size=13>" +
                         (bloques[i] ? "BLOQUE : gagne le niveau " + i : (meilleur > 0 ? "meilleure paie : " + meilleur + " DT" : "police " + Mathf.RoundToInt(rapportPolice[n] * 100f) + " % de ta vitesse")) + "</size>";
        }
        Niveau = Choix(x, y, l, 56, niveaux, Niveau - 1, bloques) + 1;
        y += 66;

        // Acheter le niveau suivant avec son argent (sans avoir besoin de le gagner)
        if (OptionsJeu.Actuel.avecArgent && NiveauDebloque < 3)
        {
            int prix = OptionsJeu.Actuel.prixNiveau;
            GUIStyle achat = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
            Color bg = GUI.backgroundColor;
            GUI.backgroundColor = Argent.Total >= prix ? new Color(1f, 0.8f, 0.2f) : new Color(0.4f, 0.4f, 0.4f);
            if (GUI.Button(new Rect(x + l * 0.3f, y - 6, l * 0.4f, 30), "Acheter le niveau " + (NiveauDebloque + 1) + " : " + prix + " DT", achat))
            {
                if (Argent.Payer(prix)) { NiveauDebloque = NiveauDebloque + 1; PlayerPrefs.Save(); Message("Niveau " + NiveauDebloque + " debloque !", new Color(1f, 0.85f, 0.2f), 3f); }
                else Message("Pas assez d'argent : il te faut " + prix + " DT", new Color(1f, 0.4f, 0.3f), 3f);
            }
            GUI.backgroundColor = bg;
            y += 30;
        }

        // 4. Le depart
        GUI.Label(new Rect(x + 4, y, l, 28), "4.  Depart  (pour montrer directement une partie du trajet)", rubrique);
        y += 30;
        string[] departs = new string[nombreEtapes];
        for (int i = 0; i < nombreEtapes; i++)
        {
            string apres = i == 0 ? "introduction a " + generateur.depotDepart
                                  : "apres le barrage de " + generateur.etapesTrajet[i - 1].barrageFin;
            departs[i] = "ETAPE " + (i + 1) + "\n<size=13>" + apres + "</size>";
        }
        EtapeDepart = Choix(x, y, l, 56, departs, Mathf.Clamp(EtapeDepart, 1, nombreEtapes) - 1) + 1;
        y += 74;

        GUIStyle gros = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        Color avant = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.3f, 0.9f, 0.4f);
        if (GUI.Button(new Rect(x + l * 0.27f, y, l * 0.5f, 60), "▶  LANCER   [Entree]", gros)) Lancer();
        GUI.backgroundColor = new Color(0.65f, 0.35f, 1f);
        GUIStyle garage = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold, richText = true };
        if (GUI.Button(new Rect(x, y, l * 0.25f, 60), "GARAGE\n<size=12>personnaliser, cachette</size>", garage)) OuvrirGarage();
        GUI.backgroundColor = avant;
        y += 70;

        // Revoir la discussion de groupe de la derniere partie (et celle de la fin du jeu)
        bool storyDerniere = JournalPartie.Existe(false), storyFin = JournalPartie.Existe(true);
        float decalStory = 0f;
        if (storyDerniere || storyFin)
        {
            GUIStyle st = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            GUI.backgroundColor = new Color(1f, 0.45f, 0.55f);
            float ls = l * 0.24f;
            if (storyDerniere && GUI.Button(new Rect(x + l * 0.27f, y - 4, ls, 30), "DISCUSSION", st))
                OuvrirStory(JournalPartie.Charger(false), false);
            if (storyFin && GUI.Button(new Rect(x + l * 0.53f, y - 4, ls, 30), "DISCU. FIN", st))
                OuvrirStory(JournalPartie.Charger(true), false);
            if (storyFin && GUI.Button(new Rect(x + l * 0.79f, y - 4, l * 0.21f, 30), "GENERIQUE", st))
                LancerGenerique(JournalPartie.Charger(true), Etat.Menu);
            GUI.backgroundColor = avant;
            decalStory = 32f;
            y += decalStory;
        }

        // Pour la demonstration (professeur) : tout debloquer d'un coup
        if (NiveauDebloque < 3)
        {
            GUIStyle petit = new GUIStyle(GUI.skin.button) { fontSize = 13 };
            if (GUI.Button(new Rect(x + l * 0.8f + 6, y - 58 - decalStory, l * 0.2f - 10, 26), "Tout debloquer (demo)", petit))
            {
                NiveauDebloque = 3;
                PlayerPrefs.Save();
            }
        }

        GUIStyle aide = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        aide.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        if (Time.time < finMessage && message != "")
        {
            GUIStyle mm = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            mm.normal.textColor = couleurMessage;
            GUI.Label(new Rect(x, y + 40, l, 30), message, mm);
        }
        GUI.Label(new Rect(x, y, l, 40), "Barrage : passe a moins de 30 km/h (plus vite = poursuite). La police peut fouiller : cache la sel3a au GARAGE.\n" +
                                          "Le chef te paie a Sfax. Si la police t'arrete : amende et sel3a confisquee.", aide);
    }

    void PanneauFin()
    {
        bool avecStory = JournalPartie.Actuelle != null && OptionsJeu.Actuel.avecStoryFin;
        float l = 600f, h = avecStory ? 480f : 420f;
        Rect p = new Rect((Screen.width - l) / 2f, (Screen.height - h) / 2f, l, h);
        StyleUI.Panneau(p, StyleUI.A(StyleUI.Nuit, 0.93f));
        StyleUI.Rectangle(new Rect(p.x + 12f, p.y, p.width - 24f, 4f), ratee ? StyleUI.Rouge : StyleUI.Or);
        StyleUI.Cadre(p, StyleUI.A(StyleUI.Creme, 0.25f));
        try { ResultatsHeros(p); } catch (System.Exception e) { Debug.LogException(e); }   // le personnage et les deblocages

        GUIStyle titre = new GUIStyle(GUI.skin.label) { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        titre.normal.textColor = ratee ? new Color(0.95f, 0.25f, 0.2f) : new Color(0.3f, 0.95f, 0.4f);
        GUIStyle t = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        t.normal.textColor = Color.white;

        float y = p.y + 18;
        GUI.Label(new Rect(p.x, y, l, 50), ratee ? "MISSION RATEE" : "SEL3A LIVREE A SFAX !", titre);
        y += 56;

        if (ratee)
        {
            GUI.Label(new Rect(p.x + 10, y, l - 20, 56), raisonEchec, t); y += 60;
            if (OptionsJeu.Actuel.avecArgent)
            {
                GUI.Label(new Rect(p.x, y, l, 30), amende > 0 ? "Amende : -" + amende + " DT" : "Le chef ne paie rien cette fois.", t); y += 32;
                GUI.Label(new Rect(p.x, y, l, 30), "Ton argent : " + Argent.Texte(Argent.Total), t); y += 34;
            }
        }
        else
        {
            GUI.Label(new Rect(p.x, y, l, 28), NomRoute(Route) + "  -  Niveau " + Niveau, t); y += 30;
            GUI.Label(new Rect(p.x, y, l, 28), ApparenceVoiture.BIDONS_MAX + " bidons livres :  +" + gainBidons + " DT", t); y += 30;
            GUI.Label(new Rect(p.x, y, l, 28), "Bonus de la route (barrages, police semee) :  +" + gainBonus + " DT", t); y += 36;
            GUIStyle total = new GUIStyle(t) { fontSize = 28, fontStyle = FontStyle.Bold };
            total.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(p.x, y, l, 36), "LE CHEF TE PAIE : " + gainTotal + " DT", total); y += 40;
            if (OptionsJeu.Actuel.avecArgent) { GUI.Label(new Rect(p.x, y, l, 28), "Ton argent : " + Argent.Texte(Argent.Total), t); y += 30; }
            GUIStyle info = new GUIStyle(t) { fontSize = 18 };
            info.normal.textColor = new Color(1f, 0.85f, 0.3f);
            string texte = niveauDebloqueIci ? "Niveau " + (Niveau + 1) + " debloque !"
                         : (Niveau == 3 && EtapeDepart == 1 ? "Tu as fini le jeu : bravo !" : "Pour debloquer un niveau, fais le trajet complet (etape 1).");
            GUI.Label(new Rect(p.x, y, l, 28), texte, info);
        }

        // Boutons
        GUIStyle b = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        float bl = 175f, bh = 44f, by = p.yMax - bh - 18f;
        bool suivant = !ratee && niveauDebloqueIci;
        float largeurTotale = suivant ? 3 * bl + 2 * 12 : 2 * bl + 12;
        float bx = p.x + (l - largeurTotale) / 2f;
        if (suivant)
        {
            if (GUI.Button(new Rect(bx, by, bl, bh), "Niveau suivant (N)", b)) NiveauSuivant();
            bx += bl + 12;
        }
        if (GUI.Button(new Rect(bx, by, bl, bh), "Rejouer (Entree)", b)) Recharger(true);
        bx += bl + 12;
        if (GUI.Button(new Rect(bx, by, bl, bh), "Menu (Echap)", b)) Recharger(false);

        if (avecStory)
        {
            Color av = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.45f, 0.55f);
            GUIStyle bs = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(p.x + 60, by - bh - 12, l - 120, bh), "Revoir la discussion du groupe  (S)", bs))
                OuvrirStory(JournalPartie.Actuelle, true);
            GUI.backgroundColor = av;
        }
    }

    void JaugeArrestation()
    {
        float j = PoliceChasseur.Jauge;
        if (j <= 0.01f) return;
        float lj = 420f, hj = 26f;
        Rect fond = new Rect((Screen.width - lj) / 2f, 60f, lj, hj);
        Color avant = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(fond, Texture2D.whiteTexture);
        GUI.color = Color.Lerp(new Color(1f, 0.75f, 0.1f), new Color(0.9f, 0.05f, 0.05f), j);
        GUI.DrawTexture(new Rect(fond.x + 3, fond.y + 3, (lj - 6) * j, hj - 6), Texture2D.whiteTexture);
        GUI.color = avant;

        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        s.normal.textColor = new Color(0.9f, 0.05f, 0.05f);
        GUI.Label(new Rect(0, 22f, Screen.width, 36f), "LA POLICE TE COLLE !  ACCELERE POUR FUIR !", s);
    }

    static void Ombre(Rect r, string t, GUIStyle st)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st);
        st.normal.textColor = c;
        GUI.Label(r, t, st);
    }
}
