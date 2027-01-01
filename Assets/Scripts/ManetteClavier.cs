using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic;

// Contrebande Tunisie - LA MANETTE (Xbox, PlayStation, ou toute manette USB / Bluetooth)
// Branche la manette AVANT de lancer le Play. Le clavier et la souris marchent toujours.
// La manette "appuie" sur les touches du clavier pour toi :
//   Stick gauche / croix      = fleches (diriger, menus, stations de la radio)
//   Gachette droite (RT / R2) = accelerer        Gachette gauche (LT / L2) = freiner / reculer
//   A (Croix PS)              = ENTREE + E (valider, tirer la bache, arracher la plaque, verser un bidon)
//   B (Rond PS)               = ESPACE (frein a main, passer l'intro, fuir au controle)
//   X (Carre PS)              = K klaxon          Y (Triangle PS) = C vue interieure
//   LB / L1                   = R radio           RB / R1         = P reparer
//   START / OPTIONS           = ECHAP (menu)      Clic stick droit = M musique
// Rien a placer dans la scene.
public class ManetteClavier : MonoBehaviour
{
    static Keyboard virtuel;
    readonly List<Key> touches = new List<Key>();
    readonly HashSet<Key> avant = new HashSet<Key>();
    bool annonce;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { virtuel = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Lancer()
    {
        GameObject g = new GameObject("Manette (clavier virtuel)");
        g.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(g);
        g.AddComponent<ManetteClavier>();
    }

    void Update()
    {
        Gamepad m = Gamepad.current;
        if (m == null) return;
        if (!annonce) { annonce = true; Debug.Log("[Manette] Manette trouvee : " + m.displayName); }
        if (virtuel == null || !virtuel.added) virtuel = InputSystem.AddDevice<Keyboard>("Manette clavier virtuel");

        touches.Clear();
        Vector2 s = m.leftStick.ReadValue() + m.dpad.ReadValue();
        if (s.x < -0.35f) touches.Add(Key.LeftArrow);
        if (s.x > 0.35f) touches.Add(Key.RightArrow);
        if (s.y > 0.5f || m.rightTrigger.ReadValue() > 0.2f) touches.Add(Key.UpArrow);
        if (s.y < -0.5f || m.leftTrigger.ReadValue() > 0.2f) touches.Add(Key.DownArrow);
        if (m.buttonSouth.isPressed) { touches.Add(Key.Enter); touches.Add(Key.E); }
        if (m.buttonEast.isPressed || m.leftStickButton.isPressed) touches.Add(Key.Space);
        if (m.buttonWest.isPressed) touches.Add(Key.K);
        if (m.buttonNorth.isPressed) touches.Add(Key.C);
        if (m.leftShoulder.isPressed) touches.Add(Key.R);
        if (m.rightShoulder.isPressed) touches.Add(Key.P);
        if (m.startButton.isPressed || m.selectButton.isPressed) touches.Add(Key.Escape);
        if (m.rightStickButton.isPressed) touches.Add(Key.M);

        // on n'envoie que quand quelque chose change (le vrai clavier reste utilisable)
        bool change = touches.Count != avant.Count;
        if (!change) foreach (Key k in touches) if (!avant.Contains(k)) { change = true; break; }
        if (!change) return;
        avant.Clear();
        foreach (Key k in touches) avant.Add(k);
        InputSystem.QueueStateEvent(virtuel, new KeyboardState(touches.ToArray()));
        virtuel.MakeCurrent();
    }

    void OnDestroy()
    {
        if (virtuel != null && virtuel.added) InputSystem.RemoveDevice(virtuel);
        virtuel = null;
    }
}
