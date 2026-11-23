using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Contrebande Tunisie - tous les sons du jeu
// - Moteur qui monte dans les tours avec la vitesse (avec des "vitesses" qui passent)
// - Vent / gravier selon la vitesse
// - Sirene de chaque voiture de police (son 3D : elle se rapproche et s'eloigne)
// - Bip d'alerte quand la police te colle (de plus en plus rapide)
// - La MUSIQUE est maintenant dans MusiqueJeu.cs (menu, route, poursuite) : touche M pour couper
// - Bruitages de l'introduction : pas, bidons, plaques, portiere, demarreur
// - Voix en derja de l'introduction (fichiers a enregistrer toi-meme)
//
// TES PROPRES SONS : cree le dossier  Assets/Resources/Sons/  et mets-y des fichiers
// (.wav, .mp3 ou .ogg) avec ces noms exacts. Ils remplacent les sons generes :
//   moteur, vent, sirene, pas, bidon, plaque, portiere, demarrage,
//   bip, bip_fort, alarme, voix_1, voix_2, voix_3, voix_4, voix_5, voix_6
// Rien a placer dans la scene : ce script se cree tout seul.
public class SonsJeu : MonoBehaviour
{
    public static SonsJeu Instance { get; private set; }
    public static bool MoteurAllume;

    const int FREQ = 22050;   // frequence d'echantillonnage des sons generes

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Enregistrer()
    {
        Instance = null;
        MoteurAllume = false;
        cache.Clear();
        SceneManager.sceneLoaded -= SceneChargee;
        SceneManager.sceneLoaded += SceneChargee;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AuLancement() { SceneChargee(SceneManager.GetActiveScene(), LoadSceneMode.Single); }

    static void SceneChargee(Scene s, LoadSceneMode m)
    {
        if (Object.FindAnyObjectByType<SonsJeu>() != null) return;
        MoteurAllume = false;
        new GameObject("Sons du jeu").AddComponent<SonsJeu>();
    }

    // ------------------------------------------------------------------ Etat

    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    VoitureController voiture;
    Rigidbody rbVoiture;
    AudioSource srcMoteur, srcVent, src2D;
    readonly Dictionary<Transform, AudioSource> sirenes = new Dictionary<Transform, AudioSource>();
    float prochainBip;
    float volumeMoteur;

    void Awake()
    {
        Instance = this;
        src2D = gameObject.AddComponent<AudioSource>();
        src2D.playOnAwake = false;
        src2D.spatialBlend = 0f;
    }

    void Start()
    {
        voiture = FindAnyObjectByType<VoitureController>();
        if (voiture != null)
        {
            rbVoiture = voiture.GetComponent<Rigidbody>();
            srcMoteur = Boucle(voiture.gameObject, Clip("moteur"), 0f, 0.6f);
            srcVent = Boucle(voiture.gameObject, Clip("vent"), 0f, 0f);
        }
    }

    AudioSource Boucle(GameObject go, AudioClip clip, float volume, float spatial)
    {
        AudioSource a = go.AddComponent<AudioSource>();
        a.clip = clip;
        a.loop = true;
        a.volume = volume;
        a.spatialBlend = spatial;
        a.playOnAwake = false;
        a.Play();
        return a;
    }

    void Update()
    {
        var kb = Keyboard.current;

        if (voiture == null || rbVoiture == null) return;

        // ---- Moteur
        float vmax = Mathf.Max(1f, voiture.vitesseMaxKmh);
        float frac = Mathf.Clamp01(voiture.VitesseKmh / vmax);
        int rapport = Mathf.Min(3, Mathf.FloorToInt(frac * 4f));
        float dansRapport = frac * 4f - rapport;
        float accel = 0f;
        if (voiture.enabled && kb != null && (kb.wKey.isPressed || kb.upArrowKey.isPressed)) accel = 1f;

        float pitch = 0.75f + dansRapport * 0.95f + rapport * 0.18f + accel * 0.08f;
        float cible = MoteurAllume ? 0.35f + 0.25f * accel + 0.15f * frac : 0f;
        volumeMoteur = Mathf.MoveTowards(volumeMoteur, cible, Time.deltaTime * 1.5f);
        srcMoteur.pitch = Mathf.Lerp(srcMoteur.pitch, pitch, Time.deltaTime * 8f);
        srcMoteur.volume = volumeMoteur;

        // ---- Vent et gravier
        srcVent.volume = Mathf.Lerp(srcVent.volume, frac * 0.35f, Time.deltaTime * 3f);
        srcVent.pitch = 0.8f + frac * 0.6f;

        // ---- Alerte quand la police te colle
        float jauge = PoliceChasseur.Jauge;
        if (jauge > 0.05f && !PoliceChasseur.Arrestation && Time.time > prochainBip)
        {
            Effet("alarme", 0.5f + jauge * 0.4f);
            prochainBip = Time.time + Mathf.Lerp(0.6f, 0.12f, jauge);
        }
    }

    // ------------------------------------------------------------------ Appels depuis les autres scripts

    // Bruitage 2D (ou 3D a une position)
    public static void Effet(string nom, float volume = 1f, Vector3? position = null)
    {
        if (Instance == null) return;
        AudioClip c = Clip(nom);
        if (c == null) return;
        if (position.HasValue) AudioSource.PlayClipAtPoint(c, position.Value, volume);
        else Instance.src2D.PlayOneShot(c, volume);
    }

    // Voix de l'introduction (seulement si tu as enregistre le fichier voix_N)
    public static void Voix(int numero)
    {
        if (Instance == null) return;
        AudioClip c = Resources.Load<AudioClip>("Sons/voix_" + numero);
        if (c != null) Instance.src2D.PlayOneShot(c, 1f);
    }

    // Sirene 3D accrochee a une voiture de police
    public static void Sirene(Transform police, bool allumee)
    {
        if (Instance == null || police == null) return;
        if (!Instance.sirenes.TryGetValue(police, out AudioSource a) || a == null)
        {
            if (!allumee) return;
            a = police.gameObject.AddComponent<AudioSource>();
            a.clip = Clip("sirene");
            a.loop = true;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 5f;
            a.maxDistance = 120f;
            a.dopplerLevel = 0.6f;
            a.volume = 0.55f;
            a.time = Random.Range(0f, a.clip.length * 0.9f);
            Instance.sirenes[police] = a;
        }
        if (allumee && !a.isPlaying) a.Play();
        if (!allumee && a.isPlaying) a.Stop();
    }

    // ------------------------------------------------------------------ Sons (fichier ou genere)

    static AudioClip Clip(string nom)
    {
        if (cache.TryGetValue(nom, out AudioClip c) && c != null) return c;
        c = Resources.Load<AudioClip>("Sons/" + nom);
        if (c == null) c = Generer(nom);
        cache[nom] = c;
        return c;
    }

    static AudioClip Generer(string nom)
    {
        switch (nom)
        {
            case "moteur": return Moteur();
            case "vent": return Vent();
            case "sirene": return SireneGeneree();
            case "musique": return Musique();
            case "pas": return Impact(nom, 0.12f, 140f, 0.9f, 0.03f);
            case "bidon": return Impact(nom, 0.35f, 110f, 0.5f, 0.12f);
            case "portiere": return Impact(nom, 0.4f, 70f, 0.6f, 0.15f);
            case "plaque": return Metal();
            case "demarrage": return Demarreur();
            case "bip": return Bip(nom, 880f, 0.18f);
            case "bip_fort": return Bip(nom, 1320f, 0.55f);
            case "alarme": return Bip(nom, 1050f, 0.07f);
            case "klaxon": return Klaxon();
            case "chevre": return Beee(nom, 520f, 0.9f);
            case "mouton": return Beee(nom, 330f, 0.8f);
            case "ane": return Hihan();
            case "photo": return Impact(nom, 0.12f, 1600f, 0.25f, 0.06f);   // declic d'appareil photo (story)
            case "like": return Bip(nom, 1760f, 0.09f);
            case "notif": return Bip(nom, 990f, 0.22f);
            default: return null;
        }
    }

    // Klaxon de pick-up : deux notes ensemble, son un peu "carre"
    static AudioClip Klaxon()
    {
        int n = Mathf.RoundToInt(0.45f * FREQ);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.45f - t) / 0.05f);
            float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 370f * t)) * 0.5f + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 466f * t)) * 0.5f;
            d[i] = a * env;
        }
        return Creer("klaxon", d);
    }

    // "Meeee" de chevre ou de mouton : note qui tremble
    static AudioClip Beee(string nom, float f, float duree)
    {
        int n = Mathf.RoundToInt(duree * FREQ);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float vib = 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 9f * t);
            phase += f * vib / FREQ;
            float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((duree - t) / 0.2f) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 9f * t)));
            float x = Mathf.Sin(2f * Mathf.PI * phase) + 0.5f * Mathf.Sin(4f * Mathf.PI * phase) + 0.3f * Mathf.Sin(6f * Mathf.PI * phase);
            d[i] = x * env;
        }
        return Creer(nom, d);
    }

    // "Hi-han" de l'ane : une note haute puis une note basse, deux fois
    static AudioClip Hihan()
    {
        int n = Mathf.RoundToInt(1.6f * FREQ);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float cycle = Mathf.Repeat(t, 0.8f);
            float f = cycle < 0.35f ? 900f : 280f;
            phase += f / FREQ;
            float env = Mathf.Clamp01(Mathf.Min(cycle, 0.8f - cycle) / 0.05f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * phase) + 0.4f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * phase))) * env;
        }
        return Creer("ane", d);
    }

    static AudioClip Creer(string nom, float[] d)
    {
        // Normaliser
        float max = 0.0001f;
        foreach (float x in d) max = Mathf.Max(max, Mathf.Abs(x));
        for (int i = 0; i < d.Length; i++) d[i] = d[i] / max * 0.9f;
        AudioClip c = AudioClip.Create(nom, d.Length, 1, FREQ, false);
        c.SetData(d, 0);
        return c;
    }

    // Moteur diesel : boucle de 1 s, 40 Hz (nombre entier de cycles = boucle sans clic)
    static AudioClip Moteur()
    {
        int n = FREQ;
        float[] d = new float[n];
        float f0 = 40f;
        System.Random r = new System.Random(1);
        float bruit = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float v = 0f;
            for (int k = 1; k <= 7; k++) v += Mathf.Sin(2f * Mathf.PI * k * f0 * t + k * 0.7f) / k;
            v *= 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (f0 / 2f) * t);   // battement des cylindres
            bruit = bruit * 0.9f + ((float)r.NextDouble() * 2f - 1f) * 0.1f;
            d[i] = v + bruit * 0.6f;
        }
        return Creer("moteur", d);
    }

    // Vent et gravier : bruit filtre, boucle de 2 s
    static AudioClip Vent()
    {
        int n = FREQ * 2;
        float[] d = new float[n];
        System.Random r = new System.Random(2);
        float a = 0f, b = 0f;
        for (int i = 0; i < n; i++)
        {
            float x = (float)r.NextDouble() * 2f - 1f;
            a = a * 0.97f + x * 0.03f;            // grave (vent)
            b = b * 0.6f + x * 0.4f;              // aigu (gravier)
            float gravier = (r.NextDouble() < 0.004) ? x : 0f;
            d[i] = a * 3f + (b - a) * 0.15f + gravier * 0.5f;
        }
        // Fondu aux bords pour une boucle propre
        int f = 2000;
        for (int i = 0; i < f; i++) { float g = (float)i / f; d[i] *= g; d[n - 1 - i] *= g; }
        return Creer("vent", d);
    }

    // Sirene "wail" : monte et descend en 3 s
    static AudioClip SireneGeneree()
    {
        int n = FREQ * 3;
        float[] d = new float[n];
        // Premier passage : phase totale, pour ajuster et boucler sans clic
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += (650f + 600f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t))) / FREQ;
        }
        double ajuste = System.Math.Round(phase) / phase;
        phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += (650f + 600f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t))) * ajuste / FREQ;
            float p = (float)(phase * 2.0 * System.Math.PI);
            d[i] = Mathf.Sin(p) + 0.35f * Mathf.Sin(3f * p) + 0.15f * Mathf.Sin(5f * p);
        }
        return Creer("sirene", d);
    }

    // Musique originale : darbouka (doum / tek) + bourdon et petite melodie facon mezoued
    static AudioClip Musique()
    {
        float bpm = 104f;
        float temps = 60f / bpm;                 // une noire
        int mesures = 4;
        float duree = temps * 4f * mesures;
        int n = Mathf.RoundToInt(duree * FREQ);
        float[] d = new float[n];
        System.Random r = new System.Random(3);

        // Rythme sur 8 croches par mesure : D = doum, T = tek, k = petit tek
        string rythme = "D.TkT.DkD.TkTkTk";   // 2 mesures, repete
        float croche = temps / 2f;
        for (int m = 0; m < mesures * 8; m++)
        {
            char c = rythme[m % rythme.Length];
            int debut = Mathf.RoundToInt(m * croche * FREQ);
            if (c == 'D') Ajouter(d, debut, Doum(r));
            else if (c == 'T') Ajouter(d, debut, Tek(r, 0.55f));
            else if (c == 'k') Ajouter(d, debut, Tek(r, 0.25f));
        }

        // Bourdon (nombre entier de cycles sur la boucle)
        float fBourdon = Mathf.Round(146.83f * duree) / duree;   // re
        float fQuinte = Mathf.Round(220f * duree) / duree;       // la
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            d[i] += 0.07f * Scie(fBourdon * t) + 0.04f * Scie(fQuinte * t);
        }

        // Melodie simple (gamme de re), une note par noire
        float[] notes = { 293.66f, 329.63f, 369.99f, 392f, 440f, 392f, 369.99f, 329.63f,
                          293.66f, 369.99f, 440f, 493.88f, 440f, 392f, 369.99f, 293.66f };
        int nbNotes = mesures * 4;
        for (int k = 0; k < nbNotes; k++)
        {
            float f = notes[k % notes.Length];
            int debut = Mathf.RoundToInt(k * temps * FREQ);
            int longueur = Mathf.RoundToInt(temps * 0.95f * FREQ);
            for (int i = 0; i < longueur && debut + i < n; i++)
            {
                float t = (float)i / FREQ;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Min(1f, (longueur - i) / (0.05f * FREQ));
                float vib = 1f + 0.006f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
                d[debut + i] += 0.09f * env * (Scie(f * vib * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.4f);
            }
        }
        return Creer("musique", d);
    }

    static float Scie(float cycles) { return 2f * (cycles - Mathf.Floor(cycles + 0.5f)); }

    static void Ajouter(float[] d, int debut, float[] son)
    {
        for (int i = 0; i < son.Length; i++)
            d[(debut + i) % d.Length] += son[i];
    }

    static float[] Doum(System.Random r)
    {
        int n = (int)(0.35f * FREQ);
        float[] s = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float f = 60f + 50f * Mathf.Exp(-t * 25f);
            phase += f / FREQ;
            s[i] = Mathf.Sin((float)(phase * 2 * System.Math.PI)) * Mathf.Exp(-t * 9f) * 0.9f
                 + ((float)r.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 120f) * 0.2f;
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
            float aigu = x - prec;   // filtre passe-haut
            prec = x;
            s[i] = (aigu * 0.5f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.3f) * Mathf.Exp(-t * 60f) * force;
        }
        return s;
    }

    // Choc sourd (pas, bidon, portiere)
    static AudioClip Impact(string nom, float duree, float freq, float corps, float bruitDuree)
    {
        int n = (int)(duree * FREQ);
        float[] d = new float[n];
        System.Random r = new System.Random(nom.GetHashCode());
        float lisse = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float x = (float)r.NextDouble() * 2f - 1f;
            lisse = lisse * 0.8f + x * 0.2f;
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 12f / duree) * corps
                 + lisse * Mathf.Exp(-t / Mathf.Max(0.005f, bruitDuree) * 3f);
        }
        return Creer(nom, d);
    }

    // Plaque en metal arrachee
    static AudioClip Metal()
    {
        int n = (int)(0.6f * FREQ);
        float[] d = new float[n];
        System.Random r = new System.Random(5);
        float[] f = { 620f, 1130f, 1745f, 2410f, 3180f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float v = 0f;
            for (int k = 0; k < f.Length; k++) v += Mathf.Sin(2f * Mathf.PI * f[k] * t) * Mathf.Exp(-t * (5f + k * 3f)) / (k + 1);
            float frottement = t < 0.25f ? ((float)r.NextDouble() * 2f - 1f) * 0.35f * (1f - t / 0.25f) : 0f;
            d[i] = v + frottement;
        }
        return Creer("plaque", d);
    }

    // Demarreur puis le moteur qui prend
    static AudioClip Demarreur()
    {
        int n = (int)(1.4f * FREQ);
        float[] d = new float[n];
        System.Random r = new System.Random(6);
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            if (t < 0.9f)
            {
                float f = 180f + 120f * t;
                phase += f / FREQ;
                float hache = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                d[i] = Mathf.Sin((float)(phase * 2 * System.Math.PI)) * hache * 0.5f
                     + ((float)r.NextDouble() * 2f - 1f) * 0.15f;
            }
            else
            {
                float tt = t - 0.9f;
                float v = 0f;
                for (int k = 1; k <= 5; k++) v += Mathf.Sin(2f * Mathf.PI * k * 55f * t) / k;
                d[i] = v * Mathf.Min(1f, tt * 8f) * (1f - tt / 0.5f) * 0.9f;
            }
        }
        return Creer("demarrage", d);
    }

    static AudioClip Bip(string nom, float freq, float duree)
    {
        int n = (int)(duree * FREQ);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREQ;
            float env = Mathf.Min(1f, t / 0.005f) * Mathf.Min(1f, (duree - t) / 0.02f);
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env;
        }
        return Creer(nom, d);
    }
}
