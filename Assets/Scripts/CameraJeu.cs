using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - la camera du jeu
// - Vue ARRIERE : la camera suit la voiture en douceur, s'eloigne et s'elargit quand tu vas vite.
// - Vue INTERIEURE (touche C) : a la place du chauffeur, on voit le tableau de bord, le volant,
//   le retroviseur interieur et un compteur de vitesse avec une aiguille.
// Ajoute automatiquement par GestionMissions : rien a placer dans la scene.
public class CameraJeu : MonoBehaviour
{
    public static bool Interieur { get; private set; }
    public static bool Pause;                       // le garage prend la camera
    public static Camera Principale { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Interieur = false; Pause = false; Principale = null; }

    VoitureController voiture;
    Rigidbody rb;
    Camera cam;
    Vector3 position;
    Quaternion rotation;
    bool active;
    Transform tete;
    Texture2D cadran;

    void Start()
    {
        voiture = FindAnyObjectByType<VoitureController>();
        if (voiture == null) { enabled = false; return; }
        rb = voiture.GetComponent<Rigidbody>();
        cam = voiture.GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null)
        {
            cam = new GameObject("Camera jeu").AddComponent<Camera>();
            cam.gameObject.tag = "MainCamera";
        }
        Principale = cam;
        cadran = CreerCadran(256);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.cKey.wasPressedThisFrame && GestionMissions.EnJeu) Interieur = !Interieur;
    }

    void LateUpdate()
    {
        if (cam == null || voiture == null) return;
        if (Pause || !cam.enabled) { active = false; MontrerTete(true); return; }

        Transform v = voiture.transform;
        float vitesse = rb != null ? rb.linearVelocity.magnitude : 0f;

        if (Interieur && GestionMissions.EnJeu)
        {
            // Yeux du chauffeur
            MontrerTete(false);
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            cam.transform.SetPositionAndRotation(v.TransformPoint(new Vector3(-0.42f, 1.8f, 0.2f)),
                                                 v.rotation * Quaternion.Euler(7f, 0f, 0f));
            position = cam.transform.position;
            rotation = cam.transform.rotation;
            active = true;
            return;
        }
        MontrerTete(true);
        cam.nearClipPlane = 0.3f;

        // Vue arriere : on suit la direction de la voiture (sans le roulis ni le tangage)
        Vector3 avant = v.forward;
        avant.y = 0f;
        if (avant.sqrMagnitude < 0.01f) avant = Vector3.forward;
        Quaternion lacet = Quaternion.LookRotation(avant.normalized);
        float recul = Mathf.Lerp(7f, 9.5f, Mathf.Clamp01(vitesse / 30f));
        Vector3 cible = v.position + lacet * new Vector3(0f, 3.0f, -recul);
        Quaternion regard = Quaternion.LookRotation(v.position + Vector3.up * 1.3f + avant * 4f - cible);

        if (!active)
        {
            position = cible;
            rotation = regard;
            active = true;
        }
        position = Vector3.Lerp(position, cible, 1f - Mathf.Exp(-6f * Time.deltaTime));
        rotation = Quaternion.Slerp(rotation, regard, 1f - Mathf.Exp(-8f * Time.deltaTime));
        cam.transform.SetPositionAndRotation(position, rotation);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(60f, 72f, Mathf.Clamp01(vitesse / 30f)), 3f * Time.deltaTime);
    }

    // La tete du chauffeur est cachee en vue interieure (sinon on voit l'interieur de la tete)
    void MontrerTete(bool visible)
    {
        if (tete == null) tete = voiture.transform.Find("Apparence/Chauffeur/Pivot tete");
        if (tete == null) return;
        foreach (Renderer r in tete.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
    }

    // ------------------------------------------------------------------ Compteur (vue interieure)

    void OnGUI()
    {
        if (!GestionMissions.EnJeu || Pause) return;
        GUIStyle aide = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        aide.normal.textColor = Color.white;
        // (Phase 5) Au-dessus du compteur de vitesse, sur un petit fond sombre (net de jour comme de nuit)
        string ta = Interieur ? "C : vue arriere" : "C : vue interieure";
        float la = aide.CalcSize(new GUIContent(ta)).x + 16f;
        Rect ra = new Rect(Screen.width - la - 14f, Screen.height - 178f, la, 24f);
        Color ca = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(ra, Texture2D.whiteTexture);
        GUI.color = ca;
        GUI.Label(ra, ta, aide);
        if (!Interieur || voiture == null) return;

        float kmh = voiture.VitesseKmh;
        float taille = Mathf.Min(220f, Screen.height * 0.3f);
        Rect r = new Rect((Screen.width - taille) / 2f, Screen.height - taille - 20f, taille, taille);
        GUI.DrawTexture(r, cadran);

        // Graduations 0 - 140 km/h (de -120 a +120 degres)
        GUIStyle chiffre = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(taille * 0.065f), alignment = TextAnchor.MiddleCenter };
        chiffre.normal.textColor = Color.white;
        Vector2 c = r.center;
        for (int k = 0; k <= 140; k += 20)
        {
            float a = (-120f + k / 140f * 240f) * Mathf.Deg2Rad;
            Vector2 p = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * taille * 0.34f;
            GUI.Label(new Rect(p.x - 20, p.y - 12, 40, 24), k.ToString(), chiffre);
        }

        // Aiguille
        float angle = -120f + Mathf.Clamp(kmh, 0f, 140f) / 140f * 240f;
        Matrix4x4 avant = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, c);
        Color col = GUI.color;
        GUI.color = new Color(1f, 0.25f, 0.1f);
        GUI.DrawTexture(new Rect(c.x - 2f, c.y - taille * 0.42f, 4f, taille * 0.42f), Texture2D.whiteTexture);
        GUI.color = col;
        GUI.matrix = avant;

        GUIStyle gros = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(taille * 0.12f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        gros.normal.textColor = new Color(0.4f, 0.9f, 1f);
        GUI.Label(new Rect(r.x, c.y + taille * 0.12f, taille, taille * 0.2f), Mathf.RoundToInt(kmh) + " km/h", gros);
    }

    // Cadran rond sombre avec un anneau bleu (dessine une seule fois)
    static Texture2D CreerCadran(int n)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float rayon = n / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(rayon, rayon)) / rayon;
                Color c = new Color(0f, 0f, 0f, 0f);
                if (d < 1f) c = new Color(0.04f, 0.05f, 0.08f, 0.85f);
                if (d > 0.9f && d < 0.97f) c = new Color(0.2f, 0.75f, 1f, 1f);
                if (d < 0.06f) c = new Color(0.9f, 0.9f, 0.9f, 1f);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }
}
