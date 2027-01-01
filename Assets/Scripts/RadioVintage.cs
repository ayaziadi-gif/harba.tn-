using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - LA RADIO VINTAGE EN BOIS (3D)
// Elle apparait EN GRAND au milieu de l'ecran :
//   - au depart (dans l'introduction, avant de demarrer)
//   - en jeu, quand tu appuies sur R (le jeu se met en pause pendant que tu regles la radio)
// A la souris :
//   - bouton de GAUCHE : allumer
//   - bouton de DROITE : changer de station (clic, ou clic garde + glisser, ou molette)
//   - clic sur le CADRAN (ou ENTREE) : garder cette musique
// Clavier : E = allumer, fleches / Q / D = stations, ENTREE = garder, R = fermer (en jeu).
// Rien a placer dans la scene.
public class RadioVintage : MonoBehaviour
{
    public static bool Ouvert { get; private set; }
    static RadioVintage instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Ouvert = false; instance = null; }

    // La touche R en jeu (un petit objet cache, cree tout seul)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreerClavier()
    {
        GameObject g = new GameObject("Radio vintage (touche R)");
        g.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(g);
        g.AddComponent<ToucheRadio>();
    }

    class ToucheRadio : MonoBehaviour
    {
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || Ouvert || IntroCinema.EnCours || !GestionMissions.EnJeu) return;
            if (kb.rKey.wasPressedThisFrame) Ouvrir(false, null);
        }
    }

    // Les stations = tes chansons (MusiqueJeu.Stations) : autant de stations que de chansons
    static int N { get { return Mathf.Max(1, MusiqueJeu.NombreStations); } }
    static string Frequence(int i) { return (88.1f + i * (19f / Mathf.Max(1, N - 1))).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }
    static string Detail(int i) { return MusiqueJeu.StationEstTaChanson(i) ? "ta chanson" : "musique du jeu"; }

    // Ouvre la radio. intro = true : elle est eteinte au debut. fin = appele quand le joueur a choisi.
    public static void Ouvrir(bool intro, System.Action fin)
    {
        if (instance != null) return;
        GameObject g = new GameObject("Radio vintage (studio)");
        instance = g.AddComponent<RadioVintage>();
        instance.dansIntro = intro;
        instance.quandFini = fin;
        try { instance.Preparer(); }
        catch (System.Exception e) { Debug.LogException(e); instance.Fermer(false); }
    }

    // Ferme la radio (garder = la station est enregistree)
    public static void FermerSiOuvert() { if (instance != null) instance.Fermer(true); }

    bool dansIntro, allumee, glisse, glisseUtilise, curseurVisibleAvant;
    CursorLockMode curseurBloqueAvant;
    float timeScaleAvant = 1f, changement = -10f, angleStations, angleMarche, glisseX, aiguilleX, debut;
    int station = 1, survol;
    System.Action quandFini;
    Camera cam;
    AudioSource gresillement;
    Transform radio, boutonMarche, boutonStations, aiguille, cadran;
    Renderer rendCadran, rendMarche, rendStations;
    Material matCadranEteint, matCadranAllume, matChrome, matChromeSurvol;
    const float RW = 0.40f, RH = 0.25f, RD = 0.13f;
    static readonly Vector3 STUDIO = new Vector3(0f, -400f, 0f);   // loin sous le desert : on ne voit que la radio

    float T { get { return Time.unscaledTime; } }

    void Preparer()
    {
        Ouvert = true;
        debut = T;
        station = Mathf.Clamp(PlayerPrefs.GetInt("radio_station", MusiqueJeu.Station), 0, N - 1);
        allumee = !dansIntro;   // en jeu, la radio est deja allumee
        if (!dansIntro)
        {
            timeScaleAvant = Time.timeScale;
            Time.timeScale = 0f;   // pause pendant le reglage
            MusiqueJeu.Silence = false;
            MusiqueJeu.Ecoute = station;
        }
        curseurVisibleAvant = Cursor.visible;
        curseurBloqueAvant = Cursor.lockState;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        transform.position = STUDIO;
        Construire();

        // la camera du studio (au-dessus de tout)
        cam = new GameObject("Camera radio").AddComponent<Camera>();
        cam.transform.SetParent(transform, false);
        cam.transform.localPosition = new Vector3(0f, 0.07f, 0.62f);
        cam.transform.LookAt(transform.position + Vector3.up * 0.0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.06f, 0.04f);
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 4f;
        cam.fieldOfView = 40f;
        cam.depth = 50f;

        // la lumiere chaude (lampe de chevet) + une lumiere de face
        Light l = new GameObject("Lampe").AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.6f); l.range = 3f; l.intensity = 3f; l.shadows = LightShadows.None;
        l.transform.SetParent(transform, false);
        l.transform.localPosition = new Vector3(-0.35f, 0.45f, 0.5f);
        Light f = new GameObject("Lumiere de face").AddComponent<Light>();
        f.type = LightType.Point; f.color = Color.white; f.range = 2f; f.intensity = 1.2f; f.shadows = LightShadows.None;
        f.transform.SetParent(transform, false);
        f.transform.localPosition = new Vector3(0.3f, 0.1f, 0.6f);
        // la table en bois sous la radio
        Material table = ModeleHeros.Creer(new Color(0.30f, 0.18f, 0.09f), 0.35f, 0f);
        Cube(transform, "Table", new Vector3(0f, -RH / 2f - 0.03f, 0f), new Vector3(2f, 0.03f, 1.2f), table);

        gresillement = cam.gameObject.AddComponent<AudioSource>();
        gresillement.clip = Bruit();
        gresillement.loop = true;
        gresillement.spatialBlend = 0f;
        gresillement.volume = 0f;
        gresillement.ignoreListenerPause = true;
        gresillement.Play();
    }

    void Construire()
    {
        Material bois = ModeleHeros.Creer(new Color(0.55f, 0.30f, 0.12f), 0.6f, 0f);
        Material boisFonce = ModeleHeros.Creer(new Color(0.26f, 0.13f, 0.05f), 0.45f, 0f);
        Material or = ModeleHeros.Creer(new Color(0.80f, 0.64f, 0.38f), 0.7f, 0.6f);
        Material grille = ModeleHeros.Creer(new Color(0.18f, 0.11f, 0.06f), 0.3f, 0f);
        matChrome = ModeleHeros.Creer(new Color(0.85f, 0.85f, 0.88f), 0.9f, 1f);
        matChromeSurvol = ModeleHeros.Lumineux(new Color(1f, 0.85f, 0.4f), 1.4f);
        matCadranEteint = ModeleHeros.Creer(new Color(0.14f, 0.11f, 0.08f), 0.8f, 0f);
        matCadranAllume = ModeleHeros.Lumineux(new Color(1f, 0.78f, 0.38f), 1.6f);
        Material rouge = ModeleHeros.Lumineux(new Color(1f, 0.15f, 0.08f), 1.2f);
        Material noir = ModeleHeros.Creer(new Color(0.05f, 0.05f, 0.05f), 0.3f, 0f);

        radio = new GameObject("Radio").transform;
        radio.SetParent(transform, false);
        Cube(radio, "Caisse en bois", Vector3.zero, new Vector3(RW, RH, RD), bois);
        Cube(radio, "Bord gauche", new Vector3(-RW / 2f + 0.012f, 0f, 0.002f), new Vector3(0.026f, RH + 0.006f, RD + 0.006f), boisFonce);
        Cube(radio, "Bord droit", new Vector3(RW / 2f - 0.012f, 0f, 0.002f), new Vector3(0.026f, RH + 0.006f, RD + 0.006f), boisFonce);
        Cube(radio, "Facade doree", new Vector3(0f, 0f, RD / 2f + 0.002f), new Vector3(RW - 0.06f, RH - 0.04f, 0.004f), or);
        Cube(radio, "Fond grille", new Vector3(0f, 0.035f, RD / 2f + 0.005f), new Vector3(RW - 0.09f, 0.12f, 0.002f), grille);
        for (int i = 0; i < 26; i++)
            Cube(radio, "Barre", new Vector3(-0.15f + i * 0.012f, 0.035f, RD / 2f + 0.008f), new Vector3(0.006f, 0.118f, 0.004f), or);
        cadran = Cube(radio, "Cadran", new Vector3(0f, -0.068f, RD / 2f + 0.006f), new Vector3(0.20f, 0.036f, 0.003f), matCadranEteint);
        rendCadran = cadran.GetComponent<Renderer>();
        for (int i = 0; i < 9; i++)
            Cube(radio, "Graduation", new Vector3(-0.085f + i * 0.02125f, -0.058f, RD / 2f + 0.0085f), new Vector3(0.0015f, i % 4 == 0 ? 0.012f : 0.006f, 0.001f), noir);
        aiguille = Cube(radio, "Aiguille", new Vector3(0f, -0.068f, RD / 2f + 0.009f), new Vector3(0.003f, 0.032f, 0.002f), rouge);
        aiguilleX = Position(station);
        boutonMarche = Bouton(radio, "Bouton MARCHE", new Vector3(-0.145f, -0.068f, RD / 2f + 0.012f), noir);
        boutonStations = Bouton(radio, "Bouton STATIONS", new Vector3(0.145f, -0.068f, RD / 2f + 0.012f), noir);
        rendMarche = boutonMarche.GetChild(0).GetComponent<Renderer>();
        rendStations = boutonStations.GetChild(0).GetComponent<Renderer>();
        for (int i = 0; i < 5; i++)
            Cube(radio, "Touche", new Vector3(-0.05f + i * 0.025f, -0.1f, RD / 2f + 0.006f), new Vector3(0.018f, 0.01f, 0.008f), i == 2 ? rouge : matChrome);
        for (int c = -1; c <= 1; c += 2)
            Cube(radio, "Attache poignee", new Vector3(c * 0.15f, RH / 2f + 0.035f, 0f), new Vector3(0.018f, 0.07f, 0.03f), boisFonce);
        Cube(radio, "Poignee", new Vector3(0f, RH / 2f + 0.07f, 0f), new Vector3(0.32f, 0.02f, 0.035f), boisFonce);
        Transform ant = Cube(radio, "Antenne", new Vector3(0.08f, RH / 2f + 0.12f, -0.03f), new Vector3(0.005f, 0.26f, 0.005f), matChrome);
        ant.localRotation = Quaternion.Euler(0f, 0f, -35f);
        for (int c = -1; c <= 1; c += 2)
            Cube(radio, "Pied", new Vector3(c * 0.15f, -RH / 2f - 0.008f, 0f), new Vector3(0.04f, 0.016f, RD - 0.02f), noir);
        // en jeu : deja allumee
        if (allumee) angleMarche = 90f;
    }

    static Transform Cube(Transform parent, string nom, Vector3 pos, Vector3 taille, Material m)
    {
        Transform t = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        Destroy(t.GetComponent<Collider>());
        t.name = nom;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localScale = taille;
        Renderer r = t.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }

    // Un bouton rond chrome qui tourne autour de l'axe avant (enfant 0 = le chrome)
    Transform Bouton(Transform parent, string nom, Vector3 pos, Material noir)
    {
        Transform b = new GameObject(nom).transform;
        b.SetParent(parent, false);
        b.localPosition = pos;
        Transform cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        Destroy(cyl.GetComponent<Collider>());
        cyl.name = "Chrome";
        cyl.SetParent(b, false);
        cyl.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cyl.localScale = new Vector3(0.056f, 0.012f, 0.056f);
        cyl.GetComponent<Renderer>().sharedMaterial = matChrome;
        Cube(b, "Repere", new Vector3(0f, 0.016f, 0.0125f), new Vector3(0.005f, 0.02f, 0.002f), noir);
        for (int i = 0; i < 12; i++)
        {
            Transform st = Cube(b, "Strie", Vector3.zero, new Vector3(0.004f, 0.006f, 0.022f), noir);
            float a = i * 30f;
            st.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.028f, 0f);
            st.localRotation = Quaternion.Euler(0f, 0f, a);
        }
        return b;
    }

    static float Position(int s) { return N <= 1 ? 0f : -0.08f + 0.16f * s / (N - 1); }

    // ------------------------------------------------------------------

    void Update()
    {
        if (cam == null) return;
        var kb = Keyboard.current;
        var souris = Mouse.current;
        float age = T - debut;
        if (age > 0.3f) Controles(kb, souris);
        if (cam == null) return;

        // la camera s'approche doucement
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.8f));
        cam.transform.localPosition = Vector3.Lerp(new Vector3(0f, 0.12f, 0.85f), new Vector3(0f, 0.05f, 0.6f), k);
        cam.transform.LookAt(transform.position + Vector3.up * 0.01f);

        float dt = Time.unscaledDeltaTime;
        boutonMarche.localRotation = Quaternion.Slerp(boutonMarche.localRotation, Quaternion.Euler(0f, 0f, -angleMarche), dt * 10f);
        boutonStations.localRotation = Quaternion.Slerp(boutonStations.localRotation, Quaternion.Euler(0f, 0f, -angleStations), dt * 10f);
        aiguilleX = Mathf.Lerp(aiguilleX, Position(station), dt * 6f);
        Vector3 a = aiguille.localPosition; a.x = aiguilleX; aiguille.localPosition = a;
        bool brouille = T - changement < 0.45f;
        rendCadran.sharedMaterial = allumee && !(brouille && Mathf.Repeat(T * 20f, 1f) < 0.4f) ? matCadranAllume : matCadranEteint;
        rendMarche.sharedMaterial = survol == 1 || (!allumee && Mathf.Repeat(T, 1f) < 0.5f) ? matChromeSurvol : matChrome;
        rendStations.sharedMaterial = allumee && survol == 2 ? matChromeSurvol : matChrome;
        if (gresillement != null)
            gresillement.volume = allumee && brouille ? 0.3f : Mathf.MoveTowards(gresillement.volume, 0f, dt * 2f);
    }

    void Controles(Keyboard kb, Mouse souris)
    {
        survol = 0;
        Vector2 m = souris != null ? souris.position.ReadValue() : new Vector2(-999f, -999f);
        if (SousLaSouris(boutonMarche.position, 0.032f, m)) survol = 1;
        else if (SousLaSouris(boutonStations.position, 0.032f, m)) survol = 2;
        else if (SousLaSouris(cadran.position, 0.07f, m)) survol = 3;
        bool presse = souris != null && souris.leftButton.wasPressedThisFrame;
        bool relache = souris != null && souris.leftButton.wasReleasedThisFrame;
        bool entree = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);

        // en jeu : R = fermer (on garde la station)
        if (!dansIntro && kb != null && kb.rKey.wasPressedThisFrame) { Fermer(true); return; }

        if (!allumee)
        {
            if ((presse && survol == 1) || (kb != null && kb.eKey.wasPressedThisFrame) || entree) Allumer();
            return;
        }
        int dir = 0;
        if (souris != null) { float sc = souris.scroll.ReadValue().y; if (sc > 0.01f) dir = 1; else if (sc < -0.01f) dir = -1; }
        if (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) dir = 1;
        if (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)) dir = -1;
        if (presse && survol == 2) { glisse = true; glisseUtilise = false; glisseX = m.x; }
        if (glisse && souris != null)
        {
            float dx = m.x - glisseX;
            if (Mathf.Abs(dx) > 50f) { dir = dx > 0f ? 1 : -1; glisseX = m.x; glisseUtilise = true; }
            if (relache)
            {
                if (!glisseUtilise && survol == 2) dir = 1;   // simple clic = station suivante
                glisse = false;
            }
        }
        if (dir != 0) ChangerStation(dir);
        if (entree || (presse && (survol == 3 || survol == 1))) Fermer(true);
    }

    void Allumer()
    {
        allumee = true;
        angleMarche += 90f;
        changement = T;
        MusiqueJeu.Silence = false;
        MusiqueJeu.Ecoute = station;
        SonsJeu.Effet("bip", 0.4f);
    }

    void ChangerStation(int dir)
    {
        station = (station + dir + N) % N;
        changement = T;
        angleStations += dir * 360f / Mathf.Max(3, N);
        MusiqueJeu.Ecoute = station;
        SonsJeu.Effet("bip", 0.25f);
    }

    bool SousLaSouris(Vector3 monde, float rayon, Vector2 souris)
    {
        Vector3 e = cam.WorldToScreenPoint(monde);
        if (e.z <= 0f) return false;
        Vector3 bord = cam.WorldToScreenPoint(monde + cam.transform.right * rayon);
        float r = Mathf.Max(14f, Vector2.Distance(e, bord));
        return Vector2.Distance(new Vector2(e.x, e.y), souris) < r;
    }

    void Fermer(bool garder)
    {
        if (garder)
        {
            MusiqueJeu.Station = station;
            PlayerPrefs.SetInt("radio_station", station);
            SonsJeu.Effet("bip", 0.4f);
        }
        MusiqueJeu.Silence = false;
        // dans l'intro on continue a l'entendre ; en jeu, la musique de la route = la station choisie
        MusiqueJeu.Ecoute = dansIntro ? station : -1;
        if (!dansIntro) Time.timeScale = timeScaleAvant <= 0f ? 1f : timeScaleAvant;
        Cursor.visible = curseurVisibleAvant;
        Cursor.lockState = curseurBloqueAvant;
        Ouvert = false;
        instance = null;
        System.Action f = quandFini;
        quandFini = null;
        Destroy(gameObject);
        f?.Invoke();
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            Ouvert = false;
            if (!dansIntro && Time.timeScale == 0f) Time.timeScale = 1f;
        }
    }

    // ------------------------------------------------------------------ Les textes

    void OnGUI()
    {
        if (cam == null) return;
        GUI.depth = -40;
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        float contour = Mathf.Max(2f, u * 0.22f);
        float a = Mathf.Clamp01((T - debut) / 0.4f);
        // bandes noires
        float b = H * 0.11f;
        StyleUI.Rectangle(new Rect(0, 0, W, b), Color.black);
        StyleUI.Rectangle(new Rect(0, H - b, W, b), Color.black);
        GUIStyle titre = StyleUI.Texte(2.4f, StyleUI.A(StyleUI.Or, a), TextAnchor.MiddleCenter, true);
        StyleUI.TexteContour(new Rect(0, 0, W, b), "LA RADIO" + (dansIntro ? "  -  d'abord la musique, ensuite la route" : "  (jeu en pause)"), titre, contour * 0.6f);

        // la station
        bool brouille = T - changement < 0.45f;
        string ligne = !allumee ? "La radio est eteinte..." : (brouille ? "chhhhh... grrrr..." : "FM " + Frequence(station) + "  -  " + MusiqueJeu.NomStation(station));
        GUIStyle sfq = StyleUI.Texte(4.4f, StyleUI.A(allumee ? new Color(1f, 0.82f, 0.45f) : Color.white, a), TextAnchor.MiddleCenter, true);
        StyleUI.TexteContour(new Rect(0, b + u * 1.5f, W, u * 6f), ligne, sfq, contour);
        if (allumee && !brouille)
        {
            GUIStyle sd = StyleUI.Texte(2.4f, StyleUI.A(Color.white, a), TextAnchor.MiddleCenter, true);
            StyleUI.TexteContour(new Rect(0, b + u * 7f, W, u * 3.5f), Detail(station) + "   (station " + (station + 1) + " / " + N + ")", sd, contour * 0.7f);
        }

        // l'etiquette du bouton sous la souris
        if (survol > 0)
        {
            Transform cible = survol == 1 ? boutonMarche : (survol == 2 ? boutonStations : cadran);
            Vector3 e = cam.WorldToScreenPoint(cible.position);
            string nom = survol == 1 ? (allumee ? "GARDER" : "ALLUMER") : (survol == 2 ? "STATIONS" : "GARDER");
            StyleUI.TexteContour(new Rect(e.x - u * 15f, H - e.y - u * 13f, u * 30f, u * 4f), nom, StyleUI.Texte(2.8f, Color.white, TextAnchor.MiddleCenter, true), contour * 0.7f);
        }

        // la consigne en bas
        string consigne = !allumee ? "CLIC sur le bouton de GAUCHE : allumer la radio"
                        : "Bouton de DROITE : changer de station      CLIC sur le cadran (ou ENTREE) : garder" + (dansIntro ? "" : "      R : fermer");
        GUIStyle sc = StyleUI.Texte(2.3f, StyleUI.A(Color.white, a * (0.75f + 0.25f * Mathf.Sin(T * 5f))), TextAnchor.MiddleCenter, true);
        StyleUI.TexteContour(new Rect(0, H - b, W, b), consigne, sc, contour * 0.7f);
    }

    static AudioClip bruit;
    static AudioClip Bruit()
    {
        if (bruit != null) return bruit;
        int f = 22050;
        float[] d = new float[f];
        System.Random r = new System.Random(7);
        float b = 0f;
        for (int i = 0; i < f; i++)
        {
            b = b * 0.6f + ((float)r.NextDouble() * 2f - 1f) * 0.4f;
            d[i] = b * (0.7f + 0.3f * Mathf.Sin(i * 0.002f));
        }
        bruit = AudioClip.Create("Gresillement radio", f, 1, f, false);
        bruit.SetData(d, 0);
        return bruit;
    }
}
