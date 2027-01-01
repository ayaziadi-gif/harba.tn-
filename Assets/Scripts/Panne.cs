using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - les PANNES
// Pendant la course, le moteur peut tomber en panne : un voyant rouge s'allume, de la fumee sort du capot
// et la voiture roule beaucoup moins vite. Arrete-toi et appuie sur P pour reparer (40 DT).
// Si tu n'as pas assez d'argent, tu continues doucement jusqu'a Sfax.
// Case a cocher : GenerateurRoutes -> Options Jeu -> Avec Pannes.
// Ajoute automatiquement par GestionMissions : rien a placer dans la scene.
public class Panne : MonoBehaviour
{
    public static bool EnPanne { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { EnPanne = false; }

    VoitureController voiture;
    Rigidbody rb;
    float vitesseNormale;
    float tempsAvantPanne;      // secondes de conduite avant la panne (-1 = pas de panne cette fois)
    ParticleSystem fumee;
    string message = "";
    Color couleurMessage = Color.white;
    float finMessage;

    static readonly string[] phrasesPanne =
    {
        "\"Ya rabbi... el moteur !\"",
        "\"Chbik ya karhba ? Mouch wa9tou !\"",
        "\"Hedhi ken tsir fiya ena !\"",
    };

    public void Preparer(VoitureController v, int niveau)
    {
        voiture = v;
        rb = v.GetComponent<Rigidbody>();
        EnPanne = false;
        OptionsJeu o = OptionsJeu.Actuel;
        float chance = Mathf.Clamp01(o.chancePanne * (0.8f + 0.2f * niveau));
        tempsAvantPanne = o.avecPannes && Random.value < chance ? Random.Range(25f, 70f) : -1f;
    }

    void Update()
    {
        if (voiture == null || !GestionMissions.EnJeu) return;
        float kmh = rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;

        if (!EnPanne)
        {
            if (tempsAvantPanne < 0f) return;
            if (kmh > 5f) tempsAvantPanne -= Time.deltaTime;   // le compteur avance seulement quand on roule
            if (tempsAvantPanne <= 0f) Commencer();
            return;
        }

        // Pendant la panne : la voiture reste lente (le garage ne doit pas la remettre a fond)
        voiture.vitesseMaxKmh = vitesseNormale * 0.35f;

        var kb = Keyboard.current;
        if (kb != null && kb.pKey.wasPressedThisFrame)
        {
            int prix = OptionsJeu.Actuel.prixReparation;
            if (kmh > 3f) Dire("Arrete-toi d'abord pour reparer !", new Color(1f, 0.7f, 0.2f), 2f);
            else if (!OptionsJeu.Actuel.avecArgent || Argent.Payer(prix)) Reparer(prix);
            else Dire("Pas assez d'argent (" + Argent.Texte(Argent.Total) + ") ! Continue doucement jusqu'a Sfax.",
                      new Color(1f, 0.3f, 0.2f), 3.5f);
        }
    }

    void Commencer()
    {
        EnPanne = true;
        tempsAvantPanne = -1f;
        vitesseNormale = voiture.vitesseMaxKmh;
        SonsJeu.Effet("panne", 1f);
        Dire("PANNE !  " + phrasesPanne[Random.Range(0, phrasesPanne.Length)], new Color(1f, 0.25f, 0.2f), 4f);
        CreerFumee();
        JournalPartie.Noter("panne", "PANNE EN PLEINE NUIT", "Le moteur fume au milieu de nulle part...", true, 1.0f);
    }

    void Reparer(int prix)
    {
        EnPanne = false;
        voiture.vitesseMaxKmh = vitesseNormale;
        if (fumee != null) Destroy(fumee.gameObject, 2.5f);
        if (fumee != null) fumee.Stop();
        SonsJeu.Effet("bip_fort", 0.7f);
        JournalPartie.Noter("reparation", "MOTEUR REPARE", "On repart !", false);
        Dire(OptionsJeu.Actuel.avecArgent ? "Moteur repare !  -" + prix + " DT" : "Moteur repare !", new Color(0.4f, 1f, 0.5f), 3f);
    }

    void OnDestroy()
    {
        if (EnPanne && voiture != null) voiture.vitesseMaxKmh = vitesseNormale;
        EnPanne = false;
    }

    void Dire(string texte, Color c, float duree)
    {
        message = texte;
        couleurMessage = c;
        finMessage = Time.time + duree;
    }

    // Fumee grise qui sort du capot
    void CreerFumee()
    {
        GameObject go = new GameObject("Fumee panne");
        go.transform.SetParent(voiture.transform, false);
        go.transform.localPosition = new Vector3(0f, 1.3f, 1.9f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        fumee = go.AddComponent<ParticleSystem>();
        fumee.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = fumee.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1f);
        main.startColor = new Color(0.35f, 0.35f, 0.35f, 0.7f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        ParticleSystem.EmissionModule em = fumee.emission;
        em.rateOverTime = 18f;
        ParticleSystem.ShapeModule forme = fumee.shape;
        forme.shapeType = ParticleSystemShapeType.Cone;
        forme.angle = 15f;
        forme.radius = 0.3f;
        ParticleSystem.SizeOverLifetimeModule taille = fumee.sizeOverLifetime;
        taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.2f));
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        PoussiereVoiture p = voiture.GetComponent<PoussiereVoiture>();
        Shader s = Shader.Find("Sprites/Default");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        r.material = new Material(s);
        if (p != null && p.Texture != null) r.material.mainTexture = p.Texture;
        fumee.Play();
    }

    void OnGUI()
    {
        if (!GestionMissions.EnJeu) return;

        if (EnPanne)
        {
            // Voyant moteur rouge qui clignote
            bool allume = Mathf.Repeat(Time.time, 0.8f) < 0.5f;
            Color avant = GUI.color;
            GUI.color = allume ? new Color(1f, 0.15f, 0.1f) : new Color(0.4f, 0.05f, 0.05f);
            // En HAUT de l'ecran, centre : il ne passe plus sous le compteur
            float u = StyleUI.Unite;
            Rect zone = new Rect(Screen.width / 2f - u * 20f, Screen.height * 0.13f, u * 40f, u * 3f);
            StyleUI.Panneau(zone, new Color(0f, 0f, 0f, 0.6f), u * 0.6f);
            GUI.DrawTexture(new Rect(zone.x + u * 0.9f, zone.y + u * 0.8f, u * 1.4f, u * 1.4f), Texture2D.whiteTexture);
            GUI.color = avant;
            string prix = OptionsJeu.Actuel.avecArgent ? " (" + OptionsJeu.Actuel.prixReparation + " DT)" : "";
            StyleUI.TexteContour(new Rect(zone.x + u * 2.8f, zone.y, zone.width - u * 3.2f, zone.height),
                "PANNE : arrete-toi et appuie sur P pour reparer" + prix,
                StyleUI.Texte(Mathf.RoundToInt(u * 1.25f), new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleCenter, true), 2);
        }

        if (Time.time < finMessage && message != "")
        {
            GUIStyle m = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            m.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            Rect r = new Rect(0, Screen.height * 0.32f, Screen.width, 46);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), message, m);
            m.normal.textColor = couleurMessage;
            GUI.Label(r, message, m);
        }
    }
}
