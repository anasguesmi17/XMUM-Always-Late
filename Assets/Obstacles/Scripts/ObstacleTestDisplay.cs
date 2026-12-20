using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class ObstacleTestDisplay : MonoBehaviour
{
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private GameManager manager;

    private TextMeshProUGUI label;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
    }

    private void LateUpdate()
    {
        label.text = $"<mark=#10243BED>  Energy {energy.Current:0.0} / {energy.Maximum:0}    |    " +
                     $"{manager.CurrentState}    |    {manager.Timer.GetFormattedTime()}  </mark>";
    }
}
