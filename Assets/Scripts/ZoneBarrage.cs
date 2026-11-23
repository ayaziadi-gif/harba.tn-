using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - un barrage de police sur une route
// Passe a moins de 30 km/h : controle passe, etape suivante.
// Plus vite : barrage force, les 2 voitures du barrage te poursuivent !
// Ajoute automatiquement par GenerateurRoutes : pas besoin de le placer a la main.
public class ZoneBarrage : MonoBehaviour
{
    public int index;          // 1 = premier barrage, 2 = deuxieme...
    public int voie;           // 0 nationale, 1 piste, 2 montagne
    public string nom = "Barrage";
    public float z;
    public List<PoliceChasseur> policiers = new List<PoliceChasseur>();

    bool passe;

    public void RemettreAZero() { passe = false; }

    void OnTriggerEnter(Collider other)
    {
        if (passe) return;
        Rigidbody r = other.attachedRigidbody;
        if (r == null) return;
        VoitureController vc = r.GetComponent<VoitureController>();
        if (vc == null) return;
        passe = true;
        GestionMissions.Barrage(this, r.linearVelocity.magnitude * 3.6f);
    }

    public void Forcer()
    {
        foreach (PoliceChasseur pc in policiers)
            if (pc != null && pc.gameObject.activeInHierarchy) pc.Declencher();
    }
}
