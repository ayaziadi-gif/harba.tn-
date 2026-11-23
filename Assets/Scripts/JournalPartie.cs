using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// Contrebande Tunisie - le JOURNAL de la partie (pour la discussion de groupe de la fin)
// - Note tout ce qui arrive pendant la partie : depart, barrages, police semee, chevre, ane, saut, panne...
// - Prend de VRAIES PHOTOS du jeu a ces moments-la (capture de l'ecran), avec un petit flash blanc.
// - Compte les resultats : vitesse max, distance, barrages, polices semees, sauts, animaux, pannes.
// - A la fin, sauvegarde la Story sur le disque (photos .jpg + texte .json) :
//   on peut la REVOIR depuis le menu, meme apres avoir ferme le jeu.
// Les autres scripts appellent seulement : JournalPartie.Noter("type", "TITRE", "texte");
// Rien a placer dans la scene : il se cree tout seul.
public class JournalPartie : MonoBehaviour
{
    // ------------------------------------------------------------------ Les donnees (sauvegardees en JSON)

    [System.Serializable]
    public class Evenement
    {
        public string type;          // depart, barrage, barrage_force, fouille, police_semee, saut, chevre, animal, ane...
        public string titre;         // gros texte de la story
        public string texte;         // petite phrase
        public float temps;          // secondes depuis le depart
        public int importance;       // pour choisir les meilleurs moments
        public string fichierPhoto;  // nom du fichier .jpg (vide = pas de photo)
        [System.NonSerialized] public Texture2D photo;
    }

    [System.Serializable]
    public class Donnees
    {
        public string route = "";
        public int niveau = 1;
        public string date = "";
        public bool terminee;        // la partie est finie (livree ou ratee)
        public bool reussie;
        public bool finDuJeu;        // niveau 3 reussi en entier : la fin de l'aventure
        public string raison = "";
        public float duree;
        public float vitesseMaxKmh;
        public float distanceKm;
        public int gain, amende;
        public int barragesPasses, barragesForces, policesSemees, poursuites, sauts, animaux, pannes;
        public int graine;           // pour que les reactions des amis soient les memes quand on revoit la story
        public List<Evenement> evenements = new List<Evenement>();

        public Evenement Dernier(string type)
        {
            for (int i = evenements.Count - 1; i >= 0; i--) if (evenements[i].type == type) return evenements[i];
            return null;
        }
    }

    public static Donnees Actuelle { get; private set; }
    public static System.Action<string> QuandNote;   // l'ami bavard ecoute ici (type du moment)
    public static bool PhotoEnCours { get { return capturesEnAttente > 0; } }

    const int PHOTOS_MAX = 14;           // photos gardees pendant une partie (la photo de fin est toujours prise)
    const int LARGEUR_PHOTO = 720;       // taille des photos gardees (assez net, peu de memoire)
    const float ECART_MEME_TYPE = 8f;    // pas 2 photos du meme type a moins de 8 secondes

    static JournalPartie instance;
    static int capturesEnAttente;
    static float debut;
    static readonly Dictionary<string, float> dernierePhotoType = new Dictionary<string, float>();

    VoitureController voiture;
    Rigidbody rb;
    Vector3 dernierePosition;
    bool positionConnue;
    float flash;                 // flash blanc quand une photo est prise
    float finIconePhoto;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser()
    {
        Actuelle = null;
        QuandNote = null;
        instance = null;
        capturesEnAttente = 0;
        dernierePhotoType.Clear();
    }

    static JournalPartie Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("Journal de la partie");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<JournalPartie>();
            }
            return instance;
        }
    }

    // ------------------------------------------------------------------ Appels depuis les autres scripts

    // Au lancement d'une partie (GestionMissions)
    public static void Commencer(string route, int niveau)
    {
        LibererPhotos(Actuelle);
        Actuelle = new Donnees
        {
            route = route,
            niveau = niveau,
            date = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            graine = Random.Range(1, 999999),
        };
        debut = Time.time;
        capturesEnAttente = 0;
        dernierePhotoType.Clear();
        JournalPartie j = Instance;
        j.voiture = null;
        j.positionConnue = false;
    }

    // Note un moment de la partie. photo = prendre une capture de l'ecran (apres "delai" secondes)
    public static void Noter(string type, string titre, string texte, bool photo = true, float delai = 0f)
    {
        Donnees d = Actuelle;
        if (d == null || d.terminee) return;
        if (d.evenements.Count >= 60) return;
        try { QuandNote?.Invoke(type); } catch (System.Exception ex) { Debug.LogException(ex); }

        Evenement e = new Evenement
        {
            type = type,
            titre = titre,
            texte = texte,
            temps = Time.time - debut,
            importance = Importance(type),
        };
        d.evenements.Add(e);

        switch (type)
        {
            case "barrage": d.barragesPasses++; break;
            case "barrage_force": case "fouille": d.barragesForces++; break;
            case "police_semee": d.policesSemees++; break;
            case "poursuite": d.poursuites++; break;
            case "saut": d.sauts++; break;
            case "animal": d.animaux++; break;
            case "panne": d.pannes++; break;
        }

        if (!photo) return;
        bool fin = type == "livraison" || type == "arrestation" || type == "accident";
        if (!fin)
        {
            if (dernierePhotoType.TryGetValue(type, out float t) && Time.time - t < ECART_MEME_TYPE) return;
            if (NombrePhotos(d) >= PHOTOS_MAX) return;
        }
        dernierePhotoType[type] = Time.time;
        Instance.StartCoroutine(Instance.Capturer(e, delai));
    }

    // Fin de la partie (GestionMissions) : les resultats, puis sauvegarde sur le disque
    public static void Terminer(bool reussie, string raison, int gain, int amende, bool finDuJeu)
    {
        Donnees d = Actuelle;
        if (d == null || d.terminee) return;
        d.terminee = true;
        d.reussie = reussie;
        d.raison = raison;
        d.gain = gain;
        d.amende = amende;
        d.finDuJeu = finDuJeu;
        d.duree = Time.time - debut;
        Instance.StartCoroutine(Instance.SauvegarderQuandPret(d));
    }

    static int Importance(string type)
    {
        switch (type)
        {
            case "livraison": case "arrestation": case "accident": return 10;
            case "ane": case "animal": case "police_semee": return 8;
            case "reveil": case "barrage_force": case "fouille": case "rien_vu": return 7;
            case "saut": case "panne": case "poursuite": return 6;
            case "barrage": case "pasteques": return 5;
            case "depart": return 9;   // toujours la photo de couverture
            case "annonce": return 9;
            case "controle": return 8;
            case "fuite": return 9;  // la story du debut ("cc les babies...")
            default: return 3;
        }
    }

    static int NombrePhotos(Donnees d)
    {
        int n = 0;
        foreach (Evenement e in d.evenements) if (e.photo != null) n++;
        return n + capturesEnAttente;
    }

    // ------------------------------------------------------------------ Les photos

    IEnumerator Capturer(Evenement e, float delai)
    {
        capturesEnAttente++;
        if (delai > 0f) yield return new WaitForSecondsRealtime(delai);
        yield return new WaitForEndOfFrame();
        Texture2D plein = null;
        try
        {
            plein = ScreenCapture.CaptureScreenshotAsTexture();
            if (plein != null)
            {
                e.photo = Reduire(plein, LARGEUR_PHOTO);
                flash = 1f;
                finIconePhoto = Time.unscaledTime + 1.2f;
                SonsJeu.Effet("photo", 0.6f);
            }
        }
        catch (System.Exception ex) { Debug.LogWarning("Photo de la story impossible : " + ex.Message); }
        if (plein != null) Destroy(plein);
        capturesEnAttente = Mathf.Max(0, capturesEnAttente - 1);
    }

    // Copie plus petite de la capture (lisible, pour l'ecran et pour le .jpg)
    static Texture2D Reduire(Texture2D source, int largeur)
    {
        int l = Mathf.Min(largeur, source.width);
        int h = Mathf.Max(1, Mathf.RoundToInt(l * (float)source.height / source.width));
        RenderTexture rt = RenderTexture.GetTemporary(l, h, 0);
        RenderTexture avant = RenderTexture.active;
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;
        Texture2D t = new Texture2D(l, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, l, h), 0, 0);
        t.Apply();
        RenderTexture.active = avant;
        RenderTexture.ReleaseTemporary(rt);
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    static void LibererPhotos(Donnees d)
    {
        if (d == null) return;
        foreach (Evenement e in d.evenements)
            if (e.photo != null) { Destroy(e.photo); e.photo = null; }
    }

    // ------------------------------------------------------------------ Sauvegarde / chargement

    // "derniere" = la story de la derniere partie.  "fin" = la story de la fin du jeu (niveau 3 reussi)
    static string Dossier(bool fin)
    {
        return Path.Combine(Application.persistentDataPath, "StoryHarba", fin ? "fin" : "derniere");
    }

    IEnumerator SauvegarderQuandPret(Donnees d)
    {
        float limite = Time.unscaledTime + 5f;
        while (capturesEnAttente > 0 && Time.unscaledTime < limite) yield return null;
        Ecrire(d, false);
        if (d.finDuJeu) Ecrire(d, true);
    }

    static void Ecrire(Donnees d, bool fin)
    {
        try
        {
            string dossier = Dossier(fin);
            if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
            Directory.CreateDirectory(dossier);
            int n = 0;
            foreach (Evenement e in d.evenements)
            {
                e.fichierPhoto = "";
                if (e.photo == null) continue;
                e.fichierPhoto = "photo_" + (n++) + ".jpg";
                File.WriteAllBytes(Path.Combine(dossier, e.fichierPhoto), ImageConversion.EncodeToJPG(e.photo, 85));
            }
            File.WriteAllText(Path.Combine(dossier, "story.json"), JsonUtility.ToJson(d, true));
            Debug.Log("Discussion de la partie sauvegardee : " + dossier);
        }
        catch (System.Exception ex) { Debug.LogWarning("Sauvegarde de la story impossible : " + ex.Message); }
    }

    public static bool Existe(bool fin)
    {
        try { return File.Exists(Path.Combine(Dossier(fin), "story.json")); }
        catch { return false; }
    }

    static Donnees chargee;   // la story chargee pour la revoir depuis le menu

    public static Donnees Charger(bool fin)
    {
        try
        {
            string dossier = Dossier(fin);
            string chemin = Path.Combine(dossier, "story.json");
            if (!File.Exists(chemin)) return null;
            if (chargee != null && chargee != Actuelle) LibererPhotos(chargee);
            Donnees d = JsonUtility.FromJson<Donnees>(File.ReadAllText(chemin));
            if (d == null) return null;
            foreach (Evenement e in d.evenements)
            {
                if (string.IsNullOrEmpty(e.fichierPhoto)) continue;
                string f = Path.Combine(dossier, e.fichierPhoto);
                if (!File.Exists(f)) continue;
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (ImageConversion.LoadImage(t, File.ReadAllBytes(f))) { t.wrapMode = TextureWrapMode.Clamp; e.photo = t; }
                else Destroy(t);
            }
            chargee = d;
            return d;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Lecture de la story impossible : " + ex.Message);
            return null;
        }
    }

    // ------------------------------------------------------------------ Pendant la partie : vitesse max et distance

    void Update()
    {
        Donnees d = Actuelle;
        if (d == null || d.terminee || !GestionMissions.EnJeu) { positionConnue = false; return; }
        if (voiture == null)
        {
            voiture = FindAnyObjectByType<VoitureController>();
            rb = voiture != null ? voiture.GetComponent<Rigidbody>() : null;
            positionConnue = false;
            if (voiture == null) return;
        }
        if (rb != null) d.vitesseMaxKmh = Mathf.Max(d.vitesseMaxKmh, rb.linearVelocity.magnitude * 3.6f);
        Vector3 p = voiture.transform.position;
        if (positionConnue)
        {
            float pas = Vector3.Distance(p, dernierePosition);
            if (pas < 20f) d.distanceKm += pas / 1000f;   // pas de saut fou (voiture replacee)
        }
        dernierePosition = p;
        positionConnue = true;
    }

    // Flash blanc + petite icone "PHOTO" quand une photo est prise
    void OnGUI()
    {
        if (GroupeDiscussion.Ouverte) return;
        GUI.depth = -20;
        if (flash > 0f)
        {
            Color avant = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, flash * 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = avant;
            if (Event.current.type == EventType.Repaint) flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 4f);
        }
        if (Time.unscaledTime < finIconePhoto)
        {
            GUIStyle s = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            s.normal.textColor = Color.white;
            GUI.Box(new Rect(Screen.width - 210, Screen.height - 60, 190, 38), "[o]  Photo pour le groupe", s);
        }
    }
}
