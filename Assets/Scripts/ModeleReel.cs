using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using System.Collections.Generic;

// Contrebande Tunisie - les PERSONNAGES REALISTES (modeles 3D de Mixamo)
// Si tu mets tes personnages Mixamo dans  Assets/Resources/Personnages/  le jeu les utilise PARTOUT :
// menu, galerie, boutique, introduction et au volant du pick-up. Sinon : les anciens personnages (formes simples).
//
// LES NOMS DES FICHIERS (dans Assets/Resources/Personnages/) :
//   Personnages : Zgaw  Ba5ana  Ba5ano  Zarga  Serpent   (ou "Heros" = un seul modele pour tout le monde)
//   Animations  : Idle (ou Attente)        -> debout, il respire
//                 Walking (ou Marche)      -> il marche
//                 Driving (ou Sitting Idle, Assis) -> assis au volant
//                 Picking Up (ou Ramasser) -> il se baisse (enlever la plaque)
//                 Texting (ou Telephone)   -> il regarde son telephone
//                 Victory (ou Victoire), Waving (ou Salut) -> pour le menu (pas obligatoire)
// IMPORTANT dans Unity : clique sur chaque fichier .fbx > Inspector > Rig > Animation Type : Humanoid > Apply.
//
// Le code ajoute la tenue tunisienne : le haut et le pantalon deviennent bleu DENGRI (si le modele a des
// materiaux separes pour le haut et le bas), la KOFIYA noire et blanche sur les epaules et les lunettes noires.
// Rien a placer dans la scene.
public class ModeleReel : MonoBehaviour
{
    public const string DOSSIER = "Personnages";
    public enum Anim { Attente, Marche, Assis, Ramasser, Telephone, Victoire, Salut }

    static readonly Dictionary<Anim, string[]> nomsAnim = new Dictionary<Anim, string[]>
    {
        { Anim.Attente,   new[] { "Attente", "Idle", "Breathing Idle", "Standing Idle", "Happy Idle" } },
        { Anim.Marche,    new[] { "Marche", "Walking", "Walk", "Standard Walk" } },
        { Anim.Assis,     new[] { "Conduite", "Driving", "Assis", "Sitting Idle", "Sitting" } },
        { Anim.Ramasser,  new[] { "Ramasser", "Picking Up", "Pick Up", "Picking Up Object", "Kneeling" } },
        { Anim.Telephone, new[] { "Telephone", "Texting", "Texting While Standing", "Talking On Phone" } },
        { Anim.Victoire,  new[] { "Victoire", "Victory", "Cheering", "Victory Idle" } },
        { Anim.Salut,     new[] { "Salut", "Waving", "Wave" } },
    };

    static Dictionary<Anim, AnimationClip> clips;
    static readonly Dictionary<string, GameObject> modeles = new Dictionary<string, GameObject>();
    static bool dejaDit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { clips = null; modeles.Clear(); dejaDit = false; tousCache = null; diagnosticFait = false; }

    // ------------------------------------------------------------------ Trouver les fichiers

    public static AnimationClip Clip(Anim a)
    {
        if (clips == null)
        {
            clips = new Dictionary<Anim, AnimationClip>();
            foreach (KeyValuePair<Anim, string[]> kv in nomsAnim)
                foreach (string n in kv.Value)
                {
                    AnimationClip c = null;
                    foreach (AnimationClip x in Resources.LoadAll<AnimationClip>(DOSSIER + "/" + n))
                        if (x != null && !x.name.StartsWith("__preview__")) { c = x; break; }
                    if (c != null) { clips[kv.Key] = c; break; }
                }
        }
        AnimationClip r;
        return clips.TryGetValue(a, out r) ? r : null;
    }

    // Le modele Mixamo d'un personnage (null = pas de fichier : on garde l'ancien personnage)
    public static GameObject Modele(Heros.Fiche f)
    {
        if (f == null) return null;
        GameObject m;
        if (modeles.TryGetValue(f.id, out m)) return m;
        List<string> noms = new List<string> { f.nom, f.id };
        foreach (string mot in f.nom.Split(' ')) if (mot.Length > 2) noms.Add(mot);
        noms.Add(f.femme ? "Femme" : "Homme");
        noms.Add("Heros");
        foreach (string n in noms)
        {
            m = Resources.Load<GameObject>(DOSSIER + "/" + n);
            if (m != null && AUnePeau(m)) break;
            m = null;
        }
        // Pas de fichier a son nom : on prend un des personnages du dossier (toujours le meme pour lui)
        if (m == null)
        {
            List<GameObject> tous = TousLesPersonnages();
            if (tous.Count > 0) m = tous[Mathf.Abs(f.id.GetHashCode()) % tous.Count];
        }
        modeles[f.id] = m;
        Diagnostic();
        if (m != null) Debug.Log("[Personnages] " + f.nom + " -> " + m.name + ".fbx");
        return m;
    }

    // Un vrai personnage (avec un corps), pas un fichier d'animation "Without Skin"
    static bool AUnePeau(GameObject g) { return g.GetComponentInChildren<SkinnedMeshRenderer>(true) != null || g.GetComponentInChildren<MeshRenderer>(true) != null; }

    static List<GameObject> tousCache;
    static List<GameObject> TousLesPersonnages()
    {
        if (tousCache != null) return tousCache;
        tousCache = new List<GameObject>();
        foreach (GameObject g in Resources.LoadAll<GameObject>(DOSSIER))
            if (g != null && g.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) tousCache.Add(g);
        tousCache.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return tousCache;
    }

    // Une seule fois : ce que le jeu a trouve dans Resources/Personnages (a lire dans la Console)
    static bool diagnosticFait;
    static void Diagnostic()
    {
        if (diagnosticFait) return;
        diagnosticFait = true;
        List<GameObject> tous = TousLesPersonnages();
        List<string> noms = new List<string>();
        foreach (GameObject g in tous) noms.Add(g.name);
        List<string> anims = new List<string>();
        foreach (Anim a in System.Enum.GetValues(typeof(Anim))) if (Clip(a) != null) anims.Add(a + "=" + Clip(a).name);
        if (tous.Count == 0)
            Debug.LogWarning("[Personnages] AUCUN personnage trouve dans Assets/Resources/Personnages. Verifie le dossier : il doit s'appeler exactement Resources (dans Assets) puis Personnages.");
        else
            Debug.Log("[Personnages] Trouves : " + string.Join(", ", noms) + "   |   Animations : " + (anims.Count > 0 ? string.Join(", ", anims) : "aucune (ils restent debout, bras baisses)"));
    }

    // Le jeu peut-il utiliser un vrai modele pour ce personnage ? (assis = il faut aussi l'animation Assis)
    public static bool Disponible(Heros.Fiche f, bool assis = false)
    {
        // (plus besoin de l'animation Driving : sans elle, le code le plie lui-meme sur le siege)
        return Application.isPlaying && Modele(f) != null;
    }

    // ------------------------------------------------------------------ Creer

    public static ModeleReel Creer(Heros.Fiche f, Heros.Look L, Transform parent, float hauteur = 0f, bool assis = false)
    {
        if (!Disponible(f, assis)) return null;
        GameObject go = null;
        try
        {
            go = Instantiate(Modele(f), parent, false);
            go.name = "Modele reel " + f.nom;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (Camera c in go.GetComponentsInChildren<Camera>(true)) Destroy(c.gameObject);
            foreach (Light l in go.GetComponentsInChildren<Light>(true)) Destroy(l.gameObject);

            Animator an = go.GetComponentInChildren<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            // Pas Humanoid : on l'affiche QUAND MEME (on trouve les os par leur nom Mixamo), mais sans animation
            if ((an.avatar == null || !an.avatar.isHuman) && !dejaDit)
            {
                Debug.LogWarning("[Personnages] " + go.name + " : le Rig n'est pas Humanoid -> le personnage s'affiche, mais SANS animation. "
                               + "Pour les animations : clique sur le fichier .fbx > Rig > Animation Type : Humanoid > Apply.");
                dejaDit = true;
            }
            ModeleReel m = go.AddComponent<ModeleReel>();
            m.Preparer(an, L ?? f.look, f, hauteur);
            return m;
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            if (go != null) Destroy(go);
            return null;
        }
    }

    // Cache l'ancien personnage (formes simples) quand le vrai modele est la
    public static void CacherFormes(Transform racine)
    {
        if (racine == null) return;
        foreach (Renderer r in racine.GetComponentsInChildren<Renderer>(true))
            if (r.GetComponentInParent<ModeleReel>() == null) Destroy(r);
    }

    // ------------------------------------------------------------------ Le modele

    Animator animator;
    PlayableGraph graphe;
    AnimationMixerPlayable mixeur;
    Anim actuelle = Anim.Attente;
    bool aUneAnim;
    float poids = 1f, fondu = 0.25f;
    Transform hanches, tete, brasG, brasD;
    Quaternion brasG0, brasD0;
    Vector3 teteEchelle = Vector3.one;

    public Transform Main { get; private set; }
    public Transform Tete { get { return tete; } }
    public Transform Hanches { get { return hanches; } }

    // Pour le chauffeur : les hanches sont posees sur ce point (le siege)
    public Transform AlignerSur;
    int alignements;
    // Pour le chauffeur : la tete disparait en vue interieure (sinon on voit dedans)
    public bool CacherTeteInterieur;

    void Preparer(Animator an, Heros.Look L, Heros.Fiche f, float hauteur)
    {
        animator = an;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.runtimeAnimatorController = null;
        humanoide = animator.avatar != null && animator.avatar.isHuman;
        hanches = Os(HumanBodyBones.Hips);
        tete = Os(HumanBodyBones.Head);
        Main = Os(HumanBodyBones.RightHand);
        brasG = Os(HumanBodyBones.LeftUpperArm);
        brasD = Os(HumanBodyBones.RightUpperArm);
        if (tete != null) teteEchelle = tete.localScale;

        // la bonne taille
        if (hauteur <= 0f) hauteur = (f.femme ? 1.66f : 1.78f) * Mathf.Clamp(L.taille, 0.9f, 1.1f);
        Bounds b;
        if (Boite(out b) && b.size.y > 0.2f)
        {
            float k = hauteur * (transform.parent != null ? transform.parent.lossyScale.y : 1f) / b.size.y;
            transform.localScale *= k;
        }

        // la tenue tunisienne (avant l'animation : le modele est en T-pose)
        try { Dengri(L); } catch (System.Exception e) { Debug.LogException(e); }
        // visage sans texture (tout blanc) : on dessine cheveux, sourcils, yeux, barbe
        try { if (visageNu) Visage(L); } catch (System.Exception e) { Debug.LogException(e); }
        try { if (L.A(Heros.Accessoire.Montre)) Montre(); } catch (System.Exception e) { Debug.LogException(e); }
        try { if (L.A(Heros.Accessoire.Kofiya)) Kofiya(); } catch (System.Exception e) { Debug.LogException(e); }
        try { if (L.A(Heros.Accessoire.LunettesSoleil)) Lunettes(); } catch (System.Exception e) { Debug.LogException(e); }

        // bras le long du corps si on n'a aucune animation (sinon il reste en T)
        if (brasG != null) brasG0 = Quaternion.Inverse(transform.rotation) * brasG.rotation;
        if (brasD != null) brasD0 = Quaternion.Inverse(transform.rotation) * brasD.rotation;

        if (humanoide) CreerGraphe();   // les animations Mixamo ne marchent qu'en Humanoid
        Jouer(Anim.Attente, 0f);
    }

    bool humanoide;

    // Les noms des os chez Mixamo ("mixamorig:Hips"...), pour les modeles pas encore en Humanoid
    static readonly Dictionary<HumanBodyBones, string> nomsMixamo = new Dictionary<HumanBodyBones, string>
    {
        { HumanBodyBones.Hips, "Hips" }, { HumanBodyBones.Spine, "Spine" }, { HumanBodyBones.Chest, "Spine1" },
        { HumanBodyBones.UpperChest, "Spine2" }, { HumanBodyBones.Neck, "Neck" }, { HumanBodyBones.Head, "Head" },
        { HumanBodyBones.LeftUpperArm, "LeftArm" }, { HumanBodyBones.LeftLowerArm, "LeftForeArm" }, { HumanBodyBones.LeftHand, "LeftHand" },
        { HumanBodyBones.RightUpperArm, "RightArm" }, { HumanBodyBones.RightLowerArm, "RightForeArm" }, { HumanBodyBones.RightHand, "RightHand" },
        { HumanBodyBones.LeftUpperLeg, "LeftUpLeg" }, { HumanBodyBones.LeftLowerLeg, "LeftLeg" }, { HumanBodyBones.LeftFoot, "LeftFoot" },
        { HumanBodyBones.RightUpperLeg, "RightUpLeg" }, { HumanBodyBones.RightLowerLeg, "RightLeg" }, { HumanBodyBones.RightFoot, "RightFoot" },
    };

    Transform[] tousLesOs;
    Transform Os(HumanBodyBones b)
    {
        if (humanoide && animator != null) { Transform t = animator.GetBoneTransform(b); if (t != null) return t; }
        string n;
        if (!nomsMixamo.TryGetValue(b, out n)) return null;
        if (tousLesOs == null) tousLesOs = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in tousLesOs)
        {
            string x = t.name;
            int i = x.LastIndexOf(':');
            if (i >= 0) x = x.Substring(i + 1);
            if (x == n) return t;
        }
        return null;
    }

    // Assis au volant SANS l'animation Driving : on plie les jambes et on met les mains vers le volant
    void PoseAssise()
    {
        Vector3 av = transform.forward, haut = transform.up, droite = transform.right;
        for (int c = -1; c <= 1; c += 2)
        {
            bool g = c < 0;
            Pointer(Os(g ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg), Os(g ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg), av - haut * 0.08f + droite * c * 0.06f);
            Pointer(Os(g ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg), Os(g ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot), -haut + av * 0.35f);
            Pointer(Os(g ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), Os(g ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm), av * 0.55f - haut * 0.75f + droite * c * 0.12f);
            Pointer(Os(g ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm), Os(g ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand), av + haut * 0.3f - droite * c * 0.25f);
        }
    }

    static void Pointer(Transform os, Transform enfant, Vector3 direction)
    {
        if (os == null || enfant == null) return;
        Vector3 d = enfant.position - os.position;
        if (d.sqrMagnitude < 1e-6f) return;
        os.rotation = Quaternion.FromToRotation(d, direction.normalized) * os.rotation;
    }

    bool Boite(out Bounds b)
    {
        b = new Bounds();
        bool premier = true;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (premier) { b = r.bounds; premier = false; }
            else b.Encapsulate(r.bounds);
        }
        return !premier;
    }

    void CreerGraphe()
    {
        if (graphe.IsValid()) graphe.Destroy();
        graphe = PlayableGraph.Create("Personnage " + name);
        graphe.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixeur = AnimationMixerPlayable.Create(graphe, 2);
        AnimationPlayableOutput sortie = AnimationPlayableOutput.Create(graphe, "Animation", animator);
        sortie.SetSourcePlayable(mixeur);
        aUneAnim = false;
        graphe.Play();
    }

    // Joue une animation (avec un petit fondu). Si le fichier manque : l'attente.
    public void Jouer(Anim a, float duree = 0.25f)
    {
        if (!graphe.IsValid()) { actuelle = a; return; }
        AnimationClip c = Clip(a);
        if (a == Anim.Assis && c == null)
        {
            // pas d'animation Driving : on arrete les animations et PoseAssise() le plie sur le siege
            actuelle = a; aUneAnim = false; graphe.Destroy(); return;
        }
        if (c == null && a != Anim.Attente) { a = (a == Anim.Assis) ? a : Anim.Attente; c = Clip(a); }
        if (a == actuelle && aUneAnim) return;
        actuelle = a;
        if (c == null) return;

        // l'ancienne animation passe sur l'entree 1, la nouvelle sur l'entree 0
        Playable ancienne = mixeur.GetInput(0);
        Playable vieille = mixeur.GetInput(1);
        mixeur.DisconnectInput(0);
        mixeur.DisconnectInput(1);
        if (vieille.IsValid()) vieille.Destroy();
        AnimationClipPlayable nouvelle = AnimationClipPlayable.Create(graphe, c);
        nouvelle.SetApplyFootIK(true);
        graphe.Connect(nouvelle, 0, mixeur, 0);
        if (ancienne.IsValid()) graphe.Connect(ancienne, 0, mixeur, 1);
        fondu = Mathf.Max(0.01f, duree);
        poids = (ancienne.IsValid() && duree > 0f) ? 0f : 1f;
        mixeur.SetInputWeight(0, poids);
        mixeur.SetInputWeight(1, 1f - poids);
        aUneAnim = true;
    }

    public Anim Actuelle { get { return actuelle; } }

    void Update()
    {
        if (!graphe.IsValid() || !aUneAnim) return;
        if (poids < 1f)
        {
            poids = Mathf.Min(1f, poids + Time.deltaTime / fondu);
            mixeur.SetInputWeight(0, poids);
            mixeur.SetInputWeight(1, 1f - poids);
        }
        // les animations tournent en boucle (sauf "ramasser" qui reste baisse a la fin)
        for (int i = 0; i < 2; i++)
        {
            Playable p = mixeur.GetInput(i);
            if (!p.IsValid()) continue;
            AnimationClip c = ((AnimationClipPlayable)p).GetAnimationClip();
            if (c == null || c.length <= 0f) continue;
            double t = p.GetTime();
            bool boucle = !(i == 0 && actuelle == Anim.Ramasser);
            if (t > c.length) p.SetTime(boucle ? t % c.length : c.length);
        }
    }

    void LateUpdate()
    {
        // assis sans animation : on le plie nous-memes
        if (!aUneAnim && actuelle == Anim.Assis) PoseAssise();
        // pas d'animation du tout : au moins les bras le long du corps
        else if (!aUneAnim)
        {
            Vector3 dr = transform.right, ht = transform.up;
            Pointer(brasG, Os(HumanBodyBones.LeftLowerArm), -ht - dr * 0.12f);
            Pointer(brasD, Os(HumanBodyBones.RightLowerArm), -ht + dr * 0.12f);
        }
        // assis sur le siege : on cale les hanches (les 5 premieres images)
        if (AlignerSur != null && hanches != null && alignements < 5)
        {
            alignements++;
            transform.position += AlignerSur.position - hanches.position;
        }
        if (CacherTeteInterieur && tete != null)
            tete.localScale = CameraJeu.Interieur ? teteEchelle * 0.001f : teteEchelle;
    }

    void OnEnable()
    {
        // (re)active (ex : le chauffeur cache puis remontre) : on rebranche l'animation
        if (animator != null && graphe.IsValid() && aUneAnim)
        {
            Anim a = actuelle;
            CreerGraphe();
            actuelle = Anim.Attente;
            Jouer(a, 0f);
        }
    }

    void OnDestroy()
    {
        if (graphe.IsValid()) graphe.Destroy();
    }

    // ------------------------------------------------------------------ La tenue tunisienne

    static readonly string[] motsHaut = { "shirt", "top", "jacket", "hoodie", "sweat", "coat", "torso", "upper", "vest", "blouse", "sweater", "cloth" };
    static readonly string[] motsBas = { "pant", "jean", "trouser", "short", "bottom", "lower", "leg", "skirt" };
    static readonly string[] motsChaussures = { "shoe", "sneaker", "boot", "foot", "feet", "sandal" };
    static readonly string[] motsCheveux = { "hair", "beard", "brow", "lash", "moustache" };
    static readonly string[] motsYeux = { "eye", "cornea", "teeth", "tongue" };
    bool visageNu;   // la peau n'a pas de texture (fichier .fbx sans textures extraites) : visage tout blanc
    public static readonly Color BleuDengri = new Color(0.16f, 0.24f, 0.52f);

    // Le haut et le pantalon deviennent bleu dengri (si le modele a des materiaux separes)
    void Dengri(Heros.Look L)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            Material[] ms = r.materials;
            for (int i = 0; i < ms.Length; i++)
            {
                string n = (ms[i].name + " " + r.name).ToLowerInvariant();
                Color? c = null;
                if (Contient(n, motsChaussures)) c = L.couleurChaussures;
                else if (Contient(n, motsBas)) c = Clair(L.couleurBas);
                else if (Contient(n, motsHaut)) c = Clair(L.haut1);
                else if (Contient(n, motsCheveux)) c = ms[i].mainTexture == null ? L.couleurCheveux : (Color?)null;
                else if (!Contient(n, motsYeux) && ms[i].mainTexture == null)
                {
                    // la peau (corps / tete) sans texture : couleur de peau du personnage
                    c = L.peau;
                    visageNu = true;
                }
                if (c == null) continue;
                if (ms[i].HasProperty("_BaseColor")) ms[i].SetColor("_BaseColor", c.Value);
                if (ms[i].HasProperty("_Color")) ms[i].SetColor("_Color", c.Value);
            }
            r.materials = ms;
        }
    }

    static bool Contient(string n, string[] mots) { foreach (string m in mots) if (n.Contains(m)) return true; return false; }
    // la couleur multiplie la texture du modele : on l'eclaircit un peu pour garder un beau bleu
    static Color Clair(Color c) { return Color.Lerp(c, Color.white, 0.25f); }

    static Texture2D texKofiya;
    public static Texture2D TextureKofiyaPublique() { return TextureKofiya(); }
    static Texture2D TextureKofiya()
    {
        if (texKofiya != null) return texKofiya;
        // le motif "filet" noir et blanc de la kofiya
        int n = 64;
        texKofiya = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        Color[] px = new Color[n * n];
        Color blanc = new Color(0.93f, 0.92f, 0.88f), noir = new Color(0.06f, 0.06f, 0.07f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int cx = x % 16, cy = y % 16;
                bool ligne = cx < 3 || cy < 3;
                bool losange = Mathf.Abs(cx - 9) + Mathf.Abs(cy - 9) <= 3;
                bool bande = (y / 16) % 4 == 3 && cy > 4 && cy < 12;
                px[y * n + x] = (ligne || losange || bande) ? noir : blanc;
            }
        texKofiya.SetPixels(px);
        texKofiya.Apply();
        return texKofiya;
    }

    // La kofiya posee sur les epaules : un col autour du cou + deux pans qui tombent devant
    void Kofiya()
    {
        Transform cou = Os(HumanBodyBones.Neck);
        Transform torse = Os(HumanBodyBones.UpperChest);
        if (torse == null) torse = Os(HumanBodyBones.Chest);
        if (cou == null || torse == null || brasG == null || brasD == null) return;
        float w = Vector3.Distance(brasG.position, brasD.position);   // largeur des epaules
        Vector3 av = transform.forward, haut = transform.up, droite = transform.right;
        Vector3 c = cou.position - haut * w * 0.12f;

        Material m = ModeleHeros.Creer(Color.white, 0.05f, 0f);
        Texture2D t = TextureKofiya();
        m.mainTexture = t;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        m.mainTextureScale = new Vector2(2f, 2f);

        Transform k = new GameObject("Kofiya").transform;
        k.position = c;
        k.rotation = transform.rotation;
        float rx = w * 0.40f, rz = w * 0.30f;
        int seg = 16;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            Vector3 p0 = droite * Mathf.Cos(a0) * rx + av * Mathf.Sin(a0) * rz;
            Vector3 p1 = droite * Mathf.Cos(a1) * rx + av * Mathf.Sin(a1) * rz;
            Vector3 mil = (p0 + p1) * 0.5f;
            float devant = Mathf.Max(0f, Vector3.Dot(mil.normalized, av));
            Vector3 pos = c + mil - haut * devant * w * 0.10f;
            Transform s = Morceau(k, pos, Quaternion.LookRotation(p1 - p0, haut) * Quaternion.Euler(0f, 0f, 0f),
                                  new Vector3(w * 0.10f, w * 0.16f, (p1 - p0).magnitude * 1.15f), m);
            s.rotation = Quaternion.LookRotation(p1 - p0, haut) * Quaternion.AngleAxis(devant * 25f, Vector3.right);
        }
        // les deux pans devant la poitrine, avec les franges
        for (int cote = -1; cote <= 1; cote += 2)
        {
            Vector3 pos = c + av * rz * 0.95f + droite * cote * w * 0.17f - haut * w * 0.55f;
            Quaternion rot = Quaternion.LookRotation(av, haut) * Quaternion.Euler(-6f, 0f, cote * 5f);
            Morceau(k, pos, rot, new Vector3(w * 0.25f, w * 0.95f, w * 0.035f), m);
            Material frange = ModeleHeros.Creer(new Color(0.9f, 0.89f, 0.85f), 0.05f, 0f);
            Morceau(k, pos - haut * w * 0.5f, rot, new Vector3(w * 0.25f, w * 0.06f, w * 0.03f), frange);
        }
        k.SetParent(torse, true);
    }

    // Longueur de la tete (du bas du crane au sommet)
    float LongueurTete()
    {
        if (tete == null) return 0.2f;
        Transform bout = null;
        foreach (Transform x in tete.GetComponentsInChildren<Transform>())
            if (x.name.ToLowerInvariant().Contains("headtop")) { bout = x; break; }
        float lt = bout != null ? Vector3.Distance(bout.position, tete.position) : 0.2f * transform.lossyScale.y;
        return lt < 0.05f ? 0.2f : lt;
    }

    // Le visage dessine : cheveux courts, sourcils, yeux (si pas de lunettes), moustache / barbe
    void Visage(Heros.Look L)
    {
        if (tete == null) return;
        float lt = LongueurTete();
        Vector3 av = transform.forward, haut = transform.up, droite = transform.right;
        Vector3 o = tete.position;
        Transform v = new GameObject("Visage dessine").transform;
        v.SetPositionAndRotation(o, transform.rotation);
        Material cheveux = ModeleHeros.Creer(L.couleurCheveux, 0.35f, 0f);
        Material noir = ModeleHeros.Creer(new Color(0.04f, 0.03f, 0.03f), 0.6f, 0f);
        Material blanc = ModeleHeros.Creer(new Color(0.95f, 0.94f, 0.92f), 0.7f, 0f);
        Material levres = ModeleHeros.Creer(Color.Lerp(L.peau, new Color(0.55f, 0.2f, 0.18f), 0.5f), 0.4f, 0f);
        Quaternion r = transform.rotation;
        // les cheveux : une calotte sur le haut et l'arriere du crane
        if (L.cheveux != Heros.Cheveux.Caches)
        {
            // (Phase 5) On mesure le vrai crane du modele (haut, largeur, avant/arriere) : avant, la calotte etait
            // calculee "a l'oeil" et restait sous le crane -> crane chauve avec une bande de cheveux autour.
            if (MesurerCrane(o, av, haut, droite, lt, out float sommet, out float demiLarg, out float arriere, out float avant))
            {
                float prof = avant - arriere, milieu = (avant + arriere) * 0.5f;
                // calotte : couvre le haut du crane, un peu plus grande que lui, front degage
                Boule(v, o + haut * (sommet - lt * 0.20f) + av * (milieu - prof * 0.10f), r,
                      new Vector3(demiLarg * 2.12f, lt * 0.50f, prof * 1.04f), cheveux);
                // arriere de la tete, jusqu'a la nuque
                Boule(v, o + haut * (sommet * 0.58f) + av * (arriere + prof * 0.30f), r,
                      new Vector3(demiLarg * 2.06f, sommet * 0.62f, prof * 0.62f), cheveux);
                for (int c = -1; c <= 1; c += 2)   // les pattes
                    Morceau(v, o + haut * sommet * 0.45f + droite * c * demiLarg * 0.98f + av * (milieu + prof * 0.08f), r,
                            new Vector3(lt * 0.06f, sommet * 0.22f, prof * 0.16f), cheveux);
            }
            else
            {
                Boule(v, o + haut * lt * 0.74f - av * lt * 0.06f, r, new Vector3(lt * 0.86f, lt * 0.46f, lt * 1.0f), cheveux);
                Boule(v, o + haut * lt * 0.52f - av * lt * 0.30f, r, new Vector3(lt * 0.84f, lt * 0.62f, lt * 0.48f), cheveux);
                for (int c = -1; c <= 1; c += 2)   // les pattes
                    Morceau(v, o + haut * lt * 0.42f + droite * c * lt * 0.40f + av * lt * 0.08f, r, new Vector3(lt * 0.06f, lt * 0.22f, lt * 0.16f), cheveux);
            }
        }
        // les sourcils
        for (int c = -1; c <= 1; c += 2)
            Morceau(v, o + haut * lt * 0.54f + droite * c * lt * 0.16f + av * lt * 0.46f, r * Quaternion.Euler(0f, 0f, -c * 8f),
                    new Vector3(lt * 0.17f, lt * (L.sourcilsEpais ? 0.05f : 0.035f), lt * 0.04f), cheveux);
        // les yeux (caches par les lunettes noires si il les porte)
        if (!L.A(Heros.Accessoire.LunettesSoleil))
            for (int c = -1; c <= 1; c += 2)
            {
                Vector3 oeil = o + haut * lt * 0.44f + droite * c * lt * 0.16f + av * lt * 0.44f;
                Boule(v, oeil, r, new Vector3(lt * 0.12f, lt * 0.07f, lt * 0.04f), blanc);
                Boule(v, oeil + av * lt * 0.018f, r, new Vector3(lt * 0.06f, lt * 0.06f, lt * 0.03f), noir);
            }
        // la bouche
        Morceau(v, o + haut * lt * 0.12f + av * lt * 0.47f, r, new Vector3(lt * 0.2f, lt * 0.035f, lt * 0.03f), levres);
        // moustache et barbe
        if (L.moustache || L.barbe || L.barbeCourte)
            Morceau(v, o + haut * lt * 0.19f + av * lt * 0.49f, r, new Vector3(lt * 0.28f, lt * 0.06f, lt * 0.04f), cheveux);
        if (L.barbe || L.barbeCourte)
        {
            float ep = L.barbe ? 0.10f : 0.05f;
            Boule(v, o + haut * lt * 0.02f + av * lt * 0.40f, r, new Vector3(lt * 0.42f, lt * 0.22f, lt * (0.18f + ep)), cheveux);
            for (int c = -1; c <= 1; c += 2)
                Morceau(v, o + haut * lt * 0.14f + droite * c * lt * 0.30f + av * lt * 0.26f, r * Quaternion.Euler(0f, c * 35f, 0f),
                        new Vector3(lt * 0.06f, lt * 0.26f, lt * 0.24f), cheveux);
        }
        v.SetParent(tete, true);
    }

    // (Phase 5) Mesure du crane a partir du maillage du modele (pose de depart) : distances depuis l'os de la tete
    // le long des axes du personnage. Renvoie false si on ne trouve pas assez de points (on garde l'ancien calcul).
    bool MesurerCrane(Vector3 o, Vector3 av, Vector3 haut, Vector3 droite, float lt,
                      out float sommet, out float demiLarg, out float arriere, out float avant)
    {
        sommet = 0f; demiLarg = 0f; arriere = 0f; avant = 0f;
        List<Vector3> pts = new List<Vector3>();
        Mesh tmp = new Mesh();
        foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.sharedMesh == null) continue;
            string n = smr.name.ToLowerInvariant();
            if (Contient(n, motsCheveux)) continue;   // on mesure la peau, pas des cheveux deja presents
            tmp.Clear();
            smr.BakeMesh(tmp, true);
            Matrix4x4 m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            Vector3[] vs = tmp.vertices;
            for (int i = 0; i < vs.Length; i++)
            {
                Vector3 d = m.MultiplyPoint3x4(vs[i]) - o;
                float y = Vector3.Dot(d, haut);
                if (y < -0.1f * lt || y > 1.6f * lt) continue;
                float x = Vector3.Dot(d, droite), z = Vector3.Dot(d, av);
                if (Mathf.Abs(x) > 0.9f * lt || Mathf.Abs(z) > 0.9f * lt) continue;   // pas les epaules ni les mains
                pts.Add(new Vector3(x, y, z));
            }
        }
        Destroy(tmp);
        if (pts.Count < 30) return false;
        foreach (Vector3 q in pts) sommet = Mathf.Max(sommet, q.y);
        if (sommet < 0.5f * lt || sommet > 1.5f * lt) return false;
        int nb = 0;
        arriere = float.MaxValue; avant = float.MinValue;
        foreach (Vector3 q in pts)
        {
            if (q.y < sommet * 0.45f || q.y > sommet * 0.9f) continue;   // la bande du crane, au-dessus des oreilles
            demiLarg = Mathf.Max(demiLarg, Mathf.Abs(q.x));
            arriere = Mathf.Min(arriere, q.z);
            avant = Mathf.Max(avant, q.z);
            nb++;
        }
        return nb >= 10 && demiLarg > 0.2f * lt && avant - arriere > 0.4f * lt;
    }

    static Transform Boule(Transform parent, Vector3 pos, Quaternion rot, Vector3 taille, Material m)
    {
        Transform t = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        Destroy(t.GetComponent<Collider>());
        t.name = "Morceau";
        t.SetPositionAndRotation(pos, rot);
        t.localScale = taille;
        t.GetComponent<Renderer>().sharedMaterial = m;
        t.SetParent(parent, true);
        return t;
    }

    // La montre au poignet gauche
    void Montre()
    {
        Transform main = Os(HumanBodyBones.LeftHand), avantBras = Os(HumanBodyBones.LeftLowerArm);
        if (main == null || avantBras == null) return;
        Vector3 axe = (main.position - avantBras.position);
        float l = axe.magnitude;
        if (l < 0.05f) return;
        axe /= l;
        Vector3 p = main.position - axe * l * 0.1f;
        Quaternion rot = Quaternion.LookRotation(axe, transform.up);
        float e = l * 0.16f;   // epaisseur du poignet
        Material bracelet = ModeleHeros.Creer(new Color(0.12f, 0.12f, 0.13f), 0.6f, 0.3f);
        Material or = ModeleHeros.Creer(new Color(0.85f, 0.70f, 0.35f), 0.9f, 1f);
        Material cadran = ModeleHeros.Creer(new Color(0.95f, 0.95f, 0.9f), 0.9f, 0f);
        Transform m = new GameObject("Montre").transform;
        m.SetPositionAndRotation(p, rot);
        Transform b = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        Destroy(b.GetComponent<Collider>());
        b.SetParent(m, false);
        b.localRotation = Quaternion.Euler(90f, 0f, 0f);
        b.localScale = new Vector3(e * 2.4f, l * 0.06f, e * 2.4f);
        b.GetComponent<Renderer>().sharedMaterial = bracelet;
        // le boitier dore sur le dessus du poignet
        Vector3 dessus = Vector3.Cross(axe, transform.right).normalized;
        if (Vector3.Dot(dessus, transform.up) < 0f) dessus = -dessus;
        Transform boitier = Morceau(m, p + dessus * e * 1.2f, rot, new Vector3(e * 1.5f, e * 0.5f, e * 1.5f), or);
        Morceau(m, p + dessus * e * 1.48f, rot, new Vector3(e * 1.2f, e * 0.1f, e * 1.2f), cadran);
        m.SetParent(main, true);
    }

    // Les lunettes noires sur le nez
    void Lunettes()
    {
        if (tete == null) return;
        Transform bout = null;
        foreach (Transform x in tete.GetComponentsInChildren<Transform>())
            if (x.name.ToLowerInvariant().Contains("headtop")) { bout = x; break; }
        float lt = bout != null ? Vector3.Distance(bout.position, tete.position) : 0.2f;
        if (lt < 0.05f) lt = 0.2f;
        Vector3 av = transform.forward, haut = transform.up, droite = transform.right;
        Vector3 yeux = tete.position + haut * lt * 0.42f + av * lt * 0.5f;
        float s = lt / 0.2f;
        Material noir = ModeleHeros.Creer(new Color(0.03f, 0.03f, 0.035f), 0.95f, 0.2f);
        Transform l = new GameObject("Lunettes noires").transform;
        l.SetPositionAndRotation(yeux, transform.rotation);
        for (int c = -1; c <= 1; c += 2)
        {
            Morceau(l, yeux + droite * c * 0.032f * s, transform.rotation, new Vector3(0.05f, 0.032f, 0.006f) * s, noir);
            Morceau(l, yeux + droite * c * 0.068f * s - av * 0.05f * s, transform.rotation, new Vector3(0.004f, 0.006f, 0.1f) * s, noir);
        }
        Morceau(l, yeux + haut * 0.008f * s, transform.rotation, new Vector3(0.02f, 0.005f, 0.005f) * s, noir);
        l.SetParent(tete, true);
    }

    static Transform Morceau(Transform parent, Vector3 pos, Quaternion rot, Vector3 taille, Material m)
    {
        Transform t = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        Destroy(t.GetComponent<Collider>());
        t.name = "Morceau";
        t.SetPositionAndRotation(pos, rot);
        t.localScale = taille;
        t.GetComponent<Renderer>().sharedMaterial = m;
        t.SetParent(parent, true);
        return t;
    }
}
