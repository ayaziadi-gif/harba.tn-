using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - CONSTRUCTION des personnages en 3D (formes simples, faites par le code)
// Un seul "squelette" pour tous : hanches, genoux, torse, epaules, coudes, tete, mains.
// Chaque personnage a sa tenue (chechia, jebba, sefseri, survetement, veste brodee...),
// ses accessoires (lunettes, chaine, creoles, canne, couffin...) et un VISAGE EXPRESSIF :
// sourcils, paupieres, pupilles, bouche (sourire, rire, moue, surprise).
// - ConstruireDebout : le personnage debout (menu, galerie, intro).
// - ConstruireAssis  : le meme personnage assis au volant du pick-up.
public static class ModeleHeros
{
    // ------------------------------------------------------------------ Squelette et visage

    public class Os
    {
        public Transform racine, torse, tete, epauleG, epauleD, coudeG, coudeD, hancheG, hancheD, genouG, genouD;
        public Transform mainG, mainD, lunettes, canne;
        public Visage visage;
        public Heros.Look look;
    }

    public struct Expression
    {
        public float sourcils;      // -1 = en colere, 0 = normal, 1 = surpris
        public float asymetrie;     // > 0 = sourcil gauche leve (air fier, provocateur)
        public float sourire;       // -1 = triste, 1 = grand sourire
        public float ouverture;     // 0 = bouche fermee, 1 = grande ouverte
        public float yeux;          // 1 = ouverts, 0 = fermes
        public float clin;          // 1 = clin d'oeil (oeil droit ferme)
        public Vector2 regard;      // -1..1

        public static Expression Neutre { get { return new Expression { yeux = 1f }; } }
        public static Expression Fier { get { return new Expression { asymetrie = 1f, sourire = 0.45f, yeux = 0.8f }; } }
        public static Expression Joie { get { return new Expression { sourcils = 0.4f, sourire = 1f, ouverture = 0.35f, yeux = 0.9f }; } }
        public static Expression Rire { get { return new Expression { sourcils = 0.5f, sourire = 1f, ouverture = 0.8f, yeux = 0.25f }; } }
        public static Expression Triste { get { return new Expression { sourcils = -0.3f, asymetrie = 0f, sourire = -1f, ouverture = 0.05f, yeux = 0.6f, regard = new Vector2(0f, -0.8f) }; } }
        public static Expression Surpris { get { return new Expression { sourcils = 1f, sourire = 0f, ouverture = 0.9f, yeux = 1.2f }; } }
        public static Expression Colere { get { return new Expression { sourcils = -1f, sourire = -0.4f, ouverture = 0.2f, yeux = 0.85f }; } }
        public static Expression Clin { get { return new Expression { asymetrie = 0.6f, sourire = 0.8f, yeux = 1f, clin = 1f }; } }

        public static Expression Lerp(Expression a, Expression b, float t)
        {
            return new Expression
            {
                sourcils = Mathf.Lerp(a.sourcils, b.sourcils, t), asymetrie = Mathf.Lerp(a.asymetrie, b.asymetrie, t),
                sourire = Mathf.Lerp(a.sourire, b.sourire, t), ouverture = Mathf.Lerp(a.ouverture, b.ouverture, t),
                yeux = Mathf.Lerp(a.yeux, b.yeux, t), clin = Mathf.Lerp(a.clin, b.clin, t), regard = Vector2.Lerp(a.regard, b.regard, t),
            };
        }
    }

    public class Visage
    {
        public Transform sourcilG, sourcilD, paupiereG, paupiereD, pupilleG, pupilleD;
        public Transform levreHaut, levreBas, interieur, coinG, coinD;
        public float yYeux, zFace, largeurBouche = 0.06f;
        Vector3 pupG0, pupD0, srcG0, srcD0;
        bool pret;

        void Init()
        {
            if (pret) return;
            pret = true;
            if (pupilleG != null) pupG0 = pupilleG.localPosition;
            if (pupilleD != null) pupD0 = pupilleD.localPosition;
            if (sourcilG != null) srcG0 = sourcilG.localPosition;
            if (sourcilD != null) srcD0 = sourcilD.localPosition;
        }

        public void Appliquer(Expression e, float clignement)
        {
            Init();
            float s = e.sourcils;
            // Sourcils : leves (surpris), fronces (colere), un seul leve (fier)
            if (sourcilG != null)
            {
                sourcilG.localPosition = srcG0 + new Vector3(0f, s * 0.012f + Mathf.Max(0f, e.asymetrie) * 0.014f, 0f);
                sourcilG.localRotation = Quaternion.Euler(0f, 0f, -s * 14f + e.asymetrie * 6f);
            }
            if (sourcilD != null)
            {
                sourcilD.localPosition = srcD0 + new Vector3(0f, s * 0.012f - Mathf.Max(0f, e.asymetrie) * 0.004f, 0f);
                sourcilD.localRotation = Quaternion.Euler(0f, 0f, s * 14f - e.asymetrie * 4f);
            }
            // Paupieres (clignement + yeux plisses)
            float ouvertG = Mathf.Clamp01(e.yeux) * (1f - clignement);
            float ouvertD = Mathf.Clamp01(e.yeux) * (1f - clignement) * (1f - Mathf.Clamp01(e.clin));
            Paupiere(paupiereG, ouvertG);
            Paupiere(paupiereD, ouvertD);
            // Pupilles (regard)
            Vector3 r = new Vector3(e.regard.x * 0.008f, e.regard.y * 0.006f, 0f);
            if (pupilleG != null) pupilleG.localPosition = pupG0 + r;
            if (pupilleD != null) pupilleD.localPosition = pupD0 + r;
            // Bouche
            float o = Mathf.Clamp01(e.ouverture);
            float l = largeurBouche * (1f + Mathf.Max(0f, e.sourire) * 0.35f - o * 0.25f);
            float h = 0.004f + o * 0.04f;
            if (interieur != null) { interieur.localScale = new Vector3(l * 0.9f, h + 0.002f, 0.02f); }
            if (levreHaut != null) { levreHaut.localPosition = new Vector3(0f, h * 0.5f, 0.004f); levreHaut.localScale = new Vector3(l, 0.009f, 0.014f); }
            if (levreBas != null)
            {
                levreBas.localPosition = new Vector3(0f, -h * 0.5f - e.sourire * 0.002f, 0.004f);
                levreBas.localScale = new Vector3(l * (0.9f + Mathf.Max(0f, e.sourire) * 0.1f), 0.011f, 0.014f);
            }
            float coin = e.sourire * 32f;
            if (coinG != null)
            {
                coinG.localPosition = new Vector3(-l * 0.5f, e.sourire * 0.004f, 0.004f);
                coinG.localRotation = Quaternion.Euler(0f, 0f, -coin);
            }
            if (coinD != null)
            {
                coinD.localPosition = new Vector3(l * 0.5f, e.sourire * 0.004f + e.asymetrie * 0.003f, 0.004f);
                coinD.localRotation = Quaternion.Euler(0f, 0f, coin);
            }
        }

        void Paupiere(Transform p, float ouvert)
        {
            if (p == null) return;
            float o = Mathf.Clamp01(ouvert);
            // fermee : la paupiere descend et couvre l'oeil
            p.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.15f, o), 1f);
        }
    }

    // ------------------------------------------------------------------ Debout

    // Construit le personnage debout sous "racine" (les pieds sont a la position de la racine)
    public static Os ConstruireDebout(Transform racine, Heros.Look L, bool silhouette = false)
    {
        Atelier a = new Atelier(silhouette);
        Os os = new Os { racine = racine, look = L };
        racine.localScale = Vector3.one * L.taille;
        float lg = L.largeur;
        bool jupe = L.bas == Heros.Bas.JupeLongue || L.bas == Heros.Bas.Fouta;
        bool robe = L.haut == Heros.Haut.Jebba || L.haut == Heros.Haut.Sefseri;

        Material peau = a.Mat(L.peau, 0.35f);
        Material bas = a.Mat(L.couleurBas, L.bas == Heros.Bas.Survetement ? 0.35f : 0.15f);

        // ---------------------------------------------------- Jambes
        os.hancheG = Pivot(racine, "Hanche G", new Vector3(-0.1f, 0.92f, 0f));
        os.hancheD = Pivot(racine, "Hanche D", new Vector3(0.1f, 0.92f, 0f));
        int cote = -1;
        foreach (Transform h in new[] { os.hancheG, os.hancheD })
        {
            bool sarouel = L.bas == Heros.Bas.Sarouel;
            Piece(h, "Cuisse", new Vector3(0f, -0.22f, 0f), sarouel ? new Vector3(0.2f, 0.46f, 0.22f) : new Vector3(0.15f, 0.46f, 0.16f), bas);
            Transform g = Pivot(h, "Genou", new Vector3(0f, -0.45f, 0f));
            if (cote < 0) os.genouG = g; else os.genouD = g;
            Piece(g, "Tibia", new Vector3(0f, -0.2f, 0f), sarouel ? new Vector3(0.16f, 0.42f, 0.17f) : new Vector3(0.13f, 0.42f, 0.14f), bas);
            if (sarouel) Piece(g, "Revers", new Vector3(0f, -0.37f, 0f), new Vector3(0.13f, 0.06f, 0.14f), a.Mat(L.couleurBas * 0.85f));
            if (L.bas == Heros.Bas.Survetement)
            {
                Material b1 = a.Mat(L.haut2), b2 = a.Mat(L.motif);
                Piece(h, "Bande", new Vector3(cote * 0.077f, -0.22f, 0.012f), new Vector3(0.006f, 0.46f, 0.025f), b1);
                Piece(h, "Bande 2", new Vector3(cote * 0.077f, -0.22f, -0.014f), new Vector3(0.006f, 0.46f, 0.02f), b2);
                Piece(g, "Bande", new Vector3(cote * 0.067f, -0.2f, 0.012f), new Vector3(0.006f, 0.42f, 0.025f), b1);
                Piece(g, "Bande 2", new Vector3(cote * 0.067f, -0.2f, -0.014f), new Vector3(0.006f, 0.42f, 0.02f), b2);
            }
            if (L.bas == Heros.Bas.Jean)
            {
                Material c = a.Mat(L.couleurBas * 1.35f + new Color(0.05f, 0.05f, 0.05f));
                Piece(h, "Couture", new Vector3(cote * 0.077f, -0.22f, 0f), new Vector3(0.004f, 0.46f, 0.02f), c);
                Piece(g, "Couture", new Vector3(cote * 0.067f, -0.2f, 0f), new Vector3(0.004f, 0.42f, 0.02f), c);
            }
            Chaussure(a, g, L, peau);
            cote = 1;
        }

        // ---------------------------------------------------- Torse
        os.torse = Pivot(racine, "Torse", new Vector3(0f, 0.95f, 0f));
        Transform t = os.torse;
        Piece(t, "Bassin", new Vector3(0f, 0f, 0f), new Vector3(0.36f, 0.2f, 0.22f), jupe ? a.Mat(L.couleurBas) : bas);
        Material manche1, manche2;   // haut du bras, avant-bras
        Material devant = HautDuCorps(a, t, L, lg, out manche1, out manche2, peau);
        if (L.ventre > 0.1f)
            Piece(t, "Ventre", new Vector3(0f, 0.2f, 0.05f), new Vector3(0.36f * lg, 0.3f, 0.2f + 0.1f * L.ventre), devant, PrimitiveType.Sphere);

        // Ceinture (pantalons)
        if (!jupe && !robe)
        {
            Piece(t, "Ceinture", new Vector3(0f, 0.08f, 0f), new Vector3(0.375f, 0.045f, 0.235f + 0.04f * L.ventre), a.Mat(new Color(0.18f, 0.11f, 0.06f)));
            Piece(t, "Boucle", new Vector3(0f, 0.08f, 0.12f + 0.02f * L.ventre), new Vector3(0.05f, 0.035f, 0.01f), a.Or());
        }

        // Jupe longue / fouta : du bassin jusqu'aux chevilles
        if (jupe)
        {
            Piece(t, "Jupe", new Vector3(0f, -0.42f, 0f), new Vector3(0.44f * lg, 0.45f, 0.33f), a.Mat(L.couleurBas), PrimitiveType.Cylinder);
            Piece(t, "Ourlet", new Vector3(0f, -0.85f, 0f), new Vector3(0.445f * lg, 0.015f, 0.335f), a.Mat(L.motif), PrimitiveType.Cylinder);
            if (L.bas == Heros.Bas.Fouta)
                for (int i = 0; i < 4; i++)
                    Piece(t, "Rayure", new Vector3(0f, -0.15f - i * 0.17f, 0f), new Vector3(0.443f * lg, 0.012f, 0.333f), a.Mat(i % 2 == 0 ? Color.white : L.motif), PrimitiveType.Cylinder);
        }

        // ---------------------------------------------------- Bras
        os.epauleG = Pivot(t, "Epaule G", new Vector3(-0.25f * lg, 0.6f, 0f));
        os.epauleD = Pivot(t, "Epaule D", new Vector3(0.25f * lg, 0.6f, 0f));
        cote = -1;
        foreach (Transform e in new[] { os.epauleG, os.epauleD })
        {
            Piece(e, "Epaule", new Vector3(0f, -0.02f, 0f), new Vector3(0.13f, 0.13f, 0.13f), manche1, PrimitiveType.Sphere);
            Piece(e, "Bras", new Vector3(0f, -0.15f, 0f), new Vector3(0.11f, 0.3f, 0.11f), manche1);
            Transform c = Pivot(e, "Coude", new Vector3(0f, -0.3f, 0f));
            Piece(c, "Avant-bras", new Vector3(0f, -0.13f, 0f), new Vector3(0.095f, 0.27f, 0.095f), manche2);
            Piece(c, "Main", new Vector3(0f, -0.3f, 0.005f), new Vector3(0.085f, 0.1f, 0.075f), peau, PrimitiveType.Sphere);
            Piece(c, "Pouce", new Vector3(cote * -0.035f, -0.28f, 0.035f), new Vector3(0.03f, 0.05f, 0.03f), peau, PrimitiveType.Sphere);
            Transform prise = Pivot(c, "Prise", new Vector3(0f, -0.33f, 0.03f));
            if (L.haut == Heros.Haut.Survetement)
            {
                Piece(e, "Bande", new Vector3(cote * 0.056f, -0.15f, 0f), new Vector3(0.006f, 0.3f, 0.03f), a.Mat(L.haut2));
                Piece(c, "Bande", new Vector3(cote * 0.049f, -0.13f, 0f), new Vector3(0.006f, 0.27f, 0.03f), a.Mat(L.haut2));
                Piece(c, "Poignet", new Vector3(0f, -0.25f, 0f), new Vector3(0.1f, 0.03f, 0.1f), a.Mat(L.haut1 * 0.8f));
            }
            if (L.haut == Heros.Haut.VesteBrodee || L.haut == Heros.Haut.Blouse)
                Piece(c, "Manchette brodee", new Vector3(0f, -0.24f, 0f), new Vector3(0.104f, 0.04f, 0.104f), a.Mat(L.motif, 0.5f));
            if (L.haut == Heros.Haut.TshirtChemise)
                Piece(c, "Manche retroussee", new Vector3(0f, -0.01f, 0f), new Vector3(0.11f, 0.05f, 0.11f), a.Mat(L.haut2));
            if (cote < 0) { os.coudeG = c; os.mainG = prise; } else { os.coudeD = c; os.mainD = prise; }
            // bras un peu ecartes du corps
            e.localRotation = Quaternion.Euler(0f, 0f, cote * 6f);
            cote = 1;
        }

        // ---------------------------------------------------- Tete
        os.tete = Pivot(t, "Tete", new Vector3(0f, 0.67f, 0f));
        os.visage = Tete(a, os.tete, L, peau, os);

        // ---------------------------------------------------- Accessoires
        Accessoires(a, os, L, lg);
        return os;
    }

    // Le haut du corps selon la tenue. Renvoie le materiau du devant (pour le ventre).
    static Material HautDuCorps(Atelier a, Transform t, Heros.Look L, float lg, out Material manche1, out Material manche2, Material peau)
    {
        Material h1 = a.Mat(L.haut1), h2 = a.Mat(L.haut2), mo = a.Mat(L.motif, 0.5f);
        float zv = 0.02f * L.ventre;
        switch (L.haut)
        {
            case Heros.Haut.Survetement:
            {
                Piece(t, "Veste survet", new Vector3(0f, 0.36f, 0f), new Vector3(0.41f * lg, 0.52f, 0.23f), h1);
                Piece(t, "Fermeture", new Vector3(0f, 0.36f, 0.117f + zv), new Vector3(0.012f, 0.5f, 0.005f), a.Mat(new Color(0.7f, 0.7f, 0.72f), 0.8f));
                Piece(t, "Col", new Vector3(0f, 0.62f, 0f), new Vector3(0.18f, 0.06f, 0.18f), h1, PrimitiveType.Cylinder);
                for (int c = -1; c <= 1; c += 2)
                {
                    Piece(t, "Bande cote", new Vector3(c * 0.207f * lg, 0.36f, 0f), new Vector3(0.006f, 0.5f, 0.05f), h2);
                    Piece(t, "Bande epaule", new Vector3(c * 0.15f * lg, 0.6f, 0f), new Vector3(0.12f, 0.012f, 0.05f), a.Mat(L.motif));
                }
                // petit drapeau tunisien sur la poitrine
                Piece(t, "Ecusson", new Vector3(-0.1f, 0.48f, 0.117f + zv), new Vector3(0.06f, 0.04f, 0.005f), a.Mat(new Color(0.85f, 0.08f, 0.1f)));
                Piece(t, "Ecusson rond", new Vector3(-0.1f, 0.48f, 0.12f + zv), new Vector3(0.022f, 0.022f, 0.004f), a.Mat(Color.white), PrimitiveType.Sphere);
                manche1 = h1; manche2 = h1;
                return h1;
            }
            case Heros.Haut.Jebba:
            {
                Piece(t, "Jebba", new Vector3(0f, 0.36f, 0f), new Vector3(0.42f * lg, 0.52f, 0.23f), h1);
                Piece(t, "Jebba bas", new Vector3(0f, -0.33f, 0f), new Vector3(0.5f * lg, 0.38f, 0.34f), h1, PrimitiveType.Cylinder);
                Piece(t, "Ourlet", new Vector3(0f, -0.7f, 0f), new Vector3(0.505f * lg, 0.012f, 0.345f), mo, PrimitiveType.Cylinder);
                Piece(t, "Bande devant", new Vector3(0f, -0.25f, 0.171f), new Vector3(0.03f, 0.88f, 0.004f), mo);
                for (int c = -1; c <= 1; c += 2)
                {
                    Piece(t, "Encolure", new Vector3(c * 0.04f, 0.56f, 0.118f + zv), new Vector3(0.018f, 0.12f, 0.005f), mo).localRotation = Quaternion.Euler(0f, 0f, c * 25f);
                    Piece(t, "Broderie", new Vector3(c * 0.1f, 0.42f, 0.118f + zv), new Vector3(0.025f, 0.025f, 0.004f), mo).localRotation = Quaternion.Euler(0f, 0f, 45f);
                    Piece(t, "Broderie 2", new Vector3(c * 0.1f, 0.34f, 0.118f + zv), new Vector3(0.018f, 0.018f, 0.004f), mo).localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
                Piece(t, "Col chemise", new Vector3(0f, 0.62f, 0f), new Vector3(0.15f, 0.04f, 0.15f), h2, PrimitiveType.Cylinder);
                manche1 = h2; manche2 = h2;
                return h1;
            }
            case Heros.Haut.VesteBrodee:
            {
                Piece(t, "Haut", new Vector3(0f, 0.36f, 0f), new Vector3(0.37f * lg, 0.5f, 0.21f), h2);
                for (int c = -1; c <= 1; c += 2)
                {
                    Piece(t, "Pan veste", new Vector3(c * 0.12f * lg, 0.35f, 0f), new Vector3(0.18f * lg, 0.52f, 0.235f + zv * 2f), h1);
                    Piece(t, "Revers brode", new Vector3(c * 0.055f, 0.44f, 0.12f + zv), new Vector3(0.018f, 0.3f, 0.005f), mo).localRotation = Quaternion.Euler(0f, 0f, c * -12f);
                    for (int i = 0; i < 3; i++)
                        Piece(t, "Broderie", new Vector3(c * (0.13f + (i % 2) * 0.03f) * lg, 0.22f + i * 0.08f, 0.12f + zv), new Vector3(0.028f, 0.028f, 0.004f), mo).localRotation = Quaternion.Euler(0f, 0f, 45f);
                    Piece(t, "Poche", new Vector3(c * 0.13f * lg, 0.16f, 0.12f + zv), new Vector3(0.09f, 0.008f, 0.004f), mo);
                }
                Piece(t, "Dos brode", new Vector3(0f, 0.4f, -0.12f), new Vector3(0.12f, 0.12f, 0.005f), mo).localRotation = Quaternion.Euler(0f, 0f, 45f);
                Piece(t, "Bas veste", new Vector3(0f, 0.11f, 0f), new Vector3(0.43f * lg, 0.03f, 0.245f + zv * 2f), mo);
                Piece(t, "Col", new Vector3(0f, 0.6f, -0.02f), new Vector3(0.22f, 0.05f, 0.16f), h1);
                manche1 = h1; manche2 = h1;
                return h2;
            }
            case Heros.Haut.TshirtChemise:
            {
                Piece(t, "T-shirt", new Vector3(0f, 0.36f, 0f), new Vector3(0.38f * lg, 0.5f, 0.21f), h1);
                Piece(t, "Imprime", new Vector3(0f, 0.42f, 0.107f + zv), new Vector3(0.1f, 0.08f, 0.004f), mo);
                Piece(t, "Imprime 2", new Vector3(0f, 0.42f, 0.11f + zv), new Vector3(0.05f, 0.05f, 0.004f), a.Mat(L.haut2)).localRotation = Quaternion.Euler(0f, 0f, 45f);
                for (int c = -1; c <= 1; c += 2)
                    Piece(t, "Chemise ouverte", new Vector3(c * 0.15f * lg, 0.35f, 0f), new Vector3(0.12f * lg, 0.54f, 0.23f + zv * 2f), h2);
                Piece(t, "Col", new Vector3(0f, 0.61f, -0.03f), new Vector3(0.24f, 0.04f, 0.14f), h2);
                manche1 = h2; manche2 = peau;
                return h1;
            }
            case Heros.Haut.Sefseri:
            {
                Piece(t, "Blouse", new Vector3(0f, 0.36f, 0f), new Vector3(0.38f * lg, 0.5f, 0.21f), h2);
                Piece(t, "Sefseri", new Vector3(0f, 0.0f, -0.005f), new Vector3(0.5f * lg, 0.62f, 0.36f + zv * 3f), h1, PrimitiveType.Cylinder);
                Piece(t, "Sefseri epaules", new Vector3(0f, 0.55f, -0.01f), new Vector3(0.52f * lg, 0.16f, 0.3f), h1, PrimitiveType.Sphere);
                Material pli = a.Mat(L.haut1 * 0.88f);
                for (int c = -1; c <= 1; c += 2)
                {
                    Piece(t, "Pli", new Vector3(c * 0.08f, -0.05f, 0.18f + zv * 1.5f), new Vector3(0.012f, 1.0f, 0.006f), pli);
                    Piece(t, "Bord", new Vector3(c * 0.03f, 0.1f, 0.181f + zv * 1.5f), new Vector3(0.008f, 0.8f, 0.006f), a.Mat(L.motif, 0.5f));
                }
                manche1 = h1; manche2 = h2;
                return h1;
            }
            case Heros.Haut.Blouse:
            {
                Piece(t, "Blouse", new Vector3(0f, 0.36f, 0f), new Vector3(0.39f * lg, 0.52f, 0.22f), h1);
                Piece(t, "Plastron", new Vector3(0f, 0.46f, 0.112f + zv), new Vector3(0.16f, 0.2f, 0.005f), mo);
                for (int i = 0; i < 3; i++)
                    Piece(t, "Motif", new Vector3(0f, 0.39f + i * 0.06f, 0.116f + zv), new Vector3(0.035f, 0.035f, 0.004f), h2).localRotation = Quaternion.Euler(0f, 0f, 45f);
                manche1 = h1; manche2 = h1;
                return h1;
            }
            case Heros.Haut.Blouson:
            {
                // Blouson en daim (haut1) ouvert sur une chemise sombre (haut2) : le look de Zgaw
                Material daim = a.Mat(L.haut1, 0.08f), daimFonce = a.Mat(L.haut1 * 0.78f, 0.08f), chemise = a.Mat(L.haut2, 0.25f);
                Piece(t, "Chemise", new Vector3(0f, 0.36f, 0f), new Vector3(0.38f * lg, 0.52f, 0.215f), chemise);
                Piece(t, "Col chemise", new Vector3(0f, 0.61f, 0.01f), new Vector3(0.17f, 0.05f, 0.17f), chemise, PrimitiveType.Cylinder);
                for (int i = 0; i < 3; i++)
                    Piece(t, "Bouton", new Vector3(0f, 0.32f + i * 0.08f, 0.109f + zv), new Vector3(0.012f, 0.012f, 0.004f), a.Mat(L.haut2 * 0.5f), PrimitiveType.Sphere);
                for (int c = -1; c <= 1; c += 2)
                {
                    Piece(t, "Pan blouson", new Vector3(c * 0.135f * lg, 0.35f, 0f), new Vector3(0.165f * lg, 0.54f, 0.24f + zv * 2f), daim);
                    Piece(t, "Revers", new Vector3(c * 0.075f, 0.5f, 0.123f + zv), new Vector3(0.05f, 0.2f, 0.01f), daimFonce).localRotation = Quaternion.Euler(0f, 0f, c * -16f);
                    Piece(t, "Poche", new Vector3(c * 0.14f * lg, 0.2f, 0.122f + zv), new Vector3(0.09f, 0.07f, 0.006f), daimFonce);
                    Piece(t, "Couture", new Vector3(c * 0.07f, 0.35f, 0.121f + zv), new Vector3(0.006f, 0.5f, 0.004f), daimFonce);
                }
                Piece(t, "Col blouson", new Vector3(0f, 0.6f, -0.035f), new Vector3(0.26f, 0.08f, 0.15f), daim);
                Piece(t, "Bas blouson", new Vector3(0f, 0.1f, 0f), new Vector3(0.42f * lg, 0.04f, 0.245f + zv * 2f), daimFonce);
                manche1 = daim; manche2 = daim;
                return daim;
            }
            default:   // ChemiseGilet : chemise + pull sans manche
            {
                Material fonce = a.Mat(L.haut2 * 0.7f);
                Piece(t, "Chemise", new Vector3(0f, 0.36f, 0f), new Vector3(0.4f * lg, 0.52f, 0.22f), h1);
                Piece(t, "Pull sans manche", new Vector3(0f, 0.33f, 0f), new Vector3(0.43f * lg, 0.44f, 0.25f), h2);
                Piece(t, "Bas cotele", new Vector3(0f, 0.12f, 0f), new Vector3(0.44f * lg, 0.05f, 0.26f), fonce);
                Piece(t, "Col V", new Vector3(0f, 0.5f, 0.126f + zv), new Vector3(0.12f, 0.12f, 0.01f), h1).localRotation = Quaternion.Euler(0f, 0f, 45f);
                Piece(t, "Bord V gauche", new Vector3(-0.045f, 0.49f, 0.13f + zv), new Vector3(0.025f, 0.12f, 0.01f), fonce).localRotation = Quaternion.Euler(0f, 0f, -28f);
                Piece(t, "Bord V droit", new Vector3(0.045f, 0.49f, 0.13f + zv), new Vector3(0.025f, 0.12f, 0.01f), fonce).localRotation = Quaternion.Euler(0f, 0f, 28f);
                Piece(t, "Col chemise", new Vector3(0f, 0.62f, 0f), new Vector3(0.16f, 0.05f, 0.16f), h1);
                for (int c = -1; c <= 1; c += 2)
                    Piece(t, "Emmanchure", new Vector3(c * 0.2f * lg, 0.47f, 0f), new Vector3(0.04f, 0.16f, 0.2f), fonce);
                manche1 = h1; manche2 = h1;
                return h2;
            }
        }
    }

    static void Chaussure(Atelier a, Transform genou, Heros.Look L, Material peau)
    {
        Material c = a.Mat(L.couleurChaussures, 0.45f);
        switch (L.chaussures)
        {
            case Heros.Chaussures.Baskets:
                Piece(genou, "Basket", new Vector3(0f, -0.425f, 0.05f), new Vector3(0.13f, 0.09f, 0.27f), c);
                Piece(genou, "Semelle", new Vector3(0f, -0.465f, 0.052f), new Vector3(0.135f, 0.025f, 0.28f), a.Mat(new Color(0.97f, 0.97f, 0.97f)));
                Piece(genou, "Lacets", new Vector3(0f, -0.38f, 0.1f), new Vector3(0.06f, 0.012f, 0.1f), a.Mat(new Color(0.85f, 0.15f, 0.15f)));
                break;
            case Heros.Chaussures.Balgha:
                Piece(genou, "Chaussette", new Vector3(0f, -0.42f, 0f), new Vector3(0.11f, 0.06f, 0.12f), peau);
                Piece(genou, "Balgha", new Vector3(0f, -0.445f, 0.07f), new Vector3(0.115f, 0.05f, 0.25f), c);
                Piece(genou, "Bout pointu", new Vector3(0f, -0.45f, 0.19f), new Vector3(0.07f, 0.04f, 0.07f), c).localRotation = Quaternion.Euler(0f, 45f, 0f);
                break;
            case Heros.Chaussures.Ballerines:
                Piece(genou, "Ballerine", new Vector3(0f, -0.445f, 0.05f), new Vector3(0.1f, 0.05f, 0.22f), c);
                break;
            case Heros.Chaussures.Sandales:
                Piece(genou, "Pied", new Vector3(0f, -0.44f, 0.05f), new Vector3(0.1f, 0.05f, 0.23f), peau);
                Piece(genou, "Semelle", new Vector3(0f, -0.468f, 0.05f), new Vector3(0.11f, 0.02f, 0.25f), c);
                Piece(genou, "Lanière", new Vector3(0f, -0.42f, 0.09f), new Vector3(0.105f, 0.015f, 0.03f), c);
                break;
            default:
                Piece(genou, "Mocassin", new Vector3(0f, -0.435f, 0.05f), new Vector3(0.12f, 0.07f, 0.26f), c);
                break;
        }
    }

    // La tete : crane, cheveux, coiffe, visage expressif
    static Visage Tete(Atelier a, Transform pt, Heros.Look L, Material peau, Os os)
    {
        Visage v = new Visage();
        Material cheveux = a.Mat(L.couleurCheveux, 0.25f);
        Material noir = a.Mat(new Color(0.03f, 0.03f, 0.03f), 0.6f);
        bool couvert = L.coiffe == Heros.Coiffe.Foulard || L.haut == Heros.Haut.Sefseri;
        float dz = couvert ? 0.008f : 0f;   // le visage avance devant le foulard
        v.zFace = 0.112f + dz;

        Piece(pt, "Cou", Vector3.zero, new Vector3(0.1f, 0.06f, 0.1f), peau, PrimitiveType.Cylinder);
        Piece(pt, "Crane", new Vector3(0f, 0.15f, 0f), new Vector3(0.23f, 0.27f, 0.23f), peau, PrimitiveType.Sphere);
        Piece(pt, "Machoire", new Vector3(0f, 0.08f, 0.025f), new Vector3(0.18f, 0.12f, 0.18f), peau, PrimitiveType.Sphere);

        // ---- Coiffe couvrante (foulard / sefseri) : derriere le visage
        if (couvert)
        {
            Color cf = L.haut == Heros.Haut.Sefseri ? L.haut1 : L.couleurCoiffe;
            Material f = a.Mat(cf), ff = a.Mat(cf * 0.85f);
            Piece(pt, "Foulard", new Vector3(0f, 0.16f, -0.025f), new Vector3(0.27f, 0.31f, 0.26f), f, PrimitiveType.Sphere);
            Piece(pt, "Tour du visage", new Vector3(0f, 0.13f, 0.03f), new Vector3(0.25f, 0.3f, 0.15f), f, PrimitiveType.Sphere);
            Piece(pt, "Pan foulard", new Vector3(0f, -0.03f, -0.02f), new Vector3(0.32f, 0.12f, 0.24f), ff, PrimitiveType.Sphere);
            Piece(pt, "Visage", new Vector3(0f, 0.12f, 0.07f), new Vector3(0.165f, 0.215f, 0.1f), peau, PrimitiveType.Sphere);
            if (L.haut != Heros.Haut.Sefseri)
                Piece(pt, "Bord brode", new Vector3(0f, 0.245f, 0.09f), new Vector3(0.14f, 0.012f, 0.03f), a.Mat(L.motif, 0.5f));
        }
        else
        {
            for (int c = -1; c <= 1; c += 2)
                Piece(pt, "Oreille", new Vector3(c * 0.115f, 0.14f, 0f), new Vector3(0.03f, 0.07f, 0.05f), peau);
        }

        // ---- Cheveux
        switch (L.cheveux)
        {
            case Heros.Cheveux.Courts:
                Piece(pt, "Cheveux", new Vector3(0f, 0.19f, -0.03f), new Vector3(0.24f, 0.2f, 0.22f), cheveux, PrimitiveType.Sphere);
                break;
            case Heros.Cheveux.Degrade:
                Piece(pt, "Cheveux", new Vector3(0f, 0.2f, -0.02f), new Vector3(0.235f, 0.19f, 0.225f), cheveux, PrimitiveType.Sphere);
                Piece(pt, "Degrade", new Vector3(0f, 0.15f, -0.035f), new Vector3(0.236f, 0.12f, 0.2f), a.Mat(L.peau * 0.75f + L.couleurCheveux * 0.25f), PrimitiveType.Sphere);
                break;
            case Heros.Cheveux.Longs:
                Piece(pt, "Cheveux", new Vector3(0f, 0.18f, -0.025f), new Vector3(0.245f, 0.25f, 0.235f), cheveux, PrimitiveType.Sphere);
                Piece(pt, "Frange", new Vector3(0f, 0.24f, 0.07f), new Vector3(0.19f, 0.07f, 0.09f), cheveux, PrimitiveType.Sphere);
                Transform queue = Pivot(pt, "Queue de cheval", new Vector3(0f, 0.22f, -0.12f));
                Piece(queue, "Queue", new Vector3(0f, -0.13f, -0.03f), new Vector3(0.07f, 0.28f, 0.07f), cheveux, PrimitiveType.Capsule);
                Piece(queue, "Elastique", new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.02f, 0.05f), a.Mat(L.couleurCoiffe), PrimitiveType.Cylinder);
                queue.localRotation = Quaternion.Euler(-20f, 0f, 0f);
                break;
            case Heros.Cheveux.Chignon:
                Piece(pt, "Cheveux", new Vector3(0f, 0.18f, -0.025f), new Vector3(0.24f, 0.24f, 0.23f), cheveux, PrimitiveType.Sphere);
                Piece(pt, "Chignon", new Vector3(0f, 0.29f, -0.07f), new Vector3(0.11f, 0.09f, 0.11f), cheveux, PrimitiveType.Sphere);
                break;
            case Heros.Cheveux.Blancs:
                for (int c = -1; c <= 1; c += 2)
                    Piece(pt, "Cheveux cote", new Vector3(c * 0.1f, 0.15f, -0.03f), new Vector3(0.05f, 0.1f, 0.15f), cheveux, PrimitiveType.Sphere);
                Piece(pt, "Cheveux nuque", new Vector3(0f, 0.13f, -0.09f), new Vector3(0.2f, 0.1f, 0.06f), cheveux, PrimitiveType.Sphere);
                break;
        }

        // ---- Coiffes
        switch (L.coiffe)
        {
            case Heros.Coiffe.Chechia:
            {
                Material ch = a.Mat(L.couleurCoiffe, 0.1f);
                float y = L.cheveux == Heros.Cheveux.Blancs ? 0.25f : 0.27f;
                Piece(pt, "Chechia", new Vector3(0f, y, -0.01f), new Vector3(0.215f, 0.055f, 0.215f), ch, PrimitiveType.Cylinder);
                Piece(pt, "Haut chechia", new Vector3(0f, y + 0.055f, -0.01f), new Vector3(0.2f, 0.004f, 0.2f), a.Mat(L.couleurCoiffe * 0.85f), PrimitiveType.Cylinder);
                Piece(pt, "Pompon", new Vector3(0f, y + 0.06f, -0.01f), new Vector3(0.035f, 0.02f, 0.035f), noir, PrimitiveType.Sphere);
                Piece(pt, "Fil du pompon", new Vector3(0f, y + 0.02f, -0.11f), new Vector3(0.012f, 0.08f, 0.012f), noir);
                break;
            }
            case Heros.Coiffe.Casquette:
            {
                Material ca = a.Mat(L.couleurCoiffe);
                Piece(pt, "Casquette", new Vector3(0f, 0.23f, -0.01f), new Vector3(0.25f, 0.15f, 0.25f), ca, PrimitiveType.Sphere);
                Piece(pt, "Visiere (a l'envers)", new Vector3(0f, 0.22f, -0.15f), new Vector3(0.17f, 0.015f, 0.12f), ca).localRotation = Quaternion.Euler(-12f, 0f, 0f);
                Piece(pt, "Bouton", new Vector3(0f, 0.305f, -0.01f), new Vector3(0.025f, 0.012f, 0.025f), a.Mat(Color.white), PrimitiveType.Sphere);
                break;
            }
            case Heros.Coiffe.Turban:
            {
                Material tu = a.Mat(L.couleurCoiffe), tf = a.Mat(L.couleurCoiffe * 0.8f);
                Piece(pt, "Turban", new Vector3(0f, 0.22f, -0.025f), new Vector3(0.265f, 0.22f, 0.265f), tu, PrimitiveType.Sphere);
                Piece(pt, "Turban haut", new Vector3(0f, 0.3f, -0.01f), new Vector3(0.22f, 0.13f, 0.22f), tf, PrimitiveType.Sphere);
                Piece(pt, "Noeud", new Vector3(0f, 0.31f, 0.085f), new Vector3(0.09f, 0.08f, 0.07f), tu, PrimitiveType.Sphere);
                Piece(pt, "Noeud 2", new Vector3(0.035f, 0.33f, 0.08f), new Vector3(0.05f, 0.06f, 0.05f), tf, PrimitiveType.Sphere);
                Piece(pt, "Motif turban", new Vector3(0f, 0.25f, 0.105f), new Vector3(0.18f, 0.012f, 0.03f), a.Mat(L.motif, 0.5f)).localRotation = Quaternion.Euler(-20f, 0f, 0f);
                break;
            }
            case Heros.Coiffe.Bandeau:
                Piece(pt, "Bandeau", new Vector3(0f, 0.22f, -0.01f), new Vector3(0.25f, 0.018f, 0.24f), a.Mat(L.couleurCoiffe), PrimitiveType.Cylinder);
                break;
        }

        // ---- Le visage
        float z = v.zFace;
        Material blanc = a.Mat(new Color(0.96f, 0.95f, 0.92f), 0.6f);
        Material pupille = a.Mat(new Color(0.12f, 0.07f, 0.04f), 0.8f);
        Material sourcilMat = a.Mat(L.cheveux == Heros.Cheveux.Blancs ? L.couleurCheveux : new Color(0.08f, 0.05f, 0.03f));
        Material paupiere = a.Mat(L.peau * 0.93f, 0.3f);
        v.yYeux = 0.165f;
        for (int c = -1; c <= 1; c += 2)
        {
            Piece(pt, "Oeil", new Vector3(c * 0.045f, v.yYeux, z - 0.012f), new Vector3(0.042f, 0.034f, 0.02f), blanc, PrimitiveType.Sphere);
            Transform p = Piece(pt, "Pupille", new Vector3(c * 0.045f, v.yYeux, z - 0.002f), new Vector3(0.019f, 0.022f, 0.008f), pupille, PrimitiveType.Sphere);
            // paupiere : pivot en haut de l'oeil, elle descend en grandissant
            Transform pp = Pivot(pt, "Paupiere", new Vector3(c * 0.045f, v.yYeux + 0.019f, z - 0.004f));
            Piece(pp, "Peau", new Vector3(0f, -0.019f, 0f), new Vector3(0.046f, 0.038f, 0.012f), paupiere);
            float ep = L.sourcilsEpais ? 0.016f : 0.01f;
            Transform s = Pivot(pt, "Sourcil", new Vector3(c * 0.047f, v.yYeux + 0.034f, z - 0.002f));
            Piece(s, "Poil", Vector3.zero, new Vector3(0.055f, ep, 0.012f), sourcilMat);
            if (c < 0) { v.pupilleG = p; v.paupiereG = pp; v.sourcilG = s; }
            else { v.pupilleD = p; v.paupiereD = pp; v.sourcilD = s; }
        }
        Piece(pt, "Nez", new Vector3(0f, 0.125f, z + 0.004f), new Vector3(0.036f, 0.06f, 0.045f), peau);
        Piece(pt, "Bout du nez", new Vector3(0f, 0.1f, z + 0.016f), new Vector3(0.04f, 0.03f, 0.035f), peau, PrimitiveType.Sphere);

        // Bouche
        Transform b = Pivot(pt, "Bouche", new Vector3(0f, 0.062f, z - 0.006f));
        Material levre = a.Mat(L.rougeLevres ? new Color(0.62f, 0.08f, 0.14f) : L.peau * 0.72f + new Color(0.1f, 0f, 0f), 0.45f);
        v.interieur = Piece(b, "Interieur", Vector3.zero, new Vector3(0.05f, 0.01f, 0.02f), a.Mat(new Color(0.22f, 0.04f, 0.05f)), PrimitiveType.Sphere);
        v.levreHaut = Piece(b, "Levre haut", Vector3.zero, new Vector3(0.06f, 0.009f, 0.014f), levre);
        v.levreBas = Piece(b, "Levre bas", Vector3.zero, new Vector3(0.055f, 0.011f, 0.014f), levre);
        v.coinG = Pivot(b, "Coin G", Vector3.zero);
        Piece(v.coinG, "Levre", new Vector3(-0.007f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.012f), levre);
        v.coinD = Pivot(b, "Coin D", Vector3.zero);
        Piece(v.coinD, "Levre", new Vector3(0.007f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.012f), levre);

        // Pilosite et details
        if (L.barbe)
            Piece(pt, "Barbe", new Vector3(0f, 0.022f, 0.062f), new Vector3(0.19f, 0.085f, 0.125f), cheveux, PrimitiveType.Sphere);
        if (L.barbeCourte && !L.barbe)
        {
            // barbe de 3 jours : une ombre sombre sur la machoire, sous la bouche
            Material ombre = a.Mat(Color.Lerp(L.peau, L.couleurCheveux, 0.55f), 0.1f);
            Piece(pt, "Barbe de 3 jours", new Vector3(0f, 0.02f, 0.052f), new Vector3(0.185f, 0.07f, 0.12f), ombre, PrimitiveType.Sphere);
            Piece(pt, "Joue G", new Vector3(-0.075f, 0.06f, 0.045f), new Vector3(0.04f, 0.07f, 0.08f), ombre, PrimitiveType.Sphere);
            Piece(pt, "Joue D", new Vector3(0.075f, 0.06f, 0.045f), new Vector3(0.04f, 0.07f, 0.08f), ombre, PrimitiveType.Sphere);
            Piece(pt, "Moustache legere", new Vector3(0f, 0.08f, z - 0.002f), new Vector3(0.07f, 0.012f, 0.012f), ombre);
        }
        if (L.moustache)
            Piece(pt, "Moustache", new Vector3(0f, 0.083f, z + 0.002f), new Vector3(0.085f, 0.02f, 0.02f), cheveux);
        if (L.harkous)
        {
            Material vert = a.Mat(new Color(0.12f, 0.28f, 0.25f));
            Piece(pt, "Harkous menton", new Vector3(0f, 0.03f, z - 0.01f), new Vector3(0.01f, 0.025f, 0.006f), vert);
            Piece(pt, "Harkous front", new Vector3(0f, 0.225f, z - 0.03f), new Vector3(0.012f, 0.012f, 0.006f), vert).localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        if (L.rides)
        {
            Material ride = a.Mat(L.peau * 0.78f);
            for (int i = 0; i < 2; i++)
                Piece(pt, "Ride", new Vector3(0f, 0.23f + i * 0.018f, z - 0.03f - i * 0.006f), new Vector3(0.08f - i * 0.015f, 0.004f, 0.005f), ride);
        }
        return v;
    }

    static void Accessoires(Atelier a, Os os, Heros.Look L, float lg)
    {
        Transform t = os.torse, pt = os.tete;
        Visage v = os.visage;
        float zv = 0.02f * L.ventre;
        Material or = a.Or(), argent = a.Argent();
        Material noir = a.Mat(new Color(0.03f, 0.03f, 0.03f), 0.8f);

        if (L.A(Heros.Accessoire.LunettesSoleil))
        {
            os.lunettes = Pivot(pt, "Lunettes de soleil", new Vector3(0f, v.yYeux, v.zFace + 0.012f));
            for (int c = -1; c <= 1; c += 2)
                Piece(os.lunettes, "Verre", new Vector3(c * 0.044f, 0f, 0f), new Vector3(0.062f, 0.042f, 0.008f), noir);
            Piece(os.lunettes, "Pont", new Vector3(0f, 0.01f, 0f), new Vector3(0.03f, 0.008f, 0.008f), or);
            for (int c = -1; c <= 1; c += 2)
                Piece(os.lunettes, "Branche", new Vector3(c * 0.078f, 0.008f, -0.06f), new Vector3(0.006f, 0.008f, 0.12f), noir);
        }
        if (L.A(Heros.Accessoire.LunettesTete))
        {
            Transform l = Pivot(pt, "Lunettes sur la tete", new Vector3(0f, 0.285f, 0.07f));
            l.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            for (int c = -1; c <= 1; c += 2)
                Piece(l, "Verre", new Vector3(c * 0.044f, 0f, 0f), new Vector3(0.062f, 0.042f, 0.008f), a.Mat(new Color(0.35f, 0.12f, 0.05f), 0.9f));
            Piece(l, "Monture", new Vector3(0f, 0.022f, 0f), new Vector3(0.16f, 0.008f, 0.01f), or);
        }
        if (L.A(Heros.Accessoire.Lunettes))
        {
            os.lunettes = Pivot(pt, "Lunettes", new Vector3(0f, v.yYeux, v.zFace + 0.01f));
            Material m = a.Mat(new Color(0.35f, 0.25f, 0.12f), 0.6f);
            for (int c = -1; c <= 1; c += 2)
            {
                Piece(os.lunettes, "Haut", new Vector3(c * 0.045f, 0.019f, 0f), new Vector3(0.05f, 0.006f, 0.006f), m);
                Piece(os.lunettes, "Bas", new Vector3(c * 0.045f, -0.019f, 0f), new Vector3(0.05f, 0.005f, 0.006f), m);
                Piece(os.lunettes, "Cote", new Vector3(c * 0.07f, 0f, 0f), new Vector3(0.005f, 0.04f, 0.006f), m);
                Piece(os.lunettes, "Branche", new Vector3(c * 0.075f, 0.005f, -0.06f), new Vector3(0.005f, 0.006f, 0.12f), m);
            }
            Piece(os.lunettes, "Pont", new Vector3(0f, 0.008f, 0f), new Vector3(0.04f, 0.005f, 0.006f), m);
        }
        if (L.A(Heros.Accessoire.ChaineOr) || L.A(Heros.Accessoire.ChaineArgent) || L.A(Heros.Accessoire.Collier))
        {
            Material m = L.A(Heros.Accessoire.ChaineArgent) ? argent : or;
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f * 2f - 1f;
                Piece(t, "Maillon", new Vector3(u * 0.075f, 0.6f - (1f - u * u) * 0.13f, 0.122f + zv + (1f - u * u) * 0.01f), Vector3.one * 0.016f, m, PrimitiveType.Sphere);
            }
            if (L.A(Heros.Accessoire.Collier))
            {
                // la khomsa (main de Fatma)
                Piece(t, "Khomsa", new Vector3(0f, 0.44f, 0.137f + zv), new Vector3(0.04f, 0.04f, 0.008f), m);
                for (int d = -2; d <= 2; d++)
                    Piece(t, "Doigt", new Vector3(d * 0.008f, 0.47f - Mathf.Abs(d) * 0.004f, 0.137f + zv), new Vector3(0.006f, 0.025f, 0.006f), m);
            }
            else Piece(t, "Medaille", new Vector3(0f, 0.455f, 0.137f + zv), new Vector3(0.035f, 0.035f, 0.006f), m, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        if (L.A(Heros.Accessoire.Kofiya))
        {
            // la kofiya noire et blanche : un col autour du cou + deux pans devant
            Material mk = a.Mat(Color.white, 0.05f);
            Texture2D tk = ModeleReel.TextureKofiyaPublique();
            mk.mainTexture = tk;
            if (mk.HasProperty("_BaseMap")) mk.SetTexture("_BaseMap", tk);
            Piece(t, "Kofiya col", new Vector3(0f, 0.6f, 0f), new Vector3(0.36f * lg, 0.08f, 0.27f + zv * 2f), mk);
            for (int c = -1; c <= 1; c += 2)
                Piece(t, "Kofiya pan", new Vector3(c * 0.075f, 0.42f, 0.13f + zv), new Vector3(0.1f, 0.34f, 0.014f), mk).localRotation = Quaternion.Euler(0f, 0f, c * 4f);
        }
        if (L.A(Heros.Accessoire.Boucles))
        {
            for (int c = -1; c <= 1; c += 2)
                for (int i = 0; i < 9; i++)
                {
                    float an = i / 9f * Mathf.PI * 2f;
                    Piece(pt, "Creole", new Vector3(c * 0.118f, 0.06f + Mathf.Sin(an) * 0.025f, Mathf.Cos(an) * 0.025f), Vector3.one * 0.011f, or, PrimitiveType.Sphere);
                }
        }
        if (L.A(Heros.Accessoire.CureDent))
        {
            Transform cd = Piece(pt, "Cure-dent", new Vector3(0.03f, 0.06f, v.zFace + 0.02f), new Vector3(0.005f, 0.005f, 0.06f), a.Mat(new Color(0.85f, 0.75f, 0.5f)));
            cd.localRotation = Quaternion.Euler(10f, 25f, 0f);
        }
        if (L.A(Heros.Accessoire.Ecouteurs))
        {
            // casque autour du cou
            Material e = a.Mat(new Color(0.95f, 0.95f, 0.95f), 0.7f);
            Piece(t, "Casque arceau", new Vector3(0f, 0.63f, 0.02f), new Vector3(0.2f, 0.015f, 0.2f), e, PrimitiveType.Cylinder);
            for (int c = -1; c <= 1; c += 2)
                Piece(t, "Ecouteur", new Vector3(c * 0.09f, 0.6f, 0.06f), new Vector3(0.06f, 0.07f, 0.05f), e, PrimitiveType.Sphere);
        }
        if (L.A(Heros.Accessoire.SacCuir))
        {
            Material cuir = a.Mat(new Color(0.55f, 0.16f, 0.12f), 0.4f);
            Piece(t, "Bandouliere", new Vector3(0f, 0.32f, 0.125f + zv), new Vector3(0.025f, 0.62f, 0.006f), cuir).localRotation = Quaternion.Euler(0f, 0f, 38f);
            Piece(t, "Bandouliere dos", new Vector3(0f, 0.32f, -0.125f), new Vector3(0.025f, 0.62f, 0.006f), cuir).localRotation = Quaternion.Euler(0f, 0f, 38f);
            Piece(t, "Sac", new Vector3(-0.25f * lg, 0.03f, 0.04f), new Vector3(0.07f, 0.17f, 0.2f), cuir);
            Piece(t, "Rabat", new Vector3(-0.287f * lg, 0.08f, 0.04f), new Vector3(0.008f, 0.08f, 0.2f), a.Mat(L.motif, 0.5f));
        }
        if (L.A(Heros.Accessoire.Banane))
        {
            Material b = a.Mat(new Color(0.1f, 0.1f, 0.12f), 0.5f);
            Piece(t, "Sangle", new Vector3(0f, 0.36f, 0.125f + zv), new Vector3(0.025f, 0.6f, 0.006f), b).localRotation = Quaternion.Euler(0f, 0f, -40f);
            Piece(t, "Banane", new Vector3(0.04f, 0.38f, 0.15f + zv), new Vector3(0.2f, 0.08f, 0.05f), b, PrimitiveType.Capsule).localRotation = Quaternion.Euler(0f, 0f, 50f);
            Piece(t, "Zip", new Vector3(0.04f, 0.38f, 0.177f + zv), new Vector3(0.012f, 0.13f, 0.004f), argent).localRotation = Quaternion.Euler(0f, 0f, 50f);
        }
        if (L.A(Heros.Accessoire.Bracelets))
            foreach (Transform c in new[] { os.coudeG, os.coudeD })
                for (int i = 0; i < 2; i++)
                    Piece(c, "Bracelet", new Vector3(0f, -0.23f - i * 0.02f, 0f), new Vector3(0.105f, 0.008f, 0.105f), or, PrimitiveType.Cylinder);
        if (L.A(Heros.Accessoire.Montre))
            Piece(os.coudeG, "Montre", new Vector3(0f, -0.235f, 0.048f), new Vector3(0.04f, 0.035f, 0.012f), or);
        if (L.A(Heros.Accessoire.Canne))
        {
            Material bois = a.Mat(new Color(0.42f, 0.27f, 0.13f), 0.3f);
            os.canne = Pivot(os.mainD, "Canne", Vector3.zero);
            Piece(os.canne, "Baton", new Vector3(0f, -0.45f, 0.02f), new Vector3(0.025f, 0.45f, 0.025f), bois, PrimitiveType.Cylinder);
            Piece(os.canne, "Poignee", new Vector3(0f, 0.01f, -0.03f), new Vector3(0.025f, 0.025f, 0.09f), bois);
            Piece(os.canne, "Bout", new Vector3(0f, -0.9f, 0.02f), new Vector3(0.03f, 0.02f, 0.03f), a.Mat(new Color(0.1f, 0.1f, 0.1f)), PrimitiveType.Cylinder);
        }
        if (L.A(Heros.Accessoire.Tasbi7))
        {
            Material perle = a.Mat(new Color(0.15f, 0.45f, 0.35f), 0.8f);
            for (int i = 0; i < 12; i++)
            {
                float an = i / 12f * Mathf.PI * 2f;
                Piece(os.mainG, "Perle", new Vector3(Mathf.Sin(an) * 0.03f, -0.045f + Mathf.Cos(an) * 0.045f, 0f), Vector3.one * 0.014f, perle, PrimitiveType.Sphere);
            }
            Piece(os.mainG, "Pompon", new Vector3(0f, -0.11f, 0f), new Vector3(0.015f, 0.03f, 0.015f), a.Mat(new Color(0.8f, 0.65f, 0.2f)));
        }
        if (L.A(Heros.Accessoire.Couffin))
        {
            // couffin (panier tresse en alfa) a la main gauche
            Transform cf = Pivot(os.mainG, "Couffin", new Vector3(0f, -0.02f, 0f));
            Material alfa = a.Mat(new Color(0.80f, 0.66f, 0.40f), 0.15f);
            Piece(cf, "Panier", new Vector3(0f, -0.17f, 0f), new Vector3(0.1f, 0.2f, 0.28f), alfa);
            Piece(cf, "Rayure rouge", new Vector3(0f, -0.13f, 0f), new Vector3(0.102f, 0.03f, 0.282f), a.Mat(new Color(0.75f, 0.12f, 0.12f)));
            Piece(cf, "Rayure bleue", new Vector3(0f, -0.2f, 0f), new Vector3(0.102f, 0.025f, 0.282f), a.Mat(new Color(0.1f, 0.35f, 0.65f)));
            Piece(cf, "Anse", new Vector3(0f, -0.04f, 0f), new Vector3(0.02f, 0.02f, 0.2f), alfa);
            Piece(cf, "Menthe", new Vector3(0f, -0.06f, 0.06f), new Vector3(0.08f, 0.06f, 0.08f), a.Mat(new Color(0.2f, 0.55f, 0.2f)), PrimitiveType.Sphere);
        }
    }

    // ------------------------------------------------------------------ Assis au volant

    // Construit le personnage choisi assis dans la cabine (sous "a" = l'objet Apparence du pick-up).
    // Le chauffeur s'appelle "Chauffeur" et sa tete "Chauffeur/Pivot tete" (comme avant).
    public static Transform ConstruireAssis(Transform a, Heros.Fiche f)
    {
        Transform ch = new GameObject("Chauffeur").transform;
        ch.SetParent(a, false);
        ch.localPosition = new Vector3(-0.42f, 0f, 0f);

        Transform corps = Pivot(ch, "Corps", Vector3.zero);
        Heros.Look L = Tenues.LookPorte(f).Copie();
        Os os = ConstruireDebout(corps, L);
        // assis : plus petit pour tenir sous le toit, bassin sur le siege
        float s = 0.82f;
        corps.localScale = Vector3.one * s;
        corps.localPosition = new Vector3(0f, 1.13f - 0.92f * s, 0.34f);
        os.torse.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        foreach (Transform h in new[] { os.hancheG, os.hancheD }) h.localRotation = Quaternion.Euler(-88f, 0f, 0f);
        foreach (Transform g in new[] { os.genouG, os.genouD }) g.localRotation = Quaternion.Euler(80f, 0f, 0f);

        // la robe / jebba / jupe : repliee sur les cuisses
        foreach (string n in new[] { "Jebba bas", "Ourlet", "Bande devant", "Jupe", "Rayure", "Sefseri" })
            foreach (Transform p in os.torse.GetComponentsInChildren<Transform>(true))
                if (p.name == n && p.parent == os.torse)
                {
                    if (n == "Sefseri") { p.localScale = new Vector3(p.localScale.x, 0.36f, p.localScale.z); p.localPosition = new Vector3(0f, 0.25f, p.localPosition.z); }
                    else p.gameObject.SetActive(false);
                }
        if (L.haut == Heros.Haut.Jebba || L.bas == Heros.Bas.JupeLongue || L.bas == Heros.Bas.Fouta || L.haut == Heros.Haut.Sefseri)
        {
            // un pan de tissu sur les cuisses
            Color c = L.haut == Heros.Haut.Jebba || L.haut == Heros.Haut.Sefseri ? L.haut1 : L.couleurBas;
            Atelier at = new Atelier(false);
            Piece(os.torse, "Tissu sur les cuisses", new Vector3(0f, 0.06f, 0.24f), new Vector3(0.4f, 0.06f, 0.5f), at.Mat(c));
        }
        // la canne et le couffin restent a la maison
        if (os.canne != null) os.canne.gameObject.SetActive(false);
        Transform couffin = os.mainG != null ? os.mainG.Find("Couffin") : null;
        if (couffin != null) couffin.gameObject.SetActive(false);

        // Les mains sur le volant (calcul des bras)
        for (int c = -1; c <= 1; c += 2)
        {
            Transform e = c < 0 ? os.epauleG : os.epauleD;
            Transform co = c < 0 ? os.coudeG : os.coudeD;
            Vector3 cible = ch.TransformPoint(new Vector3(c * 0.16f, 1.4f, 0.70f));
            Vector3 coudeVers = ch.TransformDirection(new Vector3(c * 0.8f, -1f, 0f));
            Bras(e, co, cible, coudeVers, 0.3f * s, 0.31f * s);
        }

        // La tete devient un enfant direct du chauffeur (le volant la fait tourner, la vue interieure la cache)
        os.tete.name = "Pivot tete";
        os.tete.SetParent(ch, true);

        // Le personnage realiste (Mixamo) assis au volant, s'il existe (avec l'animation "Driving" ou "Sitting Idle")
        if (ModeleReel.Disponible(f, true))
        {
            Transform siege = new GameObject("Siege (hanches)").transform;
            siege.SetParent(ch, false);
            siege.position = (os.hancheG.position + os.hancheD.position) * 0.5f;
            ModeleReel reel = ModeleReel.Creer(f, L, ch, 1.78f * 0.92f, true);
            if (reel != null)
            {
                reel.AlignerSur = siege;
                reel.CacherTeteInterieur = true;
                reel.Jouer(ModeleReel.Anim.Assis, 0f);
                ModeleReel.CacherFormes(ch);
            }
        }
        new GameObject(NomMarque(f)).transform.SetParent(ch, false);
        return ch;
    }

    // Plie un bras pour que la main touche "cible" (2 os : epaule -> coude -> main)
    public static void Bras(Transform epaule, Transform coude, Vector3 cible, Vector3 coudeVers, float l1, float l2)
    {
        Vector3 S = epaule.position;
        Vector3 d = cible - S;
        float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f);
        Vector3 dir = d.normalized;
        float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
        float angle = Mathf.Acos(cosA) * Mathf.Rad2Deg;
        Vector3 normale = Vector3.Cross(dir, coudeVers);
        if (normale.sqrMagnitude < 1e-6f) normale = Vector3.Cross(dir, Vector3.up);
        normale.Normalize();
        Vector3 hautBras = Quaternion.AngleAxis(-angle, normale) * dir;
        Vector3 E = S + hautBras * l1;
        Vector3 avant = epaule.parent != null ? epaule.parent.forward : Vector3.forward;
        epaule.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(avant, hautBras).normalized + hautBras * 0.0001f, -hautBras);
        Vector3 basBras = (cible - E).normalized;
        coude.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(avant, basBras).normalized + basBras * 0.0001f, -basBras);
    }

    // ------------------------------------------------------------------ Outils

    // Nom du repere pose dans le chauffeur : change quand le personnage OU sa tenue change
    public static string NomMarque(Heros.Fiche f) { return "Marque " + f.id + " " + Tenues.Signature(f) + (ModeleReel.Disponible(f, true) ? " reel" : ""); }

    public static Transform Pivot(Transform parent, string nom, Vector3 pos)
    {
        Transform t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    public static Transform Piece(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Collider col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col); }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go.transform;
    }

    // Fabrique les materiaux (un seul par couleur). Silhouette = tout noir (personnage pas encore debloque).
    public class Atelier
    {
        readonly bool silhouette;
        readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        Material ombre, or, argent;

        public Atelier(bool silhouette) { this.silhouette = silhouette; }

        public Material Mat(Color c, float lisse = 0.2f)
        {
            if (silhouette)
            {
                if (ombre == null) ombre = Creer(new Color(0.02f, 0.02f, 0.03f), 0.6f, 0f);
                return ombre;
            }
            c.a = 1f;
            Material m;
            if (cache.TryGetValue(c, out m) && m != null) return m;
            m = Creer(c, lisse, 0f);
            cache[c] = m;
            return m;
        }

        public Material Or()
        {
            if (silhouette) return Mat(Color.black);
            if (or == null) or = Creer(new Color(0.95f, 0.72f, 0.25f), 0.75f, 0.9f);
            return or;
        }

        public Material Argent()
        {
            if (silhouette) return Mat(Color.black);
            if (argent == null) argent = Creer(new Color(0.85f, 0.86f, 0.9f), 0.8f, 0.9f);
            return argent;
        }
    }

    public static Material Creer(Color c, float lisse, float metal)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", lisse);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        return m;
    }

    // Materiau qui brille (lanternes, neons, projecteurs)
    public static Material Lumineux(Color c, float intensite)
    {
        Material m = Creer(c, 0.5f, 0f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensite);
        return m;
    }
}
