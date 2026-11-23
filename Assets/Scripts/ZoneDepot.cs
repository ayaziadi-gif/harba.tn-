using UnityEngine;

// Contrebande Tunisie - un depot ou on charge / livre la sel3a
// Le depot 0 est le point de depart. La mission N part du depot N-1 et livre au depot N.
// Ajoute automatiquement par GenerateurRoutes : pas besoin de le placer a la main.
public class ZoneDepot : MonoBehaviour
{
    public int index;
    public string nom = "Depot";
    public float zEntree;      // debut de la cour du depot
    public float zSortie;      // fin de la cour du depot
    public Vector3 depart;     // ou la voiture du joueur est placee au debut d'une mission
    public Vector3 chargement; // ou la voiture attend pendant qu'on la charge (introduction)

    void OnTriggerEnter(Collider other)
    {
        Rigidbody r = other.attachedRigidbody;
        if (r == null || r.GetComponent<VoitureController>() == null) return;
        GestionMissions.Livraison(index);
    }
}
