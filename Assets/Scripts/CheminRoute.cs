using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - le trace d'une voie (ligne au milieu de la route)
// Sert a la police et aux contrebandiers concurrents pour suivre la route
// (montees, descentes, zigzags, oued...). Ajoute automatiquement par GenerateurRoutes.
public class CheminRoute : MonoBehaviour
{
    public float largeur = 7f;
    public List<Vector3> points = new List<Vector3>();      // centre de la route, sur le dessus
    public List<float> facteurs = new List<float>();        // facteur de vitesse (virages, montagne, oued...)
    public List<float> distances = new List<float>();       // distance cumulee depuis le debut

    public float Longueur => distances.Count > 0 ? distances[distances.Count - 1] : 0f;

    public void Calculer()
    {
        distances.Clear();
        float d = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            if (i > 0) d += Vector3.Distance(points[i - 1], points[i]);
            distances.Add(d);
        }
    }

    int Segment(float s)
    {
        int n = distances.Count;
        if (n < 2 || s <= 0f) return 0;
        if (s >= distances[n - 1]) return n - 2;
        int lo = 0, hi = n - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (distances[mid] <= s) lo = mid; else hi = mid;
        }
        return lo;
    }

    // Position et direction de la route a la distance s
    public void Evaluer(float s, out Vector3 position, out Vector3 tangente)
    {
        position = transform.position;
        tangente = Vector3.forward;
        if (points.Count < 2 || distances.Count != points.Count) return;

        s = Mathf.Clamp(s, 0f, Longueur);
        int i = Segment(s);
        float seg = distances[i + 1] - distances[i];
        float t = seg > 0.0001f ? (s - distances[i]) / seg : 0f;
        position = Vector3.Lerp(points[i], points[i + 1], t);
        tangente = (points[i + 1] - points[i]).normalized;
    }

    public float Facteur(float s)
    {
        int i = Segment(s) + 1;
        return i < facteurs.Count ? facteurs[i] : 1f;
    }

    // Trouve ou se trouve un objet par rapport a la route :
    // retourne la distance s le long de la route, le decalage lateral (droite = positif)
    // et la distance horizontale entre l'objet et le milieu de la route.
    public float Projeter(Vector3 p, out float lateral, out float distance)
    {
        lateral = 0f;
        distance = float.MaxValue;
        float meilleurS = 0f;
        Vector2 p2 = new Vector2(p.x, p.z);

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 a = new Vector2(points[i].x, points[i].z);
            Vector2 b = new Vector2(points[i + 1].x, points[i + 1].z);
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 0.000001f) continue;

            float t = Mathf.Clamp01(Vector2.Dot(p2 - a, ab) / l2);
            Vector2 q = a + ab * t;
            float d = (p2 - q).magnitude;
            if (d < distance)
            {
                distance = d;
                meilleurS = distances[i] + t * (distances[i + 1] - distances[i]);
                Vector2 droite = new Vector2(ab.y, -ab.x).normalized;
                lateral = Vector2.Dot(p2 - q, droite);
            }
        }
        return meilleurS;
    }
}
