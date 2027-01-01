using System.Collections.Generic;
using UnityEngine;

// Zgaw - RENDU REALISTE : des vraies surfaces pour le monde fabrique par le code
// ------------------------------------------------------------------------------------
// Le niveau est construit avec des cubes de couleur unie : sable, routes et murs ressemblent a du plastique.
// Ce script donne a chaque surface une TEXTURE calculee par le code (aucun fichier a telecharger) :
//   - Sable    : grain fin, petites rides du vent, zones plus claires et plus sombres
//   - Terre    : plaques de terre tassee, taches plus sombres
//   - Asphalte : granulat, fissures, zones usees par le soleil
//   - Piste    : terre battue avec cailloux
//   - Gravier, Roche, Crepi (murs chaules), Beton, Tole ondulee, Bois
// + une "normal map" (relief) pour que la lumiere rasante accroche le grain.
//
// Comment ca marche :
//   1. GenerateurRoutes donne un ROLE a ses materiaux : RenduRealiste.Role(materiau, Surface.Sable).
//      Le role est garde dans le nom du materiau ("Zgaw_Sable"), donc il reste meme apres Ctrl+S.
//   2. Au lancement du jeu, ce script (cree tout seul) retrouve ces materiaux et pose les textures.
//      Les cubes recoivent des coordonnees de texture "en metres" : la texture ne s'etire plus sur les
//      longs morceaux de route ou les grands murs.
// Rien a placer dans la scene. Rien n'est enregistre dans la scene : tout est refait a chaque lancement.
// Case a cocher : GenerateurRoutes -> Options Jeu -> Graphismes -> Textures Procedurales.
public class RenduRealiste : MonoBehaviour
{
    public enum Surface { Aucune, Sable, Terre, Asphalte, Piste, Gravier, Roche, Crepi, Beton, Tole, Bois, Ecorce, Feuillage }

    const string PREFIXE = "Zgaw_";

    // ------------------------------------------------------------------ Palette de la charte (ART_DIRECTION_BIBLE.md)

    public static readonly Color Sable     = Hex(0xD9B887);
    public static readonly Color Terre     = Hex(0xB98A60);
    public static readonly Color Beige     = Hex(0xE8DCC5);
    public static readonly Color Asphalte  = Hex(0xC6B9A2);
    public static readonly Color VertOlive = Hex(0x657451);
    public static readonly Color BleuCiel  = Hex(0x668BA0);
    public static readonly Color Doree     = Hex(0xD89B63);

    public static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }

    // ------------------------------------------------------------------ Donner un role a un materiau (appele par GenerateurRoutes)

    public static Material Role(Material m, Surface s)
    {
        if (m == null || s == Surface.Aucune) return m;
        m.name = PREFIXE + s;
        Reglage r = Reglages(s);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", r.lisse);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", r.metal);
        return m;
    }

    struct Reglage { public float tailleMetres, lisse, metal, relief; public int taille; }

    static Reglage Reglages(Surface s)
    {
        switch (s)
        {
            case Surface.Sable:    return new Reglage { tailleMetres = 7f,   lisse = 0.08f, metal = 0f,    relief = 0.40f, taille = 512 };
            case Surface.Terre:    return new Reglage { tailleMetres = 6f,   lisse = 0.10f, metal = 0f,    relief = 0.35f, taille = 256 };
            case Surface.Asphalte: return new Reglage { tailleMetres = 5f,   lisse = 0.22f, metal = 0f,    relief = 0.25f, taille = 512 };
            case Surface.Piste:    return new Reglage { tailleMetres = 5f,   lisse = 0.10f, metal = 0f,    relief = 0.35f, taille = 256 };
            case Surface.Gravier:  return new Reglage { tailleMetres = 2.5f, lisse = 0.12f, metal = 0f,    relief = 0.5f, taille = 256 };
            case Surface.Roche:    return new Reglage { tailleMetres = 5f,   lisse = 0.12f, metal = 0f,    relief = 0.7f, taille = 256 };
            case Surface.Crepi:    return new Reglage { tailleMetres = 3f,   lisse = 0.10f, metal = 0f,    relief = 0.3f, taille = 256 };
            case Surface.Beton:    return new Reglage { tailleMetres = 3f,   lisse = 0.14f, metal = 0f,    relief = 0.3f, taille = 256 };
            case Surface.Tole:     return new Reglage { tailleMetres = 2f,   lisse = 0.35f, metal = 0.55f, relief = 0.9f, taille = 256 };
            case Surface.Bois:     return new Reglage { tailleMetres = 1.6f, lisse = 0.18f, metal = 0f,    relief = 0.6f, taille = 256 };
            case Surface.Ecorce:   return new Reglage { tailleMetres = 1f,   lisse = 0.08f, metal = 0f,    relief = 0.8f, taille = 256 };
            case Surface.Feuillage:return new Reglage { tailleMetres = 1f,   lisse = 0.22f, metal = 0f,    relief = 0.6f, taille = 128 };
            default:               return new Reglage { tailleMetres = 4f,   lisse = 0.15f, metal = 0f,    relief = 0.5f, taille = 256 };
        }
    }

    static Surface RoleDe(Material m)
    {
        if (m == null) return Surface.Aucune;
        string n = m.name;
        if (!n.StartsWith(PREFIXE)) return Surface.Aucune;
        n = n.Substring(PREFIXE.Length);
        int espace = n.IndexOf(' ');          // "Zgaw_Sable (Instance)"
        if (espace > 0) n = n.Substring(0, espace);
        try { return (Surface)System.Enum.Parse(typeof(Surface), n); }
        catch { return Surface.Aucune; }
    }

    // ------------------------------------------------------------------ Creation automatique

    static RenduRealiste instance;
    readonly HashSet<Material> materiauxFaits = new HashSet<Material>();
    readonly HashSet<MeshRenderer> objetsFaits = new HashSet<MeshRenderer>();
    bool etaitEnJeu;
    float prochainPassage = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { instance = null; textures.Clear(); cubes.Clear(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Creer()
    {
        if (instance != null) return;
        GameObject go = new GameObject("Rendu Realiste");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RenduRealiste>();
    }

    void Start() { prochainPassage = Time.unscaledTime + 0.2f; }

    void Update()
    {
        // Au debut de la course, le niveau peut avoir ete refait (ancienne version) : on repasse.
        bool enJeu = GestionMissions.EnJeu;
        if (enJeu && !etaitEnJeu) prochainPassage = Time.unscaledTime + 0.5f;
        etaitEnJeu = enJeu;
        if (prochainPassage > 0f && Time.unscaledTime > prochainPassage)
        {
            prochainPassage = -1f;
            Appliquer();
        }
    }

    // Demande un nouveau passage (appele par GenerateurRoutes apres "Generer les routes" pendant le jeu)
    public static void Rafraichir()
    {
        if (instance != null) instance.prochainPassage = Time.unscaledTime + 0.1f;
    }

    void Appliquer()
    {
        if (!OptionsJeu.Actuel.texturesProcedurales) return;
        float debut = Time.realtimeSinceStartup;
        int nbMat = 0, nbObj = 0;
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            Material m = r.sharedMaterial;
            Surface s = RoleDe(m);
            if (s == Surface.Aucune) continue;

            if (materiauxFaits.Add(m)) { Texturer(m, s); nbMat++; }

            // Coordonnees de texture en metres (seulement pour les cubes de Unity)
            if (!objetsFaits.Add(r)) continue;
            MeshFilter f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null || f.sharedMesh.name != "Cube") continue;
            if (r.GetComponent<MeshCollider>() != null) continue;
            f.sharedMesh = CubeEnMetres(r.transform, Reglages(s).tailleMetres);
            nbObj++;
        }
        Debug.Log("[Rendu realiste] " + nbMat + " materiaux textures, " + nbObj + " objets mis a l'echelle, en "
                  + Mathf.RoundToInt((Time.realtimeSinceStartup - debut) * 1000f) + " ms.");
    }

    // ------------------------------------------------------------------ Pose des textures sur un materiau

    static void Texturer(Material m, Surface s)
    {
        Paire t = Textures(s);
        Reglage r = Reglages(s);
        if (m.HasProperty("_BaseMap"))
        {
            m.SetTexture("_BaseMap", t.couleur);
            m.SetTextureScale("_BaseMap", Vector2.one);
        }
        m.mainTexture = t.couleur;

        // La texture assombrit un peu : on remonte la couleur pour que la moyenne reste celle de la palette
        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
        float k = 1f / t.moyenne;
        Color corrige = new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k), c.a);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", corrige);

        if (m.HasProperty("_BumpMap") && t.relief != null)
        {
            m.SetTexture("_BumpMap", t.relief);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", r.relief);
            m.EnableKeyword("_NORMALMAP");
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", r.lisse);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", r.metal);
    }

    // ------------------------------------------------------------------ Cubes avec coordonnees en metres

    static readonly Dictionary<string, Mesh> cubes = new Dictionary<string, Mesh>();

    static float Arrondi(float v, float pas) { return Mathf.Max(pas, Mathf.Round(v / pas) * pas); }

    // Un cube dont la texture fait "tailleMetres" sur chaque face, decalee selon la position dans le monde :
    // deux morceaux de route voisins ne montrent pas le meme bout de texture (pas de motif qui se repete).
    static Mesh CubeEnMetres(Transform t, float tailleMetres)
    {
        Vector3 e = t.lossyScale;
        // Arrondi au demi-metre (au quart en dessous de 2 m) : on reutilise les memes formes, moins de memoire
        float sx = Mathf.Abs(e.x) < 2f ? Arrondi(Mathf.Abs(e.x), 0.25f) : Arrondi(Mathf.Abs(e.x), 0.5f);
        float sy = Mathf.Abs(e.y) < 2f ? Arrondi(Mathf.Abs(e.y), 0.25f) : Arrondi(Mathf.Abs(e.y), 0.5f);
        float sz = Mathf.Abs(e.z) < 2f ? Arrondi(Mathf.Abs(e.z), 0.25f) : Arrondi(Mathf.Abs(e.z), 0.5f);

        // Decalage (4 positions par axe) d'apres la place de l'objet le long de ses propres axes
        Vector3 pos = t.position;
        int ox = Quart(Vector3.Dot(pos, t.right), tailleMetres);
        int oy = Quart(Vector3.Dot(pos, t.up), tailleMetres);
        int oz = Quart(Vector3.Dot(pos, t.forward), tailleMetres);

        string cle = sx + "|" + sy + "|" + sz + "|" + ox + oy + oz + "|" + tailleMetres;
        if (cubes.TryGetValue(cle, out Mesh deja)) return deja;

        Vector3 taille = new Vector3(sx, sy, sz);
        Vector3 decalage = new Vector3(ox, oy, oz) * (tailleMetres / 4f);
        float k = 1f / tailleMetres;
        var v = new List<Vector3>(24); var n = new List<Vector3>(24); var uv = new List<Vector2>(24); var tg = new List<Vector4>(24);
        var tri = new List<int>(36);
        Face(v, n, uv, tg, tri, Vector3.up,      Vector3.right,   Vector3.forward, taille, decalage, k);
        Face(v, n, uv, tg, tri, Vector3.down,    Vector3.right,   Vector3.back,    taille, decalage, k);
        Face(v, n, uv, tg, tri, Vector3.forward, Vector3.left,    Vector3.up,      taille, decalage, k);
        Face(v, n, uv, tg, tri, Vector3.back,    Vector3.right,   Vector3.up,      taille, decalage, k);
        Face(v, n, uv, tg, tri, Vector3.right,   Vector3.forward, Vector3.up,      taille, decalage, k);
        Face(v, n, uv, tg, tri, Vector3.left,    Vector3.back,    Vector3.up,      taille, decalage, k);

        Mesh m = new Mesh { name = "Cube metres" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTangents(tg); m.SetTriangles(tri, 0);
        m.RecalculateBounds();
        m.UploadMeshData(true);
        cubes[cle] = m;
        return m;
    }

    static int Quart(float distance, float tuile)
    {
        float f = distance / tuile;
        f -= Mathf.Floor(f);
        return Mathf.Clamp(Mathf.FloorToInt(f * 4f), 0, 3);
    }

    static void Face(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Vector4> tg, List<int> tri,
                     Vector3 normale, Vector3 axeU, Vector3 axeV, Vector3 taille, Vector3 decalage, float k)
    {
        int i0 = v.Count;
        Vector3 c = normale * 0.5f;
        Vector3[] coins = { c - axeU * 0.5f - axeV * 0.5f, c + axeU * 0.5f - axeV * 0.5f,
                            c + axeU * 0.5f + axeV * 0.5f, c - axeU * 0.5f + axeV * 0.5f };
        foreach (Vector3 coin in coins)
        {
            v.Add(coin);
            // Position du coin en metres (+ decalage), lue le long des axes de la face
            Vector3 metres = Vector3.Scale(coin, taille) + decalage;
            uv.Add(new Vector2(Vector3.Dot(metres, axeU) * k, Vector3.Dot(metres, axeV) * k));
        }
        float w = Vector3.Dot(Vector3.Cross(normale, axeU), axeV) >= 0f ? 1f : -1f;
        for (int q = 0; q < 4; q++) { n.Add(normale); tg.Add(new Vector4(axeU.x, axeU.y, axeU.z, w)); }
        // Ordre des sommets : face visible depuis l'exterieur (sens horaire pour Unity)
        if (Vector3.Dot(Vector3.Cross(axeU, axeV), normale) < 0f)
        { tri.Add(i0); tri.Add(i0 + 2); tri.Add(i0 + 1); tri.Add(i0); tri.Add(i0 + 3); tri.Add(i0 + 2); }
        else
        { tri.Add(i0); tri.Add(i0 + 1); tri.Add(i0 + 2); tri.Add(i0); tri.Add(i0 + 2); tri.Add(i0 + 3); }
    }

    // ------------------------------------------------------------------ Textures calculees (une fois par type)

    struct Paire { public Texture2D couleur, relief; public float moyenne; }
    static readonly Dictionary<Surface, Paire> textures = new Dictionary<Surface, Paire>();

    static Paire Textures(Surface s)
    {
        if (textures.TryGetValue(s, out Paire p)) return p;
        int N = Reglages(s).taille;
        int graine = (int)s * 131 + 7;
        float[] h = new float[N * N];     // relief 0..1
        Color32[] col = new Color32[N * N];
        double somme = 0;

        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (float)x / N, v = (float)y / N;
                Echantillon(s, u, v, N, graine, out float lum, out Color teinte, out float relief);
                h[y * N + x] = relief;
                Color c = teinte * Mathf.Clamp01(lum);
                somme += (c.r + c.g + c.b) / 3f;
                col[y * N + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
            }

        Texture2D tc = new Texture2D(N, N, TextureFormat.RGBA32, true, false) { name = "Zgaw " + s, wrapMode = TextureWrapMode.Repeat,
                                                                                filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        tc.SetPixels32(col);
        tc.Apply(true, true);

        // Normal map : pente du relief. Encodage "AG" (x dans l'alpha, y dans le vert) attendu par URP sur PC.
        Color32[] nm = new Color32[N * N];
        float force = 1.2f;   // relief doux : grain fin, pas des cailloux ni des vagues
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = h[y * N + (x + 1) % N] - h[y * N + (x - 1 + N) % N];
                float dy = h[((y + 1) % N) * N + x] - h[((y - 1 + N) % N) * N + x];
                Vector3 no = new Vector3(-dx * force, -dy * force, 1f).normalized;
                byte nx = (byte)((no.x * 0.5f + 0.5f) * 255f);
                byte ny = (byte)((no.y * 0.5f + 0.5f) * 255f);
                byte nz = (byte)((no.z * 0.5f + 0.5f) * 255f);
                nm[y * N + x] = new Color32(255, ny, nz, nx);
            }
        Texture2D tn = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Zgaw " + s + " relief", wrapMode = TextureWrapMode.Repeat,
                                                                               filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        tn.SetPixels32(nm);
        tn.Apply(true, true);

        p = new Paire { couleur = tc, relief = tn, moyenne = Mathf.Max(0.3f, (float)(somme / (N * N))) };
        textures[s] = p;
        return p;
    }

    // Une valeur de la texture : luminosite (0.6..1), legere teinte, relief (0..1)
    static void Echantillon(Surface s, float u, float v, int N, int g, out float lum, out Color teinte, out float relief)
    {
        teinte = Color.white;
        switch (s)
        {
            case Surface.Sable:
            {
                float grandes = Fbm(u, v, 3, 3, g);                     // zones claires / sombres
                float rides = Mathf.Sin((v * 22f + Fbm(u, v, 4, 2, g + 5) * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;   // rides du vent
                float grain = Bruit(u, v, N / 2, g + 9);
                relief = 0.25f * rides + 0.45f * grandes + 0.3f * grain;
                lum = 0.84f + 0.03f * (grandes - 0.5f) * 2f + 0.03f * (rides - 0.5f) + 0.04f * (grain - 0.5f);   // peu de grandes taches : pas de plaques d'un bloc a l'autre
                teinte = Color.Lerp(new Color(1.00f, 0.98f, 0.95f), new Color(0.97f, 0.93f, 0.90f), Fbm(u, v, 2, 2, g + 21));
                break;
            }
            case Surface.Terre:
            {
                float plaques = Fbm(u, v, 4, 4, g);
                float taches = Lisse(0.55f, 0.75f, Fbm(u, v, 6, 3, g + 3));
                float grain = Bruit(u, v, N / 2, g + 11);
                relief = 0.6f * plaques + 0.4f * grain;
                lum = 0.86f + 0.04f * (plaques - 0.5f) - 0.04f * taches + 0.06f * (grain - 0.5f);
                break;
            }
            case Surface.Asphalte:
            {
                float granulat = Bruit(u, v, N / 2, g) * 0.6f + Bruit(u, v, N / 4, g + 1) * 0.4f;
                float usure = Fbm(u, v, 3, 3, g + 2);                   // zones decolorees par le soleil
                float f = Fbm(u, v, 5, 4, g + 4);
                float fissure = 1f - Lisse(0f, 0.018f, Mathf.Abs(f - 0.5f));
                fissure *= Lisse(0.45f, 0.65f, Fbm(u, v, 2, 2, g + 6));   // fissures par endroits seulement
                relief = 0.7f * granulat - 0.5f * fissure + 0.3f;
                lum = 0.84f + 0.12f * (granulat - 0.5f) + 0.03f * (usure - 0.5f) - 0.30f * fissure;
                break;
            }
            case Surface.Piste:
            {
                float base_ = Fbm(u, v, 4, 4, g);
                float cailloux = Lisse(0.70f, 0.85f, Bruit(u, v, 96, g + 8) * 0.6f + Bruit(u, v, 48, g + 9) * 0.4f);
                float traces = Lisse(0.55f, 0.75f, Fbm(u, v, 2, 3, g + 10));   // zones tassees par les roues, plus sombres
                float grain = Bruit(u, v, N / 2, g + 12);
                relief = 0.55f * base_ + 0.25f * cailloux + 0.2f * grain;
                lum = 0.86f + 0.04f * (base_ - 0.5f) + 0.06f * cailloux - 0.02f * traces + 0.05f * (grain - 0.5f);
                break;
            }
            case Surface.Gravier:
            {
                float a = Bruit(u, v, 48, g), b = Bruit(u, v, 96, g + 1);
                float pierres = Lisse(0.45f, 0.6f, a * 0.6f + b * 0.4f);
                relief = pierres;
                lum = 0.72f + 0.22f * pierres + 0.06f * (Bruit(u, v, N / 2, g + 2) - 0.5f);
                teinte = Color.Lerp(new Color(1f, 0.97f, 0.94f), new Color(0.94f, 0.94f, 0.95f), b);
                break;
            }
            case Surface.Roche:
            {
                float f = Fbm(u, v, 4, 5, g);
                float strates = Mathf.Sin((v * 9f + f * 2.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                relief = 0.6f * f + 0.4f * strates;
                lum = 0.80f + 0.14f * (f - 0.5f) + 0.06f * (strates - 0.5f);
                break;
            }
            case Surface.Crepi:
            {
                float nuages = Fbm(u, v, 3, 3, g);
                float salissure = Lisse(0.6f, 0.8f, Fbm(u, v, 5, 3, g + 2));
                float grain = Bruit(u, v, N / 2, g + 4);
                relief = 0.3f * nuages + 0.7f * grain;
                lum = 0.93f + 0.03f * (nuages - 0.5f) - 0.03f * salissure + 0.04f * (grain - 0.5f);
                teinte = Color.Lerp(Color.white, new Color(0.97f, 0.94f, 0.90f), salissure);
                break;
            }
            case Surface.Beton:
            {
                float nuages = Fbm(u, v, 4, 3, g);
                float pores = Lisse(0.78f, 0.85f, Bruit(u, v, N / 4, g + 3));
                relief = 0.5f * nuages - 0.4f * pores + 0.4f;
                lum = 0.88f + 0.03f * (nuages - 0.5f) - 0.06f * pores;
                break;
            }
            case Surface.Tole:
            {
                float onde = Mathf.Sin(v * Mathf.PI * 2f * 12f) * 0.5f + 0.5f;   // tole ondulee (12 ondes par tuile, dans le sens de la pente)
                float rouille = Lisse(0.6f, 0.78f, Fbm(u, v, 4, 4, g));
                relief = onde;
                lum = 0.80f + 0.12f * (onde - 0.5f) - 0.10f * rouille;
                teinte = Color.Lerp(Color.white, new Color(0.85f, 0.62f, 0.45f), rouille);
                break;
            }
            case Surface.Bois:
            {
                float planche = Mathf.Floor(u * 6f);
                float veine = Mathf.Sin((v * 30f + Fbm(u, v, 3, 2, g) * 4f + planche * 1.7f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float joint = 1f - Lisse(0f, 0.02f, Mathf.Abs(u * 6f - Mathf.Round(u * 6f)));
                relief = 0.6f * veine - 0.8f * joint + 0.4f;
                lum = 0.82f + 0.10f * (veine - 0.5f) - 0.30f * joint + 0.04f * (Hash((int)planche, 0, g) - 0.5f);
                break;
            }
            case Surface.Ecorce:
            {
                // Tronc de palmier : anneaux (bases des anciennes palmes) + fibres verticales
                float anneaux = Mathf.Abs(Mathf.Sin((v * 8f + Fbm(u, v, 4, 2, g) * 0.6f) * Mathf.PI));
                float fibres = Bruit(u, v, 64, g + 3);
                relief = 0.7f * anneaux + 0.3f * fibres;
                lum = 0.78f + 0.16f * (anneaux - 0.5f) + 0.06f * (fibres - 0.5f);
                break;
            }
            case Surface.Feuillage:
            {
                // Feuilles : nervures fines et taches plus claires (la lumiere passe a travers)
                float nervures = Mathf.Sin((u * 24f + Fbm(u, v, 3, 2, g) * 2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float taches = Fbm(u, v, 4, 3, g + 5);
                relief = 0.6f * nervures + 0.4f * taches;
                lum = 0.82f + 0.08f * (nervures - 0.5f) + 0.10f * (taches - 0.5f);
                break;
            }
            default:
                relief = 0.5f; lum = 0.88f; break;
        }
        relief = Mathf.Clamp01(relief);
    }

    // ------------------------------------------------------------------ Bruit qui se repete sans couture

    // Transition douce de 0 a 1 quand x va de a a b (comme smoothstep des shaders)
    static float Lisse(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float Hash(int x, int y, int g)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + g * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    // Bruit de valeur periodique : "periode" cases sur la largeur de la texture
    static float Bruit(float u, float v, int periode, int g)
    {
        periode = Mathf.Max(1, periode);
        float x = u * periode, y = v * periode;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int xa = ((x0 % periode) + periode) % periode, xb = (xa + 1) % periode;
        int ya = ((y0 % periode) + periode) % periode, yb = (ya + 1) % periode;
        float a = Hash(xa, ya, g), b = Hash(xb, ya, g), c = Hash(xa, yb, g), d = Hash(xb, yb, g);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float u, float v, int periode, int octaves, int g)
    {
        float s = 0f, amp = 0.5f, total = 0f;
        for (int o = 0; o < octaves; o++)
        {
            s += Bruit(u, v, periode, g + o * 17) * amp;
            total += amp;
            periode *= 2;
            amp *= 0.5f;
        }
        return s / total;
    }
}
