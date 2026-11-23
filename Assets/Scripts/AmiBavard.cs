using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - l'AMI BAVARD assis a cote de toi
// Il parle en derja pendant la course (sous-titres en bas a gauche) :
// - il reagit a ce qui arrive : barrage, police, chevre, ane, saut, panne...
// - il previent quand un BARRAGE approche (utile : il faut passer a moins de 30 km/h !)
// - il rale quand tu roules trop vite, il crie pendant les poursuites
// - et quand il ne se passe rien, il raconte sa vie (il a faim, il veut la radio...)
// Jamais deux fois la meme phrase de suite, et une petite pause entre deux phrases.
// Reglages : GenerateurRoutes -> Options Jeu -> Ami bavard (case, nom de l'ami).
// Ajoute par GestionMissions au lancement de la partie : rien a placer dans la scene.
public class AmiBavard : MonoBehaviour
{
    VoitureController voiture;
    Rigidbody rb;
    readonly List<float> barrages = new List<float>();   // z des barrages de la route choisie
    readonly HashSet<float> barragesAnnonces = new HashSet<float>();

    string phrase = "";
    float finPhrase;
    float prochainePhrase;        // pause entre deux phrases
    float dernierEvenement;       // pour bavarder quand il ne se passe rien
    float tempsTropVite;
    float prochainCriPoursuite;
    string derniere = "";
    Texture2D rond;

    // ------------------------------------------------------------------ Les phrases (modifiables ici)

    static readonly string[] lignesBavard =
    {
        "Rani jou3an... wa9ef fi 9ahwa, ya5i !",
        "Chghol el radio, n7eb nesma3 mezoued.",
        "9addech b9a l Sfax ? Rani ta3bet.",
        "Ena nkhaf mel 7akem, rodd belek...",
        "Ken nerba7 el flous, nechri karhba jdida.",
        "Ommi 9atli ma tet3ach m3ak... w ena jit.",
        "Chouf el njoum ! Lil mezyen lel harba.",
        "Ki nwasslou, ne3zmek 3la lablebi.",
    };
    static readonly string[] lignesVitesse = { "Ya weldi, chwaya bel vitesse !", "Bechwaya ! Bidouna bech ytay7ou !", "Rabbi y7afdhna... na9es !" };
    static readonly string[] lignesBarrage = { "Rodd belek, barrage 9odemna ! Na9es el vitesse !", "Chouf ! El 7akem ! Bechwaya, bechwaya...", "Barrage ! Ta7t 30, ma tensech !" };
    static readonly string[] lignesPoursuite = { "Jri ! Jri ! Jri !", "Rahom la7gouna !!", "Zid, zid, zid !", "Ya ommi, el police !" };

    static string[] Reaction(string type)
    {
        switch (type)
        {
            case "depart": return new[] { "Bismillah. Yalla, netwaklou 3ala allah.", "Allah m3ana. Yalla !" };
            case "barrage": return new[] { "Ouf... 3addina. Galbi wa9ef.", "Bravo, kima el ma ! Ma chafou chay." };
            case "controle": return new[] { "Ma tetkallemch barcha... 9ollou mechi l khaltek.", "Rabbi ostor... 5alli el papiers 7adhrin." };
            case "fuite": return new[] { "CHBIK ?!! JRI JRI JRI !", "Ya ommi ! Ya majnoun !!" };
            case "barrage_force": return new[] { "Chbik ?! Majnoun ?!", "3lech ma wa9aftech ?! Jri tawa !" };
            case "fouille": return new[] { "Chafou el bidouna ! Yalla, jri !", "Ya ste7i... 9otlek chri bache !" };
            case "rien_vu": return new[] { "Hhhh, 7sbouna fella7a !", "El cachette 5edmet !" };
            case "police_semee": return new[] { "Semnehom ! Ya m3allem !", "Wallah enti / enta Rambo !", "Kliw el ghobra hhhh" };
            case "poursuite": return new[] { "Sirene ! El police tab3etna !", "Ya ommi... jri !" };
            case "saut": return new[] { "Aaaaaah ! Tayarna !", "Galbi tla3 l fommi !" };
            case "chevre": return new[] { "El 3anza hiya el boss hhh", "Sabr ya m3allem, el 3anza tet7arrek." };
            case "animal": return new[] { "Meskina ! Chbik ?!", "El berger bech ye9tolna !" };
            case "ane": return new[] { "Hhhhhh el 7mar 3addana !", "Ma n9oulech l 7ad... 7mar 3addana." };
            case "reveil": return new[] { "3lech klaxont ?! Fay9to !", "Ya rabbi... el 7akem fa9 !" };
            case "panne": return new[] { "Ya 7asra... el moteur ! Wa9ef w a9ra P.", "Karhbet jeddek hedhi hhh. Wa9ef, a9ra P." };
            case "reparation": return new[] { "Rja3 ye5dem ! Yalla !", "El 7amdoulillah." };
            case "pasteques": return new[] { "El dellaa ! Hhhh el 3am bech yjri warana !", "Jibli we7da w zid !" };
            default: return null;
        }
    }

    // ------------------------------------------------------------------ Preparation

    public void Preparer(VoitureController v, List<float> zBarrages)
    {
        voiture = v;
        rb = v != null ? v.GetComponent<Rigidbody>() : null;
        barrages.Clear();
        barragesAnnonces.Clear();
        if (zBarrages != null) barrages.AddRange(zBarrages);
        phrase = "";
        dernierEvenement = Time.time;
        prochainePhrase = Time.time + 3f;
        JournalPartie.QuandNote -= Reagir;
        JournalPartie.QuandNote += Reagir;
    }

    void OnDestroy()
    {
        JournalPartie.QuandNote -= Reagir;
        if (rond != null) Destroy(rond);
    }

    // Appele par le journal a chaque moment de la partie
    void Reagir(string type)
    {
        if (!OptionsJeu.Actuel.avecAmi) return;
        string[] l = Reaction(type);
        if (l == null) return;
        dernierEvenement = Time.time;
        Dire(Choisir(l), true);
    }

    string Choisir(string[] l)
    {
        string p = l[Random.Range(0, l.Length)];
        if (p == derniere && l.Length > 1) p = l[(System.Array.IndexOf(l, p) + 1) % l.Length];
        return p;
    }

    void Dire(string texte, bool important)
    {
        if (!important && Time.time < prochainePhrase) return;
        if (important && Time.time < finPhrase - 2.5f) return;   // laisser lire la phrase en cours
        phrase = texte;
        derniere = texte;
        float duree = Mathf.Clamp(1.5f + texte.Length * 0.06f, 2.5f, 5f);
        finPhrase = Time.time + duree;
        prochainePhrase = finPhrase + Random.Range(2f, 4f);
    }

    // ------------------------------------------------------------------ Pendant la course

    void Update()
    {
        if (voiture == null || !GestionMissions.EnJeu || !OptionsJeu.Actuel.avecAmi) return;
        float kmh = rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;
        float z = voiture.transform.position.z;

        // Un barrage approche : il previent (une fois par barrage)
        foreach (float zb in barrages)
        {
            float d = zb - z;
            if (d > 40f && d < 160f && !barragesAnnonces.Contains(zb))
            {
                barragesAnnonces.Add(zb);
                dernierEvenement = Time.time;
                Dire(Choisir(lignesBarrage), true);
                return;
            }
        }

        // Poursuite
        if (PoliceChasseur.PoursuitesEnCours > 0 || PoliceChasseur.Jauge > 0.3f)
        {
            dernierEvenement = Time.time;
            if (Time.time > prochainCriPoursuite)
            {
                prochainCriPoursuite = Time.time + Random.Range(5f, 8f);
                Dire(Choisir(lignesPoursuite), true);
            }
            return;
        }

        // Trop vite
        float max = Mathf.Max(30f, voiture.vitesseMaxKmh);
        if (kmh > max * 0.88f) tempsTropVite += Time.deltaTime; else tempsTropVite = 0f;
        if (tempsTropVite > 4f)
        {
            tempsTropVite = -8f;   // pas tout le temps
            Dire(Choisir(lignesVitesse), false);
            return;
        }

        // Il ne se passe rien : il bavarde
        if (Time.time - dernierEvenement > 22f)
        {
            dernierEvenement = Time.time;
            Dire(Choisir(lignesBavard), false);
        }
    }

    void OnGUI()
    {
        if (!GestionMissions.EnJeu || CameraJeu.Pause || GroupeDiscussion.Ouverte || Time.time > finPhrase || phrase == "") return;
        if (!OptionsJeu.Actuel.avecAmi) return;
        if (rond == null) rond = Rond(48);

        string nom = string.IsNullOrEmpty(OptionsJeu.Actuel.nomAmi) ? "Hamma" : OptionsJeu.Actuel.nomAmi;
        float l = Mathf.Min(620f, Screen.width * 0.55f), h = 58f;
        Rect r = new Rect(16f, Screen.height - h - 44f, l, h);
        Color avant = GUI.color;
        float a = Mathf.Clamp01((finPhrase - Time.time) / 0.4f);
        GUI.color = new Color(0f, 0f, 0f, 0.6f * a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.75f, 0.25f, a);
        GUI.DrawTexture(new Rect(r.x + 8f, r.y + 7f, 44f, 44f), rond);
        GUIStyle i = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        i.normal.textColor = new Color(0.2f, 0.12f, 0.05f, a);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 8f, r.y + 7f, 44f, 44f), nom.Substring(0, 1).ToUpper(), i);
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true, wordWrap = true, alignment = TextAnchor.MiddleLeft };
        s.normal.textColor = new Color(1f, 1f, 1f, a);
        GUI.Label(new Rect(r.x + 62f, r.y, r.width - 70f, r.height),
                  "<color=#f2c040><b>" + nom + " :</b></color>  " + phrase, s);
        GUI.color = avant;
    }

    static Texture2D Rond(int n)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d)));
            }
        t.Apply();
        return t;
    }
}
