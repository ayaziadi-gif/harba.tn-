using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Contrebande Tunisie - la MUSIQUE du jeu (3 ambiances qui changent toutes seules)
// - MENU      : oud calme + bourdon + bendir doux (menu, introduction, fin de partie)
// - ROUTE     : darbouka + basse + flute gasba (quand tu conduis)
// - POURSUITE : darbouka rapide + qraqeb + ghaita (quand la police te suit)
// Le passage d'une musique a l'autre se fait en fondu. Touche M : couper / remettre.
// Le volume se regle dans l'Inspector : GenerateurRoutes > Options Jeu > Musique.
//
// TES PROPRES MUSIQUES : mets tes fichiers (.mp3, .ogg ou .wav) dans  Assets/Resources/Sons/
// avec ces noms exacts :  musique_menu   musique_route   musique_poursuite
// (un fichier manquant = la musique generee est jouee a la place)
// Rien a placer dans la scene : ce script se cree tout seul.
public class MusiqueJeu : MonoBehaviour
{
    public static MusiqueJeu Instance { get; private set; }
    // Pour la scene de la radio dans l'introduction : silence (3 h du matin), puis la musique de la route
    public static bool Silence, RadioRoute;
    // La radio du pick-up : 0 = Oud de nuit (calme), 1 = Mezoued (darbouka), 2 = Turbo (ghaita rapide)
    // Ecoute = la station qu'on entend pendant le choix (-1 = rien). Station = celle choisie pour la route.
    public static int Ecoute = -1;
    public static int Station = 1;
    const int FREQ = 22050;

    enum Ambiance { Aucune, Menu, Route, Poursuite }
    static readonly Dictionary<Ambiance, AudioClip> cache = new Dictionary<Ambiance, AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Instance = null; cache.Clear(); Silence = false; RadioRoute = false; Ecoute = -1; stations = null; }

    // ------------------------------------------------------------------ LES STATIONS DE LA RADIO
    // = TOUTES tes chansons (plus de 25 secondes) dans Assets/Resources/Sons (ou Resources/Musiques),
    // quel que soit leur nom. Si tu n'en as aucune : les 3 musiques du jeu (oud, mezoued, ghaita).
    static List<AudioClip> stations;
    public static List<AudioClip> Stations()
    {
        if (stations != null) return stations;
        stations = new List<AudioClip>();
        foreach (string dossier in new[] { "Sons", "Musiques", "Musique", "Chansons" })
            foreach (AudioClip c in Resources.LoadAll<AudioClip>(dossier))
                if (c != null && c.length >= 25f && !c.name.StartsWith("voix_") && !stations.Contains(c)) stations.Add(c);
        stations.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        if (stations.Count == 0)
        {
            stations.Add(Clip(Ambiance.Menu));
            stations.Add(Clip(Ambiance.Route));
            stations.Add(Clip(Ambiance.Poursuite));
        }
        string liste = "";
        foreach (AudioClip c in stations) liste += (liste == "" ? "" : ", ") + c.name;
        Debug.Log("[Radio] " + stations.Count + " station(s) : " + liste);
        return stations;
    }

    public static int NombreStations { get { return Stations().Count; } }

    public static AudioClip StationClip(int i)
    {
        List<AudioClip> l = Stations();
        return l.Count == 0 ? null : l[((i % l.Count) + l.Count) % l.Count];
    }

    // Le nom affiche sur la radio (le nom du fichier, joli)
    public static string NomStation(int i)
    {
        AudioClip c = StationClip(i);
        if (c == null) return "";
        string n = c.name;
        if (n.StartsWith("genere_") || n.StartsWith("Musique "))
        {
            if (c == Clip(Ambiance.Menu)) return "OUD DE NUIT";
            if (c == Clip(Ambiance.Poursuite)) return "TURBO GHAITA";
            return "MEZOUED STAR";
        }
        n = n.Replace("musique_", "").Replace('_', ' ').Replace('-', ' ').Trim();
        return n.ToUpperInvariant();
    }

    public static bool StationEstTaChanson(int i)
    {
        AudioClip c = StationClip(i);
        return c != null && !c.name.StartsWith("genere_") && c != cacheGenere(Ambiance.Menu) && c != cacheGenere(Ambiance.Route) && c != cacheGenere(Ambiance.Poursuite);
    }
    static AudioClip cacheGenere(Ambiance a) { return cache.TryGetValue(a, out AudioClip c) && c != null && c.name.StartsWith("genere_") ? c : null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AuLancement()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("Musique du jeu");
        DontDestroyOnLoad(go);   // la musique continue quand le jeu recharge la scene (Rejouer, Menu)
        go.AddComponent<MusiqueJeu>();
    }

    AudioSource[] pistes = new AudioSource[2];
    int active;
    Ambiance actuelle = Ambiance.Aucune;
    bool coupee;
    float finPoursuite;          // la musique de poursuite reste encore un peu apres la fuite
    float messageJusqua;
    float messageAmbiance;      // petit texte "Musique : ROUTE" quand elle change

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        for (int i = 0; i < 2; i++)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.loop = true;
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.volume = 0f;
            a.priority = 0;   // la musique n'est jamais coupee par les autres sons
            pistes[i] = a;
        }
        coupee = PlayerPrefs.GetInt("musique_coupee", 0) == 1;
        Station = PlayerPrefs.GetInt("radio_station", Station);   // la derniere station choisie a la radio
        if (coupee) Debug.LogWarning("[Musique] La musique est COUPEE (touche M). Appuie sur M pour la remettre.");
        Diagnostic();
    }

    // ------------------------------------------------------------------ Diagnostic (Console)
    // Dit dans la Console ou sont tes chansons et pourquoi elles sont (ou ne sont pas) jouees.
    void Diagnostic()
    {
        foreach (string nom in new[] { "musique_menu", "musique_route", "musique_poursuite" })
        {
            Object o = Resources.Load("Sons/" + nom);
            if (o == null) continue;
            if (o is AudioClip) Debug.Log("[Musique] OK : " + nom + " est un vrai son, il sera joue.");
            else Debug.LogWarning("[Musique] PROBLEME : " + nom + " est dans Resources/Sons mais Unity ne le reconnait PAS comme un son ("
                                  + o.GetType().Name + "). Convertis-le en .mp3 (Audacity) puis remets-le.");
        }
#if UNITY_EDITOR
        // Dans l'editeur : chercher tous les fichiers "musique_..." du projet et dire ce qui ne va pas
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("musique_"))
        {
            string chemin = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            string ext = System.IO.Path.GetExtension(chemin).ToLowerInvariant();
            System.Type type = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(chemin);
            bool son = type == typeof(AudioClip);
            bool bonDossier = chemin.Replace('\\', '/').Contains("/Resources/Sons/");
            string nomSansExt = System.IO.Path.GetFileNameWithoutExtension(chemin);
            bool bonNom = nomSansExt == "musique_menu" || nomSansExt == "musique_route" || nomSansExt == "musique_poursuite";
            if (son && bonDossier && bonNom) continue;   // tout va bien (deja dit plus haut)
            string pb = !son ? "ce n'est PAS un son pour Unity (extension \"" + (ext == "" ? "aucune" : ext) + "\") : convertis-le en .mp3"
                      : !bonDossier ? "il n'est pas dans Assets/Resources/Sons"
                      : "le nom doit etre exactement musique_menu, musique_route ou musique_poursuite";
            Debug.LogWarning("[Musique] " + chemin + " : " + pb);
        }
#endif
        // Un autre objet de la scene qui joue de la musique en boucle (il couvrirait la musique du jeu)
        foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a != null && a.gameObject != gameObject && a.playOnAwake && a.loop && a.clip != null && a.clip.length > 20f)
                Debug.LogWarning("[Musique] L'objet \"" + a.gameObject.name + "\" joue \"" + a.clip.name +
                                 "\" en boucle (Play On Awake) : enleve son Audio Source, sinon tu n'entends que lui.");
    }

    void Update()
    {
        OptionsJeu o = OptionsJeu.Actuel;

        // Touche M
        var kb = Keyboard.current;
        if (kb != null && kb.mKey.wasPressedThisFrame)
        {
            coupee = !coupee;
            PlayerPrefs.SetInt("musique_coupee", coupee ? 1 : 0);
            messageJusqua = Time.unscaledTime + 1.5f;
        }

        // Quelle ambiance ?
        Ambiance voulue = Ambiance.Menu;
        if (GestionMissions.EnJeu || GestionMissions.EnPartie)
        {
            voulue = Ambiance.Route;
            bool police = PoliceChasseur.PoursuitesEnCours > 0 || PoliceChasseur.Jauge > 0.25f;
            if (police) finPoursuite = Time.unscaledTime + 4f;
            if (o.musiquePoursuite && Time.unscaledTime < finPoursuite) voulue = Ambiance.Poursuite;
        }
        if (RadioRoute) voulue = Ambiance.Route;
        // la radio : la station qu'on ecoute (pendant le choix), sinon sur la route la station choisie
        AudioClip clipVoulu;
        if (Ecoute >= 0) clipVoulu = StationClip(Ecoute);
        else if (voulue == Ambiance.Route) clipVoulu = StationClip(Station);
        else clipVoulu = Clip(voulue);
        if (clipVoulu != null && clipVoulu != pistes[active].clip) Changer(voulue, clipVoulu);

        // Volumes (fondu)
        float cible = (o.avecMusique && !coupee && !Silence) ? o.volumeMusique : 0f;
        float vitesseFondu = Time.unscaledDeltaTime / 1.2f;
        for (int i = 0; i < 2; i++)
        {
            AudioSource a = pistes[i];
            float v = i == active ? cible : 0f;
            a.volume = Mathf.MoveTowards(a.volume, v, vitesseFondu);
            if (i != active && a.volume <= 0f && a.isPlaying) a.Stop();
        }
        if (cible > 0f && !pistes[active].isPlaying && pistes[active].clip != null) pistes[active].Play();
    }

    void Changer(Ambiance nouvelle, AudioClip clip)
    {
        Debug.Log("[Musique] " + actuelle + " -> " + nouvelle + " (" + clip.name + ")");
        if (actuelle != Ambiance.Aucune) { messageAmbiance = Time.unscaledTime + 2.5f; }
        actuelle = nouvelle;
        active = 1 - active;
        AudioSource a = pistes[active];
        a.clip = clip;
        a.volume = 0f;
        a.time = 0f;
        a.Play();
    }

    void OnGUI()
    {
        if (Time.unscaledTime < messageAmbiance && !GroupeDiscussion.Ouverte)
        {
            GUIStyle p = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.LowerLeft };
            AudioClip cl = pistes[active] != null ? pistes[active].clip : null;
            bool tien = cl != null && !cl.name.StartsWith("genere_");
            string t2 = "Musique : " + (cl != null ? cl.name.Replace("musique_", "").ToUpper() : "") + (tien ? "  (ta chanson)" : "  (musique du jeu)");
            p.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(15, Screen.height - 37, 500, 26), t2, p);
            p.normal.textColor = new Color(1f, 0.85f, 0.4f);
            GUI.Label(new Rect(14, Screen.height - 38, 500, 26), t2, p);
        }
        if (Time.unscaledTime > messageJusqua) return;
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        string t = coupee ? "Musique coupee (M)" : "Musique (M)";
        Rect r = new Rect(Screen.width / 2f - 200, 60, 400, 34);
        s.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s);
        s.normal.textColor = new Color(1f, 0.85f, 0.4f);
        GUI.Label(r, t, s);
    }

    // ------------------------------------------------------------------ Clips (fichier ou genere)

    static bool TonFichier(Ambiance a)
    {
        return cache.TryGetValue(a, out AudioClip c) && c != null && !c.name.StartsWith("genere_");
    }

    static AudioClip Clip(Ambiance a)
    {
        if (cache.TryGetValue(a, out AudioClip c) && c != null) return c;
        string nom = "musique_" + a.ToString().ToLowerInvariant();   // musique_menu, musique_route, musique_poursuite
        c = Resources.Load<AudioClip>("Sons/" + nom);
        if (c == null && a == Ambiance.Route) c = Resources.Load<AudioClip>("Sons/musique");   // ancien nom
        if (c != null) Debug.Log("Musique " + a + " : TON fichier " + c.name);
        else
        {
            Debug.Log("Musique " + a + " : musique du jeu (pas de fichier " + nom + " dans Assets/Resources/Sons)");
            if (a == Ambiance.Menu) c = MusiqueMenu();
            else if (a == Ambiance.Route) c = MusiqueRoute();
            else c = MusiquePoursuite();
        }
        cache[a] = c;
        return c;
    }

    // Gamme de re "hijaz" (couleur orientale) : la sib do | RE mib fa# sol la sib do re
    static readonly float[] H = { 220f, 233.08f, 261.63f, 293.66f, 311.13f, 369.99f, 392f, 440f, 466.16f, 523.25f, 587.33f };
    const int S = -1;   // "S" = la note d'avant continue (suite)

    // ------------------------------------------------------------------ MENU : oud calme

    static AudioClip MusiqueMenu()
    {
        float bpm = 84f, croche = 30f / bpm;
        int mesures = 8;
        float duree = croche * 8 * mesures;
        float[] d = new float[Mathf.RoundToInt(duree * FREQ)];
        System.Random r = new System.Random(11);

        Bourdon(d, duree, 146.83f, 0.05f, 220f, 0.025f, true);

        // Bendir doux : temps 1 et "et" du 3
        for (int m = 0; m < mesures; m++)
        {
            float debut = m * 8 * croche;
            Ajouter(d, debut, Doum(r, 50f, 0.5f));
            Ajouter(d, debut + 5 * croche, Doum(r, 55f, 0.3f));
            Ajouter(d, debut, Pince(r, 146.83f, 2.5f, 0.35f));   // basse de l'oud
        }

        int[] oud = {
            3,S,4,5,   6,S,5,4,   3,S,S,S,   2,3,4,S,
            5,6,7,S,   8,7,6,5,   6,S,5,4,   3,S,S,S,
            7,S,8,9,   10,S,9,8,  7,8,7,6,   5,S,S,S,
            6,5,4,5,   6,S,4,S,   3,2,1,2,   3,S,S,S };
        for (int k = 0; k < oud.Length; k++)
            if (oud[k] >= 0) Ajouter(d, k * croche, Pince(r, H[oud[k]], 1.4f, 0.45f));

        return Creer("musique_menu", d);
    }

    // ------------------------------------------------------------------ ROUTE : darbouka + gasba

    static AudioClip MusiqueRoute()
    {
        float bpm = 104f, croche = 30f / bpm;
        int mesures = 8;
        float duree = croche * 8 * mesures;
        float[] d = new float[Mathf.RoundToInt(duree * FREQ)];
        System.Random r = new System.Random(3);

        Bourdon(d, duree, 146.83f, 0.035f, 220f, 0.02f, false);

        // Darbouka (rythme maqsoum) + basse sur les "doum"
        string rythme = "D.TkT.DkD.TkTkTk";
        for (int k = 0; k < mesures * 8; k++)
        {
            char c = rythme[k % rythme.Length];
            float t = k * croche;
            if (c == 'D') { Ajouter(d, t, Doum(r, 60f, 0.9f)); Ajouter(d, t, Basse(73.42f, croche * 1.8f, 0.5f)); }
            else if (c == 'T') Ajouter(d, t, Tek(r, 0.55f));
            else if (c == 'k') Ajouter(d, t, Tek(r, 0.25f));
        }

        int[] gasba = {
            3,S,5,S,   6,7,6,5,   4,S,3,S,   S,S,S,S,
            7,S,7,8,   9,8,7,6,   5,6,5,4,   3,S,S,S,
            3,5,6,7,   8,S,7,S,   6,7,8,9,   10,S,S,S,
            9,8,7,6,   5,6,7,5,   4,S,3,S,   S,S,S,S };
        Melodie(d, gasba, croche, false, 0.32f);

        return Creer("musique_route", d);
    }

    // ------------------------------------------------------------------ POURSUITE : rapide, ghaita

    static AudioClip MusiquePoursuite()
    {
        float bpm = 140f, croche = 30f / bpm, dbl = croche / 2f;
        int mesures = 8;
        float duree = croche * 8 * mesures;
        float[] d = new float[Mathf.RoundToInt(duree * FREQ)];
        System.Random r = new System.Random(7);

        // Darbouka en doubles-croches
        string rythme = "D.kTD.TkD.kTDkTk";
        for (int k = 0; k < mesures * 16; k++)
        {
            char c = rythme[k % rythme.Length];
            float t = k * dbl;
            if (c == 'D') Ajouter(d, t, Doum(r, 65f, 0.9f));
            else if (c == 'T') Ajouter(d, t, Tek(r, 0.6f));
            else if (c == 'k') Ajouter(d, t, Tek(r, 0.3f));
        }
        // Qraqeb (castagnettes de metal) sur chaque contretemps
        for (int k = 0; k < mesures * 8; k++)
            Ajouter(d, k * croche + dbl, Qraqeb(r, k % 2 == 0 ? 0.35f : 0.22f));

        // Basse qui pousse (une croche sur deux), elle monte sur la fin
        float[] basses = { 73.42f, 73.42f, 73.42f, 77.78f, 98f, 98f, 110f, 116.54f };
        for (int k = 0; k < mesures * 8; k++)
            Ajouter(d, k * croche, Basse(basses[k / 8], croche * 0.8f, k % 2 == 0 ? 0.55f : 0.35f));

        int[] ghaita = {
            7,S,8,7,   6,7,8,9,   10,S,9,8,  7,S,S,S,
            7,8,9,10,  9,8,7,6,   5,6,7,8,   7,S,S,S,
            10,S,10,9, 10,S,10,9, 8,9,10,9,  8,7,6,S,
            5,6,7,8,   9,10,9,8,  7,6,5,4,   3,S,S,S };
        Melodie(d, ghaita, croche, true, 0.28f);

        return Creer("musique_poursuite", d);
    }

    // ------------------------------------------------------------------ Instruments

    // Joue une melodie : chaque note dure jusqu'a la suivante
    static void Melodie(float[] d, int[] notes, float pas, bool ghaita, float force)
    {
        for (int k = 0; k < notes.Length; k++)
        {
            if (notes[k] < 0) continue;
            int l = 1;
            while (k + l < notes.Length && notes[k + l] < 0) l++;
            float f = H[notes[k]] * (ghaita ? 1f : 2f);
            Ajouter(d, k * pas, Souffle(f, l * pas * 0.95f, force, ghaita));
        }
    }

    // Flute (gasba) ou hautbois (ghaita)
    static float[] Souffle(float f, float duree, float force, bool ghaita)
    {
        int n = Mathf.Max(1, (int)(duree * FREQ));
        float[] s = new float[n];
        System.Random r = new System.Random((int)f);
        double phase = 0;
        float lisse = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float vib = 1f + Mathf.Min(1f, t / 0.25f) * (ghaita ? 0.009f : 0.006f) * Mathf.Sin(2f * Mathf.PI * (ghaita ? 6.5f : 5f) * t);
            phase += f * vib / FREQ;
            float p = (float)(phase * 2 * System.Math.PI);
            float x;
            if (ghaita)
                x = Mathf.Sin(p) + 0.7f * Mathf.Sin(2 * p) + 0.5f * Mathf.Sin(3 * p) + 0.35f * Mathf.Sin(4 * p) + 0.25f * Mathf.Sin(5 * p);
            else
            {
                lisse = lisse * 0.9f + ((float)r.NextDouble() * 2f - 1f) * 0.1f;
                x = Mathf.Sin(p) + 0.15f * Mathf.Sin(2 * p) + lisse * 1.5f;   // un peu de souffle
            }
            float env = Mathf.Min(1f, t / (ghaita ? 0.02f : 0.05f)) * Mathf.Min(1f, (n - i) / (0.06f * FREQ));
            s[i] = x * env * force;
        }
        return s;
    }

    // Corde pincee (oud) : algorithme de Karplus-Strong
    static float[] Pince(System.Random r, float f, float duree, float force)
    {
        int n = (int)(duree * FREQ);
        float[] s = new float[n];
        int p = Mathf.Max(2, Mathf.RoundToInt(FREQ / f));
        float[] buf = new float[p];
        for (int i = 0; i < p; i++) buf[i] = (float)r.NextDouble() * 2f - 1f;
        int idx = 0;
        for (int i = 0; i < n; i++)
        {
            int suivant = (idx + 1) % p;
            float v = buf[idx];
            buf[idx] = 0.497f * (buf[idx] + buf[suivant]);
            idx = suivant;
            float fin = Mathf.Min(1f, (n - i) / (0.05f * FREQ));
            s[i] = v * force * fin;
        }
        return s;
    }

    static float[] Basse(float f, float duree, float force)
    {
        int n = (int)(duree * FREQ);
        float[] s = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float env = Mathf.Min(1f, t / 0.005f) * Mathf.Exp(-t * 3f) * Mathf.Min(1f, (n - i) / (0.02f * FREQ));
            s[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t)) * env * force;
        }
        return s;
    }

    // Bourdon (nombre entier de cycles sur la boucle = pas de clic)
    static void Bourdon(float[] d, float duree, float f1, float v1, float f2, float v2, bool respire)
    {
        f1 = Mathf.Round(f1 * duree) / duree;
        f2 = Mathf.Round(f2 * duree) / duree;
        float lfo = 2f / duree;   // 2 respirations par boucle
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / FREQ;
            float a = respire ? 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * lfo * t) : 1f;
            d[i] += a * (v1 * Scie(f1 * t) + v2 * Mathf.Sin(2f * Mathf.PI * f2 * t));
        }
    }

    static float[] Doum(System.Random r, float grave, float force)
    {
        int n = (int)(0.35f * FREQ);
        float[] s = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float f = grave + 50f * Mathf.Exp(-t * 25f);
            phase += f / FREQ;
            s[i] = (Mathf.Sin((float)(phase * 2 * System.Math.PI)) * Mathf.Exp(-t * 9f) * 0.9f
                 + ((float)r.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 120f) * 0.2f) * force;
        }
        return s;
    }

    static float[] Tek(System.Random r, float force)
    {
        int n = (int)(0.08f * FREQ);
        float[] s = new float[n];
        float prec = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float x = (float)r.NextDouble() * 2f - 1f;
            float aigu = x - prec;
            prec = x;
            s[i] = (aigu * 0.5f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.3f) * Mathf.Exp(-t * 60f) * force;
        }
        return s;
    }

    static float[] Qraqeb(System.Random r, float force)
    {
        int n = (int)(0.06f * FREQ);
        float[] s = new float[n];
        float prec = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float x = (float)r.NextDouble() * 2f - 1f;
            float aigu = x - prec;
            prec = x;
            float metal = Mathf.Sin(2f * Mathf.PI * 3100f * t) + Mathf.Sin(2f * Mathf.PI * 4700f * t) * 0.6f;
            s[i] = (aigu * 0.4f + metal * 0.25f) * Mathf.Exp(-t * 70f) * force;
        }
        return s;
    }

    // ------------------------------------------------------------------ Outils

    static float Scie(float cycles) { return 2f * (cycles - Mathf.Floor(cycles + 0.5f)); }

    // Ajoute un son a partir d'un moment (en secondes). Ce qui depasse revient au debut (boucle).
    static void Ajouter(float[] d, float debutSecondes, float[] son)
    {
        int debut = Mathf.RoundToInt(debutSecondes * FREQ);
        for (int i = 0; i < son.Length; i++)
            d[(debut + i) % d.Length] += son[i];
    }

    static AudioClip Creer(string nom, float[] d)
    {
        // Meme force pour les 3 musiques (moyenne), et les pics trop forts sont adoucis
        double somme = 0;
        foreach (float x in d) somme += x * x;
        float gain = 0.17f / Mathf.Max(0.0001f, (float)System.Math.Sqrt(somme / d.Length));
        for (int i = 0; i < d.Length; i++) d[i] = (float)System.Math.Tanh(d[i] * gain);
        AudioClip c = AudioClip.Create("genere_" + nom, d.Length, 1, FREQ, false);
        c.SetData(d, 0);
        return c;
    }
}
