using UnityEngine;

// Contrebande Tunisie - TABLEAU DE BORD en vue arriere (NOUVEAU - Phase 1)
// Avant : la vitesse s'affichait seulement en vue interieure (touche C).
// Maintenant : en vue arriere aussi, un compteur en bas a droite montre :
//   - la vitesse en km/h (en gros)
//   - une barre de vitesse avec un repere a 30 km/h (vitesse maximum pour passer un barrage)
//   - "BARRAGE OK" en vert si tu roules a 30 km/h ou moins
// L'argent reste affiche en haut a droite par GestionMissions (rien ne change).
// En vue interieure, ce compteur se cache : le compteur a aiguille de CameraJeu prend le relais.
// Rien a placer dans la scene : ce script se cree tout seul au lancement (Play).
public class TableauDeBord : MonoBehaviour
{
    static TableauDeBord instance;

    const float LIMITE_BARRAGE = 30f;   // meme valeur que dans GestionMissions (controle passe)

    VoitureController voiture;
    GUIStyle styleVitesse, styleUnite, styleInfo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Creer()
    {
        if (instance != null) return;
        GameObject go = new GameObject("Tableau de bord");
        DontDestroyOnLoad(go);   // reste en place quand le jeu recharge la scene (Rejouer, Menu)
        instance = go.AddComponent<TableauDeBord>();
    }

    void OnGUI()
    {
        // Seulement pendant la course, en vue arriere, et pas dans le garage
        if (!GestionMissions.EnJeu || CameraJeu.Pause || CameraJeu.Interieur) return;

        // La voiture change apres chaque rechargement de la scene : on la retrouve
        if (voiture == null)
        {
            voiture = FindAnyObjectByType<VoitureController>();
            if (voiture == null) return;
        }

        PreparerStyles();

        float kmh = Mathf.Abs(voiture.VitesseKmh);
        float max = Mathf.Max(60f, voiture.vitesseMaxKmh);

        // Le cadre, en bas a droite (au-dessus du texte "C : vue interieure")
        float l = 230f, h = 112f;
        Rect cadre = new Rect(Screen.width - l - 14f, Screen.height - h - 40f, l, h);
        Color avant = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(cadre, Texture2D.whiteTexture);

        // Le chiffre de la vitesse
        GUI.color = Color.white;
        GUI.Label(new Rect(cadre.x + 10f, cadre.y + 2f, 140f, 60f), Mathf.RoundToInt(kmh).ToString(), styleVitesse);
        GUI.Label(new Rect(cadre.x + 150f, cadre.y + 26f, 70f, 30f), "km/h", styleUnite);

        // La barre de vitesse (verte, puis orange, puis rouge quand tu vas vite)
        Rect barre = new Rect(cadre.x + 12f, cadre.y + 66f, l - 24f, 12f);
        GUI.color = new Color(1f, 1f, 1f, 0.2f);
        GUI.DrawTexture(barre, Texture2D.whiteTexture);
        float part = Mathf.Clamp01(kmh / max);
        GUI.color = kmh <= LIMITE_BARRAGE ? new Color(0.3f, 0.95f, 0.4f)
                  : Color.Lerp(new Color(1f, 0.75f, 0.15f), new Color(1f, 0.2f, 0.15f), part);
        GUI.DrawTexture(new Rect(barre.x, barre.y, barre.width * part, barre.height), Texture2D.whiteTexture);

        // Le repere des 30 km/h (barrage)
        float xRepere = barre.x + barre.width * Mathf.Clamp01(LIMITE_BARRAGE / max);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(xRepere - 1f, barre.y - 4f, 2f, barre.height + 8f), Texture2D.whiteTexture);
        GUI.color = avant;

        // Le petit texte sous la barre
        bool barrageOk = kmh <= LIMITE_BARRAGE;
        styleInfo.normal.textColor = barrageOk ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.8f, 0.6f);
        GUI.Label(new Rect(cadre.x + 12f, cadre.y + 82f, l - 24f, 24f),
                  barrageOk ? "BARRAGE OK (30 km/h max)" : "Barrage : ralentis a 30 km/h", styleInfo);
    }

    void PreparerStyles()
    {
        if (styleVitesse != null) return;
        styleVitesse = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        styleVitesse.normal.textColor = Color.white;
        styleUnite = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        styleUnite.normal.textColor = new Color(0.4f, 0.9f, 1f);
        styleInfo = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
    }
}
