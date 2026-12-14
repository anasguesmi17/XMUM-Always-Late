using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Switches between the main button list and sub-screens (How to Play, Settings, Credits).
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

    private void Start() => ShowMain(null);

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
