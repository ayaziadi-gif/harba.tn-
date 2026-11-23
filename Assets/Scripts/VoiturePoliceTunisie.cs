using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - LA VOITURE DE POLICE TUNISIENNE - NOUVEAU
// Construite entierement par le code (aucun fichier 3D ni image a importer) :
//  - carrosserie BLANCHE, forme de petit SUV (capot, pare-brise, toit, vitres noires)
//  - 2 sortes : POLICE (bande BLEUE, "الشرطة" + POLICE)
//               GARDE NATIONALE (bande VERTE, "الحرس الوطني" + GARDE NATIONALE)
//  - filet ROUGE sous la bande, DRAPEAU TUNISIEN sur le capot
//  - plaques tunisiennes noires : 123 تونس 4567
//  - gyrophares BLEU et ROUGE sur le toit : ils clignotent pendant la poursuite
//  - phares, feux arriere rouges, retroviseurs, roues qui tournent
// Les ecritures en arabe sont des petites images rangees dans ce fichier (pas besoin de police d'ecriture).
// Ce script se met tout seul sur chaque voiture de police (PoliceChasseur).
// Rien a placer dans la scene. Choix : GenerateurRoutes -> Options Jeu -> Type Police.
[DisallowMultipleComponent]
public class VoiturePoliceTunisie : MonoBehaviour
{
    // ------------------------------------------------------------------ Mesures de la voiture (metres)

    const float ZMIN = -2.3f, ZMAX = 2.3f;              // longueur 4,6 m
    const float Y_BAS = 0.3f, Y_CEINTURE = 1.05f;       // bas de caisse, ligne des vitres
    const float Y_TOIT = 1.6f;
    const float RAYON_ROUE = 0.36f;
    const float Z_ROUE = 1.38f;                         // essieux a +1,38 m et -1,38 m
    const float X_ROUE = 0.86f;
    const float Z_CABINE_MIN = -2.15f, Z_CABINE_MAX = 1.1f;
    const int PIXELS_PAR_METRE = 128;

    // Profil de la caisse vue de cote (z = avant/arriere, y = hauteur)
    static readonly Vector2[] profilCaisse =
    {
        new Vector2(-2.22f, 0.32f), new Vector2(2.12f, 0.32f), new Vector2(2.25f, 0.5f),
        new Vector2(2.22f, 0.74f), new Vector2(2.0f, 0.86f), new Vector2(1.05f, 1.0f),
        new Vector2(-2.12f, 1.02f), new Vector2(-2.25f, 0.86f), new Vector2(-2.27f, 0.45f)
    };
    // 0 = carrosserie, -1 = pas de face
    static readonly int[] facesCaisse = { 0, 0, 0, 0, 0, 0, 0, 0, 0 };

    // Profil de la cabine (pare-brise, toit, lunette arriere)
    static readonly Vector2[] profilCabine =
    {
        new Vector2(1.08f, 1.0f), new Vector2(0.2f, 1.52f), new Vector2(0.05f, 1.56f),
        new Vector2(-1.75f, 1.58f), new Vector2(-1.95f, 1.52f), new Vector2(-2.12f, 1.02f)
    };
    // 1 = vitre, 0 = carrosserie, -1 = pas de face (le dessous est cache par la caisse)
    static readonly int[] facesCabine = { 1, 0, 0, 0, 1, -1 };

    // ------------------------------------------------------------------ Formes et materiaux partages

    class Habillage
    {
        public Material carrosserie, coteDroit, coteGauche, cabineDroite, cabineGauche;
    }

    static readonly Habillage[] habillages = new Habillage[2];   // 0 = Police, 1 = Garde nationale
    static Mesh meshCaisse, meshCabine;
    static Material matDrapeauCapot, matPlaqueTunisie;
    static Material matVitre, matNoir, matGrisFonce, matPneu, matJante, matPhare, matFeuArriere,
                    matGyroBleuAllume, matGyroBleuEteint, matGyroRougeAllume, matGyroRougeEteint;

    static readonly Color BLANC = new Color(0.94f, 0.95f, 0.96f);
    static readonly Color BLEU = new Color(0.06f, 0.2f, 0.55f);
    static readonly Color VERT = new Color(0.0f, 0.42f, 0.22f);
    static readonly Color ROUGE = new Color(0.9f, 0.0f, 0.08f);       // rouge du drapeau tunisien
    static readonly Color COULEUR_GYRO_BLEU = new Color(0.15f, 0.35f, 1f);
    static readonly Color COULEUR_GYRO_ROUGE = new Color(1f, 0.1f, 0.08f);
    static readonly Color NOIR = new Color(0.06f, 0.06f, 0.07f);

    // ------------------------------------------------------------------ Etat de cette voiture

    PoliceChasseur police;
    Transform modele;
    readonly List<Transform> roues = new List<Transform>();
    Renderer gyroGauche, gyroDroite;
    Light lumiereGauche, lumiereDroite;
    Vector3 dernierePosition;
    float angleRoues;
    float decalage;          // les voitures ne clignotent pas toutes en meme temps

    void Start()
    {
        police = GetComponent<PoliceChasseur>();

        // Cacher l'ancienne voiture en cubes (on ne la supprime pas)
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            r.enabled = false;

        int sorte = ChoisirSorte();
        Construire(sorte);
        decalage = Mathf.Abs(transform.position.x * 0.37f + transform.position.z * 0.13f) % 1f;
        dernierePosition = transform.position;
    }

    // 0 = Police, 1 = Garde nationale
    int ChoisirSorte()
    {
        OptionsJeu.TypePolice t = OptionsJeu.Actuel.typePolice;
        if (t == OptionsJeu.TypePolice.Police) return 0;
        if (t == OptionsJeu.TypePolice.GardeNationale) return 1;
        // Melange : toujours la meme sorte pour la meme voiture
        float s = police != null ? police.s : transform.position.x + transform.position.z;
        return Mathf.Abs(Mathf.RoundToInt(s * 0.37f)) % 2;
    }

    // ------------------------------------------------------------------ Construction

    void Construire(int sorte)
    {
        PreparerMateriaux();
        Habillage h = PreparerHabillage(sorte);

        modele = new GameObject("Voiture police (Tunisie)").transform;
        modele.SetParent(transform, false);

        // Caisse et cabine : 4 materiaux (cote droit, cote gauche, carrosserie, vitre)
        Piece("Caisse", meshCaisse, new[] { h.coteDroit, h.coteGauche, h.carrosserie, matVitre });
        Piece("Cabine", meshCabine, new[] { h.cabineDroite, h.cabineGauche, h.carrosserie, matVitre });

        // Avant : calandre, phares, pare-chocs, plaque
        Boite("Calandre", new Vector3(0f, 0.6f, 2.21f), new Vector3(1.1f, 0.2f, 0.1f), matNoir);
        Boite("Pare-chocs avant", new Vector3(0f, 0.38f, 2.2f), new Vector3(1.9f, 0.14f, 0.16f), matGrisFonce);
        // Plaque tunisienne (le cote visible d'un Quad regarde vers l'arriere : on le tourne)
        Primitive(PrimitiveType.Quad, "Plaque avant", new Vector3(0f, 0.48f, 2.285f), new Vector3(0.56f, 0.11f, 1f),
                  matPlaqueTunisie, Quaternion.Euler(0f, 180f, 0f), null);
        // Drapeau tunisien pose a plat sur le capot (lisible quand la voiture vient vers toi)
        Vector2 a = new Vector2(2.0f, 0.86f), b = new Vector2(1.05f, 1.0f);      // le capot, vu de cote
        Vector3 versArriere = new Vector3(0f, b.y - a.y, b.x - a.x).normalized;
        Vector3 dessus = new Vector3(0f, -versArriere.z, versArriere.y);          // perpendiculaire, vers le haut
        if (dessus.y < 0f) dessus = -dessus;
        Vector3 surCapot = new Vector3(0f, Mathf.Lerp(a.y, b.y, 0.45f), Mathf.Lerp(a.x, b.x, 0.45f)) + dessus * 0.006f;
        Primitive(PrimitiveType.Quad, "Drapeau capot", surCapot, new Vector3(0.6f, 0.4f, 1f), matDrapeauCapot,
                  Quaternion.LookRotation(-dessus, versArriere), null);
        for (int c = -1; c <= 1; c += 2)
        {
            Boite("Phare", new Vector3(c * 0.66f, 0.74f, 2.16f), new Vector3(0.42f, 0.09f, 0.14f), matPhare,
                  Quaternion.Euler(0f, c * 12f, c * -6f));
            Boite("Feu arriere", new Vector3(c * 0.72f, 0.86f, -2.22f), new Vector3(0.38f, 0.13f, 0.08f), matFeuArriere);
            Boite("Retroviseur", new Vector3(c * 1.0f, 1.1f, 0.95f), new Vector3(0.2f, 0.12f, 0.12f), h.carrosserie);
            Boite("Barre de toit", new Vector3(c * 0.62f, 1.6f, -0.8f), new Vector3(0.05f, 0.05f, 1.8f), matNoir);
        }

        // Arriere : pare-chocs, plaque
        Boite("Pare-chocs arriere", new Vector3(0f, 0.4f, -2.24f), new Vector3(1.9f, 0.16f, 0.14f), matGrisFonce);
        Primitive(PrimitiveType.Quad, "Plaque arriere", new Vector3(0f, 0.62f, -2.285f), new Vector3(0.56f, 0.11f, 1f),
                  matPlaqueTunisie, Quaternion.identity, null);

        // Rampe de gyrophares sur le toit
        Boite("Support rampe", new Vector3(0f, 1.62f, -0.45f), new Vector3(1.25f, 0.06f, 0.32f), matNoir);
        Boite("Haut-parleur", new Vector3(0f, 1.69f, -0.45f), new Vector3(0.18f, 0.1f, 0.26f), matNoir);
        gyroGauche = Boite("Gyrophare gauche", new Vector3(-0.34f, 1.7f, -0.45f), new Vector3(0.48f, 0.12f, 0.26f), matGyroBleuEteint)
                     .GetComponent<Renderer>();
        gyroDroite = Boite("Gyrophare droit", new Vector3(0.34f, 1.7f, -0.45f), new Vector3(0.48f, 0.12f, 0.26f), matGyroRougeEteint)
                     .GetComponent<Renderer>();
        lumiereGauche = Lumiere(new Vector3(-0.5f, 2.0f, -0.45f), COULEUR_GYRO_BLEU);
        lumiereDroite = Lumiere(new Vector3(0.5f, 2.0f, -0.45f), COULEUR_GYRO_ROUGE);

        // Roues
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                roues.Add(Roue(new Vector3(x * X_ROUE, RAYON_ROUE, z * Z_ROUE), x));
    }

    GameObject Piece(string nom, Mesh mesh, Material[] mats)
    {
        GameObject go = new GameObject(nom);
        go.transform.SetParent(modele, false);
        go.layer = gameObject.layer;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        return go;
    }

    GameObject Boite(string nom, Vector3 pos, Vector3 taille, Material mat)
    {
        return Boite(nom, pos, taille, mat, Quaternion.identity);
    }

    GameObject Boite(string nom, Vector3 pos, Vector3 taille, Material mat, Quaternion rot, Transform parent = null)
    {
        return Primitive(PrimitiveType.Cube, nom, pos, taille, mat, rot, parent);
    }

    GameObject Primitive(PrimitiveType type, string nom, Vector3 pos, Vector3 taille, Material mat, Quaternion rot, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Collider col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; Destroy(col); }   // aucune collision : seul le BoxCollider de PoliceChasseur compte
        go.transform.SetParent(parent != null ? parent : modele, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.layer = gameObject.layer;
        return go;
    }

    Transform Roue(Vector3 pos, int cote)
    {
        Transform pivot = new GameObject("Roue").transform;
        pivot.SetParent(modele, false);
        pivot.localPosition = pos;

        Quaternion axe = Quaternion.Euler(0f, 0f, 90f);
        Primitive(PrimitiveType.Cylinder, "Pneu", Vector3.zero, new Vector3(RAYON_ROUE * 2f, 0.12f, RAYON_ROUE * 2f), matPneu, axe, pivot);
        Primitive(PrimitiveType.Cylinder, "Jante", new Vector3(cote * 0.01f, 0f, 0f), new Vector3(0.44f, 0.12f, 0.44f), matJante, axe, pivot);
        // Deux rayons : on voit la roue tourner
        Boite("Rayon", new Vector3(cote * 0.125f, 0f, 0f), new Vector3(0.02f, 0.4f, 0.07f), matGrisFonce, Quaternion.identity, pivot);
        Boite("Rayon", new Vector3(cote * 0.125f, 0f, 0f), new Vector3(0.02f, 0.07f, 0.4f), matGrisFonce, Quaternion.identity, pivot);
        return pivot;
    }

    Light Lumiere(Vector3 pos, Color couleur)
    {
        GameObject go = new GameObject("Lumiere gyrophare");
        go.transform.SetParent(modele, false);
        go.transform.localPosition = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = couleur;
        l.range = 12f;
        l.intensity = 4f;
        l.enabled = false;
        return l;
    }

    // ------------------------------------------------------------------ Animation

    void LateUpdate()
    {
        if (modele == null) return;

        // Roues qui tournent selon la vitesse
        Vector3 d = transform.position - dernierePosition;
        dernierePosition = transform.position;
        float avance = Vector3.Dot(d, transform.forward);
        if (Mathf.Abs(avance) < 5f)   // pas de saut bizarre quand la voiture est replacee
            angleRoues = (angleRoues + avance / RAYON_ROUE * Mathf.Rad2Deg) % 360f;
        foreach (Transform r in roues)
            r.localRotation = Quaternion.Euler(angleRoues, 0f, 0f);

        // Gyrophares : allumes quand la sirene de PoliceChasseur est allumee (poursuite)
        bool allumee = police != null && police.sirene != null && police.sirene.enabled;
        bool gauche = false, droite = false;
        if (allumee)
        {
            // Double flash : gauche-gauche, puis droite-droite
            float phase = (Time.time * 1.6f + decalage) % 1f;
            gauche = phase < 0.09f || (phase > 0.16f && phase < 0.25f);
            droite = (phase > 0.5f && phase < 0.59f) || (phase > 0.66f && phase < 0.75f);
            // La lumiere de la sirene suit les gyrophares : bleu, puis rouge
            police.sirene.color = phase < 0.5f ? COULEUR_GYRO_BLEU : COULEUR_GYRO_ROUGE;
        }
        AllumerGyro(gyroGauche, lumiereGauche, gauche, matGyroBleuAllume, matGyroBleuEteint);
        AllumerGyro(gyroDroite, lumiereDroite, droite, matGyroRougeAllume, matGyroRougeEteint);
    }

    static void AllumerGyro(Renderer r, Light l, bool allume, Material matAllume, Material matEteint)
    {
        if (r != null) r.sharedMaterial = allume ? matAllume : matEteint;
        if (l != null) l.enabled = allume;
    }

    // ------------------------------------------------------------------ Materiaux

    static Material Mat(Color c, float brillance = 0.3f)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillance);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillance);
        return m;
    }

    static Material MatLumineux(Color c, float force)
    {
        Material m = Mat(c, 0.8f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * force);
        return m;
    }

    static Material MatTexture(Texture2D t)
    {
        Material m = Mat(Color.white, 0.65f);   // peinture brillante
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        m.mainTexture = t;
        return m;
    }

    // Les objets crees par le code peuvent etre effaces par Unity quand la scene recharge :
    // on verifie a chaque fois et on les refait si besoin.
    static void PreparerMateriaux()
    {
        if (matVitre == null) matVitre = Mat(new Color(0.08f, 0.1f, 0.13f), 0.9f);
        if (matNoir == null) matNoir = Mat(NOIR, 0.4f);
        if (matGrisFonce == null) matGrisFonce = Mat(new Color(0.18f, 0.18f, 0.2f), 0.2f);
        if (matPneu == null) matPneu = Mat(new Color(0.05f, 0.05f, 0.05f), 0.05f);
        if (matJante == null) matJante = Mat(new Color(0.7f, 0.72f, 0.75f), 0.7f);
        if (matPhare == null) matPhare = MatLumineux(new Color(1f, 0.97f, 0.88f), 1.5f);
        if (matFeuArriere == null) matFeuArriere = MatLumineux(new Color(0.8f, 0.05f, 0.05f), 0.8f);
        if (matGyroBleuAllume == null) matGyroBleuAllume = MatLumineux(new Color(0.2f, 0.45f, 1f), 6f);
        if (matGyroBleuEteint == null) matGyroBleuEteint = Mat(new Color(0.05f, 0.12f, 0.45f), 0.9f);
        if (matGyroRougeAllume == null) matGyroRougeAllume = MatLumineux(new Color(1f, 0.12f, 0.08f), 6f);
        if (matGyroRougeEteint == null) matGyroRougeEteint = Mat(new Color(0.4f, 0.03f, 0.03f), 0.9f);
        if (matPlaqueTunisie == null || matPlaqueTunisie.mainTexture == null)
            matPlaqueTunisie = MatTexture(TexturePlaque());
        if (matDrapeauCapot == null || matDrapeauCapot.mainTexture == null)
            matDrapeauCapot = MatTexture(TextureDrapeauCapot());
        if (meshCaisse == null)
            meshCaisse = Extruder("Caisse police", profilCaisse, facesCaisse, 0.96f, 0.9f, ZMIN, ZMAX, Y_BAS, Y_CEINTURE);
        if (meshCabine == null)
            meshCabine = Extruder("Cabine police", profilCabine, facesCabine, 0.88f, 0.7f, Z_CABINE_MIN, Z_CABINE_MAX, 1.0f, Y_TOIT);
    }

    static Habillage PreparerHabillage(int sorte)
    {
        Habillage h = habillages[sorte];
        if (h != null && h.carrosserie != null && h.coteDroit != null && h.coteGauche != null &&
            h.cabineDroite != null && h.cabineGauche != null && h.coteDroit.mainTexture != null)
            return h;

        h = new Habillage();
        h.carrosserie = Mat(BLANC, 0.65f);
        h.coteDroit = MatTexture(TextureCote(sorte, false));
        h.coteGauche = MatTexture(TextureCote(sorte, true));
        h.cabineDroite = MatTexture(TextureCabine(BLANC, false));
        h.cabineGauche = MatTexture(TextureCabine(BLANC, true));
        habillages[sorte] = h;
        return h;
    }

    // ------------------------------------------------------------------ Images generees (bandes, POLICE)

    // La bande de couleur, droite, au milieu des portes
    const float BANDE_BAS = 0.47f, BANDE_HAUT = 0.71f;

    static Texture2D NouvelleTexture(int l, int h)
    {
        Texture2D t = new Texture2D(l, h, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 4;
        return t;
    }

    // Cote de la caisse. "gauche" : l'image est lue de l'arriere vers l'avant (pour que les mots ne soient pas a l'envers)
    static Texture2D TextureCote(int sorte, bool gauche)
    {
        Color fond = BLANC;
        Color bande = sorte == 0 ? BLEU : VERT;
        int L = Mathf.RoundToInt((ZMAX - ZMIN) * PIXELS_PAR_METRE);
        int H = Mathf.RoundToInt((Y_CEINTURE - Y_BAS) * PIXELS_PAR_METRE);
        Texture2D t = NouvelleTexture(L, H);
        Color[] px = new Color[L * H];
        Color fondFonce = fond * 0.72f; fondFonce.a = 1f;

        for (int i = 0; i < L; i++)
        {
            float z = ZCol(i, L, ZMIN, ZMAX, gauche);
            for (int j = 0; j < H; j++)
            {
                float y = Y_BAS + (j + 0.5f) / PIXELS_PAR_METRE;
                Color c = fond;

                if (y > BANDE_BAS && y < BANDE_HAUT) c = bande;                    // grande bande bleue ou verte
                else if (y > BANDE_BAS - 0.045f && y <= BANDE_BAS) c = ROUGE;      // filet rouge (le drapeau)

                // Joints des portes et poignees
                if (y > BANDE_HAUT && (Mathf.Abs(z - 0.95f) < 0.008f || Mathf.Abs(z + 0.12f) < 0.008f || Mathf.Abs(z + 1.2f) < 0.008f))
                    c = fondFonce;
                if (y > 0.93f && y < 0.965f && (Mathf.Abs(z - 0.2f) < 0.09f || Mathf.Abs(z + 0.85f) < 0.09f))
                    c = fondFonce;

                if (y < 0.37f) c = new Color(0.16f, 0.16f, 0.18f);       // bas de caisse noir

                // Passages de roues (le haut des roues rentre dans la carrosserie)
                for (int k = -1; k <= 1; k += 2)
                {
                    float dz = z - k * Z_ROUE, dy = y - RAYON_ROUE;
                    float dist = Mathf.Sqrt(dz * dz + dy * dy);
                    if (dist < RAYON_ROUE + 0.07f) c = new Color(0.03f, 0.03f, 0.03f);
                    else if (dist < RAYON_ROUE + 0.12f) c = new Color(0.14f, 0.14f, 0.15f);   // elargisseur noir
                }
                px[j * L + i] = c;
            }
        }

        // Entre les deux roues : l'arabe en blanc dans la bande, le francais au-dessus
        int centre = Col(-0.05f, L, ZMIN, ZMAX, gauche);
        int basBande = Mathf.RoundToInt((BANDE_BAS + 0.012f - Y_BAS) * PIXELS_PAR_METRE);
        int dessusBande = Mathf.RoundToInt((BANDE_HAUT + 0.035f - Y_BAS) * PIXELS_PAR_METRE);
        if (sorte == 0)
        {
            Image(px, L, H, ARABE_CHORTA, ARABE_CHORTA_L, ARABE_CHORTA_H, centre, basBande, Color.white);
            EcrireTexte(px, L, H, "POLICE", centre, dessusBande, 3, bande);
        }
        else
        {
            Image(px, L, H, ARABE_HARASS, ARABE_HARASS_L, ARABE_HARASS_H, centre, basBande, Color.white);
            EcrireTexte(px, L, H, "GARDE NATIONALE", centre, dessusBande, 2, bande);
        }

        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    // Drapeau tunisien sur le capot (le fond est de la meme couleur que la voiture)
    static Texture2D TextureDrapeauCapot()
    {
        int L = 120, H = 80;
        Texture2D t = NouvelleTexture(L, H);
        Color[] px = new Color[L * H];
        for (int k = 0; k < px.Length; k++) px[k] = BLANC;
        Drapeau(px, L, H, 6, 6, 108, 68);
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    // Plaque tunisienne : fond noir, chiffres blancs, "تونس" au milieu
    static Texture2D TexturePlaque() { return TexturePlaque("123", "4567"); }

    // Plaque tunisienne pour la voiture du JOUEUR (comme une vraie : "214 تونس 2998")
    static readonly Dictionary<string, Material> matsPlaqueJoueur = new Dictionary<string, Material>();
    public static Material MateriauPlaque(string gauche, string droite)
    {
        string cle = gauche + "|" + droite;
        if (matsPlaqueJoueur.TryGetValue(cle, out Material m) && m != null && m.mainTexture != null) return m;
        m = MatTexture(TexturePlaque(gauche, droite));
        matsPlaqueJoueur[cle] = m;
        return m;
    }

    static Texture2D TexturePlaque(string gauche, string droite)
    {
        int L = 190, H = 37;
        Texture2D t = NouvelleTexture(L, H);
        Color[] px = new Color[L * H];
        for (int j = 0; j < H; j++)
            for (int i = 0; i < L; i++)
            {
                bool bord = i < 2 || j < 2 || i >= L - 2 || j >= H - 2;
                px[j * L + i] = bord ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.04f, 0.04f, 0.05f);
            }
        int bas = (H - 14) / 2;
        EcrireTexte(px, L, H, gauche, 30, bas, 2, Color.white);       // a gauche
        Image(px, L, H, ARABE_TOUNES, ARABE_TOUNES_L, ARABE_TOUNES_H, L / 2, (H - ARABE_TOUNES_H) / 2, Color.white);
        EcrireTexte(px, L, H, droite, L - 32, bas, 2, Color.white);   // a droite
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    // Le drapeau : fond rouge, disque blanc, croissant rouge et etoile rouge
    static void Drapeau(Color[] px, int L, int H, int x0, int y0, int l, int h)
    {
        Vector2 c = new Vector2(x0 + l * 0.5f, y0 + h * 0.5f);
        float R = h * 0.25f;                          // disque blanc : la moitie de la hauteur
        for (int j = y0; j < y0 + h; j++)
            for (int i = x0; i < x0 + l; i++)
            {
                if (i < 0 || j < 0 || i >= L || j >= H) continue;
                Vector2 p = new Vector2(i + 0.5f, j + 0.5f);
                Color col = ROUGE;
                if ((p - c).magnitude < R)
                {
                    col = Color.white;
                    bool croissant = (p - c).magnitude < R * 0.75f &&
                                     (p - (c + new Vector2(R * 0.19f, 0f))).magnitude > R * 0.6f;
                    bool etoile = DansEtoile(p, c + new Vector2(R * 0.2f, 0f), R * 0.38f, R * 0.15f);
                    if (croissant || etoile) col = ROUGE;
                }
                px[j * L + i] = col;
            }
    }

    // Etoile a 5 branches (une branche vers la gauche, vers le croissant)
    static bool DansEtoile(Vector2 p, Vector2 centre, float rGrand, float rPetit)
    {
        Vector2[] pts = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            float ang = Mathf.PI + k * Mathf.PI / 5f;
            float r = k % 2 == 0 ? rGrand : rPetit;
            pts[k] = centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
        }
        bool dedans = false;   // test "pair / impair"
        for (int a = 0, b = pts.Length - 1; a < pts.Length; b = a++)
            if ((pts[a].y > p.y) != (pts[b].y > p.y) &&
                p.x < (pts[b].x - pts[a].x) * (p.y - pts[a].y) / (pts[b].y - pts[a].y) + pts[a].x)
                dedans = !dedans;
        return dedans;
    }

    // Colle une petite image (ecriture arabe) dans la texture, centree sur centreX
    static void Image(Color[] px, int L, int H, string base64, int l, int h, int centreX, int basY, Color couleur)
    {
        byte[] a = System.Convert.FromBase64String(base64);
        int x0 = centreX - l / 2;
        for (int ligne = 0; ligne < h; ligne++)
            for (int col = 0; col < l; col++)
            {
                float force = a[ligne * l + col] / 255f;
                if (force <= 0f) continue;
                int x = x0 + col, y = basY + (h - 1 - ligne);   // la ligne 0 est en haut
                if (x < 0 || x >= L || y < 0 || y >= H) continue;
                Color avant = px[y * L + x];
                px[y * L + x] = Color.Lerp(avant, couleur, force);
            }
    }

    // Cote de la cabine : vitres teintees, montants noirs
    static Texture2D TextureCabine(Color fond, bool gauche)
    {
        float yMin = 1.0f, yMax = Y_TOIT;
        int L = Mathf.RoundToInt((Z_CABINE_MAX - Z_CABINE_MIN) * PIXELS_PAR_METRE);
        int H = Mathf.RoundToInt((yMax - yMin) * PIXELS_PAR_METRE);
        Texture2D t = NouvelleTexture(L, H);
        Color[] px = new Color[L * H];
        Color vitre = new Color(0.09f, 0.11f, 0.15f);
        Color reflet = new Color(0.2f, 0.24f, 0.3f);

        for (int i = 0; i < L; i++)
        {
            float z = ZCol(i, L, Z_CABINE_MIN, Z_CABINE_MAX, gauche);
            for (int j = 0; j < H; j++)
            {
                float y = yMin + (j + 0.5f) / PIXELS_PAR_METRE;
                Color c = fond;
                if (y > 1.08f && DistanceInterieure(profilCabine, new Vector2(z, y)) > 0.065f)
                {
                    c = vitre;
                    if (Mathf.Abs((z + y * 0.8f) % 0.9f) < 0.05f) c = reflet;   // petit reflet
                    if (Mathf.Abs(z + 0.15f) < 0.06f || Mathf.Abs(z + 1.24f) < 0.07f) c = NOIR;   // montants B et C
                }
                px[j * L + i] = c;
            }
        }
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    static float ZCol(int i, int L, float zMin, float zMax, bool gauche)
    {
        float u = (i + 0.5f) / L;
        return gauche ? Mathf.Lerp(zMax, zMin, u) : Mathf.Lerp(zMin, zMax, u);
    }

    static int Col(float z, int L, float zMin, float zMax, bool gauche)
    {
        float u = (z - zMin) / (zMax - zMin);
        if (gauche) u = 1f - u;
        return Mathf.RoundToInt(u * L);
    }

    // Distance d'un point au bord d'un profil convexe (negative = dehors)
    static float DistanceInterieure(Vector2[] profil, Vector2 p)
    {
        float aire = 0f;
        for (int i = 0; i < profil.Length; i++)
        {
            Vector2 a = profil[i], b = profil[(i + 1) % profil.Length];
            aire += a.x * b.y - b.x * a.y;
        }
        float sens = aire > 0f ? 1f : -1f;
        float mini = float.MaxValue;
        for (int i = 0; i < profil.Length; i++)
        {
            Vector2 a = profil[i], b = profil[(i + 1) % profil.Length];
            Vector2 e = b - a;
            float d = sens * (e.x * (p.y - a.y) - e.y * (p.x - a.x)) / e.magnitude;
            mini = Mathf.Min(mini, d);
        }
        return mini;
    }

    // Ecritures en arabe, dessinees a l'avance (1 octet par pixel : 0 = vide, 255 = plein)
    // "الشرطة"
    const int ARABE_CHORTA_L = 97, ARABE_CHORTA_H = 26;
    const string ARABE_CHORTA =
        "AAAAAAAAAAAAAAAAAAAABABp//n++SIAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABABb//r+/i0ABgCH//r++AAAAAAAAAAAAAAAAAAAAAQAaf/6//oiAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAW//7//8tAAYAiP/7//kAAAAAAAAAAAAAAAAAAAAEAGn/+v/6IgACAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAAAAAAAAAAAAAAAAAAEAFv/+///LQAGAIj/+//5AAAAAAAAAAAAAAAAAAAABABp//r/+iIAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABABb//v//y0ABgCI//v/+QAAAAIEAQEEAgAAAAAAAAQAaf/6//oiAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAGZ0CAAAAAAAAAAAAAAAAAQAW//7//8tAAYAiP/7//kAAAAAAAAAAAAAAAAAAAAEAGn/+v/6IgACAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAgT8/xcCAQAAAAAAAAAAAAAEAFv/+///LQAGAIj/+//5AAIATp4tLJ5OAAIAAAAABABp//r/+iIAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAUl8AAAAAAAAAAAAAAAAABABb//v//y0ABgCI//v/+QAEAI//VFL/kAAFAAAAAAQAaf/6//oiAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAiUw4AUS0AAQAAAAAAAAAAAAQAW//7//8tAAYAiP/7//kAAQAiRRUVRSQBAgAAAAAEAGn/+v/6IgACAAADBAMDBAQCAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAUAfP9sQ/+lAAUAAQEBAQAAAAAEAFv/+///LQAGAIj/+//5AAABAAAAAAAAAAAAAAAABABp//r/+iIAAgIBAAAAAAAAAAMBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAQECAD6PNSCPUgACAAAAAAAAAAAABABb//v//y0ABgCI//v/+QACAAAAEFrOysrLJgACAAQAaf/6//oiAAUAAD+IrKyXaycAAAEAAAAAAAAAAAACAwMDAwAAAAAAAAAAAAAAAAAAAAAAAAABAAa0y8bLcwADAAQAW//7//8tAAYAiP/7//kCAAZrv+j9/////zoAAwAEAGn/+v/6IgIANL3////////5nA8AAQAAAAAAAAAAAAAAAAAAAAAAAAAEBwYHBQAAAgcIBwsIAQAI7P///5cABAAEAFv/+///LQAGAIj/+//5ACHK//////39+vxKAAMABABp//r/+iQAafn/+v7////7///GCQIBAAAAAAABAC9MSUw/AAAAAAMAj+Da4LoAAwB44NvgzA0ACeD89/yQAAQABABb//v//y0ABgCI//v/+RXZ//n//+j+//v/awIEAAQAaf/6//wQdP/++f/xoZfe//34/2EABAAAAAAABABs/////x0BAgAEAaX////YAAQBlf////MTAAnh//n/kAEEAAQAW//7//8tAAYAiP/7//mV//n+6EQP6P/6/58ABwQIBGv/+v/ujv/8/P+7JAAAEPH++v2SAAQAAAAAAAIAJ/v8+P9qAAgEBwCo/vj+5AgGAaf9+f71GQQL5//5/5oACAQIAGH/+///LQAGAIj/+//53/36/68AD9L//P7sKgAAAABe//v//f/+/P+yAAAHOaz9/vr+gQAEAAAAAAABABbx//z+4BgAAAAY5/79/P9VAADa//z8/1QANPz+/f7eEQAAAAC2//v//ioABgCI//v/+eT8/P/62+r8+//+//Cbk5SSv//9///+//7/rpKu1P///vz7/zcAAwAAAAAAAQAU7//+/v/hmZSY3//+/f3+64mt//7//f/oitn//f/+/9qXlJPE//7+/vMWAAYAiP/7//mQ///////////++/v////////7/Pv7+/v8+//////7+f///4oAAgAAAAAAAAIBIvv//v/6///////6/P/9+/////v/9//8/////fz+/Pr///////r8+P/HAAIEAIb79/v1B4rm///+8L6i///////////////////////////////9zl4AAgAAAAAAAAAFAFT//P/////////////e/////////065///+////////////////////SAADBACR/////wAADjA4LRcAAECMp6ioqKioqKioqKioqKioqKiik3tZLAAAAQAAAAAAAAAEAADI//z+9YCfqKiop6VoC1yszdrQp0MADYjd8O3bpT1tp6eoqKioqKeYQAABAAMAWqimqKQBAwAAAAAAAQMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAwAAAgMEBAQAAAai//37/60AAAAAAAAAAAAAAAADAAAAAwAABhYSBQAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAABAgMCAQAAAwQDAwMDAwMDAwMDAwMDAwMDAwQEBAQCAQAAAAAAAAAABErM//z7/+4hBQYDAwMDBAQBAwMAAAADAwABAwAAAAADAwMEAwMDAwMDAwQDAAAAAAACAwMDAwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAuSVZxnNb///r7//M/AAIAAAAAAAAAAAAAAAEAAAAAAAABAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAMAtP//////+/3//9AzAAMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADAKz++v//////028HAAMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAwCq+e3lz618PwYAAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    // "الحرس الوطني"
    const int ARABE_HARASS_L = 190, ARABE_HARASS_H = 26;
    const string ARABE_HARASS =
        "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//ccAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAABAQEBAAAAAAABAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACAIvHyMS4pYdfNREAAAAAAAAABABj//v//igABgCL//v/+QAAAAAAAAAAAAAAAAAAAQQDAQACBAEAAAAAAAAAAAAAAAAAAAMAUP/8/v84AAYAADWAqa2bcjIAAAEAAAAAAgAAAAAAAAAAAAEAAAADAE3//P3/OwAHAHT/+v/3HAACAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAKHLxsuOAAIAAAAAAAAAAAMDAwMBAAAAAgDG///////////qwIdJEwAAAAQAY//7//4oAAYAi//7//kAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAQAAAAADBwgHBgEAAAADAFD//P7/OAIAJa7/////////sB8AAQAAAQAQWIylq6GIVAkAAQAAAwBN//z9/zsABwB0//r/9xwAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAQcGBgcBAAAAAwcGBgYBAQDT////ugADAAAAAAAAAAAAAAAAAAAAAAIAyv///////////////+gdAAIEAGP/+//+KAAGAIv/+//5AAAAAAAAAAAAAAAAAQAHcrTMzrVwDAABAAMAY+Db39gbAAIAAwBQ//z+/zwAVe7//P3////7/v/fGAEBAgBD4v/////////PGgECAAMATf/8/f87AAcAdP/6//ccAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAS+4NrgiAAHAGHg29/aHQAAyPz3/LAAAwAAAAAAAQALTEtKTBsBAQABAGF4cH6Vrszj9P78+v3+JAACBABj//v//igABgCL//v/+QIBAQEAAAAAAAAAAQIXxv///////9IaAgIEAXT////+HwACAAMAUP/8/v8mWP//+f/6q5PU/v74/4gABQER6//6+/////v5/68AAwADAE3//P3/OwAHAHT/+v/3HAACAAAAAAAAAAAAAAEBAQEBAAAAAAQApf///9QBBAB7/////yYAAcr/+f+yAAMAAAAAAAEACun///+UAAQAAAAAAAAAAAAAJL/+/f7//ycAAgQBY//7//4oAAYAi//7//kAAAAAAAMAAAAAAAMAoP/4/P////j/twAGCQB4/fj9+iADBgQHBFP//P/5jPz++//PMgAAANz++v23AAYAUf/7/f+gUsz//Pz+LAQGCAFS//v9/zsABwB0//r/9xwAAgAAAAAAAAAAAAAAAAAAAAEAAAAEAFf++f32GwQCj/35/f0uBADQ//n/sgADAAAAAAAAAwCj/Pf83wQDBQQEBwcEAAAGaOP//Pz8/8kJBQUIAGr/+v/+KAAGAIv/+//5TcrIycglAAIAAAABANH7/P/olen/+f9gAAAEyf/9/P91AAAAAABD//z//f///P7KAAADL5n6/fv9qAAIAG/9+v79HwAe/f76/2YAAAAAqv/8/v84AAcAdP/6//ccAAIAAAAAAAAAAAEAFb/Lxs1iAAMAAgAk+//7/24AAMf/+/v/cAAb8v76/qYABAAAAAAAAAQAiv/7/P97AAAAAAAAACJpzf//+v///P7dJAAAAAC+//z//CUABgCL//v/+cX////QAgIAAAAAAwC8//n/vwAu8/v8+p2Szf/+/P3+/aySk5OStP/+///+/v3/vY+qzvz///35/1oACABi//r+/9aaoPz//f/NkpWSvv/+/v/7IwAGAHT/+v/3HAACAAAAAAAAAAAEAHn/////JQACAAEAE+7//f7xjKH//v/9//OLyv/++/96AAQAAAAAAAAEAIf/+//+/7KSk5SetNP4///4/v/TlP/7/+2fk5PH//7+/vASAAUAi//7//np/Pf9jwAIAwMDBAYFKsf++/+8AGX/+vz////6/P//+/z////////7/Pv7+/v8+//////8+P7//6oDAgIBGvP/+/v////////////////6/Pn+1gMBBQBy+/b78xwAAgAAAAAAAAAAAQHN/Pb9tAACAAABABDs//7/////+/75//z////9+/z+JwACAAAAAAAABAGb//v//fv//////////vz///uSDwDE//n///////r8+P/CAAIEAIn79/v16v77/7sCAAAAAAAAAAKA//z+/zQAlv////////+q2P//////////////////////////////13MCAQEAAgBK5////////////////////////1YAAwQAe/////8eAAIAAAAAAAAAAgAX8//6/3gBBAAAAgEi+v/++f//////W6H/////////dwADAAAAAAAAAAMA0//9////////////////25MvAAADGcb////////////+QgADBACU/////7z/+/7/y3ZXTlBdeabi//36//4kAQBOmqeop6VqABuLp6ioqKioqKioqKioqKioqKijlX9dMgQAAAAAAAACABRbiaOf3f/+/v/GqKqoqKinm0gAAQADAE2opaijEgABAAAAAAAAAAIALP//+/9ZAQQAAAUAZ//6/9FeztGtTwAFetfv7t+1UAACAAAAAAAAAgYAV//9/P+1iqqoqKegj3VTLQYAAAMBAQADU5CmqKioqKeWPQABAAMAXKimqKQ5+v/6+/////////////z///1wAAIBAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAwEAAgMDAwYAAAAAF+H+/f3/JQAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAACACv+//v/XwAIBAUAEd/++v69AAAAAAACAAADFRMHAAACAAEDAwQEAgAARfH9/fv/KwAAAAAAAAAAAAAABAIAAAABAAAAAAAAAAAAAAACAAAAAAAAAAAAAErk////////////////6KE1AAIAAAMEAwMDBAQAAgQDAwMDAwMDAwMDAwMDAwMDAwQEBAQCAQAAAAAAAAAAAAASYuv//vr/wAMGBAMDAwMEAwAAAAAAAgMDAwMAAAAAAAAAAAAAAQAT8P77/8EEAAAAHsf//fv/dAMEAAMDAAEDAAAAAAIDAAAAAAAAAAAgjP3//fr/iQAHAwMDAwQEBAQCAQAAAAAAAAEDBAMDAwMDAwQDAAAAAAACAwMDAwMAFHS1ztve4eDYxqd6RREAAAIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAqPz9LXn+t4////Pr/9S0BAwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACALr/+/7/y3hpkuv//fv/4xEBAgAAAAAAAAEBAQEAAAEAEEZQZIe69P/++/7/pAEDAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAwAAAAAECgkHBQAAAAAAAwIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAq//////////6/v//40AAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAwA7///8/P//////+v3/8jgAAgAAAAAAAAAAAAAAAAADAD/////////6///9gwACAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABBAYASdxoGt2YAwcDAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAKP++//////////ZgRQAAgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACAFjr/////Pz9////wS8AAgAAAAAAAAAAAAAAAAAAAwA8/vz//////+6mMwABAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAFr/gCL/tQADAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABACh+vLv5tW+nXI+CQAAAwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAMAIojL6/j7892qUgAAAwAAAAAAAAAAAAAAAAAAAAMAO/rz69m9lV0fAAADAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    // "تونس"
    const int ARABE_TOUNES_L = 54, ARABE_TOUNES_H = 15;
    const string ARABE_TOUNES =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAgQEBAEAAAIAHfhkAAQAAAAAAAAAAAAAAAABABP/aoX/AAAAAAAAAAAAAQEBAAAAAAEBAQAAAAAAAAAAAAEAFalFAAMAAAACBAQEBAQBAAABAAqLOEaLAAAAAAAAAAAAAAAAAAAAAAAAAAEANXp4eBIAAQAAAAAAAAAAAAIAAAAAAAAAAgAAAAAAAAAAAAAAAAAAAAAEEA4PBAAABg8ODgYAeP///ygAAgACDxIRBgAAAQAjZ4mPhGEYAAEAAAAQEBEPAQQEBAIAAQAU3unrdAEAZuvn6SkAcPv4+CUABAAl6efrYwAHAF/2///////nLAEDAQG86uq1AAAAAAAAAAIAxf//uQAEf////zIEcf/8/SIECAQl////bgACD+//+u7G/vj/ugMHBQDR///JC36GiEkAAgQAf/787hAAqP31/lIAlP/4/1AAAABT/vf9awAAM/76/3EAjv/7+hEAABLr/f7Daf///0EAAwQAYP/5/7qI9P7//NuN9P76/euWjZbs/vn/VwAAKv/6/NeQt//9/6eLjtD/+fyvw/v7zwABAAQBYP/7///////a///////////////////5GwADA7f//////////v////////9f6v//owIEAAYAj//91NX97ocZu/////Sr1u3p6urs7NxcAAIBAA6Jz+fj9////+7q6uvs55ED8P7/nQAHBAAY6vz+kgwyFQAAADRLQBwABREREREREQUAAQMEBAEAAAA08P397B0REhERDAAA2v394yIAACfN//f/UwAAAAIBAQAAAAADAAAAAAAAAAACAAAAAAAAFFne//f/kgAAAAAAAAIAgv/6/+6zuPT/+v+7AwMDAQAAAAIDAwIAAQEBAQEBAQECAGSMkaXD6v/////OEAMCAQEBAQAACrX//////////7IQAQEAAAAAAAAAAAAAAAAAAAAAAAADAMH/////////7pMPAAEAAAAAAAAAAAR0y+z39ui5WgAAAQAAAAAAAAAAAAAAAAAAAAAAAAADAK727ejZwp1lIAAAAQAAAAAAAAAA";

    // Petite police de lettres 5 x 7 (seulement les lettres utiles)
    static readonly Dictionary<char, string[]> lettres = new Dictionary<char, string[]>
    {
        { 'P', new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" } },
        { 'O', new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" } },
        { 'L', new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" } },
        { 'I', new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" } },
        { 'C', new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" } },
        { 'E', new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" } },
        { 'G', new[] { "01111", "10000", "10000", "10011", "10001", "10001", "01111" } },
        { 'A', new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" } },
        { 'R', new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" } },
        { 'D', new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" } },
        { 'N', new[] { "10001", "11001", "10101", "10101", "10011", "10001", "10001" } },
        { 'T', new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" } },
        { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
        { '2', new[] { "01110", "10001", "00001", "00110", "01000", "10000", "11111" } },
        { '3', new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" } },
        { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
        { '5', new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" } },
        { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
        { '7', new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" } },
        { '8', new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" } },
        { '9', new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" } },
        { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
    };

    static void EcrireTexte(Color[] px, int L, int H, string texte, int centreX, int basY, int taille, Color couleur)
    {
        int largeurLettre = 5 * taille, espace = taille + 2;
        int total = texte.Length * largeurLettre + (texte.Length - 1) * espace;
        int x0 = centreX - total / 2;
        for (int n = 0; n < texte.Length; n++)
        {
            if (!lettres.TryGetValue(texte[n], out string[] motif)) continue;
            int lx = x0 + n * (largeurLettre + espace);
            for (int ligne = 0; ligne < 7; ligne++)
                for (int col = 0; col < 5; col++)
                {
                    if (motif[ligne][col] != '1') continue;
                    for (int a = 0; a < taille; a++)
                        for (int b = 0; b < taille; b++)
                        {
                            int x = lx + col * taille + a;
                            int y = basY + (6 - ligne) * taille + b;   // la ligne 0 est en haut
                            if (x >= 0 && x < L && y >= 0 && y < H) px[y * L + x] = couleur;
                        }
                }
        }
    }

    // ------------------------------------------------------------------ Formes generees

    // Fabrique une forme a partir d'un profil vu de cote (z, y), "etire" sur la largeur.
    // La largeur peut diminuer vers le haut (cabine plus etroite en haut).
    // Sous-parties : 0 = cote droit (image), 1 = cote gauche (image), 2 = carrosserie, 3 = vitre.
    static Mesh Extruder(string nom, Vector2[] profil, int[] faces, float demiBas, float demiHaut,
                         float zMin, float zMax, float yMin, float yMax)
    {
        float pyMin = float.MaxValue, pyMax = float.MinValue;
        Vector2 milieu = Vector2.zero;
        foreach (Vector2 p in profil)
        {
            pyMin = Mathf.Min(pyMin, p.y);
            pyMax = Mathf.Max(pyMax, p.y);
            milieu += p;
        }
        milieu /= profil.Length;

        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int>[] tris = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        int n = profil.Length;

        // Les deux cotes
        for (int cote = 0; cote < 2; cote++)
        {
            float signe = cote == 0 ? 1f : -1f;
            int debut = v.Count;
            foreach (Vector2 p in profil)
            {
                v.Add(new Vector3(signe * Demi(p.y), p.y, p.x));
                float u = (p.x - zMin) / (zMax - zMin);
                if (cote == 1) u = 1f - u;
                uv.Add(new Vector2(u, (p.y - yMin) / (yMax - yMin)));
            }
            List<int> t = new List<int>();
            for (int i = 1; i < n - 1; i++) { t.Add(debut); t.Add(debut + i); t.Add(debut + i + 1); }
            // Les faces doivent regarder vers l'exterieur
            Vector3 normale = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
            if (normale.x * signe < 0f) Retourner(t);
            tris[cote].AddRange(t);
        }

        // Le tour (avant, capot, toit, arriere, dessous)
        for (int i = 0; i < n; i++)
        {
            if (faces[i] < 0) continue;
            Vector2 a = profil[i], b = profil[(i + 1) % n];
            int debut = v.Count;
            v.Add(new Vector3(Demi(a.y), a.y, a.x));
            v.Add(new Vector3(Demi(b.y), b.y, b.x));
            v.Add(new Vector3(-Demi(b.y), b.y, b.x));
            v.Add(new Vector3(-Demi(a.y), a.y, a.x));
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
            List<int> t = new List<int> { debut, debut + 1, debut + 2, debut, debut + 2, debut + 3 };
            Vector3 normale = Vector3.Cross(v[debut + 1] - v[debut], v[debut + 2] - v[debut]);
            Vector2 m = (a + b) * 0.5f - milieu;
            if (normale.z * m.x + normale.y * m.y < 0f) Retourner(t);
            tris[faces[i] == 1 ? 3 : 2].AddRange(t);
        }

        Mesh mesh = new Mesh();
        mesh.name = nom;
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = 4;
        for (int s = 0; s < 4; s++) mesh.SetTriangles(tris[s], s);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;

        float Demi(float y)
        {
            float k = pyMax > pyMin ? (y - pyMin) / (pyMax - pyMin) : 0f;
            return Mathf.Lerp(demiBas, demiHaut, k);
        }
    }

    static void Retourner(List<int> t)
    {
        for (int i = 0; i < t.Count; i += 3)
        {
            int x = t[i + 1];
            t[i + 1] = t[i + 2];
            t[i + 2] = x;
        }
    }
}
