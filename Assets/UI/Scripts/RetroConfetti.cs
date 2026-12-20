using UnityEngine;
using UnityEngine.UI;

// Falling pixel confetti for the final victory screen.
[RequireComponent(typeof(RectTransform))]
public sealed class RetroConfetti : MonoBehaviour
{
    [SerializeField, Min(1)] private int pieces = 70;
    [SerializeField] private float pixel = 10f;

    private RectTransform[] confetti;
    private Vector2[] velocity;

    private void OnEnable()
    {
        if (confetti == null)
            Create();

        var area = ((RectTransform)transform).rect;
        for (int i = 0; i < confetti.Length; i++)
            confetti[i].anchoredPosition = new Vector2(Random.Range(area.xMin, area.xMax),
                Random.Range(area.yMax, area.yMax + area.height));
    }

    private void Create()
    {
        Color[] colors =
        {
            RetroPalette.Yellow, RetroPalette.Orange, RetroPalette.Red, RetroPalette.Green, RetroPalette.Cream,
            RetroPalette.Hex(0x3FA7D6)
        };
        confetti = new RectTransform[pieces];
        velocity = new Vector2[pieces];
        for (int i = 0; i < pieces; i++)
        {
            var piece = new GameObject("Confetti", typeof(RectTransform), typeof(Image)) { layer = gameObject.layer };
            var rect = (RectTransform)piece.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(pixel, pixel * (Random.value > 0.5f ? 1f : 2f));
            Image image = piece.GetComponent<Image>();
            image.color = colors[i % colors.Length];
            image.raycastTarget = false;
            confetti[i] = rect;
            velocity[i] = new Vector2(Random.Range(-40f, 40f), -Random.Range(140f, 260f));
        }
    }

    private void Update()
    {
        var area = ((RectTransform)transform).rect;
        float delta = Time.unscaledDeltaTime;
        for (int i = 0; i < confetti.Length; i++)
        {
            Vector2 position = confetti[i].anchoredPosition + velocity[i] * delta;
            if (position.y < area.yMin - 20f)
                position = new Vector2(Random.Range(area.xMin, area.xMax), area.yMax + 20f);

            // Snap to the pixel grid and flip like a spinning paper scrap.
            confetti[i].anchoredPosition = new Vector2(Mathf.Round(position.x / pixel) * pixel, position.y);
            confetti[i].localScale = new Vector3(Mathf.FloorToInt(Time.unscaledTime * 6f + i) % 2 == 0 ? 1f : 0.5f, 1f, 1f);
        }
    }
}
