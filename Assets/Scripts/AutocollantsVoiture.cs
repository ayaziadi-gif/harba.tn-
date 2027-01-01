using UnityEngine;

// Les autocollants en derja sur le pick-up (comme les vrais camions tunisiens) :
//   - DEVANT : une bande en haut du pare-brise  "شيل عيونك عني - اشخر يا طليانة"
//   - DERRIERE : sur le hayon, en 2 lignes      "شيل عيونك عني" / "اشخر يا طليانة"
// Les textes sont des IMAGES (integrees dans AutocollantsImages.cs, ou tes images dans Resources) :
// l'arabe est deja bien ecrit (de droite a gauche, lettres liees). Unity ne sait pas le faire seul.
// Pour changer la phrase : remplace les 2 images (fond transparent) en gardant les memes noms.
// Appele tout seul par ApparenceVoiture. Rien a placer dans la scene.
public static class AutocollantsVoiture
{
    const string NOM = "Autocollant derja";
    static Material matAvant, matArriere;

    public static void Poser(Transform apparence)
    {
        if (apparence == null) return;
        foreach (Transform t in apparence) if (t.name.StartsWith(NOM)) return;   // deja pose

        // DERRIERE : sur le hayon (centre 0 / 1.1 / -2.25, largeur 1.36, hauteur 0.5), sous la poignee
        if (matArriere == null) matArriere = Materiau("ZgawAutocollant");
        if (matArriere != null)
            Quad(apparence, NOM + " (arriere)", new Vector3(0f, 1.06f, -2.279f), Quaternion.identity, new Vector2(1.28f, 0.32f), matArriere);

        // DEVANT : bande en haut du pare-brise (du bas 1.15/1.15 au haut 1.99/0.72), cote exterieur
        if (matAvant == null) matAvant = Materiau("ZgawAutocollantAvant");
        if (matAvant != null)
        {
            Vector3 bas = new Vector3(0f, 1.15f, 1.15f), haut = new Vector3(0f, 1.99f, 0.72f);
            Vector3 pente = (haut - bas).normalized;
            Vector3 normale = Vector3.Cross(pente, Vector3.right).normalized;   // vers l'avant et le haut
            if (normale.z < 0f) normale = -normale;
            Vector3 pos = haut - pente * 0.11f + normale * 0.018f;
            // Le cote visible d'un Quad regarde vers -Z : on le tourne vers l'exterieur
            Quaternion rot = Quaternion.LookRotation(-normale, pente);
            Quad(apparence, NOM + " (avant)", pos, rot, new Vector2(1.44f, 0.18f), matAvant);
        }
    }

    static void Quad(Transform parent, string nom, Vector3 pos, Quaternion rot, Vector2 taille, Material m)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nom;
        Collider c = q.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);   // (Phase 5) tout de suite : sinon erreur "Concave Mesh Collider" sous la voiture
        q.transform.SetParent(parent, false);
        q.transform.localPosition = pos;
        q.transform.localRotation = rot;
        q.transform.localScale = new Vector3(taille.x, taille.y, 1f);
        Renderer r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Material Materiau(string image)
    {
        Texture2D tex = Resources.Load<Texture2D>(image);
        if (tex == null)
        {
            // l'image est integree dans le code (AutocollantsImages.cs) : rien a copier
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            string b64 = image.EndsWith("Avant") ? AutocollantsImages.Avant : AutocollantsImages.Arriere;
            if (!ImageConversion.LoadImage(tex, System.Convert.FromBase64String(b64))) { Debug.LogWarning("Autocollant : image illisible."); return null; }
            tex.name = image;
        }
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        tex.wrapMode = TextureWrapMode.Clamp;
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        Material m;
        if (s != null)
        {
            m = new Material(s);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        else
        {
            s = Shader.Find("Unlit/Transparent Cutout");
            if (s == null) return null;
            m = new Material(s);
            m.SetFloat("_Cutoff", 0.4f);
        }
        m.mainTexture = tex;
        m.name = "Autocollant " + image;
        return m;
    }
}
