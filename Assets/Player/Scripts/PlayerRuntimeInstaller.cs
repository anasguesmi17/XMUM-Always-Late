using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Member 2 - puts the new student player into every level when it loads.
///
/// The levels still contain the team's "Test Player" (TestPlayerMovement + PlayerEnergy + ObjectivePlayer).
/// Instead of editing Level1/2/3.unity, this adds PlayerAnimationController (Animator + effects) and
/// PlayerController to that object at load time. PlayerController then switches TestPlayerMovement off
/// and keeps it in sync, so RetroGameUI, hazards, traffic and the camera keep working.
///
/// Turn it off with the "Install In Levels" checkbox on Assets/Player/Resources/XMUMPlayerArt.asset.
/// </summary>
public static class PlayerRuntimeInstaller
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayerArtLibrary library = PlayerArtLibrary.Load();
        if (library == null || !library.installInLevels)
            return;

        foreach (TestPlayerMovement legacy in Object.FindObjectsOfType<TestPlayerMovement>())
        {
            if (legacy.gameObject.scene == scene)
                Install(legacy.gameObject, library);
        }
    }

    /// <summary>Adds the Member 2 components to a player object. Safe to call twice.</summary>
    public static void Install(GameObject player, PlayerArtLibrary library)
    {
        if (player.TryGetComponent(out PlayerController _))
        {
            InstallLevelExtras(player);
            return;
        }

        if (!player.TryGetComponent(out PlayerEnergy _) || !player.TryGetComponent(out Rigidbody2D _))
        {
            Debug.LogWarning($"[XMUM Player] '{player.name}' has no PlayerEnergy/Rigidbody2D - not upgraded.");
            return;
        }

        if (!player.TryGetComponent(out PlayerAnimationController animation))
            animation = player.AddComponent<PlayerAnimationController>();
        animation.Configure(library);

        // Added last: its Awake finds the animation controller and switches TestPlayerMovement off.
        PlayerController controller = player.AddComponent<PlayerController>();
        InstallLevelExtras(player);
        StartAtScooterIfRequested(controller);
        Debug.Log($"[XMUM Player] Member 2 player installed on '{player.name}' in {player.scene.name} " +
                  $"(Animator: {(library.body != null ? library.body.name : "none")}).");
    }

    /// <summary>Level 4 is played in the dark and Level 5 in a graduation cap. Other levels stay the same.</summary>
    private static void InstallLevelExtras(GameObject player)
    {
        switch (player.scene.name)
        {
            case "Level4": NightVision.Install(player); break;
            case "Level5": GraduationCap.Install(player); break;
        }
    }

    public const string StartAtScooterKey = "XMUMPlayer.StartAtScooter";

    /// <summary>Editor-only test shortcut: start Level 3 right beside the D5 parking scooter.</summary>
    private static void StartAtScooterIfRequested(PlayerController controller)
    {
#if UNITY_EDITOR
        if (!UnityEditor.SessionState.GetBool(StartAtScooterKey, false))
            return;
        UnityEditor.SessionState.SetBool(StartAtScooterKey, false);

        PrototypeScooter scooter = Object.FindObjectOfType<PrototypeScooter>();
        if (scooter == null)
            return;
        Vector3 spot = scooter.transform.position;
        controller.PlaceOnRoad(new Vector2(spot.x - 0.5f, spot.y), PrototypeRoad.Segment.Parking);
        Debug.Log("[XMUM Player] Test start: at the D5 scooter - the student hops on and rides (walk right to drive).");
#endif
    }
}
