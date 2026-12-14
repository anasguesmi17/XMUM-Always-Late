using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// When a pop-up panel opens, highlight its first button so it works with the keyboard straight away.
public sealed class RetroPanelFocus : MonoBehaviour
{
    [SerializeField] private Selectable first;

    public void Configure(Selectable firstButton) => first = firstButton;

    private void OnEnable() => StartCoroutine(SelectNextFrame());

    private IEnumerator SelectNextFrame()
    {
        yield return null; // wait until the panel's buttons are active
        Focus();
    }

    private void Update()
    {
        // If the mouse clicked empty space, the next key press brings the highlight back.
        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        GameObject selected = events.currentSelectedGameObject;
        bool lost = selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform);
        bool key = Input.GetAxisRaw("Vertical") != 0f || Input.GetAxisRaw("Horizontal") != 0f ||
                   Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Tab);
        if (lost && key)
            Focus();
    }

    private void Focus()
    {
        EventSystem events = EventSystem.current;
        Selectable target = Usable(first) ? first : null;
        if (target == null)
            foreach (Selectable candidate in GetComponentsInChildren<Selectable>())
                if (Usable(candidate))
                {
                    target = candidate;
                    break;
                }

        if (events == null || target == null)
            return;

        events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(target.gameObject);
    }

    private static bool Usable(Selectable selectable) =>
        selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable();
}
