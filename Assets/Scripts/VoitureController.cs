using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - conduite de la voiture du joueur (pick-up 4x4)
// Touches (clavier AZERTY ou QWERTY) :
//   Z / W / fleche haut  : accelerer        S / fleche bas : freiner puis marche arriere
//   Q / A / fleche gauche : tourner a gauche D / fleche droite : tourner a droite
//   ESPACE : frein a main                    R : redresser la voiture (si elle est sur le cote)
// Les roues (WheelCollider) sont trouvees TOUTES SEULES dans les enfants de la voiture.
// S'il n'y en a pas, elles sont creees automatiquement.
// Menu Unity : Contrebande -> Reparer la voiture (si le script a ete perdu).
[RequireComponent(typeof(Rigidbody))]
public class VoitureController : MonoBehaviour
{
    [Header("Roues (trouvees automatiquement si vides)")]
    public WheelCollider roueAvantGauche;
    public WheelCollider roueAvantDroite;
    public WheelCollider roueArriereGauche;
    public WheelCollider roueArriereDroite;
    public Transform visuelAvantGauche, visuelAvantDroite, visuelArriereGauche, visuelArriereDroite;

    [Header("Moteur")]
    // 1 = moteur normal ; 0 = reservoir vide (Essence.cs)
    public static float FacteurEssence = 1f;
    public float forceMoteur = 2500f;        // couple par roue (N.m)
    public float forceFrein = 5000f;
    public float vitesseMaxKmh = 120f;
    public float vitesseMaxArriereKmh = 25f;
    public float angleBraquage = 32f;        // a basse vitesse
    public float angleBraquageRapide = 11f;  // a 100 km/h

    [Header("Masse et chargement (bidons)")]
    public float masseVide = 1700f;
    [Range(0f, 1000f)] public float chargeKg = 1000f;
    public float hauteurCharge = 0.45f;      // la charge remonte le centre de gravite (plus instable)

    public float VitesseKmh { get; private set; }
    public bool EstRetournee { get; private set; }

    Rigidbody rb;
    WheelCollider[] roues;
    Transform[] visuels;
    Quaternion[] rotationsVisuels;           // orientation de depart des roues visuelles (par rapport a la voiture)
    float chronoRetourne;
    float chargeAppliquee = -1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        TrouverRoues();
        AppliquerCharge();
    }

    void Start()
    {
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    // ------------------------------------------------------------------ Roues

    void TrouverRoues()
    {
        WheelCollider[] trouvees = GetComponentsInChildren<WheelCollider>(true);
        if (trouvees.Length < 4 && (roueAvantGauche == null || roueArriereDroite == null))
            trouvees = CreerRoues();

        foreach (WheelCollider w in trouvees)
        {
            Vector3 p = transform.InverseTransformPoint(w.transform.position);
            bool avant = p.z > 0f, gauche = p.x < 0f;
            if (avant && gauche && roueAvantGauche == null) roueAvantGauche = w;
            else if (avant && !gauche && roueAvantDroite == null) roueAvantDroite = w;
            else if (!avant && gauche && roueArriereGauche == null) roueArriereGauche = w;
            else if (!avant && !gauche && roueArriereDroite == null) roueArriereDroite = w;
        }
        roues = new[] { roueAvantGauche, roueAvantDroite, roueArriereGauche, roueArriereDroite };

        // Roues visuelles : les objets "Visuel_..." (ou les cylindres) les plus proches de chaque roue
        Transform[] choisis = { visuelAvantGauche, visuelAvantDroite, visuelArriereGauche, visuelArriereDroite };

        // (Phase 5, affichage seulement) Dans la scene, "Visuel_AvD" etait au milieu (x = 0) et "Visuel_ArD"
        // pose sur la roue arriere GAUCHE : roue arriere doublee (le "8") et cote droit sans roues au menu.
        // On prend d'abord la roue visuelle qui porte le meme nom que la roue physique (WC_AvD -> Visuel_AvD)
        // et on la remet a la place de sa roue. La conduite (WheelCollider) ne change pas.
        for (int i = 0; i < 4; i++)
        {
            if (choisis[i] != null || roues[i] == null) continue;
            string nomRoue = roues[i].name;
            int tiret = nomRoue.LastIndexOf('_');
            if (tiret < 0) continue;
            Transform v = null;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Visuel" + nomRoue.Substring(tiret)) { v = t; break; }
            if (v == null || v.parent != roues[i].transform.parent) continue;
            Vector3 lp = v.localPosition, lr = roues[i].transform.localPosition;
            v.localPosition = new Vector3(lr.x, lp.y, lr.z);
            choisis[i] = v;
        }

        for (int i = 0; i < 4; i++)
        {
            if (choisis[i] != null || roues[i] == null) continue;
            float meilleur = 1.2f;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform || t.GetComponent<WheelCollider>() != null) continue;
                if (!t.name.StartsWith("Visuel")) continue;
                float d = Vector3.Distance(t.position, roues[i].transform.position);
                if (d < meilleur) { meilleur = d; choisis[i] = t; }
            }
        }
        visuelAvantGauche = choisis[0]; visuelAvantDroite = choisis[1];
        visuelArriereGauche = choisis[2]; visuelArriereDroite = choisis[3];
        visuels = choisis;
        rotationsVisuels = new Quaternion[4];
        for (int i = 0; i < 4; i++)
            if (visuels[i] != null)
                rotationsVisuels[i] = Quaternion.Inverse(transform.rotation) * visuels[i].rotation;
    }

    WheelCollider[] CreerRoues()
    {
        string[] noms = { "AvantGauche", "AvantDroite", "ArriereGauche", "ArriereDroite" };
        Vector3[] pos = { new Vector3(-0.85f, 0.4f, 1.3f), new Vector3(0.85f, 0.4f, 1.3f),
                          new Vector3(-0.85f, 0.4f, -1.3f), new Vector3(0.85f, 0.4f, -1.3f) };
        WheelCollider[] r = new WheelCollider[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject g = new GameObject("Roue_" + noms[i]);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = pos[i];
            WheelCollider w = g.AddComponent<WheelCollider>();
            w.radius = 0.38f;
            w.mass = 25f;
            w.suspensionDistance = 0.25f;
            JointSpring s = w.suspensionSpring;
            s.spring = 45000f; s.damper = 4500f; s.targetPosition = 0.5f;
            w.suspensionSpring = s;
            r[i] = w;

            // Roue visuelle si aucune n'existe
            GameObject v = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            v.name = "Visuel_" + noms[i];
            Destroy(v.GetComponent<Collider>());
            v.transform.SetParent(transform, false);
            v.transform.localPosition = pos[i] - new Vector3(0f, 0.12f, 0f);
            v.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            v.transform.localScale = new Vector3(0.76f, 0.13f, 0.76f);
        }
        return r;
    }

    // ------------------------------------------------------------------ Charge

    public void AppliquerCharge()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        chargeKg = Mathf.Clamp(chargeKg, 0f, 1000f);
        rb.mass = masseVide + chargeKg;
        // Centre de gravite bas (4x4 stable), remonte un peu avec la charge
        rb.centerOfMass = new Vector3(0f, -0.25f + hauteurCharge * (chargeKg / 1000f) * 0.5f, -0.1f);
        chargeAppliquee = chargeKg;
    }

    // ------------------------------------------------------------------ Conduite

    void FixedUpdate()
    {
        if (Mathf.Abs(chargeKg - chargeAppliquee) > 0.5f) AppliquerCharge();

        var kb = Keyboard.current;
        float gaz = 0f, direction = 0f;
        bool frein = false;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) gaz += 1f;      // W = Z sur clavier AZERTY
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) gaz -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) direction -= 1f;  // A = Q sur clavier AZERTY
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) direction += 1f;
            frein = kb.spaceKey.isPressed;
        }

        float vAvant = Vector3.Dot(rb.linearVelocity, transform.forward);
        VitesseKmh = rb.linearVelocity.magnitude * 3.6f;

        // Braquage : moins fort quand on va vite
        float angle = Mathf.Lerp(angleBraquage, angleBraquageRapide, Mathf.Clamp01(VitesseKmh / 100f)) * direction;
        if (roueAvantGauche != null) roueAvantGauche.steerAngle = angle;
        if (roueAvantDroite != null) roueAvantDroite.steerAngle = angle;

        // Moteur (4 roues motrices), frein, marche arriere
        float couple = 0f, freinage = 0f;
        if (gaz > 0f)
        {
            if (vAvant < -1f) freinage = forceFrein;                       // on roulait en arriere : freiner
            else if (vAvant * 3.6f < vitesseMaxKmh) couple = forceMoteur * gaz * FacteurEssence;
        }
        else if (gaz < 0f)
        {
            if (vAvant > 1f) freinage = forceFrein;                        // on roulait en avant : freiner
            else if (-vAvant * 3.6f < vitesseMaxArriereKmh) couple = forceMoteur * 0.6f * gaz * FacteurEssence;
        }
        else freinage = forceFrein * 0.08f;                                // frein moteur

        for (int i = 0; i < 4; i++)
        {
            WheelCollider w = roues[i];
            if (w == null) continue;
            w.motorTorque = couple * 0.5f;
            w.brakeTorque = freinage;
        }
        if (frein)
        {
            if (roueArriereGauche != null) roueArriereGauche.brakeTorque = forceFrein * 2f;
            if (roueArriereDroite != null) roueArriereDroite.brakeTorque = forceFrein * 2f;
        }

        // La voiture colle un peu plus a la route quand elle va vite
        rb.AddForce(-transform.up * rb.linearVelocity.magnitude * 25f);

        // Retournee : sur le toit ou sur le cote, arretee, pendant 2,5 s
        if (transform.up.y < 0.25f && rb.linearVelocity.magnitude < 3f) chronoRetourne += Time.fixedDeltaTime;
        else chronoRetourne = 0f;
        EstRetournee = chronoRetourne > 2.5f;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame && transform.up.y < 0.7f) Redresser();
        PlacerRouesVisuelles();
    }

    void OnDisable()
    {
        if (roues == null) return;
        foreach (WheelCollider w in roues)
        {
            if (w == null) continue;
            w.motorTorque = 0f;
            w.brakeTorque = forceFrein;
            w.steerAngle = 0f;
        }
        VitesseKmh = 0f;
    }

    void OnEnable()
    {
        if (roues == null) return;
        foreach (WheelCollider w in roues) if (w != null) w.brakeTorque = 0f;
        chronoRetourne = 0f;
        EstRetournee = false;
    }

    // Remet la voiture sur ses roues (touche R)
    public void Redresser()
    {
        Vector3 avant = transform.forward;
        avant.y = 0f;
        if (avant.sqrMagnitude < 0.01f) avant = Vector3.forward;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        Vector3 p = transform.position + Vector3.up * 1.5f;
        Quaternion r = Quaternion.LookRotation(avant.normalized, Vector3.up);
        transform.SetPositionAndRotation(p, r);
        rb.position = p;
        rb.rotation = r;
        chronoRetourne = 0f;
        EstRetournee = false;
    }

    void PlacerRouesVisuelles()
    {
        if (roues == null || visuels == null) return;
        for (int i = 0; i < 4; i++)
        {
            if (roues[i] == null || visuels[i] == null) continue;
            roues[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
            visuels[i].position = pos;
            visuels[i].rotation = rot * rotationsVisuels[i];
        }
    }

    // La camera est geree par CameraJeu (vue arriere / vue interieure)

    // ------------------------------------------------------------------ Ecran

    void OnGUI()
    {
        if (!enabled) return;
        GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        st.normal.textColor = Color.white;
        // (Phase 5) Pendant la course, la vitesse est deja affichee par le compteur en bas a droite (TableauDeBord)
        // ou par le cadran de la vue interieure : on n'affiche plus ce 2e "km/h" en haut a gauche.
        if (!GestionMissions.EnJeu)
            StyleUI.TexteContour(new Rect(14, 14, 400, 36), Mathf.RoundToInt(VitesseKmh) + " km/h", st);
        if (transform.up.y < 0.7f)
        {
            st.fontSize = 20;
            st.normal.textColor = new Color(0.85f, 0.1f, 0.1f);
            GUI.Label(new Rect(14, 50, 500, 30), "R : remettre la voiture sur ses roues", st);
        }
    }

#if UNITY_EDITOR
    // Menu en haut de Unity : Contrebande > Reparer la voiture
    // Enleve les scripts manquants de l'objet "Voiture" et remet Voiture Controller.
    [UnityEditor.MenuItem("Contrebande/Reparer la voiture")]
    static void Reparer()
    {
        GameObject v = null;
        VoitureController vc = Object.FindAnyObjectByType<VoitureController>();
        if (vc != null) v = vc.gameObject;
        if (v == null) v = GameObject.Find("Voiture");
        if (v == null && UnityEditor.Selection.activeGameObject != null) v = UnityEditor.Selection.activeGameObject;
        if (v == null)
        {
            UnityEditor.EditorUtility.DisplayDialog("Contrebande",
                "Je ne trouve pas l'objet \"Voiture\". Selectionne ta voiture dans la Hierarchy puis recommence.", "OK");
            return;
        }
        foreach (Transform t in v.GetComponentsInChildren<Transform>(true))
            UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        if (v.GetComponent<Rigidbody>() == null) UnityEditor.Undo.AddComponent<Rigidbody>(v);
        if (v.GetComponent<VoitureController>() == null) UnityEditor.Undo.AddComponent<VoitureController>(v);
        if (v.GetComponent<ApparenceVoiture>() == null) UnityEditor.Undo.AddComponent<ApparenceVoiture>(v);
        UnityEditor.Selection.activeGameObject = v;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(v.scene);
        UnityEditor.EditorUtility.DisplayDialog("Contrebande",
            "Voiture reparee : Voiture Controller est remis.\nFais maintenant : Contrebande -> Construire le pick-up et le chauffeur, puis Ctrl+S.", "OK");
    }
#endif
}
