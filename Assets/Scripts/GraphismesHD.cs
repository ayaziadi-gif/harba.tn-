using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Zgaw - GRAPHISMES HD (lumiere naturelle du sud tunisien, ciel, post-traitement)
// ------------------------------------------------------------------------------------
// Ce script se cree TOUT SEUL au lancement du jeu : rien a placer dans la scene.
// Il s'occupe de :
//  - 4 AMBIANCES naturelles (charte ART_DIRECTION_BIBLE.md) : Aube, Jour, Fin d'apres-midi, Nuit.
//    "Auto" = mission 1 a l'aube, mission 2 en journee, mission 3 en fin d'apres-midi.
//    Touche H en jeu = ambiance suivante (pour comparer).
//  - un "Volume" de post-traitement URP : tonemapping ACES, Bloom leger, etalonnage doux
//    (ombres a peine fraiches, lumieres a peine chaudes), vignette legere
//  - un ciel degrade fait par le code (bleu doux, horizon brumeux et chaud, soleil, nuages fins,
//    etoiles la nuit)
//  - la brume de chaleur de la couleur de l'horizon (le lointain se fond dans le ciel)
//  - la lumiere ambiante calculee a partir du ciel
//  - les ombres nettes, l'anticrenelage (bords lisses), des reflets sur les voitures
//  - des materiaux plus realistes (le sable et les murs ne brillent plus comme du plastique)
//  - 4 niveaux de qualite : Basse, Moyenne, Haute, Ultra.  Touche G en jeu pour changer.
// Les reglages sont dans "Options Jeu" (objet GenerateurRoutes), rubrique "Graphismes".
public class GraphismesHD : MonoBehaviour
{
    public static GraphismesHD Instance { get; private set; }
    public static bool Actif { get { return Instance != null && Instance.enabled && OptionsJeu.Actuel.graphismesHD; } }

    OptionsJeu.QualiteGraphismes qualite;
    OptionsJeu.QualiteGraphismes qualiteInspector;

    // Post-traitement
    Volume volume;
    VolumeProfile profil;
    Bloom bloom;
    Tonemapping tonemapping;
    ColorAdjustments couleurs;
    WhiteBalance balanceBlancs;
    SplitToning virage;
    Vignette vignette;
    DepthOfField flou;
    FilmGrain grain;
    MotionBlur flouVitesse;

    // Ciel
    Material ciel;
    bool cielProcedural;          // true = notre shader "Zgaw/Ciel", false = Skybox/Procedural de Unity
    float prochaineMajAmbiance;
    float dernierP = -1f;

    // Reflets (voitures, vitres)
    ReflectionProbe sonde;
    float prochaineSonde;

    // Camera deja reglee
    Camera camReglee;
    OptionsJeu.QualiteGraphismes qualiteCam;

    // Materiaux deja ameliores
    readonly HashSet<Material> materiauxVus = new HashSet<Material>();
    bool etaitEnJeu;
    float scanMateriaux = -1f;

    // Message "Graphismes : HAUTE"
    string message;
    float finMessage;

    // Reglages d'origine du fichier URP (remis a la fin, pour ne pas abimer ton projet)
    UniversalRenderPipelineAsset urp;
    bool urpSauve;
    int urpMsaa, urpResOmbres, urpCascades;
    float urpEchelle, urpDistanceOmbres;

    // Une ambiance = ciel + soleil + brume + reglage de l'image.
    // Couleurs prises dans la charte : sable D9B887, terre B98A60, beige E8DCC5, bleu ciel 668BA0, lumiere doree D89B63.
    struct Palette
    {
        public Color zenith, milieu, horizon, sol, soleil, nuages, brume;
        public float intensiteSoleil, hauteurSoleil, ambiance, densiteBrume, exposition, temperature,
                     contraste, saturation, bloom, seuilBloom, nuagesQuantite, etoiles;
        public bool nuit;
    }

    static readonly Palette ambianceJour = new Palette
    {
        zenith = new Color(0.30f, 0.49f, 0.66f),
        milieu = new Color(0.52f, 0.67f, 0.79f),
        horizon = new Color(0.85f, 0.84f, 0.79f),     // horizon blanchi par la chaleur
        sol = new Color(0.80f, 0.71f, 0.58f),
        soleil = new Color(1.00f, 0.96f, 0.89f),
        nuages = new Color(0.98f, 0.97f, 0.95f),
        brume = new Color(0.83f, 0.81f, 0.75f),
        intensiteSoleil = 1.9f, hauteurSoleil = 55f, ambiance = 1.0f, densiteBrume = 0.0009f,
        exposition = 0.30f, temperature = 2f, contraste = 10f, saturation = -6f,
        bloom = 0.10f, seuilBloom = 1.2f, nuagesQuantite = 0.45f, etoiles = 0f,
    };
    static readonly Palette ambianceFinApresMidi = new Palette
    {
        zenith = new Color(0.30f, 0.43f, 0.60f),
        milieu = new Color(0.60f, 0.65f, 0.70f),
        horizon = new Color(0.95f, 0.77f, 0.56f),     // lumiere doree D89B63 adoucie
        sol = new Color(0.80f, 0.66f, 0.50f),
        soleil = new Color(1.00f, 0.86f, 0.68f),     // dore mais pas orange
        nuages = new Color(1.00f, 0.88f, 0.75f),
        brume = new Color(0.86f, 0.79f, 0.68f),
        intensiteSoleil = 1.75f, hauteurSoleil = 16f, ambiance = 1.0f, densiteBrume = 0.0011f,
        exposition = 0.20f, temperature = 4f, contraste = 10f, saturation = -6f,
        bloom = 0.20f, seuilBloom = 1.1f, nuagesQuantite = 0.55f, etoiles = 0f,
    };
    static readonly Palette ambianceAube = new Palette
    {
        zenith = new Color(0.22f, 0.30f, 0.46f),
        milieu = new Color(0.50f, 0.57f, 0.67f),
        horizon = new Color(0.94f, 0.81f, 0.67f),     // peche pale, pas de rose
        sol = new Color(0.70f, 0.64f, 0.58f),
        soleil = new Color(1.00f, 0.83f, 0.63f),
        nuages = new Color(0.95f, 0.85f, 0.78f),
        brume = new Color(0.80f, 0.78f, 0.74f),
        intensiteSoleil = 1.5f, hauteurSoleil = 7f, ambiance = 0.85f, densiteBrume = 0.0020f,
        exposition = 0.45f, temperature = 3f, contraste = 6f, saturation = -10f,
        bloom = 0.18f, seuilBloom = 1.1f, nuagesQuantite = 0.5f, etoiles = 0f,
    };
    static readonly Palette ambianceNuit = new Palette
    {
        zenith = new Color(0.02f, 0.03f, 0.07f),
        milieu = new Color(0.04f, 0.06f, 0.12f),
        horizon = new Color(0.10f, 0.12f, 0.18f),
        sol = new Color(0.05f, 0.05f, 0.06f),
        soleil = new Color(0.62f, 0.72f, 0.95f),      // la lune
        nuages = new Color(0.14f, 0.16f, 0.21f),
        brume = new Color(0.07f, 0.08f, 0.12f),
        intensiteSoleil = 0.55f, hauteurSoleil = 38f, ambiance = 1.0f, densiteBrume = 0.0018f,
        exposition = 0.95f, temperature = -6f, contraste = 10f, saturation = -15f,
        bloom = 0.50f, seuilBloom = 0.9f, nuagesQuantite = 0.3f, etoiles = 1f, nuit = true,
    };

    OptionsJeu.Ambiance ambianceForcee = OptionsJeu.Ambiance.Auto;   // touche H
    OptionsJeu.Ambiance derniereAmbiance = OptionsJeu.Ambiance.Auto;

    // L'ambiance utilisee maintenant (jamais "Auto")
    public OptionsJeu.Ambiance AmbianceActuelle
    {
        get
        {
            OptionsJeu.Ambiance a = ambianceForcee != OptionsJeu.Ambiance.Auto ? ambianceForcee : OptionsJeu.Actuel.ambiance;
            if (a != OptionsJeu.Ambiance.Auto) return a;
            int niveau = Mathf.Clamp(PlayerPrefs.GetInt("niveau", 1), 1, 3);   // meme cle que GestionMissions (lecture seule)
            if (niveau == 1) return OptionsJeu.Ambiance.Aube;
            if (niveau == 2) return OptionsJeu.Ambiance.Jour;
            return OptionsJeu.Ambiance.FinApresMidi;
        }
    }

    static Palette PaletteDe(OptionsJeu.Ambiance a)
    {
        switch (a)
        {
            case OptionsJeu.Ambiance.Aube: return ambianceAube;
            case OptionsJeu.Ambiance.Nuit: return ambianceNuit;
            case OptionsJeu.Ambiance.FinApresMidi: return ambianceFinApresMidi;
            default: return ambianceJour;
        }
    }

    public static string NomAmbiance(OptionsJeu.Ambiance a)
    {
        switch (a)
        {
            case OptionsJeu.Ambiance.Aube: return "AUBE";
            case OptionsJeu.Ambiance.Nuit: return "NUIT";
            case OptionsJeu.Ambiance.FinApresMidi: return "FIN D'APRES-MIDI";
            case OptionsJeu.Ambiance.Jour: return "JOURNEE";
            default: return "AUTO";
        }
    }

    // ------------------------------------------------------------------ Creation automatique

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Creer()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("Graphismes HD");
        DontDestroyOnLoad(go);
        go.AddComponent<GraphismesHD>();
    }

    void Awake()
    {
        Instance = this;
        qualiteInspector = OptionsJeu.Actuel.qualiteGraphismes;
        qualite = qualiteInspector;
    }

    void Start()
    {
        if (!OptionsJeu.Actuel.graphismesHD) return;
        CreerVolume();
        CreerCiel();
        AppliquerQualite();
    }

    void OnDestroy()
    {
        RestaurerURP();
        if (Instance == this) Instance = null;
    }

    void OnApplicationQuit() { RestaurerURP(); }

    // ------------------------------------------------------------------ Boucle

    void Update()
    {
        OptionsJeu o = OptionsJeu.Actuel;
        if (!o.graphismesHD)
        {
            if (volume != null) volume.weight = 0f;
            return;
        }
        if (volume == null) { CreerVolume(); CreerCiel(); AppliquerQualite(); }

        // La qualite a change dans l'Inspector ?
        if (o.qualiteGraphismes != qualiteInspector)
        {
            qualiteInspector = o.qualiteGraphismes;
            qualite = qualiteInspector;
            AppliquerQualite();
        }

        // Touche G : qualite suivante
        var kb = Keyboard.current;
        if (kb != null && kb.gKey.wasPressedThisFrame)
        {
            qualite = (OptionsJeu.QualiteGraphismes)(((int)qualite + 1) % 4);
            AppliquerQualite();
            message = "Graphismes : " + NomQualite(qualite);
            finMessage = Time.unscaledTime + 2.5f;
        }

        // Touche H : ambiance suivante (Aube -> Jour -> Fin d'apres-midi -> Nuit)
        if (kb != null && kb.hKey.wasPressedThisFrame)
        {
            int a = (int)AmbianceActuelle + 1;
            if (a > (int)OptionsJeu.Ambiance.Nuit) a = (int)OptionsJeu.Ambiance.Aube;
            ambianceForcee = (OptionsJeu.Ambiance)a;
            message = "Ambiance : " + NomAmbiance(ambianceForcee);
            finMessage = Time.unscaledTime + 2.5f;
        }

        RegleCamera();

        // Quand la course commence : on ameliore aussi les materiaux crees pendant le jeu (animaux...)
        bool enJeu = GestionMissions.EnJeu;
        if (enJeu && !etaitEnJeu) scanMateriaux = Time.time + 2f;
        etaitEnJeu = enJeu;
        if (scanMateriaux > 0f && Time.time > scanMateriaux) { scanMateriaux = -1f; AmeliorerMateriaux(); }

        MettreAJourEffets();
        MettreAJourSonde();
    }

    // ------------------------------------------------------------------ Qualite

    public static string NomQualite(OptionsJeu.QualiteGraphismes q)
    {
        switch (q)
        {
            case OptionsJeu.QualiteGraphismes.Basse: return "BASSE";
            case OptionsJeu.QualiteGraphismes.Moyenne: return "MOYENNE";
            case OptionsJeu.QualiteGraphismes.Haute: return "HAUTE";
            default: return "ULTRA";
        }
    }

    void AppliquerQualite()
    {
        int niv = (int)qualite;   // 0 basse, 1 moyenne, 2 haute, 3 ultra

        // Reglages generaux de Unity
        QualitySettings.anisotropicFiltering = niv >= 2 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Enable;
        QualitySettings.lodBias = niv == 3 ? 2.5f : (niv == 2 ? 2f : (niv == 1 ? 1.5f : 1f));

        // Le fichier URP (ombres, anticrenelage MSAA, resolution)
        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            SauverURP();
            urp.supportsHDR = true;   // indispensable pour le Bloom et l'ACES
            // Regle pour une Radeon integree : Haute = beau et fluide. Ultra = carte graphique dediee.
            urp.msaaSampleCount = niv == 3 ? 2 : 1;
            urp.renderScale = niv == 0 ? 0.8f : (niv == 1 ? 0.9f : 1f);
            urp.mainLightShadowmapResolution = niv == 3 ? 4096 : (niv == 2 ? 2048 : 1024);
            Propriete(urp, "shadowDistance", niv == 3 ? 150f : (niv == 2 ? 90f : (niv == 1 ? 70f : 50f)));
            Propriete(urp, "shadowCascadeCount", niv == 3 ? 4 : (niv >= 1 ? 2 : 1));
        }

        camReglee = null;   // la camera sera reglee a nouveau

        if (sonde != null) sonde.enabled = niv >= 2;
    }

    // Change une propriete du fichier URP seulement si elle existe (selon la version de Unity)
    static bool Propriete(object cible, string nom, object valeur)
    {
        try
        {
            var p = cible.GetType().GetProperty(nom);
            if (p == null || !p.CanWrite || p.GetSetMethod() == null) return false;
            p.SetValue(cible, System.Convert.ChangeType(valeur, p.PropertyType));
            return true;
        }
        catch { return false; }
    }

    static object Lire(object cible, string nom)
    {
        try
        {
            var p = cible.GetType().GetProperty(nom);
            return p != null && p.CanRead ? p.GetValue(cible) : null;
        }
        catch { return null; }
    }

    void SauverURP()
    {
        if (urpSauve || urp == null) return;
        urpSauve = true;
        urpMsaa = urp.msaaSampleCount;
        urpEchelle = urp.renderScale;
        urpResOmbres = urp.mainLightShadowmapResolution;
        object d = Lire(urp, "shadowDistance");
        urpDistanceOmbres = d != null ? System.Convert.ToSingle(d) : -1f;
        object c = Lire(urp, "shadowCascadeCount");
        urpCascades = c != null ? System.Convert.ToInt32(c) : -1;
    }

    void RestaurerURP()
    {
        if (!urpSauve || urp == null) return;
        urpSauve = false;
        urp.msaaSampleCount = urpMsaa;
        urp.renderScale = urpEchelle;
        urp.mainLightShadowmapResolution = urpResOmbres;
        if (urpDistanceOmbres >= 0f) Propriete(urp, "shadowDistance", urpDistanceOmbres);
        if (urpCascades >= 0) Propriete(urp, "shadowCascadeCount", urpCascades);
    }

    // ------------------------------------------------------------------ Camera

    Camera CameraActuelle()
    {
        Camera c = CameraJeu.Principale;
        if (c == null || !c.isActiveAndEnabled) c = Camera.main;
        return c;
    }

    void RegleCamera()
    {
        Camera c = CameraActuelle();
        if (c == null) return;

        // Pendant la course : le ciel du coucher de soleil derriere le paysage
        if (OptionsJeu.Actuel.cielCoucherDeSoleil && ciel != null && GestionMissions.EnJeu && c.clearFlags == CameraClearFlags.SolidColor
            && !GarageVoiture.Ouvert && !BoutiqueTenues.Ouverte && !GroupeDiscussion.Ouverte
            && !Introduction.EnCours && !IntroCinema.EnCours)
            c.clearFlags = CameraClearFlags.Skybox;

        if (c == camReglee && qualiteCam == qualite) return;
        camReglee = c;
        qualiteCam = qualite;

        int niv = (int)qualite;
        c.allowHDR = true;
        if (c.farClipPlane < 1500f) c.farClipPlane = 1500f;

        UniversalAdditionalCameraData d = c.GetUniversalAdditionalCameraData();
        if (d == null) return;
        d.renderPostProcessing = true;
        d.renderShadows = true;
        d.stopNaN = true;
        d.dithering = true;   // pas de bandes dans le ciel degrade
        if (niv == 0) d.antialiasing = AntialiasingMode.None;
        else if (niv == 1) d.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        else
        {
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            d.antialiasingQuality = niv == 3 ? AntialiasingQuality.High : AntialiasingQuality.Medium;
        }
    }

    // ------------------------------------------------------------------ Post-traitement

    void CreerVolume()
    {
        if (volume != null) return;
        GameObject go = new GameObject("Volume Graphismes HD");
        go.transform.SetParent(transform, false);
        volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;   // passe avant le "Global Volume" de la scene
        volume.weight = 1f;

        profil = ScriptableObject.CreateInstance<VolumeProfile>();
        profil.name = "Profil Graphismes HD";
        volume.sharedProfile = profil;

        tonemapping = profil.Add<Tonemapping>(true);
        tonemapping.mode.value = TonemappingMode.ACES;

        bloom = profil.Add<Bloom>(true);
        bloom.threshold.value = 1.2f;
        bloom.scatter.value = 0.72f;
        bloom.clamp.value = 30f;
        bloom.highQualityFiltering.value = true;

        couleurs = profil.Add<ColorAdjustments>(true);
        balanceBlancs = profil.Add<WhiteBalance>(true);
        virage = profil.Add<SplitToning>(true);

        vignette = profil.Add<Vignette>(true);
        vignette.smoothness.value = 0.45f;
        vignette.rounded.value = false;

        flou = profil.Add<DepthOfField>(true);
        flou.mode.value = DepthOfFieldMode.Off;
        flou.gaussianStart.value = 180f;
        flou.gaussianEnd.value = 700f;
        flou.gaussianMaxRadius.value = 0.6f;
        flou.highQualitySampling.value = true;

        grain = profil.Add<FilmGrain>(true);
        grain.type.value = FilmGrainLookup.Thin1;
        grain.response.value = 0.8f;

        flouVitesse = profil.Add<MotionBlur>(true);
        flouVitesse.mode.value = MotionBlurMode.CameraOnly;
        flouVitesse.quality.value = MotionBlurQuality.Medium;
        flouVitesse.clamp.value = 0.04f;
    }

    void MettreAJourEffets()
    {
        if (volume == null) return;
        OptionsJeu o = OptionsJeu.Actuel;
        int niv = (int)qualite;
        Palette pal = PaletteDe(AmbianceActuelle);
        float c = o.forceCouleurs;   // 1 = naturel
        bool course = GestionMissions.EnJeu;

        volume.weight = 1f;

        // Bloom leger, blanc (seulement le soleil, les phares, les lampadaires)
        bloom.active = niv >= 1;
        bloom.intensity.value = pal.bloom * o.forceBloom;
        bloom.threshold.value = pal.seuilBloom;
        bloom.tint.value = Color.white;
        bloom.maxIterations.value = niv >= 2 ? 6 : 4;
        bloom.highQualityFiltering.value = niv == 3;

        // Exposition et couleurs : naturelles, pas de sursaturation
        couleurs.postExposure.value = pal.exposition + o.luminosite;
        couleurs.contrast.value = pal.contraste * c;
        couleurs.saturation.value = pal.saturation * c;
        couleurs.colorFilter.value = Color.white;

        balanceBlancs.temperature.value = pal.temperature * c;
        balanceBlancs.tint.value = 0f;

        // Etalonnage tres doux : ombres a peine fraiches, lumieres a peine chaudes
        Color gris = new Color(0.5f, 0.5f, 0.5f);
        float fort = Mathf.Clamp01((pal.nuit ? 0.06f : 0.12f) * c);
        virage.shadows.value = Color.Lerp(gris, new Color(0.40f, 0.47f, 0.58f), fort);
        virage.highlights.value = Color.Lerp(gris, new Color(0.64f, 0.54f, 0.40f), fort);
        virage.balance.value = 0f;

        vignette.active = niv >= 1;
        vignette.intensity.value = pal.nuit ? 0.22f : 0.15f;
        vignette.color.value = Color.black;

        // Profondeur de champ : seulement en Ultra (couteux pour une carte integree)
        bool avecFlou = o.flouLointain && niv == 3 && course;
        flou.mode.value = avecFlou ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off;

        grain.active = niv == 3;
        grain.intensity.value = 0.03f;

        flouVitesse.active = niv == 3 && o.flouDeVitesse && course;
        flouVitesse.intensity.value = 0.15f;
    }

    // ------------------------------------------------------------------ Ciel

    void CreerCiel()
    {
        if (ciel != null) return;
        Shader s = Shader.Find("Zgaw/Ciel");
        if (s == null) s = Resources.Load<Shader>("ZgawCiel");
        // Ciel de secours : si notre shader a une erreur (ciel tout rose/magenta), on prend le ciel de Unity
        if (s != null && !s.isSupported) s = null;
#if UNITY_EDITOR
        if (s != null && UnityEditor.ShaderUtil.ShaderHasError(s))
        {
            Debug.LogWarning("Graphismes HD : ZgawCiel.shader a une erreur, j'utilise le ciel simple de Unity.");
            s = null;
        }
#endif
        cielProcedural = s != null;
        if (s == null) s = Shader.Find("Skybox/Procedural");
        if (s == null) { Debug.LogWarning("Graphismes HD : aucun shader de ciel trouve."); return; }
        ciel = new Material(s);
        ciel.name = "Ciel Zgaw";
        if (!cielProcedural)
            Debug.LogWarning("Graphismes HD : le fichier ZgawCiel.shader n'est pas dans Assets/Resources. J'utilise le ciel simple de Unity (voir INSTALLATION.txt).");
    }

    // Appele par LeverSoleil a chaque image : position et couleur du soleil, ciel, brume, lumiere ambiante.
    // (p = ancienne progression du lever de soleil : gardee pour la compatibilite, l'ambiance decide.)
    public void AppliquerSoleil(Light soleil, float p)
    {
        OptionsJeu o = OptionsJeu.Actuel;
        OptionsJeu.Ambiance a = AmbianceActuelle;
        Palette pal = PaletteDe(a);
        int niv = (int)qualite;

        // Soleil de cote (a droite) : la route et la voiture sont bien eclairees, ombres longues en fin de journee.
        // Decoche "Soleil De Cote" pour l'avoir en face (contre-jour).
        soleil.transform.rotation = Quaternion.Euler(pal.hauteurSoleil, o.soleilDeCote ? 300f : 210f, 0f);

        soleil.color = pal.soleil;
        soleil.intensity = pal.intensiteSoleil;
        soleil.shadows = niv == 0 ? LightShadows.Hard : LightShadows.Soft;
        soleil.shadowStrength = pal.nuit ? 0.6f : 0.85f;
        RenderSettings.sun = soleil;

        // Brume de chaleur : couleur de l'horizon, le lointain se fond dans le ciel
        RenderSettings.fog = o.brouillard > 0.01f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = pal.brume;
        RenderSettings.fogDensity = pal.densiteBrume * o.brouillard;

        // Fond si la camera n'a pas de ciel (menu, garage... gardent leur propre fond)
        Camera c = CameraActuelle();
        if (c != null && c.clearFlags == CameraClearFlags.SolidColor && !GarageVoiture.Ouvert)
            c.backgroundColor = pal.brume;

        if (ciel == null || !o.cielCoucherDeSoleil) return;
        RenderSettings.skybox = ciel;
        bool cinematique = Introduction.EnCours || IntroCinema.EnCours;   // les cinematiques reglent elles-memes l'ambiance
        if (!cinematique)
        {
            if (pal.nuit)
            {
                // La nuit, le ciel est trop sombre pour eclairer : lumiere ambiante bleutee fixe
                RenderSettings.ambientMode = AmbientMode.Trilight;
                // (assez clair pour voir les personnages et le pick-up : une nuit de pleine lune dans le sud)
                RenderSettings.ambientSkyColor = new Color(0.24f, 0.30f, 0.46f);
                RenderSettings.ambientEquatorColor = new Color(0.17f, 0.19f, 0.26f);
                RenderSettings.ambientGroundColor = new Color(0.09f, 0.09f, 0.10f);
            }
            else if (RenderSettings.ambientMode != AmbientMode.Skybox) RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = pal.ambiance;
        }
        RenderSettings.reflectionIntensity = pal.nuit ? 0.4f : 1f;

        Vector3 dir = -soleil.transform.forward;
        if (cielProcedural)
        {
            ciel.SetColor("_Zenith", pal.zenith);
            ciel.SetColor("_Milieu", pal.milieu);
            ciel.SetColor("_Horizon", pal.horizon);
            ciel.SetColor("_Sol", pal.sol);
            ciel.SetColor("_CouleurSoleil", pal.soleil);
            ciel.SetColor("_CouleurNuages", pal.nuages);
            ciel.SetVector("_DirSoleil", new Vector4(dir.x, dir.y, dir.z, 0f));
            ciel.SetFloat("_Nuages", niv == 0 ? 0f : pal.nuagesQuantite);
            ciel.SetFloat("_Exposition", 1f);
            if (ciel.HasProperty("_Etoiles")) ciel.SetFloat("_Etoiles", pal.etoiles);
        }
        else
        {
            if (ciel.HasProperty("_SkyTint")) ciel.SetColor("_SkyTint", pal.nuit ? new Color(0.2f, 0.25f, 0.4f) : new Color(0.5f, 0.5f, 0.5f));
            if (ciel.HasProperty("_GroundColor")) ciel.SetColor("_GroundColor", pal.sol);
            if (ciel.HasProperty("_AtmosphereThickness")) ciel.SetFloat("_AtmosphereThickness", a == OptionsJeu.Ambiance.Jour ? 0.8f : 1.0f);
            if (ciel.HasProperty("_Exposure")) ciel.SetFloat("_Exposure", pal.nuit ? 0.15f : 1.0f);
            if (ciel.HasProperty("_SunSize")) ciel.SetFloat("_SunSize", 0.04f);
        }

        // La lumiere ambiante suit le ciel (seulement quand l'ambiance change : c'est un calcul)
        if (a != derniereAmbiance || dernierP < 0f)
        {
            if (Time.unscaledTime > prochaineMajAmbiance)
            {
                prochaineMajAmbiance = Time.unscaledTime + 0.5f;
                derniereAmbiance = a;
                dernierP = 1f;
                DynamicGI.UpdateEnvironment();
            }
        }
    }

    // ------------------------------------------------------------------ Reflets

    void MettreAJourSonde()
    {
        if ((int)qualite < 2 || !GestionMissions.EnJeu)
        {
            if (sonde != null) sonde.enabled = false;
            return;
        }
        Camera c = CameraActuelle();
        if (c == null) return;
        if (sonde == null)
        {
            GameObject go = new GameObject("Reflets voitures");
            go.transform.SetParent(transform, false);
            sonde = go.AddComponent<ReflectionProbe>();
            sonde.mode = ReflectionProbeMode.Realtime;
            sonde.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            sonde.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            sonde.resolution = (int)qualite == 3 ? 128 : 64;
            sonde.size = new Vector3(600f, 200f, 600f);
            sonde.boxProjection = false;
            sonde.hdr = true;
            sonde.importance = 10;
            sonde.farClipPlane = 600f;
            sonde.shadowDistance = 0f;
        }
        sonde.enabled = true;
        sonde.transform.position = c.transform.position + Vector3.up * 2f;
        if (Time.time > prochaineSonde)
        {
            prochaineSonde = Time.time + ((int)qualite == 3 ? 2f : 4f);
            sonde.RenderProbe();
        }
    }

    // ------------------------------------------------------------------ Materiaux

    // Les objets fabriques par le code ont souvent un "lisse" de 0.5 (valeur par defaut) :
    // le sable, les murs et les habits brillent comme du plastique. On les rend mats,
    // et l'asphalte / les pneus un peu satines. On ne touche pas aux materiaux deja regles
    // (peinture de voiture, vitres, metal, lumieres).
    public void AmeliorerMateriaux()
    {
        if (!OptionsJeu.Actuel.materiauxRealistes) return;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || !materiauxVus.Add(m)) continue;
                if (m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") continue;
                if (!m.HasProperty("_Smoothness") || Mathf.Abs(m.GetFloat("_Smoothness") - 0.5f) > 0.001f) continue;
                if (m.HasProperty("_Metallic") && m.GetFloat("_Metallic") > 0.01f) continue;
                if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue;   // transparent
                if (m.IsKeywordEnabled("_EMISSION")) continue;

                Color col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                float lum = col.r * 0.3f + col.g * 0.59f + col.b * 0.11f;
                m.SetFloat("_Smoothness", lum < 0.15f ? 0.32f : 0.14f);
            }
        }
    }

    // ------------------------------------------------------------------ Message

    void OnGUI()
    {
        if (string.IsNullOrEmpty(message) || Time.unscaledTime > finMessage) return;
        float u = StyleUI.Unite;
        float a = Mathf.Clamp01((finMessage - Time.unscaledTime) * 2f);
        Rect r = new Rect(Screen.width * 0.5f - 22f * u, Screen.height * 0.12f, 44f * u, 6f * u);
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.8f * a));
        GUI.Label(r, message, StyleUI.Texte(2.6f, StyleUI.A(StyleUI.Or, a), TextAnchor.MiddleCenter, true));
    }
}
