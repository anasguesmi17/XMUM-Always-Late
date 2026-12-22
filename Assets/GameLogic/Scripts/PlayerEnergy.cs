using System;
using UnityEngine;

public sealed class PlayerEnergy : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    public enum Condition { Normal, Dizzy, Collapsed }
    public Condition CurrentCondition { get; private set; }
    public float Current { get; private set; }
    public float Maximum => Settings == null ? 100f : Mathf.Max(1f, Settings.maxEnergy);
    public float Fraction => Current / Maximum;
    public bool IsMoving { get; set; }
    public bool IsBreathing { get; set; }
    public bool IsRaining { get; set; }
    public bool IsSheltered { get; set; }
    public event Action<Condition> ConditionChanged;

    private GameManager Manager => gameManager != null ? gameManager : GameManager.Instance;
    private LevelSettings Settings => Manager != null ? Manager.Settings : null;
    private bool CanChange => Manager != null && Manager.CurrentState == GameManager.GameState.Playing;
    internal UphillStaminaZone UphillZone { get; set; }
    private bool WalkingUphill => UphillZone != null && CanChange && !Manager.HasScooter && UphillZone.ContainsPlayer;
    public float UphillSpeedMultiplier => WalkingUphill ? UphillZone.FootSpeed : 1f;

    private float collapseTime;

    private void Start() => Current = Maximum;

    private void Update()
    {
        LevelSettings settings = Settings;
        if (!CanChange || settings == null)
            return;

        float delta = Time.deltaTime;
        if (CurrentCondition == Condition.Collapsed)
        {
            collapseTime += delta;
            // The installed controller suppresses breathing input while mounted.
            // Keep the existing Space recovery available during a mounted collapse.
            if (IsBreathing || (Manager.HasScooter && Input.GetKey(KeyCode.Space)))
                Current = Mathf.Min(Maximum, Current + settings.breathingRecovery * delta);

            if (collapseTime >= settings.collapseDuration &&
                Fraction >= Mathf.Clamp(settings.standUpThreshold, 0.01f, 1f))
                UpdateCondition();

            return;
        }

        float rate = IsMoving ? -settings.movementDrain :
            IsSheltered ? settings.shelterRecovery : settings.restRecovery;
        if (IsRaining && !IsSheltered)
            rate -= settings.rainDrain;

        ChangeEnergy(rate * delta);
        if (IsMoving && WalkingUphill)
            Drain(settings.movementDrain * (UphillZone.DrainMultiplier - 1f) * delta);
    }

    public void Drain(float amount)
    {
        if (CanChange && amount > 0f && CurrentCondition != Condition.Collapsed)
            ChangeEnergy(-amount);
    }

    public void Restore(float amount)
    {
        if (CanChange && amount > 0f && CurrentCondition != Condition.Collapsed)
            ChangeEnergy(amount);
    }

    private void ChangeEnergy(float change)
    {
        Current = Mathf.Clamp(Current + change, 0f, Maximum);
        if (Current <= 0f)
            collapseTime = 0f;

        UpdateCondition();
    }

    private void UpdateCondition()
    {
        float dizzyThreshold = Settings == null ? 0.25f : Settings.dizzyThreshold;
        Condition next = Current <= 0f ? Condition.Collapsed :
            Fraction <= dizzyThreshold ? Condition.Dizzy : Condition.Normal;
        if (next == CurrentCondition)
            return;

        CurrentCondition = next;
        ConditionChanged?.Invoke(next);
    }
}

