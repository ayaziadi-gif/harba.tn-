using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - le CONTROLE DE POLICE au premier barrage (scene de film)
// 1. Avant le premier barrage, la police fait signe : le pick-up s'arrete tout seul
// 2. Le policier marche jusqu'a la vitre : "Les papiers... win mechi hal wa9t ?"
// 3. Ba5ano invente une histoire. Le policier va regarder l'arriere du pick-up...
// 4. Gros plan sur Ba5ano : il sent que la police va trouver la sel3a (coeur qui bat)
// 5. Il ECRASE L'ACCELERATEUR : le pick-up part tres vite, le barrage est force, la poursuite commence !
// ESPACE = passer directement a la fuite. Une seule fois par partie (etape 1).
// Case a cocher : GenerateurRoutes -> Options Jeu -> Police -> Avec Controle Police.
// Lance par GestionMissions : rien a placer dans la scene.
public class ControlePolice : MonoBehaviour
{
    public static bool EnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { EnCours = false; }

    enum Phase { Arret, Approche, Vitre, Arriere, Doute, Fuite, Fini }

    VoitureController voiture;
    Rigidbody rb;
    WheelCollider[] roues;
    ZoneBarrage barrage;
    System.Action quandFuite;
    Personnage policier;
    Camera cam;
    Phase phase = Phase.Arret;
    float tPhase, tTotal;
    float freinage;
    string nom = "Ba5ano";
    string sousTitre = "", qui = "";
    float prochainBattement;
    float finFuite;

    public void Jouer(VoitureController v, ZoneBarrage b, System.Action fuite)
    {
        voiture = v;
        barrage = b;
        quandFuite = fuite;
        rb = v.GetComponent<Rigidbody>();
        roues = v.GetComponentsInChildren<WheelCollider>();
        EnCours = true;
        nom = Heros.NomHistoire;   // le personnage choisi

        // freinage assez fort pour s'arreter avant le barrage
        float d = Mathf.Max(6f, b.z - v.transform.position.z - 8f);
        float vit = rb != null ? rb.linearVelocity.magnitude : 0f;
        freinage = Mathf.Max(7f, vit * vit / (2f * d));
        voiture.enabled = false;
        if (roues != null) foreach (WheelCollider w in roues) { w.motorTorque = 0f; w.brakeTorque = 3000f; }

        cam = Camera.main;
        CameraJeu.Pause = true;
        Dire("Police", "\"O9ef ! Controle !\"");
        SonsJeu.Effet("bip", 0.6f);
    }

    Vector3 Local(float x, float y, float z) { return voiture.transform.TransformPoint(new Vector3(x, y, z)); }

    void Dire(string personne, string texte) { qui = personne; sousTitre = texte; }

    void Changer(Phase p) { phase = p; tPhase = 0f; }

    void FixedUpdate()
    {
        if (phase != Phase.Arret || rb == null) return;
        Vector3 v = rb.linearVelocity;
        Vector3 h = new Vector3(v.x, 0f, v.z);
        h = Vector3.MoveTowards(h, Vector3.zero, freinage * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(h.x, v.y, h.z);
    }

    void Update()
    {
        if (voiture == null) { Finir(); return; }
        float dt = Time.deltaTime;
        tPhase += dt;
        tTotal += dt;

        var kb = Keyboard.current;
        if (kb != null && phase < Phase.Fuite && tTotal > 0.8f && kb.spaceKey.wasPressedThisFrame) { Fuir(); return; }

        switch (phase)
        {
            case Phase.Arret:
                if ((rb != null && rb.linearVelocity.magnitude < 0.4f) || tPhase > 4f)
                {
                    if (rb != null) rb.constraints = RigidbodyConstraints.FreezeAll;
                    // le policier arrive du barrage, devant a gauche
                    try { policier = Personnage.Creer(Personnage.Sorte.Policier, Local(-2.4f, 0f, 9f), voiture.transform.rotation * Quaternion.Euler(0f, 180f, 0f), null, voiture.transform); }
                    catch (System.Exception e) { Debug.LogException(e); }
                    Dire("", "Controle de police.");
                    Changer(Phase.Approche);
                }
                break;

            case Phase.Approche:
                if (policier == null || policier.MarcherVers(Local(-1.75f, 0f, 0.6f), 1.5f) || tPhase > 7f)
                {
                    Dire("Policier", "\"Bonsoir. Les papiers, svp. Win mechi hal wa9t ?\"");
                    JournalPartie.Noter("controle", "CONTROLE DE POLICE", "Papiers, svp... win mechi hal wa9t ?", true, 0.3f);
                    Changer(Phase.Vitre);
                }
                break;

            case Phase.Vitre:
                if (policier != null) { policier.Regarder(Local(-0.4f, 1.6f, 0.2f)); policier.Pose(0f, tPhase > 0.3f && tPhase < 2.5f ? 40f : 0f, 0f, true); }
                if (tPhase > 2.8f && tPhase - Time.deltaTime <= 2.8f) Dire(nom, "\"Ena ? Mechi l Sfax... nzour khalti, mridha.\"");
                if (tPhase > 5.6f && tPhase - Time.deltaTime <= 5.6f) Dire("Policier", "\"Mmm... w chnowa 3andek lteli ? Ija nchouf.\"");
                if (tPhase > 7.8f) Changer(Phase.Arriere);
                break;

            case Phase.Arriere:
                if (policier == null || policier.MarcherVers(Local(-1.6f, 0f, -2.2f), 1.1f) || tPhase > 4f)
                {
                    if (policier != null) policier.Regarder(Local(0f, 1.2f, -1.5f));
                    Dire(nom, "(Ya ommi... bech yel9a el sel3a... yalla, ma3adch...)");
                    Changer(Phase.Doute);
                }
                break;

            case Phase.Doute:
                if (policier != null) policier.Regarder(Local(0f, 1.2f, -1.5f));
                if (Time.time > prochainBattement)
                {
                    prochainBattement = Time.time + Mathf.Lerp(0.55f, 0.25f, tPhase / 2.6f);   // le coeur s'accelere
                    SonsJeu.Effet("pas", 1f);
                }
                if (tPhase > 2.6f) Fuir();
                break;

            case Phase.Fuite:
                // le policier saute en arriere et crie
                if (policier != null)
                {
                    if (tPhase < 0.6f) policier.transform.position += -voiture.transform.right * 3f * dt;
                    policier.Pose(0f, 0f, 150f);
                }
                if (Time.time > finFuite) Finir();
                break;
        }
    }

    void Fuir()
    {
        if (phase >= Phase.Fuite) return;
        Changer(Phase.Fuite);
        finFuite = Time.time + 3.5f;
        Dire("Policier", "\"O9EF !! O9EF !!\"");
        // rendre la voiture au joueur, et partir TRES vite
        if (rb != null) rb.constraints = RigidbodyConstraints.None;
        if (roues != null) foreach (WheelCollider w in roues) w.brakeTorque = 0f;
        voiture.enabled = true;
        CameraJeu.Pause = false;
        float v = Mathf.Min(26f, voiture.vitesseMaxKmh / 3.6f * 0.85f);
        if (rb != null) rb.linearVelocity = voiture.transform.forward * v;
        SonsJeu.Effet("demarrage", 1f);
        SonsJeu.Effet("alarme", 0.7f);
        JournalPartie.Noter("fuite", "JE ME SUIS ENFUI !", nom + " a senti le danger... et a ecrase l'accelerateur", true, 0.6f);
        System.Action f = quandFuite;
        quandFuite = null;
        f?.Invoke();
        if (barrage != null) barrage.Forcer();   // les voitures du barrage te poursuivent
    }

    void Finir()
    {
        if (phase == Phase.Fini) return;
        phase = Phase.Fini;
        if (quandFuite != null) Fuir();
        if (policier != null) Destroy(policier.gameObject, 4f);
        EnCours = false;
        CameraJeu.Pause = false;
        Destroy(this, 4.5f);
    }

    void OnDestroy()
    {
        EnCours = false;
        if (phase < Phase.Fuite)
        {
            CameraJeu.Pause = false;
            if (rb != null) rb.constraints = RigidbodyConstraints.None;
            if (voiture != null) voiture.enabled = true;
        }
        if (policier != null) Destroy(policier.gameObject);
    }

    // ------------------------------------------------------------------ Camera de cinema

    void LateUpdate()
    {
        if (cam == null || voiture == null || phase >= Phase.Fuite) return;
        Vector3 pos, regard;
        switch (phase)
        {
            case Phase.Arret:
            case Phase.Approche:
                pos = Local(1.6f, 2.6f, -6.5f); regard = Local(-1.2f, 1.2f, 5f); break;
            case Phase.Vitre:
                pos = Local(-3.6f, 1.7f, -1.6f); regard = Local(-1.3f, 1.5f, 0.6f); break;
            case Phase.Arriere:
                pos = Local(-3f, 2.3f, -6f); regard = Local(-0.9f, 1.2f, -1.6f); break;
            default:   // gros plan sur le chauffeur, a travers le pare-brise
                pos = Local(-0.42f, 1.75f, 1.9f); regard = Local(-0.42f, 1.6f, 0f); break;
        }
        float lisse = 1f - Mathf.Exp(-5f * Time.deltaTime);
        if (tPhase < 0.05f) lisse = 1f;   // coupe franche a chaque plan
        cam.transform.position = Vector3.Lerp(cam.transform.position, pos, lisse);
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(regard - pos), lisse);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, phase == Phase.Doute ? 38f : 50f, lisse);
    }

    // ------------------------------------------------------------------ Textes

    void OnGUI()
    {
        if (phase == Phase.Fini) return;
        GUI.depth = -30;
        float W = Screen.width, H = Screen.height;
        Color avant = GUI.color;
        bool cinema = phase < Phase.Fuite;
        if (cinema)
        {
            GUI.color = Color.black;
            float b = H * 0.1f * Mathf.Clamp01(tTotal / 0.5f);
            GUI.DrawTexture(new Rect(0, 0, W, b), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, H - b, W, b), Texture2D.whiteTexture);
            if (phase == Phase.Doute)
            {
                // ecran qui rougit avec le coeur
                GUI.color = new Color(0.6f, 0f, 0f, 0.12f + 0.1f * Mathf.Abs(Mathf.Sin(Time.time * 8f)));
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            GUIStyle aide = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight };
            aide.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
            GUI.Label(new Rect(0, H - H * 0.1f, W - 16f, H * 0.1f), "ESPACE : s'enfuir tout de suite", aide);
        }
        else
        {
            // YALLA !!! en grand au moment de la fuite
            float a = Mathf.Clamp01(1f - tPhase / 1.6f);
            GUIStyle g = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * 0.11f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            g.normal.textColor = new Color(0f, 0f, 0f, 0.8f * a);
            GUI.Label(new Rect(4, H * 0.28f + 4, W, H * 0.16f), "YALLA !!!", g);
            g.normal.textColor = new Color(1f, 0.3f, 0.2f, a);
            GUI.Label(new Rect(0, H * 0.28f, W, H * 0.16f), "YALLA !!!", g);
        }

        if (sousTitre != "")
        {
            GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * 0.032f), richText = true, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            s.normal.textColor = Color.white;
            string t = (qui != "" ? "<color=#f2c040><b>" + qui + " :</b></color>  " : "") + sousTitre;
            Rect r = new Rect(W * 0.1f, H * 0.78f, W * 0.8f, H * 0.08f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(r, t, s);
        }
        GUI.color = avant;
    }
}
