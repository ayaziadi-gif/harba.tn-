using UnityEngine;
using System.Collections.Generic;

// Les textes 3D (TextMesh : "DEPOT BEN GUERDANE", panneaux...) se voyaient A TRAVERS la voiture et les murs.
// Ce script leur donne un materiau qui respecte la profondeur (Resources/ZgawTexte3D.shader).
// Il se cree tout seul et corrige aussi les textes crees pendant le jeu. Rien a placer dans la scene.
public class Texte3D : MonoBehaviour
{
    static readonly Dictionary<Font, Material> materiaux = new Dictionary<Font, Material>();
    static Shader shader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { materiaux.Clear(); shader = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AuLancement()
    {
        GameObject g = new GameObject("Textes 3D (profondeur)");
        g.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(g);
        g.AddComponent<Texte3D>();
        Font.textureRebuilt += QuandAtlasChange;
    }

    static void QuandAtlasChange(Font f)
    {
        if (f != null && materiaux.TryGetValue(f, out Material m) && m != null) m.mainTexture = f.material.mainTexture;
    }

    float prochain;

    void Update()
    {
        if (Time.unscaledTime < prochain) return;
        prochain = Time.unscaledTime + 0.5f;
        CorrigerTout();
    }

    public static void CorrigerTout()
    {
        if (shader == null) shader = Shader.Find("Zgaw/Texte3D");
        if (shader == null) return;   // le fichier ZgawTexte3D.shader n'est pas dans Assets/Resources
        foreach (TextMesh tm in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
            Corriger(tm);
    }

    public static void Corriger(TextMesh tm)
    {
        if (tm == null || tm.font == null) return;
        MeshRenderer r = tm.GetComponent<MeshRenderer>();
        if (r == null || (r.sharedMaterial != null && r.sharedMaterial.shader == shader)) return;
        if (!materiaux.TryGetValue(tm.font, out Material m) || m == null)
        {
            m = new Material(shader) { name = "Texte 3D " + tm.font.name };
            m.mainTexture = tm.font.material.mainTexture;
            materiaux[tm.font] = m;
        }
        r.sharedMaterial = m;
    }
}
