using UnityEngine;

// Contrebande Tunisie - le nuage de poussiere derriere le pick-up
// Beaucoup de poussiere dans le sable et sur la piste, un peu sur le goudron.
// Ajoute automatiquement par GenerateurRoutes sur la voiture du joueur.
public class PoussiereVoiture : MonoBehaviour
{
    public float force = 1f;              // 0 = pas de poussiere, 2 = beaucoup
    public Color couleur = new Color(0.82f, 0.70f, 0.52f, 0.45f);

    ParticleSystem ps;
    public Texture2D Texture { get; private set; }   // le rond flou (sert aussi pour la fumee des pannes)
    Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        GameObject go = new GameObject("Poussiere");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.25f, -2.4f);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = couleur;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.02f;
        main.maxParticles = 350;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;

        ParticleSystem.ShapeModule forme = ps.shape;
        forme.shapeType = ParticleSystemShapeType.Box;
        forme.scale = new Vector3(1.8f, 0.2f, 0.4f);

        ParticleSystem.SizeOverLifetimeModule taille = ps.sizeOverLifetime;
        taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.material = MaterielPoussiere();
        ps.Play();
    }

    void Update()
    {
        if (ps == null || rb == null) return;
        float v = rb.linearVelocity.magnitude;

        // Sur quoi on roule ? (goudron = peu de poussiere)
        float sol = 0f;
        RaycastHit[] hits = Physics.RaycastAll(transform.position + Vector3.up * 1.5f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
        float meilleur = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (h.rigidbody == rb || h.distance > meilleur) continue;
            meilleur = h.distance;
            string n = h.collider.name;
            sol = n.StartsWith("Asphalte") || n.StartsWith("Dos") || n.StartsWith("Beton") ? 0.2f : 1f;
        }

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = v > 4f ? Mathf.Min(90f, v * 3.5f) * sol * force : 0f;
    }

    // Un petit rond flou (texture faite par le script) pour que la poussiere ne soit pas carree
    Material MaterielPoussiere()
    {
        int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        Texture = tex;

        Shader s = Shader.Find("Sprites/Default");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s == null) s = Shader.Find("Particles/Standard Unlit");
        Material m = new Material(s);
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        return m;
    }
}
