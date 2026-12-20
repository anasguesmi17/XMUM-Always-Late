using System;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Decoupled runtime bridge between Assets/Obstacles/ and Player / UI / Audio scripts.
/// Works seamlessly with TestPlayerMovement right now AND automatically binds to Member 2's
/// PlayerController (TryTakeHazardHit / ApplySpeedModifier) and Member 5's RetroAudio once merged.
/// </summary>
public static class ObstacleFeedbackBridge
{
    private static bool audioResolved;
    private static Action<string> retroAudioPlay;

    // Standard & extended RetroAudio clip names
    public const string SfxWarning = "Warning";
    public const string SfxPop = "Pop";
    public const string SfxSelect = "Select";
    public const string SfxCoin = "Coin";
    public const string SfxWhoosh = "Whoosh";
    public const string SfxScooterBell = "Scooter Bell";
    public const string SfxGooseHonk = "Goose Honk";
    public const string SfxPuddleSplash = "Puddle Splash";

    public static void PlaySfx(string preferredClip, string fallbackClip = null)
    {
        ResolveAudio();
        if (retroAudioPlay == null)
            return;

        if (!string.IsNullOrEmpty(preferredClip))
        {
            if (Resources.Load<AudioClip>("XMUM Audio/" + preferredClip) != null)
            {
                retroAudioPlay(preferredClip);
                return;
            }
        }

        string chosen = !string.IsNullOrEmpty(fallbackClip) ? fallbackClip : preferredClip;
        if (!string.IsNullOrEmpty(chosen))
            retroAudioPlay(chosen);
    }

    private static void ResolveAudio()
    {
        if (audioResolved)
            return;

        audioResolved = true;
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type audioType = assembly.GetType("RetroAudio");
            if (audioType == null)
                continue;

            MethodInfo playMethod = audioType.GetMethod(
                "Play",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(string) },
                null);
            if (playMethod != null)
            {
                retroAudioPlay = (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), playMethod);
                break;
            }
        }
    }

    /// <summary>
    /// Attempts to apply an energy hazard hit to the player, supporting TestPlayerMovement,
    /// Member 2's PlayerController.TryTakeHazardHit(float), or direct PlayerEnergy fallback with i-frames.
    /// </summary>
    public static bool TryApplyPlayerHit(ObjectivePlayer player, float energyCost)
    {
        if (player == null || energyCost <= 0f)
            return false;

        GameManager manager = GameManager.Instance;
        if (manager != null && manager.CurrentState != GameManager.GameState.Playing)
            return false;

        if (player.TryGetComponent(out TestPlayerMovement testMovement) && testMovement.isActiveAndEnabled)
            return testMovement.TryTakeHazardHit(energyCost);

        // Support Member 2's PlayerController (or any custom controller exposing TryTakeHazardHit(float))
        MonoBehaviour[] behaviours = player.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null || !behaviour.isActiveAndEnabled || behaviour is TestPlayerMovement)
                continue;

            MethodInfo hitMethod = behaviour.GetType().GetMethod(
                "TryTakeHazardHit",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(float) },
                null);
            if (hitMethod != null && hitMethod.ReturnType == typeof(bool))
                return (bool)hitMethod.Invoke(behaviour, new object[] { energyCost });
        }

        // Safe fallback using PlayerEnergy + lightweight invulnerability tracker
        if (!player.TryGetComponent(out PlayerEnergy energy) ||
            energy.CurrentCondition == PlayerEnergy.Condition.Collapsed)
            return false;

        ObstacleHitProtection guard = player.GetComponent<ObstacleHitProtection>();
        if (guard == null)
            guard = player.gameObject.AddComponent<ObstacleHitProtection>();

        if (!guard.TryConsumeWindow(0.85f))
            return false;

        energy.Drain(energyCost);
        return true;
    }

    /// <summary>
    /// Applies a 1.2s hydroplane slide & temporary speed drag when stepping on a Level 2 slippery puddle.
    /// Calls Member 2's ApplySpeedModifier / ApplyTemporarySlow if available AND drives HydroplaneSlideEffect.
    /// </summary>
    public static bool TryApplyHydroplane(ObjectivePlayer player, float speedMultiplier, float durationSeconds)
    {
        if (player == null || durationSeconds <= 0f)
            return false;

        GameManager manager = GameManager.Instance;
        if (manager != null && manager.CurrentState != GameManager.GameState.Playing)
            return false;

        if (player.TryGetComponent(out PlayerEnergy energy) &&
            energy.CurrentCondition == PlayerEnergy.Condition.Collapsed)
            return false;

        bool invokedCustomSlow = false;
        MonoBehaviour[] behaviours = player.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null || !behaviour.isActiveAndEnabled)
                continue;

            Type type = behaviour.GetType();
            MethodInfo modMethod = type.GetMethod("ApplySpeedModifier", new[] { typeof(float), typeof(float) })
                                ?? type.GetMethod("ApplyTemporarySlow", new[] { typeof(float), typeof(float) });
            if (modMethod != null)
            {
                modMethod.Invoke(behaviour, new object[] { speedMultiplier, durationSeconds });
                invokedCustomSlow = true;
            }
        }

        HydroplaneSlideEffect slide = player.GetComponent<HydroplaneSlideEffect>();
        if (slide == null)
            slide = player.gameObject.AddComponent<HydroplaneSlideEffect>();

        return slide.TriggerSlide(speedMultiplier, durationSeconds, !invokedCustomSlow);
    }

    public static float GetPlayerHorizontalVelocity(ObjectivePlayer player)
    {
        if (player == null)
            return 0f;

        if (player.TryGetComponent(out TestPlayerMovement testMovement) && testMovement.isActiveAndEnabled)
            return testMovement.HorizontalMotion;

        if (player.TryGetComponent(out Rigidbody2D rb))
            return rb.velocity.x;

        return 0f;
    }
}

/// <summary>
/// Fallback invulnerability timer when a player object does not use TestPlayerMovement.
/// </summary>
[DisallowMultipleComponent]
public sealed class ObstacleHitProtection : MonoBehaviour
{
    private float protectedUntil;

    public bool TryConsumeWindow(float seconds)
    {
        if (Time.time < protectedUntil)
            return false;

        protectedUntil = Time.time + seconds;
        return true;
    }
}

/// <summary>
/// Non-destructive hydroplane momentum slide & temporary speed drag for Level 2 rain puddles.
/// Preserves initial glide momentum briefly while applying 35% drag so puddles feel slippery without stunlocking.
/// </summary>
[DisallowMultipleComponent]
public sealed class HydroplaneSlideEffect : MonoBehaviour
{
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private float remaining;
    private float totalDuration;
    private float speedMultiplier = 0.65f;
    private bool applyPhysicsDrag = true;
    private Vector2 entryGlideVelocity;
    private float cooldownUntil;

    public bool IsSliding => remaining > 0f;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public bool TriggerSlide(float multiplier, float duration, bool controlRigidbodyVelocity)
    {
        if (Time.time < cooldownUntil)
            return false;

        if (body == null)
            body = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        speedMultiplier = Mathf.Clamp(multiplier, 0.25f, 1f);
        totalDuration = Mathf.Max(0.2f, duration);
        remaining = totalDuration;
        applyPhysicsDrag = controlRigidbodyVelocity;
        cooldownUntil = Time.time + duration * 0.85f;

        Vector2 currentVel = body != null ? body.velocity : Vector2.right * 3.5f;
        if (currentVel.sqrMagnitude < 0.25f)
        {
            float facing = spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
            currentVel = new Vector2(facing * 3.2f, 0f);
        }

        // Brief hydroplane glide forward + slight lateral drift
        entryGlideVelocity = new Vector2(
            currentVel.x * 0.82f,
            Mathf.Clamp(currentVel.y * 0.45f, -1.2f, 1.2f));
        return true;
    }

    private void FixedUpdate()
    {
        if (remaining <= 0f)
            return;

        GameManager manager = GameManager.Instance;
        if (manager != null && manager.CurrentState != GameManager.GameState.Playing)
            return;

        remaining -= Time.fixedDeltaTime;
        if (!applyPhysicsDrag || body == null)
            return;

        // First 35% of slide preserves hydroplane momentum; remainder applies 35% wet-paver speed drag.
        float progress = 1f - Mathf.Clamp01(remaining / totalDuration);
        Vector2 desiredVelocity = body.velocity * speedMultiplier;
        float glideBlend = Mathf.Clamp01(1f - progress / 0.42f) * 0.58f;
        body.velocity = Vector2.Lerp(desiredVelocity, entryGlideVelocity, glideBlend);
    }
}
