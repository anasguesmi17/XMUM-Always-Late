using UnityEngine;
using UnityEngine.EventSystems;

// One clickable block of a RetroStepper volume bar.
public sealed class RetroStepperCell : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private RetroStepper stepper;
    [SerializeField] private int index;

    public void Configure(RetroStepper owner, int cellIndex)
    {
        stepper = owner;
        index = cellIndex;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (stepper != null && stepper.IsInteractable())
            stepper.ClickCell(index);
    }
}
