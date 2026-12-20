using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class ObstacleTestDisplay : MonoBehaviour
{
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private GameManager manager;
    [SerializeField] private ObstacleTestShowcaseController showcase;

    private TextMeshProUGUI label;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
    }

    private void LateUpdate()
    {
        if (energy == null || manager == null)
            return;

        string rainBadge = energy.IsRaining
            ? (energy.IsSheltered ? "<color=#5BC970>SHELTERED (+ENERGY)</color>" : "<color=#7EC8E3>RAINING (-DRAIN)</color>")
            : "<color=#FFD23F>CLEAR SKY</color>";

        HydroplaneSlideEffect slide = energy.GetComponent<HydroplaneSlideEffect>();
        string slipBadge = slide != null && slide.IsSliding ? "  |  <color=#BCE7FD>HYDROPLANE SLIP!</color>" : "";
        string modeBadge = showcase != null ? $"  |  Mode: <color=#FFD23F>{showcase.CurrentModeLabel}</color>" : "";

        label.text =
            $"<mark=#1B1B2FE6>  Energy {energy.Current:0.0}/{energy.Maximum:0} ({energy.CurrentCondition})  |  " +
            $"{rainBadge}{slipBadge}  |  Timer {manager.Timer.GetFormattedTime()}{modeBadge}  </mark>\n" +
            "<mark=#1B1B2FCC>  <size=72%>[WASD/Arrows] Move  |  [Space] Breathe  |  [R] Toggle Rain  |  [T] Drop Durian  |  [Y] Steady Scooter  |  [U] Weaving Scooter  |  [H] Heal  |  [0/1/2/3] Profile Gate</size>  </mark>";
    }
}
