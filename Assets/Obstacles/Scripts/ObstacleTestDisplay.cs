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
        string nightBadge = showcase != null && showcase.NightPreviewActive ? "  |  <color=#FFD23F>NIGHT 260/265</color>" : "";
        string modeBadge = showcase != null ? $"  |  Mode: <color=#FFD23F>{showcase.CurrentModeLabel}</color>" : "";

        label.text =
            $"<mark=#1B1B2FE6>  Energy {energy.Current:0.0}/{energy.Maximum:0} ({energy.CurrentCondition})  |  " +
            $"{rainBadge}{slipBadge}{nightBadge}  |  Timer {manager.Timer.GetFormattedTime()}{modeBadge}  </mark>\n" +
            "<mark=#1B1B2FCC>  <size=70%>[WASD] Move | [Space] Breathe | [R] Rain | [N] NightVision | [B] Security Buggy | [T] Durian | [Y/U] Scooter | [H] Heal | [0..5] Level Profile</size>  </mark>";
    }
}
