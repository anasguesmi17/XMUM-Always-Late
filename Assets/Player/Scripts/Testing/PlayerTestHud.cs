using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>PlayerTest.unity only - live readout of every player state plus the controls.</summary>
public sealed class PlayerTestHud : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerAnimationController animationController;

    private GUIStyle box;
    private GUIStyle label;

    private void Start()
    {
        if (player == null) player = FindObjectOfType<PlayerController>();
        if (animationController == null && player != null) animationController = player.GetComponent<PlayerAnimationController>();
    }

    private void Update()
    {
        if (player != null && Input.GetKeyDown(KeyCode.N)) Toggle<NightVision>();
        if (player != null && Input.GetKeyDown(KeyCode.C)) Toggle<GraduationCap>();
        if (Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
                ? SceneManager.GetActiveScene().buildIndex
                : 0);
    }

    /// <summary>Previews a level-only feature here: adds it the first time, then switches it off and on.</summary>
    private void Toggle<T>() where T : MonoBehaviour
    {
        if (player.TryGetComponent(out T feature)) feature.enabled = !feature.enabled;
        else player.gameObject.AddComponent<T>();
    }

    private void OnGUI()
    {
        if (player == null)
            return;

        if (box == null)
        {
            box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, padding = new RectOffset(10, 10, 8, 8) };
            label = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
        }

        PlayerEnergy energy = player.Energy;
        GameManager manager = GameManager.Instance;
        string state = animationController != null ? animationController.CurrentState.ToString() : "-";
        string text =
            "<b>XMUM Student - Player Test</b>\n" +
            $"Game state: {(manager != null ? manager.CurrentState.ToString() : "no GameManager")}\n" +
            $"Energy: {energy.Current:0}/{energy.Maximum:0}   Condition: <b>{energy.CurrentCondition}</b>\n" +
            $"Animation: <b>{state}</b>   Speed x{player.SpeedMultiplier:0.00}\n" +
            $"Sprinting: {player.IsSprinting}   Breathing: {player.IsBreathing}\n" +
            $"Riding e-scooter: {player.IsRiding}   Invulnerable: {player.IsInvulnerable}\n\n" +
            "<b>Controls</b>  WASD/Arrows move | LeftShift sprint | Space breathe\n" +
            "E mount scooter | Esc pause | R restart test\n" +
            "Preview: N night light (Level 4) | C graduation cap (Level 5)\n" +
            "Pads: PUDDLE slow | MONKEY hit | DRAIN to dizzy/collapse | REST recover";

        GUI.Box(new Rect(10, 10, 470, 218), GUIContent.none, box);
        GUI.Label(new Rect(20, 16, 455, 213), text, label);
    }
}
