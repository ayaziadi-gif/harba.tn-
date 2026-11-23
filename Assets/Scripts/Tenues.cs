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
        if (c == null) return L;
        foreach (Partie p in new[] { Partie.Haut, Partie.Bas, Partie.Chaussures, Partie.Coiffe })
        {
            Article a = Trouver(c.De(p));
            if (a != null && a.mettre != null && a.PourHeros(f)) a.mettre(L);
        }
        if (c.accessoires >= 0) L.accessoires = (Heros.Accessoire)c.accessoires;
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

        // ---------------- COIFFES
        A("chechia_rouge", "Chechia rouge", Partie.Coiffe, Pour.Hommes, 40, rouge, "Feutre de laine, souk el Chaouachia de Tunis.",
          L => { L.coiffe = Heros.Coiffe.Chechia; L.couleurCoiffe = rouge; });
        A("chechia_bordeaux", "Chechia bordeaux", Partie.Coiffe, Pour.Hommes, 45, bordeaux, "La chechia des anciens, couleur lie-de-vin.",
          L => { L.coiffe = Heros.Coiffe.Chechia; L.couleurCoiffe = bordeaux; });
        A("chechia_noire", "Chechia noire", Partie.Coiffe, Pour.Hommes, 50, new Color(0.08f, 0.08f, 0.09f), "Version moderne, tres classe.",
          L => { L.coiffe = Heros.Coiffe.Chechia; L.couleurCoiffe = new Color(0.08f, 0.08f, 0.09f); });
        A("casquette_rouge", "Casquette rouge", Partie.Coiffe, Pour.Tous, 25, new Color(0.8f, 0.1f, 0.12f), "A l'envers, comme a la cite.",
          L => { L.coiffe = Heros.Coiffe.Casquette; L.couleurCoiffe = new Color(0.8f, 0.1f, 0.12f); });
        A("casquette_bleue", "Casquette bleu Sidi Bou", Partie.Coiffe, Pour.Tous, 25, bleuSBS, "Le bleu des portes de Sidi Bou Said.",
          L => { L.coiffe = Heros.Coiffe.Casquette; L.couleurCoiffe = bleuSBS; });
        A("tete_nue", "Tete nue", Partie.Coiffe, Pour.Tous, 0, new Color(0.3f, 0.25f, 0.2f), "Les cheveux au vent.",
          L => { L.coiffe = Heros.Coiffe.Aucune; });
        A("foulard_bordeaux", "Foulard bordeaux", Partie.Coiffe, Pour.Femmes, 30, new Color(0.55f, 0.13f, 0.30f), "Foulard de soie, bordure brodee.",
          L => { L.coiffe = Heros.Coiffe.Foulard; L.couleurCoiffe = new Color(0.55f, 0.13f, 0.30f); });
        A("foulard_bleu", "Foulard bleu nuit", Partie.Coiffe, Pour.Femmes, 30, nuit, "Bleu nuit, broderie doree.",
          L => { L.coiffe = Heros.Coiffe.Foulard; L.couleurCoiffe = nuit; L.motif = or; });
        A("turban_orange", "Turban noue orange", Partie.Coiffe, Pour.Femmes, 45, new Color(0.86f, 0.36f, 0.12f), "Noue sur le haut de la tete, style moderne.",
          L => { L.coiffe = Heros.Coiffe.Turban; L.couleurCoiffe = new Color(0.86f, 0.36f, 0.12f); });
        A("turban_kilim", "Turban a motifs kilim", Partie.Coiffe, Pour.Femmes, 55, terre, "Tissu inspire des tapis de Kairouan.",
          L => { L.coiffe = Heros.Coiffe.Turban; L.couleurCoiffe = terre; L.motif = new Color(0.1f, 0.3f, 0.55f); });
        A("bandeau_jaune", "Bandeau jaune", Partie.Coiffe, Pour.Femmes, 15, new Color(0.95f, 0.8f, 0.2f), "Simple et dynamique.",
          L => { L.coiffe = Heros.Coiffe.Bandeau; L.couleurCoiffe = new Color(0.95f, 0.8f, 0.2f); });

        // ---------------- HAUTS
        A("jebba_blanche", "Jebba blanche brodee", Partie.Haut, Pour.Hommes, 180, creme, "La jebba des grands jours, broderie couleur sable.",
          L => { L.haut = Heros.Haut.Jebba; L.haut1 = creme; L.haut2 = new Color(0.82f, 0.78f, 0.68f); L.motif = new Color(0.7f, 0.58f, 0.35f); });
        A("jebba_grise", "Jebba grise et or", Partie.Haut, Pour.Hommes, 220, new Color(0.55f, 0.56f, 0.58f), "Laine grise, galon dore : la classe de Tunis.",
          L => { L.haut = Heros.Haut.Jebba; L.haut1 = new Color(0.55f, 0.56f, 0.58f); L.haut2 = new Color(0.9f, 0.9f, 0.88f); L.motif = or; });
        A("jebba_bleue", "Jebba bleu Sidi Bou", Partie.Haut, Pour.Hommes, 240, bleuSBS, "Revisitee : bleu profond, broderie blanche.",
          L => { L.haut = Heros.Haut.Jebba; L.haut1 = bleuSBS; L.haut2 = Color.white; L.motif = Color.white; });
        A("blouson_daim", "Blouson en daim marron", Partie.Haut, Pour.Hommes, 160, new Color(0.50f, 0.30f, 0.16f), "Daim souple sur chemise bleu nuit : le look de Ba5ano.",
          L => { L.haut = Heros.Haut.Blouson; L.haut1 = new Color(0.50f, 0.30f, 0.16f); L.haut2 = new Color(0.10f, 0.12f, 0.20f); });
        A("blouson_noir", "Blouson en cuir noir", Partie.Haut, Pour.Tous, 180, new Color(0.08f, 0.08f, 0.09f), "Cuir noir sur chemise blanche, pour les grands soirs.",
          L => { L.haut = Heros.Haut.Blouson; L.haut1 = new Color(0.09f, 0.09f, 0.1f); L.haut2 = new Color(0.92f, 0.92f, 0.9f); });
        A("chemise_gilet", "Chemise + gilet de laine", Partie.Haut, Pour.Hommes, 70, new Color(0.35f, 0.30f, 0.26f), "Le classique du sud.",
          L => { L.haut = Heros.Haut.ChemiseGilet; L.haut1 = new Color(0.78f, 0.84f, 0.92f); L.haut2 = new Color(0.35f, 0.30f, 0.26f); });
        A("gilet_rouge", "Chemise blanche + gilet rouge", Partie.Haut, Pour.Hommes, 90, rouge, "Pour aller aux mariages.",
          L => { L.haut = Heros.Haut.ChemiseGilet; L.haut1 = Color.white; L.haut2 = rouge; });
        A("survet_tunisie", "Survetement Tunisie", Partie.Haut, Pour.Tous, 110, new Color(0.85f, 0.1f, 0.12f), "Rouge et blanc, comme les Aigles de Carthage.",
          L => { L.haut = Heros.Haut.Survetement; L.haut1 = new Color(0.85f, 0.1f, 0.12f); L.haut2 = Color.white; L.motif = Color.white; });
        A("survet_noir", "Survetement noir", Partie.Haut, Pour.Tous, 100, new Color(0.07f, 0.07f, 0.09f), "Bandes rouges et blanches.",
          L => { L.haut = Heros.Haut.Survetement; L.haut1 = new Color(0.07f, 0.07f, 0.09f); L.haut2 = new Color(0.85f, 0.1f, 0.12f); L.motif = Color.white; });
        A("veste_brodee_jean", "Veste en jean brodee", Partie.Haut, Pour.Tous, 150, new Color(0.2f, 0.33f, 0.58f), "Jean + broderies dorees faites a la main.",
          L => { L.haut = Heros.Haut.VesteBrodee; L.haut1 = new Color(0.2f, 0.33f, 0.58f); L.haut2 = creme; L.motif = or; });
        A("veste_brodee_noire", "Veste noire brodee rouge", Partie.Haut, Pour.Tous, 170, new Color(0.08f, 0.08f, 0.1f), "Broderie rouge du Sahel.",
          L => { L.haut = Heros.Haut.VesteBrodee; L.haut1 = new Color(0.08f, 0.08f, 0.1f); L.haut2 = creme; L.motif = rouge; });
        A("chemise_ouverte", "T-shirt + chemise ouverte", Partie.Haut, Pour.Tous, 60, new Color(0.2f, 0.55f, 0.62f), "Cool, manches retroussees.",
          L => { L.haut = Heros.Haut.TshirtChemise; L.haut1 = Color.white; L.haut2 = new Color(0.2f, 0.55f, 0.62f); L.motif = rouge; });
        A("blouse_keswa", "Blouse facon keswa", Partie.Haut, Pour.Femmes, 260, new Color(0.55f, 0.10f, 0.25f), "Inspiree de la keswa : plastron brode d'or.",
          L => { L.haut = Heros.Haut.Blouse; L.haut1 = new Color(0.55f, 0.10f, 0.25f); L.haut2 = new Color(0.95f, 0.8f, 0.3f); L.motif = or; });
        A("blouse_blanche", "Blouse blanche brodee", Partie.Haut, Pour.Femmes, 140, creme, "Broderie bleue de Nabeul.",
          L => { L.haut = Heros.Haut.Blouse; L.haut1 = creme; L.haut2 = bleuSBS; L.motif = bleuSBS; });
        A("sefseri", "Sefseri blanc", Partie.Haut, Pour.Femmes, 200, creme, "Le voile blanc traditionnel de Tunis.",
          L => { L.haut = Heros.Haut.Sefseri; L.haut1 = creme; });
        A("sefseri_soie", "Sefseri de soie", Partie.Haut, Pour.Femmes, 280, new Color(0.98f, 0.95f, 0.9f), "Soie ivoire, bordure doree.",
          L => { L.haut = Heros.Haut.Sefseri; L.haut1 = new Color(0.98f, 0.95f, 0.9f); L.motif = or; });

        // ---------------- BAS
        A("pantalon_gris", "Pantalon gris", Partie.Bas, Pour.Hommes, 40, new Color(0.2f, 0.2f, 0.26f), "Simple et propre.",
          L => { L.bas = Heros.Bas.Pantalon; L.couleurBas = new Color(0.2f, 0.2f, 0.26f); });
        A("pantalon_sable", "Pantalon couleur sable", Partie.Bas, Pour.Hommes, 45, new Color(0.78f, 0.68f, 0.5f), "La couleur du desert.",
          L => { L.bas = Heros.Bas.Pantalon; L.couleurBas = new Color(0.78f, 0.68f, 0.5f); });
        A("jean_bleu", "Jean bleu", Partie.Bas, Pour.Tous, 50, new Color(0.22f, 0.33f, 0.55f), "Le jean de tous les jours.",
          L => { L.bas = Heros.Bas.Jean; L.couleurBas = new Color(0.22f, 0.33f, 0.55f); });
        A("jean_noir", "Jean noir", Partie.Bas, Pour.Tous, 55, new Color(0.08f, 0.08f, 0.1f), "Slim et noir.",
          L => { L.bas = Heros.Bas.Jean; L.couleurBas = new Color(0.08f, 0.08f, 0.1f); });
        A("bas_survet", "Bas de survetement", Partie.Bas, Pour.Tous, 45, new Color(0.07f, 0.07f, 0.09f), "Avec les bandes.",
          L => { L.bas = Heros.Bas.Survetement; L.couleurBas = new Color(0.07f, 0.07f, 0.09f); });
        A("sarouel", "Sarouel en lin", Partie.Bas, Pour.Tous, 70, new Color(0.86f, 0.82f, 0.72f), "Large et frais, serre aux chevilles.",
          L => { L.bas = Heros.Bas.Sarouel; L.couleurBas = new Color(0.86f, 0.82f, 0.72f); });
        A("sarouel_olive", "Sarouel olive", Partie.Bas, Pour.Tous, 70, olive, "Couleur des oliviers de Sfax.",
          L => { L.bas = Heros.Bas.Sarouel; L.couleurBas = olive; });
        A("fouta_rouge", "Fouta rayee rouge", Partie.Bas, Pour.Femmes, 60, rouge, "La fouta du hammam, portee en jupe.",
          L => { L.bas = Heros.Bas.Fouta; L.couleurBas = rouge; L.motif = creme; });
        A("fouta_bleue", "Fouta rayee bleue", Partie.Bas, Pour.Femmes, 60, bleuSBS, "Rayures bleues et blanches, comme a la plage.",
          L => { L.bas = Heros.Bas.Fouta; L.couleurBas = bleuSBS; L.motif = creme; });
        A("jupe_brodee", "Jupe longue brodee", Partie.Bas, Pour.Femmes, 90, new Color(0.55f, 0.12f, 0.20f), "Ourlet brode d'or.",
          L => { L.bas = Heros.Bas.JupeLongue; L.couleurBas = new Color(0.55f, 0.12f, 0.20f); L.motif = or; });
        A("jupe_ocre", "Jupe longue ocre", Partie.Bas, Pour.Femmes, 80, ocre, "Couleur terre de Tozeur.",
          L => { L.bas = Heros.Bas.JupeLongue; L.couleurBas = ocre; L.motif = new Color(0.4f, 0.15f, 0.1f); });

        // ---------------- CHAUSSURES
        A("balgha_jaune", "Balgha jaune", Partie.Chaussures, Pour.Tous, 50, new Color(0.92f, 0.78f, 0.30f), "Cuir souple, bout pointu, talon a l'air.",
          L => { L.chaussures = Heros.Chaussures.Balgha; L.couleurChaussures = new Color(0.92f, 0.78f, 0.30f); });
        A("balgha_rouge", "Balgha rouge", Partie.Chaussures, Pour.Tous, 55, bordeaux, "Pour les fetes.",
          L => { L.chaussures = Heros.Chaussures.Balgha; L.couleurChaussures = bordeaux; });
        A("baskets_blanches", "Baskets blanches", Partie.Chaussures, Pour.Tous, 70, new Color(0.96f, 0.96f, 0.96f), "Toujours propres (presque).",
          L => { L.chaussures = Heros.Chaussures.Baskets; L.couleurChaussures = new Color(0.96f, 0.96f, 0.96f); });
        A("baskets_rouges", "Baskets rouges", Partie.Chaussures, Pour.Tous, 75, new Color(0.8f, 0.1f, 0.12f), "Pour courir vite.",
          L => { L.chaussures = Heros.Chaussures.Baskets; L.couleurChaussures = new Color(0.8f, 0.1f, 0.12f); });
        A("mocassins", "Mocassins en cuir", Partie.Chaussures, Pour.Hommes, 60, new Color(0.25f, 0.13f, 0.06f), "Cuir de Kairouan.",
          L => { L.chaussures = Heros.Chaussures.Mocassins; L.couleurChaussures = new Color(0.25f, 0.13f, 0.06f); });
        A("sandales", "Sandales en cuir", Partie.Chaussures, Pour.Tous, 35, new Color(0.55f, 0.32f, 0.15f), "Pour l'ete de Djerba.",
          L => { L.chaussures = Heros.Chaussures.Sandales; L.couleurChaussures = new Color(0.55f, 0.32f, 0.15f); });
        A("ballerines_or", "Ballerines dorees", Partie.Chaussures, Pour.Femmes, 65, or, "Brodees de fil d'or.",
          L => { L.chaussures = Heros.Chaussures.Ballerines; L.couleurChaussures = or; });

        // ---------------- ACCESSOIRES (on peut en porter plusieurs)
        Acc("acc_lunettes_soleil", "Lunettes de soleil", Pour.Tous, 35, new Color(0.05f, 0.05f, 0.05f), Heros.Accessoire.LunettesSoleil, "Meme la nuit. Surtout la nuit.");
        Acc("acc_lunettes", "Lunettes rondes", Pour.Tous, 30, new Color(0.45f, 0.3f, 0.15f), Heros.Accessoire.Lunettes, "L'air serieux.");
        Acc("acc_chaine_or", "Chaine en or", Pour.Tous, 120, or, Heros.Accessoire.ChaineOr, "Pour briller au barrage.");
        Acc("acc_chaine_argent", "Chaine en argent", Pour.Tous, 80, new Color(0.85f, 0.86f, 0.9f), Heros.Accessoire.ChaineArgent, "Argent de Djerba.");
        Acc("acc_khomsa", "Collier khomsa", Pour.Tous, 90, or, Heros.Accessoire.Collier, "La main de Fatma contre le mauvais oeil.");
        Acc("acc_creoles", "Creoles en or", Pour.Femmes, 70, or, Heros.Accessoire.Boucles, "Grandes et brillantes.");
        Acc("acc_bracelets", "Bracelets dores", Pour.Tous, 50, or, Heros.Accessoire.Bracelets, "Ils font du bruit quand tu conduis.");
        Acc("acc_montre", "Montre doree", Pour.Tous, 60, or, Heros.Accessoire.Montre, "Pour ne pas rater l'heure du chef.");
        Acc("acc_sac_cuir", "Sac en cuir brode", Pour.Tous, 80, new Color(0.55f, 0.16f, 0.12f), Heros.Accessoire.SacCuir, "Cuir rouge, rabat brode.");
        Acc("acc_couffin", "Couffin en alfa", Pour.Tous, 25, new Color(0.8f, 0.66f, 0.4f), Heros.Accessoire.Couffin, "Panier tresse avec de la menthe dedans.");
        Acc("acc_tasbi7", "Tasbi7", Pour.Tous, 20, new Color(0.15f, 0.45f, 0.35f), Heros.Accessoire.Tasbi7, "Le chapelet, pour la patience.");
        Acc("acc_banane", "Sacoche banane", Pour.Tous, 40, new Color(0.1f, 0.1f, 0.12f), Heros.Accessoire.Banane, "En bandouliere, style cite.");
        Acc("acc_casque", "Casque audio", Pour.Tous, 90, Color.white, Heros.Accessoire.Ecouteurs, "La playlist de la poursuite.");
        Acc("acc_cure_dent", "Cure-dent", Pour.Hommes, 1, new Color(0.85f, 0.75f, 0.5f), Heros.Accessoire.CureDent, "L'accessoire du vrai ba5an.");
        Acc("acc_canne", "Canne en olivier", Pour.Tous, 45, new Color(0.42f, 0.27f, 0.13f), Heros.Accessoire.Canne, "Sculptee a la main.");
    }
}
