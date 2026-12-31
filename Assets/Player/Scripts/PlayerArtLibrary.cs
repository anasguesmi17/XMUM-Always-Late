using UnityEngine;

/// <summary>
/// Member 2 - one asset that holds every student sprite and Animator Controller.
/// Lives at Assets/Player/Resources/XMUMPlayerArt.asset so the player can be installed
/// into any level at runtime (see PlayerRuntimeInstaller) without editing the level scenes.
/// Tools > XMUM Player > 0. Build Animations fills it in.
/// </summary>
[CreateAssetMenu(menuName = "XMUM/Player Art Library", fileName = "XMUMPlayerArt")]
public sealed class PlayerArtLibrary : ScriptableObject
{
    public const string ResourcePath = "XMUMPlayerArt";

    /// <summary>Bumped when the generated animations change, so the editor rebuilds them.</summary>
    public int version;

    [Header("Levels")]
    [Tooltip("Swap the old TestPlayerMovement student for the Member 2 player when a level loads.")]
    public bool installInLevels = true;

    [Header("Animator Controllers")]
    public RuntimeAnimatorController body;
    public RuntimeAnimatorController stars;
    public RuntimeAnimatorController sweat;
    public RuntimeAnimatorController breath;
    public RuntimeAnimatorController wind;

    [Header("Sprites (fallback when no Animator)")]
    public Sprite[] idle = new Sprite[0];
    public Sprite[] run = new Sprite[0];
    public Sprite[] sprint = new Sprite[0];
    public Sprite[] breathing = new Sprite[0];
    public Sprite[] dizzy = new Sprite[0];
    public Sprite[] collapsed = new Sprite[0];
    public Sprite[] riding = new Sprite[0];
    public Sprite[] starsFrames = new Sprite[0];
    public Sprite[] sweatFrames = new Sprite[0];
    public Sprite[] breathFrames = new Sprite[0];
    public Sprite[] windFrames = new Sprite[0];

    [Header("Final Project extras")]
    public Sprite graduationCap;
    public Sprite[] dustFrames = new Sprite[0];

    private static PlayerArtLibrary cached;

    public static PlayerArtLibrary Load()
    {
        if (cached == null)
            cached = Resources.Load<PlayerArtLibrary>(ResourcePath);
        return cached;
    }
}
