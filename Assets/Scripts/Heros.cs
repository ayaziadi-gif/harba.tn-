using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - les PERSONNAGES JOUABLES (fiches, deblocage, sauvegarde, atouts, repliques)
// 6 personnages : Zgaw (au depart), Ba5ana, Mehdi "El Flech", Rym, Khalti Mongia, 3am Hedi.
// - Chaque livraison reussie a Sfax compte. Les personnages se debloquent selon le nombre de livraisons
//   (ou le niveau 3 gagne pour 3am Hedi).
// - Le personnage choisi conduit le pick-up, joue l'intro, parle pendant la mission (en derja)
//   et a un ATOUT reel dans le jeu (paie, police, fouille...).
// - Tout est sauvegarde (PlayerPrefs) : on retrouve ses personnages a la prochaine partie.
// Rien a placer dans la scene.
public static class Heros
{
    // ------------------------------------------------------------------ Apparence (lue par ModeleHeros)

    public enum Cheveux { Courts, Degrade, Longs, Chignon, Blancs, Caches }
    public enum Coiffe { Aucune, Chechia, Casquette, Foulard, Turban, Bandeau }
    public enum Haut { ChemiseGilet, Survetement, Jebba, VesteBrodee, TshirtChemise, Sefseri, Blouse, Blouson }
    public enum Bas { Pantalon, Jean, Survetement, Sarouel, JupeLongue, Fouta }
    public enum Chaussures { Mocassins, Baskets, Balgha, Ballerines, Sandales }
    public enum Demarche { Frimeur, Assuree, Sautillante, Dynamique, Dandinante, Canne }

    [System.Flags]
    public enum Accessoire
    {
        Aucun = 0, LunettesSoleil = 1, LunettesTete = 2, Lunettes = 4, ChaineOr = 8, Boucles = 16,
        Collier = 32, SacCuir = 64, Banane = 128, Canne = 256, Tasbi7 = 512, CureDent = 1024,
        Ecouteurs = 2048, Bracelets = 4096, Couffin = 8192, Montre = 16384, ChaineArgent = 32768,
        Kofiya = 65536,   // le foulard noir et blanc sur les epaules (dessine sur les personnages realistes)
    }

    [System.Serializable]
    public class Look
    {
        public Color peau = new Color(0.72f, 0.52f, 0.38f);
        public Cheveux cheveux = Cheveux.Courts;
        public Color couleurCheveux = new Color(0.10f, 0.07f, 0.05f);
        public Coiffe coiffe = Coiffe.Aucune;
        public Color couleurCoiffe = new Color(0.75f, 0.08f, 0.08f);
        public Haut haut = Haut.ChemiseGilet;
        public Color haut1 = Color.white;      // couleur principale du haut
        public Color haut2 = Color.gray;       // seconde couleur (gilet, bandes, chemise ouverte...)
        public Color motif = new Color(0.85f, 0.65f, 0.2f);   // broderies, bordures
        public Bas bas = Bas.Pantalon;
        public Color couleurBas = new Color(0.2f, 0.2f, 0.26f);
        public Chaussures chaussures = Chaussures.Mocassins;
        public Color couleurChaussures = new Color(0.06f, 0.05f, 0.05f);
        public Accessoire accessoires = Accessoire.Aucun;
        public bool moustache, barbe, rougeLevres, harkous, rides, sourcilsEpais;
        public bool barbeCourte;     // barbe de 3 jours
        public float largeur = 1f;   // epaules
        public float taille = 1f;    // hauteur
        public float ventre = 0f;    // 0 a 1

        public Look Copie() { return (Look)MemberwiseClone(); }
        public bool A(Accessoire a) { return (accessoires & a) != 0; }
    }

    // ------------------------------------------------------------------ Moments ou le personnage parle

    public enum Moment { Menu, Depart, BarragePasse, BarrageForce, Poursuite, Semee, Victoire, Defaite, Deblocage, Choix, Fouille }

    public enum Atout { Tchatche, Charme, Insaisissable, Debrouillarde, Negociatrice, VieuxRenard }

    public class Fiche
    {
        public string id, nom, titre, age, origine, personnalite, histoire, phrase;
        public bool femme;
        public Atout atout;
        public string atoutNom, atoutTexte;
        public int livraisonsRequises;     // 0 = disponible des le debut
        public bool requiertNiveau3;       // debloque en gagnant le niveau 3 (trajet complet)
        public int niveauRequis;           // > 0 : debloque quand ce NIVEAU est debloque (la nouvelle regle)
        public Color theme;                // couleur des cartes
        public Demarche demarche;
        public Look look;
        public Dictionary<Moment, string[]> repliques = new Dictionary<Moment, string[]>();

        public string Condition
        {
            get
            {
                if (niveauRequis > 1) return "Debloque le NIVEAU " + niveauRequis;
                if (niveauRequis == 1) return "Disponible des le debut";
                if (requiertNiveau3) return "Gagne le NIVEAU 3 (trajet complet, etape 1 -> Sfax)";
                if (livraisonsRequises <= 0) return "Disponible des le debut";
                return "Reussis " + livraisonsRequises + " livraison" + (livraisonsRequises > 1 ? "s" : "") + " a Sfax";
            }
        }

        // 0 a 1 : ou en est le joueur pour debloquer ce personnage
        public float Progression
        {
            get
            {
                if (Debloque(this)) return 1f;
                if (niveauRequis > 1) return Mathf.Clamp01((NiveauActuel - 1) / (float)(niveauRequis - 1));
                if (requiertNiveau3) return PlayerPrefs.GetInt("heros_niveau3_gagne", 0) == 1 ? 1f : Mathf.Clamp01((PlayerPrefs.GetInt("niveau_debloque", 1) - 1) / 3f);
                return Mathf.Clamp01(Livraisons / (float)Mathf.Max(1, livraisonsRequises));
            }
        }

        public string TexteProgression
        {
            get
            {
                if (Debloque(this)) return "DEBLOQUE";
                if (niveauRequis > 1) return "Niveau " + NiveauActuel + " / " + niveauRequis;
                if (requiertNiveau3) return "Niveau 3 pas encore gagne";
                return Mathf.Min(Livraisons, livraisonsRequises) + " / " + livraisonsRequises + " livraisons";
            }
        }

        public Fiche Clone() { return (Fiche)MemberwiseClone(); }

        public string Dire(Moment m)
        {
            string[] t;
            if (!repliques.TryGetValue(m, out t) || t == null || t.Length == 0) return "";
            return t[Random.Range(0, t.Length)];
        }
    }

    // ------------------------------------------------------------------ La liste

    static List<Fiche> tous;
    public static List<Fiche> Tous { get { if (tous == null) { Creer(); Reorganiser(); } return tous; } }

    // Le niveau le plus haut debloque (meme cle que GestionMissions)
    public static int NiveauActuel { get { return Mathf.Clamp(PlayerPrefs.GetInt("niveau_debloque", 1), 1, 3); } }

    // LES 5 PERSONNAGES (demande d'aya) : Zgaw, Ba5ana, Ba5ano, Zarga, Serpent.
    // Pas de titre, pas d'histoire, pas d'atout ecrit : ils sont bloques, et se debloquent avec les niveaux :
    //   niveau 1 : Zgaw     niveau 2 : Ba5ana + Ba5ano     niveau 3 : Zarga + Serpent
    static void Reorganiser()
    {
        Fiche zgaw = Trouver("ba5ano"), ba5ana = Trouver("ba5ana"), mehdi = Trouver("mehdi"), rym = Trouver("rym"), hedi = Trouver("hedi");
        List<Fiche> l = new List<Fiche>();
        if (zgaw != null) { zgaw.niveauRequis = 1; l.Add(zgaw); }
        if (ba5ana != null) { ba5ana.niveauRequis = 2; l.Add(ba5ana); }
        if (mehdi != null)
        {
            // Ba5ano : jeune, barbe de 3 jours (il garde les repliques de Mehdi)
            Fiche f = Copier(mehdi, "ba5an", "Ba5ano", 2, new Color(0.30f, 0.65f, 0.95f), Demarche.Sautillante);
            f.look.barbeCourte = true;
            l.Add(f);
        }
        if (hedi != null && mehdi != null)
        {
            // Zarga : peau plus foncee, carrure large, calme
            Fiche f = Copier(hedi, "zarga", "Zarga", 3, new Color(0.25f, 0.55f, 0.85f), Demarche.Frimeur);
            f.look = mehdi.look.Copie();
            f.look.peau = new Color(0.45f, 0.31f, 0.22f);
            f.look.barbeCourte = true; f.look.moustache = false; f.look.barbe = false;
            f.look.largeur = 1.15f; f.look.taille = 1.04f; f.look.ventre = 0f;
            f.look.accessoires = Accessoire.Aucun;
            l.Add(f);
        }
        if (rym != null && mehdi != null)
        {
            // Serpent : mince, rapide, moustache fine
            Fiche f = Copier(rym, "serpent", "Serpent", 3, new Color(0.35f, 0.80f, 0.40f), Demarche.Dynamique);
            f.look = mehdi.look.Copie();
            f.look.peau = new Color(0.70f, 0.52f, 0.40f);
            f.look.cheveux = Cheveux.Degrade; f.look.moustache = true; f.look.sourcilsEpais = true;
            f.look.largeur = 0.95f; f.look.taille = 1.06f; f.look.ventre = 0f;
            l.Add(f);
        }
        foreach (Fiche f in l)
        {
            f.titre = ""; f.age = ""; f.origine = ""; f.personnalite = ""; f.histoire = ""; f.phrase = "";
            f.atoutNom = ""; f.atoutTexte = "";
            f.livraisonsRequises = 0; f.requiertNiveau3 = false;
        }
        tous = l;
    }

    static Fiche Copier(Fiche source, string id, string nom, int niveau, Color theme, Demarche d)
    {
        Fiche f = source.Clone();
        f.id = id; f.nom = nom; f.niveauRequis = niveau; f.theme = theme; f.demarche = d;
        f.femme = false;
        f.look = source.look.Copie();
        f.repliques = new Dictionary<Moment, string[]>(source.repliques);
        return f;
    }

    public static Fiche Trouver(string id)
    {
        foreach (Fiche f in Tous) if (f.id == id) return f;
        return null;
    }

    public static int Index(Fiche f) { return Tous.IndexOf(f); }

    // ------------------------------------------------------------------ Sauvegarde

    public static int Livraisons
    {
        get { return PlayerPrefs.GetInt("heros_livraisons", 0); }
        private set { PlayerPrefs.SetInt("heros_livraisons", value); }
    }

    public static bool Debloque(Fiche f)
    {
        if (f == null) return false;
        if (f.niveauRequis > 0) return NiveauActuel >= f.niveauRequis;
        if (f.livraisonsRequises <= 0 && !f.requiertNiveau3) return true;
        return PlayerPrefs.GetInt("heros_ok_" + f.id, 0) == 1;
    }

    public static int NombreDebloques
    {
        get { int n = 0; foreach (Fiche f in Tous) if (Debloque(f)) n++; return n; }
    }

    // Le personnage choisi (s'il n'est pas debloque : Zgaw)
    public static Fiche Choisi
    {
        get
        {
            Fiche f = Trouver(PlayerPrefs.GetString("heros_choisi", "ba5ano"));
            if (f == null || !Debloque(f)) f = Tous[0];
            return f;
        }
    }

    public static void Choisir(Fiche f)
    {
        if (f == null || !Debloque(f)) return;
        PlayerPrefs.SetString("heros_choisi", f.id);
        ApparenceVoiture.Femme = f.femme;   // l'ancienne intro et les autres scripts restent coherents
        PlayerPrefs.Save();
    }

    // Le nom utilise dans l'intro, le controle de police et la discussion de groupe
    public static string NomHistoire
    {
        get
        {
            Fiche f = Choisi;
            if (f.id == "ba5ano")
            {
                string n = OptionsJeu.Actuel.nomChauffeur;
                // (ancienne scene : le champ garde peut-etre encore "Ba5ano" -> on affiche Zgaw)
                return (string.IsNullOrEmpty(n) || n == "Ba5ano") ? "Zgaw" : n;
            }
            return f.nom;
        }
    }

    // Les personnages debloques mais pas encore presentes (cinematique de deblocage au menu)
    public static List<Fiche> APresenter()
    {
        List<Fiche> l = new List<Fiche>();
        if (l.Count == 0) return l;   // plus de cinematique de deblocage : le personnage est juste debloque
        string s = PlayerPrefs.GetString("heros_a_presenter", "");
        foreach (string id in s.Split(','))
        {
            Fiche f = Trouver(id);
            if (f != null && !l.Contains(f)) l.Add(f);
        }
        return l;
    }

    public static void Presente(Fiche f)
    {
        List<string> reste = new List<string>();
        foreach (Fiche a in APresenter()) if (a != f) reste.Add(a.id);
        PlayerPrefs.SetString("heros_a_presenter", string.Join(",", reste.ToArray()));
        PlayerPrefs.Save();
    }

    static List<Fiche> Debloquer(Fiche f, List<Fiche> nouveaux)
    {
        if (f == null || Debloque(f)) return nouveaux;
        PlayerPrefs.SetInt("heros_ok_" + f.id, 1);
        string s = PlayerPrefs.GetString("heros_a_presenter", "");
        PlayerPrefs.SetString("heros_a_presenter", string.IsNullOrEmpty(s) ? f.id : s + "," + f.id);
        nouveaux.Add(f);
        return nouveaux;
    }

    // Appele par GestionMissions quand la sel3a est livree a Sfax. Renvoie les nouveaux personnages.
    public static List<Fiche> LivraisonReussie(int niveau, bool trajetComplet)
    {
        Livraisons = Livraisons + 1;
        if (niveau >= 3 && trajetComplet) PlayerPrefs.SetInt("heros_niveau3_gagne", 1);
        List<Fiche> nouveaux = Verifier();
        PlayerPrefs.Save();
        return nouveaux;
    }

    public static List<Fiche> Verifier()
    {
        List<Fiche> nouveaux = new List<Fiche>();
        foreach (Fiche f in Tous)
        {
            if (Debloque(f)) continue;
            bool ok = f.requiertNiveau3 ? PlayerPrefs.GetInt("heros_niveau3_gagne", 0) == 1
                                        : Livraisons >= f.livraisonsRequises;
            if (ok) Debloquer(f, nouveaux);
        }
        return nouveaux;
    }

    // Pour la demonstration (professeur) : tout debloquer d'un coup
    public static void ToutDebloquer()
    {
        List<Fiche> n = new List<Fiche>();
        foreach (Fiche f in Tous) Debloquer(f, n);
        PlayerPrefs.SetInt("niveau_debloque", 3);
        PlayerPrefs.Save();
    }

    // Pour tester la progression depuis le debut (Galerie : MAJ + R)
    public static void RemettreAZero()
    {
        foreach (Fiche f in Tous) PlayerPrefs.DeleteKey("heros_ok_" + f.id);
        PlayerPrefs.DeleteKey("heros_livraisons");
        PlayerPrefs.DeleteKey("heros_niveau3_gagne");
        PlayerPrefs.DeleteKey("heros_a_presenter");
        PlayerPrefs.SetString("heros_choisi", "ba5ano");
        ApparenceVoiture.Femme = false;
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ Les ATOUTS (lus pendant la partie)

    static bool AAtout(Atout a) { return Choisi.atout == a; }
    // Controle passe calmement : points multiplies (Zgaw : la tchatche)
    public static float FacteurControle { get { return AAtout(Atout.Tchatche) ? 2f : 1f; } }
    // Chance d'etre fouille au barrage (Ba5ana : le charme et l'aplomb)
    public static float FacteurFouille { get { return AAtout(Atout.Charme) ? 0.5f : 1f; } }
    // Vitesse de la jauge d'arrestation (Mehdi : insaisissable)
    public static float FacteurJauge { get { return AAtout(Atout.Insaisissable) ? 0.7f : 1f; } }
    // Bonus de la route (Rym : debrouillarde)
    public static float FacteurBonusRoute { get { return AAtout(Atout.Debrouillarde) ? 1.5f : 1f; } }
    // Paie des bidons (Khalti Mongia : negociatrice)
    public static float FacteurBidons { get { return AAtout(Atout.Negociatrice) ? 1.25f : 1f; } }
    // Vitesse de la police (3am Hedi : il connait les raccourcis)
    public static float FacteurPolice { get { return AAtout(Atout.VieuxRenard) ? 0.9f : 1f; } }

    // ------------------------------------------------------------------ Creation des fiches

    static void R(Fiche f, Moment m, params string[] t) { f.repliques[m] = t; }

    static void Creer()
    {
        tous = new List<Fiche>();

        // ============================================================ 1. ZGAW, l'homme ba5an
        Fiche f = new Fiche
        {
            id = "ba5ano", nom = "Zgaw", titre = "L'HOMME BA5AN", age = "35 ans", origine = "Ben Guerdane",
            personnalite = "Frimeur, provocateur, sur de lui... et toujours une excuse prete.",
            histoire = "Le roi autoproclame de la route Ben Guerdane - Sfax. Blouson en daim, barbe de trois jours, " +
                       "regard de cinema : il dit qu'il n'a jamais ete arrete. Personne n'a jamais verifie.",
            phrase = "Ena ? Ena el 7arba bidha. Chkoun ysou9 kifi ? 7ad.",
            femme = false, atout = Atout.Tchatche, atoutNom = "LA TCHATCHE",
            atoutTexte = "Barrage passe calmement : bonus x2 (il parle, le policier rigole).",
            livraisonsRequises = 0, theme = new Color(0.95f, 0.72f, 0.18f), demarche = Demarche.Frimeur,
            look = new Look
            {
                // Le look de la photo envoyee par aya : cheveux courts bruns, barbe de 3 jours,
                // blouson en daim marron sur une chemise bleu nuit, jean, carrure d'athlete.
                peau = new Color(0.74f, 0.56f, 0.43f), cheveux = Cheveux.Courts, couleurCheveux = new Color(0.17f, 0.12f, 0.09f),
                coiffe = Coiffe.Aucune, couleurCoiffe = new Color(0.75f, 0.08f, 0.08f),
                haut = Haut.Blouson, haut1 = new Color(0.50f, 0.30f, 0.16f), haut2 = new Color(0.10f, 0.12f, 0.20f),
                bas = Bas.Jean, couleurBas = new Color(0.17f, 0.19f, 0.26f),
                chaussures = Chaussures.Mocassins, couleurChaussures = new Color(0.22f, 0.13f, 0.07f),
                accessoires = Accessoire.Montre,
                barbeCourte = true, sourcilsEpais = true, largeur = 1.14f, taille = 1.03f, ventre = 0f,
            },
        };
        R(f, Moment.Menu, "Chbikom tghoro 3liya ? Normal, el beaute.",
                          "El karhba hedhi, ki nchedha ena, tetbaddel.",
                          "El police ? Ya5i ya3rfouni... w y5afou.",
                          "Ena ma nestannech 7ad. El 7ad yestannani ena.");
        R(f, Moment.Depart, "Yalla, chouf el m3allem kifech ya5dem.", "Bismillah... w 5alli el 7akem yestanna.");
        R(f, Moment.BarragePasse, "Sa7a ya chef, el familia labes ? Yalla bslema.", "Chfamma ? Ena wlid el 7ouma, ya chef.");
        R(f, Moment.BarrageForce, "Bye bye ya 7akem, 3andi rendez-vous !", "Taw yetfakrouni... ama mouch taw.");
        R(f, Moment.Poursuite, "Ya5i 3aychin 3la dhahri ? Jibouni ken tnajmou !", "Zid zid... el m3allem ma yetchedch.");
        R(f, Moment.Semee, "Kima dima. Ena el m3allem.", "Mchaw ! 9oulelhom Zgaw fet.");
        R(f, Moment.Victoire, "9oultelkom ! Ena el m3allem w ena el ra2is !", "Sfax tefra7 bia, ya jma3a !");
        R(f, Moment.Defaite, "Ma3leha... el ghalta 3al karhba, mouch 3liya.", "Hedhi ghaltet el GPS, mouch ana.");
        R(f, Moment.Choix, "Rje3 el m3allem !");
        R(f, Moment.Deblocage, "Ena hna mel louel, ya sahbi.");
        R(f, Moment.Fouille, "Hedha ? Hedha mouch mte3i, wallah !");
        tous.Add(f);

        // ============================================================ 2. BA5ANA, la femme ba5ana
        f = new Fiche
        {
            id = "ba5ana", nom = "Ba5ana", titre = "LA FEMME BA5ANA", age = "32 ans", origine = "Medenine",
            personnalite = "Audacieuse, expressive, la repartie la plus rapide du sud.",
            histoire = "Elle a appris a conduire dans les pistes du desert avec son pere. Elle dit que Zgaw " +
                       "lui doit tout, lui dit le contraire. Turban noue, creoles en or et veste brodee : elle ne passe pas inapercue.",
            phrase = "Chkoun 9allek ennsa ma ysou9ouch ? Ija o9e3ed jnebi w chouf.",
            femme = true, atout = Atout.Charme, atoutNom = "L'APLOMB",
            atoutTexte = "Au barrage, 2 fois moins de chance d'etre fouillee.",
            livraisonsRequises = 1, theme = new Color(0.90f, 0.25f, 0.30f), demarche = Demarche.Assuree,
            look = new Look
            {
                peau = new Color(0.74f, 0.54f, 0.40f), cheveux = Cheveux.Caches, coiffe = Coiffe.Turban,
                couleurCoiffe = new Color(0.86f, 0.36f, 0.12f),
                haut = Haut.VesteBrodee, haut1 = new Color(0.20f, 0.33f, 0.58f), haut2 = new Color(0.95f, 0.93f, 0.88f),
                motif = new Color(0.92f, 0.70f, 0.20f),
                bas = Bas.Jean, couleurBas = new Color(0.08f, 0.08f, 0.10f),
                chaussures = Chaussures.Baskets, couleurChaussures = new Color(0.95f, 0.95f, 0.95f),
                accessoires = Accessoire.Boucles | Accessoire.LunettesTete | Accessoire.Bracelets | Accessoire.SacCuir,
                rougeLevres = true, largeur = 0.92f, taille = 0.97f,
            },
        };
        R(f, Moment.Menu, "Ena mouch ba5ana... ena 3andi caractere. Famma far9.",
                          "Zgaw m3allem ? Hhhh, ya rabbi a3tina el sabr.",
                          "Taw nwarrikom kifech tetsou9 el karhba.",
                          "Rak tchouf fiya barcha... na3ref, na3ref.");
        R(f, Moment.Depart, "Yalla ya l7lowa, el sel3a lazemha toussel.", "Hezz rassek, Sfax testanna fina.");
        R(f, Moment.BarragePasse, "Sbe7 el 5ir ya chef ! Rabbi y3inkom 3al 5edma.", "Bslema ya 5ouya, yarja3lek el 5ir.");
        R(f, Moment.BarrageForce, "Samma7ni ya chef, ena m3attla ! Bye !", "Mouch ellila, ya 7akem !");
        R(f, Moment.Poursuite, "Ya rabbi ! 9addech min karhba wra mra wa7da ? 3ib !", "Zid ! El ba5ana ma tetchedch.");
        R(f, Moment.Semee, "Hhhh, mchaw ychemmou fel rih.", "Ba5ana 1, police 0.");
        R(f, Moment.Victoire, "Ya3tik essa77a ya Ba5ana ! Kima dima.", "Chkoun el ba5ana ? Ena el ba5ana !");
        R(f, Moment.Defaite, "Ya 7asra... ama nraja3 a9wa.", "Hedhi mouch ghalti, hedhi ghaltet el triq.");
        R(f, Moment.Choix, "Yalla, 5alli el m3allma tsou9.");
        R(f, Moment.Deblocage, "Ahla ahla ! Taw tebda el 7kaya el s7i7a.");
        R(f, Moment.Fouille, "Bidouna ? Haw zit zitouna lel 3ers, ya chef !");
        tous.Add(f);

        // ============================================================ 3. MEHDI "EL FLECH", le jeune urbain
        f = new Fiche
        {
            id = "mehdi", nom = "Mehdi El Flech", titre = "LE JEUNE DE LA CITE", age = "22 ans", origine = "Tunis",
            personnalite = "Audacieux, impatient, fan de vitesse et de musique a fond.",
            histoire = "On l'appelle El Flech parce qu'il a perdu son permis... a velo. Survetement aux couleurs " +
                       "du drapeau, casquette a l'envers, banane en bandouliere : il veut prouver aux anciens qu'il est le plus rapide.",
            phrase = "Ya m3allem, 3tini el volant w 5alli el ba9i 3liya.",
            femme = false, atout = Atout.Insaisissable, atoutNom = "INSAISISSABLE",
            atoutTexte = "La police met 30 % plus de temps a l'arreter.",
            livraisonsRequises = 2, theme = new Color(0.20f, 0.75f, 0.95f), demarche = Demarche.Sautillante,
            look = new Look
            {
                peau = new Color(0.68f, 0.48f, 0.34f), cheveux = Cheveux.Degrade, coiffe = Coiffe.Casquette,
                couleurCoiffe = new Color(0.80f, 0.10f, 0.12f),
                haut = Haut.Survetement, haut1 = new Color(0.07f, 0.07f, 0.09f), haut2 = new Color(0.85f, 0.10f, 0.12f),
                motif = new Color(0.95f, 0.95f, 0.95f),
                bas = Bas.Survetement, couleurBas = new Color(0.07f, 0.07f, 0.09f),
                chaussures = Chaussures.Baskets, couleurChaussures = new Color(0.96f, 0.96f, 0.96f),
                accessoires = Accessoire.Banane | Accessoire.ChaineArgent | Accessoire.Ecouteurs,
                largeur = 0.96f, taille = 1.02f,
            },
        };
        R(f, Moment.Menu, "Brrr... el karhba hedhi tejri wala le ?",
                          "3andi playlist mta3 el poursuite, 7adhra.",
                          "Ommi t7ebni 9a3ed fel dar... ama ma3rfetch.",
                          "Yalla ya jma3a, nemchiw wala le ?");
        R(f, Moment.Depart, "Yalla, jibha ! Full gaz.", "Ma t5afch ya sahbi, El Flech m3ak.");
        R(f, Moment.BarragePasse, "Bonsoir ya chef... ena talib, nemchi lel fac.", "3aychek ya chef, ma3andi chay, jure.");
        R(f, Moment.BarrageForce, "Flech ! Ma chafounich 7atta !", "Hhh, ma la7a9tech tchouf el plaque ya chef !");
        R(f, Moment.Poursuite, "Wa9t el adrenaline ! Waaaa !", "Tbaddel el vitesse ? Ena deja fel 5.");
        R(f, Moment.Semee, "Ma la7a9ounich, normal.", "GG ya bolice, el marra jeya.");
        R(f, Moment.Victoire, "Haaa ! Flech ! Sfax fi zero wa9t !", "El 7ouma kollha bech t7ki 3liya.");
        R(f, Moment.Defaite, "Ya5i 7chouma... ama nraja3.", "Ommi bech t9atelni ki ta3ref.");
        R(f, Moment.Choix, "Ya rabbi, ena el chauffeur ? Ya3tik essa77a !");
        R(f, Moment.Deblocage, "Ya m3allem ! Taw El Flech da5el lel game !");
        R(f, Moment.Fouille, "Hedhom ? Hedhom bidounet ommi, ya chef !");
        tous.Add(f);

        // ============================================================ 4. RYM, la jeune fille
        f = new Fiche
        {
            id = "rym", nom = "Rym", titre = "L'ETUDIANTE PRESSEE", age = "20 ans", origine = "Sfax",
            personnalite = "Dynamique, maligne, organise tout... sauf son sommeil.",
            histoire = "Etudiante a Sfax, elle connait chaque raccourci entre Ben Guerdane et la fac. " +
                       "Ecouteurs, queue de cheval et sac a dos : elle a un examen a 8h et la sel3a doit arriver avant.",
            phrase = "Yalla yalla, 3andi examen m3a el thmenya w Sfax b3ida !",
            femme = true, atout = Atout.Debrouillarde, atoutNom = "DEBROUILLARDE",
            atoutTexte = "Bonus de la route (barrages, police semee) x1,5.",
            livraisonsRequises = 3, theme = new Color(0.65f, 0.40f, 0.95f), demarche = Demarche.Dynamique,
            look = new Look
            {
                peau = new Color(0.78f, 0.60f, 0.46f), cheveux = Cheveux.Longs, couleurCheveux = new Color(0.16f, 0.09f, 0.05f),
                coiffe = Coiffe.Bandeau, couleurCoiffe = new Color(0.95f, 0.80f, 0.20f),
                haut = Haut.TshirtChemise, haut1 = new Color(0.96f, 0.96f, 0.94f), haut2 = new Color(0.20f, 0.55f, 0.62f),
                motif = new Color(0.85f, 0.25f, 0.20f),
                bas = Bas.Jean, couleurBas = new Color(0.45f, 0.58f, 0.78f),
                chaussures = Chaussures.Baskets, couleurChaussures = new Color(0.95f, 0.85f, 0.90f),
                accessoires = Accessoire.Ecouteurs | Accessoire.SacCuir | Accessoire.Bracelets,
                rougeLevres = false, largeur = 0.88f, taille = 0.95f,
            },
        };
        R(f, Moment.Menu, "Ena n9ra fel nhar w nsou9 fel lil. Multitache.",
                          "Mama 9alet 9bal el thmenya fel dar. Mouch probleme.",
                          "El GPS ? Ena el GPS.",
                          "Chkoun 9al el bnet ma ya3rfouch el triq ?");
        R(f, Moment.Depart, "Yalla ! Plan pret.", "Mouch wa9t el stress, wa9t el action.");
        R(f, Moment.BarragePasse, "Bonsoir monsieur ! Ena etudiante, raj3a lel dar.", "Merci ya chef, 3aychek, bonne soiree !");
        R(f, Moment.BarrageForce, "Oups ! Samma7ni, el fren ma 7abech !", "Samahni, el examen ma yestannech !");
        R(f, Moment.Poursuite, "Ok ok, mouch panique... chwaya panique.", "El examen w el bolice fi nhar wa7ed ?!");
        R(f, Moment.Semee, "Bye bye ! Plan B ya5dem.", "Hhh, raccourci mta3i, mouch mta3hom.");
        R(f, Moment.Victoire, "Yesss ! Sfax, me voila !", "Rym 1, el 3alem 0 !");
        R(f, Moment.Defaite, "Ouf... ma3lich, nrevisi w nraja3.", "Hedhi experience, mouch echec.");
        R(f, Moment.Choix, "Yalla, el plan mte3i 5ir !");
        R(f, Moment.Deblocage, "Ahla ! Ena Rym, w ena 7adhra !");
        R(f, Moment.Fouille, "Hedhom ? Projet mta3 el fac, ya chef...");
        tous.Add(f);

        // ============================================================ 5. KHALTI MONGIA, la dame
        f = new Fiche
        {
            id = "mongia", nom = "Khalti Mongia", titre = "LA REINE DU SOUK", age = "55 ans", origine = "Sfax",
            personnalite = "Negociatrice redoutable, autoritaire, coeur en or (et en bijoux).",
            histoire = "Trente ans au souk : elle compte au millime pres et personne ne lui dit non. " +
                       "Sefseri blanc, couffin tresse, khomsa en or : le chef lui-meme l'appelle Khalti.",
            phrase = "Ya wlidi, ena nbi3 w nechri 9bal ma tetwled enti.",
            femme = true, atout = Atout.Negociatrice, atoutNom = "NEGOCIATRICE",
            atoutTexte = "Le chef paie les bidons 25 % plus cher.",
            livraisonsRequises = 4, theme = new Color(0.30f, 0.70f, 0.45f), demarche = Demarche.Dandinante,
            look = new Look
            {
                peau = new Color(0.70f, 0.52f, 0.40f), cheveux = Cheveux.Caches, coiffe = Coiffe.Foulard,
                couleurCoiffe = new Color(0.97f, 0.95f, 0.88f),
                haut = Haut.Sefseri, haut1 = new Color(0.97f, 0.95f, 0.88f), haut2 = new Color(0.55f, 0.12f, 0.20f),
                motif = new Color(0.90f, 0.72f, 0.25f),
                bas = Bas.JupeLongue, couleurBas = new Color(0.55f, 0.12f, 0.20f),
                chaussures = Chaussures.Balgha, couleurChaussures = new Color(0.90f, 0.75f, 0.30f),
                accessoires = Accessoire.Lunettes | Accessoire.Collier | Accessoire.Couffin | Accessoire.Bracelets,
                harkous = true, rides = true, largeur = 1.05f, taille = 0.93f, ventre = 0.6f,
            },
        };
        R(f, Moment.Menu, "El flous mte3i n7asbou bel millim.",
                          "El chef ? El chef ya3mel 3assa ki ychoufni.",
                          "Ma t3allemnich, ena na3ref el souk w na3ref el triq.",
                          "Chrabtou el thé ? Le ? 3ib 3likom !");
        R(f, Moment.Depart, "Bismillah, tawakkalna 3ala allah.", "Yalla, w rabbi m3ana.");
        R(f, Moment.BarragePasse, "Ya wlidi, ena mra kbira, raj3a men 3and benti.", "Rabbi y5allik ya wlidi, w ysalmek.");
        R(f, Moment.BarrageForce, "Sabbarni ya rabbi... ya wlidi ma 9sadtech !", "El karhba hedhi tsou9 wa7adha !");
        R(f, Moment.Poursuite, "Ya ommi ! 3ib 3likom, ena mra kbira !", "Ken nchedkom, n9oul l ommkom !");
        R(f, Moment.Semee, "Hhh, ma 3andhomch el sabr.", "Mchaw... 5ir w barka.");
        R(f, Moment.Victoire, "Mabrouk 3lina ! Taw na3mlelkom bsissa.", "El 5edma ndhifa, w el flous ndhifa.");
        R(f, Moment.Defaite, "Ya 7asra... ma3lich, el flous tetrja3.", "Rabbi y3awedh, ya wlidi.");
        R(f, Moment.Choix, "Yalla, khaltkom tsou9 ellila.");
        R(f, Moment.Deblocage, "Ahla bikom, ena khaltkom Mongia... w ena el boss.");
        R(f, Moment.Fouille, "Hedha zit el 3am, ya wlidi ! Chbik ?");
        tous.Add(f);

        // ============================================================ 6. 3AM HEDI, le vieil homme
        f = new Fiche
        {
            id = "hedi", nom = "3am Hedi", titre = "LA LEGENDE DE BEN GUERDANE", age = "71 ans", origine = "Ben Guerdane",
            personnalite = "Calme, malin, plein d'histoires... et de raccourcis.",
            histoire = "Il passait la frontiere a dos de chameau quand les autres n'etaient pas nes. " +
                       "Jebba, chechia, balgha et sa canne en olivier : il connait la route pierre par pierre.",
            phrase = "Fi wa9tna, konna nsou9ou bel jmel, w 7ad ma chedna.",
            femme = false, atout = Atout.VieuxRenard, atoutNom = "LE VIEUX RENARD",
            atoutTexte = "La police roule 10 % moins vite (il connait les raccourcis).",
            livraisonsRequises = 0, requiertNiveau3 = true, theme = new Color(0.85f, 0.55f, 0.30f), demarche = Demarche.Canne,
            look = new Look
            {
                peau = new Color(0.66f, 0.47f, 0.34f), cheveux = Cheveux.Blancs, couleurCheveux = new Color(0.88f, 0.88f, 0.86f),
                coiffe = Coiffe.Chechia, couleurCoiffe = new Color(0.58f, 0.06f, 0.08f),
                haut = Haut.Jebba, haut1 = new Color(0.93f, 0.89f, 0.80f), haut2 = new Color(0.80f, 0.74f, 0.62f),
                motif = new Color(0.65f, 0.55f, 0.35f),
                bas = Bas.Sarouel, couleurBas = new Color(0.86f, 0.82f, 0.72f),
                chaussures = Chaussures.Balgha, couleurChaussures = new Color(0.92f, 0.78f, 0.30f),
                accessoires = Accessoire.Canne | Accessoire.Tasbi7 | Accessoire.Lunettes,
                moustache = true, barbe = true, rides = true, sourcilsEpais = true, largeur = 0.95f, taille = 0.94f, ventre = 0.2f,
            },
        };
        R(f, Moment.Menu, "El triq hedhi na3rafha 7ajra b 7ajra.",
                          "El 3ajla mel chitan, ya wlidi.",
                          "Ena ki konna chbab... ya5i ma ta3rfouch.",
                          "Chouf el chbab hedhom, y7ebbou el sor3a. Hhh.");
        R(f, Moment.Depart, "Bismillah, w 3inek 3al triq.", "Bechwaya ya wlidi, bechwaya.");
        R(f, Moment.BarragePasse, "Salam ya wlidi, ena 3amkom Hedi, na3ref babakom.", "Rabbi y5allik, w sallemli 3la babak.");
        R(f, Moment.BarrageForce, "Ya wlidi, el fren mte3i chibani kifi !", "Samhouni... el 3inin ma 3adech ychoufou.");
        R(f, Moment.Poursuite, "Sab3in sna w mazelt nejri !", "El bolice 3omorhom ma chaddouni !");
        R(f, Moment.Semee, "Hhh, mazelt n9ad.", "El tajriba ya wlidi, el tajriba.");
        R(f, Moment.Victoire, "Mazelt n9ad ! El 3am Hedi mazel lebes.", "Ya wlidi, el chibani ya3ref el triq.");
        R(f, Moment.Defaite, "Ah ya dniya... el dhar mouch kima zman.", "Ma3lich, rabbi y3awedh.");
        R(f, Moment.Choix, "Yalla, el chibani ychedd el volant.");
        R(f, Moment.Deblocage, "Ahla bik ya wlidi. Ena 3am Hedi, ostedh el triq.");
        R(f, Moment.Fouille, "Hedha zit zitouna mel ghaba, ya wlidi.");
        tous.Add(f);
    }
}
