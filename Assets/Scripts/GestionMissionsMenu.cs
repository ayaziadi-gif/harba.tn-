using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - le NOUVEAU MENU (suite de GestionMissions.cs, meme script coupe en 2 fichiers)
// ACCUEIL       : decor 3D cinematographique, logo, gros boutons animes, le personnage choisi qui parle.
// MISSION       : choisir la route, le niveau et le depart sur des cartes, puis LANCER.
// PERSONNAGES   : la galerie (studio 3D, cartes avec portraits, histoire, atout, conditions de deblocage).
// PRESENTATION  : la cinematique "NOUVEAU PERSONNAGE DEBLOQUE".
// Pendant la mission : le personnage choisi parle en derja (bandeau avec son portrait) et son ATOUT compte.
// Si le nouveau menu plante, l'ancien menu revient tout seul (rien n'est perdu).
public partial class GestionMissions
{
    enum Ecran { Accueil, Mission, Personnages, Presentation }

    Ecran ecran = Ecran.Accueil;
    DecorMenu decor;
    float debutEcran;
    bool menuClassique;          // l'ancien menu (si le nouveau a un probleme)
    bool menuPret;
    int focusGalerie;
    List<Heros.Fiche> nouveauxIci = new List<Heros.Fiche>();
    string ligneHeros = "";
    float debutLigneHeros, finLigneHeros;
    Heros.Moment momentLigne;
    int poursuitesAvant;
    float prochaineLignePoursuite;

    DecorMenu Decor
    {
        get
        {
            if (decor == null) decor = GetComponent<DecorMenu>();
            if (decor == null) decor = gameObject.AddComponent<DecorMenu>();
            return decor;
        }
    }

    void AllerA(Ecran e)
    {
        ecran = e;
        debutEcran = Time.unscaledTime;
        SonsJeu.Effet("bip", 0.35f);
    }

    // ------------------------------------------------------------------ Le decor suit l'etat du jeu (appele dans Update)

    // GARAGE -> d'abord le hanout de 3am Bechir (tenues), avec un bouton vers l'atelier du pick-up (l'ancien garage)
    void OuvrirBoutique()
    {
        try
        {
            if (decor != null) decor.Rien();
            etat = Etat.Garage;
            BoutiqueTenues b = gameObject.AddComponent<BoutiqueTenues>();
            b.Ouvrir(apparence, () => { etat = Etat.Menu; menuPret = false; }, () => { etat = Etat.Menu; OuvrirGarage(); });
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            BoutiqueTenues b = GetComponent<BoutiqueTenues>();
            if (b != null) Destroy(b);
            CameraJeu.Pause = false;
            OuvrirGarage();   // en cas de souci : l'ancien garage
        }
    }

    void GererDecor()
    {
        if (!pret || menuClassique) { if (decor != null && decor.ModeActuel != DecorMenu.Mode.Rien) decor.Rien(); return; }
        bool menu = etat == Etat.Menu || ((etat == Etat.Story || etat == Etat.Generique) && retourStory == Etat.Menu);
        if (!menu)
        {
            if (decor != null && decor.ModeActuel != DecorMenu.Mode.Rien) decor.Rien();
            menuPret = false;
            return;
        }
        if (!menuPret)
        {
            menuPret = true;
            List<Heros.Fiche> p = Heros.APresenter();
            if (p.Count > 0) { AllerA(Ecran.Presentation); Decor.Presentation(p[0]); }
            else AllerA(Ecran.Accueil);
        }
        try
        {
            switch (ecran)
            {
                case Ecran.Personnages: if (Decor.ModeActuel != DecorMenu.Mode.Galerie) Decor.Galerie(focusGalerie); break;
                case Ecran.Presentation:
                    if (Decor.ModeActuel != DecorMenu.Mode.Presentation)
                    {
                        List<Heros.Fiche> p = Heros.APresenter();
                        if (p.Count > 0) Decor.Presentation(p[0]); else AllerA(Ecran.Accueil);
                    }
                    break;
                default: if (Decor.ModeActuel != DecorMenu.Mode.Accueil) Decor.Accueil(); break;
            }
        }
        catch (System.Exception ex) { PasserMenuClassique(ex); }
    }

    void PasserMenuClassique(System.Exception ex)
    {
        Debug.LogException(ex);
        Debug.LogWarning("Nouveau menu : probleme, l'ancien menu est remis pour cette partie. Envoie une capture de la Console.");
        menuClassique = true;
        try { if (decor != null) decor.Rien(); } catch (System.Exception) { }
        CameraJeu.Pause = false;
    }

    // Clavier dans le menu (appele dans Update)
    void MenuClavier(Keyboard kb)
    {
        if (kb == null) return;
        bool entree = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
        if (menuClassique) { if (entree) Lancer(); return; }
        switch (ecran)
        {
            case Ecran.Accueil:
            case Ecran.Mission:
                if (entree) Lancer();
                else if (kb.escapeKey.wasPressedThisFrame && ecran == Ecran.Mission) AllerA(Ecran.Accueil);
                break;
            case Ecran.Personnages:
                if (kb.escapeKey.wasPressedThisFrame) { AllerA(Ecran.Accueil); }
                else if (kb.leftArrowKey.wasPressedThisFrame) ChangerFocus(-1);
                else if (kb.rightArrowKey.wasPressedThisFrame) ChangerFocus(1);
                else if (entree) ChoisirHeros(Heros.Tous[focusGalerie]);
                else if (kb.rKey.wasPressedThisFrame && kb.leftShiftKey.isPressed)
                {
                    // test : tout remettre a zero (seul Ba5ano reste)
                    Heros.RemettreAZero();
                    try { if (apparence != null) apparence.ChangerChauffeur(); } catch (System.Exception e) { Debug.LogException(e); }
                    focusGalerie = 0;
                    Decor.Galerie(0);
                    Message("Personnages remis a zero (test)", StyleUI.Ocre, 3f);
                }
                break;
            case Ecran.Presentation:
                if (Decor.TempsPresentation > 2f)
                {
                    if (entree) FinPresentation(true);
                    else if (kb.escapeKey.wasPressedThisFrame) FinPresentation(false);
                }
                break;
        }
    }

    void ChangerFocus(int d)
    {
        int n = Heros.Tous.Count;
        focusGalerie = (focusGalerie + d + n) % n;
        Decor.ChoisirFocus(focusGalerie);
        SonsJeu.Effet("bip", 0.3f);
    }

    void ChoisirHeros(Heros.Fiche f)
    {
        if (!Heros.Debloque(f)) { Message("Pas encore debloque : " + f.Condition, StyleUI.Ocre, 3f); return; }
        if (Heros.Choisi == f) return;
        Heros.Choisir(f);
        try { if (apparence != null) apparence.ChangerChauffeur(); } catch (System.Exception e) { Debug.LogException(e); }
        SonsJeu.Effet("bip_fort", 0.6f);
        Message(f.nom + " conduit le pick-up !", f.theme, 2.5f);
        HerosVivant h = Decor.HerosFocus;
        if (h != null && h.Fiche == f) { h.Jouer(HerosVivant.Anim.Victoire, 2f); h.Parler(1.5f); }
        decorDire = f.Dire(Heros.Moment.Choix);
        debutDecorDire = Time.unscaledTime;
    }
    string decorDire = "";
    float debutDecorDire;

    void FinPresentation(bool choisir)
    {
        Heros.Fiche f = Decor.Presente;
        if (f != null)
        {
            Heros.Presente(f);
            if (choisir)
            {
                Heros.Choisir(f);
                try { if (apparence != null) apparence.ChangerChauffeur(); } catch (System.Exception e) { Debug.LogException(e); }
                Message(f.nom + " conduit le pick-up !", f.theme, 3f);
            }
        }
        List<Heros.Fiche> reste = Heros.APresenter();
        if (reste.Count > 0) { AllerA(Ecran.Presentation); Decor.Presentation(reste[0]); }
        else if (presentationDepuisGalerie) { presentationDepuisGalerie = false; AllerA(Ecran.Personnages); Decor.Galerie(focusGalerie); }
        else { AllerA(Ecran.Accueil); Decor.Accueil(); Decor.Rafraichir(); }
    }
    bool presentationDepuisGalerie;

    // ------------------------------------------------------------------ Dessin (appele dans OnGUI a la place de Menu())

    void MenuModerne()
    {
        if (menuClassique) { Menu(); return; }
        try
        {
            switch (ecran)
            {
                case Ecran.Mission: EcranMission(); break;
                case Ecran.Personnages: EcranPersonnages(); break;
                case Ecran.Presentation: EcranPresentation(); break;
                default: EcranAccueil(); break;
            }
        }
        catch (System.Exception ex)
        {
            if (ex is ExitGUIException) throw;
            PasserMenuClassique(ex);
        }
    }

    float Apparition(float delai = 0f, float duree = 0.6f)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - debutEcran - delai) / duree));
    }

    void FondCinema(float largeurGauche, float alpha)
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        StyleUI.Image(new Rect(0, 0, W * largeurGauche, H), StyleUI.DegradeH, StyleUI.A(StyleUI.Nuit, alpha));
        StyleUI.Image(new Rect(0, H * 0.6f, W, H * 0.4f), StyleUI.DegradeV, StyleUI.A(StyleUI.Nuit, 0.75f));
        StyleUI.Image(new Rect(0, 0, W, H), StyleUI.Vignette, Color.white);
        // bandes noires de cinema
        float b = u * 2.6f;
        StyleUI.Rectangle(new Rect(0, 0, W, b), Color.black);
        StyleUI.Rectangle(new Rect(0, H - b, W, b), Color.black);
        // fine bande de zellige sous la bande du haut
        StyleUI.BandeZellige(new Rect(0, b, W, u * 0.9f), 0.85f, Time.unscaledTime * 0.02f);
        // poussiere qui flotte dans la lumiere
        for (int i = 0; i < 26; i++)
        {
            float px = Mathf.Repeat(i * 0.137f + Time.unscaledTime * (0.004f + (i % 5) * 0.002f), 1f) * W;
            float py = Mathf.Repeat(i * 0.311f - Time.unscaledTime * (0.006f + (i % 3) * 0.003f), 1f) * H;
            float a = 0.15f + 0.25f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 0.7f + i));
            float s = u * (0.25f + (i % 4) * 0.12f);
            StyleUI.Image(new Rect(px, py, s * 3f, s * 3f), StyleUI.Lueur, StyleUI.A(StyleUI.Or, a));
        }
    }

    void Logo(float x, float y, float echelle, float apparition)
    {
        float u = StyleUI.Unite;
        float dx = (1f - apparition) * -u * 6f;
        float a = apparition;
        GUIStyle petit = StyleUI.Texte(1.5f * echelle, StyleUI.A(StyleUI.Ocre, a), TextAnchor.UpperLeft, true);
        GUI.Label(new Rect(x + dx, y, 80 * u, 3 * u), "B E N   G U E R D A N E   ·   S F A X", petit);
        y += 2.6f * u * echelle;
        StyleUI.Image(new Rect(x - u * 6f, y - u * 4f, 70f * u * echelle, 18f * u * echelle), StyleUI.Lueur, StyleUI.A(StyleUI.Or, 0.12f * a));
        float brille = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.9f);
        GUIStyle titre = StyleUI.Texte(9.5f * echelle, StyleUI.A(Color.Lerp(StyleUI.Creme, StyleUI.Or, brille * 0.55f), a), TextAnchor.UpperLeft, false, true);
        StyleUI.Ombre(new Rect(x + dx, y, 120 * u, 12 * u * echelle), "CONTREBANDE", titre, 4f, 0.8f);
        y += 10.2f * u * echelle;
        GUIStyle tn = StyleUI.Texte(5.2f * echelle, StyleUI.A(StyleUI.Rouge, a), TextAnchor.UpperLeft, false, true);
        float lt = tn.CalcSize(new GUIContent("TUNISIE")).x;
        StyleUI.Ombre(new Rect(x + dx * 1.4f, y, 60 * u, 7 * u * echelle), "TUNISIE", tn, 3f, 0.8f);
        // bande de zellige a cote de "TUNISIE"
        StyleUI.BandeZellige(new Rect(x + dx * 1.4f + lt + u * 1.4f, y + u * 1.6f * echelle, (34f * u) * echelle * a, u * 2.2f * echelle), a);
    }

    // ------------------------------------------------------------------ ACCUEIL

    void EcranAccueil()
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        FondCinema(0.62f, 0.9f);
        Logo(W * 0.055f, H * 0.1f, 1f, Apparition(0.1f, 0.9f));

        // Les boutons
        float x = W * 0.055f, y = H * 0.44f, bw = Mathf.Min(W * 0.33f, 50f * u), bh = 6.4f * u, ecart = 1.1f * u;
        int nb = Heros.NombreDebloques, total = Heros.Tous.Count;
        int k = 0;
        System.Func<float> entree = () => { float a = Apparition(0.35f + k * 0.09f, 0.5f); k++; return a; };

        float a0 = entree();
        if (StyleUI.BoutonMenu(new Rect(x - (1f - a0) * u * 8f, y, bw, bh), "jouer", "JOUER", "Preparer la mission : route, niveau, depart", StyleUI.Rouge))
            AllerA(Ecran.Mission);
        y += bh + ecart;
        float a1 = entree();
        string badge = Heros.APresenter().Count > 0 ? "NOUVEAU" : nb + " / " + total;
        if (StyleUI.BoutonMenu(new Rect(x - (1f - a1) * u * 8f, y, bw, bh), "persos", "PERSONNAGES", "Choisis qui conduit le pick-up", StyleUI.BleuClair, true, badge))
        {
            focusGalerie = Heros.Index(Heros.Choisi);
            AllerA(Ecran.Personnages);
        }
        y += bh + ecart;
        float a2 = entree();
        if (StyleUI.BoutonMenu(new Rect(x - (1f - a2) * u * 8f, y, bw, bh), "garage", "GARAGE", "Boutique de tenues + atelier du pick-up", StyleUI.Ocre))
            OuvrirBoutique();
        y += bh + ecart;

        bool storyDerniere = JournalPartie.Existe(false), storyFin = JournalPartie.Existe(true);
        if (storyDerniere || storyFin)
        {
            float a3 = entree();
            float bx = x - (1f - a3) * u * 8f, lb = (bw - u) / 3f, hb = 3.6f * u;
            Color rose = new Color(1f, 0.45f, 0.55f);
            if (storyDerniere && StyleUI.BoutonPetit(new Rect(bx, y, lb, hb), "discu", "DISCUSSION", rose))
                OuvrirStory(JournalPartie.Charger(false), false);
            if (storyFin && StyleUI.BoutonPetit(new Rect(bx + lb + u * 0.5f, y, lb, hb), "discufin", "DISCU. FIN", rose))
                OuvrirStory(JournalPartie.Charger(true), false);
            if (storyFin && StyleUI.BoutonPetit(new Rect(bx + 2f * (lb + u * 0.5f), y, lb, hb), "generique", "GENERIQUE", rose))
                LancerGenerique(JournalPartie.Charger(true), Etat.Menu);
            y += hb + ecart;
        }

        // Argent et progression (en haut a droite)
        float hautDroite = u * 4.4f;
        if (OptionsJeu.Actuel.avecArgent)
        {
            string ar = Argent.Texte(Argent.Total);
            GUIStyle s = StyleUI.Texte(2.4f, StyleUI.Vert, TextAnchor.MiddleCenter, true);
            float l = s.CalcSize(new GUIContent(ar)).x + u * 3f;
            Rect r = new Rect(W - l - u * 3f, hautDroite, l, u * 4.2f);
            StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.75f));
            StyleUI.Cadre(r, StyleUI.A(StyleUI.Vert, 0.5f));
            GUI.Label(r, ar, s);
            hautDroite += u * 5f;
        }
        GUIStyle prog = StyleUI.Texte(1.5f, StyleUI.A(StyleUI.Creme, 0.75f), TextAnchor.UpperRight);
        GUI.Label(new Rect(W - u * 40f - u * 3f, hautDroite, u * 40f, u * 2.5f),
                  "Livraisons reussies : " + Heros.Livraisons + "   ·   Personnages : " + nb + " / " + total, prog);

        // Carte du personnage choisi (en bas a droite)
        CarteHerosAccueil();
        BulleDuDecor();

        // Clic sur le personnage : il reagit
        HerosVivant h = Decor.HerosAccueil;
        Camera c = CameraJeu.Principale != null ? CameraJeu.Principale : Camera.main;
        if (h != null && c != null && Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            Vector3 sp = c.WorldToScreenPoint(h.transform.position + Vector3.up * 1f);
            Rect zone = new Rect(sp.x - u * 6f, H - sp.y - u * 18f, u * 12f, u * 28f);
            if (sp.z > 0f && zone.Contains(Event.current.mousePosition) && Event.current.mousePosition.x > x + bw + u * 4f)
            {
                Decor.Taquiner();
                Event.current.Use();
            }
        }

        // Demo pour le professeur
        float dy = H - u * 7.6f;
        GUIStyle aide = StyleUI.Texte(1.35f, StyleUI.A(StyleUI.Creme, 0.55f), TextAnchor.MiddleLeft);
        GUI.Label(new Rect(x, dy - u * 3.2f, W * 0.6f, u * 2.4f), "ENTREE : lancer   ·   M : musique   ·   clique sur ton personnage", aide);
        if (NiveauDebloque < 3 && StyleUI.BoutonPetit(new Rect(x, dy, u * 16f, u * 2.8f), "demo1", "Demo : tous les niveaux", StyleUI.A(StyleUI.Creme, 0.6f)))
        {
            NiveauDebloque = 3;
            PlayerPrefs.Save();
            Message("Les 3 niveaux sont debloques", StyleUI.Or, 2.5f);
        }
        if (nb < total && StyleUI.BoutonPetit(new Rect(x + u * 17f, dy, u * 19f, u * 2.8f), "demo2", "Demo : tous les personnages", StyleUI.A(StyleUI.Creme, 0.6f)))
        {
            Heros.ToutDebloquer();
            AllerA(Ecran.Presentation);
            List<Heros.Fiche> p = Heros.APresenter();
            if (p.Count > 0) Decor.Presentation(p[0]); else AllerA(Ecran.Accueil);
        }
        MessageMenu(new Rect(x, y + u * 0.5f, bw + u * 10f, u * 3f));
    }

    void MessageMenu(Rect r)
    {
        if (Time.time < finMessage && message != "")
        {
            GUIStyle mm = StyleUI.Texte(2f, couleurMessage, TextAnchor.MiddleLeft, true);
            StyleUI.Ombre(r, message, mm, 2f, 0.8f);
        }
    }

    void CarteHerosAccueil()
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        Heros.Fiche f = Heros.Choisi;
        float a = Apparition(0.9f, 0.7f);
        float l = Mathf.Min(W * 0.3f, 44f * u), h = 15f * u;
        Rect r = new Rect(W - l - u * 3f + (1f - a) * u * 10f, H - h - u * 5f, l, h);
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.72f * a));
        StyleUI.Rectangle(new Rect(r.x, r.y + u, u * 0.4f, r.height - u * 2f), StyleUI.A(f.theme, a));
        Texture p = DecorMenu.Portrait(f);
        float tp = h - u * 2f;
        if (p != null) { StyleUI.Image(new Rect(r.x + u * 1.4f, r.y + u, tp, tp), p, StyleUI.A(Color.white, a)); StyleUI.Cadre(new Rect(r.x + u * 1.4f, r.y + u, tp, tp), StyleUI.A(f.theme, 0.8f * a)); }
        float tx = r.x + u * 2.4f + (p != null ? tp : 0f);
        GUI.Label(new Rect(tx, r.y + u * 1.2f, l, u * 2f), "AU VOLANT CE SOIR", StyleUI.Texte(1.2f, StyleUI.A(StyleUI.Creme, 0.55f * a), TextAnchor.UpperLeft, true));
        GUI.Label(new Rect(tx, r.y + u * 2.8f, l, u * 4.5f), f.nom.ToUpper(), StyleUI.Texte(3.6f, StyleUI.A(StyleUI.Creme, a), TextAnchor.UpperLeft, false, true));
        GUI.Label(new Rect(tx, r.y + u * 7.0f, l, u * 2f), f.titre, StyleUI.Texte(1.4f, StyleUI.A(f.theme, a), TextAnchor.UpperLeft, true));
        GUI.Label(new Rect(tx, r.y + u * 9.4f, r.xMax - tx - u, u * 5f), "Atout : <b>" + f.atoutNom + "</b>\n" + f.atoutTexte,
                  StyleUI.Texte(1.3f, StyleUI.A(StyleUI.Creme, 0.75f * a), TextAnchor.UpperLeft, false, false, true));
    }

    void BulleDuDecor()
    {
        HerosVivant h = Decor.HerosAccueil;
        string t = Decor.Bulle;
        if (h == null || string.IsNullOrEmpty(t)) return;
        Camera c = CameraJeu.Principale != null ? CameraJeu.Principale : Camera.main;
        if (c == null) return;
        Vector3 sp = c.WorldToScreenPoint(h.PointAuDessus);
        if (sp.z < 0f) return;
        float u = StyleUI.Unite, W = Screen.width;
        float tb = Time.unscaledTime - Decor.DebutBulle;
        float a = Mathf.Clamp01(tb / 0.25f) * Mathf.Clamp01((5.5f - tb) / 0.4f);
        float l = Mathf.Min(34f * u, W * 0.3f), hb = 9f * u;
        Vector2 pointe = new Vector2(sp.x, Screen.height - sp.y);
        Rect r = new Rect(Mathf.Clamp(pointe.x - l * 0.35f, W * 0.42f, W - l - u * 2f), pointe.y - hb - u * 3f, l, hb);
        r.y = Mathf.Max(u * 5f, r.y);
        Color avant = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);
        StyleUI.Bulle(r, h.Fiche.nom, "« " + StyleUI.Machine(t, tb) + " »", h.Fiche.theme, pointe);
        GUI.color = avant;
    }

    // ------------------------------------------------------------------ MISSION

    void EcranMission()
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        FondCinema(0.85f, 0.94f);
        float x = W * 0.05f, l = Mathf.Min(W * 0.62f, 112f * u);
        float y = u * 5.5f;
        float a = Apparition(0f, 0.5f);

        GUI.Label(new Rect(x, y, l, u * 6f), "PREPARER LA MISSION", StyleUI.Texte(5f, StyleUI.A(StyleUI.Creme, a), TextAnchor.UpperLeft, false, true));
        if (StyleUI.BoutonPetit(new Rect(x + l - u * 16f, y + u * 0.8f, u * 16f, u * 3.6f), "retour", "←  RETOUR  [Echap]", StyleUI.Creme))
            AllerA(Ecran.Accueil);
        y += u * 6.5f;
        GUI.Label(new Rect(x, y, l, u * 2.5f), "Ben Guerdane → Sfax : livre tous tes bidons sans te faire prendre.",
                  StyleUI.Texte(1.7f, StyleUI.A(StyleUI.Creme, 0.7f * a), TextAnchor.UpperLeft));
        y += u * 3.8f;

        float hc = 8.8f * u, ec = u * 1.2f;
        float lc = (l - ec * 2f) / 3f;

        // 1. La route
        Rubrique(x, ref y, "1", "LA ROUTE");
        Color[] couleursRoutes = { StyleUI.BleuClair, StyleUI.Ocre, StyleUI.Vert };
        for (int i = 0; i < 3; i++)
            if (StyleUI.Carte(new Rect(x + i * (lc + ec), y, lc, hc), "route" + i, NomRoute(i).ToUpper(), descriptionsRoutes[i], couleursRoutes[i], Route == i))
            { Route = i; SonsJeu.Effet("bip", 0.3f); }
        y += hc + u * 2.2f;

        // 2. Le niveau
        Rubrique(x, ref y, "2", "LE NIVEAU");
        Color[] couleursNiv = { StyleUI.Vert, StyleUI.Ocre, StyleUI.Rouge };
        for (int i = 0; i < 3; i++)
        {
            int n = i + 1;
            bool bloque = n > NiveauDebloque;
            int meilleur = PlayerPrefs.GetInt("paie_route" + Route + "_niveau" + n, 0);
            string sous = bloque ? "Gagne le niveau " + i + " pour l'ouvrir"
                        : "Police a " + Mathf.RoundToInt(rapportPolice[n] * 100f) + " % de ta vitesse" + (meilleur > 0 ? "\nMeilleure paie : " + meilleur + " DT" : "\nPaie x" + multiplicateurPaie[n]);
            if (StyleUI.Carte(new Rect(x + i * (lc + ec), y, lc, hc), "niveau" + n, "NIVEAU " + n + "  ·  " + nomsNiveaux[n].ToUpper(), sous, couleursNiv[i], Niveau == n, bloque))
            { Niveau = n; SonsJeu.Effet("bip", 0.3f); }
        }
        y += hc + u * 0.8f;
        if (OptionsJeu.Actuel.avecArgent && NiveauDebloque < 3)
        {
            int prix = OptionsJeu.Actuel.prixNiveau;
            if (StyleUI.BoutonPetit(new Rect(x, y, u * 30f, u * 3.2f), "acheter", "Acheter le niveau " + (NiveauDebloque + 1) + " : " + prix + " DT", Argent.Total >= prix ? StyleUI.Or : StyleUI.A(StyleUI.Creme, 0.5f)))
            {
                if (Argent.Payer(prix)) { NiveauDebloque = NiveauDebloque + 1; PlayerPrefs.Save(); Message("Niveau " + NiveauDebloque + " debloque !", StyleUI.Or, 3f); }
                else Message("Pas assez d'argent : il te faut " + prix + " DT", new Color(1f, 0.45f, 0.35f), 3f);
            }
            y += u * 3.6f;
        }
        y += u * 1.4f;

        // 3. Le depart
        Rubrique(x, ref y, "3", "LE DEPART");
        int ne = Mathf.Max(1, nombreEtapes);
        float le = (l - ec * (ne - 1)) / ne;
        for (int i = 0; i < ne; i++)
        {
            string apres = i == 0 ? "Introduction a " + generateur.depotDepart
                                  : "Apres le barrage de " + generateur.etapesTrajet[i - 1].barrageFin;
            if (StyleUI.Carte(new Rect(x + i * (le + ec), y, le, hc * 0.8f), "etape" + i, "ETAPE " + (i + 1), apres, StyleUI.Creme, EtapeDepart == i + 1))
            { EtapeDepart = i + 1; SonsJeu.Effet("bip", 0.3f); }
        }
        y += hc * 0.8f + u * 2.4f;

        // Le chauffeur + LANCER
        Heros.Fiche f = Heros.Choisi;
        Rect rc = new Rect(x, y, l * 0.48f, u * 8f);
        StyleUI.Panneau(rc, StyleUI.A(StyleUI.Nuit, 0.8f));
        StyleUI.Rectangle(new Rect(rc.x, rc.y + u, u * 0.4f, rc.height - u * 2f), f.theme);
        Texture p = DecorMenu.Portrait(f);
        float tp = rc.height - u * 1.6f;
        if (p != null) StyleUI.Image(new Rect(rc.x + u * 1.2f, rc.y + u * 0.8f, tp, tp), p, Color.white);
        float tx = rc.x + u * 2.2f + (p != null ? tp : 0f);
        GUI.Label(new Rect(tx, rc.y + u * 0.9f, rc.width, u * 3.4f), f.nom.ToUpper(), StyleUI.Texte(2.6f, StyleUI.Creme, TextAnchor.UpperLeft, false, true));
        GUI.Label(new Rect(tx, rc.y + u * 4.2f, rc.xMax - tx - u * 8f, u * 3.5f), "Atout : " + f.atoutNom, StyleUI.Texte(1.4f, f.theme, TextAnchor.UpperLeft, true));
        if (StyleUI.BoutonPetit(new Rect(rc.xMax - u * 9f, rc.y + u * 2.4f, u * 8f, u * 3.2f), "changer", "CHANGER", f.theme))
        {
            focusGalerie = Heros.Index(f);
            AllerA(Ecran.Personnages);
        }
        if (StyleUI.BoutonAction(new Rect(x + l * 0.52f, y, l * 0.48f, u * 8f), "lancer", "▶  LANCER  [Entree]", StyleUI.Rouge))
            Lancer();
        MessageMenu(new Rect(x, y + u * 8.6f, l, u * 3f));
    }

    void Rubrique(float x, ref float y, string n, string titre)
    {
        float u = StyleUI.Unite;
        Rect rn = new Rect(x, y, u * 3f, u * 3f);
        StyleUI.Panneau(rn, StyleUI.Or);
        GUI.Label(rn, n, StyleUI.Texte(1.8f, StyleUI.Nuit, TextAnchor.MiddleCenter, true));
        GUI.Label(new Rect(x + u * 4f, y, u * 60f, u * 3f), titre, StyleUI.Texte(2.2f, StyleUI.Creme, TextAnchor.MiddleLeft, false, true));
        y += u * 4f;
    }

    // ------------------------------------------------------------------ PERSONNAGES (galerie)

    void EcranPersonnages()
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        if (focusGalerie != Decor.Focus) Decor.ChoisirFocus(focusGalerie);
        Heros.Fiche f = Heros.Tous[focusGalerie];
        bool ok = Heros.Debloque(f);

        // fonds
        StyleUI.Image(new Rect(0, 0, W * 0.5f, H), StyleUI.DegradeH, StyleUI.A(StyleUI.Nuit, 0.85f));
        StyleUI.Image(new Rect(0, H * 0.55f, W, H * 0.45f), StyleUI.DegradeV, StyleUI.A(StyleUI.Nuit, 0.92f));
        StyleUI.Image(new Rect(0, 0, W, H), StyleUI.Vignette, Color.white);
        StyleUI.Rectangle(new Rect(0, 0, W, u * 2.6f), Color.black);
        StyleUI.Rectangle(new Rect(0, H - u * 2.6f, W, u * 2.6f), Color.black);

        // titre
        float x = W * 0.04f, y = u * 4.2f;
        GUI.Label(new Rect(x, y, W, u * 5f), "LES PERSONNAGES", StyleUI.Texte(4.2f, StyleUI.Creme, TextAnchor.UpperLeft, false, true));
        GUI.Label(new Rect(x, y + u * 5f, W, u * 2.4f), Heros.NombreDebloques + " / " + Heros.Tous.Count + " debloques   ·   " + Heros.Livraisons + " livraison(s) reussie(s)",
                  StyleUI.Texte(1.5f, StyleUI.A(StyleUI.Creme, 0.65f), TextAnchor.UpperLeft));
        if (StyleUI.BoutonPetit(new Rect(W - u * 19f, y, u * 16f, u * 3.6f), "retourp", "←  RETOUR  [Echap]", StyleUI.Creme))
        { AllerA(Ecran.Accueil); return; }

        // ---- la fiche du personnage (a gauche)
        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - changementFocus) / 0.35f));
        if (dernierFocus != focusGalerie) { dernierFocus = focusGalerie; changementFocus = Time.unscaledTime; a = 0f; }
        float lf = Mathf.Min(W * 0.36f, 54f * u);
        float hautCartes = Mathf.Min(24f * u, (W * 0.92f / 6f - u) * 1.32f);
        Rect rf = new Rect(x - (1f - a) * u * 4f, y + u * 8.5f, lf, H - (y + u * 8.5f) - hautCartes - u * 12f);
        StyleUI.Panneau(rf, StyleUI.A(StyleUI.Nuit, 0.82f));
        StyleUI.Rectangle(new Rect(rf.x + u, rf.y, rf.width - u * 2f, u * 0.4f), ok ? f.theme : StyleUI.A(StyleUI.Ocre, 0.6f));
        float fx = rf.x + u * 2f, fl = rf.width - u * 4f, fy = rf.y + u * 1.6f;
        GUI.Label(new Rect(fx, fy, fl, u * 2f), f.titre, StyleUI.Texte(1.4f, StyleUI.A(ok ? f.theme : StyleUI.Ocre, a), TextAnchor.UpperLeft, true));
        fy += u * 2.1f;
        GUI.Label(new Rect(fx, fy, fl, u * 5.5f), f.nom.ToUpper(), StyleUI.Texte(4.4f, StyleUI.A(StyleUI.Creme, a), TextAnchor.UpperLeft, false, true));
        fy += u * 5.4f;
        GUI.Label(new Rect(fx, fy, fl, u * 2f), f.age + "  ·  " + f.origine, StyleUI.Texte(1.4f, StyleUI.A(StyleUI.Creme, 0.6f * a), TextAnchor.UpperLeft));
        fy += u * 2.8f;
        GUIStyle corps = StyleUI.Texte(1.45f, StyleUI.A(StyleUI.Creme, 0.85f * a), TextAnchor.UpperLeft, false, false, true);
        GUIStyle etiquette = StyleUI.Texte(1.15f, StyleUI.A(StyleUI.Or, 0.8f * a), TextAnchor.UpperLeft, true);
        GUI.Label(new Rect(fx, fy, fl, u * 2f), "PERSONNALITE", etiquette);
        fy += u * 1.8f;
        float hp = corps.CalcHeight(new GUIContent(f.personnalite), fl);
        GUI.Label(new Rect(fx, fy, fl, hp), f.personnalite, corps);
        fy += hp + u * 1.2f;
        if (ok)
        {
            GUI.Label(new Rect(fx, fy, fl, u * 2f), "SON HISTOIRE", etiquette);
            fy += u * 1.8f;
            float hh = corps.CalcHeight(new GUIContent(f.histoire), fl);
            GUI.Label(new Rect(fx, fy, fl, hh), f.histoire, corps);
            fy += hh + u * 1.2f;
            // la phrase typique en derja
            GUIStyle q = StyleUI.Texte(1.6f, StyleUI.A(StyleUI.Creme, a), TextAnchor.UpperLeft, false, false, true);
            q.fontStyle = FontStyle.Italic;
            float hq = q.CalcHeight(new GUIContent("« " + f.phrase + " »"), fl - u * 2f) + u * 1.6f;
            Rect rq = new Rect(fx, fy, fl, hq);
            StyleUI.Panneau(rq, StyleUI.A(f.theme, 0.16f * a));
            StyleUI.Rectangle(new Rect(rq.x, rq.y + u * 0.5f, u * 0.3f, rq.height - u), f.theme);
            GUI.Label(new Rect(rq.x + u * 1.3f, rq.y + u * 0.8f, fl - u * 2f, hq), "« " + f.phrase + " »", q);
            fy += hq + u * 1.2f;
            // l'atout
            GUI.Label(new Rect(fx, fy, fl, u * 2f), "ATOUT : " + f.atoutNom, etiquette);
            fy += u * 1.8f;
            GUI.Label(new Rect(fx, fy, fl, u * 3.6f), f.atoutTexte, corps);
        }
        else
        {
            GUI.Label(new Rect(fx, fy, fl, u * 2f), "POUR LE DEBLOQUER", etiquette);
            fy += u * 2f;
            GUI.Label(new Rect(fx, fy, fl, u * 3.5f), f.Condition, StyleUI.Texte(1.8f, StyleUI.A(StyleUI.Creme, a), TextAnchor.UpperLeft, true, false, true));
            fy += u * 3.6f;
            StyleUI.Barre(new Rect(fx, fy, fl, u * 1.2f), f.Progression, f.theme);
            fy += u * 1.7f;
            GUI.Label(new Rect(fx, fy, fl, u * 2f), f.TexteProgression, StyleUI.Texte(1.3f, StyleUI.A(StyleUI.Creme, 0.7f), TextAnchor.UpperLeft));
            fy += u * 3f;
            GUI.Label(new Rect(fx, fy, fl, u * 2f), "ATOUT : " + f.atoutNom, etiquette);
            fy += u * 1.8f;
            GUI.Label(new Rect(fx, fy, fl, u * 3.6f), f.atoutTexte + "\nSon histoire et sa phrase se devoilent au deblocage.", corps);
        }

        // boutons sous la fiche
        float by = rf.yMax + u * 1f;
        bool choisi = Heros.Choisi == f;
        string tb = !ok ? "VERROUILLE" : (choisi ? "✔  AU VOLANT" : "CHOISIR  [Entree]");
        if (StyleUI.BoutonAction(new Rect(rf.x, by, lf * 0.5f, u * 4.6f), "choisir", tb, ok ? (choisi ? StyleUI.Vert * 0.8f : StyleUI.Rouge) : new Color(0.3f, 0.3f, 0.32f), ok && !choisi))
            ChoisirHeros(f);
        if (ok)
        {
            string[] noms = { "ATTENTE", "MARCHE", "VICTOIRE", "DEFAITE", "REACTION" };
            HerosVivant.Anim[] anims = { HerosVivant.Anim.Attente, HerosVivant.Anim.Marche, HerosVivant.Anim.Victoire, HerosVivant.Anim.Defaite, HerosVivant.Anim.Reaction };
            float lb = (lf * 0.5f - u * 1.2f) / 3f, hb = u * 2.1f;
            for (int i = 0; i < noms.Length; i++)
            {
                Rect rb = new Rect(rf.x + lf * 0.5f + u * 1.2f + (i % 3) * (lb + u * 0.3f) - u * 0.6f, by + (i / 3) * (hb + u * 0.4f), lb, hb);
                if (StyleUI.BoutonPetit(rb, "anim" + i, noms[i], f.theme))
                    Decor.JouerAnim(anims[i], anims[i] == HerosVivant.Anim.Reaction ? 0.8f : 3.2f);
            }
            if (StyleUI.BoutonPetit(new Rect(rf.x + lf * 0.5f + u * 1.2f + 2f * (lb + u * 0.3f) - u * 0.6f, by + hb + u * 0.4f, lb, hb), "revoir", "CINEMATIQUE", StyleUI.Or))
            {
                presentationDepuisGalerie = true;
                AllerA(Ecran.Presentation);
                Decor.Presentation(f);
            }
        }

        // ---- les cartes (en bas)
        CartesGalerie(hautCartes);

        // bulle quand le personnage parle
        string dire = Time.unscaledTime - debutDecorDire < 4.5f ? decorDire : (Decor.TempsDireStudio < 4.5f ? Decor.DireStudio : "");
        float td = Time.unscaledTime - debutDecorDire < 4.5f ? Time.unscaledTime - debutDecorDire : Decor.TempsDireStudio;
        HerosVivant hv = Decor.HerosFocus;
        Camera c = CameraJeu.Principale != null ? CameraJeu.Principale : Camera.main;
        if (!string.IsNullOrEmpty(dire) && hv != null && c != null && !hv.Silhouette)
        {
            Vector3 sp = c.WorldToScreenPoint(hv.PointAuDessus);
            Vector2 pointe = new Vector2(sp.x, H - sp.y);
            float lb = Mathf.Min(32f * u, W * 0.3f);
            Rect r = new Rect(Mathf.Clamp(pointe.x + u * 2f, rf.xMax + u * 2f, W - lb - u * 2f), Mathf.Max(u * 11f, pointe.y - u * 10f), lb, u * 8.5f);
            StyleUI.Bulle(r, f.nom, "« " + StyleUI.Machine(dire, td) + " »", f.theme, pointe);
        }

        // glisser la souris sur le personnage : il tourne
        Event e = Event.current;
        if (e.type == EventType.MouseDrag && e.button == 0 && e.mousePosition.x > rf.xMax && e.mousePosition.y < H - hautCartes - u * 4f)
        {
            Decor.Tourner(e.delta.x);
            e.Use();
        }
        GUI.Label(new Rect(0, H - u * 2.5f, W, u * 2.4f), "◀ ▶ : changer   ·   glisse la souris : faire tourner   ·   ENTREE : choisir   ·   ECHAP : retour",
                  StyleUI.Texte(1.25f, StyleUI.A(StyleUI.Creme, 0.6f), TextAnchor.MiddleCenter));
        MessageMenu(new Rect(W * 0.36f, u * 5f, W * 0.4f, u * 3f));
    }

    int dernierFocus = -1;
    float changementFocus;

    void CartesGalerie(float hc)
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        int n = Heros.Tous.Count;
        float ec = u * 1.2f;
        float lc = hc / 1.32f;
        float total = n * lc + (n - 1) * ec;
        float x0 = (W - total) / 2f, y0 = H - hc - u * 3.6f;
        for (int i = 0; i < n; i++)
        {
            Heros.Fiche f = Heros.Tous[i];
            bool ok = Heros.Debloque(f), focus = i == focusGalerie, choisi = Heros.Choisi == f;
            float entree = Apparition(0.05f * i, 0.45f);
            Rect r = new Rect(x0 + i * (lc + ec), y0 + (1f - entree) * u * 8f, lc, hc);
            bool dessus = r.Contains(Event.current.mousePosition);
            float s = StyleUI.Survol("carte" + i, dessus || focus);
            r.y -= s * u * 1.6f;
            StyleUI.Panneau(new Rect(r.x + u * 0.4f, r.y + u * 0.6f, r.width, r.height), StyleUI.A(Color.black, 0.4f));
            StyleUI.Panneau(r, StyleUI.A(Color.Lerp(new Color(0.07f, 0.08f, 0.12f), ok ? f.theme : new Color(0.3f, 0.1f, 0.08f), 0.18f + s * 0.12f), 0.95f));
            // portrait
            Rect rp = new Rect(r.x + u * 0.7f, r.y + u * 0.7f, r.width - u * 1.4f, r.width - u * 1.4f);
            Texture p = DecorMenu.Portrait(f, !ok);
            if (p != null) StyleUI.Image(rp, p, ok ? Color.white : new Color(0.55f, 0.55f, 0.6f));
            else StyleUI.Panneau(rp, StyleUI.A(Color.black, 0.5f));
            if (!ok)
            {
                // cadenas
                Rect rl = new Rect(rp.center.x - u * 2f, rp.center.y - u * 1.4f, u * 4f, u * 3.4f);
                StyleUI.Panneau(rl, StyleUI.A(StyleUI.Ocre, 0.9f));
                StyleUI.Cadre(new Rect(rl.x + u * 0.8f, rl.y - u * 2f, u * 2.4f, u * 3.2f), StyleUI.A(StyleUI.Ocre, 0.9f));
                GUI.Label(new Rect(rp.x, rp.yMax - u * 2.6f, rp.width, u * 2.4f), "?", StyleUI.Texte(2f, StyleUI.A(StyleUI.Creme, 0.5f), TextAnchor.MiddleCenter, true));
            }
            if (choisi)
            {
                Rect rc = new Rect(rp.x + u * 0.5f, rp.y + u * 0.5f, u * 9f, u * 2.2f);
                StyleUI.Panneau(rc, StyleUI.Vert * 0.85f);
                GUI.Label(rc, "AU VOLANT", StyleUI.Texte(1.1f, StyleUI.Nuit, TextAnchor.MiddleCenter, true));
            }
            float ty = rp.yMax + u * 0.6f;
            GUI.Label(new Rect(r.x + u * 0.8f, ty, r.width - u * 1.6f, u * 2.6f), f.nom, StyleUI.Texte(1.6f, ok ? StyleUI.Creme : StyleUI.A(StyleUI.Creme, 0.55f), TextAnchor.UpperLeft, false, true));
            ty += u * 2.5f;
            if (ok) GUI.Label(new Rect(r.x + u * 0.8f, ty, r.width - u * 1.6f, u * 2f), f.atoutNom, StyleUI.Texte(1.05f, f.theme, TextAnchor.UpperLeft, true));
            else
            {
                StyleUI.Barre(new Rect(r.x + u * 0.8f, ty + u * 0.3f, r.width - u * 1.6f, u * 0.8f), f.Progression, f.theme);
                GUI.Label(new Rect(r.x + u * 0.8f, ty + u * 1.3f, r.width - u * 1.6f, u * 2f), f.TexteProgression, StyleUI.Texte(1f, StyleUI.A(StyleUI.Creme, 0.6f), TextAnchor.UpperLeft));
            }
            if (focus) StyleUI.Cadre(r, StyleUI.Or);
            else if (dessus) StyleUI.Cadre(r, StyleUI.A(f.theme, 0.7f));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && focusGalerie != i)
            {
                focusGalerie = i;
                Decor.ChoisirFocus(i);
                SonsJeu.Effet("bip", 0.3f);
            }
        }
    }

    // ------------------------------------------------------------------ PRESENTATION (deblocage)

    void EcranPresentation()
    {
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        Heros.Fiche f = Decor.Presente;
        if (f == null) return;
        float t = Decor.TempsPresentation;

        StyleUI.Image(new Rect(0, 0, W * 0.55f, H), StyleUI.DegradeH, StyleUI.A(StyleUI.Nuit, Mathf.Clamp01(t - 1.4f) * 0.85f));
        StyleUI.Image(new Rect(0, 0, W, H), StyleUI.Vignette, Color.white);
        StyleUI.Rectangle(new Rect(0, 0, W, H), StyleUI.A(Color.black, Mathf.Clamp01(1f - t * 1.5f)));
        // l'eclair au moment ou il apparait
        if (t > 1.3f && t < 1.9f) StyleUI.Rectangle(new Rect(0, 0, W, H), StyleUI.A(Color.white, (1.9f - t) / 0.6f * 0.8f));
        float bande = u * 6f * Mathf.Clamp01(1f - (t - 3f) * 0.5f) + u * 2.6f;
        StyleUI.Rectangle(new Rect(0, 0, W, bande), Color.black);
        StyleUI.Rectangle(new Rect(0, H - bande, W, bande), Color.black);

        float x = W * 0.06f, y = H * 0.16f;
        // "NOUVEAU PERSONNAGE DEBLOQUE"
        float a1 = Mathf.Clamp01((t - 0.3f) * 2f);
        string titre = "NOUVEAU PERSONNAGE DEBLOQUE";
        GUIStyle st = StyleUI.Texte(2.2f, StyleUI.A(StyleUI.Or, a1), TextAnchor.UpperLeft, true);
        StyleUI.Image(new Rect(x - u * 1.2f, y + u * 0.2f, u * 2.2f, u * 2.2f), StyleUI.Etoile, StyleUI.A(StyleUI.Or, a1));
        GUI.Label(new Rect(x + u * 2f, y, W, u * 3f), Espacer(titre, Mathf.Lerp(3f, 1f, a1)), st);
        y += u * 4.5f;

        if (t > 1.5f)
        {
            float a2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 1.5f) / 0.6f));
            GUI.Label(new Rect(x - (1f - a2) * u * 12f, y, W, u * 3f), f.titre, StyleUI.Texte(1.8f, StyleUI.A(f.theme, a2), TextAnchor.UpperLeft, true));
            y += u * 2.6f;
            GUIStyle nom = StyleUI.Texte(8.5f, StyleUI.A(StyleUI.Creme, a2), TextAnchor.UpperLeft, false, true);
            StyleUI.Ombre(new Rect(x - (1f - a2) * u * 20f, y, W, u * 10f), f.nom.ToUpper(), nom, 4f, 0.8f);
            y += u * 9.5f;
            StyleUI.BandeZellige(new Rect(x, y, u * 30f * a2, u * 1.4f), a2);
            y += u * 2.6f;
            GUI.Label(new Rect(x, y, W * 0.4f, u * 2f), f.age + "  ·  " + f.origine, StyleUI.Texte(1.5f, StyleUI.A(StyleUI.Creme, 0.65f * a2), TextAnchor.UpperLeft));
            y += u * 3f;
        }
        if (t > 2.3f)
        {
            float a3 = Mathf.Clamp01((t - 2.3f) * 2f);
            float lq = Mathf.Min(W * 0.4f, 52f * u);
            GUIStyle q = StyleUI.Texte(2f, StyleUI.A(StyleUI.Creme, a3), TextAnchor.UpperLeft, false, false, true);
            q.fontStyle = FontStyle.Italic;
            string ligne = "« " + f.Dire(Heros.Moment.Deblocage) + " »";
            if (string.IsNullOrEmpty(phrasePresentation) || presentationDe != f) { phrasePresentation = ligne; presentationDe = f; }
            float hq = q.CalcHeight(new GUIContent(phrasePresentation), lq - u * 3f) + u * 2f;
            Rect rq = new Rect(x, y, lq, hq);
            StyleUI.Panneau(rq, StyleUI.A(StyleUI.Nuit, 0.75f * a3));
            StyleUI.Rectangle(new Rect(rq.x, rq.y + u * 0.6f, u * 0.4f, rq.height - u * 1.2f), StyleUI.A(f.theme, a3));
            GUI.Label(new Rect(rq.x + u * 1.6f, rq.y + u * 1f, lq - u * 3f, hq), StyleUI.Machine(phrasePresentation, t - 2.3f), q);
            y += hq + u * 1.6f;
        }
        if (t > 3.2f)
        {
            float a4 = Mathf.Clamp01((t - 3.2f) * 2f);
            float lq = Mathf.Min(W * 0.4f, 52f * u);
            GUIStyle c = StyleUI.Texte(1.5f, StyleUI.A(StyleUI.Creme, 0.85f * a4), TextAnchor.UpperLeft, false, false, true);
            GUI.Label(new Rect(x, y, lq, u * 4f), f.personnalite, c);
            y += c.CalcHeight(new GUIContent(f.personnalite), lq) + u * 1.2f;
            GUI.Label(new Rect(x, y, lq, u * 2f), "ATOUT : " + f.atoutNom, StyleUI.Texte(1.3f, StyleUI.A(StyleUI.Or, a4), TextAnchor.UpperLeft, true));
            y += u * 2f;
            GUI.Label(new Rect(x, y, lq, u * 3.4f), f.atoutTexte, c);
            y += u * 4.4f;
        }
        if (t > 3.8f)
        {
            float a5 = Apparition(0f, 0.01f) * Mathf.Clamp01((t - 3.8f) * 3f);
            Color av = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a5);
            if (StyleUI.BoutonAction(new Rect(x, y, u * 22f, u * 5.2f), "lechoisir", "LE CHOISIR  [Entree]", StyleUI.Rouge))
                FinPresentation(true);
            if (StyleUI.BoutonPetit(new Rect(x + u * 23.5f, y + u * 0.8f, u * 16f, u * 3.6f), "plustard", "PLUS TARD  [Echap]", StyleUI.Creme))
                FinPresentation(false);
            GUI.color = av;
            int reste = Heros.APresenter().Count - 1;
            if (reste > 0)
                GUI.Label(new Rect(x, y + u * 6f, W, u * 2f), "+ " + reste + " autre(s) personnage(s) a decouvrir", StyleUI.Texte(1.3f, StyleUI.A(StyleUI.Creme, 0.6f), TextAnchor.UpperLeft));
        }
    }

    string phrasePresentation;
    Heros.Fiche presentationDe;

    static string Espacer(string t, float espaces)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(espaces), 0, 3);
        if (n == 0) return t;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        string sep = new string(' ', n);
        foreach (char c in t) { sb.Append(c); if (c != ' ') sb.Append(sep); }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ Pendant la mission : le personnage parle

    void DireHeros(Heros.Moment m, float delai = 0f)
    {
        string t = Heros.Choisi.Dire(m);
        if (string.IsNullOrEmpty(t)) return;
        ligneHeros = t;
        momentLigne = m;
        debutLigneHeros = Time.time + delai;
        finLigneHeros = debutLigneHeros + Mathf.Clamp(2.6f + t.Length * 0.045f, 3f, 5.5f);
    }

    // Detecte le debut et la fin des poursuites (appele dans Update pendant la course)
    void SurveillerPoursuites()
    {
        int p = PoliceChasseur.PoursuitesEnCours;
        if (p > 0 && poursuitesAvant == 0 && Time.time > prochaineLignePoursuite)
        {
            DireHeros(Heros.Moment.Poursuite, 1.2f);
            prochaineLignePoursuite = Time.time + 15f;
        }
        else if (p == 0 && poursuitesAvant > 0 && !PoliceChasseur.Arrestation)
            DireHeros(Heros.Moment.Semee, 0.5f);
        poursuitesAvant = p;
    }

    // Le bandeau avec le portrait (en bas a gauche)
    void DessinerRepliqueHeros()
    {
        if (string.IsNullOrEmpty(ligneHeros) || Time.time < debutLigneHeros || Time.time > finLigneHeros) return;
        float u = StyleUI.Unite, H = Screen.height;
        Heros.Fiche f = Heros.Choisi;
        float t = Time.time - debutLigneHeros;
        float a = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((finLigneHeros - Time.time) / 0.4f);
        float l = Mathf.Min(Screen.width * 0.42f, 58f * u), h = 9f * u;
        // au-dessus des sous-titres de l'ami bavard (en bas a gauche, entre H-102 et H-44) pour ne jamais les cacher
        Rect r = new Rect(u * 2f - (1f - a) * u * 6f, H - h - 116f, l, h);
        Color av = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.82f));
        StyleUI.Rectangle(new Rect(r.x, r.y + u, u * 0.4f, r.height - u * 2f), f.theme);
        Texture p = DecorMenu.Portrait(f);
        float tp = h - u * 1.6f;
        float tx = r.x + u * 1.4f;
        if (p != null) { StyleUI.Image(new Rect(tx, r.y + u * 0.8f, tp, tp), p, Color.white); tx += tp + u * 1.2f; }
        GUI.Label(new Rect(tx, r.y + u * 0.9f, l, u * 2f), f.nom.ToUpper(), StyleUI.Texte(1.4f, f.theme, TextAnchor.UpperLeft, true));
        GUIStyle s = StyleUI.Texte(1.9f, StyleUI.Creme, TextAnchor.UpperLeft, false, false, true);
        s.fontStyle = FontStyle.Italic;
        GUI.Label(new Rect(tx, r.y + u * 3f, r.xMax - tx - u, h - u * 3.4f), "« " + StyleUI.Machine(ligneHeros, t) + " »", s);
        GUI.color = av;
    }

    // ------------------------------------------------------------------ Ecran des resultats : le personnage et les deblocages

    void ResultatsHeros(Rect panneau)
    {
        float u = StyleUI.Unite;
        Heros.Fiche f = Heros.Choisi;
        // le personnage en 3D (victoire ou defaite) a gauche du panneau
        Texture v = null;
        try { v = Decor.Vitrine(f, !ratee); } catch (System.Exception e) { Debug.LogException(e); }
        float lv = Mathf.Min(panneau.x - u * 3f, panneau.height * 0.75f);
        if (v != null && lv > u * 12f)
        {
            Rect rv = new Rect(panneau.x - lv - u * 1.5f, panneau.y, lv, lv);
            StyleUI.Image(rv, v, Color.white);
            StyleUI.Cadre(rv, StyleUI.A(f.theme, 0.9f));
            Rect rn = new Rect(rv.x, rv.yMax + u * 0.6f, lv, panneau.yMax - rv.yMax - u * 0.6f);
            StyleUI.Panneau(rn, StyleUI.A(StyleUI.Nuit, 0.85f));
            GUI.Label(new Rect(rn.x + u, rn.y + u * 0.6f, rn.width - u * 2f, u * 2f), f.nom.ToUpper(), StyleUI.Texte(1.4f, f.theme, TextAnchor.UpperLeft, true));
            GUIStyle s = StyleUI.Texte(1.5f, StyleUI.Creme, TextAnchor.UpperLeft, false, false, true);
            s.fontStyle = FontStyle.Italic;
            if (string.IsNullOrEmpty(ligneResultat)) ligneResultat = f.Dire(ratee ? Heros.Moment.Defaite : Heros.Moment.Victoire);
            GUI.Label(new Rect(rn.x + u, rn.y + u * 2.6f, rn.width - u * 2f, rn.height - u * 3f), "« " + ligneResultat + " »", s);
        }
        // les personnages debloques par cette livraison
        if (nouveauxIci.Count > 0)
        {
            float p = 0.85f + Mathf.Sin(Time.unscaledTime * 4f) * 0.15f;
            string noms = "";
            foreach (Heros.Fiche n in nouveauxIci) noms += (noms == "" ? "" : ", ") + n.nom;
            Rect rb = new Rect(panneau.x, panneau.y - u * 6.2f, panneau.width, u * 5f);
            StyleUI.Panneau(rb, StyleUI.A(StyleUI.Or, p));
            StyleUI.Image(new Rect(rb.x + u, rb.y + u, u * 3f, u * 3f), StyleUI.Etoile, StyleUI.Rouge);
            GUI.Label(new Rect(rb.x + u * 5f, rb.y, rb.width - u * 6f, rb.height), "NOUVEAU PERSONNAGE DEBLOQUE : " + noms.ToUpper() + "\n<size=" + Mathf.RoundToInt(1.3f * u) + ">Retourne au menu pour le decouvrir !</size>",
                      StyleUI.Texte(1.8f, StyleUI.Nuit, TextAnchor.MiddleLeft, true));
        }
    }

    string ligneResultat = "";
}
