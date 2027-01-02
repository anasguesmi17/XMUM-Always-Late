using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Chunky 8-bit style button: turns yellow with a blinking ">" cursor when selected
// (by mouse or keyboard) and visibly "presses down" onto its shadow when clicked.
[RequireComponent(typeof(Button))]
public sealed class RetroButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler, ISubmitHandler
{
    // Hooks for the audio manager (hover blip / click sound).
    public static event Action<RetroButton> AnySelected;
    public static event Action<RetroButton> AnyPressed;

    [SerializeField] private RectTransform face;
    [SerializeField] private Image background;
    [SerializeField] private Shadow shadow;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Graphic cursor;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color pressedColor = Color.red;
    [SerializeField] private Vector2 shadowOffset = new Vector2(8f, -8f);

    private Button button;
    private bool selected;
    private bool pressed;
    private float blinkClock;

    public void Configure(RectTransform faceRect, Image backgroundImage, Shadow dropShadow, TMP_Text labelText,
        Graphic cursorGraphic, Color normal, Color highlighted, Color down, Vector2 shadowDistance)
    {
        face = faceRect;
        background = backgroundImage;
        shadow = dropShadow;
        label = labelText;
        cursor = cursorGraphic;
        normalColor = normal;
        selectedColor = highlighted;
        pressedColor = down;
        shadowOffset = shadowDistance;
        Apply();
    }

    /// <summary>A silent button does not play the normal click (locked level cards have their own sound).</summary>
    public bool Silent { get; set; }

    public void SetNormalColor(Color color)
    {
        normalColor = color;
        Apply();
    }

    public void SetLabel(string text)
    {
        if (label != null)
            label.text = text;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(() =>
        {
            if (!Silent)
                AnyPressed?.Invoke(this);
        });
    }

    private void OnEnable()
    {
        selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        pressed = false;
        Apply();
    }

    private void Update()
    {
        if (!selected || cursor == null)
            return;

        // Classic blinking menu cursor; unscaled so it still blinks while the game is paused.
        blinkClock += Time.unscaledDeltaTime;
        cursor.enabled = Mathf.Repeat(blinkClock, 0.6f) < 0.4f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Hovering selects the button, so mouse and keyboard share one highlight.
        if (button.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData) => SetPressed(false);

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && button.IsInteractable())
            SetPressed(true);
    }

    public void OnPointerUp(PointerEventData eventData) => SetPressed(false);

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        blinkClock = 0f;
        Apply();
        AnySelected?.Invoke(this);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        pressed = false;
        Apply();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (button.IsInteractable() && isActiveAndEnabled)
            StartCoroutine(PressFlash());
    }

    private IEnumerator PressFlash()
    {
        SetPressed(true);
        yield return new WaitForSecondsRealtime(0.08f);
        SetPressed(false);
    }

    private void SetPressed(bool value)
    {
        if (pressed == value)
            return;

        pressed = value;
        Apply();
    }

    private void Apply()
    {
        if (background != null)
            background.color = pressed ? pressedColor : selected ? selectedColor : normalColor;

        if (cursor != null)
        {
            cursor.gameObject.SetActive(selected);
            cursor.enabled = true;
        }

        // Selected buttons lift up-left; pressed buttons sink onto their shadow.
        Vector2 lift = pressed ? shadowOffset * 0.6f : selected ? new Vector2(-3f, 3f) : Vector2.zero;
        if (face != null)
            face.anchoredPosition = lift;
        if (shadow != null)
            shadow.effectDistance = shadowOffset - lift;
    }
}
