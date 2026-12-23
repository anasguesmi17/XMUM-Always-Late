using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Retro volume bar made of blocks:  <  [][][][][][][][][][]  >  80%
// Left/Right arrow keys change it when selected; the arrows and blocks can be clicked.
public sealed class RetroStepper : Selectable
{
    [SerializeField] private Image frame;
    [SerializeField] private Image[] cells = Array.Empty<Image>();
    [SerializeField] private TMP_Text valueLabel;
    [SerializeField] private Color onColor = Color.yellow;
    [SerializeField] private Color offColor = Color.gray;
    [SerializeField] private Color frameNormal = Color.white;
    [SerializeField] private Color frameSelected = Color.yellow;

    private int value;

    public event Action<float> ValueChanged;
    public float Value => cells.Length == 0 ? 0f : (float)value / cells.Length;

    public void Configure(Image frameImage, Image[] blockImages, TMP_Text percentLabel,
        Color filled, Color empty, Color normalFrame, Color selectedFrame)
    {
        frame = frameImage;
        cells = blockImages;
        valueLabel = percentLabel;
        onColor = filled;
        offColor = empty;
        frameNormal = normalFrame;
        frameSelected = selectedFrame;
        value = cells.Length;
        Refresh();
    }

    public void SetValueWithoutNotify(float normalized)
    {
        value = Mathf.RoundToInt(Mathf.Clamp01(normalized) * cells.Length);
        Refresh();
    }

    public void Step(int delta) => SetSteps(value + delta);

    // Clicking a block fills up to it; clicking the last filled block empties it.
    public void ClickCell(int index) => SetSteps(value == index + 1 ? index : index + 1);

    private void SetSteps(int steps)
    {
        steps = Mathf.Clamp(steps, 0, cells.Length);
        if (steps == value)
            return;

        value = steps;
        Refresh();
        ValueChanged?.Invoke(Value);
    }

    public override void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right)
        {
            Step(eventData.moveDir == MoveDirection.Left ? -1 : 1);
            eventData.Use();
            return;
        }

        base.OnMove(eventData);
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        if (frame != null)
            frame.color = state == SelectionState.Selected || state == SelectionState.Pressed
                ? frameSelected
                : frameNormal;
    }

    private void Refresh()
    {
        for (int i = 0; i < cells.Length; i++)
            if (cells[i] != null)
                cells[i].color = i < value ? onColor : offColor;

        if (valueLabel != null)
            valueLabel.text = Mathf.RoundToInt(Value * 100f) + "%";
    }
}
