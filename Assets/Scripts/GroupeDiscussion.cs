using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - la DISCUSSION DE GROUPE des contrebandiers (sur le telephone de Zgaw)
// AU DEBUT (avant l'intro) : une discussion COURTE (6 messages) avec les infos de la nuit :
//   la mission, les barrages (avec leurs vrais noms), la vitesse de la police.
//   Chaque message en tunisien a sa TRADUCTION en francais dessous (comme des sous-titres).
//   Zgaw ecrit : "cc les babies, tw inchallah bech netwaklou 3ala allah".
// A LA FIN : Zgaw raconte sa nuit avec les VRAIES PHOTOS du jeu (barrage, fuite, chevre, ane...),
//   les autres repondent, et le chef fait le bilan (argent, vitesse max, barrages, polices semees).
// Les messages arrivent un par un ("... est en train d'ecrire"), avec des coeurs sous les messages.
// Touches : ESPACE = plus vite, clic = message suivant, ECHAP = fermer.
// Les noms des membres : GenerateurRoutes -> Options Jeu -> Discussion de groupe.
// Ouverte par GestionMissions : rien a placer dans la scene.
public class GroupeDiscussion : MonoBehaviour
{
    public static bool Ouverte { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Ouverte = false; }

    // Ce qu'il faut savoir pour la discussion du debut (donne par GestionMissions)
    public class InfosDepart
    {
        public string route = "la route";
        public string description = "";
        public int niveau = 1;
        public int policeKmh = 54;
        public List<string> barrages = new List<string>();
        public string depart = "Ben Guerdane", arrivee = "Sfax";
        public bool policierQuiDort = true;
        public bool fouille = true;
    }

    const int MOI = -1, INFO = -2;

    class Message
    {
        public int auteur;            // index du membre, MOI ou INFO
        public string texte = "";
        public string fr = "";        // la traduction en francais (ecrite sous le message)
        public Texture2D photo;
        public int coeurs;
        public float hauteur;         // calculee au dessin
    }

    readonly List<Message> messages = new List<Message>();
    int visibles;                  // nombre de messages deja affiches
    float minuteur;                // temps avant le prochain message
    bool ecrit;                    // "... est en train d'ecrire" affiche
    bool fini, fermeture, debut;
    float ouverture, tempsFini;
    float defilement, defilementVise;
    System.Action quandFermee;
    string[] membres;
    string moi = "Zgaw";
    string titre = "HARBA  Ben Guerdane - Sfax";
    Texture2D texCercle, texCoeur, texArrondi;
    GUIStyle styleArrondi;
    System.Random hasard;

    // ------------------------------------------------------------------ Ouvrir

    public static GroupeDiscussion OuvrirDebut(InfosDepart infos, JournalPartie.Evenement photoCour, System.Action fin)
    {
        GroupeDiscussion g = Creer(fin, Random.Range(1, 99999));
        g.debut = true;
        g.RemplirDebut(infos ?? new InfosDepart(), photoCour);
        return g;
    }

    public static GroupeDiscussion OuvrirFin(JournalPartie.Donnees d, System.Action fin)
    {
        if (d == null) { fin?.Invoke(); return null; }
        GroupeDiscussion g = Creer(fin, d.graine);
        g.RemplirFin(d);
        return g;
    }

    static GroupeDiscussion Creer(System.Action fin, int graine)
    {
        GameObject go = new GameObject("Discussion de groupe");
        GroupeDiscussion g = go.AddComponent<GroupeDiscussion>();
        g.quandFermee = fin;
        g.hasard = new System.Random(graine);
        g.Initialiser();
        return g;
    }

    void Initialiser()
    {
        Ouverte = true;
        OptionsJeu o = OptionsJeu.Actuel;
        moi = Heros.NomHistoire;   // le personnage choisi (Zgaw = le nom des Options Jeu)
        membres = (o.membresGroupe != null && o.membresGroupe.Length >= 3) ? o.membresGroupe
                : new[] { "El Chef", "Lassa3 (3assas)", "Hamma", "Nouri", "Sami Mareth" };
        texCercle = Forme(64, (x, y) => x * x + y * y <= 1f);
        texCoeur = Forme(64, (x, y) =>
        {
            float a = x * 1.25f, b = y * 1.3f + 0.15f;
            float q = a * a + b * b - 1f;
            return q * q * q - a * a * b * b * b <= 0f;
        });
        texArrondi = Arrondi(32, 14);
        styleArrondi = new GUIStyle { border = new RectOffset(14, 14, 14, 14) };
        styleArrondi.normal.background = texArrondi;
        minuteur = 0.8f;
        SonsJeu.Effet("notif", 0.8f);
    }

    // Les roles : 0 = le chef, 1 = le guetteur, 2 = l'ami (Hamma), 3+ = les autres
    int Chef => 0;
    int Guetteur => 1;
    int Ami => 2;
    int Autre => membres.Length > 3 ? 3 + hasard.Next(0, membres.Length - 3) : Ami;

    void Ajouter(int auteur, string texte, Texture2D photo = null, int coeurs = -1, string fr = null)
    {
        messages.Add(new Message { auteur = auteur, texte = texte, fr = fr ?? "", photo = photo, coeurs = coeurs >= 0 ? coeurs : (hasard.Next(0, 3) == 0 ? hasard.Next(1, 5) : 0) });
    }

    // Le texte affiche dans la bulle : le message, puis la traduction en francais (en italique, plus clair)
    static string Affiche(Message m)
    {
        string t = (m.texte ?? "").Replace("<", "\u2039").Replace(">", "\u203a");
        if (string.IsNullOrEmpty(m.fr)) return t;
        string couleur = m.auteur == MOI ? "#e3edff" : "#ffd98a";
        return t + "\n<i><color=" + couleur + ">" + m.fr + "</color></i>";
    }

    // ------------------------------------------------------------------ La discussion du debut : les nouvelles infos

    void RemplirDebut(InfosDepart i, JournalPartie.Evenement photoCour)
    {
        // COURT : 6 messages, une seule idee par message, avec la traduction en francais
        Ajouter(INFO, "Aujourd'hui, 03:12");
        Ajouter(Chef, "Ellila 58 bidoun l " + i.arrivee + ". " + moi + " ychedd el karhba.",
                fr: "Cette nuit : 58 bidons pour " + i.arrivee + ". C'est " + moi + " qui conduit.");
        if (i.barrages.Count > 0)
            Ajouter(Guetteur, "Barrage fi " + string.Join(" w ", i.barrages) + ". Passi ta7t 30 !",
                    fr: "Barrage a " + string.Join(" et ", i.barrages) + ". Passe sous 30 km/h !");
        Ajouter(Guetteur, "El police tjri " + i.policeKmh + " max. Ken jrat warak, zid !",
                fr: "La police roule a " + i.policeKmh + " km/h max. Si elle te suit, accelere !");
        string texte = OptionsJeu.Actuel.texteStoryDebut;
        if (string.IsNullOrEmpty(texte)) texte = "cc les babies, tw inchallah bech netwaklou 3ala allah";
        if (photoCour != null && photoCour.photo != null) Ajouter(MOI, "", photoCour.photo, 2);
        // (la traduction ne s'affiche que pour le message d'origine : si tu changes le texte, ecris ta traduction ici)
        string trad = texte == "cc les babies, tw inchallah bech netwaklou 3ala allah" ? "Salut tout le monde, on y va, a la grace de Dieu." : null;
        Ajouter(MOI, texte, null, 4, trad);
        Ajouter(Chef, "Rabbi m3ak. Na7i leblaka w tafi edhaw.", null, 3,
                "Que Dieu te protege. Enleve les plaques et eteins les phares.");
    }

    // ------------------------------------------------------------------ La discussion de la fin : la nuit racontee avec les photos

    void RemplirFin(JournalPartie.Donnees d)
    {
        Ajouter(INFO, "Aujourd'hui, " + System.DateTime.Now.ToString("HH:mm"));
        // les meilleurs moments (au plus 6), dans l'ordre
        List<JournalPartie.Evenement> choisis = new List<JournalPartie.Evenement>();
        foreach (JournalPartie.Evenement e in d.evenements)
            if (e.type != "annonce" && e.importance < 10 && (e.photo != null || e.importance >= 7)) choisis.Add(e);
        while (choisis.Count > 6)
        {
            int pire = 0;
            for (int k = 1; k < choisis.Count; k++) if (choisis[k].importance < choisis[pire].importance) pire = k;
            choisis.RemoveAt(pire);
        }
        foreach (JournalPartie.Evenement e in choisis)
        {
            if (e.photo != null) Ajouter(MOI, "", e.photo, hasard.Next(1, 6));
            Ajouter(MOI, Phrase(e));
            string[] r = Reponses(e.type);
            if (r != null) Ajouter(Repondant(e.type), r[hasard.Next(0, r.Length)]);
        }

        JournalPartie.Evenement finale = d.Dernier(d.reussie ? "livraison" : (d.raison.Contains("retourn") ? "accident" : "arrestation"));
        if (finale != null && finale.photo != null) Ajouter(MOI, "", finale.photo, 6);
        if (d.reussie)
        {
            Ajouter(MOI, "Wselt l Sfax. 8asra w t3adet !!", null, 7);
            Ajouter(Chef, "Mabrouk ya m3allem ! " + d.gain + " DT 7adhrin ki tji.", null, 4);
            Ajouter(Ami, "Ena rani mazelt nertre3ed hhhh. Yalla lablebi !");
            Ajouter(Guetteur, "Legende du sud. El akhbar ta3i 5edmet hhh");
        }
        else if (d.raison.Contains("retourn"))
        {
            Ajouter(MOI, "Tgalbet el karhba... el bidouna fel ard.", null, 1);
            Ajouter(Chef, "Labes 3lik ? El flous ma3lich, el mouhem enti / enta labes.");
            Ajouter(Ami, "Ena 9otlek chwaya bel vitesse !!");
        }
        else
        {
            Ajouter(MOI, "Chedduni... el sel3a mchet.", null, 1);
            Ajouter(Chef, "Ya7chilek. " + (d.amende > 0 ? "Amende " + d.amende + " DT. " : "") + "El marra jeya, sma3 kleem Lassa3.");
            Ajouter(Guetteur, "Ana 9otlek ! El police ellila mestanfra.");
        }
        Ajouter(Chef, "BILAN DE LA NUIT\n" +
            "Argent : " + (d.reussie ? "+" + d.gain : (d.amende > 0 ? "-" + d.amende : "0")) + " DT\n" +
            "Temps : " + Temps(d.duree) + "   Vitesse max : " + Mathf.RoundToInt(d.vitesseMaxKmh) + " km/h\n" +
            "Barrages passes calmement : " + d.barragesPasses + "   Forces : " + d.barragesForces + "\n" +
            "Polices semees : " + d.policesSemees + "   Sauts : " + d.sauts + "   Animaux : " + d.animaux, null, 5);
        if (d.finDuJeu) Ajouter(Chef, "Hedhi kenet e5er livraison. Mabrouk, enti / enta wa7ed men 3ayla. FIN.", null, 9);
    }

    string Phrase(JournalPartie.Evenement e)
    {
        switch (e.type)
        {
            case "depart": return "Bdina. Bismillah.";
            case "barrage": return "3addit el barrage, ma chafou chay.";
            case "barrage_force": return "Forcit el barrage !! Rahom warai !";
            case "fouille": return "Chafou el bidouna fel barrage... harbt.";
            case "controle": return "Controle ! 7absouni w talbou el papiers...";
            case "fuite": return "7assit bech yel9aw el sel3a... ecrasit el frein... la, l'accelerateur hhh";
            case "poursuite": return "El police warai, sirene w kol chay.";
            case "police_semee": return "Semet el police !";
            case "rien_vu": return "El cachette 5edmet, ma chafou chay.";
            case "saut": return "Tayart b el karhba hhhh";
            case "chevre": return "3anza wa9fet fel triq, stannit...";
            case "animal": return "Pardon ya bhima... tayret.";
            case "ane": return "7mar 3addani. Ma t9oulou l 7ad.";
            case "reveil": return "Klaxonit 7dhe el 7akem eli rakedh... fa9.";
            case "panne": return "Panne fel wost el lil...";
            case "pasteques": return "Dellaa fel triq hhhh";
            default: return e.texte;
        }
    }

    int Repondant(string type)
    {
        switch (type)
        {
            case "barrage": case "barrage_force": case "controle": case "fuite": case "poursuite": return Guetteur;
            case "panne": case "police_semee": return Chef;
            case "ane": case "chevre": case "animal": case "saut": return Ami;
            default: return Autre;
        }
    }

    static string[] Reponses(string type)
    {
        switch (type)
        {
            case "depart": return new[] { "Rabbi m3ak", "Allah m3ak, rodd belek" };
            case "barrage": return new[] { "Kima el ma. Bravo", "Sang-froid !" };
            case "barrage_force": return new[] { "YA MAJNOUN !!", "Jri, ma twa9efch !" };
            case "fouille": return new[] { "Ana 9otlek chri bache !", "Jri jri !" };
            case "controle": return new[] { "Ya ste7i... 9ollou mechi l khaltek", "Ma tetkallemch barcha !" };
            case "fuite": return new[] { "Fast & Furious Ben Guerdane hhhh", "JRI !!! El 7akem mazel yjri" };
            case "poursuite": return new[] { "Zid zid !", "Hezz el triq el ou5ra" };
            case "police_semee": return new[] { "Rambo ta3 el janoub !", "Hedha weldi !" };
            case "rien_vu": return new[] { "Fella7 ta3 el 3am hhh" };
            case "saut": return new[] { "Galbi wa9ef !!", "El pick-up 3andou jna7at ?!" };
            case "chevre": return new[] { "El 3anza hiya el boss", "Sabr" };
            case "animal": return new[] { "Meskina !!", "El berger bech yjik hhh" };
            case "ane": return new[] { "HHHHHHHH", "El 7mar 3andou turbo ?" };
            case "reveil": return new[] { "3lech ?! Hhhh", "Ana 9otlek ma tklaxonnich !" };
            case "panne": return new[] { "A9ra P w 5alles. Karhbet jeddek hhh", "Rodd belek, wa9ef 3al jnab" };
            case "pasteques": return new[] { "Jibli we7da hhh" };
            default: return null;
        }
    }

    static string Temps(float s)
    {
        int t = Mathf.Max(0, Mathf.RoundToInt(s));
        return t < 60 ? t + " s" : (t / 60) + " min " + (t % 60).ToString("00");
    }

    string NomAuteur(int a) { return a == MOI ? moi : (a >= 0 && a < membres.Length ? membres[a] : "?"); }

    // ------------------------------------------------------------------ Deroulement

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (fermeture)
        {
            ouverture -= dt * 3f;
            if (ouverture <= 0f) Fermer();
            return;
        }
        ouverture = Mathf.Min(1f, ouverture + dt * 2.2f);
        if (ouverture < 1f) return;

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { fermeture = true; return; }
        float vitesse = (kb != null && kb.spaceKey.isPressed) ? 4f : 1f;

        if (!fini)
        {
            minuteur -= dt * vitesse;
            if (visibles < messages.Count)
            {
                Message m = messages[visibles];
                ecrit = m.auteur >= 0 && minuteur < 0.9f;   // "... ecrit" avant les messages des autres
                if (minuteur <= 0f) Suivant();
            }
            else fini = true;
        }
        else if (debut)
        {
            tempsFini += dt;
            if (tempsFini > 2f) fermeture = true;   // la discussion du debut se ferme toute seule
        }
        defilement = Mathf.Lerp(defilement, defilementVise, 1f - Mathf.Exp(-10f * dt));
    }

    void Suivant()
    {
        if (visibles >= messages.Count) { fini = true; return; }
        Message m = messages[visibles];
        visibles++;
        ecrit = false;
        SonsJeu.Effet(m.auteur == MOI ? "like" : "notif", 0.35f);
        Message prochain = visibles < messages.Count ? messages[visibles] : null;
        int longueur = prochain == null ? 0 : prochain.texte.Length + (debut ? prochain.fr.Length / 2 : 0);
        minuteur = prochain == null ? 0f : (prochain.auteur == MOI ? 1.0f : Mathf.Clamp(1.1f + longueur * 0.025f, 1.3f, 2.8f));
        if (prochain != null && prochain.photo != null) minuteur = 0.9f;
        if (visibles >= messages.Count) fini = true;
    }

    void Fermer()
    {
        if (!Ouverte) return;
        Ouverte = false;
        System.Action f = quandFermee;
        quandFermee = null;
        Destroy(gameObject);
        f?.Invoke();
    }

    void OnDestroy()
    {
        Ouverte = false;
        if (texCercle != null) Destroy(texCercle);
        if (texCoeur != null) Destroy(texCoeur);
        if (texArrondi != null) Destroy(texArrondi);
    }

    // ------------------------------------------------------------------ Dessin

    Rect tel;
    float k;

    void OnGUI()
    {
        GUI.depth = -100;
        Color avant = GUI.color;
        float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(ouverture), 3f);
        GUI.color = new Color(0f, 0f, 0f, 0.8f * e);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        float h = Screen.height * 0.94f, l = h * 9f / 16f;
        if (l > Screen.width * 0.95f) { l = Screen.width * 0.95f; h = l * 16f / 9f; }
        k = h / 800f;
        tel = new Rect((Screen.width - l) / 2f, (Screen.height - h) / 2f + (1f - e) * Screen.height, l, h);

        GUI.color = new Color(0.04f, 0.04f, 0.05f);
        GUI.Box(new Rect(tel.x - 8 * k, tel.y - 8 * k, tel.width + 16 * k, tel.height + 16 * k), GUIContent.none, styleArrondi);
        GUI.BeginGroup(tel);
        GUI.color = new Color(0.07f, 0.07f, 0.08f);
        GUI.DrawTexture(new Rect(0, 0, tel.width, tel.height), Texture2D.whiteTexture);

        float hautEntete = 64 * k, hautBas = 56 * k;
        DessinerMessages(new Rect(0, hautEntete, tel.width, tel.height - hautEntete - hautBas));
        DessinerEntete(hautEntete);
        DessinerBas(hautBas);
        GUI.EndGroup();
        DessinerAide();
        GUI.color = avant;

        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && tel.Contains(ev.mousePosition) && !fini)
        {
            Suivant();
            ev.Use();
        }
    }

    void DessinerEntete(float h)
    {
        GUI.color = new Color(0.12f, 0.12f, 0.14f);
        GUI.DrawTexture(new Rect(0, 0, tel.width, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(8 * k, 0, 24 * k, h), "<", Style(24, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.3f, 0.6f, 1f)));
        Rect av = new Rect(36 * k, (h - 40 * k) / 2f, 40 * k, 40 * k);
        GUI.color = new Color(0.95f, 0.55f, 0.15f);
        GUI.DrawTexture(av, texCercle);
        GUI.color = Color.white;
        GUI.Label(av, "H", Style(20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white));
        GUI.Label(new Rect(av.xMax + 10 * k, av.y - 2 * k, tel.width * 0.62f, 24 * k), titre, Style(15, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white));
        GUI.Label(new Rect(av.xMax + 10 * k, av.y + 20 * k, tel.width * 0.62f, 20 * k), (membres.Length + 1) + " membres  -  en ligne",
                  Style(12, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.3f, 0.85f, 0.4f)));
        if (GUI.Button(new Rect(tel.width - 44 * k, (h - 36 * k) / 2f, 36 * k, 36 * k), "X", Style(20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white)))
            fermeture = true;
    }

    void DessinerMessages(Rect zone)
    {
        GUI.BeginGroup(zone);
        float m = 10 * k, lmax = zone.width * 0.74f, avatar = 30 * k;
        GUIStyle s = Style(debut ? 17 : 15, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);
        s.wordWrap = true;
        s.richText = true;   // pour la traduction en italique
        s.padding = new RectOffset(Mathf.RoundToInt(12 * k), Mathf.RoundToInt(12 * k), Mathf.RoundToInt(8 * k), Mathf.RoundToInt(8 * k));
        GUIStyle nomStyle = Style(13, FontStyle.Bold, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.55f));
        GUIStyle info = Style(11, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.5f));

        // hauteur totale, pour descendre automatiquement au dernier message
        float total = m;
        for (int i = 0; i < visibles; i++) total += Hauteur(messages[i], i, s, lmax) + 6 * k;
        if (ecrit) total += 40 * k;
        defilementVise = Mathf.Max(0f, total - zone.height + m);

        float y = m - defilement;
        for (int i = 0; i < visibles; i++)
        {
            Message msg = messages[i];
            float hm = Hauteur(msg, i, s, lmax);
            if (y + hm > -20 && y < zone.height + 20)
            {
                if (msg.auteur == INFO) GUI.Label(new Rect(0, y, zone.width, hm), msg.texte, info);
                else
                {
                    bool moiMsg = msg.auteur == MOI;
                    bool nouveauAuteur = i == 0 || messages[i - 1].auteur != msg.auteur;
                    bool dernierDuGroupe = i == visibles - 1 || messages[i + 1].auteur != msg.auteur;
                    float yb = y;
                    if (!moiMsg && nouveauAuteur)
                    {
                        GUI.Label(new Rect(m + avatar + 8 * k, y, lmax, 16 * k), NomAuteur(msg.auteur), nomStyle);
                        yb += 16 * k;
                    }
                    float hb = hm - (yb - y);
                    float lb;
                    if (msg.photo != null) lb = lmax;
                    else lb = Mathf.Min(lmax, s.CalcSize(new GUIContent(Affiche(msg))).x + 2f);
                    float xb = moiMsg ? zone.width - m - lb : m + avatar + 8 * k;
                    Rect bulle = new Rect(xb, yb, lb, hb - (msg.coeurs > 0 ? 8 * k : 0f));

                    if (msg.photo != null)
                    {
                        GUI.color = new Color(0.2f, 0.2f, 0.22f);
                        GUI.Box(bulle, GUIContent.none, styleArrondi);
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(bulle.x + 3 * k, bulle.y + 3 * k, bulle.width - 6 * k, bulle.height - 6 * k), msg.photo, ScaleMode.ScaleAndCrop);
                    }
                    else
                    {
                        GUI.color = moiMsg ? new Color(0.0f, 0.52f, 1f) : new Color(0.20f, 0.20f, 0.22f);
                        GUI.Box(bulle, GUIContent.none, styleArrondi);
                        GUI.color = Color.white;
                        GUI.Label(bulle, Affiche(msg), s);
                    }
                    if (!moiMsg && dernierDuGroupe) Avatar(new Rect(m, bulle.yMax - avatar, avatar, avatar), NomAuteur(msg.auteur));
                    if (msg.coeurs > 0)
                    {
                        Rect c = new Rect(moiMsg ? bulle.x - 4 * k : bulle.xMax - 34 * k, bulle.yMax - 8 * k, 38 * k, 18 * k);
                        GUI.color = new Color(0.16f, 0.16f, 0.18f);
                        GUI.Box(c, GUIContent.none, styleArrondi);
                        GUI.color = new Color(1f, 0.25f, 0.35f);
                        GUI.DrawTexture(new Rect(c.x + 4 * k, c.y + 3 * k, 12 * k, 12 * k), texCoeur);
                        GUI.color = Color.white;
                        GUI.Label(new Rect(c.x + 18 * k, c.y, 20 * k, c.height), msg.coeurs.ToString(), Style(11, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white));
                    }
                }
            }
            y += hm + 6 * k;
        }

        // "... est en train d'ecrire"
        if (ecrit && visibles < messages.Count)
        {
            string nom = NomAuteur(messages[visibles].auteur);
            Avatar(new Rect(m, y + 6 * k, avatar, avatar), nom);
            Rect b = new Rect(m + avatar + 8 * k, y + 4 * k, 60 * k, 32 * k);
            GUI.color = new Color(0.20f, 0.20f, 0.22f);
            GUI.Box(b, GUIContent.none, styleArrondi);
            for (int p = 0; p < 3; p++)
            {
                float saut = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 8f - p * 0.9f)) * 4 * k;
                GUI.color = new Color(1f, 1f, 1f, 0.7f);
                GUI.DrawTexture(new Rect(b.x + 14 * k + p * 12 * k, b.y + 12 * k - saut, 8 * k, 8 * k), texCercle);
            }
            GUI.color = Color.white;
            GUI.Label(new Rect(b.xMax + 8 * k, b.y, zone.width, b.height), nom + " ecrit...", Style(11, FontStyle.Italic, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.5f)));
        }
        GUI.EndGroup();
    }

    float Hauteur(Message msg, int i, GUIStyle s, float lmax)
    {
        if (msg.auteur == INFO) { msg.hauteur = 22 * k; return msg.hauteur; }
        float h;
        if (msg.photo != null) h = lmax * msg.photo.height / Mathf.Max(1f, msg.photo.width) + 6 * k;
        else
        {
            float lb = Mathf.Min(lmax, s.CalcSize(new GUIContent(Affiche(msg))).x + 2f);
            h = s.CalcHeight(new GUIContent(Affiche(msg)), lb);
        }
        if (msg.auteur != MOI && (i == 0 || messages[i - 1].auteur != msg.auteur)) h += 16 * k;
        if (msg.coeurs > 0) h += 8 * k;
        msg.hauteur = h;
        return h;
    }

    void DessinerBas(float h)
    {
        float y = tel.height - h;
        GUI.color = new Color(0.10f, 0.10f, 0.11f);
        GUI.DrawTexture(new Rect(0, y, tel.width, h), Texture2D.whiteTexture);
        if (fini && !debut)
        {
            GUIStyle b = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(15 * k), fontStyle = FontStyle.Bold };
            float lb = (tel.width - 36 * k) / 2f;
            GUI.color = Color.white;
            if (GUI.Button(new Rect(12 * k, y + 8 * k, lb, h - 16 * k), "Revoir", b)) Revoir();
            if (GUI.Button(new Rect(24 * k + lb, y + 8 * k, lb, h - 16 * k), "Continuer", b)) fermeture = true;
            return;
        }
        Rect champ = new Rect(12 * k, y + 9 * k, tel.width - 70 * k, h - 18 * k);
        GUI.color = new Color(0.2f, 0.2f, 0.22f);
        GUI.Box(champ, GUIContent.none, styleArrondi);
        GUI.color = Color.white;
        GUI.Label(new Rect(champ.x + 14 * k, champ.y, champ.width, champ.height), "Aa", Style(14, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.5f)));
        GUI.color = new Color(0.3f, 0.6f, 1f);
        GUI.DrawTexture(new Rect(tel.width - 46 * k, y + (h - 30 * k) / 2f, 30 * k, 30 * k), texCoeur);
        GUI.color = Color.white;
    }

    void Revoir()
    {
        visibles = 0;
        fini = false;
        defilement = defilementVise = 0f;
        minuteur = 0.6f;
    }

    void DessinerAide()
    {
        float lg = tel.x - 30f;
        if (lg < 180f) return;
        float l = Mathf.Min(300f, lg);
        float x = tel.x - l - 30f, y = tel.y + 40f;
        GUIStyle t = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, wordWrap = true };
        t.normal.textColor = new Color(0.3f, 0.6f, 1f);
        GUI.Label(new Rect(x, y, l, 80), debut ? "Le groupe des contrebandiers" : "Le groupe apres la nuit", t);
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
        s.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        GUI.Label(new Rect(x, y + 90, l, 200),
            (debut ? "Les infos de la nuit.\nLa traduction en francais est sous chaque message.\n\n" : "") +
            "Clic : message suivant\nMaintenir ESPACE : plus vite\nECHAP : passer" +
            (debut ? "" : "\n\nTu peux la relire depuis le menu : bouton DISCUSSION."), s);
    }

    // ------------------------------------------------------------------ Outils

    GUIStyle Style(int taille, FontStyle f, TextAnchor a, Color c)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(8, Mathf.RoundToInt(taille * k)), fontStyle = f, alignment = a, richText = false };
        s.normal.textColor = c;
        return s;
    }

    void Avatar(Rect r, string nom)
    {
        int h = 0;
        foreach (char ch in nom) h = h * 31 + ch;
        Color fond = Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.55f, 0.85f);
        GUI.color = fond;
        GUI.DrawTexture(r, texCercle);
        GUI.color = Color.white;
        GUI.Label(r, nom.Length > 0 ? nom.Substring(0, 1).ToUpper() : "?", Style(Mathf.RoundToInt(r.height / k * 0.5f), FontStyle.Bold, TextAnchor.MiddleCenter, Color.white));
    }

    static Texture2D Forme(int n, System.Func<float, float, bool> dedans)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int compte = 0;
                for (int s = 0; s < 4; s++)
                {
                    float fx = ((x + 0.25f + 0.5f * (s % 2)) / n) * 2f - 1f;
                    float fy = ((y + 0.25f + 0.5f * (s / 2)) / n) * 2f - 1f;
                    if (dedans(fx, fy)) compte++;
                }
                px[y * n + x] = new Color(1f, 1f, 1f, compte / 4f);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D Arrondi(int n, int rayon)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, rayon, n - rayon);
                float cy = Mathf.Clamp(y + 0.5f, rayon, n - rayon);
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(rayon - dist + 0.5f));
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }
}
