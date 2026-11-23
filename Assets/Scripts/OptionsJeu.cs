using UnityEngine;

// Contrebande Tunisie - les CASES A COCHER pour allumer ou eteindre chaque idee du jeu.
// Ce composant est ajoute tout seul sur l'objet GenerateurRoutes quand tu cliques "Generer les routes".
// Clique sur GenerateurRoutes dans la Hierarchy : les cases sont dans l'Inspector, sous "Options Jeu".
// Les nouvelles idees viendront ici, chacune avec sa case.
public class OptionsJeu : MonoBehaviour
{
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
    public bool avecControlePolice = true;   // au 1er barrage : controle, Ba5ano a peur et s'enfuit (scene)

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

    public string nomChauffeur = "Ba5ano";                 // le nom du chauffeur dans l'intro et au controle de police

    [Header("Ami bavard")]
    public bool avecAmi = true;                            // l'ami assis a cote parle pendant la course
    public string nomAmi = "Hamma";

    [Header("Generique de fin")]
    public string auteurJeu = "Aya ziedi chayma houch ";                       // "Un jeu de ..."
    public string[] creditsMusique = { };                  // ex : "Musique du menu : (titre de ta chanson)"
    public string[] remerciements = { "Ma famille", "Mes amis", "Mes professeurs", "Ben Guerdane et Sfax" };

    [Header("Discussion de groupe des contrebandiers (debut et fin)")]
    public bool avecStoryFin = true;                       // decoche = pas de cinematique ni de discussion (ancien ecran de fin)
    public bool avecStoryDebut = true;                     // la discussion du debut (les nouvelles infos), avant l'introduction
    public string texteStoryDebut = "ey ya jme3a rabi yjibna fel sweb ";   // ton message dans le groupe
    public string[] membresGroupe =                        // 0 = le chef, 1 = le guetteur, 2 = l'ami, puis les autres
    {
        "capo", "serpent", "Hamma", "Nouri", "zarga",
    };
    [HideInInspector] public string pseudoStory = "win el harba_tn";   // (ancien, plus utilise)
    [HideInInspector] public string[] amisStory = { };          // (ancien, plus utilise)

    public enum TypePolice { Melange, Police, GardeNationale }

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
