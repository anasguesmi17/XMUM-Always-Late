using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Switches between the main button list and sub-screens (Levels, How to Play, Settings, Credits).
// Esc goes back. Arrow keys / Enter work as well as the mouse.
public sealed class RetroMenuController : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private Selectable mainFirst;
    [SerializeField] private GameObject[] subPanels = Array.Empty<GameObject>();
    [SerializeField] private Selectable[] subFirst = Array.Empty<Selectable>();

    private int currentPanel = -1;
    private GameObject returnFocus;

    public void Configure(GameObject main, Selectable firstMainButton, GameObject[] panels, Selectable[] firstButtons)
    {
        mainPanel = main;
        mainFirst = firstMainButton;
        subPanels = panels;
        subFirst = firstButtons;
    }

    private void Awake() => AddLevelSelect();

    private void Start() => ShowMain(null);

    // Adds the LEVELS button and its screen to the saved five-button menu, so the scene and prefab stay as they are.
    private void AddLevelSelect()
    {
        if (GetComponentInChildren<RetroLevelSelectPanel>(true) != null)
            return;

        var kit = new RetroRuntimeKit(transform);
        RetroLevelSelectPanel levels = RetroLevelSelectPanel.Create(transform, kit, Back);
        Array.Resize(ref subPanels, subPanels.Length + 1);
        Array.Resize(ref subFirst, subFirst.Length + 1);
        subPanels[subPanels.Length - 1] = levels.gameObject;
        subFirst[subFirst.Length - 1] = levels.First;

        RetroButton button = kit.Button(mainPanel.transform, "LEVELS", Vector2.zero, new Vector2(500f, 72f), 28f,
            () => ShowPanel(levels.gameObject));
        button.transform.SetSiblingIndex(mainFirst.transform.GetSiblingIndex() + 1);

        // Six buttons need a slightly taller box than five.
        var box = (RectTransform)mainPanel.transform;
        box.sizeDelta = new Vector2(box.sizeDelta.x, 560f);
        box.anchoredPosition += new Vector2(0f, -16f);
        int row = 0;
        foreach (Transform child in box)
            if (child.GetComponent<RetroButton>() != null)
                ((RectTransform)child).anchoredPosition = new Vector2(0f, 205f - 82f * row++);
    }

    public void ShowPanel(GameObject panel)
    {
        int index = Array.IndexOf(subPanels, panel);
        if (index < 0)
            return;

        returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        mainPanel.SetActive(false);
        for (int i = 0; i < subPanels.Length; i++)
            subPanels[i].SetActive(i == index);

        currentPanel = index;
        Select(subFirst[index]);
    }

    public void Back()
    {
        if (currentPanel >= 0)
            ShowMain(returnFocus);
    }

    private void ShowMain(GameObject focus)
    {
        foreach (GameObject panel in subPanels)
            panel.SetActive(false);

        currentPanel = -1;
        mainPanel.SetActive(true);
        Selectable target = focus != null ? focus.GetComponent<Selectable>() : null;
        Select(target != null ? target : mainFirst);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && currentPanel >= 0)
        {
            RetroAudio.Play(RetroAudio.Back);
            Back();
        }

        // If the mouse clicked empty space, the first key press brings the highlight back.
        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        GameObject selected = events.currentSelectedGameObject;
        bool lostFocus = selected == null || !selected.activeInHierarchy;
        bool keyPressed = Input.GetAxisRaw("Vertical") != 0f || Input.GetAxisRaw("Horizontal") != 0f ||
                          Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Tab);
        if (lostFocus && keyPressed)
            Select(currentPanel >= 0 ? subFirst[currentPanel] : mainFirst);
    }

    private static void Select(Selectable target)
    {
        EventSystem events = EventSystem.current;
        if (target == null || events == null)
            return;

        events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(target.gameObject);
    }
}
