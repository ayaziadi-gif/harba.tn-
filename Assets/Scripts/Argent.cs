using UnityEngine;

// Contrebande Tunisie - l'ARGENT du joueur (en dinars, DT)
// - Un nouveau joueur commence avec 50 DT.
// - +50 DT une seule fois par jour, quand on ouvre le jeu.
// - On gagne en livrant les bidons a Sfax, en passant les barrages calmement et en semant la police.
// - On depense au garage (couleurs, jantes, moteur...), pour les niveaux, et pour reparer les pannes.
// L'argent est garde d'une partie a l'autre (PlayerPrefs). Pas besoin de le placer dans la scene.
public static class Argent
{
    public const int DEPART = 50;
    public const int BONUS_JOUR = 50;

    public static int Total
    {
        get { return PlayerPrefs.GetInt("argent_total", DEPART); }
        private set { PlayerPrefs.SetInt("argent_total", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // A appeler au lancement : donne +50 DT si c'est un nouveau jour. Renvoie true si le bonus est donne.
    public static bool BonusDuJour()
    {
        string aujourdhui = System.DateTime.Now.ToString("yyyy-MM-dd");
        if (!PlayerPrefs.HasKey("argent_jour"))
        {
            // Tout premier lancement : les 50 DT de depart suffisent
            PlayerPrefs.SetInt("argent_total", DEPART);
            PlayerPrefs.SetString("argent_jour", aujourdhui);
            PlayerPrefs.Save();
            return false;
        }
        if (PlayerPrefs.GetString("argent_jour") == aujourdhui) return false;
        PlayerPrefs.SetString("argent_jour", aujourdhui);
        Total += BONUS_JOUR;
        return true;
    }

    public static void Gagner(int dinars) { if (dinars > 0) Total += dinars; }

    // Payer : renvoie false (et ne paie rien) s'il n'y a pas assez d'argent
    public static bool Payer(int dinars)
    {
        if (dinars <= 0) return true;
        if (Total < dinars) return false;
        Total -= dinars;
        return true;
    }

    // Une amende : on paie ce qu'on peut (jamais en dessous de 0)
    public static void Amende(int dinars) { Total -= dinars; }

    // Les objets deja achetes au garage
    public static bool EstAchete(string cle, int index)
    {
        return index == 0 || PlayerPrefs.GetInt("achat_" + cle + "_" + index, 0) == 1;
    }

    public static void MarquerAchete(string cle, int index)
    {
        PlayerPrefs.SetInt("achat_" + cle + "_" + index, 1);
        PlayerPrefs.Save();
    }

    // Pour le prof ou les tests : remettre l'argent a zero (50 DT)
    public static void ToutRemettreAZero()
    {
        PlayerPrefs.DeleteKey("argent_total");
        PlayerPrefs.DeleteKey("argent_jour");
        PlayerPrefs.Save();
    }

    public static string Texte(int dinars) { return dinars + " DT"; }
}
