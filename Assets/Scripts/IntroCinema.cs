using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - la NOUVELLE INTRODUCTION (courte, ~25 secondes, facon film)
// Elle commence juste apres la story du telephone ("cc les babies...") :
//   1. Ecran noir : "Ben Guerdane, 3h du matin"
//   2. Plan de grue au-dessus de la cour : titre CONTREBANDE
//   3. Les hommes du the saluent : "Rabbi m3ak !"
//   4. Gros plan sur les 58 bidons
//   5. Ba5ano a cote du pick-up, le telephone vibre : les amis repondent a ta story
//   6. Ba5ano s'accroupit derriere le pick-up et ENLEVE LA PLAQUE (puis celle de devant)
//   7. Il marche jusqu'a la portiere et monte.  8. Plan bas : phares eteints, le moteur demarre
//   9. La camera passe derriere le pick-up : "Direction : Sfax"  -> YALLA !
// ESPACE pour passer. L'ancienne introduction (le the, les plaques arrachees) existe toujours :
// GenerateurRoutes -> Options Jeu -> Introduction -> decoche "Intro Courte".
// Lancee par GestionMissions : rien a placer dans la scene.
public class IntroCinema : MonoBehaviour
{
    public static bool EnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { EnCours = false; }

    VoitureController voiture;
    ApparenceVoiture apparence;
    AmbianceThe groupe;
    System.Action quandFini;
    Camera camJeu, cam;
    Light soleil;
    float intensiteSoleil, ambianceAvant = 1f;
    Color couleurSoleil;
    float t;
    int planActuel = -1;
    bool fini;
    string pseudo = "harba_tn";
    readonly List<string> notifications = new List<string>();

    // Les plans : debut (s), et les noms pour lire le code facilement
    static readonly float[] debuts = { 0f, 3f, 7.5f, 10.5f, 13.5f, 17.5f, 24f, 27.5f, 30f };
    const float DUREE = 33f;
    Personnage ba5ano;
    string nom = "Ba5ano";
    bool plaqueArriereEnlevee, plaqueAvantEnlevee, monte, auCoin;

    public void Jouer(VoitureController v, ApparenceVoiture app, AmbianceThe the, System.Action fin)
    {
        voiture = v;
        apparence = app;
        groupe = the;
        quandFini = fin;
        EnCours = true;
        if (!string.IsNullOrEmpty(OptionsJeu.Actuel.pseudoStory)) pseudo = OptionsJeu.Actuel.pseudoStory;

        // Camera de cinema (copie de la camera du jeu)
        camJeu = Camera.main;
        if (camJeu == null && voiture != null) camJeu = voiture.GetComponentInChildren<Camera>();
        cam = new GameObject("Camera intro").AddComponent<Camera>();
        if (camJeu != null) { cam.CopyFrom(camJeu); camJeu.enabled = false; }
        cam.fieldOfView = 45f;
        CameraJeu.Pause = true;

        // Nuit : 3 h du matin
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && soleil == null)
            {
                soleil = l;
                intensiteSoleil = l.intensity;
                couleurSoleil = l.color;
                l.intensity *= 0.2f;
                l.color = new Color(0.55f, 0.62f, 0.95f);
            }
        ambianceAvant = RenderSettings.ambientIntensity;
        RenderSettings.ambientIntensity = ambianceAvant * 0.4f;

        SonsJeu.MoteurAllume = false;
        nom = Heros.NomHistoire;   // le personnage choisi
        // Au debut : les plaques sont encore la, et le chauffeur est dehors (il va les enlever)
        if (apparence != null) { apparence.MontrerChauffeur(false); apparence.RemettrePlaques(); apparence.EteindreFeux(); }

        // Les derniers messages du groupe des contrebandiers (le telephone vibre)
        string[] membres = OptionsJeu.Actuel.membresGroupe;
        string M(int i, string defaut) { return (membres != null && membres.Length > i && !string.IsNullOrEmpty(membres[i])) ? membres[i] : defaut; }
        notifications.Add("<b>" + M(1, "Lassa3") + "</b> : Ellila el triq ndhifa... ama rodd belek mel barrage.");
        notifications.Add("<b>" + M(0, "El Chef") + "</b> : Na7i leblaka 9bal ma tetla3.");
        notifications.Add("<b>" + M(3, "Nouri") + "</b> : Rabbi m3ak ya m3allem");
    }

    Vector3 Local(float x, float y, float z) { return voiture.transform.TransformPoint(new Vector3(x, y, z)); }

    void Update()
    {
        if (!EnCours || fini) return;
        var kb = Keyboard.current;
        if (kb != null && t > 0.5f && kb.spaceKey.wasPressedThisFrame) { Terminer(); return; }
        if (voiture == null) { Terminer(); return; }

        t += Time.deltaTime;
        int plan = 0;
        for (int i = 0; i < debuts.Length; i++) if (t >= debuts[i]) plan = i;
        if (plan != planActuel) { planActuel = plan; NouveauPlan(plan); }
        if (plan == 5) ScenePlaque(t - debuts[5]);
        if (plan == 6) SceneMonter(t - debuts[6]);
        if (plan == 7 && t - debuts[7] > 0.3f && t - Time.deltaTime - debuts[7] <= 0.3f) { SonsJeu.Effet("demarrage", 0.9f); SonsJeu.MoteurAllume = true; }
        if (t >= DUREE) Terminer();
    }

    void NouveauPlan(int plan)
    {
        switch (plan)
        {
            case 2: if (groupe != null) groupe.Saluer(3f); break;
            case 4:
                SonsJeu.Effet("notif", 0.7f);
                // Ba5ano a cote du pick-up, le telephone a la main
                if (ba5ano == null)
                {
                    try
                    {
                        Personnage.Sorte s = ApparenceVoiture.Femme ? Personnage.Sorte.Chauffeuse : Personnage.Sorte.Chauffeur;
                        ba5ano = Personnage.Creer(s, Local(-1.7f, 0f, -0.6f), voiture.transform.rotation * Quaternion.Euler(0f, -120f, 0f), apparence, voiture.transform);
                        Transform tel = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                        tel.name = "Telephone";
                        Destroy(tel.GetComponent<Collider>());
                        tel.localScale = new Vector3(0.08f, 0.15f, 0.015f);
                        tel.GetComponent<Renderer>().material.color = new Color(0.05f, 0.05f, 0.06f);
                        ba5ano.Tenir(tel, new Vector3(0f, 0f, 0.06f));
                        ba5ano.Pose(0f, 70f, 0f, true);
                    }
                    catch (System.Exception e) { Debug.LogException(e); }
                }
                break;
            case 5:
                if (ba5ano != null)
                {
                    Transform tel = ba5ano.Main.Find("Telephone");
                    if (tel != null) Destroy(tel.gameObject);
                    ba5ano.Placer(Local(0f, 0f, -3.15f), voiture.transform.rotation);
                    ba5ano.Pose(0f, 0f, 0f);
                }
                break;
            case 6:
                if (ba5ano != null) ba5ano.Pose(0f, 0f, 0f);
                break;
            case 7:
                Monter();
                break;
        }
    }

    // Ba5ano enleve la plaque arriere : accroupi, il l'arrache, la montre, la cache
    void ScenePlaque(float tp)
    {
        if (ba5ano == null || apparence == null) { if (!plaqueArriereEnlevee) { plaqueArriereEnlevee = true; apparence?.EnleverPlaques(); } return; }
        if (tp < 0.7f) ba5ano.Pose(Mathf.SmoothStep(0f, 1f, tp / 0.7f), 60f * Mathf.SmoothStep(0f, 1f, tp / 0.7f), 0f);
        else if (tp < 1.3f) { }
        else if (!plaqueArriereEnlevee)
        {
            plaqueArriereEnlevee = true;
            Transform p = apparence.Plaque(true);
            if (p != null) { SonsJeu.Effet("plaque", 1f, p.position); ba5ano.Tenir(p, new Vector3(0f, -0.12f, 0.05f)); }
        }
        else if (tp < 2.0f) { float k = (tp - 1.3f) / 0.7f; ba5ano.Pose(1f - k, 60f * (1f - k), 0f); }
        else if (tp < 2.6f) { float k = (tp - 2.0f) / 0.6f; ba5ano.Pose(0f, 0f, 150f * Mathf.SmoothStep(0f, 1f, k), true); }
        else if (tp < 4.2f) ba5ano.Pose(0f, 0f, 150f, true);   // il montre la plaque
        else if (!plaqueAvantEnlevee)
        {
            plaqueAvantEnlevee = true;
            ba5ano.Pose(0f, 0f, 0f);
            Transform p = ba5ano.Main.Find("Plaque");
            if (p != null) p.gameObject.SetActive(false);   // dans la boite a gants
            Transform av = apparence.Plaque(false);
            if (av != null) { av.gameObject.SetActive(false); SonsJeu.Effet("plaque", 0.8f, av.position); }
        }
    }

    // Il va a la portiere (cote gauche) et monte
    void SceneMonter(float tp)
    {
        if (ba5ano == null || monte) return;
        Vector3 coin = Local(-1.4f, 0f, -2.9f), porte = Local(-1.4f, 0f, 0.4f);
        if (!auCoin) { if (ba5ano.MarcherVers(coin, 2.2f)) auCoin = true; }
        else if (ba5ano.MarcherVers(porte, 2.2f)) Monter();
    }

    void Monter()
    {
        if (monte) return;
        monte = true;
        EnleverBa5ano();
        if (apparence != null) { apparence.MontrerChauffeur(true); apparence.EnleverPlaques(); }
        SonsJeu.Effet("portiere", 1f, voiture.transform.position);
    }

    void LateUpdate()
    {
        if (!EnCours || fini || cam == null || voiture == null) return;
        int plan = Mathf.Max(0, planActuel);
        float fin = plan + 1 < debuts.Length ? debuts[plan + 1] : DUREE;
        float p = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(debuts[plan], fin, t));

        Vector3 a, b, regardA, regardB;
        switch (plan)
        {
            case 0:   // ecran noir, la camera attend en hauteur
            case 1:   // grue : on descend vers la cour
                a = Local(-16f, 14f, -20f); b = Local(-8f, 5f, -11f);
                regardA = regardB = Local(0f, 1f, 0f);
                if (plan == 0) { b = a; }
                break;
            case 2:   // les hommes du the
                if (groupe != null)
                {
                    Vector3 g = groupe.transform.position;
                    Vector3 dir = (voiture.transform.position - g); dir.y = 0f;
                    dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                    Vector3 cote = Vector3.Cross(Vector3.up, dir);
                    a = g + dir * 5f + cote * 2f + Vector3.up * 1.6f;
                    b = g + dir * 4f - cote * 1f + Vector3.up * 1.4f;
                    regardA = regardB = g + Vector3.up * 0.8f;
                }
                else { a = Local(-6f, 2f, 4f); b = Local(-5f, 2f, 1f); regardA = regardB = Local(0f, 1f, 0f); }
                break;
            case 3:   // les bidons
                a = Local(1.9f, 2.5f, -3.8f); b = Local(-1.9f, 2.5f, -3.2f);
                regardA = regardB = Local(0f, 1.3f, -1.2f);
                break;
            case 4:   // Ba5ano et son telephone
                a = Local(-4.2f, 1.7f, 0.8f); b = Local(-3.4f, 1.6f, -0.2f);
                regardA = regardB = Local(-1.7f, 1.5f, -0.6f);
                break;
            case 5:   // il enleve la plaque arriere
                a = Local(1.8f, 1.4f, -6.2f); b = Local(0.9f, 1.1f, -5f);
                regardA = regardB = Local(0f, 0.8f, -2.8f);
                break;
            case 6:   // il marche jusqu'a la portiere
                a = Local(-6.5f, 1.8f, -3f); b = Local(-5.5f, 1.6f, 0.5f);
                regardA = Local(-1.2f, 1f, -2.5f); regardB = Local(-1.2f, 1f, 0.3f);
                break;
            case 7:   // plan bas, phares eteints
                a = Local(1.2f, 0.5f, 6.5f); b = Local(0.4f, 0.6f, 5f);
                regardA = regardB = Local(0f, 1f, 1.5f);
                break;
            default:  // on passe derriere le pick-up : la vue du jeu
                a = Local(4f, 2.2f, -4f); b = Local(0f, 3f, -7.5f);
                regardA = Local(0f, 1.2f, 0f); regardB = Local(0f, 1.3f, 4f);
                break;
        }
        Vector3 pos = Vector3.Lerp(a, b, p);
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.Lerp(regardA, regardB, p) - pos));
        cam.fieldOfView = plan == 1 ? 40f : (plan == 8 ? Mathf.Lerp(45f, 60f, p) : 45f);
    }

    // Ba5ano disparait (il est monte). La plaque qu'il tenait est rangee (cachee) dans la voiture.
    void EnleverBa5ano()
    {
        if (ba5ano == null) return;
        Transform p = ba5ano.Main != null ? ba5ano.Main.Find("Plaque") : null;
        if (p != null && voiture != null) { p.SetParent(voiture.transform, true); p.gameObject.SetActive(false); }
        Destroy(ba5ano.gameObject);
        ba5ano = null;
    }

    void Terminer()
    {
        if (fini) return;
        fini = true;
        EnleverBa5ano();
        if (soleil != null) { soleil.intensity = intensiteSoleil; soleil.color = couleurSoleil; }
        RenderSettings.ambientIntensity = ambianceAvant;
        if (camJeu != null) camJeu.enabled = true;
        if (cam != null) Destroy(cam.gameObject);
        CameraJeu.Pause = false;
        if (apparence != null) { apparence.MontrerChauffeur(true); apparence.EnleverPlaques(); apparence.EteindreFeux(); }
        if (!SonsJeu.MoteurAllume) SonsJeu.Effet("demarrage", 0.9f);
        SonsJeu.MoteurAllume = true;
        EnCours = false;
        System.Action f = quandFini;
        quandFini = null;
        f?.Invoke();
        Destroy(this);
    }

    void OnDestroy()
    {
        if (!fini)
        {
            EnleverBa5ano();
            if (soleil != null) { soleil.intensity = intensiteSoleil; soleil.color = couleurSoleil; }
            RenderSettings.ambientIntensity = ambianceAvant;
            if (camJeu != null) camJeu.enabled = true;
            if (cam != null) Destroy(cam.gameObject);
            CameraJeu.Pause = false;
        }
        EnCours = false;
    }

    // ------------------------------------------------------------------ Textes a l'ecran

    void OnGUI()
    {
        if (!EnCours || fini) return;
        GUI.depth = -30;
        float W = Screen.width, H = Screen.height;
        Color avant = GUI.color;
        int plan = Mathf.Max(0, planActuel);
        float debut = debuts[plan];
        float fin = plan + 1 < debuts.Length ? debuts[plan + 1] : DUREE;
        float tp = t - debut;

        // Plan 0 : ecran noir
        if (plan == 0)
        {
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            string txt = "Ben Guerdane, 3h du matin";
            int n = Mathf.Clamp(Mathf.FloorToInt((t - 0.4f) * 18f), 0, txt.Length);
            GUIStyle s0 = Style(Mathf.RoundToInt(H * 0.045f), FontStyle.Italic, TextAnchor.MiddleCenter);
            GUI.color = Color.white;
            GUI.Label(new Rect(0, H * 0.45f, W, H * 0.1f), txt.Substring(0, n), s0);
        }
        // Fondu au noir court a chaque changement de plan
        else
        {
            float noir = Mathf.Max(1f - tp / 0.35f, (t - (fin - 0.2f)) / 0.2f * (plan == 8 ? 1f : 0.6f));
            if (noir > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(noir));
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            }
        }

        // Bandes noires de cinema
        GUI.color = Color.black;
        float b = H * 0.11f;
        GUI.DrawTexture(new Rect(0, 0, W, b), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, H - b, W, b), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float apparition = Mathf.Clamp01(tp / 0.5f) * Mathf.Clamp01((fin - t) / 0.4f);
        switch (plan)
        {
            case 1:
                {
                    float a = Mathf.Clamp01((tp - 0.6f) / 0.8f) * Mathf.Clamp01((fin - t - 0.3f) / 0.6f);
                    GUIStyle s = Style(Mathf.RoundToInt(H * 0.11f), FontStyle.Bold, TextAnchor.MiddleCenter);
                    Ecrire(new Rect(0, H * 0.32f, W, H * 0.16f), "WIN EL HARBA", s, new Color(1f, 0.82f, 0.3f), a);
                    GUIStyle s2 = Style(Mathf.RoundToInt(H * 0.035f), FontStyle.Normal, TextAnchor.MiddleCenter);
                    Ecrire(new Rect(0, H * 0.48f, W, H * 0.06f), "T  U  N  I  S  I  E", s2, Color.white, a);
                    break;
                }
            case 2: Legende("\"Bslema ! Rabbi m3ak !\"", apparition); break;
            case 3: Legende("58 bidons. Pleins jusqu'au bouchon.", apparition); break;
            case 4:
                Legende(nom + " :  \"Yalla... netwaklou 3ala allah.\"", apparition);
                // le telephone vibre : les messages du groupe
                for (int i = 0; i < notifications.Count; i++)
                {
                    float an = Mathf.Clamp01((tp - 0.4f - i * 1.0f) / 0.3f) * Mathf.Clamp01((fin - t) / 0.4f);
                    if (an <= 0f) continue;
                    float ln = Mathf.Min(560f, W * 0.6f), hn = 54f;
                    Rect r = new Rect(W - ln - 24f + (1f - an) * 80f, b + 16f + i * (hn + 8f), ln, hn);
                    GUI.color = new Color(0.1f, 0.1f, 0.12f, 0.92f * an);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    GUI.color = new Color(0.2f, 0.55f, 1f, an);
                    GUI.DrawTexture(new Rect(r.x, r.y, 5f, r.height), Texture2D.whiteTexture);
                    GUIStyle sn = Style(16, FontStyle.Normal, TextAnchor.MiddleLeft);
                    sn.richText = true;
                    sn.wordWrap = true;
                    sn.normal.textColor = new Color(1f, 1f, 1f, an);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(r.x + 14f, r.y, r.width - 20f, r.height), "<color=#7fb8ff>Groupe HARBA</color>  " + notifications[i], sn);
                }
                break;
            case 5: Legende(tp < 4.2f ? nom + " :  \"5alini ne7i leblaka... ma3adch bekri.\"" : "Plus de plaques. Personne ne saura qui on est.", apparition); break;
            case 6: Legende(nom + " monte dans le pick-up...", apparition); break;
            case 7: Legende(nom + " :  \"Tafi edhaw.\"  Phares eteints. On roule dans le noir.", apparition); break;
            case 8:
                {
                    GUIStyle s = Style(Mathf.RoundToInt(H * 0.06f), FontStyle.Bold, TextAnchor.MiddleCenter);
                    Ecrire(new Rect(0, H * 0.38f, W, H * 0.1f), "Direction : SFAX", s, Color.white, apparition);
                    break;
                }
        }

        GUIStyle aide = Style(14, FontStyle.Normal, TextAnchor.MiddleRight);
        aide.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
        GUI.Label(new Rect(0, H - b + 4f, W - 16f, 24f), "ESPACE : passer", aide);
        GUI.color = avant;
    }

    void Legende(string texte, float a)
    {
        float H = Screen.height;
        GUIStyle s = Style(Mathf.RoundToInt(H * 0.034f), FontStyle.Italic, TextAnchor.MiddleCenter);
        s.wordWrap = true;
        Ecrire(new Rect(Screen.width * 0.1f, H * 0.89f - H * 0.075f, Screen.width * 0.8f, H * 0.07f), texte, s, Color.white, a);
    }

    static GUIStyle Style(int taille, FontStyle f, TextAnchor a)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, taille), fontStyle = f, alignment = a };
        s.normal.textColor = Color.white;
        return s;
    }

    static void Ecrire(Rect r, string texte, GUIStyle s, Color c, float alpha)
    {
        if (alpha <= 0f) return;
        s.normal.textColor = new Color(0f, 0f, 0f, 0.8f * alpha);
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), texte, s);
        s.normal.textColor = new Color(c.r, c.g, c.b, alpha);
        GUI.Label(r, texte, s);
    }
}
