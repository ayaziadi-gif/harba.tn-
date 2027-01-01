using UnityEngine;
using UnityEngine.InputSystem;

// Contrebande Tunisie - la CINEMATIQUE de fin de partie (avant la discussion de groupe)
// 1. Ralenti + bandes noires de cinema, la camera tourne autour du pick-up
// 2. Le grand titre : "SEL3A LIVREE A SFAX !" ou "ARRETE PAR LA POLICE"
// 3. Flash : la derniere photo de la partie tombe sur l'ecran comme un polaroid
// Si tu as reussi : le PANNEAU DE SFAX (tu es arrive !) + "8asra w t3adet !"
// 4. Fondu au noir, notification "Groupe HARBA : nouveaux messages"
// 5. La discussion de groupe s'ouvre (GroupeDiscussion). ESPACE ou ECHAP : passer directement.
// Ajoute par GestionMissions a la fin de la partie : rien a placer dans la scene.
public class FinCinematique : MonoBehaviour
{
    const float DUREE = 6.2f;

    VoitureController voiture;
    bool reussie;
    string titre, detail;
    System.Action quandFinie;
    Camera cam;
    float t;
    bool finie;
    float angle0;
    float orbite;
    Texture2D photo;

    public void Jouer(VoitureController v, bool succes, string grandTitre, string sousTitre, System.Action fin)
    {
        voiture = v;
        reussie = succes;
        titre = grandTitre;
        detail = sousTitre;
        quandFinie = fin;
        cam = Camera.main;
        CameraJeu.Pause = true;
        if (cam != null && voiture != null)
        {
            Vector3 d = cam.transform.position - voiture.transform.position;
            angle0 = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
        Time.timeScale = 0.35f;
        SonsJeu.Effet(reussie ? "bip_fort" : "alarme", 0.7f);
    }

    void Update()
    {
        if (finie) return;
        t += Time.unscaledDeltaTime;
        if (t > 1.6f && Time.timeScale < 1f) Time.timeScale = 1f;

        // la derniere photo de la partie (prise par le journal juste avant le debut)
        if (t > 0.3f && t < 3.0f && JournalPartie.Actuelle != null)
        {
            photo = null;
            for (int i = JournalPartie.Actuelle.evenements.Count - 1; i >= 0 && photo == null; i--)
                photo = JournalPartie.Actuelle.evenements[i].photo;
        }
        if (t > 3.0f && t - Time.unscaledDeltaTime <= 3.0f) SonsJeu.Effet("photo", 0.9f);
        if (t > 4.3f && t - Time.unscaledDeltaTime <= 4.3f) SonsJeu.Effet("notif", 0.8f);

        var kb = Keyboard.current;
        bool passer = kb != null && t > 0.5f && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        if (t >= DUREE || passer) Terminer();
    }

    void Terminer()
    {
        if (finie) return;
        finie = true;
        Time.timeScale = 1f;
        System.Action f = quandFinie;
        quandFinie = null;
        f?.Invoke();
    }

    // La camera tourne lentement autour du pick-up (meme pendant la story, derriere le telephone)
    void LateUpdate()
    {
        if (cam == null || voiture == null) return;
        orbite += Time.unscaledDeltaTime * (finie ? 6f : 18f);
        float a = (angle0 + orbite) * Mathf.Deg2Rad;
        float p = Mathf.Clamp01(t / 4f);
        float rayon = Mathf.Lerp(8.5f, 6.5f, p);
        float hauteur = Mathf.Lerp(3.2f, 1.6f, p);
        Vector3 centre = voiture.transform.position + Vector3.up * 1.1f;
        Vector3 pos = centre + new Vector3(Mathf.Sin(a) * rayon, hauteur, Mathf.Cos(a) * rayon);
        cam.transform.position = Vector3.Lerp(cam.transform.position, pos, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        cam.transform.rotation = Quaternion.LookRotation(centre - cam.transform.position);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime));
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        CameraJeu.Pause = false;
    }

    void OnGUI()
    {
        if (finie || GroupeDiscussion.Ouverte) return;
        GUI.depth = -40;
        Color avant = GUI.color;
        float W = Screen.width, H = Screen.height;

        // Bandes noires de cinema
        float b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.5f)) * H * 0.12f;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, W, b), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, H - b, W, b), Texture2D.whiteTexture);

        // Grand titre
        float at = Mathf.Clamp01((t - 0.6f) / 0.5f) * (1f - Mathf.Clamp01((t - 3.0f) / 0.4f));
        if (at > 0f)
        {
            float echelle = Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.6f) / 0.5f));
            GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * 0.075f * echelle), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            if (reussie) PanneauSfax(W, H, at, echelle);
            else
            {
                Color c = new Color(1f, 0.3f, 0.25f);
                Ecrire(new Rect(0, H * 0.3f, W, H * 0.14f), titre, s, c, at);
                GUIStyle s2 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * 0.033f), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                Ecrire(new Rect(W * 0.1f, H * 0.44f, W * 0.8f, H * 0.1f), detail, s2, Color.white, at);
            }
        }

        // Flash + polaroid de la derniere photo
        if (t > 3.0f)
        {
            float pf = Mathf.Clamp01((t - 3.0f) / 0.5f);
            float e = 1f - Mathf.Pow(1f - pf, 3f);
            float lp = Mathf.Min(W * 0.42f, H * 0.62f);
            float aspect = photo != null ? (float)photo.width / photo.height : 16f / 9f;
            float hp = lp / aspect;
            float pad = lp * 0.04f;
            Rect cadre = new Rect((W - lp) / 2f - pad, Mathf.Lerp(-hp - 60f, (H - hp) / 2f - pad, e), lp + 2 * pad, hp + pad * 4f);
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Lerp(-14f, -4f, e), cadre.center);
            GUI.color = new Color(0.98f, 0.97f, 0.94f, 1f);
            GUI.DrawTexture(cadre, Texture2D.whiteTexture);
            GUI.color = Color.white;
            Rect rp = new Rect(cadre.x + pad, cadre.y + pad, lp, hp);
            if (photo != null) GUI.DrawTexture(rp, photo, ScaleMode.ScaleAndCrop);
            else { GUI.color = new Color(0.2f, 0.2f, 0.2f); GUI.DrawTexture(rp, Texture2D.whiteTexture); }
            GUI.matrix = m;

            float flash = 1f - Mathf.Clamp01((t - 3.0f) / 0.35f);
            GUI.color = new Color(1f, 1f, 1f, flash);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        }

        // Fondu au noir + notification
        if (t > 4.0f)
        {
            GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01((t - 4.0f) / 1.2f) * 0.85f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);

            float pn = Mathf.Clamp01((t - 4.3f) / 0.4f);
            float ln = Mathf.Min(520f, W * 0.8f), hn = 74f;
            Rect n = new Rect((W - ln) / 2f, Mathf.Lerp(-hn, 24f, 1f - Mathf.Pow(1f - pn, 3f)), ln, hn);
            GUI.color = new Color(0.12f, 0.12f, 0.14f, 0.96f);
            GUI.DrawTexture(n, Texture2D.whiteTexture);
            GUI.color = new Color(0.2f, 0.55f, 1f);
            GUI.DrawTexture(new Rect(n.x, n.y, 6f, n.height), Texture2D.whiteTexture);
            GUIStyle sn = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            sn.normal.textColor = Color.white;
            GUI.color = Color.white;
            GUI.Label(new Rect(n.x + 18f, n.y, n.width - 24f, n.height),
                      "<b>Groupe HARBA</b>   <color=#aaaaaa>maintenant</color>\n" + (reussie ? "El Chef : Wselt ? 9olli \"8asra w t3adet\" !" : "El Chef : Chbik ?! Jawebni !") + "  (+ nouveaux messages)", sn);
        }

        GUIStyle aide = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.LowerRight };
        aide.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
        GUI.color = Color.white;
        if (t > 0.5f) GUI.Label(new Rect(0, H - 34f, W - 16f, 26f), "ESPACE : passer", aide);
        GUI.color = avant;
    }

    // Le panneau d'entree de ville : SFAX (comme sur la route), puis "8asra w t3adet !"
    void PanneauSfax(float W, float H, float a, float echelle)
    {
        float lp = Mathf.Min(W * 0.5f, H * 0.62f) * echelle, hp = lp * 0.42f;
        Rect pan = new Rect((W - lp) / 2f, H * 0.16f, lp, hp);
        Color avant = GUI.color;
        // poteaux
        GUI.color = new Color(0.55f, 0.57f, 0.6f, a);
        GUI.DrawTexture(new Rect(pan.x + lp * 0.18f, pan.yMax, lp * 0.035f, H * 0.12f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(pan.xMax - lp * 0.215f, pan.yMax, lp * 0.035f, H * 0.12f), Texture2D.whiteTexture);
        // bord rouge, fond blanc
        GUI.color = new Color(0.8f, 0.08f, 0.08f, a);
        GUI.DrawTexture(pan, Texture2D.whiteTexture);
        float bord = lp * 0.035f;
        GUI.color = new Color(0.97f, 0.97f, 0.95f, a);
        GUI.DrawTexture(new Rect(pan.x + bord, pan.y + bord, lp - 2 * bord, hp - 2 * bord), Texture2D.whiteTexture);
        GUIStyle ville = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(hp * 0.42f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        Ecrire(new Rect(pan.x, pan.y + hp * 0.08f, lp, hp * 0.55f), "SFAX", ville, new Color(0.08f, 0.08f, 0.1f), a);
        GUIStyle bienv = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(hp * 0.13f), alignment = TextAnchor.MiddleCenter };
        Ecrire(new Rect(pan.x, pan.y + hp * 0.62f, lp, hp * 0.25f), "Bienvenue  -  Marhba", bienv, new Color(0.25f, 0.25f, 0.28f), a);
        // le message de l'arrivee
        GUIStyle gros = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * 0.075f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        Ecrire(new Rect(0, H * 0.6f, W, H * 0.12f), "8asra w t3adet !", gros, new Color(0.35f, 1f, 0.45f), a);
        GUIStyle s2 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * 0.03f), alignment = TextAnchor.MiddleCenter, wordWrap = true };
        Ecrire(new Rect(W * 0.1f, H * 0.72f, W * 0.8f, H * 0.08f), detail, s2, Color.white, a);
        // le client de Sfax sort du petit garage et paie Zgaw
        float u = StyleUI.Unite;
        Rect bulle = new Rect(W * 0.2f, H * 0.80f - u * 0.5f, W * 0.6f, u * 3.6f);
        GUI.color = new Color(1f, 1f, 1f, a);
        StyleUI.Panneau(bulle, new Color(0.98f, 0.96f, 0.90f, 0.95f * a), u * 0.8f);
        GUIStyle sc = StyleUI.Texte(Mathf.RoundToInt(u * 1.3f), new Color(0.10f, 0.09f, 0.08f, a), TextAnchor.MiddleCenter, true, false, true);
        GUI.Label(bulle, "3am Salah (le client) : \"Ya3tik essa7a ya Zgaw ! Hak flousek, w ma ra9itnich.\"", sc);
        GUI.color = avant;
    }

    static void Ecrire(Rect r, string texte, GUIStyle s, Color c, float alpha)
    {
        s.normal.textColor = new Color(0f, 0f, 0f, 0.8f * alpha);
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), texte, s);
        s.normal.textColor = new Color(c.r, c.g, c.b, alpha);
        GUI.Label(r, texte, s);
    }
}
