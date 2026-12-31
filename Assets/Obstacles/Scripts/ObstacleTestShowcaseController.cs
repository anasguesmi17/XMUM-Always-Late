using UnityEngine;

/// <summary>
/// Interactive Q&A & Playtest harness for Assets/Scenes/Testing/ObstacleTest.unity.
/// Lets Member 3 demonstrate every wildlife state machine, toggle Level 2 Rain + Shelter clipping,
/// spawn Falling Durians and Steady/Weaving Oncoming E-Scooters, and test Level 1-3 profile gating live.
/// </summary>
[DisallowMultipleComponent]
public sealed class ObstacleTestShowcaseController : MonoBehaviour
{
    [SerializeField] private ObstacleDirector director;
    [SerializeField] private RetroWeatherController weather;
    [SerializeField] private FallingDurianSpawner durianSpawner;
    [SerializeField] private OncomingScooterSpawner scooterSpawner;
    [SerializeField] private SecurityBuggySpawner buggySpawner;
    [SerializeField] private PlayerEnergy playerEnergy;

    [Header("Tiered Level Profiles")]
    [SerializeField] private ObstacleLevelProfile level1Profile;
    [SerializeField] private ObstacleLevelProfile level2Profile;
    [SerializeField] private ObstacleLevelProfile level3Profile;
    [SerializeField] private ObstacleLevelProfile level4Profile;
    [SerializeField] private ObstacleLevelProfile level5Profile;

    private string currentModeLabel = "ALL STATIONS (SANDBOX)";
    private bool nightPreviewActive;

    public string CurrentModeLabel => currentModeLabel;
    public bool NightPreviewActive => nightPreviewActive;

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        if (Input.GetKeyDown(KeyCode.T) && durianSpawner != null)
            durianSpawner.SpawnAheadOfPlayer(director);

        if (Input.GetKeyDown(KeyCode.Y) && scooterSpawner != null)
            scooterSpawner.TriggerScooterWave(OncomingScooterHazard.Variant.SteadySpeeder);

        if (Input.GetKeyDown(KeyCode.U) && scooterSpawner != null)
            scooterSpawner.TriggerScooterWave(OncomingScooterHazard.Variant.WeavingStudent);

        if (Input.GetKeyDown(KeyCode.B) && buggySpawner != null)
            buggySpawner.TriggerBuggyPatrol();

        if (Input.GetKeyDown(KeyCode.N))
            SetNightVisionPreview(!nightPreviewActive);

        if (Input.GetKeyDown(KeyCode.H) && playerEnergy != null)
        {
            playerEnergy.Restore(100f);
            if (director != null)
                director.SpawnPopup(playerEnergy.transform.position + Vector3.up * 2.2f, "ENERGY RESTORED!", ObstaclePalette.Green);
        }

        if (Input.GetKeyDown(KeyCode.Alpha0))
            EnableAllSandboxStations();
        else if (Input.GetKeyDown(KeyCode.Alpha1) && level1Profile != null)
            ApplyPreviewProfile(level1Profile, "L1 SUNNY MORNING", false);
        else if (Input.GetKeyDown(KeyCode.Alpha2) && level2Profile != null)
            ApplyPreviewProfile(level2Profile, "L2 SEPANG RAINSTORM", false);
        else if (Input.GetKeyDown(KeyCode.Alpha3) && level3Profile != null)
            ApplyPreviewProfile(level3Profile, "L3 FINAL EXAM RUSH", false);
        else if (Input.GetKeyDown(KeyCode.Alpha4) && level4Profile != null)
            ApplyPreviewProfile(level4Profile, "L4 11:59 NIGHT DEADLINE", true);
        else if (Input.GetKeyDown(KeyCode.Alpha5) && level5Profile != null)
            ApplyPreviewProfile(level5Profile, "L5 GRADUATION DAY", false);
    }

    private void ApplyPreviewProfile(ObstacleLevelProfile profile, string label, bool enableNightPreview)
    {
        currentModeLabel = label;
        SetNightVisionPreview(enableNightPreview);
        if (director == null)
            return;

        SetAllIgnoreProfileGates(false);
        director.SetProfile(profile);
        if (playerEnergy != null)
            director.SpawnPopup(playerEnergy.transform.position + Vector3.up * 2.3f, "PROFILE: " + label, ObstaclePalette.Yellow, 1.0f, 3.5f);
    }

    private void SetNightVisionPreview(bool enable)
    {
        nightPreviewActive = enable;
        if (playerEnergy == null)
            return;

        NightVision night = enable
            ? NightVision.Install(playerEnergy.gameObject)
            : playerEnergy.GetComponent<NightVision>();
        if (night != null)
            night.enabled = enable;
    }

    private void EnableAllSandboxStations()
    {
        currentModeLabel = "ALL STATIONS (SANDBOX)";
        foreach (MonkeyHazard m in FindObjectsOfType<MonkeyHazard>(true)) m.gameObject.SetActive(true);
        foreach (LizardHazard l in FindObjectsOfType<LizardHazard>(true)) l.gameObject.SetActive(true);
        foreach (FurongGooseFamilyHazard g in FindObjectsOfType<FurongGooseFamilyHazard>(true)) g.gameObject.SetActive(true);
        foreach (BushSnakeHazard s in FindObjectsOfType<BushSnakeHazard>(true)) s.gameObject.SetActive(true);
        foreach (SlipperyPuddle p in FindObjectsOfType<SlipperyPuddle>(true)) p.gameObject.SetActive(true);
        if (playerEnergy != null && director != null)
            director.SpawnPopup(playerEnergy.transform.position + Vector3.up * 2.3f, "ALL STATIONS ENABLED", ObstaclePalette.Green, 1.0f, 3.5f);
    }

    private static void SetAllIgnoreProfileGates(bool ignore)
    {
        // Runtime helper only affects objects currently in ObstacleTest scene
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        foreach (MonkeyHazard m in FindObjectsOfType<MonkeyHazard>(true))
            typeof(MonkeyHazard).GetField("ignoreProfileGate", flags)?.SetValue(m, ignore);
        foreach (LizardHazard l in FindObjectsOfType<LizardHazard>(true))
            typeof(LizardHazard).GetField("ignoreProfileGate", flags)?.SetValue(l, ignore);
        foreach (FurongGooseFamilyHazard g in FindObjectsOfType<FurongGooseFamilyHazard>(true))
            typeof(FurongGooseFamilyHazard).GetField("ignoreProfileGate", flags)?.SetValue(g, ignore);
        foreach (BushSnakeHazard s in FindObjectsOfType<BushSnakeHazard>(true))
            typeof(BushSnakeHazard).GetField("ignoreProfileGate", flags)?.SetValue(s, ignore);
        foreach (SlipperyPuddle p in FindObjectsOfType<SlipperyPuddle>(true))
            typeof(SlipperyPuddle).GetField("ignoreProfileGate", flags)?.SetValue(p, ignore);
    }
}
