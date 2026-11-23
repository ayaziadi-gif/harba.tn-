using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - des hommes assis devant le depot qui boivent le the autour du kanoun
// - Hssira (natte) par terre, kanoun en terre cuite avec des braises qui rougeoient
// - Barrade (theiere) sur le feu, plateau avec les petits verres de the
// - 3 hommes assis en tailleur qui boivent de temps en temps
// - 1 homme qui verse le the de haut (comme il faut !)
// - Saluer() : tout le monde leve la main (utilise dans l'introduction)
// Ajoute automatiquement par GenerateurRoutes dans chaque depot.
public class AmbianceThe : MonoBehaviour
{
    class Buveur
    {
        public Transform bras, tete;
        public float phase, periode;
    }

    readonly List<Buveur> buveurs = new List<Buveur>();
    Transform brasVerseur, filet;
    Light braise;
    readonly List<Transform> vapeur = new List<Transform>();
    float finSalut;

    static readonly Color[] habits =
    {
        new Color(0.45f, 0.33f, 0.22f),   // kachabia marron
        new Color(0.82f, 0.78f, 0.68f),   // jebba creme
        new Color(0.32f, 0.33f, 0.36f),   // gris
        new Color(0.22f, 0.27f, 0.40f),   // bleu nuit
    };

    void Start()
    {
        Random.State avant = Random.state;
        Random.InitState(Mathf.RoundToInt(transform.position.z * 13f));
        Construire();
        Random.state = avant;
    }

    public void Saluer(float duree = 2.5f) { finSalut = Time.time + duree; }

    void Construire()
    {
        Material natte = Mat(new Color(0.78f, 0.67f, 0.44f));
        Material natteBord = Mat(new Color(0.55f, 0.30f, 0.18f));
        Material terre = Mat(new Color(0.62f, 0.32f, 0.18f));
        Material braiseMat = Lumineux(new Color(1f, 0.38f, 0.05f), 3f);
        Material metal = Mat(new Color(0.78f, 0.78f, 0.74f));
        Material the = Mat(new Color(0.55f, 0.22f, 0.06f));
        Material verre = Mat(new Color(0.85f, 0.85f, 0.80f));
        Material fumee = Mat(new Color(0.85f, 0.85f, 0.85f));

        // Hssira (natte) et son bord
        Piece(transform, "Hssira", new Vector3(0f, 0.015f, 0f), new Vector3(3.6f, 0.03f, 3.6f), natte);
        Piece(transform, "Bord hssira", new Vector3(0f, 0.012f, 0f), new Vector3(3.8f, 0.024f, 3.8f), natteBord);

        // Kanoun en terre cuite avec les braises
        Piece(transform, "Kanoun pied", new Vector3(0f, 0.1f, 0f), new Vector3(0.36f, 0.1f, 0.36f), terre, PrimitiveType.Cylinder);
        Piece(transform, "Kanoun bol", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.06f, 0.5f), terre, PrimitiveType.Cylinder);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Piece(transform, "Braise", new Vector3(Mathf.Cos(a) * 0.12f, 0.31f, Mathf.Sin(a) * 0.12f),
                  Vector3.one * 0.08f, braiseMat, PrimitiveType.Sphere);
        }
        GameObject l = new GameObject("Lumiere braise");
        l.transform.SetParent(transform, false);
        l.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        braise = l.AddComponent<Light>();
        braise.type = LightType.Point;
        braise.color = new Color(1f, 0.5f, 0.15f);
        braise.range = 3.5f;
        braise.intensity = 2f;

        // Barrade (theiere) sur le kanoun
        Theiere(transform, new Vector3(0f, 0.42f, 0f), metal);
        for (int i = 0; i < 3; i++)
        {
            Transform v = Piece(transform, "Vapeur", new Vector3(0f, 0.6f, 0f), Vector3.one * 0.06f, fumee, PrimitiveType.Sphere);
            vapeur.Add(v);
        }

        // Plateau (sniya) avec les verres
        Vector3 plateau = new Vector3(0.55f, 0.04f, 0.45f);
        Piece(transform, "Sniya", plateau, new Vector3(0.5f, 0.01f, 0.5f), metal, PrimitiveType.Cylinder);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            Vector3 p = plateau + new Vector3(Mathf.Cos(a) * 0.14f, 0.04f, Mathf.Sin(a) * 0.14f);
            Piece(transform, "Verre", p, new Vector3(0.045f, 0.035f, 0.045f), verre, PrimitiveType.Cylinder);
            Piece(transform, "The", p + Vector3.up * 0.005f, new Vector3(0.04f, 0.03f, 0.04f), the, PrimitiveType.Cylinder);
        }

        // Trois hommes assis en tailleur
        float[] angles = { 30f, 150f, 260f };
        for (int k = 0; k < angles.Length; k++)
        {
            Quaternion r = Quaternion.Euler(0f, angles[k], 0f);
            Transform h = new GameObject("Homme assis").transform;
            h.SetParent(transform, false);
            h.localPosition = r * Vector3.forward * 1.15f;
            h.localRotation = Quaternion.LookRotation(-h.localPosition.normalized);
            Buveur b = HommeAssis(h, habits[(k + Random.Range(0, 4)) % habits.Length], verre, the, k);
            b.phase = Random.Range(0f, 10f);
            b.periode = Random.Range(6f, 10f);
            buveurs.Add(b);
        }

        // L'homme qui verse le the, a genoux, theiere levee haut
        Transform vs = new GameObject("Homme qui verse").transform;
        vs.SetParent(transform, false);
        vs.localPosition = new Vector3(-0.15f, 0f, -0.75f);
        vs.localRotation = Quaternion.LookRotation(new Vector3(0.6f, 0f, 1f));
        HommeAssis(vs, habits[(Random.Range(0, 4))], verre, the, 3, true);

        // Collision : les voitures ne passent pas a travers le groupe
        BoxCollider bc = gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.7f, 0f);
        bc.size = new Vector3(3.6f, 1.4f, 3.6f);
    }

    void Theiere(Transform parent, Vector3 pos, Material metal)
    {
        Transform t = new GameObject("Barrade").transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        Piece(t, "Corps", Vector3.zero, new Vector3(0.17f, 0.15f, 0.17f), metal, PrimitiveType.Sphere);
        Piece(t, "Couvercle", new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.02f, 0.08f), metal, PrimitiveType.Cylinder);
        Piece(t, "Bouton", new Vector3(0f, 0.11f, 0f), Vector3.one * 0.025f, metal, PrimitiveType.Sphere);
        Piece(t, "Bec", new Vector3(0.1f, 0.03f, 0f), new Vector3(0.018f, 0.06f, 0.018f), metal, PrimitiveType.Cylinder)
            .localRotation = Quaternion.Euler(0f, 0f, -55f);
        Piece(t, "Anse", new Vector3(-0.09f, 0.04f, 0f), new Vector3(0.02f, 0.1f, 0.06f), metal);
    }

    // Homme assis en tailleur (ou a genoux qui verse le the)
    Buveur HommeAssis(Transform h, Color habit, Material verre, Material the, int numero, bool verseur = false)
    {
        Material robe = Mat(habit);
        Material robeFonce = Mat(habit * 0.75f);
        Material peau = Mat(new Color(0.70f, 0.50f, 0.36f) * Random.Range(0.85f, 1.05f));
        Material noir = Mat(new Color(0.06f, 0.06f, 0.06f));
        Material cheveux = Mat(numero % 2 == 0 ? new Color(0.75f, 0.75f, 0.72f) : new Color(0.10f, 0.08f, 0.06f));
        Material chechia = Mat(new Color(0.72f, 0.08f, 0.08f));

        Buveur b = new Buveur();
        float yAssis = verseur ? 0.28f : 0f;

        // Jambes croisees (ou genoux)
        Piece(h, "Bassin", new Vector3(0f, 0.15f + yAssis, 0f), new Vector3(0.42f, 0.24f, 0.36f), robe);
        if (verseur)
        {
            for (int c = -1; c <= 1; c += 2)
                Piece(h, "Cuisse", new Vector3(c * 0.12f, 0.14f, 0.05f), new Vector3(0.15f, 0.3f, 0.15f), robeFonce);
        }
        else
        {
            Piece(h, "Jambe croisee", new Vector3(0f, 0.08f, 0.22f), new Vector3(0.62f, 0.14f, 0.18f), robeFonce)
                .localRotation = Quaternion.Euler(0f, 12f, 0f);
            Piece(h, "Jambe croisee", new Vector3(0f, 0.12f, 0.25f), new Vector3(0.6f, 0.13f, 0.16f), robe)
                .localRotation = Quaternion.Euler(0f, -12f, 0f);
        }

        // Torse (kachabia / jebba) et capuche dans le dos
        Piece(h, "Torse", new Vector3(0f, 0.55f + yAssis, -0.02f), new Vector3(0.44f, 0.58f, 0.27f), robe);
        Piece(h, "Capuche", new Vector3(0f, 0.72f + yAssis, -0.16f), new Vector3(0.25f, 0.2f, 0.1f), robeFonce);

        // Tete
        Transform tete = new GameObject("Tete").transform;
        tete.SetParent(h, false);
        tete.localPosition = new Vector3(0f, 0.86f + yAssis, 0f);
        Piece(tete, "Visage", new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.26f, 0.22f), peau, PrimitiveType.Sphere);
        Piece(tete, "Cheveux", new Vector3(0f, 0.16f, -0.03f), new Vector3(0.23f, 0.19f, 0.21f), cheveux, PrimitiveType.Sphere);
        if (numero != 1)
            Piece(tete, "Chechia", new Vector3(0f, 0.25f, -0.01f), new Vector3(0.2f, 0.05f, 0.2f), chechia, PrimitiveType.Cylinder);
        Piece(tete, "Moustache", new Vector3(0f, 0.07f, 0.11f), new Vector3(0.1f, 0.02f, 0.02f), cheveux);
        b.tete = tete;

        // Bras gauche pose sur le genou
        Transform bg = new GameObject("Bras G").transform;
        bg.SetParent(h, false);
        bg.localPosition = new Vector3(-0.25f, 0.78f + yAssis, 0f);
        bg.localRotation = Quaternion.Euler(-40f, 0f, 0f);
        Piece(bg, "Manche", new Vector3(0f, -0.25f, 0f), new Vector3(0.12f, 0.5f, 0.12f), robe);
        Piece(bg, "Main", new Vector3(0f, -0.52f, 0f), Vector3.one * 0.09f, peau, PrimitiveType.Sphere);

        // Bras droit : tient le verre (ou la theiere)
        Transform bd = new GameObject("Bras D").transform;
        bd.SetParent(h, false);
        bd.localPosition = new Vector3(0.25f, 0.78f + yAssis, 0f);
        Piece(bd, "Manche", new Vector3(0f, -0.25f, 0f), new Vector3(0.12f, 0.5f, 0.12f), robe);
        Piece(bd, "Main", new Vector3(0f, -0.52f, 0f), Vector3.one * 0.09f, peau, PrimitiveType.Sphere);
        if (verseur)
        {
            Theiere(bd, new Vector3(0f, -0.62f, 0.05f), Mat(new Color(0.78f, 0.78f, 0.74f)));
            brasVerseur = bd;
            // Filet de the qui coule de la theiere vers le verre
            filet = Piece(h, "Filet de the", new Vector3(0.28f, 0.75f, 0.45f), new Vector3(0.012f, 0.5f, 0.012f), the, PrimitiveType.Cylinder);
            Piece(h, "Verre", new Vector3(0.28f, 0.03f, 0.45f), new Vector3(0.045f, 0.035f, 0.045f), verre, PrimitiveType.Cylinder);
        }
        else
        {
            Piece(bd, "Verre", new Vector3(0f, -0.56f, 0.06f), new Vector3(0.045f, 0.035f, 0.045f), verre, PrimitiveType.Cylinder);
            Piece(bd, "The", new Vector3(0f, -0.555f, 0.06f), new Vector3(0.04f, 0.03f, 0.04f), the, PrimitiveType.Cylinder);
        }
        b.bras = bd;
        return b;
    }

    void Update()
    {
        float t = Time.time;
        bool salut = t < finSalut;

        // Les hommes boivent de temps en temps
        foreach (Buveur b in buveurs)
        {
            float cycle = Mathf.Repeat(t + b.phase, b.periode) / b.periode;
            float boit = cycle > 0.8f ? Mathf.Sin((cycle - 0.8f) / 0.2f * Mathf.PI) : 0f;
            float angle = salut ? -165f : Mathf.Lerp(-55f, -125f, boit);
            b.bras.localRotation = Quaternion.Slerp(b.bras.localRotation, Quaternion.Euler(angle, 0f, salut ? 15f : 0f), 6f * Time.deltaTime);
            b.tete.localRotation = Quaternion.Euler(-12f * boit + Mathf.Sin(t * 0.7f + b.phase) * 4f,
                                                    Mathf.Sin(t * 0.4f + b.phase) * 20f, 0f);
        }

        // Le the verse de haut
        if (brasVerseur != null)
        {
            float haut = (Mathf.Sin(t * 1.3f) + 1f) / 2f;
            brasVerseur.localRotation = Quaternion.Euler(-60f - haut * 80f, 0f, -20f);
            if (filet != null) filet.gameObject.SetActive(haut > 0.55f && !salut);
        }

        // Braises qui vacillent
        if (braise != null) braise.intensity = 1.6f + Mathf.PerlinNoise(t * 3f, 0f) * 1.2f;

        // Vapeur de la theiere
        for (int i = 0; i < vapeur.Count; i++)
        {
            float c = Mathf.Repeat(t * 0.5f + i / (float)vapeur.Count, 1f);
            vapeur[i].localPosition = new Vector3(Mathf.Sin(c * 6f + i) * 0.05f, 0.55f + c * 0.6f, 0f);
            vapeur[i].localScale = Vector3.one * Mathf.Lerp(0.04f, 0.16f, c) * (1f - c * 0.6f);
        }
    }

    // ------------------------------------------------------------------ Outils

    static Transform Piece(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat,
                           PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Collider col = go.GetComponent<Collider>();
        col.enabled = false;
        Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.layer = 2;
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

    static Material Lumineux(Color c, float intensite)
    {
        Material m = Mat(c);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensite);
        return m;
    }
}
