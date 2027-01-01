using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - la COLLECTION DE TENUES tunisiennes (boutique du garage)
// Chaque article change une partie du personnage : coiffe, haut, bas, chaussures, accessoires.
// On l'achete une fois (en dinars), ensuite tous les personnages peuvent le porter.
// La tenue de chaque personnage est sauvegardee et on la retrouve partout :
// menu, galerie, intro, au volant du pick-up, ecran des resultats.
public static class Tenues
{
    public enum Partie { Coiffe, Haut, Bas, Chaussures, Accessoire }
    public enum Pour { Tous, Hommes, Femmes }

    public class Article
    {
        public string id, nom, detail;
        public Partie partie;
        public Pour pour = Pour.Tous;
        public int prix;
        public Color couleur;                 // la pastille de couleur dans la boutique
        public Heros.Accessoire accessoire;   // pour les accessoires
        public System.Action<Heros.Look> mettre;

        public bool PourHeros(Heros.Fiche f)
        {
            return pour == Pour.Tous || (pour == Pour.Femmes) == f.femme;
        }
    }

    static List<Article> tous;
    public static List<Article> Tous { get { if (tous == null) Creer(); return tous; } }

    public static Article Trouver(string id)
    {
        foreach (Article a in Tous) if (a.id == id) return a;
        return null;
    }

    public static List<Article> De(Partie p, Heros.Fiche f)
    {
        List<Article> l = new List<Article>();
        foreach (Article a in Tous) if (a.partie == p && a.PourHeros(f)) l.Add(a);
        return l;
    }

    // ------------------------------------------------------------------ Achats et sauvegarde

    public static bool Achete(Article a)
    {
        return a == null || a.prix <= 0 || !OptionsJeu.Actuel.avecArgent || PlayerPrefs.GetInt("tenue_achat_" + a.id, 0) == 1;
    }

    public static void MarquerAchete(Article a)
    {
        if (a != null) PlayerPrefs.SetInt("tenue_achat_" + a.id, 1);
    }

    // La tenue choisie d'un personnage (vide = sa tenue d'origine)
    public class Choix
    {
        public string coiffe = "", haut = "", bas = "", chaussures = "";
        public int accessoires = -1;   // -1 = ceux d'origine

        public Choix Copie() { return (Choix)MemberwiseClone(); }
        public string Signature { get { return coiffe + "|" + haut + "|" + bas + "|" + chaussures + "|" + accessoires; } }
        public string De(Partie p)
        {
            switch (p)
            {
                case Partie.Coiffe: return coiffe;
                case Partie.Haut: return haut;
                case Partie.Bas: return bas;
                case Partie.Chaussures: return chaussures;
            }
            return "";
        }
        public void Mettre(Partie p, string id)
        {
            switch (p)
            {
                case Partie.Coiffe: coiffe = id; break;
                case Partie.Haut: haut = id; break;
                case Partie.Bas: bas = id; break;
                case Partie.Chaussures: chaussures = id; break;
            }
        }
    }

    public static Choix Charger(Heros.Fiche f)
    {
        string k = "tenue_" + f.id + "_";
        return new Choix
        {
            coiffe = PlayerPrefs.GetString(k + "coiffe", ""),
            haut = PlayerPrefs.GetString(k + "haut", ""),
            bas = PlayerPrefs.GetString(k + "bas", ""),
            chaussures = PlayerPrefs.GetString(k + "chaussures", ""),
            accessoires = PlayerPrefs.GetInt(k + "acc", -1),
        };
    }

    public static void Sauver(Heros.Fiche f, Choix c)
    {
        string k = "tenue_" + f.id + "_";
        PlayerPrefs.SetString(k + "coiffe", c.coiffe);
        PlayerPrefs.SetString(k + "haut", c.haut);
        PlayerPrefs.SetString(k + "bas", c.bas);
        PlayerPrefs.SetString(k + "chaussures", c.chaussures);
        PlayerPrefs.SetInt(k + "acc", c.accessoires);
        PlayerPrefs.Save();
        DecorMenu.OublierPortrait(f);
    }

    // Le look du personnage AVEC sa tenue sauvegardee
    public static Heros.Look LookPorte(Heros.Fiche f) { return Look(f, Charger(f)); }

    public static string Signature(Heros.Fiche f) { return Charger(f).Signature; }

    public static Heros.Look Look(Heros.Fiche f, Choix c)
    {
        Heros.Look L = f.look.Copie();
        Dengri(L, f);
        if (c == null) return L;
        foreach (Partie p in new[] { Partie.Haut, Partie.Bas, Partie.Chaussures, Partie.Coiffe })
        {
            Article a = Trouver(c.De(p));
            if (a != null && a.mettre != null && a.PourHeros(f)) a.mettre(L);
        }
        if (c.accessoires >= 0) L.accessoires = (Heros.Accessoire)c.accessoires & PERMIS;
        // ce qui ne va pas ensemble
        if (L.haut == Heros.Haut.Sefseri) { L.coiffe = Heros.Coiffe.Aucune; L.cheveux = Heros.Cheveux.Caches; }
        else if (L.coiffe == Heros.Coiffe.Foulard) L.cheveux = Heros.Cheveux.Caches;
        else if (L.cheveux == Heros.Cheveux.Caches && (L.coiffe == Heros.Coiffe.Aucune || L.coiffe == Heros.Coiffe.Bandeau || L.coiffe == Heros.Coiffe.Casquette))
            L.cheveux = f.femme ? Heros.Cheveux.Chignon : Heros.Cheveux.Courts;
        return L;
    }

    // ------------------------------------------------------------------ Le catalogue

    static void A(string id, string nom, Partie p, Pour pour, int prix, Color c, string detail, System.Action<Heros.Look> mettre)
    {
        tous.Add(new Article { id = id, nom = nom, partie = p, pour = pour, prix = prix, couleur = c, detail = detail, mettre = mettre });
    }

    static void Acc(string id, string nom, Pour pour, int prix, Color c, Heros.Accessoire acc, string detail)
    {
        tous.Add(new Article { id = id, nom = nom, partie = Partie.Accessoire, pour = pour, prix = prix, couleur = c, accessoire = acc, detail = detail });
    }

    static void Creer()
    {
        tous = new List<Article>();
        Color rouge = new Color(0.75f, 0.08f, 0.08f), bordeaux = new Color(0.50f, 0.06f, 0.10f), creme = new Color(0.95f, 0.92f, 0.84f);
        Color bleuSBS = new Color(0.07f, 0.36f, 0.66f), ocre = new Color(0.85f, 0.58f, 0.22f), or = new Color(0.92f, 0.72f, 0.25f);
        Color terre = new Color(0.70f, 0.36f, 0.20f), olive = new Color(0.36f, 0.42f, 0.22f), nuit = new Color(0.10f, 0.12f, 0.20f);

        // Seulement la tenue tunisienne : le DENGRI (veste + pantalon bleu de travail, boutons noeuds),
        // le t-shirt dessous, la KOFIYA noire et blanche, les baskets blanches et les lunettes noires.
        Color dengri = BleuDengri, delave = new Color(0.30f, 0.42f, 0.66f), noirT = new Color(0.07f, 0.07f, 0.08f);

        // ---------------- COIFFES
        A("tete_nue", "Tete nue", Partie.Coiffe, Pour.Tous, 0, new Color(0.3f, 0.25f, 0.2f), "Les cheveux au vent, comme sur la photo.",
          L => { L.coiffe = Heros.Coiffe.Aucune; });

        // ---------------- HAUTS (la veste dengri + le t-shirt dessous)
        A("dengri_noir", "Dengri + t-shirt noir", Partie.Haut, Pour.Tous, 0, dengri, "La veste bleu de travail, boutons noeuds. Le classique.",
          L => { L.haut = Heros.Haut.Blouson; L.haut1 = dengri; L.haut2 = noirT; });
        // (chaque veste a SA couleur : on voit bien le changement, aussi sur les personnages 3D)
        Color bleuNuit = new Color(0.05f, 0.08f, 0.20f), gris = new Color(0.36f, 0.38f, 0.42f);
        A("dengri_blanc", "Dengri bleu nuit", Partie.Haut, Pour.Tous, 40, bleuNuit, "Bleu tres fonce : on ne te voit pas la nuit.",
          L => { L.haut = Heros.Haut.Blouson; L.haut1 = bleuNuit; L.haut2 = new Color(0.95f, 0.95f, 0.95f); });
        A("dengri_mariniere", "Dengri gris atelier", Partie.Haut, Pour.Tous, 60, gris, "Le gris des mecaniciens de Ben Guerdane.",
          L => { L.haut = Heros.Haut.Blouson; L.haut1 = gris; L.haut2 = noirT; });
        A("dengri_delave", "Dengri delave", Partie.Haut, Pour.Tous, 80, delave, "Bleu clair, use par le soleil du sud.",
          L => { L.haut = Heros.Haut.Blouson; L.haut1 = delave; L.haut2 = noirT; });

        // ---------------- BAS
        A("pantalon_dengri", "Pantalon dengri", Partie.Bas, Pour.Tous, 0, dengri, "Le pantalon assorti a la veste.",
          L => { L.bas = Heros.Bas.Pantalon; L.couleurBas = dengri; });
        A("pantalon_dengri_delave", "Pantalon dengri delave", Partie.Bas, Pour.Tous, 40, delave, "Assorti a la veste delavee.",
          L => { L.bas = Heros.Bas.Pantalon; L.couleurBas = delave; });

        // ---------------- CHAUSSURES
        A("baskets_blanches", "Baskets blanches", Partie.Chaussures, Pour.Tous, 0, new Color(0.96f, 0.96f, 0.96f), "Toujours propres (presque).",
          L => { L.chaussures = Heros.Chaussures.Baskets; L.couleurChaussures = new Color(0.96f, 0.96f, 0.96f); });
        A("baskets_noires", "Baskets noires", Partie.Chaussures, Pour.Tous, 50, noirT, "Pour la nuit.",
          L => { L.chaussures = Heros.Chaussures.Baskets; L.couleurChaussures = noirT; });

        // ---------------- ACCESSOIRES (on peut en porter plusieurs)
        Acc("acc_kofiya", "Kofiya", Pour.Tous, 0, new Color(0.9f, 0.9f, 0.88f), Heros.Accessoire.Kofiya, "Le foulard noir et blanc sur les epaules.");
        Acc("acc_lunettes_soleil", "Lunettes noires", Pour.Tous, 35, new Color(0.05f, 0.05f, 0.05f), Heros.Accessoire.LunettesSoleil, "Meme la nuit. Surtout la nuit.");
        Acc("acc_montre", "Montre", Pour.Tous, 60, new Color(0.3f, 0.3f, 0.32f), Heros.Accessoire.Montre, "Pour ne pas rater l'heure du chef.");
    }

    // ------------------------------------------------------------------ Le dengri pour tout le monde

    public static readonly Color BleuDengri = new Color(0.10f, 0.17f, 0.38f);
    // les accessoires qui restent (les autres sont enleves). La canne de 3am Hedi reste : il en a besoin.
    const Heros.Accessoire PERMIS = Heros.Accessoire.Kofiya | Heros.Accessoire.LunettesSoleil | Heros.Accessoire.Montre | Heros.Accessoire.Canne;

    // La tenue de base de TOUS les personnages : veste et pantalon dengri, t-shirt noir, baskets blanches, kofiya, lunettes noires
    static void Dengri(Heros.Look L, Heros.Fiche f)
    {
        L.coiffe = Heros.Coiffe.Aucune;
        if (L.cheveux == Heros.Cheveux.Caches) L.cheveux = f.femme ? Heros.Cheveux.Chignon : Heros.Cheveux.Courts;
        L.haut = Heros.Haut.Blouson;
        L.haut1 = BleuDengri;
        L.haut2 = new Color(0.07f, 0.07f, 0.08f);
        L.bas = Heros.Bas.Pantalon;
        L.couleurBas = BleuDengri;
        L.chaussures = Heros.Chaussures.Baskets;
        L.couleurChaussures = new Color(0.96f, 0.96f, 0.96f);
        L.accessoires = (L.accessoires & PERMIS) | Heros.Accessoire.Kofiya | Heros.Accessoire.LunettesSoleil;
    }
}
