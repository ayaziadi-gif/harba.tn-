using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Contrebande Tunisie - le DECOR 3D du menu (ajoute par GestionMissions : rien a placer dans la scene)
// ACCUEIL      : la camera tourne lentement autour du pick-up dans la cour de Ben Guerdane, la nuit.
//                Le personnage choisi est debout a cote du pick-up (il parle en derja, il bouge),
//                les autres personnages debloques trainent autour. Lanterne en cuivre, lumiere chaude.
// GALERIE      : un "studio" facon maison de Sidi Bou Said (mur blanc chaux, portes bleues cloutees,
//                zellige, lanternes, bougainvilliers) avec les 6 personnages sur des socles.
//                Les personnages pas encore debloques sont des silhouettes noires.
// PRESENTATION : la cinematique quand un personnage est debloque (projecteur, confettis).
// VITRINE      : le personnage en petit (victoire ou defaite) dans l'ecran des resultats.
public class DecorMenu : MonoBehaviour
{
    public enum Mode { Rien, Accueil, Galerie, Presentation }
    public Mode ModeActuel { get; private set; }

    static readonly Vector3 STUDIO = new Vector3(0f, 220f, -860f);
    static readonly Vector3 VITRINE = new Vector3(60f, 220f, -860f);

    // Les portraits (pour les cartes et le bandeau des repliques pendant la mission)
    static readonly Dictionary<string, RenderTexture> portraits = new Dictionary<string, RenderTexture>();
    // Une tenue a change : le portrait sera refait la prochaine fois
    public static void OublierPortrait(Heros.Fiche f)
    {
        if (f == null) return;
        RenderTexture rt;
        if (portraits.TryGetValue(f.id, out rt) && rt != null) rt.Release();
        portraits.Remove(f.id);
    }

    public static Texture Portrait(Heros.Fiche f, bool silhouette = false)
    {
        RenderTexture rt;
        return f != null && portraits.TryGetValue(f.id + (silhouette ? "_s" : ""), out rt) && rt != null ? rt : null;
    }

    VoitureController voiture;
    Camera cam;
    bool camPrise;
    CameraClearFlags fondAvant;
    Color couleurAvant;
    float fovAvant;
    bool brumeAvant;
    Vector3 posCam;
    Quaternion rotCam;
    float debutMode;

    // ---- Accueil
    Transform accueil;
    public HerosVivant HerosAccueil { get; private set; }
    readonly List<HerosVivant> figurants = new List<HerosVivant>();
    public string Bulle { get; private set; }
    public float DebutBulle { get; private set; }
    float prochaineBulle;

    // ---- Studio
    Transform studio;
    readonly List<HerosVivant> socles = new List<HerosVivant>();
    readonly List<Transform> piedestaux = new List<Transform>();
    Light projecteur;
    readonly List<Light> lanternes = new List<Light>();
    public int Focus { get; private set; }
    readonly List<float> rotations = new List<float>();

    // ---- Presentation
    public Heros.Fiche Presente { get; private set; }
    public float TempsPresentation { get { return Time.unscaledTime - debutMode; } }
    HerosVivant ombrePresentee;
    bool revele;
    readonly List<Transform> confettis = new List<Transform>();
    readonly List<Vector3> vitessesConfettis = new List<Vector3>();

    // ---- Vitrine (resultats)
    Transform vitrine;
    Camera camVitrine;
    RenderTexture rtVitrine;
    HerosVivant herosVitrine;

    void Awake()
    {
        voiture = FindAnyObjectByType<VoitureController>();
        portraitsEnCours = false;
    }

    Camera Cam
    {
        get
        {
            if (cam == null) cam = CameraJeu.Principale != null ? CameraJeu.Principale : Camera.main;
            return cam;
        }
    }

    // ------------------------------------------------------------------ Changer de mode

    public void Accueil()
    {
        if (ModeActuel == Mode.Accueil) return;
        CacherStudio();
        ModeActuel = Mode.Accueil;
        debutMode = Time.unscaledTime;
        PrendreCamera(false);
        ConstruireAccueil();
        prochaineBulle = Time.unscaledTime + 2.2f;
        Bulle = "";
        StartCoroutine(PortraitsDe(new List<Heros.Fiche> { Heros.Choisi }));
    }

    public void Galerie(int focus)
    {
        CacherAccueil();
        ModeActuel = Mode.Galerie;
        debutMode = Time.unscaledTime;
        PrendreCamera(true);
        ConstruireStudio();
        foreach (HerosVivant h in socles) if (h != null) h.gameObject.SetActive(true);
        foreach (Transform p in piedestaux) p.gameObject.SetActive(true);
        foreach (Light l in lanternes) l.intensity = 2.2f;
        ChoisirFocus(focus);
        StartCoroutine(PortraitsDe(Heros.Tous));
    }

    public void Presentation(Heros.Fiche f)
    {
        CacherAccueil();
        ModeActuel = Mode.Presentation;
        debutMode = Time.unscaledTime;
        Presente = f;
        revele = false;
        PrendreCamera(true);
        ConstruireStudio();
        int i = Heros.Index(f);
        for (int k = 0; k < socles.Count; k++)
        {
            bool lui = k == i;
            if (socles[k] != null) socles[k].gameObject.SetActive(false);
            piedestaux[k].gameObject.SetActive(lui);
        }
        foreach (Light l in lanternes) l.intensity = 0.3f;
        Focus = i;
        // d'abord une silhouette noire... puis le vrai personnage apparait
        if (ombrePresentee != null) Destroy(ombrePresentee.gameObject);
        ombrePresentee = HerosVivant.Creer(f, PositionSocle(i), Quaternion.Euler(0f, 180f, 0f), studio, true);
        SonsJeu.Effet("notif", 0.8f);
    }

    public void Rien()
    {
        if (ModeActuel == Mode.Rien) return;
        ModeActuel = Mode.Rien;
        CacherAccueil();
        CacherStudio();
        RendreCamera();
    }

    void PrendreCamera(bool studioFond)
    {
        Camera c = Cam;
        if (c == null) return;
        if (!camPrise)
        {
            fondAvant = c.clearFlags;
            couleurAvant = c.backgroundColor;
            fovAvant = c.fieldOfView;
            brumeAvant = RenderSettings.fog;
            posCam = c.transform.position;
            rotCam = c.transform.rotation;
            camPrise = true;
        }
        CameraJeu.Pause = true;
        if (studioFond)
        {
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
            RenderSettings.fog = false;
        }
        else
        {
            c.clearFlags = fondAvant;
            c.backgroundColor = couleurAvant;
            RenderSettings.fog = brumeAvant;
        }
    }

    void RendreCamera()
    {
        if (!camPrise) return;
        camPrise = false;
        Camera c = Cam;
        if (c != null)
        {
            c.clearFlags = fondAvant;
            c.backgroundColor = couleurAvant;
            c.fieldOfView = fovAvant;
        }
        RenderSettings.fog = brumeAvant;
        CameraJeu.Pause = false;
    }

    void OnDestroy()
    {
        RendreCamera();
        if (rtVitrine != null) rtVitrine.Release();
    }

    // ------------------------------------------------------------------ ACCUEIL

    void ConstruireAccueil()
    {
        CacherAccueil();
        if (voiture == null) voiture = FindAnyObjectByType<VoitureController>();
        if (voiture == null) return;
        Transform v = voiture.transform;
        accueil = new GameObject("Decor menu").transform;
        accueil.SetPositionAndRotation(v.position, Quaternion.Euler(0f, v.eulerAngles.y, 0f));

        // le personnage choisi, a cote de la portiere
        Heros.Fiche choisi = Heros.Choisi;
        HerosAccueil = HerosVivant.Creer(choisi, accueil.TransformPoint(new Vector3(-2.1f, 0f, 0.7f)), accueil.rotation * Quaternion.Euler(0f, -40f, 0f), accueil);
        HerosAccueil.CollerAuSol = true;
        HerosAccueil.IgnorerPourLeSol(v);

        // les autres personnages debloques trainent autour
        // (Phase 5) la 2e place etait derriere les boutons du menu : maintenant a l'arriere du pick-up, bien visible
        Vector3[] places = { new Vector3(-3.9f, 0f, -1.3f), new Vector3(-3.0f, 0f, -2.8f), new Vector3(-4.9f, 0f, 0.4f) };
        float[] angles = { -60f, -20f, -80f };
        int n = 0;
        foreach (Heros.Fiche f in Heros.Tous)
        {
            if (f == choisi || !Heros.Debloque(f) || n >= places.Length) continue;
            HerosVivant h = HerosVivant.Creer(f, accueil.TransformPoint(places[n]), accueil.rotation * Quaternion.Euler(0f, angles[n], 0f), accueil);
            h.CollerAuSol = true;
            h.IgnorerPourLeSol(v);
            h.RegarderVers = HerosAccueil.Os.tete;
            figurants.Add(h);
            n++;
        }

        // lanterne en cuivre posee par terre + lumieres chaudes
        // (Phase 5) plus petite et un peu derriere le personnage, contre le pick-up : elle ne coupe plus l'image en deux
        Transform lant = ModeleHeros.Pivot(accueil, "Lanterne", new Vector3(-1.5f, 0f, -0.9f));
        Lanterne(lant, 0.6f);
        Lumiere(accueil, "Lumiere lanterne", new Vector3(-1.6f, 1.0f, -0.6f), new Color(1f, 0.62f, 0.3f), 3.2f, 9f);
        Lumiere(accueil, "Lumiere bleue (contre-jour)", new Vector3(-2.6f, 2.6f, -1.6f), new Color(0.35f, 0.55f, 1f), 2.5f, 7f);
        Lumiere(accueil, "Lumiere visage", new Vector3(-3.5f, 1.9f, 3.2f), new Color(1f, 0.85f, 0.7f), 1.6f, 6f);
    }

    void CacherAccueil()
    {
        if (accueil != null) Destroy(accueil.gameObject);
        accueil = null;
        HerosAccueil = null;
        figurants.Clear();
    }

    // Clic sur le personnage du menu : il reagit
    public void Taquiner()
    {
        if (HerosAccueil == null) return;
        HerosAccueil.Jouer(HerosVivant.Anim.Reaction, 0.6f, HerosVivant.Anim.Attente);
        NouvelleBulle(Random.value < 0.5f ? "Chbik ?! Ma tmessnich ya5i !" : HerosAccueil.Fiche.Dire(Heros.Moment.Menu));
    }

    public void Dire(string texte, HerosVivant.Anim anim = HerosVivant.Anim.Attente)
    {
        if (HerosAccueil == null) return;
        if (anim != HerosVivant.Anim.Attente) HerosAccueil.Jouer(anim, 2.2f);
        NouvelleBulle(texte);
    }

    void NouvelleBulle(string t)
    {
        Bulle = t;
        DebutBulle = Time.unscaledTime;
        prochaineBulle = Time.unscaledTime + 8f;
        if (HerosAccueil != null) HerosAccueil.Parler(Mathf.Clamp(t.Length / 20f, 1f, 3f));
    }

    // Le personnage du menu a change (choix dans la galerie)
    public void Rafraichir()
    {
        if (ModeActuel == Mode.Accueil) { ModeActuel = Mode.Rien; Accueil(); }
    }

    // ------------------------------------------------------------------ STUDIO (galerie)

    Vector3 PositionSocle(int i)
    {
        float x = (i - 2.5f) * 2.3f;
        return STUDIO + new Vector3(x, 0.25f, 0.4f + Mathf.Abs(i - 2.5f) * 0.45f);
    }

    void ConstruireStudio()
    {
        if (studio != null)
        {
            studio.gameObject.SetActive(true);
            // mettre a jour les silhouettes (un personnage a peut-etre ete debloque)
            for (int i = 0; i < Heros.Tous.Count; i++)
            {
                Heros.Fiche f = Heros.Tous[i];
                bool sil = !Heros.Debloque(f);
                if (socles[i] == null || socles[i].Silhouette != sil || (!sil && socles[i].Tenue != Tenues.Signature(f)))
                {
                    if (socles[i] != null) Destroy(socles[i].gameObject);
                    socles[i] = HerosVivant.Creer(f, PositionSocle(i), Quaternion.Euler(0f, 180f + rotations[i], 0f), studio, sil);
                    Lueur(piedestaux[i], sil ? new Color(0.5f, 0.12f, 0.1f) : f.theme);
                }
            }
            return;
        }
        studio = new GameObject("Studio des personnages").transform;
        studio.position = Vector3.zero;
        ModeleHeros.Atelier a = new ModeleHeros.Atelier(false);
        Transform s = studio;
        Vector3 o = STUDIO;

        // Sol en terre cuite avec joints
        ModeleHeros.Piece(s, "Sol", o + new Vector3(0f, -0.1f, 1f), new Vector3(18f, 0.2f, 12f), a.Mat(new Color(0.70f, 0.38f, 0.24f), 0.15f));
        Material joint = a.Mat(new Color(0.55f, 0.28f, 0.18f));
        for (int i = -8; i <= 8; i++) ModeleHeros.Piece(s, "Joint", o + new Vector3(i * 1.0f, 0.001f, 1f), new Vector3(0.03f, 0.01f, 12f), joint);
        for (int i = -5; i <= 6; i++) ModeleHeros.Piece(s, "Joint", o + new Vector3(0f, 0.001f, i * 1.0f), new Vector3(18f, 0.01f, 0.03f), joint);
        // Tapis kilim devant les socles
        ModeleHeros.Piece(s, "Kilim", o + new Vector3(0f, 0.01f, -0.9f), new Vector3(12f, 0.01f, 1.4f), a.Mat(new Color(0.62f, 0.12f, 0.12f)));
        for (int i = 0; i < 3; i++)
            ModeleHeros.Piece(s, "Kilim motif", o + new Vector3(0f, 0.016f, -1.4f + i * 0.5f), new Vector3(11.6f, 0.01f, 0.08f), a.Mat(i == 1 ? new Color(0.95f, 0.8f, 0.3f) : new Color(0.1f, 0.3f, 0.55f)));

        // Mur blanc chaux, soubassement en zellige
        ModeleHeros.Piece(s, "Mur", o + new Vector3(0f, 3f, 4.2f), new Vector3(18f, 6f, 0.3f), a.Mat(new Color(0.96f, 0.94f, 0.89f), 0.05f));
        for (int c = -1; c <= 1; c += 2)
            ModeleHeros.Piece(s, "Mur cote", o + new Vector3(c * 9f, 3f, 1f), new Vector3(0.3f, 6f, 12f), a.Mat(new Color(0.93f, 0.91f, 0.86f), 0.05f));
        Transform z = ModeleHeros.Piece(s, "Zellige", o + new Vector3(0f, 0.7f, 4.04f), new Vector3(18f, 1.2f, 1f), MatZellige(18f / 1.2f), PrimitiveType.Quad);
                ModeleHeros.Piece(s, "Frise", o + new Vector3(0f, 1.33f, 4.03f), new Vector3(18f, 0.06f, 0.05f), a.Mat(new Color(0.07f, 0.33f, 0.62f)));

        // Portes bleues de Sidi Bou Said
        foreach (float x in new[] { -6.2f, 6.2f })
            Porte(s, a, o + new Vector3(x, 0f, 4.02f));
        // Fenetre avec moucharabieh bleu au centre, en haut
        Transform f0 = ModeleHeros.Pivot(s, "Fenetre", o + new Vector3(0f, 4.1f, 4.0f));
        ModeleHeros.Piece(f0, "Cadre", Vector3.zero, new Vector3(1.6f, 1.1f, 0.1f), a.Mat(new Color(0.06f, 0.36f, 0.66f)));
        for (int i = -3; i <= 3; i++) ModeleHeros.Piece(f0, "Barreau", new Vector3(i * 0.2f, 0f, -0.06f), new Vector3(0.04f, 1f, 0.04f), a.Mat(new Color(0.03f, 0.2f, 0.4f)));
        for (int i = -2; i <= 2; i++) ModeleHeros.Piece(f0, "Barreau", new Vector3(0f, i * 0.2f, -0.06f), new Vector3(1.5f, 0.04f, 0.04f), a.Mat(new Color(0.03f, 0.2f, 0.4f)));

        // Bougainvilliers (fleurs roses sur le mur) et poteries
        Material rose = a.Mat(new Color(0.85f, 0.15f, 0.55f)), feuille = a.Mat(new Color(0.15f, 0.45f, 0.2f));
        System.Random r = new System.Random(7);
        for (int i = 0; i < 70; i++)
        {
            float x = -8.6f + (float)r.NextDouble() * 4.2f + (i % 2 == 0 ? 0f : 13f);
            float y = 3.4f + (float)r.NextDouble() * 2.4f;
            ModeleHeros.Piece(s, "Bougainvillier", o + new Vector3(x, y, 4.0f - (float)r.NextDouble() * 0.3f), Vector3.one * (0.2f + (float)r.NextDouble() * 0.25f), i % 3 == 0 ? feuille : rose, PrimitiveType.Sphere);
        }
        foreach (float x in new[] { -8.0f, -4.4f, 4.4f, 8.0f })
        {
            ModeleHeros.Piece(s, "Jarre", o + new Vector3(x, 0.45f, 3.4f), new Vector3(0.6f, 0.9f, 0.6f), a.Mat(new Color(0.78f, 0.42f, 0.24f)), PrimitiveType.Sphere);
            ModeleHeros.Piece(s, "Col jarre", o + new Vector3(x, 0.95f, 3.4f), new Vector3(0.3f, 0.12f, 0.3f), a.Mat(new Color(0.7f, 0.36f, 0.2f)), PrimitiveType.Cylinder);
            ModeleHeros.Piece(s, "Motif jarre", o + new Vector3(x, 0.55f, 3.4f), new Vector3(0.61f, 0.05f, 0.61f), a.Mat(new Color(0.15f, 0.12f, 0.1f)), PrimitiveType.Cylinder);
        }

        // Lanternes en cuivre suspendues
        lanternes.Clear();
        foreach (float x in new[] { -3.5f, 3.5f })
        {
            Transform l = ModeleHeros.Pivot(s, "Lanterne", o + new Vector3(x, 3.4f, 2.4f));
            Lanterne(l, 1.1f);
            ModeleHeros.Piece(l, "Chaine", new Vector3(0f, 1.6f, 0f), new Vector3(0.02f, 1.6f, 0.02f), a.Mat(new Color(0.3f, 0.2f, 0.1f)));
            lanternes.Add(Lumiere(s, "Lumiere lanterne", o + new Vector3(x, 3.6f, 2.0f), new Color(1f, 0.6f, 0.28f), 2.2f, 10f));
        }
        lanternes.Add(Lumiere(s, "Lumiere generale", o + new Vector3(0f, 3.5f, -3.5f), new Color(1f, 0.92f, 0.82f), 2.4f, 16f));
        Light fill = Lumiere(s, "Contre-jour bleu", o + new Vector3(0f, 2.5f, 3.2f), new Color(0.35f, 0.55f, 1f), 1.6f, 9f);
        lanternes.Add(fill);

        // Projecteur sur le personnage regarde
        projecteur = new GameObject("Projecteur").AddComponent<Light>();
        projecteur.transform.SetParent(s, false);
        projecteur.type = LightType.Spot;
        projecteur.spotAngle = 38f;
        projecteur.range = 14f;
        projecteur.intensity = 9f;
        projecteur.color = new Color(1f, 0.93f, 0.8f);
        projecteur.shadows = LightShadows.Soft;

        // Les socles et les personnages
        socles.Clear(); piedestaux.Clear(); rotations.Clear();
        for (int i = 0; i < Heros.Tous.Count; i++)
        {
            Heros.Fiche fi = Heros.Tous[i];
            bool sil = !Heros.Debloque(fi);
            Vector3 p = PositionSocle(i);
            Transform ped = ModeleHeros.Pivot(s, "Socle " + fi.nom, p - Vector3.up * 0.25f);
            ModeleHeros.Piece(ped, "Socle", new Vector3(0f, 0.125f, 0f), new Vector3(1.1f, 0.125f, 1.1f), a.Mat(new Color(0.12f, 0.12f, 0.15f), 0.6f), PrimitiveType.Cylinder);
            ModeleHeros.Piece(ped, "Anneau dore", new Vector3(0f, 0.24f, 0f), new Vector3(1.14f, 0.015f, 1.14f), a.Or(), PrimitiveType.Cylinder);
            ModeleHeros.Piece(ped, "Zellige du socle", new Vector3(0f, 0.252f, 0f), new Vector3(0.9f, 0.004f, 0.9f), MatZellige(3f), PrimitiveType.Cylinder);
            Transform lu = ModeleHeros.Piece(ped, "Lueur", new Vector3(0f, 0.04f, 0f), new Vector3(1.16f, 0.03f, 1.16f), ModeleHeros.Lumineux(Color.white, 1f), PrimitiveType.Cylinder);
            lu.name = "Lueur";
            Lueur(ped, sil ? new Color(0.5f, 0.12f, 0.1f) : fi.theme);
            piedestaux.Add(ped);
            rotations.Add(0f);
            socles.Add(HerosVivant.Creer(fi, p, Quaternion.Euler(0f, 180f, 0f), s, sil));
        }
    }

    void Lueur(Transform ped, Color c)
    {
        Transform l = ped.Find("Lueur");
        if (l == null) return;
        Renderer r = l.GetComponent<Renderer>();
        if (r == null) return;
        r.material.SetColor("_EmissionColor", c * 2.5f);
        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
    }

    void CacherStudio()
    {
        if (studio != null) studio.gameObject.SetActive(false);
        if (ombrePresentee != null) Destroy(ombrePresentee.gameObject);
        foreach (Transform t in confettis) if (t != null) Destroy(t.gameObject);
        confettis.Clear();
        vitessesConfettis.Clear();
        Presente = null;
    }

    public void ChoisirFocus(int i)
    {
        Focus = Mathf.Clamp(i, 0, Heros.Tous.Count - 1);
        if (Focus < socles.Count && socles[Focus] != null)
        {
            socles[Focus].Jouer(HerosVivant.Anim.Salut, 1.4f);
            if (!socles[Focus].Silhouette) socles[Focus].Parler(1.2f);
        }
    }

    public HerosVivant HerosFocus { get { return Focus < socles.Count ? socles[Focus] : null; } }

    // Glisser la souris : le personnage tourne sur son socle
    public void Tourner(float dx)
    {
        if (Focus >= rotations.Count) return;
        rotations[Focus] -= dx * 0.4f;
    }

    public void JouerAnim(HerosVivant.Anim a, float duree)
    {
        HerosVivant h = ModeActuel == Mode.Presentation ? null : HerosFocus;
        if (h == null) return;
        if (a == HerosVivant.Anim.Marche) { StartCoroutine(Defile(h)); return; }
        h.Jouer(a, duree);
        if (!h.Silhouette)
        {
            Heros.Moment m = a == HerosVivant.Anim.Victoire ? Heros.Moment.Victoire : a == HerosVivant.Anim.Defaite ? Heros.Moment.Defaite : Heros.Moment.Menu;
            h.Parler(1.6f);
            DireStudio = h.Fiche.Dire(m);
            debutDireStudio = Time.unscaledTime;
        }
    }

    public string DireStudio { get; private set; }
    float debutDireStudio;
    public float TempsDireStudio { get { return Time.unscaledTime - debutDireStudio; } }

    HerosVivant enDefile;

    // le personnage fait quelques pas sur le socle (sa demarche)
    IEnumerator Defile(HerosVivant h)
    {
        if (enDefile != null) yield break;
        enDefile = h;
        Vector3 depart = h.transform.position;
        Quaternion rot = h.transform.rotation;
        h.VitesseMarche = 0.5f;
        float t = 0f;
        Vector3 droite = h.transform.right * 0.35f;
        while (t < 3f && h != null)
        {
            Vector3 cible = depart + (t < 1.5f ? droite : -droite);
            h.MarcherVers(cible);
            t += Time.deltaTime;
            yield return null;
        }
        enDefile = null;
        if (h == null) yield break;
        h.transform.position = depart;
        h.transform.rotation = rot;
        h.Jouer(HerosVivant.Anim.Attente);
    }

    // ------------------------------------------------------------------ Camera et animation du decor

    void LateUpdate()
    {
        if (ModeActuel == Mode.Rien) return;
        Camera c = Cam;
        if (c == null) return;
        CameraJeu.Pause = true;
        float t = Time.unscaledTime - debutMode;
        Vector3 pos;
        Vector3 vise;
        float fov = 45f;

        if (ModeActuel == Mode.Accueil)
        {
            if (accueil == null || HerosAccueil == null) { ConstruireAccueil(); if (accueil == null) return; }
            // la bulle de dialogue
            if (Time.unscaledTime > prochaineBulle) NouvelleBulle(HerosAccueil.Fiche.Dire(Heros.Moment.Menu));
            if (!string.IsNullOrEmpty(Bulle) && Time.unscaledTime - DebutBulle > 5.5f) Bulle = "";
            HerosAccueil.RegarderVers = c.transform;

            // lent travelling autour du pick-up et du personnage (et un "plongeon" au debut)
            Vector3 centre = HerosAccueil.transform.position + Vector3.up * 1.2f;
            float intro = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 4f));
            float angle = Mathf.Lerp(-70f, -38f, intro) + Mathf.Sin(t * 0.07f) * 16f;
            float dist = Mathf.Lerp(10f, 4.6f, intro) + Mathf.Sin(t * 0.11f) * 0.4f;
            float haut = Mathf.Lerp(3.8f, 0.35f, intro) + Mathf.Sin(t * 0.09f) * 0.15f;
            Vector3 dir = accueil.rotation * (Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
            pos = centre + dir * dist + Vector3.up * haut;
            pos = Collision(centre, pos);
            Vector3 droite = Vector3.Cross(Vector3.up, (centre - pos).normalized);
            vise = centre - droite * 1.25f * Mathf.Lerp(0.3f, 1f, intro) - Vector3.up * 0.1f;   // le personnage a droite de l'ecran
            fov = 42f;
        }
        else
        {
            if (studio == null) return;
            // les personnages tournent quand on glisse la souris
            for (int i = 0; i < socles.Count; i++)
                if (socles[i] != null && socles[i] != enDefile) socles[i].transform.rotation = Quaternion.Euler(0f, 180f + rotations[i], 0f);
            Vector3 p = PositionSocle(Focus);
            projecteur.transform.position = p + new Vector3(0f, 4.6f, -2.4f);
            projecteur.transform.LookAt(p + Vector3.up * 1f);

            if (ModeActuel == Mode.Presentation) AnimerPresentation(t, p, out pos, out vise, out fov);
            else
            {
                float b = Mathf.Sin(t * 0.3f) * 0.08f;
                pos = p + new Vector3(-0.7f + b, 1.5f, -4.0f);
                vise = p + new Vector3(-0.95f, 1.0f, 0f);
                fov = 40f;
                projecteur.intensity = Mathf.Lerp(projecteur.intensity, Heros.Debloque(Heros.Tous[Focus]) ? 9f : 4f, Time.unscaledDeltaTime * 4f);
                for (int i = 0; i < socles.Count; i++)
                    if (socles[i] != null) socles[i].RegarderVers = i == Focus ? c.transform : null;
            }
        }

        // mouvement doux de la camera
        float k = 1f - Mathf.Exp(-(ModeActuel == Mode.Accueil ? 30f : 5f) * Time.unscaledDeltaTime);
        if (t < 0.05f) k = 1f;
        posCam = Vector3.Lerp(posCam, pos, k);
        rotCam = Quaternion.Slerp(rotCam, Quaternion.LookRotation(vise - pos), k);
        c.transform.SetPositionAndRotation(posCam, rotCam);
        c.fieldOfView = Mathf.Lerp(c.fieldOfView, fov, k);
    }

    void AnimerPresentation(float t, Vector3 p, out Vector3 pos, out Vector3 vise, out float fov)
    {
        // 0-1.3 s : silhouette dans le noir ; 1.3 s : eclair, le personnage apparait, confettis
        if (!revele && t > 1.3f)
        {
            revele = true;
            if (ombrePresentee != null) Destroy(ombrePresentee.gameObject);
            HerosVivant h = socles[Focus];
            if (h == null || h.Silhouette)
            {
                if (h != null) Destroy(h.gameObject);
                h = HerosVivant.Creer(Presente, PositionSocle(Focus), Quaternion.Euler(0f, 180f, 0f), studio, false);
                socles[Focus] = h;
                Lueur(piedestaux[Focus], Presente.theme);
            }
            h.gameObject.SetActive(true);
            h.Jouer(HerosVivant.Anim.Victoire, 2.6f, HerosVivant.Anim.Salut);
            StartCoroutine(SalutPuisAttente(h));
            h.Parler(2.5f);
            Confettis(p);
            SonsJeu.Effet("bip_fort", 0.8f);
        }
        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 4.5f));
        pos = p + new Vector3(Mathf.Lerp(1.6f, -0.5f, a), Mathf.Lerp(0.5f, 1.45f, a), Mathf.Lerp(-7.5f, -3.4f, a));
        vise = p + new Vector3(Mathf.Lerp(0f, -0.75f, a), Mathf.Lerp(1.2f, 1.05f, a), 0f);
        fov = Mathf.Lerp(34f, 40f, a);
        projecteur.intensity = revele ? Mathf.Lerp(projecteur.intensity, 11f, Time.unscaledDeltaTime * 3f) : Mathf.Lerp(0f, 3f, t);
        foreach (Light l in lanternes) l.intensity = Mathf.Lerp(l.intensity, revele ? 1.4f : 0.2f, Time.unscaledDeltaTime * 1.5f);
        if (socles[Focus] != null) socles[Focus].RegarderVers = Cam != null ? Cam.transform : null;
        // les confettis tombent
        for (int i = 0; i < confettis.Count; i++)
        {
            if (confettis[i] == null) continue;
            Vector3 v = vitessesConfettis[i];
            v.y = Mathf.Max(-1.4f, v.y - 3f * Time.unscaledDeltaTime);
            vitessesConfettis[i] = v;
            confettis[i].position += v * Time.unscaledDeltaTime;
            confettis[i].Rotate(200f * Time.unscaledDeltaTime, 150f * Time.unscaledDeltaTime, 0f);
            if (confettis[i].position.y < STUDIO.y) { Destroy(confettis[i].gameObject); confettis[i] = null; }
        }
    }

    IEnumerator SalutPuisAttente(HerosVivant h)
    {
        yield return new WaitForSecondsRealtime(4.2f);
        if (h != null) h.Jouer(HerosVivant.Anim.Attente);
    }

    void Confettis(Vector3 p)
    {
        Color[] couleurs = { StyleUI.Rouge, Color.white, StyleUI.Or, StyleUI.Bleu, Heros.Tous[Focus].theme };
        List<Material> mats = new List<Material>();
        foreach (Color c in couleurs) mats.Add(ModeleHeros.Lumineux(c, 0.6f));
        for (int i = 0; i < 90; i++)
        {
            Transform c = ModeleHeros.Piece(studio, "Confetti", p + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(2.6f, 4.5f), Random.Range(-1.2f, 0.8f)),
                                            new Vector3(0.06f, 0.06f, 0.006f), mats[i % mats.Count]);
            c.rotation = Random.rotation;
            confettis.Add(c);
            vitessesConfettis.Add(new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.5f, 2.5f), Random.Range(-0.6f, 0.4f)));
        }
    }

    // la camera ne doit pas passer a travers un mur de la cour
    Vector3 Collision(Vector3 centre, Vector3 voulu)
    {
        Vector3 d = voulu - centre;
        RaycastHit[] hits = Physics.RaycastAll(centre, d.normalized, d.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float min = d.magnitude;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.attachedRigidbody != null) continue;
            if (voiture != null && h.transform.IsChildOf(voiture.transform)) continue;
            if (accueil != null && h.transform.IsChildOf(accueil)) continue;
            if (h.distance < min) min = h.distance;
        }
        if (min < d.magnitude) return centre + d.normalized * Mathf.Max(1.6f, min - 0.4f);
        return voulu;
    }

    // ------------------------------------------------------------------ PORTRAITS

    static bool portraitsEnCours;

    IEnumerator PortraitsDe(List<Heros.Fiche> liste)
    {
        yield return null;
        while (portraitsEnCours) yield return null;
        portraitsEnCours = true;
        try
        {
            yield return PortraitsInterne(liste);
        }
        finally { portraitsEnCours = false; }
    }

    IEnumerator PortraitsInterne(List<Heros.Fiche> liste)
    {
        // une petite cabine photo a cote du studio
        Transform cabine = new GameObject("Cabine photo").transform;
        Vector3 o = STUDIO + new Vector3(0f, 0f, -30f);
        ModeleHeros.Atelier a = new ModeleHeros.Atelier(false);
        ModeleHeros.Piece(cabine, "Fond", o + new Vector3(0f, 1.6f, 1.2f), new Vector3(3f, 3f, 0.1f), MatZellige(3f / 1.2f * 0.6f), PrimitiveType.Quad);
        Lumiere(cabine, "Lumiere", o + new Vector3(-0.6f, 2.2f, -1.2f), new Color(1f, 0.9f, 0.8f), 4f, 6f);
        Lumiere(cabine, "Lumiere 2", o + new Vector3(0.8f, 1.6f, -0.8f), new Color(1f, 0.7f, 0.45f), 2f, 5f);
        Camera c = new GameObject("Camera portrait").AddComponent<Camera>();
        c.transform.SetParent(cabine, false);
        c.enabled = false;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.1f, 0.16f);
        c.fieldOfView = 26f;
        c.nearClipPlane = 0.05f;
        c.farClipPlane = 20f;

        foreach (Heros.Fiche f in liste)
        {
            for (int s = 0; s < 2; s++)
            {
                bool sil = s == 1;
                if (sil && Heros.Debloque(f)) continue;
                string cle = f.id + (sil ? "_s" : "");
                RenderTexture rt;
                if (portraits.TryGetValue(cle, out rt) && rt != null && rt.IsCreated()) continue;
                if (rt == null)
                {
                    rt = new RenderTexture(256, 256, 16) { name = "Portrait " + cle };
                    portraits[cle] = rt;
                }
                if (!rt.IsCreated()) rt.Create();
                HerosVivant h = HerosVivant.Creer(f, o, Quaternion.Euler(0f, 180f, 0f), cabine, sil);
                yield return null;
                yield return null;
                Vector3 tete = PointPortrait(h);
                c.transform.position = tete + new Vector3(0.12f, 0.02f, -1.25f);
                c.transform.LookAt(tete + new Vector3(0f, -0.06f, 0f));
                c.targetTexture = rt;
                c.enabled = true;
                yield return null;
                yield return new WaitForEndOfFrame();
                c.enabled = false;
                if (h != null) Destroy(h.gameObject);
            }
        }
        c.targetTexture = null;
        Destroy(cabine.gameObject);
    }

    // (Phase 5) Le visage pour la photo : entre la base de la tete et le haut du crane (d'apres la taille reelle
    // du modele). Avant, le point visait au-dessus de la tete : on voyait le carrelage et le haut du crane.
    static Vector3 PointPortrait(HerosVivant h)
    {
        Vector3 p = h.PointVisage;
        if (h.Os == null || h.Os.tete == null) return p;
        float haut = float.MinValue;
        foreach (Renderer r in h.GetComponentsInChildren<Renderer>())
            if (r.enabled && !(r is ParticleSystemRenderer)) haut = Mathf.Max(haut, r.bounds.max.y);
        Vector3 baseTete = h.Os.tete.position;
        if (haut == float.MinValue || haut < baseTete.y + 0.05f || haut > baseTete.y + 0.6f) haut = baseTete.y + 0.25f;
        return new Vector3(baseTete.x, Mathf.Lerp(baseTete.y, haut, 0.45f), baseTete.z);
    }

    // ------------------------------------------------------------------ VITRINE (ecran des resultats)

    public Texture Vitrine(Heros.Fiche f, bool victoire)
    {
        if (vitrine == null)
        {
            vitrine = new GameObject("Vitrine resultats").transform;
            ModeleHeros.Atelier a = new ModeleHeros.Atelier(false);
            Vector3 o = VITRINE;
            ModeleHeros.Piece(vitrine, "Sol", o + new Vector3(0f, -0.05f, 0f), new Vector3(5f, 0.1f, 5f), a.Mat(new Color(0.7f, 0.38f, 0.24f)));
            ModeleHeros.Piece(vitrine, "Fond", o + new Vector3(0f, 1.5f, 1.4f), new Vector3(5f, 3f, 1f), MatZellige(5f / 1.4f * 0.6f), PrimitiveType.Quad);
            Lumiere(vitrine, "Lumiere", o + new Vector3(-0.8f, 2.4f, -1.6f), new Color(1f, 0.9f, 0.8f), 5f, 7f);
            Lumiere(vitrine, "Lumiere 2", o + new Vector3(1f, 1.4f, -1f), victoire ? new Color(1f, 0.75f, 0.4f) : new Color(0.4f, 0.55f, 1f), 3f, 5f);
            camVitrine = new GameObject("Camera vitrine").AddComponent<Camera>();
            camVitrine.transform.SetParent(vitrine, false);
            camVitrine.clearFlags = CameraClearFlags.SolidColor;
            camVitrine.backgroundColor = new Color(0.06f, 0.08f, 0.12f);
            camVitrine.fieldOfView = 30f;
            camVitrine.nearClipPlane = 0.1f;
            camVitrine.farClipPlane = 20f;
            camVitrine.depth = -50;
            rtVitrine = new RenderTexture(512, 512, 16) { name = "Vitrine" };
            rtVitrine.Create();
            camVitrine.targetTexture = rtVitrine;
            camVitrine.transform.position = o + new Vector3(0f, 1.15f, -4.6f);
            camVitrine.transform.LookAt(o + new Vector3(0f, 0.95f, 0f));
        }
        vitrine.gameObject.SetActive(true);
        if (herosVitrine == null || herosVitrine.Fiche != f)
        {
            if (herosVitrine != null) Destroy(herosVitrine.gameObject);
            herosVitrine = HerosVivant.Creer(f, VITRINE, Quaternion.Euler(0f, 180f, 0f), vitrine);
            herosVitrine.RegarderVers = camVitrine.transform;
            herosVitrine.Jouer(victoire ? HerosVivant.Anim.Victoire : HerosVivant.Anim.Defaite);
            herosVitrine.Parler(2.5f);
        }
        return rtVitrine;
    }

    public void FermerVitrine()
    {
        if (vitrine != null) vitrine.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ Petits objets

    static Material MatZellige(float repetitions)
    {
        Material m = ModeleHeros.Creer(Color.white, 0.55f, 0f);
        m.mainTexture = StyleUI.Zellige;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", StyleUI.Zellige);
        m.mainTextureScale = new Vector2(repetitions, 1f);
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", new Vector2(repetitions, 1f));
        return m;
    }

    static Light Lumiere(Transform parent, string nom, Vector3 pos, Color c, float intensite, float portee)
    {
        Light l = new GameObject(nom).AddComponent<Light>();
        l.transform.SetParent(parent, true);
        l.transform.position = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensite;
        l.range = portee;
        l.shadows = LightShadows.None;
        return l;
    }

    // Porte bleue cloutee de Sidi Bou Said
    static void Porte(Transform s, ModeleHeros.Atelier a, Vector3 bas)
    {
        Transform p = ModeleHeros.Pivot(s, "Porte bleue", bas);
        Material bleu = a.Mat(new Color(0.05f, 0.36f, 0.66f), 0.3f);
        Material clou = a.Mat(new Color(0.05f, 0.05f, 0.06f), 0.7f);
        Material cadre = a.Mat(new Color(0.88f, 0.84f, 0.74f));
        ModeleHeros.Piece(p, "Encadrement", new Vector3(0f, 1.35f, 0.01f), new Vector3(1.9f, 2.7f, 0.04f), cadre);
        ModeleHeros.Piece(p, "Arc encadrement", new Vector3(0f, 2.7f, 0.01f), new Vector3(1.9f, 0.02f, 1.9f), cadre, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
        ModeleHeros.Piece(p, "Porte", new Vector3(0f, 1.25f, -0.02f), new Vector3(1.5f, 2.5f, 0.04f), bleu);
        ModeleHeros.Piece(p, "Arc porte", new Vector3(0f, 2.5f, -0.02f), new Vector3(1.5f, 0.02f, 1.5f), bleu, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
        ModeleHeros.Piece(p, "Milieu", new Vector3(0f, 1.25f, -0.045f), new Vector3(0.03f, 2.5f, 0.01f), a.Mat(new Color(0.03f, 0.22f, 0.42f)));
        for (int i = 0; i <= 8; i++)
            for (int j = -2; j <= 2; j++)
            {
                float y = 0.25f + i * 0.27f, x = j * 0.3f;
                bool bord = Mathf.Abs(j) == 2 || i == 0 || i == 8 || i == 4;
                bool losange = Mathf.Abs(j) + Mathf.Abs(i - 4) == 2;
                if (bord || losange)
                    ModeleHeros.Piece(p, "Clou", new Vector3(x, y, -0.05f), Vector3.one * 0.045f, clou, PrimitiveType.Sphere);
            }
        ModeleHeros.Piece(p, "Heurtoir", new Vector3(0.35f, 1.3f, -0.06f), new Vector3(0.12f, 0.01f, 0.12f), a.Or(), PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // Lanterne tunisienne en cuivre (verre colore qui brille)
    static void Lanterne(Transform l, float taille)
    {
        ModeleHeros.Atelier a = new ModeleHeros.Atelier(false);
        Material cuivre = ModeleHeros.Creer(new Color(0.72f, 0.42f, 0.2f), 0.7f, 0.85f);
        Material verre = ModeleHeros.Lumineux(new Color(1f, 0.55f, 0.18f), 3f);
        Material verre2 = ModeleHeros.Lumineux(new Color(0.2f, 0.5f, 1f), 2f);
        float s = taille;
        ModeleHeros.Piece(l, "Base", new Vector3(0f, 0.05f * s, 0f), new Vector3(0.28f, 0.05f, 0.28f) * s, cuivre, PrimitiveType.Cylinder);
        ModeleHeros.Piece(l, "Verre", new Vector3(0f, 0.32f * s, 0f), new Vector3(0.22f, 0.22f, 0.22f) * s, verre, PrimitiveType.Cylinder);
        for (int i = 0; i < 6; i++)
        {
            float an = i * 60f;
            Transform b = ModeleHeros.Piece(l, "Montant", Quaternion.Euler(0f, an, 0f) * new Vector3(0.115f * s, 0.32f * s, 0f), new Vector3(0.02f, 0.46f, 0.02f) * s, cuivre);
            b.localRotation = Quaternion.Euler(0f, an, 0f);
            ModeleHeros.Piece(l, "Vitrail", Quaternion.Euler(0f, an + 30f, 0f) * new Vector3(0.112f * s, 0.32f * s, 0f), new Vector3(0.008f, 0.06f, 0.06f) * s, i % 2 == 0 ? verre2 : verre)
                .localRotation = Quaternion.Euler(0f, an + 30f, 45f);
        }
        ModeleHeros.Piece(l, "Toit", new Vector3(0f, 0.6f * s, 0f), new Vector3(0.3f, 0.08f, 0.3f) * s, cuivre, PrimitiveType.Sphere);
        ModeleHeros.Piece(l, "Pointe", new Vector3(0f, 0.7f * s, 0f), new Vector3(0.05f, 0.08f, 0.05f) * s, cuivre, PrimitiveType.Cylinder);
        ModeleHeros.Piece(l, "Anneau", new Vector3(0f, 0.8f * s, 0f), new Vector3(0.06f, 0.01f, 0.06f) * s, cuivre, PrimitiveType.Cylinder);
    }
}
