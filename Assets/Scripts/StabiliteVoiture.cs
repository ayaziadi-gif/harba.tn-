using UnityEngine;

// Contrebande Tunisie - stabilite de la voiture (physique plus realiste)
// - Force d'appui : plus on va vite, plus la voiture est plaquee au sol
// - Gravite plus forte quand les roues ne touchent plus le sol : la voiture retombe vite
// - Interdit de s'envoler : la vitesse vers le haut est limitee quand on est en l'air
// - Suspension plus ferme et rotation limitee : plus de tonneaux fous
// A mettre sur l'objet "Voiture" (Add Component -> Stabilite Voiture). Rien a remplir.
[RequireComponent(typeof(Rigidbody))]
public class StabiliteVoiture : MonoBehaviour
{
    [Header("Plaquer au sol")]
    public float forceAppui = 3f;            // force = forceAppui x vitesse^2
    public float graviteEnLAir = 2.5f;       // 2.5 = gravite 2,5 fois plus forte en l'air
    public float vitesseMaxVersLeHaut = 2f;  // m/s maximum vers le haut quand on est en l'air

    [Header("Suspension")]
    public float ressort = 40000f;
    public float amortisseur = 6000f;
    public float courseSuspension = 0.2f;

    [Header("Rotation")]
    public float rotationMax = 3f;           // vitesse de rotation max (radians/s)

    Rigidbody rb;
    WheelCollider[] roues;

    public int RouesAuSol { get; private set; }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        roues = GetComponentsInChildren<WheelCollider>();

        foreach (WheelCollider r in roues)
        {
            JointSpring s = r.suspensionSpring;
            s.spring = ressort;
            s.damper = amortisseur;
            s.targetPosition = 0.5f;
            r.suspensionSpring = s;
            r.suspensionDistance = courseSuspension;
        }

        rb.maxAngularVelocity = rotationMax;
        rb.angularDamping = Mathf.Max(rb.angularDamping, 0.5f);
    }

    void FixedUpdate()
    {
        int auSol = 0;
        foreach (WheelCollider r in roues)
            if (r.isGrounded) auSol++;
        RouesAuSol = auSol;

        float vitesse = rb.linearVelocity.magnitude;

        if (auSol > 0)
        {
            // Plaque la voiture contre la route
            rb.AddForce(-transform.up * forceAppui * vitesse * vitesse);
        }
        else
        {
            // En l'air : retomber vite et ne jamais monter
            rb.AddForce(Physics.gravity * (graviteEnLAir - 1f), ForceMode.Acceleration);

            Vector3 v = rb.linearVelocity;
            if (v.y > vitesseMaxVersLeHaut)
            {
                v.y = vitesseMaxVersLeHaut;
                rb.linearVelocity = v;
            }
        }
    }
}
