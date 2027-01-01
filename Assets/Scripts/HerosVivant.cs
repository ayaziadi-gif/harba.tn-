using UnityEngine;

// Contrebande Tunisie - un personnage VIVANT (menu, galerie, cinematique de deblocage, resultats)
// Il respire, cligne des yeux, regarde la camera, parle (la bouche bouge) et a SA facon de bouger :
//   Zgaw     : torse bombe, menton haut, il baisse ses lunettes pour te regarder, lisse sa moustache
//   Ba5ana     : main sur la hanche, "tsk tsk" avec le doigt, tape du pied, leve les yeux au ciel
//   Mehdi      : rebondit en rythme, regarde son telephone, petit pas de danse
//   Rym        : sautille, regarde sa montre (l'examen !), rit, refait sa queue de cheval
//   Mongia     : couffin a la main, main sur le coeur, secoue la tete, "you-you" quand elle gagne
//   3am Hedi   : appuye sur sa canne, caresse sa barbe, leve le doigt pour raconter "fi wa9tna..."
// Animations : Attente, Marche, Victoire, Defaite, Reaction, Salut.
public class HerosVivant : MonoBehaviour
{
    public enum Anim { Attente, Marche, Victoire, Defaite, Reaction, Salut }

    public Heros.Fiche Fiche { get; private set; }
    public ModeleHeros.Os Os { get; private set; }
    public bool Silhouette { get; private set; }
    public Anim Actuelle { get; private set; }
    public string Tenue { get; private set; }   // signature de la tenue portee (pour savoir s'il faut reconstruire)
    public Transform RegarderVers;          // la tete se tourne vers ce point (la camera)
    public bool CollerAuSol;
    public float VitesseMarche = 1.4f;

    Transform corps, telephone;
    float tAnim, finAnim, finParle, prochainClin, clinDebut = -1f, prochainGeste, gesteDebut = -10f;
    int geste;
    float phase;
    Anim apres = Anim.Attente;
    ModeleHeros.Expression expr = ModeleHeros.Expression.Neutre;
    Transform[] os;
    Quaternion[] avant;
    bool premier = true;
    Transform[] ignorerSol;
    Vector3 lunettes0;
    ModeleReel reel;   // le personnage realiste (Mixamo), s'il existe

    public static HerosVivant Creer(Heros.Fiche f, Vector3 position, Quaternion rotation, Transform parent = null, bool silhouette = false, Heros.Look look = null)
    {
        GameObject go = new GameObject("Heros " + f.nom);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        HerosVivant h = go.AddComponent<HerosVivant>();
        h.Construire(f, silhouette, look);
        return h;
    }

    void Construire(Heros.Fiche f, bool silhouette, Heros.Look look)
    {
        Fiche = f;
        Silhouette = silhouette;
        Tenue = look == null ? Tenues.Signature(f) : "";
        corps = ModeleHeros.Pivot(transform, "Corps", Vector3.zero);
        Heros.Look lk = look ?? Tenues.LookPorte(f);
        Os = ModeleHeros.ConstruireDebout(corps, lk, silhouette);
        // le personnage realiste (Mixamo) : il remplace les formes simples (pas pour les silhouettes bloquees)
        if (!silhouette)
        {
            reel = ModeleReel.Creer(f, lk, transform);
            if (reel != null) ModeleReel.CacherFormes(corps);
        }
        os = new[] { Os.torse, Os.tete, Os.epauleG, Os.epauleD, Os.coudeG, Os.coudeD, Os.hancheG, Os.hancheD, Os.genouG, Os.genouD };
        avant = new Quaternion[os.Length];
        if (Os.lunettes != null) lunettes0 = Os.lunettes.localPosition;
        // un telephone (cache) pour ceux qui le regardent
        if (f.demarche == Heros.Demarche.Sautillante || f.demarche == Heros.Demarche.Dynamique)
        {
            telephone = ModeleHeros.Piece(Os.mainD, "Telephone", new Vector3(0f, -0.02f, 0.03f), new Vector3(0.075f, 0.14f, 0.012f),
                                          ModeleHeros.Creer(new Color(0.05f, 0.05f, 0.06f), 0.9f, 0.3f));
            telephone.gameObject.SetActive(false);
        }
        prochainClin = Time.time + Random.Range(1f, 3f);
        prochainGeste = Time.time + Random.Range(1.5f, 3f);
        phase = Random.value * 10f;
    }

    // ------------------------------------------------------------------ Commandes

    public void Jouer(Anim a, float duree = 0f, Anim ensuite = Anim.Attente)
    {
        Actuelle = a;
        tAnim = 0f;
        finAnim = duree > 0f ? Time.time + duree : 0f;
        apres = ensuite;
        if (a == Anim.Reaction) SonsJeu.Effet("bip", 0.3f);
    }

    // La bouche bouge pendant "duree" secondes
    public void Parler(float duree) { finParle = Time.time + duree; }
    public bool Parle { get { return Time.time < finParle; } }

    public void IgnorerPourLeSol(params Transform[] t) { ignorerSol = t; }

    public Vector3 PointAuDessus
    {
        get { return Os != null && Os.tete != null ? Os.tete.position + Vector3.up * 0.45f * corps.lossyScale.y : transform.position + Vector3.up * 2.2f; }
    }

    public Vector3 PointVisage
    {
        get { return Os != null && Os.tete != null ? Os.tete.TransformPoint(new Vector3(0f, 0.15f, 0f)) : transform.position + Vector3.up * 1.7f; }
    }

    // Marche vers un point (renvoie true a l'arrivee)
    public bool MarcherVers(Vector3 cible)
    {
        Vector3 d = cible - transform.position;
        d.y = 0f;
        if (d.magnitude < 0.06f) { if (Actuelle == Anim.Marche) Jouer(Anim.Attente); return true; }
        if (Actuelle != Anim.Marche) Jouer(Anim.Marche);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized), 360f * Time.deltaTime);
        transform.position += d.normalized * Mathf.Min(VitesseMarche * Time.deltaTime, d.magnitude);
        return false;
    }

    // ------------------------------------------------------------------ Animation

    void LateUpdate()
    {
        if (Os == null) return;
        float dt = Time.deltaTime;
        tAnim += dt;
        if (finAnim > 0f && Time.time > finAnim) { Jouer(apres); }
        if (CollerAuSol) Sol();

        Repos();
        switch (Actuelle)
        {
            case Anim.Marche: Marche(dt); break;
            case Anim.Victoire: Victoire(); break;
            case Anim.Defaite: Defaite(); break;
            case Anim.Reaction: Reaction(); break;
            case Anim.Salut: Salut(); break;
            default: Attente(); break;
        }
        TeteVersCible();
        Melanger(dt);
        Visage(dt);
        if (reel != null)
        {
            switch (Actuelle)
            {
                case Anim.Marche: reel.Jouer(ModeleReel.Anim.Marche); break;
                case Anim.Victoire: reel.Jouer(ModeleReel.Clip(ModeleReel.Anim.Victoire) != null ? ModeleReel.Anim.Victoire : ModeleReel.Anim.Attente); break;
                case Anim.Salut: case Anim.Reaction: reel.Jouer(ModeleReel.Clip(ModeleReel.Anim.Salut) != null ? ModeleReel.Anim.Salut : ModeleReel.Anim.Attente); break;
                default: reel.Jouer(ModeleReel.Anim.Attente); break;
            }
        }
    }

    // Pose de base : debout, bras le long du corps
    void Repos()
    {
        corps.localPosition = Vector3.zero;
        corps.localRotation = Quaternion.identity;
        Os.torse.localRotation = Quaternion.identity;
        Os.tete.localRotation = Quaternion.identity;
        Os.hancheG.localRotation = Os.hancheD.localRotation = Quaternion.identity;
        Os.genouG.localRotation = Os.genouD.localRotation = Quaternion.identity;
        BrasFK(true, 4f, 7f, 12f);
        BrasFK(false, 4f, 7f, 12f);
        if (Os.lunettes != null) Os.lunettes.localPosition = lunettes0;
        if (telephone != null) telephone.gameObject.SetActive(false);
        float r = Mathf.Sin(Time.time * 1.6f + phase);
        Os.torse.localRotation = Quaternion.Euler(r * 1.2f, 0f, 0f);   // respiration
    }

    void Attente()
    {
        float t = Time.time + phase;
        Heros.Demarche d = Fiche.demarche;
        ModeleHeros.Expression e = ModeleHeros.Expression.Neutre;

        // Nouveau geste de temps en temps
        if (Time.time > prochainGeste)
        {
            geste = Random.Range(0, 4);
            gesteDebut = Time.time;
            prochainGeste = Time.time + Random.Range(4.5f, 7.5f);
        }
        float g = Time.time - gesteDebut;
        bool enGeste = g < 2.6f;
        float gIn = Mathf.Clamp01(g / 0.35f) * Mathf.Clamp01((2.6f - g) / 0.35f);   // 0 -> 1 -> 0

        switch (d)
        {
            case Heros.Demarche.Frimeur:
            {
                // torse bombe, menton haut, poids sur une jambe, pouce dans la ceinture
                float s = Mathf.Sin(t * 0.8f);
                corps.localRotation = Quaternion.Euler(0f, 0f, s * 1.5f);
                Os.torse.localRotation *= Quaternion.Euler(-5f, s * 3f, 0f);
                Os.tete.localRotation = Quaternion.Euler(-8f, 0f, s * 2f);
                Os.hancheD.localRotation = Quaternion.Euler(-6f, 0f, 4f);
                Os.genouD.localRotation = Quaternion.Euler(10f, 0f, 0f);
                BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.12f, 0.08f, 0.14f)), Vector3.left + Vector3.back);
                e = ModeleHeros.Expression.Fier;
                if (enGeste)
                {
                    if (geste == 0 && Os.lunettes != null)
                    {
                        // il baisse ses lunettes et te regarde par-dessus
                        BrasVers(false, Vector3.Lerp(PoseMainD(), Os.lunettes.position + Os.tete.forward * 0.04f, gIn), Vector3.right + Vector3.down);
                        Os.lunettes.localPosition = lunettes0 + new Vector3(0f, -0.035f * gIn, 0.012f * gIn);
                        Os.tete.localRotation *= Quaternion.Euler(10f * gIn, 0f, 0f);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { asymetrie = 1f, sourcils = 0.3f, sourire = 0.6f, yeux = 1f }, gIn);
                    }
                    else if (geste == 1)
                    {
                        // il lisse sa moustache
                        Vector3 m = Os.tete.TransformPoint(new Vector3(0.03f + Mathf.Sin(g * 9f) * 0.02f, 0.085f, 0.16f));
                        BrasVers(false, Vector3.Lerp(PoseMainD(), m, gIn), Vector3.right + Vector3.down);
                    }
                    else if (geste == 2)
                    {
                        // il chasse la poussiere de son epaule
                        Vector3 ep = Os.torse.TransformPoint(new Vector3(-0.18f, 0.58f + Mathf.Sin(g * 12f) * 0.03f, 0.08f));
                        BrasVers(false, Vector3.Lerp(PoseMainD(), ep, gIn), Vector3.right + Vector3.down);
                        Os.tete.localRotation *= Quaternion.Euler(0f, -25f * gIn, 0f);
                    }
                    else e = ModeleHeros.Expression.Lerp(e, ModeleHeros.Expression.Clin, gIn);
                }
                break;
            }
            case Heros.Demarche.Assuree:
            {
                // main sur la hanche, hanche de cote
                float s = Mathf.Sin(t * 0.9f);
                corps.localRotation = Quaternion.Euler(0f, 0f, 3f + s * 1f);
                Os.torse.localRotation *= Quaternion.Euler(0f, 0f, -5f);
                Os.hancheG.localRotation = Quaternion.Euler(-4f, 0f, -3f);
                Os.genouG.localRotation = Quaternion.Euler(14f, 0f, 0f);
                Os.tete.localRotation = Quaternion.Euler(-3f, 0f, 6f + s * 2f);
                BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.24f, 0.12f, 0.02f)), Vector3.left + Vector3.back * 0.4f);
                e = new ModeleHeros.Expression { asymetrie = 0.5f, sourire = 0.35f, yeux = 0.9f };
                if (enGeste)
                {
                    if (geste == 0)
                    {
                        // "tsk tsk" : le doigt qui dit non
                        Vector3 p = Os.torse.TransformPoint(new Vector3(0.18f + Mathf.Sin(g * 14f) * 0.05f, 0.75f, 0.28f));
                        BrasVers(false, Vector3.Lerp(PoseMainD(), p, gIn), Vector3.right + Vector3.down);
                        Os.tete.localRotation *= Quaternion.Euler(0f, Mathf.Sin(g * 14f) * 8f * gIn, 0f);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { asymetrie = 1f, sourire = -0.2f, ouverture = 0.1f, yeux = 0.75f }, gIn);
                    }
                    else if (geste == 1)
                    {
                        // elle leve les yeux au ciel
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourcils = 0.6f, sourire = -0.3f, yeux = 0.9f, regard = new Vector2(0.4f, 1f) }, gIn);
                        Os.tete.localRotation *= Quaternion.Euler(-10f * gIn, 0f, -8f * gIn);
                    }
                    else if (geste == 2)
                    {
                        // elle tape du pied
                        Os.hancheD.localRotation = Quaternion.Euler(-Mathf.Abs(Mathf.Sin(g * 9f)) * 12f * gIn, 0f, 0f);
                        Os.genouD.localRotation = Quaternion.Euler(Mathf.Abs(Mathf.Sin(g * 9f)) * 14f * gIn, 0f, 0f);
                    }
                    else
                    {
                        // elle remet son turban
                        Vector3 p = Os.tete.TransformPoint(new Vector3(0.1f, 0.28f, 0.05f));
                        BrasVers(false, Vector3.Lerp(PoseMainD(), p, gIn), Vector3.right);
                        e = ModeleHeros.Expression.Lerp(e, ModeleHeros.Expression.Clin, gIn);
                    }
                }
                break;
            }
            case Heros.Demarche.Sautillante:
            {
                // rebondit en rythme (la musique dans les ecouteurs)
                float b = Mathf.Abs(Mathf.Sin(t * 4.2f));
                corps.localPosition = new Vector3(0f, -b * 0.03f, 0f);
                Os.genouG.localRotation = Os.genouD.localRotation = Quaternion.Euler(b * 10f, 0f, 0f);
                Os.hancheG.localRotation = Os.hancheD.localRotation = Quaternion.Euler(-b * 5f, 0f, 0f);
                Os.tete.localRotation = Quaternion.Euler(b * 7f - 3f, Mathf.Sin(t * 0.7f) * 10f, 0f);
                Os.torse.localRotation *= Quaternion.Euler(b * 3f, Mathf.Sin(t * 2.1f) * 4f, 0f);
                e = new ModeleHeros.Expression { sourire = 0.7f, yeux = 0.95f, sourcils = 0.2f };
                if (enGeste)
                {
                    if (geste <= 1)
                    {
                        // il regarde son telephone
                        if (telephone != null) telephone.gameObject.SetActive(gIn > 0.3f);
                        BrasVers(false, Vector3.Lerp(PoseMainD(), Os.torse.TransformPoint(new Vector3(0.04f, 0.5f, 0.32f)), gIn), Vector3.right + Vector3.down);
                        Os.tete.localRotation = Quaternion.Slerp(Os.tete.localRotation, Quaternion.Euler(22f, 0f, 0f), gIn);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourire = 0.9f, ouverture = 0.25f, yeux = 0.9f, regard = new Vector2(0f, -1f) }, gIn);
                    }
                    else if (geste == 2)
                    {
                        // petit pas de danse
                        float s = Mathf.Sin(g * 8f);
                        BrasFK(true, 40f * gIn, 20f, 80f * gIn);
                        BrasFK(false, 40f * gIn, 20f, 80f * gIn);
                        corps.localRotation = Quaternion.Euler(0f, s * 15f * gIn, 0f);
                        Os.hancheG.localRotation = Quaternion.Euler(-Mathf.Max(0f, s) * 25f * gIn, 0f, 0f);
                        Os.hancheD.localRotation = Quaternion.Euler(-Mathf.Max(0f, -s) * 25f * gIn, 0f, 0f);
                    }
                    else
                    {
                        // il te montre du doigt
                        BrasVers(false, Vector3.Lerp(PoseMainD(), Os.torse.TransformPoint(new Vector3(0.22f, 0.6f, 0.5f)), gIn), Vector3.right + Vector3.down);
                        e = ModeleHeros.Expression.Lerp(e, ModeleHeros.Expression.Clin, gIn);
                    }
                }
                break;
            }
            case Heros.Demarche.Dynamique:
            {
                float b = Mathf.Abs(Mathf.Sin(t * 3.2f));
                corps.localPosition = new Vector3(0f, -b * 0.015f, 0f);
                Os.genouD.localRotation = Quaternion.Euler(b * 6f, 0f, 0f);
                Os.tete.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.6f) * 12f, Mathf.Sin(t * 1.3f) * 4f);
                BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.17f, 0.42f, 0.05f)), Vector3.left + Vector3.down);   // la bretelle du sac
                e = new ModeleHeros.Expression { sourire = 0.6f, yeux = 1f, sourcils = 0.3f };
                if (enGeste)
                {
                    if (geste == 0)
                    {
                        // elle regarde sa montre : l'examen !
                        BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.02f, 0.42f, 0.3f)), Vector3.left + Vector3.down);
                        Os.tete.localRotation = Quaternion.Slerp(Os.tete.localRotation, Quaternion.Euler(20f, -10f, 0f), gIn);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourcils = 1f, ouverture = 0.6f, yeux = 1.2f, regard = new Vector2(-0.3f, -1f) }, gIn);
                    }
                    else if (geste == 1)
                    {
                        // elle rit
                        e = ModeleHeros.Expression.Lerp(e, ModeleHeros.Expression.Rire, gIn);
                        Os.torse.localRotation *= Quaternion.Euler(Mathf.Sin(g * 16f) * 3f * gIn - 4f * gIn, 0f, 0f);
                        BrasVers(false, Vector3.Lerp(PoseMainD(), Os.tete.TransformPoint(new Vector3(0.02f, 0.05f, 0.16f)), gIn), Vector3.right + Vector3.down);
                    }
                    else if (geste == 2)
                    {
                        // telephone
                        if (telephone != null) telephone.gameObject.SetActive(gIn > 0.3f);
                        BrasVers(false, Vector3.Lerp(PoseMainD(), Os.torse.TransformPoint(new Vector3(0.05f, 0.5f, 0.3f)), gIn), Vector3.right + Vector3.down);
                        Os.tete.localRotation = Quaternion.Slerp(Os.tete.localRotation, Quaternion.Euler(20f, 0f, 0f), gIn);
                    }
                    else
                    {
                        // elle refait sa queue de cheval
                        BrasVers(false, Vector3.Lerp(PoseMainD(), Os.tete.TransformPoint(new Vector3(0.04f, 0.26f, -0.12f)), gIn), Vector3.right);
                        Os.tete.localRotation *= Quaternion.Euler(-8f * gIn, 0f, 0f);
                    }
                }
                break;
            }
            case Heros.Demarche.Dandinante:
            {
                float s = Mathf.Sin(t * 0.7f);
                corps.localRotation = Quaternion.Euler(0f, 0f, s * 1.5f);
                Os.tete.localRotation = Quaternion.Euler(-2f, s * 6f, 0f);
                BrasFK(true, 18f, 8f, 25f);   // le couffin
                // main droite qui tient le sefseri sous le menton
                BrasVers(false, Os.torse.TransformPoint(new Vector3(0.02f, 0.56f, 0.2f)), Vector3.right + Vector3.down);
                e = new ModeleHeros.Expression { sourire = 0.25f, yeux = 0.85f, asymetrie = 0.2f };
                if (enGeste)
                {
                    if (geste == 0)
                    {
                        // "tsk" : elle secoue la tete, pas d'accord
                        Os.tete.localRotation *= Quaternion.Euler(0f, Mathf.Sin(g * 10f) * 14f * gIn, 0f);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourcils = -0.6f, sourire = -0.5f, yeux = 0.7f }, gIn);
                    }
                    else if (geste == 1)
                    {
                        // main sur le coeur, "wallah"
                        BrasVers(false, Os.torse.TransformPoint(new Vector3(-0.08f, 0.45f, 0.17f)), Vector3.right + Vector3.down);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourcils = 0.5f, sourire = 0.5f, yeux = 0.6f }, gIn);
                        Os.tete.localRotation *= Quaternion.Euler(-8f * gIn, 0f, 6f * gIn);
                    }
                    else if (geste == 2)
                    {
                        // elle compte sur ses doigts
                        BrasVers(false, Os.torse.TransformPoint(new Vector3(0.12f, 0.55f, 0.3f + Mathf.Sin(g * 6f) * 0.03f)), Vector3.right + Vector3.down);
                        Os.tete.localRotation *= Quaternion.Euler(12f * gIn, 0f, 0f);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourcils = -0.2f, ouverture = 0.2f + Mathf.Abs(Mathf.Sin(g * 8f)) * 0.2f, yeux = 0.9f, regard = new Vector2(0.2f, -0.7f) }, gIn);
                    }
                    else e = ModeleHeros.Expression.Lerp(e, ModeleHeros.Expression.Rire, gIn);
                }
                break;
            }
            case Heros.Demarche.Canne:
            {
                // appuye sur sa canne, un peu voute
                Os.torse.localRotation *= Quaternion.Euler(10f, 0f, 0f);
                Os.tete.localRotation = Quaternion.Euler(-12f, Mathf.Sin(t * 0.4f) * 10f, 0f);
                Canne(0f);
                BrasFK(true, 12f, 8f, 35f);   // le tasbi7
                e = new ModeleHeros.Expression { sourire = 0.3f, yeux = 0.7f, sourcils = -0.1f };
                if (enGeste)
                {
                    if (geste <= 1)
                    {
                        // il caresse sa barbe
                        Vector3 b = Os.tete.TransformPoint(new Vector3(-0.02f, 0.03f - Mathf.Abs(Mathf.Sin(g * 4f)) * 0.04f, 0.15f));
                        BrasVers(true, Vector3.Lerp(Os.torse.TransformPoint(new Vector3(-0.2f, 0.1f, 0.15f)), b, gIn), Vector3.left + Vector3.down);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourire = 0.2f, yeux = 0.45f, sourcils = -0.3f, regard = new Vector2(0.5f, 0.3f) }, gIn);
                    }
                    else if (geste == 2)
                    {
                        // il leve le doigt : "fi wa9tna..."
                        BrasVers(true, Vector3.Lerp(Os.torse.TransformPoint(new Vector3(-0.2f, 0.1f, 0.15f)), Os.torse.TransformPoint(new Vector3(-0.2f, 0.85f, 0.25f)), gIn), Vector3.left + Vector3.down);
                        e = ModeleHeros.Expression.Lerp(e, new ModeleHeros.Expression { sourcils = 0.6f, sourire = 0.4f, ouverture = 0.3f, yeux = 0.9f }, gIn);
                    }
                    else e = ModeleHeros.Expression.Lerp(e, ModeleHeros.Expression.Rire, gIn * 0.8f);
                }
                break;
            }
        }
        if (enGeste && Random.value < 0.002f) Parler(1.2f);
        expr = e;
    }

    // la main droite au repos (pour partir de la et y revenir)
    Vector3 PoseMainD() { return Os.torse.TransformPoint(new Vector3(0.24f * Os.look.largeur, -0.03f, 0.05f)); }

    void Canne(float avance)
    {
        if (Os.canne == null) { BrasFK(false, 20f, 6f, 20f); return; }
        Vector3 p = transform.TransformPoint(new Vector3(0.26f, 0.95f * Os.look.taille, 0.32f + avance));
        BrasVers(false, p, Vector3.right + Vector3.back);
        // la canne reste droite
        Os.canne.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
    }

    void Marche(float dt)
    {
        Heros.Demarche d = Fiche.demarche;
        float frequence = 4.5f, amplitude = 26f, bras = 22f, rebond = 0.04f, roulis = 0f, epaules = 0f;
        switch (d)
        {
            case Heros.Demarche.Frimeur: frequence = 3.6f; amplitude = 24f; bras = 30f; roulis = 2f; epaules = 9f; break;
            case Heros.Demarche.Assuree: frequence = 4.4f; amplitude = 22f; bras = 16f; roulis = 5f; break;
            case Heros.Demarche.Sautillante: frequence = 5.5f; amplitude = 30f; bras = 30f; rebond = 0.07f; break;
            case Heros.Demarche.Dynamique: frequence = 5.2f; amplitude = 28f; bras = 26f; rebond = 0.05f; break;
            case Heros.Demarche.Dandinante: frequence = 3.8f; amplitude = 16f; bras = 10f; roulis = 6f; rebond = 0.02f; break;
            case Heros.Demarche.Canne: frequence = 2.8f; amplitude = 14f; bras = 6f; rebond = 0.015f; break;
        }
        phase += dt * frequence * Mathf.Max(0.5f, VitesseMarche / 1.4f);
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
        float avantS = Mathf.Sin(phase - dt * frequence);
        if (Mathf.Sign(avantS) != Mathf.Sign(s)) SonsJeu.Effet("pas", 0.35f, transform.position);
        Os.hancheG.localRotation = Quaternion.Euler(s * amplitude, 0f, 0f);
        Os.hancheD.localRotation = Quaternion.Euler(-s * amplitude, 0f, 0f);
        Os.genouG.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * amplitude * 1.2f, 0f, 0f);
        Os.genouD.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * amplitude * 1.2f, 0f, 0f);
        corps.localPosition = new Vector3(0f, Mathf.Abs(c) * rebond, 0f);
        corps.localRotation = Quaternion.Euler(0f, 0f, s * roulis);
        Os.torse.localRotation = Quaternion.Euler(d == Heros.Demarche.Canne ? 12f : 3f, s * epaules, -s * roulis * 0.6f);
        BrasFK(true, -s * bras, 8f, 18f);
        BrasFK(false, s * bras, 8f, 18f);
        if (d == Heros.Demarche.Frimeur) Os.tete.localRotation = Quaternion.Euler(-8f, -s * 4f, 0f);
        if (d == Heros.Demarche.Assuree) BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.24f, 0.12f, 0.02f)), Vector3.left);
        if (d == Heros.Demarche.Dandinante) BrasFK(true, 18f, 8f, 25f);
        if (d == Heros.Demarche.Canne) Canne(Mathf.Max(0f, s) * 0.15f);
        expr = d == Heros.Demarche.Frimeur ? ModeleHeros.Expression.Fier : new ModeleHeros.Expression { sourire = 0.3f, yeux = 0.95f };
    }

    void Victoire()
    {
        float t = tAnim;
        Heros.Demarche d = Fiche.demarche;
        expr = ModeleHeros.Expression.Rire;
        float saut = Mathf.Max(0f, Mathf.Sin(t * 7f));
        switch (d)
        {
            case Heros.Demarche.Frimeur:
                // les bras en l'air, puis il montre ses muscles
                if (t < 1.2f) { BrasFK(true, 160f, 25f, 10f); BrasFK(false, 160f, 25f, 10f); corps.localPosition = new Vector3(0f, saut * 0.12f, 0f); }
                else
                {
                    BrasFK(true, 85f, 70f, 110f + Mathf.Sin(t * 8f) * 10f, 90f);
                    BrasFK(false, 85f, 70f, 110f + Mathf.Sin(t * 8f) * 10f, -90f);
                    Os.torse.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                    Os.tete.localRotation = Quaternion.Euler(-15f, Mathf.Sin(t * 3f) * 10f, 0f);
                    expr = ModeleHeros.Expression.Fier;
                }
                break;
            case Heros.Demarche.Assuree:
                // un tour sur elle-meme, puis la pose
                if (t < 0.9f) { corps.localRotation = Quaternion.Euler(0f, t / 0.9f * 360f, 0f); BrasFK(true, 90f, 60f, 10f); BrasFK(false, 90f, 60f, 10f); }
                else
                {
                    BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.24f, 0.12f, 0.02f)), Vector3.left);
                    BrasFK(false, 165f, 20f, 15f);
                    corps.localRotation = Quaternion.Euler(0f, 0f, 4f);
                    expr = ModeleHeros.Expression.Clin;
                }
                break;
            case Heros.Demarche.Dandinante:
                // le you-you : main devant la bouche, la tete qui bouge
                BrasVers(false, Os.tete.TransformPoint(new Vector3(0.03f, 0.06f, 0.16f)), Vector3.right + Vector3.down);
                Os.tete.localRotation = Quaternion.Euler(-12f, Mathf.Sin(t * 22f) * 10f, 0f);
                corps.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5f) * 4f);
                BrasFK(true, 60f, 30f, 60f);
                expr = new ModeleHeros.Expression { sourcils = 0.6f, sourire = 0.6f, ouverture = 0.5f + Mathf.Abs(Mathf.Sin(t * 22f)) * 0.3f, yeux = 0.5f };
                break;
            case Heros.Demarche.Canne:
                // il leve sa canne
                BrasFK(false, 170f, 15f, 10f);
                if (Os.canne != null) Os.canne.localRotation = Quaternion.Euler(0f, 0f, 0f);
                BrasFK(true, 40f, 30f, 60f + Mathf.Sin(t * 6f) * 20f);
                corps.localPosition = new Vector3(0f, saut * 0.04f, 0f);
                Os.tete.localRotation = Quaternion.Euler(-15f, 0f, Mathf.Sin(t * 4f) * 6f);
                break;
            case Heros.Demarche.Dynamique:
                // elle saute et applaudit
                corps.localPosition = new Vector3(0f, saut * 0.18f, 0f);
                {
                    float cl = Mathf.Abs(Mathf.Sin(t * 9f));
                    Vector3 centre = Os.torse.TransformPoint(new Vector3(0f, 0.75f, 0.32f));
                    BrasVers(true, centre + Os.torse.right * (-0.03f - cl * 0.12f), Vector3.left + Vector3.down);
                    BrasVers(false, centre + Os.torse.right * (0.03f + cl * 0.12f), Vector3.right + Vector3.down);
                }
                break;
            default:   // Sautillante
                corps.localPosition = new Vector3(0f, saut * 0.22f, 0f);
                BrasFK(true, 100f + saut * 70f, 30f, 60f);
                BrasFK(false, 100f + (1f - saut) * 70f, 30f, 60f);
                Os.hancheG.localRotation = Os.hancheD.localRotation = Quaternion.Euler(-saut * 25f, 0f, 0f);
                Os.genouG.localRotation = Os.genouD.localRotation = Quaternion.Euler(saut * 45f, 0f, 0f);
                break;
        }
    }

    void Defaite()
    {
        float t = tAnim;
        Heros.Demarche d = Fiche.demarche;
        expr = ModeleHeros.Expression.Triste;
        Os.torse.localRotation = Quaternion.Euler(14f, 0f, 0f);
        Os.tete.localRotation = Quaternion.Euler(22f, Mathf.Sin(t * 1.5f) * 5f, 0f);
        corps.localPosition = new Vector3(0f, -0.02f, 0f);
        switch (d)
        {
            case Heros.Demarche.Frimeur:
            case Heros.Demarche.Dynamique:
                // la main sur le visage
                if (t < 2f) BrasVers(false, Os.tete.TransformPoint(new Vector3(0f, 0.17f, 0.17f)), Vector3.right + Vector3.down);
                else
                {
                    // puis "ma3leha" : il hausse les epaules
                    Os.tete.localRotation = Quaternion.Euler(0f, 0f, 8f);
                    BrasFK(true, 30f, 35f, 80f, 60f);
                    BrasFK(false, 30f, 35f, 80f, -60f);
                    Os.torse.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    expr = new ModeleHeros.Expression { sourcils = 0.7f, sourire = -0.4f, yeux = 0.9f, asymetrie = 0.4f };
                }
                break;
            case Heros.Demarche.Sautillante:
                // les mains sur la tete
                BrasVers(true, Os.tete.TransformPoint(new Vector3(-0.08f, 0.33f, 0f)), Vector3.left + Vector3.back);
                BrasVers(false, Os.tete.TransformPoint(new Vector3(0.08f, 0.33f, 0f)), Vector3.right + Vector3.back);
                Os.tete.localRotation = Quaternion.Euler(-10f, Mathf.Sin(t * 3f) * 12f, 0f);
                expr = ModeleHeros.Expression.Surpris;
                expr.sourire = -0.8f;
                break;
            case Heros.Demarche.Assuree:
                // bras croises, elle tourne la tete, vexee
                BrasVers(true, Os.torse.TransformPoint(new Vector3(0.14f, 0.38f, 0.2f)), Vector3.left + Vector3.down);
                BrasVers(false, Os.torse.TransformPoint(new Vector3(-0.14f, 0.36f, 0.22f)), Vector3.right + Vector3.down);
                Os.torse.localRotation = Quaternion.Euler(0f, 0f, 0f);
                Os.tete.localRotation = Quaternion.Euler(-10f, 35f, 0f);
                expr = ModeleHeros.Expression.Colere;
                break;
            case Heros.Demarche.Dandinante:
                // "ya rabbi" : les mains vers le ciel
                BrasFK(true, 120f, 35f, 30f);
                BrasFK(false, 120f, 35f, 30f);
                Os.torse.localRotation = Quaternion.Euler(-6f, 0f, 0f);
                Os.tete.localRotation = Quaternion.Euler(-25f, Mathf.Sin(t * 6f) * 10f, 0f);
                expr = new ModeleHeros.Expression { sourcils = 0.4f, sourire = -0.9f, ouverture = 0.4f, yeux = 0.6f, regard = new Vector2(0f, 1f) };
                break;
            default:   // Canne
                Canne(0f);
                BrasVers(true, Os.torse.TransformPoint(new Vector3(-0.1f, 0.05f, -0.18f)), Vector3.left);
                Os.tete.localRotation = Quaternion.Euler(18f, Mathf.Sin(t * 2.2f) * 16f, 0f);
                break;
        }
    }

    void Reaction()
    {
        float t = Mathf.Clamp01(tAnim / 0.25f);
        corps.localPosition = new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.08f, -0.05f * t);
        Os.torse.localRotation = Quaternion.Euler(-10f * t, 0f, 0f);
        BrasFK(true, 60f * t, 40f, 70f * t);
        BrasFK(false, 60f * t, 40f, 70f * t);
        expr = ModeleHeros.Expression.Surpris;
    }

    void Salut()
    {
        BrasFK(false, 150f, 30f, 25f + Mathf.Sin(tAnim * 10f) * 25f);
        Os.tete.localRotation = Quaternion.Euler(-5f, 0f, 8f);
        expr = ModeleHeros.Expression.Joie;
        if (Fiche.demarche == Heros.Demarche.Canne) Canne(0f);
    }

    // ------------------------------------------------------------------ Outils de pose

    // avant = bras vers l'avant (degres), ecart = bras sur le cote, coude = flexion, torsion = rotation du bras
    void BrasFK(bool gauche, float avant, float ecart, float coude, float torsion = 0f)
    {
        Transform e = gauche ? Os.epauleG : Os.epauleD;
        Transform c = gauche ? Os.coudeG : Os.coudeD;
        e.localRotation = Quaternion.Euler(0f, gauche ? -torsion : torsion, gauche ? -ecart : ecart) * Quaternion.Euler(-avant, 0f, 0f);
        c.localRotation = Quaternion.Euler(-coude, 0f, 0f);
    }

    void BrasVers(bool gauche, Vector3 cible, Vector3 coudeLocal)
    {
        float s = corps.lossyScale.y;
        ModeleHeros.Bras(gauche ? Os.epauleG : Os.epauleD, gauche ? Os.coudeG : Os.coudeD, cible,
                         transform.TransformDirection(coudeLocal.normalized), 0.3f * s, 0.31f * s);
    }

    void TeteVersCible()
    {
        if (RegarderVers == null || Actuelle == Anim.Marche) return;
        Vector3 d = transform.InverseTransformPoint(RegarderVers.position) - transform.InverseTransformPoint(Os.tete.position);
        float lacet = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -45f, 45f);
        float tangage = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -15f, 15f);
        Os.tete.localRotation = Quaternion.Euler(tangage * 0.5f, lacet * 0.6f, 0f) * Os.tete.localRotation;
    }

    // Transitions douces entre les poses
    void Melanger(float dt)
    {
        float k = 1f - Mathf.Exp(-14f * dt);
        for (int i = 0; i < os.Length; i++)
        {
            if (os[i] == null) continue;
            Quaternion cible = os[i].localRotation;
            Quaternion q = premier ? cible : Quaternion.Slerp(avant[i], cible, k);
            os[i].localRotation = q;
            avant[i] = q;
        }
        premier = false;
    }

    ModeleHeros.Expression exprAffichee = ModeleHeros.Expression.Neutre;

    void Visage(float dt)
    {
        if (Os.visage == null || Silhouette) return;
        ModeleHeros.Expression e = expr;
        if (Parle)
        {
            float n = Mathf.PerlinNoise(Time.time * 9f, phase);
            e.ouverture = Mathf.Max(e.ouverture * 0.5f, 0.15f + Mathf.Abs(Mathf.Sin(Time.time * 15f)) * 0.45f * n);
        }
        exprAffichee = ModeleHeros.Expression.Lerp(exprAffichee, e, 1f - Mathf.Exp(-12f * dt));
        // clignement des yeux
        float clin = 0f;
        if (Time.time > prochainClin) { clinDebut = Time.time; prochainClin = Time.time + Random.Range(2f, 5f); }
        if (clinDebut > 0f && Time.time - clinDebut < 0.14f) clin = Mathf.Sin((Time.time - clinDebut) / 0.14f * Mathf.PI);
        Os.visage.Appliquer(exprAffichee, clin);
    }

    void Sol()
    {
        Vector3 p = transform.position;
        RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 10f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float meilleur = float.MaxValue, y = p.y;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.attachedRigidbody != null) continue;
            bool ign = false;
            if (ignorerSol != null) foreach (Transform t in ignorerSol) if (t != null && h.transform.IsChildOf(t)) ign = true;
            if (ign || h.transform.IsChildOf(transform)) continue;
            if (h.distance < meilleur) { meilleur = h.distance; y = h.point.y; }
        }
        transform.position = new Vector3(p.x, y, p.z);
    }
}
