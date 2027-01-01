using UnityEngine;

// Contrebande Tunisie - score
// Garde le score (points gagnes en esquivant la police) et l'affiche en haut a droite.
// Ajoute automatiquement par GenerateurRoutes : pas besoin de le placer a la main.
public class PointPolice : MonoBehaviour
{
    public static int Score { get; private set; }
    public static int PolicesEsquivees { get; private set; }

    static PointPolice afficheur;
    static string message = "";
    static float finMessage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser()
    {
        Score = 0;
        PolicesEsquivees = 0;
        afficheur = null;
        message = "";
        finMessage = 0f;
    }

    public static void RemettreAZero()
    {
        Score = 0;
        PolicesEsquivees = 0;
        message = "";
        finMessage = 0f;
    }

    // Un bonus qui n'est pas une police esquivee (saut, etc.)
    public static void AjouterBonus(int points, string texte)
    {
        Score += points;
        message = texte;
        finMessage = Time.time + 2.5f;
    }

    public static void Ajouter(int points, string texte)
    {
        Score += points;
        PolicesEsquivees++;
        message = texte;
        finMessage = Time.time + 2.5f;
    }

    void OnEnable()
    {
        if (afficheur == null) afficheur = this;
    }

    void OnDisable()
    {
        if (afficheur == this) afficheur = null;
    }

    void OnGUI()
    {
        if (afficheur != this || !GestionMissions.EnJeu) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 22;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.UpperRight;
        style.normal.textColor = Color.white;

        StyleUI.TexteContour(new Rect(Screen.width - 410, 10, 400, 30), "Bonus route : +" + Mathf.RoundToInt(Score / 10f) + " DT", style);
        StyleUI.TexteContour(new Rect(Screen.width - 410, 40, 400, 30), "Polices esquivees : " + PolicesEsquivees, style);

        if (Time.time < finMessage)
        {
            GUIStyle grand = new GUIStyle(style);
            grand.fontSize = 30;
            grand.alignment = TextAnchor.MiddleCenter;
            grand.normal.textColor = new Color(0.45f, 0.75f, 1f);
            StyleUI.TexteContour(new Rect(0, Screen.height * 0.25f, Screen.width, 45), message, grand);
        }
    }
}
