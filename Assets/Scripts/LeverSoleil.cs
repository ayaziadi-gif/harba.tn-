using UnityEngine;

// Contrebande Tunisie - le soleil se leve pendant la course
// Au depart : aube orange, soleil bas devant toi (a l'est), brume rose-orange.
// Plus le temps passe, plus le soleil monte et le ciel devient clair.
// Quand il est haut : "Le soleil s'est leve" = mission ratee (voir GestionMissions).
// Ajoute automatiquement par GestionMissions : rien a placer dans la scene.
public class LeverSoleil : MonoBehaviour
{
    Light soleil;

    static readonly Color couleurAube = new Color(1f, 0.48f, 0.22f);
    static readonly Color couleurJour = new Color(1f, 0.94f, 0.84f);
    static readonly Color brumeAube = new Color(0.86f, 0.55f, 0.42f);
    static readonly Color brumeJour = new Color(0.80f, 0.80f, 0.78f);

    void Start()
    {
        float meilleur = -1f;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l.intensity > meilleur) { meilleur = l.intensity; soleil = l; }
        if (soleil != null) RenderSettings.sun = soleil;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
    }

    void LateUpdate()
    {
        // L'introduction (4 h du matin, nuit) gere elle-meme la lumiere
        if (soleil == null || Introduction.EnCours) return;

        float p = Mathf.Clamp01(GestionMissions.ProgressionSoleil);
        float hauteur = Mathf.Lerp(4f, 38f, p);                  // degres au-dessus de l'horizon
        soleil.transform.rotation = Quaternion.Euler(hauteur, 210f, 0f);   // soleil devant, un peu a droite
        soleil.color = Color.Lerp(couleurAube, couleurJour, p);
        soleil.intensity = Mathf.Lerp(0.7f, 1.3f, p);
        soleil.shadows = LightShadows.Soft;

        RenderSettings.fogColor = Color.Lerp(brumeAube, brumeJour, p);
        RenderSettings.fogDensity = Mathf.Lerp(0.006f, 0.0025f, p);

        // Fond de ciel (si la camera n'utilise pas de skybox)
        Camera c = CameraJeu.Principale;
        if (c != null && c.clearFlags == CameraClearFlags.SolidColor && !GarageVoiture.Ouvert)
            c.backgroundColor = Color.Lerp(new Color(0.95f, 0.55f, 0.38f), new Color(0.55f, 0.72f, 0.92f), p);
    }
}
