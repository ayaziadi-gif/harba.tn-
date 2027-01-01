using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - le STYLE de l'interface (menu, galerie, deblocage, resultats)
// Palette tunisienne : bleu de Sidi Bou Said, blanc chaux, rouge chechia, ocre, terre cuite, or.
// Panneaux arrondis, degrades, vignette, motif de zellige (etoile a 8 branches) fait par le code,
// police moderne (Bahnschrift / Segoe UI de Windows), boutons animes au survol.
public static class StyleUI
{
    // ------------------------------------------------------------------ Palette

    public static readonly Color Bleu = new Color(0.05f, 0.38f, 0.66f);
    public static readonly Color BleuClair = new Color(0.30f, 0.62f, 0.90f);
    public static readonly Color Creme = new Color(0.98f, 0.95f, 0.88f);
    public static readonly Color Rouge = new Color(0.80f, 0.12f, 0.15f);
    public static readonly Color Ocre = new Color(0.88f, 0.62f, 0.26f);
    public static readonly Color TerreCuite = new Color(0.72f, 0.36f, 0.20f);
    public static readonly Color Or = new Color(1.00f, 0.80f, 0.32f);
    public static readonly Color Nuit = new Color(0.035f, 0.045f, 0.08f);
    public static readonly Color Vert = new Color(0.25f, 0.75f, 0.45f);

    public static Color A(Color c, float a) { c.a = a; return c; }

    // ------------------------------------------------------------------ Police

    static Font police, policeTitre;
    static bool policeCherchee;

    public static Font Police
    {
        get
        {
            Chercher();
            return police;
        }
    }

    public static Font PoliceTitre
    {
        get
        {
            Chercher();
            return policeTitre != null ? policeTitre : police;
        }
    }

    static void Chercher()
    {
        if (policeCherchee) return;
        policeCherchee = true;
        try
        {
            string[] dispo = Font.GetOSInstalledFontNames();
            List<string> l = new List<string>(dispo);
            foreach (string n in new[] { "Bahnschrift", "Segoe UI", "Helvetica Neue", "Arial" })
                if (l.Contains(n)) { police = Font.CreateDynamicFontFromOSFont(n, 32); break; }
            foreach (string n in new[] { "Bahnschrift SemiBold Condensed", "Bahnschrift Condensed", "Impact", "Segoe UI Black", "Arial Black" })
                if (l.Contains(n)) { policeTitre = Font.CreateDynamicFontFromOSFont(n, 64); break; }
        }
        catch (System.Exception e) { Debug.LogWarning("Police du menu : " + e.Message); }
    }

    // Un style de texte (taille relative a la hauteur de l'ecran : 1 = 1/100 de la hauteur)
    // Les petits textes (descriptions, etiquettes, aide) sont agrandis de 30 % et jamais sous 14 px :
    // ils restent lisibles meme dans une petite fenetre Game de Unity.
    public static GUIStyle Texte(float taille, Color c, TextAnchor a = TextAnchor.UpperLeft, bool gras = false, bool titre = false, bool wrap = false)
    {
        float px = taille * Unite;
        if (taille < 2.4f) px *= 1.3f;
        return Fabriquer(Mathf.Max(14, Mathf.RoundToInt(px)), c, a, gras, titre, wrap);
    }

    // Le texte des boutons : sa taille suit la hauteur du bouton (pour ne pas deborder)
    static GUIStyle TexteBouton(float taille, Color c, TextAnchor a = TextAnchor.UpperLeft, bool gras = false, bool titre = false, bool wrap = false)
    {
        return Fabriquer(Mathf.Max(13, Mathf.RoundToInt(taille * Unite)), c, a, gras, titre, wrap);
    }

    static GUIStyle Fabriquer(int taillePx, Color c, TextAnchor a, bool gras, bool titre, bool wrap)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label);
        Font f = titre ? PoliceTitre : Police;
        if (f != null) s.font = f;
        s.fontSize = taillePx;
        s.fontStyle = gras && !titre ? FontStyle.Bold : FontStyle.Normal;
        s.alignment = a;
        s.wordWrap = wrap;
        s.richText = true;
        s.clipping = TextClipping.Overflow;
        s.normal.textColor = c;
        s.padding = new RectOffset(0, 0, 0, 0);
        s.margin = new RectOffset(0, 0, 0, 0);
        return s;
    }

    // 1 % de la hauteur de l'ecran (tout l'interface s'adapte a la taille de la fenetre)
    public static float Unite { get { return Mathf.Max(6f, Mathf.Min(Screen.height, Screen.width * 0.6f) / 100f); } }

    // ------------------------------------------------------------------ Textures

    static Texture2D arrondi, contour, vignette, lueur, zellige, degradeH, degradeV, etoile;

    public static Texture2D Arrondi { get { if (arrondi == null) arrondi = CreerArrondi(48, 16, false); return arrondi; } }
    public static Texture2D Contour { get { if (contour == null) contour = CreerArrondi(48, 16, true); return contour; } }
    public static Texture2D Vignette { get { if (vignette == null) vignette = CreerVignette(128); return vignette; } }
    public static Texture2D Lueur { get { if (lueur == null) lueur = CreerLueur(64); return lueur; } }
    public static Texture2D Zellige { get { if (zellige == null) zellige = CreerZellige(96); return zellige; } }
    public static Texture2D Etoile { get { if (etoile == null) etoile = CreerEtoile(64); return etoile; } }
    // degrade horizontal : opaque a gauche, transparent a droite
    public static Texture2D DegradeH { get { if (degradeH == null) degradeH = CreerDegrade(128, true); return degradeH; } }
    // degrade vertical : transparent en haut, opaque en bas
    public static Texture2D DegradeV { get { if (degradeV == null) degradeV = CreerDegrade(128, false); return degradeV; } }

    static Texture2D Nouvelle(int l, int h)
    {
        Texture2D t = new Texture2D(l, h, TextureFormat.RGBA32, false);
        t.hideFlags = HideFlags.DontSave;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    static Texture2D CreerArrondi(int n, int rayon, bool seulementBord)
    {
        Texture2D t = Nouvelle(n, n);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, rayon, n - rayon), cy = Mathf.Clamp(y + 0.5f, rayon, n - rayon);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(rayon - d + 0.5f);
                if (seulementBord) a *= Mathf.Clamp01(d - (rayon - 2.5f) + 0.5f);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D CreerVignette(int n)
    {
        Texture2D t = Nouvelle(n, n);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                px[y * n + x] = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 0.85f, (d - 0.55f) / 0.75f));
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D CreerLueur(int n)
    {
        Texture2D t = Nouvelle(n, n);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                px[y * n + x] = new Color(1f, 1f, 1f, a * a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D CreerDegrade(int n, bool horizontal)
    {
        Texture2D t = Nouvelle(horizontal ? n : 1, horizontal ? 1 : n);
        for (int i = 0; i < n; i++)
        {
            float u = (i + 0.5f) / n;
            float a = horizontal ? 1f - Mathf.SmoothStep(0f, 1f, u) : Mathf.SmoothStep(0f, 1f, 1f - u);
            if (horizontal) t.SetPixel(i, 0, new Color(1f, 1f, 1f, a));
            else t.SetPixel(0, i, new Color(1f, 1f, 1f, a));
        }
        t.Apply();
        return t;
    }

    // Etoile a 8 branches (pour les decorations et les "debloque")
    static Texture2D CreerEtoile(int n)
    {
        Texture2D t = Nouvelle(n, n);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float s1 = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                float s2 = (Mathf.Abs(dx) + Mathf.Abs(dy)) / 1.4142f;
                float d = Mathf.Min(s1, s2);
                float a = Mathf.Clamp01((0.72f - d) * n * 0.5f);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    // Le ZELLIGE : carreau qui se repete, etoile bleue a 8 branches sur fond blanc,
    // contour ocre, coeur jaune, et des quarts d'etoiles vertes dans les coins.
    static Texture2D CreerZellige(int n)
    {
        Texture2D t = Nouvelle(n, n);
        t.wrapMode = TextureWrapMode.Repeat;
        Color fond = new Color(0.97f, 0.95f, 0.89f), bleu = new Color(0.07f, 0.33f, 0.62f), ocre = new Color(0.80f, 0.55f, 0.20f);
        Color jaune = new Color(0.95f, 0.78f, 0.25f), vert = new Color(0.12f, 0.50f, 0.40f), rouge = new Color(0.72f, 0.15f, 0.15f);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Etoile8(dx, dy);
                // coins (le centre de la tuile voisine)
                float cx = dx - Mathf.Sign(dx), cy = dy - Mathf.Sign(dy);
                float dc = Etoile8(cx, cy);
                Color c = fond;
                if (dc < 0.42f) c = vert;
                if (dc < 0.2f) c = rouge;
                if (d < 0.66f) c = ocre;
                if (d < 0.6f) c = bleu;
                if (d < 0.3f) c = fond;
                if (d < 0.2f) c = jaune;
                // joints entre les carreaux
                if (Mathf.Abs(d - 0.66f) < 0.012f || Mathf.Abs(dc - 0.42f) < 0.012f) c = Color.Lerp(c, Color.white, 0.6f);
                px[y * n + x] = c;
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static float Etoile8(float x, float y)
    {
        float s1 = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
        float s2 = (Mathf.Abs(x) + Mathf.Abs(y)) / 1.4142f;
        return Mathf.Min(s1, s2);
    }

    // ------------------------------------------------------------------ Dessin

    static GUIStyle styleArrondi, styleContour;

    public static void Rectangle(Rect r, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color a = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = a;
    }

    public static void Image(Rect r, Texture t, Color c, ScaleMode mode = ScaleMode.StretchToFill)
    {
        if (t == null || Event.current.type != EventType.Repaint) return;
        Color a = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, t, mode, true);
        GUI.color = a;
    }

    public static void Panneau(Rect r, Color c, float rayon = 1.2f)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (styleArrondi == null || styleArrondi.normal.background == null)
            styleArrondi = new GUIStyle { normal = { background = Arrondi }, border = new RectOffset(16, 16, 16, 16) };
        Color a = GUI.color;
        GUI.color = c;
        styleArrondi.Draw(r, GUIContent.none, false, false, false, false);
        GUI.color = a;
    }

    public static void Cadre(Rect r, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (styleContour == null || styleContour.normal.background == null)
            styleContour = new GUIStyle { normal = { background = Contour }, border = new RectOffset(16, 16, 16, 16) };
        Color a = GUI.color;
        GUI.color = c;
        styleContour.Draw(r, GUIContent.none, false, false, false, false);
        GUI.color = a;
    }

    // Une bande de zellige (le motif se repete)
    public static void BandeZellige(Rect r, float alpha = 1f, float decalage = 0f)
    {
        if (Event.current.type != EventType.Repaint) return;
        float n = Mathf.Max(1f, r.height);
        Color a = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTextureWithTexCoords(r, Zellige, new Rect(decalage, 0f, r.width / n, r.height / n));
        GUI.color = a;
    }

    // Un texte place entre deux pixels devient flou ou "casse" : on le cale toujours sur des pixels entiers.
    public static Rect Net(Rect r)
    {
        return new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));
    }

    public static void Ombre(Rect r, string t, GUIStyle s, float dist = 2f, float alpha = 0.75f)
    {
        r = Net(r);
        dist = Mathf.Max(1f, Mathf.Round(dist));
        Color c = s.normal.textColor;
        s.normal.textColor = new Color(0f, 0f, 0f, alpha * c.a);
        GUI.Label(new Rect(r.x + dist, r.y + dist, r.width, r.height), t, s);
        s.normal.textColor = c;
        GUI.Label(r, t, s);
    }

    // Texte bien lisible sur n'importe quel fond : contour sombre tout autour + ombre portee
    public static void TexteContour(Rect r, string t, GUIStyle s, float epaisseur = 2f)
    {
        r = Net(r);
        epaisseur = Mathf.Max(1f, Mathf.Round(epaisseur));
        Color c = s.normal.textColor;
        s.normal.textColor = new Color(0f, 0f, 0f, 0.85f * c.a);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    GUI.Label(new Rect(r.x + dx * epaisseur, r.y + dy * epaisseur, r.width, r.height), t, s);
        s.normal.textColor = new Color(0f, 0f, 0f, 0.5f * c.a);
        GUI.Label(new Rect(r.x + epaisseur * 2f, r.y + epaisseur * 2f, r.width, r.height), t, s);
        s.normal.textColor = c;
        GUI.Label(r, t, s);
    }

    // ------------------------------------------------------------------ Boutons animes

    static readonly Dictionary<string, float> survols = new Dictionary<string, float>();

    public static float Survol(string id, bool dessus)
    {
        float v;
        survols.TryGetValue(id, out v);
        if (Event.current.type == EventType.Repaint)
        {
            v = Mathf.MoveTowards(v, dessus ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            survols[id] = v;
        }
        return v;
    }

    // Bouton du menu principal : texte a gauche, barre doree et glissement au survol
    public static bool BoutonMenu(Rect r, string id, string titre, string sous, Color accent, bool actif = true, string badge = null)
    {
        bool dessus = actif && r.Contains(Event.current.mousePosition);
        float s = Survol(id, dessus);
        float u = Unite;
        Rect fond = new Rect(r.x - u * 0.6f, r.y, r.width + u * 0.6f, r.height);
        Panneau(fond, A(Color.Lerp(Nuit, accent, 0.25f), 0.25f + s * 0.55f));
        Rectangle(new Rect(r.x - u * 0.6f, r.y + r.height * 0.18f, u * 0.35f, r.height * 0.64f), A(accent, 0.35f + s * 0.65f));
        float dx = Mathf.Round(s * u * 1.6f);
        GUIStyle t = TexteBouton(r.height * 0.42f / u, actif ? (dessus ? Color.white : A(Creme, 0.95f)) : A(Creme, 0.35f), TextAnchor.MiddleLeft, false, true);
        Rect rt = new Rect(r.x + u * 1.2f + dx, r.y + (string.IsNullOrEmpty(sous) ? 0f : -r.height * 0.14f), r.width, r.height);
        Ombre(rt, titre, t, 1f, 0.7f);
        if (!string.IsNullOrEmpty(sous))
        {
            GUIStyle st = TexteBouton(r.height * 0.25f / u, actif ? A(Color.Lerp(Creme, Color.white, s), 0.8f + s * 0.2f) : A(Creme, 0.35f), TextAnchor.MiddleLeft);
            Ombre(new Rect(r.x + u * 1.25f + dx, r.y + r.height * 0.27f, r.width, r.height), sous, st, 1f, 0.6f);
        }
        if (!string.IsNullOrEmpty(badge))
        {
            GUIStyle b = Texte(1.5f, Nuit, TextAnchor.MiddleCenter, true);
            float lb = b.CalcSize(new GUIContent(badge)).x + u * 1.6f;
            Rect rb = new Rect(r.xMax - lb - u, r.y + (r.height - u * 2.6f) / 2f, lb, u * 2.6f);
            float p = 0.85f + Mathf.Sin(Time.unscaledTime * 5f) * 0.15f;
            Panneau(rb, A(badge.Contains("NOUVEAU") ? Rouge : Or, p));
            b.normal.textColor = badge.Contains("NOUVEAU") ? Creme : Nuit;
            GUI.Label(rb, badge, b);
        }
        if (dessus) Curseur(r);
        return actif && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // Carte de choix (route, niveau, depart...)
    public static bool Carte(Rect r, string id, string titre, string sous, Color accent, bool choisi, bool bloque = false)
    {
        bool dessus = !bloque && r.Contains(Event.current.mousePosition);
        float s = Survol(id, dessus || choisi);
        float u = Unite;
        Rect rr = Net(new Rect(r.x, r.y - s * u * 0.4f, r.width, r.height));
        Panneau(new Rect(rr.x + u * 0.3f, rr.y + u * 0.5f, rr.width, rr.height), A(Color.black, 0.35f));
        Panneau(rr, bloque ? A(new Color(0.12f, 0.12f, 0.14f), 0.85f) : A(Color.Lerp(new Color(0.08f, 0.1f, 0.16f), accent, choisi ? 0.35f : 0.12f + s * 0.1f), 0.92f));
        Rectangle(new Rect(rr.x + u, rr.y, rr.width - u * 2f, u * 0.3f), A(accent, bloque ? 0.25f : 0.5f + s * 0.5f));
        if (choisi) Cadre(rr, A(Or, 0.95f));
        else if (dessus) Cadre(rr, A(accent, 0.6f));
        GUIStyle t = Texte(2.1f, bloque ? A(Creme, 0.4f) : Creme, TextAnchor.UpperLeft, true);
        GUI.Label(new Rect(rr.x + u * 1.2f, rr.y + u * 1.1f, rr.width - u * 2.4f, u * 3f), (choisi ? "<color=#FFCC52>✔</color>  " : "") + titre, t);
        GUIStyle st = Texte(1.45f, A(Creme, bloque ? 0.35f : 0.7f), TextAnchor.UpperLeft, false, false, true);
        GUI.Label(new Rect(rr.x + u * 1.2f, rr.y + u * 3.9f, rr.width - u * 2.4f, rr.height - u * 4.2f), sous, st);
        if (bloque)
        {
            GUIStyle c = Texte(1.6f, A(Ocre, 0.9f), TextAnchor.UpperRight, true);
            GUI.Label(new Rect(rr.x, rr.y + u * 1.1f, rr.width - u * 1.2f, u * 3f), "VERROUILLE", c);
        }
        if (dessus) Curseur(r);
        return !bloque && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // Gros bouton d'action (LANCER, CHOISIR...)
    public static bool BoutonAction(Rect r, string id, string texte, Color c, bool actif = true)
    {
        bool dessus = actif && r.Contains(Event.current.mousePosition);
        float s = Survol(id, dessus);
        float u = Unite;
        float p = actif ? 0.5f + Mathf.Sin(Time.unscaledTime * 3f) * 0.5f : 0f;
        Image(new Rect(r.x - u * 2f, r.y - u * 2f, r.width + u * 4f, r.height + u * 4f), Lueur, A(c, actif ? 0.15f + p * 0.12f + s * 0.25f : 0f));
        Panneau(r, actif ? Color.Lerp(c * 0.85f, c * 1.15f, s) : A(new Color(0.25f, 0.25f, 0.28f), 0.9f));
        Rectangle(new Rect(r.x + u, r.y + r.height - u * 0.35f, r.width - u * 2f, u * 0.2f), A(Color.black, 0.25f));
        Cadre(r, A(Color.white, 0.25f + s * 0.5f));
        GUIStyle t = TexteBouton(r.height * 0.42f / u, actif ? Creme : A(Creme, 0.5f), TextAnchor.MiddleCenter, false, true);
        Ombre(r, texte, t, 2f, 0.5f);
        if (dessus) Curseur(r);
        return actif && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // Petit bouton secondaire
    public static bool BoutonPetit(Rect r, string id, string texte, Color c, bool actif = true)
    {
        bool dessus = actif && r.Contains(Event.current.mousePosition);
        float s = Survol(id, dessus);
        Panneau(r, A(Color.Lerp(Nuit, c, 0.2f + s * 0.4f), actif ? 0.85f : 0.4f));
        Cadre(r, A(c, 0.35f + s * 0.6f));
        GUIStyle t = TexteBouton(r.height * 0.4f / Unite, actif ? Creme : A(Creme, 0.4f), TextAnchor.MiddleCenter, true);
        // (Phase 5) le texte reste dans le bouton : on le reduit s'il est trop long
        float place = r.width - Unite * 1.4f, lt = t.CalcSize(new GUIContent(texte)).x;
        if (lt > place && lt > 1f) t.fontSize = Mathf.Max(9, Mathf.FloorToInt(t.fontSize * place / lt));
        GUI.Label(r, texte, t);
        if (dessus) Curseur(r);
        return actif && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    static void Curseur(Rect r) { }

    // Barre de progression
    public static void Barre(Rect r, float v, Color c)
    {
        Panneau(r, A(Color.black, 0.45f));
        if (v > 0.001f) Panneau(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(v)), r.height), c);
    }

    // Texte qui s'ecrit lettre par lettre
    public static string Machine(string t, float temps, float lettresParSeconde = 38f)
    {
        if (string.IsNullOrEmpty(t)) return "";
        int n = Mathf.Clamp(Mathf.FloorToInt(temps * lettresParSeconde), 0, t.Length);
        return t.Substring(0, n);
    }

    // Bulle de dialogue (avec la petite pointe vers le personnage)
    public static void Bulle(Rect r, string nom, string texte, Color accent, Vector2 pointe)
    {
        float u = Unite;
        Panneau(new Rect(r.x + u * 0.3f, r.y + u * 0.4f, r.width, r.height), A(Color.black, 0.35f));
        Panneau(r, A(Creme, 0.96f));
        Rectangle(new Rect(r.x + u, r.y, u * 6f, u * 0.3f), accent);
        // la pointe : quelques carres qui descendent vers le personnage
        Vector2 base0 = new Vector2(Mathf.Clamp(pointe.x, r.x + u * 2f, r.xMax - u * 2f), r.yMax);
        for (int i = 0; i < 4; i++)
        {
            float k = (i + 1) / 5f;
            Vector2 p = Vector2.Lerp(base0, pointe, k);
            float tl = u * (1.3f - k);
            Rectangle(new Rect(p.x - tl / 2f, p.y - tl / 2f, tl, tl), A(Creme, 0.96f));
        }
        GUIStyle n = Texte(1.45f, accent * 0.8f, TextAnchor.UpperLeft, true);
        GUI.Label(new Rect(r.x + u * 1.2f, r.y + u * 0.8f, r.width - u * 2.4f, u * 2f), nom, n);
        GUIStyle t = Texte(1.9f, new Color(0.1f, 0.08f, 0.08f), TextAnchor.UpperLeft, false, false, true);
        t.fontStyle = FontStyle.Italic;
        GUI.Label(new Rect(r.x + u * 1.2f, r.y + u * 2.9f, r.width - u * 2.4f, r.height - u * 3.2f), texte, t);
    }
}
