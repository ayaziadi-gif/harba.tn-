using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - LA JAUGE D'ESSENCE
// Le pick-up consomme en roulant. Quand le reservoir est presque vide : ALERTE.
// Tu t'arretes et tu appuies sur E (manette : A) : tu verses UN de tes bidons dans le reservoir.
// Un bidon verse = un bidon de moins a livrer = un peu moins d'argent a l'arrivee.
// Reservoir vide : le moteur s'arrete presque (la police peut te rattraper !).
// Reglage : distanceReservoirPlein (metres avec un plein). Rien a placer dans la scene.
public class Essence : MonoBehaviour
{
    public static float Niveau = 1f;                 // 0 a 1
    public static float distanceReservoirPlein = 1700f;
    const float ALERTE = 0.22f, PAR_BIDON = 0.55f, DUREE_REMPLISSAGE = 2.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Niveau = 1f; VoitureController.FacteurEssence = 1f; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Lancer()
    {
        GameObject g = new GameObject("Essence (jauge)");
        g.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(g);
        g.AddComponent<Essence>();
    }

    VoitureController voiture;
    Rigidbody rb;
    Vector3 dernierePos;
    bool enPartieAvant, alerteDite, aEuPanne;
    float remplissage = -1f;   // >= 0 : en train de verser un bidon
    float messageJusqua;
    string message = "";

    void Update()
    {
        bool enPartie = GestionMissions.EnPartie;
        if (enPartie && !enPartieAvant)
        {
            // nouvelle livraison : le plein est fait
            Niveau = 1f; alerteDite = false; aEuPanne = false; remplissage = -1f;
            voiture = FindAnyObjectByType<VoitureController>();
            rb = voiture != null ? voiture.GetComponent<Rigidbody>() : null;
            if (voiture != null) dernierePos = voiture.transform.position;
        }
        enPartieAvant = enPartie;
        if (!enPartie || voiture == null) { VoitureController.FacteurEssence = 1f; return; }

        // la consommation : selon la distance parcourue (on consomme plus vite charge et a fond)
        Vector3 p = voiture.transform.position;
        float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(dernierePos.x, 0f, dernierePos.z));
        dernierePos = p;
        if (GestionMissions.EnJeu && d < 20f && remplissage < 0f)
            Niveau = Mathf.Max(0f, Niveau - d / Mathf.Max(200f, distanceReservoirPlein) * (0.85f + 0.3f * voiture.chargeKg / 1000f));

        if (Niveau < ALERTE && !alerteDite)
        {
            alerteDite = true;
            Dire("ESSENCE BASSE !  Arrete-toi et appuie sur E (manette : A) pour verser un bidon", 6f);
            SonsJeu.Effet("bip", 0.8f);
        }
        if (Niveau <= 0f && !aEuPanne)
        {
            aEuPanne = true;
            Dire("PANNE D'ESSENCE !  Arrete-toi et verse un bidon : E (manette : A)", 6f);
        }
        VoitureController.FacteurEssence = Niveau > 0f ? 1f : 0.12f;   // a sec : il avance a peine

        // verser un bidon : a l'arret, touche E
        float kmh = rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;
        var kb = Keyboard.current;
        int bidons = Mathf.RoundToInt(voiture.chargeKg / 17f);
        if (remplissage < 0f && GestionMissions.EnJeu && kb != null && kb.eKey.wasPressedThisFrame && Niveau < 0.9f)
        {
            if (kmh > 4f) Dire("Arrete-toi d'abord pour verser un bidon !", 2.5f);
            else if (bidons <= 1) Dire("Plus de bidon a verser...", 2.5f);
            else { remplissage = 0f; SonsJeu.Effet("portiere", 0.6f, voiture.transform.position); }
        }
        if (remplissage >= 0f)
        {
            if (kmh > 6f) { remplissage = -1f; Dire("Remplissage arrete : tu as demarre !", 2f); return; }
            remplissage += Time.deltaTime;
            if (remplissage >= DUREE_REMPLISSAGE)
            {
                remplissage = -1f;
                voiture.chargeKg = Mathf.Max(0f, voiture.chargeKg - 17f);   // un bidon de moins dans la benne
                Niveau = Mathf.Min(1f, Niveau + PAR_BIDON);
                alerteDite = Niveau < ALERTE; aEuPanne = false;
                Dire("Plein fait avec un bidon :  -1 bidon a livrer", 3f);
            }
        }
    }

    void Dire(string t, float duree) { message = t; messageJusqua = Time.unscaledTime + duree; }

    void OnGUI()
    {
        if (!GestionMissions.EnPartie || voiture == null || IntroCinema.EnCours || RadioVintage.Ouvert) return;
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        float contour = Mathf.Max(2f, u * 0.2f);
        // la jauge (a droite, au-dessus du compteur)
        float l = u * 26f, h = u * 2.2f;
        Rect r = new Rect(W - l - u * 3f, H * 0.5f, l, h);
        StyleUI.Panneau(new Rect(r.x - u * 0.6f, r.y - u * 3.4f, r.width + u * 1.2f, r.height + u * 4.2f), StyleUI.A(Color.black, 0.45f));
        bool bas = Niveau < ALERTE;
        bool clignote = bas && Mathf.Repeat(Time.unscaledTime * 2.5f, 1f) < 0.5f;
        StyleUI.TexteContour(new Rect(r.x, r.y - u * 3f, r.width, u * 2.8f), "ESSENCE  " + Mathf.RoundToInt(Niveau * 100f) + " %",
            StyleUI.Texte(1.8f, clignote ? new Color(1f, 0.35f, 0.25f) : Color.white, TextAnchor.MiddleLeft, true), contour * 0.6f);
        StyleUI.Rectangle(r, StyleUI.A(Color.white, 0.18f));
        Color c = Niveau > 0.5f ? new Color(0.35f, 0.9f, 0.4f) : (bas ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.75f, 0.2f));
        StyleUI.Rectangle(new Rect(r.x, r.y, r.width * Niveau, r.height), c);
        // en train de verser
        if (remplissage >= 0f)
        {
            float k = remplissage / DUREE_REMPLISSAGE;
            Rect rr = new Rect(W * 0.3f, H * 0.62f, W * 0.4f, u * 2.6f);
            StyleUI.Rectangle(rr, StyleUI.A(Color.black, 0.6f));
            StyleUI.Rectangle(new Rect(rr.x, rr.y, rr.width * k, rr.height), new Color(1f, 0.78f, 0.2f));
            StyleUI.TexteContour(new Rect(rr.x, rr.y - u * 3.4f, rr.width, u * 3f), "On verse un bidon dans le reservoir...",
                StyleUI.Texte(2.2f, Color.white, TextAnchor.MiddleCenter, true), contour);
        }
        // le message (alerte)
        if (Time.unscaledTime < messageJusqua && message != "")
            StyleUI.TexteContour(new Rect(0, H * 0.24f, W, u * 4f), message,
                StyleUI.Texte(2.6f, bas ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleCenter, true), contour);
    }
}
