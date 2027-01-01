using UnityEngine;

// Contrebande Tunisie - les CASES A COCHER pour allumer ou eteindre chaque idee du jeu.
// Ce composant est ajoute tout seul sur l'objet GenerateurRoutes quand tu cliques "Generer les routes".
// Clique sur GenerateurRoutes dans la Hierarchy : les cases sont dans l'Inspector, sous "Options Jeu".
// Les nouvelles idees viendront ici, chacune avec sa case.
public class OptionsJeu : MonoBehaviour
{
    [Header("Graphismes (touche G en jeu = changer la qualite)")]
    public bool graphismesHD = true;                       // decoche = l'ancien rendu, sans les effets
    public QualiteGraphismes qualiteGraphismes = QualiteGraphismes.Haute;   // Basse si ton PC rame, Ultra si il est puissant
    public Ambiance ambiance = Ambiance.Auto;              // Auto = selon la mission (1 aube, 2 journee, 3 fin d'apres-midi). Ou choisis : Aube, Jour, FinApresMidi, Nuit
    public bool cielCoucherDeSoleil = true;                // ciel dessine par le jeu (degrade, soleil, nuages). Decoche = ciel simple de Unity
    public bool soleilDeCote = true;                       // soleil a droite : scene bien eclairee. Decoche = soleil en face (contre-jour, plus sombre)
    [Range(0f, 2f)] public float forceCouleurs = 1f;       // reglage de l'image (contraste, chaleur) : 0 = brut, 1 = naturel (conseille), 2 = plus marque
    [Range(-1f, 1f)] public float luminosite = 0f;         // image plus sombre (-) ou plus claire (+)
    [Range(0f, 2f)] public float forceBloom = 1f;          // le halo autour du soleil et des lumieres
    [Range(0f, 2f)] public float brouillard = 1f;          // 0 = pas de brume, 1 = normal, 2 = beaucoup
    public bool flouLointain = true;                       // profondeur de champ : le lointain est doux (Haute et Ultra)
    public bool flouDeVitesse = true;                      // flou quand tu vas vite (Ultra seulement)
    public bool materiauxRealistes = true;                 // le sable et les murs ne brillent plus comme du plastique
    public bool texturesProcedurales = true;               // grain du sable, asphalte, crepi des murs, tole... (calcule au lancement, rien a telecharger)

    [Header("Argent")]
    public bool avecArgent = true;           // dinars, garage payant, niveaux a acheter
    public int prixNiveau = 150;             // prix pour debloquer un niveau sans le gagner
    public int dinarsParBidon = 5;           // paye par le chef pour chaque bidon livre
    public int amendeArrestation = 30;       // si la police t'arrete

    [Header("Voiture du joueur")]
    [Range(0.5f, 1.2f)] public float vitesseVoiture = 0.8f;       // 1 = 120 km/h (ancien), 0.8 = 96 km/h, 0.7 = 84 km/h
    [Range(0.5f, 1.2f)] public float accelerationVoiture = 0.8f;  // plus petit = la voiture prend sa vitesse plus doucement

    [Header("Police")]
    [Range(0.5f, 1.2f)] public float vitessePolice = 1f;   // 0.7 = police plus lente, 1.2 = plus rapide
    public bool avecPoliceGaree = true;    // decoche = seulement la police des barrages
    [Range(0f, 1f)] public float proportionPoliceGaree = 0.4f;   // 0.4 = on garde 4 voitures de police garees sur 10 (1 = toutes)
    public TypePolice typePolice = TypePolice.Melange;
    public bool avecControlePolice = true;   // au 1er barrage : controle, Zgaw a peur et s'enfuit (scene)

    [Header("Route amusante")]
    public bool avecTremplins = false;       // (supprimes : ne fait plus rien)
    public bool avecRaccourcis = true;       // couper les virages par le sable
    public bool avecAnimaux = true;          // chevre tetue, troupeau, ane
    public bool avecCamionPasteques = true;  // camion tres lent a doubler
    public bool avecPolicierQuiDort = true;  // Zzz... ne klaxonne pas a cote !

    [Header("Cachette (garage)")]
    public bool avecFouille = true;                            // decoche = la police ne fouille jamais
    [Range(0f, 1f)] public float fouilleSansCachette = 0.35f;  // chance que la police voie la sel3a au barrage
    [Range(0f, 1f)] public float fouilleBache = 0.15f;         // avec la BACHE
    [Range(0f, 1f)] public float fouilleDoubleFond = 0.04f;    // avec le DOUBLE FOND

    [Header("Pannes")]
    public bool avecPannes = true;
    public int prixReparation = 40;
    [Range(0f, 1f)] public float chancePanne = 0.6f;   // chance d'avoir une panne pendant une partie

    [Header("Musique")]
    public bool avecMusique = true;                        // decoche = pas de musique du tout
    [Range(0f, 1f)] public float volumeMusique = 0.5f;     // 0 = muet, 1 = tres fort
    public bool musiquePoursuite = true;                   // musique rapide quand la police te suit

    [Header("Introduction")]
    public bool introCourte = true;                        // la nouvelle intro (25 s, facon film). Decoche = l'ancienne intro au the

    public string nomChauffeur = "Zgaw";                 // le nom du chauffeur dans l'intro et au controle de police

    [Header("Ami bavard")]
    public bool avecAmi = true;                            // l'ami assis a cote parle pendant la course
    public string nomAmi = "Hamma";

    [Header("Generique de fin")]
    public string auteurJeu = "Aya";                       // "Un jeu de ..."
    public string[] creditsMusique = { };                  // ex : "Musique du menu : (titre de ta chanson)"
    public string[] remerciements = { "Ma famille", "Mes amis", "Mes professeurs", "Ben Guerdane et Sfax" };

    [Header("Discussion de groupe des contrebandiers (debut et fin)")]
    public bool avecStoryFin = true;                       // decoche = pas de cinematique ni de discussion (ancien ecran de fin)
    public bool avecStoryDebut = true;                     // la discussion du debut (les nouvelles infos), avant l'introduction
    public string texteStoryDebut = "cc les babies, tw inchallah bech netwaklou 3ala allah";   // ton message dans le groupe
    public string[] membresGroupe =                        // 0 = le chef, 1 = le guetteur, 2 = l'ami, puis les autres
    {
        "El Chef", "Lassa3 (3assas)", "Hamma", "Nouri", "Sami Mareth",
    };
    [HideInInspector] public string pseudoStory = "harba_tn";   // (ancien, plus utilise)
    [HideInInspector] public string[] amisStory = { };          // (ancien, plus utilise)

    public enum TypePolice { Melange, Police, GardeNationale }
    public enum QualiteGraphismes { Basse, Moyenne, Haute, Ultra }
    public enum Ambiance { Auto, Aube, Jour, FinApresMidi, Nuit }

    static OptionsJeu instance;

    // Les reglages actuels (si le composant n'existe pas : tout est allume, valeurs par defaut)
    public static OptionsJeu Actuel
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<OptionsJeu>();
            if (instance == null)
            {
                GameObject go = new GameObject("Options du jeu");
                instance = go.AddComponent<OptionsJeu>();
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { instance = null; }
}
