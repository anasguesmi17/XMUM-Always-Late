using System.Collections;
using UnityEngine;

// Panels "pop" open in three quick steps, like an old console menu.
// Uses unscaled time so it also works while the game is paused.
public sealed class RetroPanelPop : MonoBehaviour
{
    private static readonly float[] Steps = { 0.85f, 1.04f, 1f };

    private void OnEnable() => StartCoroutine(Pop());

    private IEnumerator Pop()
    {
        foreach (float scale in Steps)
        {
            transform.localScale = new Vector3(scale, scale, 1f);
            yield return new WaitForSecondsRealtime(0.045f);
        }
    }

    private void OnDisable() => transform.localScale = Vector3.one;
}
