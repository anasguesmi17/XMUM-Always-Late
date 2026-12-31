using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Member 2 - builds the Unity animation assets for the student from the sprites in Assets/Player/Sprites:
///   Assets/Player/Animations/Clips/*.anim       one looping sprite clip per state / effect
///   Assets/Player/Animations/XMUM_Student.controller   body state machine (int "State" + bools)
///   Assets/Player/Animations/FX_*.controller     one looping controller per effect
///   Assets/Player/Resources/XMUMPlayerArt.asset  library used by the prefab and the level installer
/// Runs automatically once after the scripts compile (if the assets are missing or out of date),
/// or by hand from Tools > XMUM Player > 0. Build Animations.
/// </summary>
[InitializeOnLoad]
public static class XMUMPlayerAnimationBuilder
{
    public const int Version = 2;
    public const string LibraryPath = "Assets/Player/Resources/XMUMPlayerArt.asset";
    private const string SpritesRoot = "Assets/Player/Sprites";
    private const string AnimRoot = "Assets/Player/Animations";
    private const string ClipRoot = AnimRoot + "/Clips";

    private struct ClipSpec
    {
        public string Name, Folder, Prefix;
        public float Fps;
        public ClipSpec(string name, string folder, string prefix, float fps)
        {
            Name = name; Folder = folder; Prefix = prefix; Fps = fps;
        }
    }

    // Order matches PlayerAnimationController.State (the Animator "State" parameter value).
    private static readonly ClipSpec[] BodyClips =
    {
        new ClipSpec("Idle", "Idle", "Student_Idle", PlayerAnimationController.IdleFps),
        new ClipSpec("Run", "Run", "Student_Run", PlayerAnimationController.RunFps),
        new ClipSpec("Sprint", "Sprint", "Student_Sprint", PlayerAnimationController.SprintFps),
        new ClipSpec("Breathing", "Breathing", "Student_Breathing", PlayerAnimationController.BreathingFps),
        new ClipSpec("Dizzy", "Dizzy", "Student_Dizzy", PlayerAnimationController.DizzyFps),
        new ClipSpec("Collapsed", "Collapsed", "Student_Collapsed", PlayerAnimationController.CollapsedFps),
        new ClipSpec("Riding", "Riding", "Student_Riding", PlayerAnimationController.RidingFps),
    };

    private static readonly ClipSpec Stars = new ClipSpec("FX_DizzyStars", "Effects", "DizzyStars", PlayerAnimationController.StarsFps);
    private static readonly ClipSpec Sweat = new ClipSpec("FX_Sweat", "Effects", "Sweat", PlayerAnimationController.SweatFps);
    private static readonly ClipSpec Breath = new ClipSpec("FX_Breath", "Effects", "Breath", PlayerAnimationController.BreathFps);
    private static readonly ClipSpec Wind = new ClipSpec("FX_Wind", "Effects", "Wind", PlayerAnimationController.WindFps);

    static XMUMPlayerAnimationBuilder()
    {
        EditorApplication.delayCall += AutoBuild;
    }

    private static void AutoBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        var library = AssetDatabase.LoadAssetAtPath<PlayerArtLibrary>(LibraryPath);
        if (library != null && library.version >= Version && library.body != null)
            return;
        if (!AssetDatabase.IsValidFolder(SpritesRoot + "/Idle"))
            return;

        Debug.Log("[XMUM Player] Building Animator clips and controllers (first run)...");
        BuildAll();
        XMUMPlayerTools.BuildPrefab();
    }

    [MenuItem("Tools/XMUM Player/0. Build Animations")]
    public static void BuildAllMenu()
    {
        PlayerArtLibrary library = BuildAll();
        XMUMPlayerTools.BuildPrefab();
        Selection.activeObject = library.body;
        Debug.Log("[XMUM Player] Animations built: 11 clips, XMUM_Student.controller (7 states), 4 effect controllers; prefab updated.");
    }

    public static PlayerArtLibrary BuildAll()
    {
        XMUMPlayerTools.FixSpriteImportSettings();
        EnsureFolder(ClipRoot);
        EnsureFolder("Assets/Player/Resources");

        var library = AssetDatabase.LoadAssetAtPath<PlayerArtLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<PlayerArtLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        // Body clips + state machine.
        var bodyClips = BodyClips.Select(spec => BuildClip(spec)).ToArray();
        library.body = BuildBodyController(bodyClips);

        // Effect clips + single-state controllers.
        library.stars = BuildLoopController(BuildClip(Stars), Stars.Name);
        library.sweat = BuildLoopController(BuildClip(Sweat), Sweat.Name);
        library.breath = BuildLoopController(BuildClip(Breath), Breath.Name);
        library.wind = BuildLoopController(BuildClip(Wind), Wind.Name);

        // Raw frames for the no-Animator fallback.
        library.idle = Frames(BodyClips[0]);
        library.run = Frames(BodyClips[1]);
        library.sprint = Frames(BodyClips[2]);
        library.breathing = Frames(BodyClips[3]);
        library.dizzy = Frames(BodyClips[4]);
        library.collapsed = Frames(BodyClips[5]);
        library.riding = Frames(BodyClips[6]);
        library.starsFrames = Frames(Stars);
        library.sweatFrames = Frames(Sweat);
        library.breathFrames = Frames(Breath);
        library.windFrames = Frames(Wind);
        AssignExtras(library);
        library.version = Version;

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log("[XMUM Player] Animator assets ready in " + AnimRoot);
        return library;
    }

    /// <summary>Links the Final Project sprites without rebuilding (and re-creating) the Animator assets.</summary>
    [MenuItem("Tools/XMUM Player/4. Link Cap And Dust Sprites")]
    public static void LinkExtras()
    {
        XMUMPlayerTools.FixSpriteImportSettings();
        var library = AssetDatabase.LoadAssetAtPath<PlayerArtLibrary>(LibraryPath);
        AssignExtras(library);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssetIfDirty(library);
        Debug.Log("[XMUM Player] Graduation cap and dust sprites linked in " + LibraryPath);
    }

    private static void AssignExtras(PlayerArtLibrary library)
    {
        library.graduationCap = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "/Effects/GraduationCap.png");
        library.dustFrames = Frames(new ClipSpec("FX_Dust", "Effects", "Dust", 1f));
    }

    private static Sprite[] Frames(ClipSpec spec) =>
        AssetDatabase.FindAssets("t:Sprite", new[] { $"{SpritesRoot}/{spec.Folder}" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileName(p).StartsWith(spec.Prefix + "_"))
            .OrderBy(p => p)
            .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p))
            .Where(s => s != null)
            .ToArray();

    /// <summary>A looping sprite-swap clip: one key per frame, plus a final key so the last frame holds.</summary>
    private static AnimationClip BuildClip(ClipSpec spec)
    {
        string path = $"{ClipRoot}/{spec.Name}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.frameRate = 60f; // fine sample grid so each frame lasts exactly 1/fps
        Sprite[] frames = Frames(spec);
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / spec.Fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe
        {
            time = frames.Length / spec.Fps,
            value = frames.Length > 0 ? frames[frames.Length - 1] : null
        };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController NewController(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static AnimatorController BuildBodyController(AnimationClip[] clips)
    {
        AnimatorController controller = NewController($"{AnimRoot}/XMUM_Student.controller");
        controller.AddParameter("State", AnimatorControllerParameterType.Int);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsRiding", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDizzy", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        // Lay the states out in a ring so the graph is readable in the Animator window.
        for (int i = 0; i < clips.Length; i++)
        {
            float angle = i / (float)clips.Length * Mathf.PI * 2f;
            var position = new Vector3(450f + Mathf.Cos(angle) * 260f, 150f + Mathf.Sin(angle) * 170f, 0f);
            AnimatorState state = machine.AddState(BodyClips[i].Name, position);
            state.motion = clips[i];
            state.writeDefaultValues = false;
            if (i == 0)
                machine.defaultState = state;

            // Any State -> this state when State == i (instant, pixel art has no blending).
            AnimatorStateTransition transition = machine.AddAnyStateTransition(state);
            transition.AddCondition(AnimatorConditionMode.Equals, i, "State");
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.canTransitionToSelf = false;
        }

        machine.anyStatePosition = new Vector3(60f, 150f, 0f);
        machine.entryPosition = new Vector3(60f, 60f, 0f);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorController BuildLoopController(AnimationClip clip, string name)
    {
        AnimatorController controller = NewController($"{AnimRoot}/{name}.controller");
        AnimatorState state = controller.layers[0].stateMachine.AddState("Loop");
        state.motion = clip;
        state.writeDefaultValues = false;
        controller.layers[0].stateMachine.defaultState = state;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
