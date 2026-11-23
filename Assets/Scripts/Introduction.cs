using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

// Contrebande Tunisie - introduction au depot de depart (avant la mission 1)
// 1. Des hommes boivent le the autour du kanoun devant le depot
// 2. Le chauffeur (homme ou femme, choisi dans le menu) refuse le the,
//    charge le dernier bidon : la voiture est pleine
// 3. GROS PLANS : "Ey, 5alini ne7i leblaka, ma3adch bekri." -> blaka arriere puis avant
// 4. Il monte, demarre (phares allumes)... "Tafi edhaw." GROS PLAN : il eteint tout
// ESPACE pour passer. Lancee par le menu (GestionMissions), rien a placer dans la scene.
// Voix (optionnel) : Assets/Resources/Sons/intro_1 ... intro_6
public class Introduction : MonoBehaviour
{
    public static bool EnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { EnCours = false; }

    // ------------------------------------------------------------------ Etat

    VoitureController voiture;
    ApparenceVoiture apparence;
    Rigidbody rbVoiture;
    Camera camJeu;
    Camera camIntro;
    AmbianceThe groupe;
    System.Action quandFini;

    Transform homme, racineHomme, hancheG, hancheD, epauleG, epauleD, mainD;
    Transform tas;
    List<Transform> bidonsTas = new List<Transform>();

    string sousTitre = "";
    string titre = "";
    float bandes;          // bandes noires de cinema (0 a 1)
    bool passer;
    float phaseMarche;

    // ------------------------------------------------------------------ Deroulement

    string nomRoute = "";
    bool femme;

    public void Jouer(Vector3 positionVoiture, AmbianceThe groupeThe, System.Action fin, string route = "")
    {
        groupe = groupeThe;
        nomRoute = route;
        femme = ApparenceVoiture.Femme;
        quandFini = fin;
        EnCours = true;
        StartCoroutine(Deroulement(positionVoiture));
    }

    IEnumerator Deroulement(Vector3 positionVoiture)
    {
        voiture = FindAnyObjectByType<VoitureController>();
        apparence = ApparenceVoiture.Preparer();
        if (voiture == null || apparence == null) { Terminer(); yield break; }
        rbVoiture = voiture.GetComponent<Rigidbody>();

        // La voiture attend pres des palettes, moteur coupe, chauffeur dehors
        voiture.enabled = false;
        rbVoiture.constraints = RigidbodyConstraints.None;
        rbVoiture.linearVelocity = Vector3.zero;
        rbVoiture.angularVelocity = Vector3.zero;
        voiture.transform.SetPositionAndRotation(positionVoiture, Quaternion.identity);
        rbVoiture.position = positionVoiture;
        rbVoiture.rotation = Quaternion.identity;
        rbVoiture.constraints = RigidbodyConstraints.FreezeAll;
        apparence.MontrerChauffeur(false);
        SonsJeu.MoteurAllume = false;

        // Camera de cinema
        camJeu = voiture.GetComponentInChildren<Camera>();
        camIntro = new GameObject("Camera intro").AddComponent<Camera>();
        if (camJeu != null)
        {
            camIntro.CopyFrom(camJeu);
            camJeu.enabled = false;
        }
        camIntro.fieldOfView = 50f;
        // Ambiance de nuit (4 h du matin) pendant l'introduction
        camIntro.clearFlags = CameraClearFlags.SolidColor;
        camIntro.backgroundColor = new Color(0.04f, 0.06f, 0.14f);
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                soleil = l;
                intensiteSoleil = l.intensity;
                couleurSoleil = l.color;
                l.intensity *= 0.18f;
                l.color = new Color(0.55f, 0.62f, 0.95f);
            }
        ambianceAvant = RenderSettings.ambientIntensity;
        RenderSettings.ambientIntensity = ambianceAvant * 0.35f;

        yield return null;
        ConstruireHomme();
        ConstruireTas();

        yield return Sequence();
        Terminer();
    }

    IEnumerator Sequence()
    {
        Transform v = voiture.transform;
        Vector3 Point(float x, float z) => Sol(v.TransformPoint(new Vector3(x, 0f, z)));
        Vector3 Local(float x, float y, float z) => v.TransformPoint(new Vector3(x, y, z));

        Vector3 pTas = tas.position + v.right * -0.7f;          // a cote du tas
        Vector3 pBenne = Point(1.45f, -1.5f);                  // a cote de la benne
        Vector3 pArriere = Point(0.3f, -3.0f);                 // derriere la voiture
        Vector3 pCoinAR = Point(1.6f, -2.9f);
        Vector3 pCoinAV = Point(1.6f, 2.9f);
        Vector3 pAvant = Point(0.3f, 3.1f);
        Vector3 pCoinAVG = Point(-1.6f, 2.9f);
        Vector3 pPorte = Point(-1.4f, 0.45f);

        StartCoroutine(Bandes(1f));
        StartCoroutine(CameraCinema());

        // --- 4 h du matin : les hommes boivent le the
        if (groupe != null)
            Cadrer(groupe.transform.position + (v.position - groupe.transform.position).normalized * -4.5f + Vector3.up * 2.2f,
                   groupe.transform.position + Vector3.up * 0.6f);
        titre = "BEN GUERDANE\n4 h du matin" + (nomRoute != "" ? "\n<size=26>" + nomRoute + "</size>" : "");
        yield return Attendre(2.5f);
        titre = "";
        Suivre();
        Dire(femme ? "\"Ya Saloua, ochorbi kes tey 9bal ma temchi !\"" : "\"Ya Hamadi, ochrob kes tey 9bal ma temchi !\"", "intro_1");
        if (groupe != null) yield return Regarder(groupe.transform.position);
        yield return Attendre(2f);
        Dire("\"La, ya5i... lazemni nemchi 9bal el fajr.\"", "intro_2");
        yield return Attendre(1.8f);

        // --- Il charge le dernier bidon
        if (!passer)
        {
            Dire("\"Yezzi... e5er bidoun w nemchi.\"", "intro_3");
            yield return Marcher(pTas);
            yield return Accroupir(0.5f);
            Transform b = bidonsTas[bidonsTas.Count - 1];
            bidonsTas.RemoveAt(bidonsTas.Count - 1);
            b.SetParent(mainD, false);
            b.localPosition = new Vector3(0f, -0.45f, 0f);
            b.localRotation = Quaternion.identity;
            yield return Relever(0.4f);
            yield return Marcher(pBenne, true);
            yield return Regarder(v.position);
            yield return Lever(0.5f);
            Transform benne = apparence.Benne;
            b.SetParent(benne != null ? benne : v, false);
            b.localPosition = new Vector3(0.3f, 1.52f, -1.96f);
            b.localRotation = Quaternion.Euler(0f, 90f, 90f);
            SonsJeu.Effet("bidon", 0.9f, b.position);
            yield return Baisser(0.4f);
        }

        // --- GROS PLAN : il enleve la blaka arriere
        if (!passer)
        {
            yield return Marcher(pCoinAR);
            Dire("\"Ey, 5alini ne7i leblaka, ma3adch bekri.\"", "intro_4");
            Cadrer(Local(1.6f, 1.1f, -5.2f), Local(0f, 0.6f, -2.4f));
            yield return Marcher(pArriere);
            yield return Regarder(v.position);
            yield return Accroupir(0.7f);
            yield return Arracher(apparence.Plaque(true));
            yield return Attendre(0.5f);

            // --- GROS PLAN : la blaka avant
            Suivre();
            yield return Marcher(pCoinAR);
            yield return Marcher(pCoinAV);
            Cadrer(Local(1.6f, 1.1f, 5.4f), Local(0f, 0.6f, 2.4f));
            yield return Marcher(pAvant);
            yield return Regarder(v.position);
            yield return Accroupir(0.7f);
            yield return Arracher(apparence.Plaque(false));
            yield return Attendre(0.5f);
        }

        // --- Il monte dans la voiture
        if (!passer)
        {
            Suivre();
            if (groupe != null) groupe.Saluer(3f);
            Dire("\"Bslema ! Rabbi m3ak !\"", "intro_5");
            yield return Marcher(pCoinAVG);
            yield return Marcher(pPorte);
            yield return Regarder(v.TransformPoint(new Vector3(0f, 0f, 0.45f)));
            yield return Attendre(0.3f);
        }
        homme.gameObject.SetActive(false);
        apparence.MontrerChauffeur(true);
        SonsJeu.Effet("portiere", 1f, voiture.transform.position);

        // --- GROS PLAN : il demarre... phares allumes... puis il eteint tout
        Cadrer(Local(0.6f, 1.3f, 7.5f), Local(0f, 1.0f, 2.2f));
        if (!passer) yield return Attendre(0.8f);
        SonsJeu.Effet("demarrage", 0.9f);
        SonsJeu.MoteurAllume = true;
        if (!passer) yield return Attendre(1.6f);
        Dire("\"Tafi edhaw.\"", "intro_6");
        if (!passer) yield return Attendre(1.2f);
        apparence.EteindreFeux();
        SonsJeu.Effet("alarme", 0.4f);   // petit clic de l'interrupteur
        apparence.EnleverPlaques();
        if (!passer) yield return Attendre(2f);
        sousTitre = "";
    }

    void Dire(string texte, string voix)
    {
        if (passer) return;
        sousTitre = texte;
        SonsJeu.Effet(voix, 1f);
    }

    Light soleil;
    float intensiteSoleil, ambianceAvant = 1f;
    Color couleurSoleil;

    void Terminer()
    {
        // Retour au jour
        if (soleil != null) { soleil.intensity = intensiteSoleil; soleil.color = couleurSoleil; }
        RenderSettings.ambientIntensity = ambianceAvant;
        if (camJeu != null) camJeu.enabled = true;
        if (camIntro != null) Destroy(camIntro.gameObject);
        if (homme != null) Destroy(homme.gameObject);
        if (tas != null) Destroy(tas.gameObject);
        if (apparence != null)
        {
            apparence.MontrerChauffeur(true);
            apparence.EnleverPlaques();
            apparence.EteindreFeux();
        }
        SonsJeu.MoteurAllume = true;
        bandes = 0f;
        EnCours = false;
        quandFini?.Invoke();
        Destroy(this);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (EnCours && kb != null && kb.spaceKey.wasPressedThisFrame)
            passer = true;
    }

    // ------------------------------------------------------------------ Actions de l'homme

    IEnumerator Attendre(float t)
    {
        float fin = Time.time + t;
        while (Time.time < fin && !passer) yield return null;
    }

    IEnumerator Marcher(Vector3 cible, bool porte = false)
    {
        if (passer) yield break;
        const float vitesse = 1.5f;
        while (!passer)
        {
            Vector3 d = cible - homme.position;
            d.y = 0f;
            if (d.magnitude < 0.08f) break;
            Quaternion vise = Quaternion.LookRotation(d.normalized);
            homme.rotation = Quaternion.RotateTowards(homme.rotation, vise, 360f * Time.deltaTime);
            Vector3 p = homme.position + d.normalized * Mathf.Min(vitesse * Time.deltaTime, d.magnitude);
            homme.position = Sol(p);

            float avantPas = Mathf.Sin(phaseMarche);
            phaseMarche += Time.deltaTime * 7f;
            if (Mathf.Sign(avantPas) != Mathf.Sign(Mathf.Sin(phaseMarche)))
                SonsJeu.Effet("pas", 0.6f, homme.position);
            float a = Mathf.Sin(phaseMarche) * 28f;
            hancheG.localRotation = Quaternion.Euler(a, 0f, 0f);
            hancheD.localRotation = Quaternion.Euler(-a, 0f, 0f);
            epauleG.localRotation = Quaternion.Euler(-a * 0.8f, 0f, 0f);
            epauleD.localRotation = porte ? Quaternion.Euler(0f, 0f, -8f) : Quaternion.Euler(a * 0.8f, 0f, 0f);
            racineHomme.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Cos(phaseMarche)) * 0.04f, 0f);
            yield return null;
        }
        Pose(0f, 0f, 0f);
    }

    IEnumerator Regarder(Vector3 point)
    {
        Vector3 d = point - homme.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) yield break;
        Quaternion vise = Quaternion.LookRotation(d.normalized);
        while (!passer && Quaternion.Angle(homme.rotation, vise) > 2f)
        {
            homme.rotation = Quaternion.RotateTowards(homme.rotation, vise, 300f * Time.deltaTime);
            yield return null;
        }
    }

    // Pose : accroupi (0 a 1), bras en avant (degres), bras leves (degres)
    void Pose(float accroupi, float brasAvant, float brasLeves)
    {
        racineHomme.localPosition = new Vector3(0f, -0.38f * accroupi, 0f);
        hancheG.localRotation = Quaternion.Euler(-75f * accroupi, 0f, 0f);
        hancheD.localRotation = Quaternion.Euler(-75f * accroupi, 0f, 0f);
        Quaternion bras = Quaternion.Euler(-(brasAvant + brasLeves), 0f, 0f);
        epauleG.localRotation = bras;
        epauleD.localRotation = bras;
    }

    IEnumerator Animer(float duree, System.Action<float> pose)
    {
        float t = 0f;
        while (t < 1f && !passer)
        {
            t += Time.deltaTime / duree;
            pose(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
            yield return null;
        }
        pose(1f);
    }

    IEnumerator Accroupir(float d) { yield return Animer(d, t => Pose(t, 60f * t, 0f)); }
    IEnumerator Relever(float d) { yield return Animer(d, t => Pose(1f - t, 60f * (1f - t), 0f)); }
    IEnumerator Lever(float d) { yield return Animer(d, t => Pose(0f, 0f, 150f * t)); }
    IEnumerator Baisser(float d) { yield return Animer(d, t => Pose(0f, 0f, 150f * (1f - t))); }

    // Il arrache la plaque, la garde un instant puis la jette
    IEnumerator Arracher(Transform plaque)
    {
        if (plaque == null) yield break;
        yield return Attendre(0.4f);
        SonsJeu.Effet("plaque", 1f, plaque.position);
        plaque.SetParent(mainD, true);
        plaque.localPosition = new Vector3(0f, -0.12f, 0.05f);
        yield return Relever(0.4f);
        yield return Lever(0.5f);          // il montre la plaque
        yield return Attendre(0.8f);
        yield return Baisser(0.3f);
        plaque.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ Camera et ecran

    // Camera : soit elle suit l'homme, soit elle cadre un gros plan
    bool cadrageFixe;
    Vector3 camPos, camVise;

    void Cadrer(Vector3 position, Vector3 vise) { cadrageFixe = true; camPos = position; camVise = vise; }
    void Suivre() { cadrageFixe = false; }

    IEnumerator CameraCinema()
    {
        while (camIntro != null)
        {
            Vector3 pos, vise;
            if (cadrageFixe || homme == null || !homme.gameObject.activeSelf)
            {
                pos = camPos;
                vise = camVise;
            }
            else
            {
                // Derriere l'homme, un peu sur le cote
                pos = homme.position - homme.forward * 3.8f + homme.right * 1.6f + Vector3.up * 2.3f;
                vise = homme.position + Vector3.up * 1.1f + homme.forward * 1.5f;
            }
            camIntro.transform.position = Vector3.Lerp(camIntro.transform.position, pos, 2.5f * Time.deltaTime);
            Quaternion regard = Quaternion.LookRotation(vise - camIntro.transform.position);
            camIntro.transform.rotation = Quaternion.Slerp(camIntro.transform.rotation, regard, 3.5f * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator Bandes(float cible)
    {
        while (!Mathf.Approximately(bandes, cible))
        {
            bandes = Mathf.MoveTowards(bandes, cible, Time.deltaTime * 1.5f);
            yield return null;
        }
    }

    void OnGUI()
    {
        // Bandes noires de cinema
        if (bandes > 0f)
        {
            float h = Screen.height * 0.11f * bandes;
            Color avant = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), Texture2D.whiteTexture);
            GUI.color = avant;
        }

        GUIStyle st = new GUIStyle(GUI.skin.label);
        st.alignment = TextAnchor.MiddleCenter;
        st.normal.textColor = Color.white;
        st.fontStyle = FontStyle.Bold;

        if (titre != "")
        {
            st.richText = true;
            st.fontSize = 42;
            Ombre(new Rect(0, Screen.height * 0.3f, Screen.width, 120), titre, st);
        }
        if (sousTitre != "")
        {
            st.fontSize = 26;
            st.fontStyle = FontStyle.Italic;
            Ombre(new Rect(0, Screen.height * 0.8f, Screen.width, 50), sousTitre, st);
        }
        if (EnCours && bandes > 0.5f)
        {
            GUIStyle petit = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.LowerRight };
            petit.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
            GUI.Label(new Rect(0, Screen.height - 34, Screen.width - 20, 30), "ESPACE : passer l'introduction", petit);
        }
    }

    static void Ombre(Rect r, string t, GUIStyle st)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st);
        st.normal.textColor = c;
        GUI.Label(r, t, st);
    }

    // ------------------------------------------------------------------ Construction

    // Hauteur du sol sous un point (on ignore la voiture et les decors)
    Vector3 Sol(Vector3 p)
    {
        RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float meilleur = float.MaxValue;
        float y = voiture.transform.position.y - 0.9f;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.attachedRigidbody != null) continue;
            if (h.distance < meilleur) { meilleur = h.distance; y = h.point.y; }
        }
        return new Vector3(p.x, y, p.z);
    }

    void ConstruireTas()
    {
        Transform v = voiture.transform;
        tas = new GameObject("Tas de bidons").transform;
        tas.position = Sol(v.TransformPoint(new Vector3(3.8f, 0f, -2.5f)));
        tas.rotation = v.rotation;
        for (int i = 0; i < 2; i++)
        {
            Transform b = apparence.CreerBidon(tas, new Vector3(i * 0.22f, 0f, 0f), i + 1);
            b.localRotation = Quaternion.Euler(0f, 10f * i, 0f);
            bidonsTas.Add(b);
        }
    }

    void ConstruireHomme()
    {
        Transform v = voiture.transform;
        homme = new GameObject("Homme").transform;
        // Il est debout a cote des hommes qui boivent le the
        Vector3 depart = v.TransformPoint(new Vector3(4.5f, 0f, -4.5f));
        if (groupe != null)
        {
            Vector3 versVoiture = v.position - groupe.transform.position;
            versVoiture.y = 0f;
            depart = groupe.transform.position + versVoiture.normalized * 2.4f;
        }
        homme.position = Sol(depart);
        homme.rotation = v.rotation;

        racineHomme = new GameObject("Corps").transform;
        racineHomme.SetParent(homme, false);
        if (femme) { ConstruireFemme(); return; }

        Material peau = Mat(apparence.couleurPeau);
        Material chemise = Mat(apparence.couleurChemise);
        Material pull = Mat(apparence.couleurPull);
        Material pullFonce = Mat(apparence.couleurPull * 0.7f);
        Material pantalon = Mat(apparence.couleurPantalon);
        Material noir = Mat(new Color(0.05f, 0.05f, 0.05f));
        Material cheveux = Mat(new Color(0.10f, 0.07f, 0.05f));
        Material chechia = Mat(new Color(0.75f, 0.08f, 0.08f));

        // Jambes
        hancheG = Pivot(racineHomme, "Hanche G", new Vector3(-0.1f, 0.9f, 0f));
        hancheD = Pivot(racineHomme, "Hanche D", new Vector3(0.1f, 0.9f, 0f));
        foreach (Transform h in new[] { hancheG, hancheD })
        {
            Piece(h, "Jambe", new Vector3(0f, -0.43f, 0f), new Vector3(0.15f, 0.86f, 0.16f), pantalon);
            Piece(h, "Chaussure", new Vector3(0f, -0.86f, 0.05f), new Vector3(0.13f, 0.08f, 0.27f), noir);
        }

        // Torse : chemise + pull sans manche
        Piece(racineHomme, "Bassin", new Vector3(0f, 0.95f, 0f), new Vector3(0.36f, 0.2f, 0.22f), pantalon);
        Piece(racineHomme, "Torse chemise", new Vector3(0f, 1.33f, 0f), new Vector3(0.4f, 0.56f, 0.22f), chemise);
        Piece(racineHomme, "Pull sans manche", new Vector3(0f, 1.29f, 0f), new Vector3(0.43f, 0.5f, 0.25f), pull);
        Piece(racineHomme, "Bas cotele", new Vector3(0f, 1.06f, 0f), new Vector3(0.44f, 0.05f, 0.26f), pullFonce);
        Piece(racineHomme, "Col V", new Vector3(0f, 1.5f, 0.128f), new Vector3(0.13f, 0.13f, 0.01f), chemise)
            .localRotation = Quaternion.Euler(0f, 0f, 45f);
        Piece(racineHomme, "Col chemise", new Vector3(0f, 1.6f, 0f), new Vector3(0.16f, 0.05f, 0.16f), chemise);

        // Bras (manches de chemise)
        epauleG = Pivot(racineHomme, "Epaule G", new Vector3(-0.26f, 1.55f, 0f));
        epauleD = Pivot(racineHomme, "Epaule D", new Vector3(0.26f, 1.55f, 0f));
        foreach (Transform e in new[] { epauleG, epauleD })
        {
            Piece(e, "Bras", new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.6f, 0.11f), chemise);
            Piece(e, "Main", new Vector3(0f, -0.64f, 0f), new Vector3(0.1f, 0.1f, 0.1f), peau, PrimitiveType.Sphere);
        }
        mainD = Pivot(epauleD, "Prise", new Vector3(0f, -0.66f, 0f));

        // Tete
        Transform t = Pivot(racineHomme, "Tete", new Vector3(0f, 1.62f, 0f));
        Piece(t, "Cou", new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.06f, 0.1f), peau, PrimitiveType.Cylinder);
        Piece(t, "Visage", new Vector3(0f, 0.15f, 0f), new Vector3(0.23f, 0.27f, 0.23f), peau, PrimitiveType.Sphere);
        Piece(t, "Cheveux", new Vector3(0f, 0.19f, -0.03f), new Vector3(0.24f, 0.2f, 0.22f), cheveux, PrimitiveType.Sphere);
        Piece(t, "Chechia", new Vector3(0f, 0.28f, -0.01f), new Vector3(0.21f, 0.05f, 0.21f), chechia, PrimitiveType.Cylinder);
        Piece(t, "Lunettes", new Vector3(0f, 0.17f, 0.113f), new Vector3(0.19f, 0.05f, 0.02f), noir);
        Piece(t, "Nez", new Vector3(0f, 0.13f, 0.12f), new Vector3(0.035f, 0.05f, 0.04f), peau);
        Piece(t, "Moustache", new Vector3(0f, 0.09f, 0.115f), new Vector3(0.11f, 0.022f, 0.02f), cheveux);
        Piece(t, "Barbe", new Vector3(0f, 0.05f, 0.065f), new Vector3(0.19f, 0.08f, 0.13f), cheveux, PrimitiveType.Sphere);
    }

    // La conductrice : jean, veste, foulard
    void ConstruireFemme()
    {
        Material peau = Mat(apparence.couleurPeau);
        Material jean = Mat(apparence.couleurJean);
        Material veste = Mat(apparence.couleurVeste);
        Material vesteFonce = Mat(apparence.couleurVeste * 0.7f);
        Material haut = Mat(apparence.couleurHaut);
        Material foulard = Mat(apparence.couleurFoulard);
        Material foulardFonce = Mat(apparence.couleurFoulard * 0.75f);
        Material noir = Mat(new Color(0.05f, 0.05f, 0.05f));

        // Jambes en jean
        hancheG = Pivot(racineHomme, "Hanche G", new Vector3(-0.09f, 0.9f, 0f));
        hancheD = Pivot(racineHomme, "Hanche D", new Vector3(0.09f, 0.9f, 0f));
        foreach (Transform h in new[] { hancheG, hancheD })
        {
            Piece(h, "Jambe", new Vector3(0f, -0.43f, 0f), new Vector3(0.14f, 0.86f, 0.15f), jean);
            Piece(h, "Chaussure", new Vector3(0f, -0.86f, 0.04f), new Vector3(0.12f, 0.08f, 0.25f), noir);
        }

        // Haut clair + veste ouverte
        Piece(racineHomme, "Bassin", new Vector3(0f, 0.95f, 0f), new Vector3(0.34f, 0.2f, 0.21f), jean);
        Piece(racineHomme, "Haut", new Vector3(0f, 1.33f, 0f), new Vector3(0.36f, 0.56f, 0.2f), haut);
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(racineHomme, "Pan veste", new Vector3(c * 0.12f, 1.28f, 0f), new Vector3(0.16f, 0.62f, 0.23f), veste);
            Piece(racineHomme, "Revers", new Vector3(c * 0.07f, 1.47f, 0.118f), new Vector3(0.05f, 0.22f, 0.01f), vesteFonce)
                .localRotation = Quaternion.Euler(0f, 0f, c * -15f);
        }

        // Bras : manches de veste
        epauleG = Pivot(racineHomme, "Epaule G", new Vector3(-0.24f, 1.55f, 0f));
        epauleD = Pivot(racineHomme, "Epaule D", new Vector3(0.24f, 1.55f, 0f));
        foreach (Transform e in new[] { epauleG, epauleD })
        {
            Piece(e, "Bras", new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.6f, 0.11f), veste);
            Piece(e, "Main", new Vector3(0f, -0.64f, 0f), new Vector3(0.09f, 0.09f, 0.09f), peau, PrimitiveType.Sphere);
        }
        mainD = Pivot(epauleD, "Prise", new Vector3(0f, -0.66f, 0f));

        // Tete et foulard
        Transform t = Pivot(racineHomme, "Tete", new Vector3(0f, 1.62f, 0f));
        Piece(t, "Cou", new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.06f, 0.1f), foulard, PrimitiveType.Cylinder);
        Piece(t, "Visage", new Vector3(0f, 0.15f, 0.01f), new Vector3(0.21f, 0.25f, 0.21f), peau, PrimitiveType.Sphere);
        Piece(t, "Foulard", new Vector3(0f, 0.18f, -0.025f), new Vector3(0.25f, 0.29f, 0.24f), foulard, PrimitiveType.Sphere);
        Piece(t, "Tour du visage", new Vector3(0f, 0.15f, 0.06f), new Vector3(0.235f, 0.27f, 0.12f), foulard, PrimitiveType.Sphere);
        Piece(t, "Pan foulard", new Vector3(0f, -0.01f, -0.02f), new Vector3(0.32f, 0.1f, 0.24f), foulardFonce, PrimitiveType.Sphere);
        Piece(t, "Face", new Vector3(0f, 0.14f, 0.075f), new Vector3(0.15f, 0.19f, 0.08f), peau, PrimitiveType.Sphere);
        Piece(t, "Nez", new Vector3(0f, 0.13f, 0.12f), new Vector3(0.03f, 0.045f, 0.035f), peau);
        Piece(t, "Yeux", new Vector3(0f, 0.17f, 0.112f), new Vector3(0.11f, 0.02f, 0.01f), noir);
    }

    static Transform Pivot(Transform parent, string nom, Vector3 pos)
    {
        Transform t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static Transform Piece(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat,
                           PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Collider col = go.GetComponent<Collider>();
        col.enabled = false;
        Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Material Mat(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        return m;
    }
}
