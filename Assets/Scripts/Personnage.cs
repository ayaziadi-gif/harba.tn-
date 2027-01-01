using UnityEngine;

// Contrebande Tunisie - un PERSONNAGE simple en formes (meme style que l'introduction au the)
// Utilise par la nouvelle intro (Zgaw) et par le controle de police (le policier).
// Il sait : marcher vers un point, s'accroupir, lever le bras, tenir un objet dans la main.
// Cree par le code : rien a placer dans la scene.
public class Personnage : MonoBehaviour
{
    public enum Sorte { Chauffeur, Chauffeuse, Policier }

    Transform racine, hancheG, hancheD, epauleG, epauleD;
    public Transform Main { get; private set; }
    public Transform Tete { get; private set; }
    float phase;
    Transform[] ignorer;
    ModeleReel reel;   // le personnage realiste (Mixamo), s'il existe
    public bool Realiste { get { return reel != null; } }   // objets a ne pas prendre pour le sol (la voiture)

    public static Personnage Creer(Sorte sorte, Vector3 position, Quaternion rotation, ApparenceVoiture app, params Transform[] aIgnorer)
    {
        GameObject go = new GameObject(sorte == Sorte.Policier ? "Policier" : "Zgaw");
        Personnage p = go.AddComponent<Personnage>();
        p.ignorer = aIgnorer;
        p.Construire(sorte, app);
        go.transform.SetPositionAndRotation(p.Sol(position), rotation);
        return p;
    }

    // ------------------------------------------------------------------ Mouvements (appeles a chaque image)

    // Marche vers "cible" ; renvoie true quand il est arrive
    public bool MarcherVers(Vector3 cible, float vitesse = 1.6f)
    {
        Vector3 d = cible - transform.position;
        d.y = 0f;
        if (d.magnitude < 0.08f) { Pose(0f, 0f, 0f); return true; }
        if (reel != null) reel.Jouer(ModeleReel.Anim.Marche);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized), 400f * Time.deltaTime);
        transform.position = Sol(transform.position + d.normalized * Mathf.Min(vitesse * Time.deltaTime, d.magnitude));
        float avant = Mathf.Sin(phase);
        phase += Time.deltaTime * 4.5f * vitesse;
        if (Mathf.Sign(avant) != Mathf.Sign(Mathf.Sin(phase))) SonsJeu.Effet("pas", 0.5f, transform.position);
        float a = Mathf.Sin(phase) * 28f;
        hancheG.localRotation = Quaternion.Euler(a, 0f, 0f);
        hancheD.localRotation = Quaternion.Euler(-a, 0f, 0f);
        epauleG.localRotation = Quaternion.Euler(-a * 0.8f, 0f, 0f);
        epauleD.localRotation = Quaternion.Euler(a * 0.8f, 0f, 0f);
        racine.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Cos(phase)) * 0.04f, 0f);
        return false;
    }

    // Le poser a un endroit (sur le sol)
    public void Placer(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(Sol(position), rotation);
    }

    public void Regarder(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized), 300f * Time.deltaTime);
    }

    // accroupi : 0 a 1 ; brasAvant / brasLeve : en degres (bras droit seulement si brasDroitSeul)
    public void Pose(float accroupi, float brasAvant, float brasLeve, bool brasDroitSeul = false)
    {
        if (reel != null)
        {
            if (accroupi > 0.3f) reel.Jouer(ModeleReel.Anim.Ramasser);
            else if (brasAvant > 50f && brasLeve < 1f) reel.Jouer(ModeleReel.Anim.Telephone);
            else reel.Jouer(ModeleReel.Anim.Attente);
        }
        racine.localPosition = new Vector3(0f, -0.38f * accroupi, 0f);
        hancheG.localRotation = Quaternion.Euler(-75f * accroupi, 0f, 0f);
        hancheD.localRotation = Quaternion.Euler(-75f * accroupi, 0f, 0f);
        Quaternion bras = Quaternion.Euler(-(brasAvant + brasLeve), 0f, 0f);
        epauleD.localRotation = bras;
        epauleG.localRotation = brasDroitSeul ? Quaternion.identity : bras;
    }

    // Tenir un objet dans la main droite (la plaque, un telephone...)
    public void Tenir(Transform objet, Vector3 decalage)
    {
        if (objet == null) return;
        objet.SetParent(Main, true);
        if (reel != null) objet.position = Main.position + transform.forward * 0.06f;   // (les os Mixamo ne sont pas orientes pareil)
        else objet.localPosition = decalage;
    }

    Vector3 Sol(Vector3 p)
    {
        RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 4f, Vector3.down, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float meilleur = float.MaxValue, y = p.y;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.attachedRigidbody != null) continue;
            bool aIgnorer = false;
            if (ignorer != null) foreach (Transform t in ignorer) if (t != null && h.transform.IsChildOf(t)) aIgnorer = true;
            if (aIgnorer || h.transform.IsChildOf(transform)) continue;
            if (h.distance < meilleur) { meilleur = h.distance; y = h.point.y; }
        }
        return new Vector3(p.x, y, p.z);
    }

    // ------------------------------------------------------------------ Construction

    void Construire(Sorte sorte, ApparenceVoiture app)
    {
        racine = Pivot(transform, "Corps", Vector3.zero);
        if (sorte != Sorte.Policier)
        {
            // Le personnage choisi dans la galerie (ModeleHeros.cs), avec sa tenue et son visage
            try
            {
                Heros.Look look = Tenues.LookPorte(Heros.Choisi);
                ModeleHeros.Os os = ModeleHeros.ConstruireDebout(racine, look);
                hancheG = os.hancheG; hancheD = os.hancheD; epauleG = os.epauleG; epauleD = os.epauleD;
                Main = os.mainD; Tete = os.tete;
                // le personnage realiste (Mixamo) s'il est dans Resources/Personnages
                reel = ModeleReel.Creer(Heros.Choisi, look, transform);
                if (reel != null)
                {
                    ModeleReel.CacherFormes(racine);
                    if (reel.Main != null) Main = reel.Main;
                    if (reel.Tete != null) Tete = reel.Tete;
                }
                if (os.canne != null) os.canne.gameObject.SetActive(false);   // les mains sont prises (plaque, telephone)
                Transform couffin = os.mainG != null ? os.mainG.Find("Couffin") : null;
                if (couffin != null) couffin.gameObject.SetActive(false);
                return;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                for (int i = racine.childCount - 1; i >= 0; i--) Destroy(racine.GetChild(i).gameObject);
                racine.localScale = Vector3.one;
            }
        }
        Color peau = app != null ? app.couleurPeau : new Color(0.72f, 0.52f, 0.38f);
        Color haut, bas, veste;
        if (sorte == Sorte.Policier) { haut = new Color(0.55f, 0.68f, 0.85f); bas = new Color(0.10f, 0.14f, 0.28f); veste = new Color(0.12f, 0.17f, 0.32f); }
        else if (sorte == Sorte.Chauffeuse && app != null) { haut = app.couleurHaut; bas = app.couleurJean; veste = app.couleurVeste; }
        else if (app != null) { haut = app.couleurChemise; bas = app.couleurPantalon; veste = app.couleurPull; }
        else { haut = new Color(0.78f, 0.84f, 0.92f); bas = new Color(0.2f, 0.2f, 0.26f); veste = new Color(0.35f, 0.3f, 0.26f); }

        Material mPeau = Mat(peau), mHaut = Mat(haut), mBas = Mat(bas), mVeste = Mat(veste);
        Material noir = Mat(new Color(0.05f, 0.05f, 0.05f));
        Material cheveux = Mat(new Color(0.10f, 0.07f, 0.05f));

        hancheG = Pivot(racine, "Hanche G", new Vector3(-0.1f, 0.9f, 0f));
        hancheD = Pivot(racine, "Hanche D", new Vector3(0.1f, 0.9f, 0f));
        foreach (Transform h in new[] { hancheG, hancheD })
        {
            Piece(h, "Jambe", new Vector3(0f, -0.43f, 0f), new Vector3(0.15f, 0.86f, 0.16f), mBas);
            Piece(h, "Chaussure", new Vector3(0f, -0.86f, 0.05f), new Vector3(0.13f, 0.08f, 0.27f), noir);
        }
        Piece(racine, "Bassin", new Vector3(0f, 0.95f, 0f), new Vector3(0.36f, 0.2f, 0.22f), mBas);
        Piece(racine, "Torse", new Vector3(0f, 1.33f, 0f), new Vector3(0.4f, 0.56f, 0.22f), mHaut);
        Piece(racine, "Veste", new Vector3(0f, 1.29f, -0.01f), new Vector3(0.43f, 0.5f, 0.23f), mVeste);
        if (sorte == Sorte.Policier)
        {
            Piece(racine, "Ceinture", new Vector3(0f, 1.06f, 0f), new Vector3(0.44f, 0.06f, 0.26f), noir);
            Piece(racine, "Insigne", new Vector3(-0.1f, 1.42f, 0.125f), new Vector3(0.07f, 0.08f, 0.01f), Mat(new Color(0.9f, 0.75f, 0.2f)));
        }

        epauleG = Pivot(racine, "Epaule G", new Vector3(-0.26f, 1.55f, 0f));
        epauleD = Pivot(racine, "Epaule D", new Vector3(0.26f, 1.55f, 0f));
        foreach (Transform e in new[] { epauleG, epauleD })
        {
            Piece(e, "Bras", new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.6f, 0.11f), sorte == Sorte.Policier ? mHaut : mVeste);
            Piece(e, "Main", new Vector3(0f, -0.64f, 0f), new Vector3(0.1f, 0.1f, 0.1f), mPeau, PrimitiveType.Sphere);
        }
        Main = Pivot(epauleD, "Prise", new Vector3(0f, -0.66f, 0.04f));

        Tete = Pivot(racine, "Tete", new Vector3(0f, 1.62f, 0f));
        Piece(Tete, "Cou", Vector3.zero, new Vector3(0.1f, 0.06f, 0.1f), mPeau, PrimitiveType.Cylinder);
        Piece(Tete, "Visage", new Vector3(0f, 0.15f, 0f), new Vector3(0.23f, 0.27f, 0.23f), mPeau, PrimitiveType.Sphere);
        Piece(Tete, "Yeux", new Vector3(0f, 0.17f, 0.112f), new Vector3(0.11f, 0.02f, 0.01f), noir);
        switch (sorte)
        {
            case Sorte.Policier:
                Piece(Tete, "Casquette", new Vector3(0f, 0.28f, 0f), new Vector3(0.25f, 0.07f, 0.25f), Mat(bas), PrimitiveType.Cylinder);
                Piece(Tete, "Visiere", new Vector3(0f, 0.25f, 0.13f), new Vector3(0.2f, 0.02f, 0.1f), noir);
                Piece(Tete, "Moustache", new Vector3(0f, 0.09f, 0.115f), new Vector3(0.11f, 0.022f, 0.02f), cheveux);
                break;
            case Sorte.Chauffeuse:
                Color f = app != null ? app.couleurFoulard : new Color(0.55f, 0.13f, 0.3f);
                Piece(Tete, "Foulard", new Vector3(0f, 0.16f, -0.02f), new Vector3(0.27f, 0.31f, 0.26f), Mat(f), PrimitiveType.Sphere);
                Piece(Tete, "Visage devant", new Vector3(0f, 0.14f, 0.05f), new Vector3(0.18f, 0.22f, 0.16f), mPeau, PrimitiveType.Sphere);
                break;
            default:
                Piece(Tete, "Cheveux", new Vector3(0f, 0.19f, -0.03f), new Vector3(0.24f, 0.2f, 0.22f), cheveux, PrimitiveType.Sphere);
                Piece(Tete, "Chechia", new Vector3(0f, 0.28f, -0.01f), new Vector3(0.21f, 0.05f, 0.21f), Mat(new Color(0.75f, 0.08f, 0.08f)), PrimitiveType.Cylinder);
                Piece(Tete, "Moustache", new Vector3(0f, 0.09f, 0.115f), new Vector3(0.11f, 0.022f, 0.02f), cheveux);
                break;
        }
    }

    static Transform Pivot(Transform parent, string nom, Vector3 pos)
    {
        Transform t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static Transform Piece(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Collider col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; Destroy(col); }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Material Mat(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        return m;
    }
}
