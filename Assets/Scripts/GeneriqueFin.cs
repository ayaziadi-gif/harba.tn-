using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - le GENERIQUE DE FIN, comme au cinema
// Joue apres la Story de la fin du jeu (niveau 3 reussi en entier), et depuis le menu (bouton GENERIQUE).
// - lumiere de coucher de soleil, bandes noires
// - les credits montent : titre, developpeuse, personnages, statistiques droles de ta partie, remerciements
// - les photos de ton aventure passent sur les cotes, comme des polaroids
// - maintenir ESPACE = plus vite, ECHAP = passer
// Les noms se changent dans : GenerateurRoutes -> Options Jeu -> Generique.
// Lance par GestionMissions : rien a placer dans la scene.
public class GeneriqueFin : MonoBehaviour
{
    public static bool EnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { EnCours = false; }

    public static GeneriqueFin Jouer(JournalPartie.Donnees d, System.Action fin)
    {
        GameObject go = new GameObject("Generique de fin");
        GeneriqueFin g = go.AddComponent<GeneriqueFin>();
        g.Preparer(d, fin);
        return g;
    }

    class Ligne { public string texte; public int taille; public bool gras; public Color couleur; public float espace; }

    readonly List<Ligne> lignes = new List<Ligne>();
    readonly List<Texture2D> photos = new List<Texture2D>();
    System.Action quandFini;
    float defilement;     // en pixels "virtuels" (ecran de 1080 de haut)
    float hauteurTotale;
    float apparition;
    bool fermeture;
    Light soleil;
    Color couleurSoleil;
    float intensiteSoleil;

    void Preparer(JournalPartie.Donnees d, System.Action fin)
    {
        quandFini = fin;
        EnCours = true;
        OptionsJeu o = OptionsJeu.Actuel;
        Color or = new Color(1f, 0.82f, 0.35f), blanc = Color.white, gris = new Color(1f, 1f, 1f, 0.75f);

        Ajouter("CONTREBANDE", 84, true, or, 0f);
        Ajouter("T U N I S I E", 30, false, blanc, 10f);
        Ajouter("Un jeu de", 26, false, gris, 120f);
        Ajouter(string.IsNullOrEmpty(o.auteurJeu) ? "Aya" : o.auteurJeu, 46, true, blanc, 6f);

        Ajouter("AVEC", 28, true, or, 110f);
        string ami = string.IsNullOrEmpty(o.nomAmi) ? "Hamma" : o.nomAmi;
        string[,] roles =
        {
            { "Le chauffeur / la chauffeuse", "Toi" },
            { "L'ami qui parle trop", ami },
            { "La chevre tetue", "Elle-meme" },
            { "L'ane qui double", "Un ane tres rapide" },
            { "Le policier qui dort", "Zzz..." },
            { "Les hommes du the", "Le kanoun de Ben Guerdane" },
            { "La Police et la Garde nationale", "Toujours au barrage" },
            { "Le pick-up", "58 bidons, 0 phares" },
        };
        for (int i = 0; i < roles.GetLength(0); i++)
        {
            Ajouter(roles[i, 0], 22, false, gris, i == 0 ? 20f : 18f);
            Ajouter(roles[i, 1], 30, true, blanc, 2f);
        }

        if (d != null)
        {
            Ajouter("TON AVENTURE EN CHIFFRES", 28, true, or, 110f);
            int chevres = 0, reveils = 0;
            bool ane = false;
            foreach (JournalPartie.Evenement e in d.evenements)
            {
                if (e.type == "animal" || e.type == "chevre") chevres++;
                if (e.type == "reveil") reveils++;
                if (e.type == "ane") ane = true;
                if (e.photo != null) photos.Add(e.photo);
            }
            Ajouter("Bidons livres : " + (d.reussie ? ApparenceVoiture.BIDONS_MAX.ToString() : "0... confisques"), 28, false, blanc, 20f);
            Ajouter("Argent gagne : " + d.gain + " DT", 28, false, blanc, 8f);
            Ajouter("Vitesse max : " + Mathf.RoundToInt(d.vitesseMaxKmh) + " km/h", 28, false, blanc, 8f);
            Ajouter("Barrages passes calmement : " + d.barragesPasses, 28, false, blanc, 8f);
            Ajouter("Polices semees : " + d.policesSemees, 28, false, blanc, 8f);
            Ajouter("Chevres (et moutons) derangees : " + chevres, 28, false, blanc, 8f);
            Ajouter("Depasse par un ane : " + (ane ? "oui... on n'en parle pas" : "non, bravo"), 28, false, blanc, 8f);
            Ajouter("Policiers reveilles : " + reveils, 28, false, blanc, 8f);
            Ajouter("Sauts : " + d.sauts, 28, false, blanc, 8f);
        }

        Ajouter("MUSIQUE", 28, true, or, 110f);
        if (o.creditsMusique != null && o.creditsMusique.Length > 0)
            foreach (string m in o.creditsMusique) if (!string.IsNullOrEmpty(m)) Ajouter(m, 26, false, blanc, 10f);
        Ajouter("Darbouka, gasba et oud : fabriques par le code du jeu", 24, false, gris, 10f);

        Ajouter("REMERCIEMENTS", 28, true, or, 110f);
        if (o.remerciements != null)
            foreach (string r in o.remerciements) if (!string.IsNullOrEmpty(r)) Ajouter(r, 26, false, blanc, 10f);

        Ajouter("Aucune chevre n'a ete blessee pendant ce jeu.", 22, false, gris, 120f);
        Ajouter("(enfin... presque)", 20, false, gris, 4f);
        Ajouter("Netwaklou 3ala allah.", 40, true, or, 140f);
        Ajouter("FIN", 72, true, blanc, 40f);

        hauteurTotale = 0f;
        foreach (Ligne l in lignes) hauteurTotale += l.espace + l.taille * 1.35f;

        // Coucher de soleil
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && soleil == null)
            {
                soleil = l;
                couleurSoleil = l.color;
                intensiteSoleil = l.intensity;
            }
        SonsJeu.Effet("notif", 0.5f);
    }

    void Ajouter(string texte, int taille, bool gras, Color couleur, float espace)
    {
        lignes.Add(new Ligne { texte = texte, taille = taille, gras = gras, couleur = couleur, espace = espace });
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (fermeture)
        {
            apparition -= dt * 1.5f;
            if (apparition <= 0f) Fermer();
            return;
        }
        apparition = Mathf.Min(1f, apparition + dt);
        var kb = Keyboard.current;
        float vitesse = 55f;
        if (kb != null && kb.spaceKey.isPressed) vitesse *= 5f;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && apparition > 0.5f) { fermeture = true; return; }
        defilement += vitesse * dt;
        if (defilement > hauteurTotale + 1080f * 0.55f + 120f) fermeture = true;

        // Soleil orange qui se couche
        if (soleil != null)
        {
            soleil.color = Color.Lerp(couleurSoleil, new Color(1f, 0.45f, 0.2f), apparition);
        }
    }

    void Fermer()
    {
        if (!EnCours) return;
        EnCours = false;
        System.Action f = quandFini;
        quandFini = null;
        Destroy(gameObject);
        f?.Invoke();
    }

    void OnDestroy()
    {
        EnCours = false;
        if (soleil != null) { soleil.color = couleurSoleil; soleil.intensity = intensiteSoleil; }
    }

    void OnGUI()
    {
        GUI.depth = -90;
        float W = Screen.width, H = Screen.height;
        float k = H / 1080f;
        Color avant = GUI.color;
        float a = Mathf.Clamp01(apparition);

        // Fond : coucher de soleil sombre
        GUI.color = new Color(0.10f, 0.04f, 0.06f, 0.72f * a);
        GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.45f, 0.15f, 0.18f * a);
        GUI.DrawTexture(new Rect(0, H * 0.55f, W, H * 0.45f), Texture2D.whiteTexture);

        // Photos de l'aventure, a gauche et a droite
        if (photos.Count > 0)
        {
            float lp = Mathf.Min(W * 0.2f, 360f * k);
            float pas = 420f * k;
            for (int i = 0; i < photos.Count; i++)
            {
                float y = H + i * pas - defilement * k * 0.8f;
                if (y < -pas || y > H) continue;
                Texture2D ph = photos[i];
                float hp = lp * ph.height / ph.width;
                bool gauche = i % 2 == 0;
                Rect cadre = new Rect(gauche ? W * 0.05f : W * 0.95f - lp - 20f * k, y, lp + 20f * k, hp + 50f * k);
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(gauche ? -5f : 5f, cadre.center);
                GUI.color = new Color(0.98f, 0.97f, 0.94f, a);
                GUI.DrawTexture(cadre, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(cadre.x + 10f * k, cadre.y + 10f * k, lp, hp), ph, ScaleMode.ScaleAndCrop);
                GUI.matrix = m;
            }
        }

        // Les credits qui montent
        float yl = H - defilement * k;
        GUI.color = Color.white;
        foreach (Ligne l in lignes)
        {
            yl += l.espace * k;
            float h = l.taille * 1.35f * k;
            if (yl > -h && yl < H)
            {
                GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, Mathf.RoundToInt(l.taille * k)), fontStyle = l.gras ? FontStyle.Bold : FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
                // fondu en haut et en bas de l'ecran
                float bord = Mathf.Clamp01(Mathf.Min(yl / (H * 0.15f), (H - yl) / (H * 0.15f)));
                s.normal.textColor = new Color(0f, 0f, 0f, 0.7f * a * bord);
                GUI.Label(new Rect(W * 0.25f + 2f, yl + 2f, W * 0.5f, h), l.texte, s);
                s.normal.textColor = new Color(l.couleur.r, l.couleur.g, l.couleur.b, l.couleur.a * a * bord);
                GUI.Label(new Rect(W * 0.25f, yl, W * 0.5f, h), l.texte, s);
            }
            yl += h;
        }

        // Bandes noires
        GUI.color = new Color(0f, 0f, 0f, a);
        GUI.DrawTexture(new Rect(0, 0, W, H * 0.08f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, H * 0.92f, W, H * 0.08f), Texture2D.whiteTexture);
        GUIStyle aide = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight };
        aide.normal.textColor = new Color(1f, 1f, 1f, 0.6f * a);
        GUI.color = Color.white;
        GUI.Label(new Rect(0, H * 0.92f, W - 16f, H * 0.08f), "Maintenir ESPACE : plus vite    ECHAP : passer", aide);
        GUI.color = avant;
    }
}
